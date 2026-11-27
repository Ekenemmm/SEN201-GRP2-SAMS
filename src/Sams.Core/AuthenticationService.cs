using System.Security.Cryptography;

namespace Sams.Core;

public sealed class AuthenticationService(IUserRepository users)
{
    // pbkdf2 repeats the hash work to slow down password guessing
    private const int Iterations = 600_000;
    public const int MinimumPasswordLength = 12;

    // the setup prompt only applies to an empty user table
    public bool NeedsFirstAdmin() => !users.HasUsers();

    // check the inputs here too in case another caller skips the prompts
    public bool TryCreateFirstAdmin(string username, string password)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(username);
        ArgumentNullException.ThrowIfNull(password);

        if (password.Length < MinimumPasswordLength)
        {
            throw new ArgumentException("Password is too short.", nameof(password));
        }

        // use a fresh salt and keep the hash settings with the result
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = DeriveHash(password, salt, Iterations);
        var storedHash = $"pbkdf2-sha256:{Iterations}:{Convert.ToBase64String(salt)}:{Convert.ToBase64String(hash)}";
        return users.TryCreateFirstAdmin(username.Trim(), storedHash);
    }

    // look up the account and return it only if the password matches
    public UserAccount? SignIn(string username, string password)
    {
        var account = users.FindByUsername(username.Trim());
        return account is not null && Verify(password, account.PasswordHash) ? account : null;
    }

    private static bool Verify(string password, string storedHash)
    {
        // check the stored format and cap the amount of hash work
        var parts = storedHash.Split(':');
        if (parts.Length != 4 || parts[0] != "pbkdf2-sha256" ||
            !int.TryParse(parts[1], out var iterations) || iterations < 1 || iterations > 2_000_000)
        {
            return false;
        }

        try
        {
            // decode the stored values and compare hashes in fixed time
            var salt = Convert.FromBase64String(parts[2]);
            var hash = Convert.FromBase64String(parts[3]);
            return salt.Length == 16 && hash.Length == 32 &&
                CryptographicOperations.FixedTimeEquals(hash, DeriveHash(password, salt, iterations));
        }
        // treat a broken hash as a failed login
        catch (FormatException)
        {
            return false;
        }
    }

    // use the same hash func for setup and sign-in
    private static byte[] DeriveHash(string password, byte[] salt, int iterations) =>
        Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, 32);
}
