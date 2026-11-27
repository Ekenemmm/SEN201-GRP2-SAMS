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
    var databasePath = Path.Combine(databaseDirectory, "sams.db");
    var users = new SqliteUserRepository(databasePath);
    users.Initialize();
    // get the student table ready and clear archives that expired while the app was closed
    var studentRepository = new SqliteStudentRepository(databasePath);
    studentRepository.Initialize();
    var students = new StudentService(studentRepository, TimeProvider.System);
    students.PurgeExpired();

    // set up the attendance tables after their user and student tables exist
    var attendanceRepository = new SqliteAttendanceRepository(databasePath);
    attendanceRepository.Initialize();
    var attendance = new AttendanceService(attendanceRepository);
    var savedAttendance = new SavedAttendanceMenu(attendance, students);
    var recordAttendance = new RecordAttendancePrompt(attendance, savedAttendance);
    // give the report its own read query and reuse the usual archive cleanup
    var reports = new AttendanceReportMenu(new AttendanceReportService(
        new SqliteAttendanceReportRepository(databasePath), students));
    new LoginPrompt(new AuthenticationService(users), new StudentMenu(students), recordAttendance, savedAttendance, reports).Run();
    return 0;
}
catch (Exception error) when (error is SqliteException or IOException or UnauthorizedAccessException)
{
    // give the user a short message if sqlite or the data folder fails
    Console.Error.WriteLine("SAMS could not open or update its local data. Check that the data folder is writable and try again.");
    return 1;
}
