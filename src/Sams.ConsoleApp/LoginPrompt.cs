using Sams.Core;

namespace Sams.ConsoleApp;

internal sealed class LoginPrompt(AuthenticationService authentication)
{
    // handle first launch, sign-in and logout from the console
    public void Run()
    {
        Console.WriteLine("Student Attendance Management System");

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
            Console.WriteLine($"Signed in as {user.Username} ({user.Role}).");
            while (true)
            {
                Console.Write("1. Log out   0. Exit: ");
                switch (Console.ReadLine()?.Trim())
                {
                    case "0":
                    case null:
                        return;
                    case "1":
                        break;
                    default:
                        Console.WriteLine("Enter 1 to log out or 0 to exit.");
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
    private static string? ReadPassword(string prompt)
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
