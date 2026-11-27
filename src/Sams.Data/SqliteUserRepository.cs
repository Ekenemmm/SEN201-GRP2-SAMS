using Microsoft.Data.Sqlite;
using Sams.Core;

namespace Sams.Data;

public sealed class SqliteUserRepository(string databasePath) : IUserRepository
{
    // set up the db connection and limit how long it waits on a lock
    private readonly string connectionString = new SqliteConnectionStringBuilder
    {
        DataSource = databasePath,
        ForeignKeys = true,
        DefaultTimeout = 5
    }.ToString();

    // make the users table on first launch and reuse it after that
    public void Initialize()
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS Users (
                UserId INTEGER PRIMARY KEY,
                Username TEXT NOT NULL COLLATE NOCASE UNIQUE,
                PasswordHash TEXT NOT NULL,
                Role TEXT NOT NULL CHECK (Role IN ('Admin', 'Lecturer'))
            );
            """;
        command.ExecuteNonQuery();
    }

    // only check if a row exists since setup doesn't need a full count
    public bool HasUsers()
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT EXISTS (SELECT 1 FROM Users);";
        return Convert.ToInt64(command.ExecuteScalar()) == 1;
    }

    // report whether this attempt actually inserted the admin
    public bool TryCreateFirstAdmin(string username, string passwordHash)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();

        // check and insert together so two launches can't both create the first admin
        command.CommandText = """
            INSERT INTO Users (Username, PasswordHash, Role)
            SELECT $username, $passwordHash, 'Admin'
            WHERE NOT EXISTS (SELECT 1 FROM Users);
            """;
        // pass user input as values instead of adding it to the sql text
        command.Parameters.AddWithValue("$username", username);
        command.Parameters.AddWithValue("$passwordHash", passwordHash);
        return command.ExecuteNonQuery() == 1;
    }

    // fetch one account by username for the password check
    public UserAccount? FindByUsername(string username)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT Username, PasswordHash, Role FROM Users WHERE Username = $username;
            """;
        command.Parameters.AddWithValue("$username", username);
        using var reader = command.ExecuteReader();

        // turn the row into an account obj if the username exists
        return reader.Read()
            ? new UserAccount(reader.GetString(0), reader.GetString(1), Enum.Parse<UserRole>(reader.GetString(2)))
            : null;
    }

    // hand back an open connection and clean it up if opening fails
    private SqliteConnection Open()
    {
        var connection = new SqliteConnection(connectionString);
        try
        {
            connection.Open();
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }
}
