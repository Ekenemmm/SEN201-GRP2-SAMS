using Sams.Core;

namespace Sams.ConsoleApp;

internal sealed class AddLecturerPrompt(AuthenticationService authentication)
{
    public void Run(SignedInUser admin)
    {
        // start another form only after the account and its course are saved
        while (SaveLecturer(admin) && ConsoleInput.AddAnother("lecturer"))
        {
        }
    }

    private bool SaveLecturer(SignedInUser admin)
    {
        // collect the lecturer profile before asking for login details
        Console.WriteLine("\nAdd Lecturer");
        Console.WriteLine("Enter /cancel in a text field or press Esc at a password prompt to go back.");
        var name = ReadRequired("Lecturer name");
        if (name is null) return false;
        var course = ReadRequired("Course");
        if (course is null) return false;
        var department = ReadRequired("Department");
        if (department is null) return false;

        // enter level the same way as on the student form
        int level;
        while (true)
        {
            var input = ReadRequired("Level (e.g. 200)");
            if (input is null) return false;
            if (int.TryParse(input, out level) && level > 0) break;
            Console.WriteLine("Enter a positive whole number for the level.");
        }

        var details = new LecturerDetails(name, course, department, level);
        var username = ReadRequired("Username");
        if (username is null) return false;

        // hide the password and check it twice before saving
        string password;
        while (true)
        {
            var input = LoginPrompt.ReadPassword("Choose a password: ");
            if (input is null) return false;
            if (input.Length < AuthenticationService.MinimumPasswordLength)
            {
                Console.WriteLine($"Use at least {AuthenticationService.MinimumPasswordLength} characters.");
                continue;
            }

            var confirmation = LoginPrompt.ReadPassword("Confirm password: ");
            if (confirmation is null) return false;
            if (input == confirmation)
            {
                password = input;
                break;
            }
            Console.WriteLine("The passwords did not match. Try again.");
        }

        // keep the profile and password if the admin needs to change the username
        while (!authentication.TryCreateLecturer(admin, username, password, details))
        {
            Console.WriteLine("That username is already in use.");
            username = ReadRequired("Username");
            if (username is null) return false;
        }
        Console.WriteLine("Lecturer account created.");
        return true;
    }

    private static string? ReadRequired(string label)
    {
        // keep asking for the field until it has a value or the admin cancels
        while (true)
        {
            Console.Write($"{label}: ");
            var value = Console.ReadLine()?.Trim();
            if (value is null || value.Equals("/cancel", StringComparison.OrdinalIgnoreCase)) return null;
            if (value.Length > 0) return value;
            Console.WriteLine("This field is required.");
        }
    }
}
