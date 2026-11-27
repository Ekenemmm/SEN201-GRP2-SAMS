using Microsoft.Data.Sqlite;
using Sams.ConsoleApp;
using Sams.Core;
using Sams.Data;

// start the app and keep local data errors from ending in a crash
try
{
    // keep the db in this windows user's local data folder
    var databaseDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "SAMS");
    Directory.CreateDirectory(databaseDirectory);

    // get the user table ready before opening the login prompt
    var users = new SqliteUserRepository(Path.Combine(databaseDirectory, "sams.db"));
    users.Initialize();
    new LoginPrompt(new AuthenticationService(users)).Run();
    return 0;
}
catch (Exception error) when (error is SqliteException or IOException or UnauthorizedAccessException)
{
    // give the user a short message if sqlite or the data folder fails
    Console.Error.WriteLine("SAMS could not open or update its local data. Check that the data folder is writable and try again.");
    return 1;
}
