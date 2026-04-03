using System.Linq;
using System.Text;
using NUnit.Framework;
using RDC_API.Application.Wfed.Validation;
using RDC_API.Infrastructure.Wfed.TestTransmission;

namespace RDC_API.Tests.Wfed;

[TestFixture]
public sealed class WfedMinimalIclBuilderTests
{
    [Test]
    public void Build_sample_pngs_produces_icl_and_valid_type01()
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

        Assert.That(frontTiff.Length, Is.GreaterThan(500));
        Assert.That(rearTiff.Length, Is.GreaterThan(500));

        var icl = WfedMinimalIclFileBuilder.Build(frontTiff, rearTiff, new DateOnly(2026, 4, 1));
        Assert.That(icl.Length, Is.GreaterThan(frontTiff.Length + rearTiff.Length));

        var ascii = Encoding.ASCII;
        var header = ascii.GetString(icl.AsSpan(0, 80));
        var result = WfedX937FixedRecordValidator.ValidateFileHeader(header);
        Assert.That(result.IsSuccess, Is.True, () => string.Join("; ", result.ValidationErrors.Select(e => e.ErrorMessage)));

        Assert.That(WfedX937FixedRecordValidator.ValidateCashLetterHeader(ascii.GetString(icl.AsSpan(80, 80))).IsSuccess, Is.True);
        Assert.That(WfedX937FixedRecordValidator.ValidateBundleHeader(ascii.GetString(icl.AsSpan(160, 80))).IsSuccess, Is.True);
        Assert.That(WfedX937FixedRecordValidator.ValidateCreditRecord(ascii.GetString(icl.AsSpan(240, 80))).IsSuccess, Is.True);
        Assert.That(WfedX937FixedRecordValidator.ValidateCheckDetail(ascii.GetString(icl.AsSpan(320, 80))).IsSuccess, Is.True);
        Assert.That(WfedX937FixedRecordValidator.ValidateImageViewDetail(ascii.GetString(icl.AsSpan(400, 80))).IsSuccess, Is.True);

        const int type52HeaderLength = 117;
        var first52Len = type52HeaderLength + frontTiff.Length;
        var second50Offset = 480 + first52Len;
        Assert.That(WfedX937FixedRecordValidator.ValidateImageViewDetail(ascii.GetString(icl.AsSpan(second50Offset, 80))).IsSuccess, Is.True);
        var second52Len = type52HeaderLength + rearTiff.Length;
        var bundle70Offset = second50Offset + 80 + second52Len;
        Assert.That(WfedX937FixedRecordValidator.ValidateBundleControl(ascii.GetString(icl.AsSpan(bundle70Offset, 80))).IsSuccess, Is.True);
        Assert.That(WfedX937FixedRecordValidator.ValidateCashLetterControl(ascii.GetString(icl.AsSpan(bundle70Offset + 80, 80))).IsSuccess, Is.True);
        Assert.That(WfedX937FixedRecordValidator.ValidateFileControl(ascii.GetString(icl.AsSpan(bundle70Offset + 160, 80))).IsSuccess, Is.True);

        Assert.That(WfedX937FixedRecordValidator.ValidateImageViewData52(icl.AsSpan(480, first52Len)).IsSuccess, Is.True);
    }

    [Test]
    public void Build_two_property_pngs_produces_icl_with_two_credits_and_valid_controls()
    {
        var solutionRelative = Path.Combine(
            AppContext.BaseDirectory,
            "..", "..", "..", "..",
            "RDC_API.Api", "TestData", "Wfed");
        var aFront = Path.GetFullPath(Path.Combine(solutionRelative, "sample-check-front.png"));
        var aRear = Path.GetFullPath(Path.Combine(solutionRelative, "sample-check-rear.png"));
        var bFront = Path.GetFullPath(Path.Combine(solutionRelative, "sample-check-property2-front.png"));
        var bRear = Path.GetFullPath(Path.Combine(solutionRelative, "sample-check-property2-rear.png"));

        Assert.That(File.Exists(bFront), Is.True, $"Missing {bFront}");
        Assert.That(File.Exists(bRear), Is.True, $"Missing {bRear}");

        var tAf = WfedSampleImageConverter.ConvertToWfedTiff(File.ReadAllBytes(aFront));
        var tAr = WfedSampleImageConverter.ConvertToWfedTiff(File.ReadAllBytes(aRear));
        var tBf = WfedSampleImageConverter.ConvertToWfedTiff(File.ReadAllBytes(bFront));
        var tBr = WfedSampleImageConverter.ConvertToWfedTiff(File.ReadAllBytes(bRear));

        var icl = WfedMinimalIclFileBuilder.BuildTwoProperties(tAf, tAr, tBf, tBr, new DateOnly(2026, 4, 1));
        var ascii = Encoding.ASCII;

        Assert.That(WfedX937FixedRecordValidator.ValidateFileHeader(ascii.GetString(icl.AsSpan(0, 80))).IsSuccess, Is.True);
        Assert.That(WfedX937FixedRecordValidator.ValidateCreditRecord(ascii.GetString(icl.AsSpan(240, 80))).IsSuccess, Is.True);
        Assert.That(WfedX937FixedRecordValidator.ValidateCheckDetail(ascii.GetString(icl.AsSpan(320, 80))).IsSuccess, Is.True);

        const int type52HeaderLength = 117;
        var len52Af = type52HeaderLength + tAf.Length;
        var len52Ar = type52HeaderLength + tAr.Length;
        var second61Offset = 480 + len52Af + 80 + len52Ar;
        var second25Offset = second61Offset + 80;

        Assert.That(WfedX937FixedRecordValidator.ValidateCreditRecord(ascii.GetString(icl.AsSpan(second61Offset, 80))).IsSuccess, Is.True);
        Assert.That(WfedX937FixedRecordValidator.ValidateCheckDetail(ascii.GetString(icl.AsSpan(second25Offset, 80))).IsSuccess, Is.True);

        var len52Bf = type52HeaderLength + tBf.Length;
        var len52Br = type52HeaderLength + tBr.Length;
        // After second type 25: type 50 (front), type 52, type 50 (rear), type 52 — include both type 50 records (80 bytes each).
        var bundle70Offset = second25Offset + 160 + len52Bf + 80 + len52Br;

        Assert.That(WfedX937FixedRecordValidator.ValidateBundleControl(ascii.GetString(icl.AsSpan(bundle70Offset, 80))).IsSuccess, Is.True);
        Assert.That(WfedX937FixedRecordValidator.ValidateCashLetterControl(ascii.GetString(icl.AsSpan(bundle70Offset + 80, 80))).IsSuccess, Is.True);
        Assert.That(WfedX937FixedRecordValidator.ValidateFileControl(ascii.GetString(icl.AsSpan(bundle70Offset + 160, 80))).IsSuccess, Is.True);

        var fc = ascii.GetString(icl.AsSpan(bundle70Offset + 160, 80));
        Assert.That(fc.Substring(16, 8), Is.EqualTo("00000004"), "Four items (two type 61 + two type 25).");
    }

    /// <summary>Run manually to refresh committed <c>.tif</c> assets: <c>dotnet test --filter Regenerate_committed_tiff_assets</c></summary>
    [Test]
    [Explicit]
    public void Regenerate_committed_tiff_assets()
    {
        var solutionRelative = Path.Combine(
            AppContext.BaseDirectory,
            "..", "..", "..", "..",
            "RDC_API.Api", "TestData", "Wfed");
        var dir = Path.GetFullPath(solutionRelative);
        var frontPng = Path.Combine(dir, "sample-check-front.png");
        var rearPng = Path.Combine(dir, "sample-check-rear.png");
        var p2Front = Path.Combine(dir, "sample-check-property2-front.png");
        var p2Rear = Path.Combine(dir, "sample-check-property2-rear.png");

        File.WriteAllBytes(Path.Combine(dir, "sample-check-front.tif"), WfedSampleImageConverter.ConvertToWfedTiff(File.ReadAllBytes(frontPng)));
        File.WriteAllBytes(Path.Combine(dir, "sample-check-rear.tif"), WfedSampleImageConverter.ConvertToWfedTiff(File.ReadAllBytes(rearPng)));
        File.WriteAllBytes(Path.Combine(dir, "sample-check-property2-front.tif"), WfedSampleImageConverter.ConvertToWfedTiff(File.ReadAllBytes(p2Front)));
        File.WriteAllBytes(Path.Combine(dir, "sample-check-property2-rear.tif"), WfedSampleImageConverter.ConvertToWfedTiff(File.ReadAllBytes(p2Rear)));
    }
}
