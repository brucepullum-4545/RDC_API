using Ardalis.Result;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using NUnit.Framework;
using RDC_API.Application.CheckCapture;
using RDC_API.Application.Wfed.Banking;
using RDC_API.Application.Wfed.Images;

namespace RDC_API.Tests.CheckCapture;

[TestFixture]
public sealed class CheckCaptureValidationServiceTests
{
    [Test]
    public async Task ValidateAndRegisterAsync_DuplicateImages_ReturnsConflict()
    {
        var policy = new Mock<ICheckCapturePolicy>(MockBehavior.Strict);
        policy
            .Setup(p => p.GetAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(CheckCaptureOptions.WfedDefaults);

        var resolver = new Mock<IPropertyDepositAccountResolver>(MockBehavior.Strict);
        resolver
            .Setup(r => r.ResolveAsync(
                It.IsAny<string>(),
                It.IsAny<int>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success("12345678901234567"));

        var images = new Mock<ICheckImageFormatValidator>(MockBehavior.Strict);
        images.Setup(i => i.ValidateFrontImageAsync(It.IsAny<byte[]>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success());
        images.Setup(i => i.ValidateRearImageAsync(It.IsAny<byte[]>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success());

        var storage = new Mock<ICheckImageStorage>(MockBehavior.Strict);
        storage
            .Setup(s => s.SaveAsync(
                It.IsAny<int>(),
                It.IsAny<string>(),
                It.IsAny<Guid>(),
                It.IsAny<byte[]>(),
                It.IsAny<byte[]>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new StoredCheckImagePaths("properties/1/loc/g/front.tif", "properties/1/loc/g/rear.tif"));
        storage
            .Setup(s => s.TryDeleteAsync(It.IsAny<StoredCheckImagePaths>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var bankingDate = new Mock<IWfedBankingDateResolver>(MockBehavior.Strict);
        bankingDate
            .Setup(b => b.ResolveBankingDateForCaptureUtc(It.IsAny<DateTime>()))
            .Returns(new DateOnly(2026, 4, 1));

        var converter = new Mock<IWfedCheckImageToTiffConverter>(MockBehavior.Loose);

        var repo = new Mock<ICheckCaptureSubmissionRepository>(MockBehavior.Strict);
        repo
            .Setup(r => r.PrecheckActiveMicrDuplicateAsync(It.IsAny<MicrCaptureData>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success());
        repo
            .Setup(r => r.PrecheckActiveImageDuplicateAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success());
        repo.SetupSequence(r => r.TryEnqueueAsync(
                It.IsAny<CheckCapturePayload>(),
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<StoredCheckImagePaths>(),
                It.IsAny<DateOnly>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success((1L, Guid.NewGuid())))
            .ReturnsAsync(Result<(long, Guid)>.Conflict("Duplicate submission."));

        var sut = new CheckCaptureValidationService(
            policy.Object,
            resolver.Object,
            images.Object,
            converter.Object,
            storage.Object,
            repo.Object,
            bankingDate.Object,
            NullLogger<CheckCaptureValidationService>.Instance);

        // TIFF little-endian magic (II) so normalization treats bytes as TIFF and uses the validator mock (not the converter).
        var payload = CreatePayload(front: [0x49, 0x49, 0x2A, 0x00, 0x01], rear: [0x49, 0x49, 0x2A, 0x00, 0x02]);

        var first = await sut.ValidateAndRegisterAsync(payload, CancellationToken.None);
        var second = await sut.ValidateAndRegisterAsync(payload, CancellationToken.None);

        first.IsSuccess.Should().BeTrue();
        second.Status.Should().Be(ResultStatus.Conflict);
    }

    private static CheckCapturePayload CreatePayload(byte[] front, byte[] rear) => new()
    {
        CapturedByEmployeeId = "42",
        PropertyLocationId = "loc",
        SiteId = 1,
        EmployeeId = 42,
        AccountOrderItemId = 0,
        DeviceId = "device",
        AppVersion = "1.0",
        IpAddress = "127.0.0.1",
        ProvidedCreditAccountNumber = "12345678901234567",
        Micr = new MicrCaptureData
        {
            RoutingNumber = "121000248",
            AccountNumber = "1",
            CheckNumber = "1",
            Amount = 10m
        },
        FrontImageTiff = front,
        RearImageTiff = rear
    };
}
