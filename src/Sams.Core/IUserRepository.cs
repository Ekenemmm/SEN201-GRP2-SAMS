namespace Sams.Core;

// roles stored in the users table
public enum UserRole { Admin, Lecturer }

// account data used by the login check
public sealed record UserAccount(long Id, string Username, string PasswordHash, UserRole Role);

// only the auth service issues a signed-in user after checking the password
public sealed class SignedInUser
{
    internal SignedInUser(long id, string username, UserRole role)
    {
        Id = id;
        Username = username;
        Role = role;
    }

    public long Id { get; }
    public string Username { get; }
    public UserRole Role { get; }
}

// keep the teaching assignment together with the lecturer details
public sealed record LecturerDetails(string Name, string Course, string Department, int Level);

// lets auth work with user records without knowing how sqlite stores them
public interface IUserRepository
{
    bool HasUsers();
    bool TryCreateFirstAdmin(string username, string passwordHash);
    bool TryCreateLecturer(string username, string passwordHash, LecturerDetails details);
    UserAccount? FindByUsername(string username);
}
