namespace RDC_API.Application.Wfed.TestTransmission;

/// <summary>
/// Development-only helper: builds a minimal Image Cash Letter byte stream with embedded TIFFs for layout validation.
/// </summary>
public interface IWfedTestTransmissionFileGenerator
{
    /// <summary>Builds one cash letter with a single credit, single check, front/rear images (WFED proprietary format).</summary>
    byte[] BuildSampleImageCashLetter(ReadOnlySpan<byte> frontTiff, ReadOnlySpan<byte> rearTiff, DateOnly businessDate);

    /// <summary>
    /// Builds one cash letter with <strong>two deposits</strong> (small deposit method): property A and property B each have their own type 61 credit (distinct DDA)
    /// and one check with images — for multi-property transmission testing.
    /// </summary>
    byte[] BuildSampleImageCashLetterTwoProperties(
        ReadOnlySpan<byte> propertyAFrontTiff,
        ReadOnlySpan<byte> propertyARearTiff,
        ReadOnlySpan<byte> propertyBFrontTiff,
        ReadOnlySpan<byte> propertyBRearTiff,
        DateOnly businessDate);
}
