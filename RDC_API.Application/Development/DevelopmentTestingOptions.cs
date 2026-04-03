namespace RDC_API.Application.Development;

/// <summary>Local testing under <c>LOCALTEST/&lt;session&gt;/</c> instead of SQL Server, production file share, or console-only logging.</summary>
public sealed class DevelopmentTestingOptions
{
    public const string SectionName = "Development";

    /// <summary>When true with <see cref="DevLocalFileSave"/> and Development environment, queue data is stored as JSON under <c>LOCALTEST/…/SQLDATA</c>.</summary>
    public bool DevLocalDb { get; set; }

    /// <summary>When true with <see cref="DevLocalDb"/> and Development environment, TIFFs are stored under <c>LOCALTEST/…/TIFFDATA</c>.</summary>
    public bool DevLocalFileSave { get; set; }

    /// <summary>When true and Development environment, Serilog also writes to <c>LOCALTEST/…/LOGDATA</c> (in addition to configured sinks).</summary>
    public bool DevLogging { get; set; }
}
