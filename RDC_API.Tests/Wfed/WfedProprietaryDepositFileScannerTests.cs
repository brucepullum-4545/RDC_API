using System.Text;
using NUnit.Framework;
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
    public void Validate_truncated_file_fails_without_infinite_loop()
    {
        var bad = Encoding.ASCII.GetBytes("01" + new string(' ', 40));
        var result = WfedProprietaryDepositFileScanner.Validate(bad, "trunc");
        Assert.That(result.IsSuccess, Is.False);
    }
}
