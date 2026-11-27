namespace Sams.Core;

// roles stored in the users table
public enum UserRole { Admin, Lecturer }

// account data used by the login check
public sealed record UserAccount(string Username, string PasswordHash, UserRole Role);

// lets auth work with user records without knowing how sqlite stores them
public interface IUserRepository
{
    bool HasUsers();
    bool TryCreateFirstAdmin(string username, string passwordHash);
    UserAccount? FindByUsername(string username);
}
