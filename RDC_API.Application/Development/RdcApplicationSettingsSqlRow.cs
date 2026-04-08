namespace RDC_API.Application.Development;

/// <summary>
/// One row shaped like <c>dbo.RdcApplicationSettings</c> for LOCALTEST <c>SQLDATA/RdcApplicationSettings.json</c>.
/// Property names match SQL column identifiers.
/// </summary>
public sealed class RdcApplicationSettingsSqlRow
{
    public int RdcApplicationSettingsID { get; set; }

    public string FileStorageRootPath { get; set; } = string.Empty;

    public int MinImageBytes { get; set; }

    public int MaxFrontImageBytes { get; set; }

    public int MaxRearImageBytes { get; set; }

    /// <summary>Comma-separated DPI values, same as <c>AllowedDpiList</c> in SQL.</summary>
    public string AllowedDpiList { get; set; } = string.Empty;

    public decimal MinWidthInches { get; set; }

    public decimal MaxWidthInches { get; set; }

    public decimal MinHeightInches { get; set; }

    public decimal MaxHeightInches { get; set; }

    public decimal MaxCheckAmount { get; set; }
}
