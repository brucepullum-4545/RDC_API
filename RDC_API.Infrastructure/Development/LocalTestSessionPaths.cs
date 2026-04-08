namespace RDC_API.Infrastructure.Development;

/// <summary>
/// Per-start session under <c>{ContentRoot}/LOCALTEST/{SessionId}/</c> with SQLDATA, TIFFDATA, LOGDATA, TRANSMITDATA, EXPANDEDDATA.
/// </summary>
public sealed class LocalTestSessionPaths
{
    public LocalTestSessionPaths(string sessionRoot, string sessionId)
    {
        if (string.IsNullOrWhiteSpace(sessionRoot))
            throw new ArgumentException("Session root is required.", nameof(sessionRoot));

        SessionId = sessionId;
        SessionRoot = sessionRoot;
        SqlDataDirectory = Path.Combine(sessionRoot, "SQLDATA");
        TiffDataDirectory = Path.Combine(sessionRoot, "TIFFDATA");
        LogDataDirectory = Path.Combine(sessionRoot, "LOGDATA");
        TransmitDataDirectory = Path.Combine(sessionRoot, "TRANSMITDATA");
        ExpandedDataDirectory = Path.Combine(sessionRoot, "EXPANDEDDATA");
        RdcCheckDepositJsonPath = Path.Combine(SqlDataDirectory, "RdcCheckDeposit.json");
        RdcApplicationSettingsJsonPath = Path.Combine(SqlDataDirectory, "RdcApplicationSettings.json");
        RdcPropertyDepositProfileJsonPath = Path.Combine(SqlDataDirectory, "RdcPropertyDepositProfile.json");
        LegacyDepositsJsonPath = Path.Combine(SqlDataDirectory, "deposits.json");
        BuildOutputDirectory = Path.Combine(TransmitDataDirectory, "build");
    }

    public string SessionId { get; }

    public string SessionRoot { get; }

    public string SqlDataDirectory { get; }

    /// <summary>Check image storage root (relative paths under this tree match production layout).</summary>
    public string TiffDataDirectory { get; }

    public string LogDataDirectory { get; }

    /// <summary>WFED build output and transmit copies (<c>build/</c> subfolder for ICL artifacts).</summary>
    public string TransmitDataDirectory { get; }

    public string ExpandedDataDirectory { get; }

    /// <summary>SQL-aligned local store (matches <c>dbo.RdcCheckDeposit</c> columns).</summary>
    public string RdcCheckDepositJsonPath { get; }

    /// <summary>SQL-aligned local store (matches <c>dbo.RdcApplicationSettings</c> row id 1).</summary>
    public string RdcApplicationSettingsJsonPath { get; }

    /// <summary>SQL-aligned local store (matches <c>dbo.RdcPropertyDepositProfile</c> rows).</summary>
    public string RdcPropertyDepositProfileJsonPath { get; }

    /// <summary>Previous filename; read once and migrated to <see cref="RdcCheckDepositJsonPath"/> on save.</summary>
    public string LegacyDepositsJsonPath { get; }

    public string BuildOutputDirectory { get; }

    public void EnsureDirectories()
    {
        foreach (var d in new[]
                 {
                     SqlDataDirectory, TiffDataDirectory, LogDataDirectory, TransmitDataDirectory, ExpandedDataDirectory,
                     BuildOutputDirectory,
                 })
        {
            Directory.CreateDirectory(d);
        }
    }
}
