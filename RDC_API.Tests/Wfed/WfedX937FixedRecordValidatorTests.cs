using NUnit.Framework;
using RDC_API.Application.CheckCapture;
using RDC_API.Application.Wfed.Format;
using RDC_API.Application.Wfed.Images;
using RDC_API.Application.Wfed.Validation;

namespace RDC_API.Tests.Wfed;

[TestFixture]
public sealed class WfedX937FixedRecordValidatorTests
{
    [Test]
    public void ValidateFileHeader_Accepts_well_formed_wfed_sample()
    {
        var orig = new string('O', 18);
        var line = $"0103P121000248123456789202604011430N{WfedWellKnownValues.ImmediateDestinationName}{orig}1US     ";
        Assert.That(line.Length, Is.EqualTo(80));

        var result = WfedX937FixedRecordValidator.ValidateFileHeader(line);
        Assert.That(result.IsSuccess, Is.True);
    }

    [Test]
    public void ValidateCheckDetail_Rejects_invalid_epc_for_wfed()
    {
        var line = new string(' ', 80);
        var chars = line.ToCharArray();
        chars[0] = '2';
        chars[1] = '5';
        chars[17] = 'X';
        line = new string(chars);

        var result = WfedX937FixedRecordValidator.ValidateCheckDetail(line);
        Assert.That(result.IsSuccess, Is.False);
    }

    [Test]
    public void ValidateImageViewDetail_WfedTiff_requires_00_00()
    {
        var line = new string(' ', 80);
        var c = line.ToCharArray();
        c[0] = '5';
        c[1] = '0';
        c[2] = '1';
        "123456789".AsSpan().CopyTo(c.AsSpan(3));
        "20260401".AsSpan().CopyTo(c.AsSpan(12));
        c[20] = '0';
        c[21] = '0';
        c[22] = '0';
        c[23] = '0';
        "0001234".AsSpan().CopyTo(c.AsSpan(24));
        c[31] = '0';
        c[32] = '0';
        c[33] = '0';
        c[34] = '0';
        c[56] = '0';
        line = new string(c);

        var result = WfedX937FixedRecordValidator.ValidateImageViewDetail(line, requireWfedTiffGroup4: true);
        Assert.That(result.IsSuccess, Is.True);
    }
}

[TestFixture]
public sealed class WfedAppendixBValidationTests
{
    [Test]
    public void ValidateDecodedSide_Rejects_wrong_dpi()
    {
        var side = new WfedAppendixBDecodedSide(
            IsFront: true,
            CompressedSizeBytes: 1000,
            BitsPerPixel: 1,
            IsCcittGroup4Compression: true,
            Dpi: 300,
            WidthPixels: 1200,
            HeightPixels: 600);

        var result = WfedAppendixBValidation.ValidateDecodedSide(side, CheckCaptureOptions.WfedDefaults);
        Assert.That(result.IsSuccess, Is.False);
    }
}
