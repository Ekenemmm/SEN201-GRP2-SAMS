using Sams.Core;

namespace Sams.ConsoleApp;

internal sealed class SavedAttendanceMenu(AttendanceService attendance, StudentService students)
{
    public void Run(SignedInUser user)
    {
        // list the sessions this user can open and let them pick one by number
        while (true)
        {
            var sessions = attendance.ListSessions(user);
            if (sessions.Count == 0)
            {
                Console.WriteLine("No saved attendance sessions found.");
                return;
            }

            Console.WriteLine("\nSaved attendance");
            for (var index = 0; index < sessions.Count; index++)
            {
                var session = sessions[index];
                Console.WriteLine($"{index + 1}. {Describe(session)}");
            }

            var selection = ReadSelection("Session number (blank to go back): ", sessions.Count);
            if (selection is null) return;
            OpenSession(user, sessions[selection.Value]);
        }
    }

    public void OpenDate(SignedInUser lecturer, DateOnly date)
    {
        // recording an existing date takes the lecturer to their saved marks
        var session = attendance.ListSessions(lecturer).FirstOrDefault(item => item.Date == date);
        if (session is not null)
        {
            OpenSession(lecturer, session);
        }
    }

    private void OpenSession(SignedInUser user, SavedAttendanceSession session)
    {
        // reload after each correction so the screen shows the current saved marks
        while (true)
        {
            students.PurgeExpired();
            var marks = attendance.ListMarks(user, session.Id);
            Console.WriteLine($"\n{Describe(session)}");
            if (marks.Count == 0)
            {
                Console.WriteLine("There are no saved student marks for this session.");
                return;
            }

            for (var index = 0; index < marks.Count; index++)
            {
                var mark = marks[index];
                Console.WriteLine($"{index + 1}. {mark.Student.MatricNumber} | {mark.Student.Name} | {mark.Status}");
            }

            var selection = ReadSelection("Student number to correct (blank to go back): ", marks.Count);
            if (selection is null) return;

            // reuse the roll call prompt so p, a and cancel behave the same way
            var original = marks[selection.Value];
            var updated = RecordAttendancePrompt.ReadMark(original.Student);
            if (updated is null) continue;
            if (updated == original.Status)
            {
                Console.WriteLine("The mark is already set to that status.");
                continue;
            }

            var saved = attendance.CorrectMark(user, session.Id,
                new AttendanceMark(original.Student.Id, original.Status), updated.Value);
            Console.WriteLine(saved
                ? "Attendance mark updated."
                : "This mark changed or is no longer available. Check the refreshed list.");
        }
    }

    private static string Describe(SavedAttendanceSession session) =>
        $"{session.Date:yyyy-MM-dd} | {session.Course} | {session.LecturerName} | {session.Department} | {session.Level}";

    private static int? ReadSelection(string prompt, int count)
    {
        // only accept numbers that are shown in the current list
        while (true)
        {
            Console.Write(prompt);
            var input = Console.ReadLine()?.Trim();
            if (string.IsNullOrEmpty(input)) return null;
            if (int.TryParse(input, out var number) && number >= 1 && number <= count)
            {
                return number - 1;
            }
            Console.WriteLine("Enter a number from the list.");
        }
    }
}
