namespace Fleety.Application.Fleet;

public interface ITrackingDeviceSecretService
{
    string GenerateSecret();

    string HashSecret(string plaintextSecret);

    bool VerifySecret(string plaintextSecret, string secretHash);
}
