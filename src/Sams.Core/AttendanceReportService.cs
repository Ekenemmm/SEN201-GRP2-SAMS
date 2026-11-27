namespace Sams.Core;

// keep the counts with the row so the console and csv can show the same result
public sealed record AttendanceReportRow(string MatricNumber, string StudentName, string Department,
    int Level, string Course, string Lecturer, long PresentDays, long RecordedDates)
{
    public decimal? Percentage => RecordedDates == 0 ? null : 100m * PresentDays / RecordedDates;
}

public interface IAttendanceReportRepository
{
    IReadOnlyList<AttendanceReportRow> ReadSummary();
}

public sealed class AttendanceReportService(IAttendanceReportRepository reports, StudentService students)
{
    public IReadOnlyList<AttendanceReportRow> GetSummary(SignedInUser user)
    {
        // check the role here as well as in the menu
        if (user.Role != UserRole.Admin)
        {
            throw new UnauthorizedAccessException("Only an Admin can view attendance reports.");
        }

        // remove students whose archive window has ended before building the report
        students.PurgeExpired();
        return reports.ReadSummary();
    }
}
