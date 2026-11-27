using Sams.Core;

namespace Sams.ConsoleApp;

internal sealed class LoginPrompt(AuthenticationService authentication, StudentMenu studentMenu,
    RecordAttendancePrompt attendance, SavedAttendanceMenu savedAttendance, AttendanceReportMenu reports)
{
    // handle first launch, sign-in and logout from the console
    public void Run()
    {
        // size the lines to the title so the banner stays even
        const string title = "Student Attendance Management System";
        var line = new string('-', title.Length);
        Console.WriteLine(line);
        Console.WriteLine(title);
        Console.WriteLine(line);

        // only show setup if the db has no users yet
        if (authentication.NeedsFirstAdmin() && !CreateFirstAdmin())
        {
            return;
        }

        // come back here after a failed login or after logout
        while (true)
        {
            Console.Write("\nUsername (blank to exit): ");
            var username = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(username))
            {
                return;
            }

            // esc cancels password entry
            var password = ReadPassword("Password: ");
            if (password is null)
            {
                return;
            }

            // check the credentials before showing the signed-in options
            var user = authentication.SignIn(username, password);
            if (user is null)
            {
                Console.WriteLine("Username or password is incorrect. Try again.");
                continue;
            }

            // keep asking until the user picks logout or exit
            Console.WriteLine($"\nWelcome, {user.Username}");
            while (true)
            {
                // show the options in order and keep exit at the bottom
                Console.WriteLine(user.Role == UserRole.Admin
                    ? "\nAdmin menu\n1. Log out\n2. Student management\n3. Add Lecturer\n4. Saved attendance\n5. Attendance report\n0. Exit"
                    : "\nLecturer menu\n1. Log out\n2. Record attendance\n3. Saved attendance\n0. Exit");
                Console.Write("Choose an option: ");
                switch (Console.ReadLine()?.Trim())
                {
                    case "0":
                    case null:
                        return;
                    case "1":
                        break;
                    case "2" when user.Role == UserRole.Admin:
                        studentMenu.Run();
                        continue;
                    case "2" when user.Role == UserRole.Lecturer:
                        attendance.Run(user);
                        continue;
                    case "5" when user.Role == UserRole.Admin:
                        reports.Run(user);
                        continue;
                    case "4" when user.Role == UserRole.Admin:
                    case "3" when user.Role == UserRole.Lecturer:
                        savedAttendance.Run(user);
                        continue;
                    case "3" when user.Role == UserRole.Admin:
                        new AddLecturerPrompt(authentication).Run(user);
                        continue;
                    default:
                        Console.WriteLine("Choose one of the options shown.");
                        continue;
                }
                break;
            }
        }
    }

    // collect and confirm the first admin credentials
    private bool CreateFirstAdmin()
    {
        Console.WriteLine("\nFirst-time setup");
        while (true)
        {
            Console.Write("Admin username (blank to exit): ");
            var username = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(username))
            {
                return false;
            }

            // check the password length before asking for it a second time
            var password = ReadPassword("Choose a password: ");
            if (password is null)
            {
                return false;
            }

            if (password.Length < AuthenticationService.MinimumPasswordLength)
            {
                Console.WriteLine($"Use at least {AuthenticationService.MinimumPasswordLength} characters.");
                continue;
            }

            // ask again if the two entries don't match
            if (password != ReadPassword("Confirm password: "))
            {
                Console.WriteLine("The passwords did not match. Try again.");
                continue;
            }

            // another launch may have already set up the admin
            Console.WriteLine(authentication.TryCreateFirstAdmin(username, password)
                ? "Admin account created. Sign in to continue."
                : "An Admin account has already been created. Sign in to continue.");
            return true;
        }
    }

    // read keystrokes directly so the terminal only shows stars
    internal static string? ReadPassword(string prompt)
    {
        // readkey needs an interactive terminal
        if (Console.IsInputRedirected)
        {
            Console.WriteLine("Enter passwords in an interactive terminal.");
            return null;
        }

        Console.Write(prompt);
        var password = new System.Text.StringBuilder();
        while (true)
        {
            var key = Console.ReadKey(intercept: true);
            // enter submits, esc cancels and backspace removes the last char
            switch (key.Key)
            {
                case ConsoleKey.Enter:
                    Console.WriteLine();
                    return password.ToString();
                case ConsoleKey.Escape:
                    Console.WriteLine();
                    return null;
                case ConsoleKey.Backspace when password.Length > 0:
                    password.Length--;
                    Console.Write("\b \b");
                    break;
                // add printable chars and show a star in their place
                default:
                    if (!char.IsControl(key.KeyChar))
                    {
                        password.Append(key.KeyChar);
                        Console.Write('*');
                    }
                    break;
            }
        }
    }
}
