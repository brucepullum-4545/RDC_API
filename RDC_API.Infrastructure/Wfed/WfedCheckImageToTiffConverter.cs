using RDC_API.Application.Wfed.Images;
using RDC_API.Infrastructure.Wfed.TestTransmission;

namespace RDC_API.Infrastructure.Wfed;

/// <inheritdoc />
public sealed class WfedCheckImageToTiffConverter : IWfedCheckImageToTiffConverter
{
    /// <inheritdoc />
    public byte[] ConvertToWfedTiff(ReadOnlySpan<byte> sourceImageBytes) =>
        WfedSampleImageConverter.ConvertToWfedTiff(sourceImageBytes);
}
