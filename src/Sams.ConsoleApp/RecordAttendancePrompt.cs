using System.Globalization;
using Sams.Core;

namespace Sams.ConsoleApp;

internal sealed class RecordAttendancePrompt(AttendanceService attendance, SavedAttendanceMenu savedAttendance)
{
    public void Run(SignedInUser lecturer)
    {
        // use the lecturer's saved course every time they take attendance
        var roster = attendance.GetRoster(lecturer);
        if (roster is null)
        {
            Console.WriteLine("No course is assigned to your account.");
            return;
        }

        Console.WriteLine($"\nRecord attendance for {roster.Course} | {roster.Department} | {roster.Level}");
        var date = ReadDate(lecturer);
        if (date is null) return;
        if (roster.Students.Count == 0)
        {
            Console.WriteLine("No active students match your course's department and level.");
            return;
        }

        // collect all the marks before writing anything to the db
        var marks = new List<AttendanceMark>();
        foreach (var student in roster.Students)
        {
            var status = ReadMark(student);
            if (status is null)
            {
                Console.WriteLine("Attendance cancelled. No marks were saved.");
                return;
            }
            marks.Add(new AttendanceMark(student.Id, status.Value));
        }

        var result = attendance.Save(lecturer, date.Value, marks);
        Console.WriteLine(result switch
        {
            AttendanceSaveResult.Saved => $"Attendance saved for {marks.Count} student(s).",
            AttendanceSaveResult.DateAlreadyRecorded => "You already recorded attendance for this date.",
            _ => "The roster changed while you were taking attendance. Start again to load the current roster."
        });
    }

    private DateOnly? ReadDate(SignedInUser lecturer)
    {
        // retry invalid dates and open saved marks when the date already exists
        while (true)
        {
            Console.Write("Attendance date (yyyy-MM-dd, blank to go back): ");
            var input = Console.ReadLine()?.Trim();
            if (string.IsNullOrEmpty(input)) return null;

            if (!DateOnly.TryParseExact(input, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var date))
            {
                Console.WriteLine("Enter a valid date in yyyy-MM-dd format.");
                continue;
            }

            if (!attendance.HasSession(lecturer, date)) return date;
            Console.WriteLine("Attendance for this date is already saved.");
            savedAttendance.OpenDate(lecturer, date);
            return null;
        }
    }

    internal static AttendanceStatus? ReadMark(RollCallStudent student)
    {
        // only move to the next student after getting a p or an a
        while (true)
        {
            Console.Write($"{student.Name} ({student.MatricNumber}) [P/A, /cancel to go back]: ");
            switch (Console.ReadLine()?.Trim().ToUpperInvariant())
            {
                case "P":
                    return AttendanceStatus.Present;
                case "A":
                    return AttendanceStatus.Absent;
                case "/CANCEL":
                case null:
                    return null;
                default:
                    Console.WriteLine("Enter P for Present or A for Absent.");
                    break;
            }
        }
    }
}
