using Fleety.Infrastructure.Fleet;

namespace Fleety.Infrastructure.Tests.Fleet;

public sealed class TrackingDeviceSecretServiceTests
{
    [Fact]
    public void VerifySecret_ReturnsTrueForMatchingSecret()
    {
        var service = new TrackingDeviceSecretService();
        var secret = service.GenerateSecret();
        var hash = service.HashSecret(secret);

        Assert.True(service.VerifySecret(secret, hash));
    }

    [Fact]
    public void VerifySecret_ReturnsFalseForInvalidSecret()
    {
        var service = new TrackingDeviceSecretService();
        var hash = service.HashSecret("correct");

        Assert.False(service.VerifySecret("incorrect", hash));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-a-hash")]
    [InlineData("pbkdf2-sha256$bad$not-base64$also-bad")]
    public void VerifySecret_ReturnsFalseForMalformedHashes(string hash)
    {
        var service = new TrackingDeviceSecretService();

        Assert.False(service.VerifySecret("secret", hash));
    }
}
