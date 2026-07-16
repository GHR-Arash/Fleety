using System.Security.Cryptography;
using Fleety.Application.Fleet;

namespace Fleety.Infrastructure.Fleet;

public sealed class TrackingDeviceSecretService : ITrackingDeviceSecretService
{
    private const int SecretByteLength = 32;
    private const int SaltByteLength = 16;
    private const int HashByteLength = 32;
    private const int Iterations = 100_000;

    public string GenerateSecret()
    {
        var bytes = RandomNumberGenerator.GetBytes(SecretByteLength);
        return $"fld_{Convert.ToBase64String(bytes).Replace('+', '-').Replace('/', '_').TrimEnd('=')}";
    }

    public string HashSecret(string plaintextSecret)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(plaintextSecret);

        var salt = RandomNumberGenerator.GetBytes(SaltByteLength);
        var hash = Rfc2898DeriveBytes.Pbkdf2(
            plaintextSecret,
            salt,
            Iterations,
            HashAlgorithmName.SHA256,
            HashByteLength);

        return string.Join(
            '$',
            "pbkdf2-sha256",
            Iterations.ToString(System.Globalization.CultureInfo.InvariantCulture),
            Convert.ToBase64String(salt),
            Convert.ToBase64String(hash));
    }

    public bool VerifySecret(string plaintextSecret, string secretHash)
    {
        if (string.IsNullOrWhiteSpace(plaintextSecret)
            || string.IsNullOrWhiteSpace(secretHash))
        {
            return false;
        }

        var parts = secretHash.Split('$');
        if (parts.Length != 4
            || parts[0] != "pbkdf2-sha256"
            || !int.TryParse(parts[1], out var iterations)
            || iterations <= 0)
        {
            return false;
        }

        try
        {
            var salt = Convert.FromBase64String(parts[2]);
            var expectedHash = Convert.FromBase64String(parts[3]);
            var actualHash = Rfc2898DeriveBytes.Pbkdf2(
                plaintextSecret,
                salt,
                iterations,
                HashAlgorithmName.SHA256,
                expectedHash.Length);

            return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
        }
        catch (FormatException)
        {
            return false;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }
}
