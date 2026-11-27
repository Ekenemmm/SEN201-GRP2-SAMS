namespace Sams.Core;

// keep the student id stable even if the matric number changes
public sealed record Student(long Id, StudentDetails Details, DateTimeOffset? ArchivedAt);

// these are the fields an admin can enter or change
public sealed record StudentDetails(string Name, string MatricNumber, string Department, int Level);

public enum StudentSaveResult
{
    Saved,
    DuplicateMatricNumber,
    Unavailable
}

// the console works with these operations instead of writing sql
public interface IStudentRepository
{
    IReadOnlyList<Student> List();
    StudentSaveResult Add(StudentDetails details);
    StudentSaveResult Edit(long id, StudentDetails details);
    bool Archive(long id, DateTimeOffset now);
    bool Restore(long id, DateTimeOffset cutoff);
    void DeleteExpired(DateTimeOffset cutoff);
}
