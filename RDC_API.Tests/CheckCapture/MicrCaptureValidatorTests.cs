using FluentAssertions;
using NUnit.Framework;
using RDC_API.Application.CheckCapture;

namespace RDC_API.Tests.CheckCapture;

[TestFixture]
public sealed class MicrCaptureValidatorTests
{
    [Test]
    public void Validate_ValidMicr_ReturnsSuccess()
    {
        var micr = new MicrCaptureData
        {
            RoutingNumber = "121000248",
            AccountNumber = "1234567890",
            CheckNumber = "1001",
            Amount = 250.00m,
            ExternalProcessingCode = null
        };

        var result = MicrCaptureValidator.Validate(micr);

        result.IsSuccess.Should().BeTrue();
    }

    [Test]
    public void Validate_InvalidRouting_ReturnsInvalid()
    {
        var micr = new MicrCaptureData
        {
            RoutingNumber = "12100024",
            AccountNumber = "1",
            CheckNumber = "1",
            Amount = 1m
        };

        var result = MicrCaptureValidator.Validate(micr);

        result.IsSuccess.Should().BeFalse();
        result.ValidationErrors.Should().Contain(e => e.Identifier == nameof(MicrCaptureData.RoutingNumber));
    }

    [Test]
    public void Validate_EpcInvalid_ReturnsInvalid()
    {
        var micr = new MicrCaptureData
        {
            RoutingNumber = "121000248",
            AccountNumber = "1",
            CheckNumber = "1",
            Amount = 1m,
            ExternalProcessingCode = "9"
        };

        var result = MicrCaptureValidator.Validate(micr);

        result.IsSuccess.Should().BeFalse();
    }
}
