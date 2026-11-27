namespace Sams.Core;

// the roster only needs the student details shown during roll call
public sealed record RollCallStudent(long Id, string Name, string MatricNumber);
public sealed record AttendanceRoster(string Course, string Department, int Level,
    IReadOnlyList<RollCallStudent> Students);

public enum AttendanceStatus { Present, Absent }
public sealed record AttendanceMark(long StudentId, AttendanceStatus Status);
public enum AttendanceSaveResult { Saved, DateAlreadyRecorded, RosterChanged }

// show the original course details with the person who recorded the session
public sealed record SavedAttendanceSession(long Id, DateOnly Date, string LecturerName,
    string Course, string Department, int Level);

public sealed record SavedAttendanceMark(RollCallStudent Student, AttendanceStatus Status);

public interface IAttendanceRepository
{
    AttendanceRoster? GetRoster(long lecturerId);
    bool HasSession(long lecturerId, DateOnly date);
    IReadOnlyList<SavedAttendanceSession> ListSessions(long? lecturerId);
    IReadOnlyList<SavedAttendanceMark> ListMarks(long sessionId, long? lecturerId);
    bool CorrectMark(long sessionId, long? lecturerId, AttendanceMark original, AttendanceStatus updated);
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

    public IReadOnlyList<SavedAttendanceSession> ListSessions(SignedInUser user) =>
        attendance.ListSessions(GetSessionScope(user));

    public IReadOnlyList<SavedAttendanceMark> ListMarks(SignedInUser user, long sessionId) =>
        attendance.ListMarks(sessionId, GetSessionScope(user));

    public bool CorrectMark(SignedInUser user, long sessionId, AttendanceMark original, AttendanceStatus updated) =>
        attendance.CorrectMark(sessionId, GetSessionScope(user), original, updated);

    // admins can open all sessions and lecturers are always scoped to their own id
    private static long? GetSessionScope(SignedInUser user) =>
        user.Role == UserRole.Admin ? null : GetLecturerId(user);

    private static long GetLecturerId(SignedInUser user)
    {
        // only lecturers are allowed to start a new roll call
        if (user.Role != UserRole.Lecturer)
        {
            throw new UnauthorizedAccessException("Only a Lecturer can record attendance.");
        }

        return user.Id;
    }
}
