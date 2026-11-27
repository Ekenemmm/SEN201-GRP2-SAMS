namespace Sams.Core;

// the roster only needs the student details shown during roll call
public sealed record RollCallStudent(long Id, string Name, string MatricNumber);
public sealed record AttendanceRoster(string Course, string Department, int Level,
    IReadOnlyList<RollCallStudent> Students);

public enum AttendanceStatus { Present, Absent }
public sealed record AttendanceMark(long StudentId, AttendanceStatus Status);
public enum AttendanceSaveResult { Saved, DateAlreadyRecorded, RosterChanged }

public interface IAttendanceRepository
{
    AttendanceRoster? GetRoster(long lecturerId);
    bool HasSession(long lecturerId, DateOnly date);
    AttendanceSaveResult Save(long lecturerId, DateOnly date, IReadOnlyList<AttendanceMark> marks);
}

public sealed class AttendanceService(IAttendanceRepository attendance)
{
    // always use the id from the signed-in account when loading or saving
    public AttendanceRoster? GetRoster(SignedInUser lecturer) =>
        attendance.GetRoster(GetLecturerId(lecturer));

    public bool HasSession(SignedInUser lecturer, DateOnly date) =>
        attendance.HasSession(GetLecturerId(lecturer), date);

    public AttendanceSaveResult Save(SignedInUser lecturer, DateOnly date, IReadOnlyList<AttendanceMark> marks) =>
        attendance.Save(GetLecturerId(lecturer), date, marks);

    private static long GetLecturerId(SignedInUser user)
    {
        // admins will get a separate correction flow for saved sessions
        if (user.Role != UserRole.Lecturer)
        {
            throw new UnauthorizedAccessException("Only a Lecturer can record attendance.");
        }

        return user.Id;
    }
}
