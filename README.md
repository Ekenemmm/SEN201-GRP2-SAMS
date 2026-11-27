# Student Attendance Management System

SEN 201 Group 2 C# console application.

Install the .NET 10 SDK, then run from the repository root:

```powershell
dotnet build
dotnet run --project src/Sams.ConsoleApp
```

On the first launch, choose an Admin username and a password of at least 12 characters. Confirm the password and then sign in. Use an interactive terminal for masked password entry. SQLite keeps the account in a local `SAMS/sams.db` file under the current user's local application data directory (%LOCALAPPDATA% on Windows).

After signing in as an Admin, choose **Student management** to view, add, edit, archive, or restore students. Enter a numeric level such as 100. Matric numbers are unique, including while a student is archived. An archived student can be restored for 30 days. The app removes expired student records on startup and during student management.

Admins can choose **Add Lecturer** to create a separate login and assign one course, department, and numeric level. The Lecturer can then sign in with the username and password set by the Admin.

Lecturers can choose **Record attendance**, enter a date as `yyyy-MM-dd`, and mark each active student in the assigned department and level as Present or Absent. Each Lecturer can record one session per date.

Choose **Saved attendance** to view and correct Present or Absent marks. Lecturers see their own sessions, and Admins see all sessions. Entering a date already recorded by the signed-in Lecturer also opens its saved marks.

Admins can choose **Attendance report** to see days Present, total recorded dates, and attendance percentage for each matching student, course, and Lecturer. Earlier dates count for students who joined later. The report shows N/A when a course has no recorded dates. Choose **Export CSV** to save the displayed results.
