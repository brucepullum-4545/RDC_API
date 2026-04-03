namespace RDC_API.Application.Wfed.Building;

/// <summary>Root directory for built WFED deposit files (combined with <see cref="WfedDepositFileArtifact.ContentRootRelativePath"/>).</summary>
public sealed class WfedDepositFileStorageOptions
{
    /// <summary>Configuration path: <c>Wfed:DepositFiles</c>.</summary>
    public const string SectionName = "Wfed:DepositFiles";

    /// <summary>Optional absolute path; when empty, callers use relative paths as configured.</summary>
    public string? BuildOutputRoot { get; set; }
}
