# Student Attendance Management System

SEN 201 Group 2 C# console application.

Install the .NET 10 SDK, then run from the repository root:

```powershell
dotnet build
dotnet run --project src/Sams.ConsoleApp
```

On the first launch, choose an Admin username and a password of at least 12 characters. Confirm the password and then sign in. Use an interactive terminal for masked password entry. SQLite keeps the account in a local `SAMS/sams.db` file under the current user's local application data directory (%LOCALAPPDATA% on Windows).

The first increment covers database setup and Admin authentication.
