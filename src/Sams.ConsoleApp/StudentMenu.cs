using Sams.Core;

namespace Sams.ConsoleApp;

internal sealed class StudentMenu(StudentService students)
{
    public void Run()
    {
        // stay in the student menu until the admin goes back
        while (true)
        {
            Console.WriteLine("\nStudent management");
            Console.WriteLine("1. View students\n2. Add student\n3. Edit student\n4. Archive student\n5. Restore student\n0. Back");
            Console.Write("Choose an option: ");
            switch (Console.ReadLine()?.Trim())
            {
                case null:
                case "0":
                    return;
                case "1":
                    View();
                    break;
                case "2":
                    AddStudents();
                    break;
                case "3":
                    var student = SelectStudent(archived: false);
                    if (student is not null)
                    {
                        Save(student);
                    }
                    break;
                case "4":
                    ChangeArchiveStatus(restore: false);
                    break;
                case "5":
                    ChangeArchiveStatus(restore: true);
                    break;
                default:
                    Console.WriteLine("Choose an option from 0 to 5.");
                    break;
            }
        }
    }

    private void View()
    {
        // show the archive date in local time so admins can see when it started
        var roster = students.List();
        if (roster.Count == 0)
        {
            Console.WriteLine("No students found.");
            return;
        }

        foreach (var student in roster)
        {
            var details = student.Details;
            var status = student.ArchivedAt is { } date ? $"Archived {date.ToLocalTime():g}" : "Active";
            Console.WriteLine($"{details.MatricNumber} | {details.Name} | {details.Department} | {details.Level} | {status}");
        }
    }

    private void AddStudents()
    {
        // start another form only after a successful save
        while (Save(null) && ConsoleInput.AddAnother("student"))
        {
        }
    }

    private bool Save(Student? student)
    {
        // on edit, enter keeps the current value and /cancel leaves the form
        Console.WriteLine(student is null
            ? "Enter /cancel in any field to go back."
            : "Press Enter to keep a value or enter /cancel to go back.");

        var previous = student?.Details;
        var name = ReadField("Name", previous?.Name);
        if (name is null) return false;

        var matric = ReadField("Matric number", previous?.MatricNumber);
        if (matric is null) return false;

        var department = ReadField("Department", previous?.Department);
        if (department is null) return false;

        int level;
        while (true)
        {
            var input = ReadField("Level (e.g. 100)", previous?.Level.ToString());
            if (input is null) return false;
            if (int.TryParse(input, out level) && level > 0) break;
            Console.WriteLine("Enter a positive whole number for the level.");
        }

        // if the matric is taken, keep the other details and ask for a replacement
        while (true)
        {
            var details = new StudentDetails(name, matric, department, level);
            var result = student is null ? students.Add(details) : students.Edit(student.Id, details);
            if (result != StudentSaveResult.DuplicateMatricNumber)
            {
                Console.WriteLine(result == StudentSaveResult.Saved
                    ? "Student saved."
                    : "This student is no longer available for editing.");
                return result == StudentSaveResult.Saved;
            }

            Console.WriteLine("That matric number is already in use. Enter a different one.");
            matric = ReadField("Matric number");
            if (matric is null) return false;
        }
    }

    private void ChangeArchiveStatus(bool restore)
    {
        // only offer restore for archived students and archive for active ones
        var student = SelectStudent(archived: restore);
        if (student is null) return;

        if (!restore)
        {
            Console.Write($"Archive {student.Details.Name}? (y/N): ");
            if (!string.Equals(Console.ReadLine()?.Trim(), "y", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }
        }

        var updated = restore ? students.Restore(student.Id) : students.Archive(student.Id);
        Console.WriteLine(updated
            ? (restore ? "Student restored." : "Student archived for 30 days.")
            : "The student is no longer available for this action.");
    }

    private Student? SelectStudent(bool archived)
    {
        // use the matric to find the record and keep its id for the update
        while (true)
        {
            Console.Write("Student matric number (blank to go back): ");
            var matric = Console.ReadLine()?.Trim();
            if (string.IsNullOrEmpty(matric)) return null;

            var student = students.List().FirstOrDefault(candidate =>
                (candidate.ArchivedAt is not null) == archived &&
                string.Equals(candidate.Details.MatricNumber, matric, StringComparison.OrdinalIgnoreCase));
            if (student is not null) return student;
            Console.WriteLine(archived ? "Archived student not found." : "Active student not found.");
        }
    }

    private static string? ReadField(string label, string? current = null)
    {
        // trim form input and re-prompt for required fields
        while (true)
        {
            Console.Write(current is null ? $"{label}: " : $"{label} [{current}]: ");
            var value = Console.ReadLine()?.Trim();
            if (value is null || value.Equals("/cancel", StringComparison.OrdinalIgnoreCase)) return null;
            if (value.Length > 0) return value;
            if (current is not null) return current;
            Console.WriteLine("This field is required.");
        }
    }
}
