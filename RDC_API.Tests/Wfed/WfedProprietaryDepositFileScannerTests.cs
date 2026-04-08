using System.Text;
using NUnit.Framework;
using RDC_API.Application.Wfed.Batch;
using RDC_API.Infrastructure.Wfed;
using RDC_API.Infrastructure.Wfed.TestTransmission;

namespace RDC_API.Tests.Wfed;

[TestFixture]
public sealed class WfedProprietaryDepositFileScannerTests
{
    [Test]
    public void Validate_minimal_icl_from_test_builder_succeeds()
    {
        var solutionRelative = Path.Combine(
            AppContext.BaseDirectory,
            "..", "..", "..", "..",
            "RDC_API.Api", "TestData", "Wfed");
        var frontPng = Path.GetFullPath(Path.Combine(solutionRelative, "sample-check-front.png"));
        var rearPng = Path.GetFullPath(Path.Combine(solutionRelative, "sample-check-rear.png"));

        Assert.That(File.Exists(frontPng), Is.True, $"Missing {frontPng}");
        Assert.That(File.Exists(rearPng), Is.True, $"Missing {rearPng}");

        var frontTiff = WfedSampleImageConverter.ConvertToWfedTiff(File.ReadAllBytes(frontPng));
        var rearTiff = WfedSampleImageConverter.ConvertToWfedTiff(File.ReadAllBytes(rearPng));

        var icl = WfedMinimalIclFileBuilder.Build(frontTiff, rearTiff, new DateOnly(2026, 4, 1));
        var result = WfedProprietaryDepositFileScanner.Validate(icl, "minimal-icl");

        Assert.That(result.IsSuccess, Is.True, () => string.Join("; ", result.ValidationErrors?.Select(e => e.ErrorMessage) ?? []));
    }

    [Test]
    public void BuildNightlyCombined_two_deposits_two_sites_passes_scanner()
    {
        var solutionRelative = Path.Combine(
            AppContext.BaseDirectory,
            "..", "..", "..", "..",
            "RDC_API.Api", "TestData", "Wfed");
        var frontPng = Path.GetFullPath(Path.Combine(solutionRelative, "sample-check-front.png"));
        var rearPng = Path.GetFullPath(Path.Combine(solutionRelative, "sample-check-rear.png"));
        var frontTiff = WfedSampleImageConverter.ConvertToWfedTiff(File.ReadAllBytes(frontPng));
        var rearTiff = WfedSampleImageConverter.ConvertToWfedTiff(File.ReadAllBytes(rearPng));
        var bd = new DateOnly(2026, 4, 1);

        var d1 = new WfedQueuedDepositDetail(
            1,
            10001,
            bd,
            "121000248",
            "9876543210",
            "1001",
            44.99m,
            "01234567890123456",
            "p1/f.tif",
            "p1/r.tif",
            "ab",
            1,
            null);
        var d2 = new WfedQueuedDepositDetail(
            2,
            10002,
            bd,
            "322271627",
            "1122334455",
            "2002",
            125.00m,
            "09876543210987654",
            "p2/f.tif",
            "p2/r.tif",
            "cd",
            1,
            null);

        var icl = WfedMinimalIclFileBuilder.BuildNightlyCombined(
            new (WfedQueuedDepositDetail Detail, byte[] FrontTiff, byte[] RearTiff)[]
            {
                (d1, frontTiff, rearTiff),
                (d2, frontTiff, rearTiff),
            },
            bd);

        var result = WfedProprietaryDepositFileScanner.Validate(icl, "nightly-combined");
        Assert.That(result.IsSuccess, Is.True, () => string.Join("; ", result.ValidationErrors?.Select(e => e.ErrorMessage) ?? []));
    }

    [Test]
    public void Validate_truncated_file_fails_without_infinite_loop()
    {
        var bad = Encoding.ASCII.GetBytes("01" + new string(' ', 40));
        var result = WfedProprietaryDepositFileScanner.Validate(bad, "trunc");
        Assert.That(result.IsSuccess, Is.False);
    }
}
