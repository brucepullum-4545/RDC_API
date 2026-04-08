namespace RDC_API.Application.Development;

/// <summary>Local testing under <c>LOCALTEST/&lt;session&gt;/</c> instead of SQL Server, production file share, or console-only logging.</summary>
public sealed class DevelopmentTestingOptions
{
    public const string SectionName = "Development";

    /// <summary>
    /// When true in Development, SQL-backed tables used for capture/WFED dev flows are mirrored as JSON under <c>LOCALTEST/…/SQLDATA</c>.
    /// </summary>
    public bool DevLocalJSON { get; set; }

    /// <summary>
    /// When true in Development, persistence uses a local SQL Server using the configured connection string.
    /// </summary>
    public bool DevLocalDb { get; set; }

    /// <summary>
    /// When true in Development, persistence uses the client/dev SQL Server using the configured connection string.
    /// </summary>
    public bool DevClientDb { get; set; }

    /// <summary>Kept for configuration parity; when <see cref="DevLocalDb"/> is true, check images use <c>LOCALTEST/…/TIFFDATA</c> as well.</summary>
    public bool DevLocalFileSave { get; set; }

    /// <summary>
    /// When true and Development environment, logging writes to local JSON/file artifacts under <c>LOCALTEST/…/LOGDATA</c>.
    /// When false, application logs are written to SQL table <c>rdc.ApplicationLogs</c>.
    /// </summary>
    public bool DevJSONLogging { get; set; }
}
