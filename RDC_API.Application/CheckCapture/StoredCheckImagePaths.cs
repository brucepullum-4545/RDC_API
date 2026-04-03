namespace RDC_API.Application.CheckCapture;

/// <summary>
/// Relative paths from <see cref="RdcApplicationSettings.FileStorageRootPath"/> for WFED Appendix B TIFF payloads.
/// </summary>
public sealed record StoredCheckImagePaths(string RelativeFrontPath, string RelativeRearPath);
