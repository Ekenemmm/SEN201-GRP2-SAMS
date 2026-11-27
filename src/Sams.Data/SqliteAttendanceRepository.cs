using System.Globalization;
using Microsoft.Data.Sqlite;
using Sams.Core;

namespace Sams.Data;

public sealed class SqliteAttendanceRepository(string databasePath) : IAttendanceRepository
{
    // keep foreign keys on so expired students lose their marks but not the session date
    private readonly string connectionString = new SqliteConnectionStringBuilder
    {
        DataSource = databasePath,
        ForeignKeys = true,
        DefaultTimeout = 5
    }.ToString();

    public void Initialize()
    {
        using var connection = new SqliteConnection(connectionString);
        connection.Open();
        using var command = connection.CreateCommand();

        // keep the course details on the session so it records what was taught that day
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS AttendanceSessions (
                SessionId INTEGER PRIMARY KEY,
                LecturerId INTEGER NOT NULL REFERENCES LecturerProfiles(UserId),
                SessionDate TEXT NOT NULL,
                Course TEXT NOT NULL,
                Department TEXT NOT NULL,
                Level INTEGER NOT NULL,
                UNIQUE (LecturerId, SessionDate)
            );

            CREATE TABLE IF NOT EXISTS AttendanceMarks (
                SessionId INTEGER NOT NULL REFERENCES AttendanceSessions(SessionId) ON DELETE CASCADE,
                StudentId INTEGER NOT NULL REFERENCES Students(StudentId) ON DELETE CASCADE,
                Status TEXT NOT NULL CHECK (Status IN ('Present', 'Absent')),
                PRIMARY KEY (SessionId, StudentId)
            );

            CREATE INDEX IF NOT EXISTS IX_AttendanceMarks_StudentId ON AttendanceMarks(StudentId);
            """;
        command.ExecuteNonQuery();
    }

    public AttendanceRoster? GetRoster(long lecturerId)
    {
        using var connection = new SqliteConnection(connectionString);
        connection.Open();
        return ReadRoster(connection, lecturerId);
    }

    public bool HasSession(long lecturerId, DateOnly date)
    {
        using var connection = new SqliteConnection(connectionString);
        connection.Open();
        return ReadHasSession(connection, lecturerId, date);
    }

    public AttendanceSaveResult Save(long lecturerId, DateOnly date, IReadOnlyList<AttendanceMark> marks)
    {
        // recheck the date and roster inside the write transaction
        using var connection = new SqliteConnection(connectionString);
        connection.Open();
        using var transaction = connection.BeginTransaction();
        if (ReadHasSession(connection, lecturerId, date, transaction))
        {
            return AttendanceSaveResult.DateAlreadyRecorded;
        }

        var roster = ReadRoster(connection, lecturerId, transaction);
        if (roster is null || roster.Students.Count == 0 || marks.Count != roster.Students.Count ||
            !marks.Select(mark => mark.StudentId).ToHashSet().SetEquals(roster.Students.Select(student => student.Id)))
        {
            return AttendanceSaveResult.RosterChanged;
        }

        // insert the session first so each mark can point back to it
        using var session = connection.CreateCommand();
        session.Transaction = transaction;
        session.CommandText = """
            INSERT INTO AttendanceSessions (LecturerId, SessionDate, Course, Department, Level)
            VALUES ($lecturer, $date, $course, $department, $level)
            RETURNING SessionId;
            """;
        session.Parameters.AddWithValue("$lecturer", lecturerId);
        session.Parameters.AddWithValue("$date", FormatDate(date));
        session.Parameters.AddWithValue("$course", roster.Course);
        session.Parameters.AddWithValue("$department", roster.Department);
        session.Parameters.AddWithValue("$level", roster.Level);
        var sessionId = (long)session.ExecuteScalar()!;

        // reuse the insert for every student and only commit after all marks save
        using var insertMark = connection.CreateCommand();
        insertMark.Transaction = transaction;
        insertMark.CommandText = """
            INSERT INTO AttendanceMarks (SessionId, StudentId, Status)
            VALUES ($session, $student, $status);
            """;
        insertMark.Parameters.AddWithValue("$session", sessionId);
        var studentParameter = insertMark.Parameters.Add("$student", SqliteType.Integer);
        var statusParameter = insertMark.Parameters.Add("$status", SqliteType.Text);
        foreach (var mark in marks)
        {
            studentParameter.Value = mark.StudentId;
            statusParameter.Value = mark.Status.ToString();
            insertMark.ExecuteNonQuery();
        }

        transaction.Commit();
        return AttendanceSaveResult.Saved;
    }

    public IReadOnlyList<SavedAttendanceSession> ListSessions(long? lecturerId)
    {
        using var connection = new SqliteConnection(connectionString);
        connection.Open();
        using var command = connection.CreateCommand();

        // a lecturer id filters the list, while a null scope lets the admin see all dates
        command.CommandText = """
            SELECT a.SessionId, a.SessionDate, p.Name, a.Course, a.Department, a.Level
            FROM AttendanceSessions a
            JOIN LecturerProfiles p ON p.UserId = a.LecturerId
            WHERE ($lecturer IS NULL OR a.LecturerId = $lecturer)
            ORDER BY a.SessionDate DESC, p.Name COLLATE NOCASE, a.SessionId;
            """;
        command.Parameters.AddWithValue("$lecturer", (object?)lecturerId ?? DBNull.Value);
        using var reader = command.ExecuteReader();
        var sessions = new List<SavedAttendanceSession>();
        while (reader.Read())
        {
            var date = DateOnly.ParseExact(reader.GetString(1), "yyyy-MM-dd", CultureInfo.InvariantCulture);
            sessions.Add(new SavedAttendanceSession(reader.GetInt64(0), date, reader.GetString(2),
                reader.GetString(3), reader.GetString(4), reader.GetInt32(5)));
        }
        return sessions;
    }

    public IReadOnlyList<SavedAttendanceMark> ListMarks(long sessionId, long? lecturerId)
    {
        using var connection = new SqliteConnection(connectionString);
        connection.Open();
        using var command = connection.CreateCommand();

        // use the saved marks so a change to the current roster doesn't change this list
        command.CommandText = """
            SELECT s.StudentId, s.Name, s.MatricNumber, m.Status
            FROM AttendanceMarks m
            JOIN Students s ON s.StudentId = m.StudentId
            JOIN AttendanceSessions a ON a.SessionId = m.SessionId
            WHERE a.SessionId = $session AND ($lecturer IS NULL OR a.LecturerId = $lecturer)
            ORDER BY s.Name COLLATE NOCASE, s.StudentId;
            """;
        command.Parameters.AddWithValue("$session", sessionId);
        command.Parameters.AddWithValue("$lecturer", (object?)lecturerId ?? DBNull.Value);
        using var reader = command.ExecuteReader();
        var marks = new List<SavedAttendanceMark>();
        while (reader.Read())
        {
            var student = new RollCallStudent(reader.GetInt64(0), reader.GetString(1), reader.GetString(2));
            marks.Add(new SavedAttendanceMark(student, Enum.Parse<AttendanceStatus>(reader.GetString(3))));
        }
        return marks;
    }

    public bool CorrectMark(long sessionId, long? lecturerId, AttendanceMark original, AttendanceStatus updated)
    {
        using var connection = new SqliteConnection(connectionString);
        connection.Open();
        using var command = connection.CreateCommand();

        // check ownership and the old status in the update so a stale screen can't overwrite a newer mark
        command.CommandText = """
            UPDATE AttendanceMarks SET Status = $updated
            WHERE SessionId = $session AND StudentId = $student AND Status = $original
                AND EXISTS (
                    SELECT 1 FROM AttendanceSessions
                    WHERE SessionId = $session AND ($lecturer IS NULL OR LecturerId = $lecturer)
                );
            """;
        command.Parameters.AddWithValue("$session", sessionId);
        command.Parameters.AddWithValue("$lecturer", (object?)lecturerId ?? DBNull.Value);
        command.Parameters.AddWithValue("$student", original.StudentId);
        command.Parameters.AddWithValue("$original", original.Status.ToString());
        command.Parameters.AddWithValue("$updated", updated.ToString());
        return command.ExecuteNonQuery() == 1;
    }

    private static AttendanceRoster? ReadRoster(SqliteConnection connection, long lecturerId,
        SqliteTransaction? transaction = null)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;

        // keep the course row even when there are no active matches
        command.CommandText = """
            SELECT p.Course, p.Department, p.Level, s.StudentId, s.Name, s.MatricNumber
            FROM LecturerProfiles p
            JOIN Users u ON u.UserId = p.UserId AND u.Role = 'Lecturer'
            LEFT JOIN Students s ON s.Department = p.Department COLLATE NOCASE
                AND s.Level = p.Level AND s.ArchivedAt IS NULL
            WHERE p.UserId = $lecturer
            ORDER BY s.Name COLLATE NOCASE, s.StudentId;
            """;
        command.Parameters.AddWithValue("$lecturer", lecturerId);
        using var reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        var students = new List<RollCallStudent>();
        var roster = new AttendanceRoster(reader.GetString(0), reader.GetString(1), reader.GetInt32(2), students);
        do
        {
            if (!reader.IsDBNull(3))
            {
                students.Add(new RollCallStudent(reader.GetInt64(3), reader.GetString(4), reader.GetString(5)));
            }
        }
        while (reader.Read());

        return roster;
    }

    private static bool ReadHasSession(SqliteConnection connection, long lecturerId, DateOnly date,
        SqliteTransaction? transaction = null)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            SELECT EXISTS (SELECT 1 FROM AttendanceSessions WHERE LecturerId = $lecturer AND SessionDate = $date);
            """;
        command.Parameters.AddWithValue("$lecturer", lecturerId);
        command.Parameters.AddWithValue("$date", FormatDate(date));
        return Convert.ToInt64(command.ExecuteScalar()) == 1;
    }

    // use the same date format for writing and looking up sessions
    private static string FormatDate(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
