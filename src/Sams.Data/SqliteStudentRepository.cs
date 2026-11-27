using Microsoft.Data.Sqlite;
using Sams.Core;

namespace Sams.Data;

public sealed class SqliteStudentRepository(string databasePath) : IStudentRepository
{
    // enable foreign keys here so future mark records can follow student deletion
    private readonly string connectionString = new SqliteConnectionStringBuilder
    {
        DataSource = databasePath,
        ForeignKeys = true,
        DefaultTimeout = 5
    }.ToString();

    public void Initialize()
    {
        // add the student table alongside the existing user table
        using var connection = new SqliteConnection(connectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS Students (
                StudentId INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL,
                MatricNumber TEXT NOT NULL COLLATE NOCASE UNIQUE,
                Department TEXT NOT NULL,
                Level INTEGER NOT NULL CHECK (Level > 0),
                ArchivedAt INTEGER
            );
            """;
        command.ExecuteNonQuery();
    }

    public IReadOnlyList<Student> List()
    {
        using var connection = new SqliteConnection(connectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        // active students come first, then show archived students for possible restore
        command.CommandText = """
            SELECT StudentId, Name, MatricNumber, Department, Level, ArchivedAt
            FROM Students
            ORDER BY ArchivedAt IS NOT NULL, Name COLLATE NOCASE, StudentId;
            """;
        using var reader = command.ExecuteReader();
        var students = new List<Student>();
        while (reader.Read())
        {
            // null means the student is still active
            var details = new StudentDetails(reader.GetString(1), reader.GetString(2),
                reader.GetString(3), reader.GetInt32(4));
            students.Add(new Student(reader.GetInt64(0), details,
                reader.IsDBNull(5) ? null : DateTimeOffset.FromUnixTimeMilliseconds(reader.GetInt64(5))));
        }
        return students;
    }

    public StudentSaveResult Add(StudentDetails details) => Save("""
        INSERT INTO Students (Name, MatricNumber, Department, Level)
        VALUES ($name, $matric, $department, $level);
        """, details);

    // edit active records only, even if the menu opened before an archive
    public StudentSaveResult Edit(long id, StudentDetails details) => Save("""
        UPDATE Students
        SET Name = $name, MatricNumber = $matric, Department = $department, Level = $level
        WHERE StudentId = $id AND ArchivedAt IS NULL;
        """, details, id);

    public bool Archive(long id, DateTimeOffset now) => UpdateArchive("""
        UPDATE Students SET ArchivedAt = $time WHERE StudentId = $id AND ArchivedAt IS NULL;
        """, now, id);

    // check the cutoff in sql so an expired record can't be restored
    public bool Restore(long id, DateTimeOffset cutoff) => UpdateArchive("""
        UPDATE Students SET ArchivedAt = NULL WHERE StudentId = $id AND ArchivedAt > $time;
        """, cutoff, id);

    public void DeleteExpired(DateTimeOffset cutoff) => UpdateArchive(
        "DELETE FROM Students WHERE ArchivedAt <= $time;", cutoff);

    private StudentSaveResult Save(string sql, StudentDetails details, long? id = null)
    {
        using var connection = new SqliteConnection(connectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;

        // bind the form values so student details stay separate from sql
        command.Parameters.AddWithValue("$name", details.Name);
        command.Parameters.AddWithValue("$matric", details.MatricNumber);
        command.Parameters.AddWithValue("$department", details.Department);
        command.Parameters.AddWithValue("$level", details.Level);
        if (id.HasValue)
        {
            command.Parameters.AddWithValue("$id", id.Value);
        }

        try
        {
            return command.ExecuteNonQuery() == 1 ? StudentSaveResult.Saved : StudentSaveResult.Unavailable;
        }
        catch (SqliteException error) when (error.SqliteExtendedErrorCode == 2067)
        {
            // sqlite's unique constraint covers duplicates even if two admins save at once
            return StudentSaveResult.DuplicateMatricNumber;
        }
    }

    private bool UpdateArchive(string sql, DateTimeOffset time, long? id = null)
    {
        using var connection = new SqliteConnection(connectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;

        // use utc milliseconds for the archive time and cutoff comparisons
        command.Parameters.AddWithValue("$time", time.ToUnixTimeMilliseconds());
        if (id.HasValue)
        {
            command.Parameters.AddWithValue("$id", id.Value);
        }
        return command.ExecuteNonQuery() != 0;
    }
}
