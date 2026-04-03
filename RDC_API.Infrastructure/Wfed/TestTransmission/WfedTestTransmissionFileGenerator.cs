using RDC_API.Application.Wfed.TestTransmission;

namespace RDC_API.Infrastructure.Wfed.TestTransmission;

/// <inheritdoc />
public sealed class WfedTestTransmissionFileGenerator : IWfedTestTransmissionFileGenerator
{
    /// <inheritdoc />
    public byte[] BuildSampleImageCashLetter(ReadOnlySpan<byte> frontTiff, ReadOnlySpan<byte> rearTiff, DateOnly businessDate) =>
        WfedMinimalIclFileBuilder.Build(frontTiff, rearTiff, businessDate);

    /// <inheritdoc />
    public byte[] BuildSampleImageCashLetterTwoProperties(
        ReadOnlySpan<byte> propertyAFrontTiff,
        ReadOnlySpan<byte> propertyARearTiff,
        ReadOnlySpan<byte> propertyBFrontTiff,
        ReadOnlySpan<byte> propertyBRearTiff,
        DateOnly businessDate) =>
        WfedMinimalIclFileBuilder.BuildTwoProperties(
            propertyAFrontTiff,
            propertyARearTiff,
            propertyBFrontTiff,
            propertyBRearTiff,
            businessDate);
}
