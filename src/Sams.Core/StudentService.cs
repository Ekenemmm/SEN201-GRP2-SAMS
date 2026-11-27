namespace Sams.Core;

public sealed class StudentService(IStudentRepository students, TimeProvider clock)
{
    private static readonly TimeSpan ArchiveWindow = TimeSpan.FromDays(30);

    // clear expired records before showing the roster to an admin
    public IReadOnlyList<Student> List()
    {
        PurgeExpired();
        return students.List();
    }

    // clear expired records before checking if the matric number is taken
    public StudentSaveResult Add(StudentDetails details)
    {
        PurgeExpired();
        return students.Add(Validate(details));
    }

    public StudentSaveResult Edit(long id, StudentDetails details)
    {
        PurgeExpired();
        return students.Edit(id, Validate(details));
    }

    // save the archive time so each student gets their own 30 day window
    public bool Archive(long id) => students.Archive(id, clock.GetUtcNow());

    public bool Restore(long id)
    {
        // use the same cutoff for cleanup and the restore check
        var cutoff = clock.GetUtcNow() - ArchiveWindow;
        students.DeleteExpired(cutoff);
        return students.Restore(id, cutoff);
    }

    public void PurgeExpired() => students.DeleteExpired(clock.GetUtcNow() - ArchiveWindow);

    private static StudentDetails Validate(StudentDetails details)
    {
        // check the fields here too so other callers follow the same rules
        ArgumentException.ThrowIfNullOrWhiteSpace(details.Name);
        ArgumentException.ThrowIfNullOrWhiteSpace(details.MatricNumber);
        ArgumentException.ThrowIfNullOrWhiteSpace(details.Department);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(details.Level);

        return details with
        {
            Name = details.Name.Trim(),
            MatricNumber = details.MatricNumber.Trim(),
            Department = details.Department.Trim()
        };
    }
}
