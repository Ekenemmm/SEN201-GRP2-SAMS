using Microsoft.Data.Sqlite;
using Sams.Core;

namespace Sams.Data;

public sealed class SqliteAttendanceReportRepository(string databasePath) : IAttendanceReportRepository
{
    // open this connection for reading only so reporting can't change saved marks
    private readonly string connectionString = new SqliteConnectionStringBuilder
    {
        DataSource = databasePath,
        Mode = SqliteOpenMode.ReadOnly,
        DefaultTimeout = 5
    }.ToString();

    public IReadOnlyList<AttendanceReportRow> ReadSummary()
    {
        using var connection = new SqliteConnection(connectionString);
        connection.Open();
        using var command = connection.CreateCommand();

        // count sessions separately from marks so missing marks and late registration don't reduce the total
        // start from matching student and lecturer rows so a course with no sessions still shows up
        command.CommandText = """
            WITH DateTotals AS (
                SELECT LecturerId, Course, Department COLLATE NOCASE AS Department, Level,
                    COUNT(*) AS RecordedDates
                FROM AttendanceSessions
                GROUP BY LecturerId, Course, Department COLLATE NOCASE, Level
            ),
            PresentTotals AS (
                SELECT m.StudentId, a.LecturerId, a.Course, a.Department COLLATE NOCASE AS Department,
                    a.Level, COUNT(*) AS PresentDays
                FROM AttendanceMarks m
                JOIN AttendanceSessions a ON a.SessionId = m.SessionId
                WHERE m.Status = 'Present'
                GROUP BY m.StudentId, a.LecturerId, a.Course, a.Department COLLATE NOCASE, a.Level
            )
            SELECT s.MatricNumber, s.Name, s.Department, s.Level, p.Course, p.Name,
                COALESCE(m.PresentDays, 0), COALESCE(d.RecordedDates, 0)
            FROM Students s
            JOIN LecturerProfiles p ON s.Department = p.Department COLLATE NOCASE AND s.Level = p.Level
            LEFT JOIN DateTotals d ON d.LecturerId = p.UserId AND d.Course = p.Course
                AND d.Department = p.Department COLLATE NOCASE AND d.Level = p.Level
            LEFT JOIN PresentTotals m ON m.StudentId = s.StudentId AND m.LecturerId = p.UserId
                AND m.Course = p.Course AND m.Department = p.Department COLLATE NOCASE AND m.Level = p.Level
            ORDER BY s.Name COLLATE NOCASE, s.StudentId, p.Course COLLATE NOCASE, p.UserId;
            """;

        // read the whole summary in one query instead of querying for each student
        using var reader = command.ExecuteReader();
        var rows = new List<AttendanceReportRow>();
        while (reader.Read())
        {
            rows.Add(new AttendanceReportRow(reader.GetString(0), reader.GetString(1), reader.GetString(2),
                reader.GetInt32(3), reader.GetString(4), reader.GetString(5), reader.GetInt64(6), reader.GetInt64(7)));
        }
        return rows;
    }
}
