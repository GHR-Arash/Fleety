using Fleety.Ingestion.Http;

namespace Fleety.Ingestion.Tests.Http;

public sealed class HttpTelemetryValidatorTests
{
    private static readonly DateTimeOffset Now = new(2026, 7, 14, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Validate_ReturnsNullForValidRequest()
    {
        var result = new HttpTelemetryValidator().Validate(ValidRequest(), "message-1", Now);

        Assert.Null(result);
    }

    [Fact]
    public void Validate_ReturnsBadRequestForMissingRequiredHeadersOrFields()
    {
        var validator = new HttpTelemetryValidator();

        Assert.Equal(
            TelemetryIngestionStatus.BadRequest,
            validator.Validate(ValidRequest(), null, Now)?.Status);
        Assert.Equal(
            TelemetryIngestionStatus.BadRequest,
            validator.Validate(ValidRequest() with { DeviceId = "" }, "message-1", Now)?.Status);
        Assert.Equal(
            TelemetryIngestionStatus.BadRequest,
            validator.Validate(ValidRequest() with { Timestamp = null }, "message-1", Now)?.Status);
    }

    [Fact]
    public void Validate_ReturnsBadRequestForNegativeScalarValues()
    {
        var validator = new HttpTelemetryValidator();

        Assert.Equal(
            TelemetryIngestionStatus.BadRequest,
            validator.Validate(ValidRequest() with { SpeedKph = -1 }, "message-1", Now)?.Status);
        Assert.Equal(
            TelemetryIngestionStatus.BadRequest,
            validator.Validate(ValidRequest() with { AccuracyMeters = -1 }, "message-1", Now)?.Status);
    }

    [Fact]
    public void Validate_ReturnsUnprocessableForImpossibleOperationalValues()
    {
        var validator = new HttpTelemetryValidator();

        Assert.Equal(
            TelemetryIngestionStatus.Unprocessable,
            validator.Validate(ValidRequest() with { Latitude = 91 }, "message-1", Now)?.Status);
        Assert.Equal(
            TelemetryIngestionStatus.Unprocessable,
            validator.Validate(ValidRequest() with { HeadingDegrees = 360 }, "message-1", Now)?.Status);
        Assert.Equal(
            TelemetryIngestionStatus.Unprocessable,
            validator.Validate(ValidRequest() with { Timestamp = Now.AddMinutes(6) }, "message-1", Now)?.Status);
    }

    private static HttpTelemetryRequest ValidRequest() =>
        new(
            "tracker-001",
            Now.AddSeconds(-30),
            35.6892,
            51.3890,
            42.5,
            87,
            1180,
            8,
            true,
            12543000,
            361200,
            82,
            Sensors: null);
}
