using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RDC_API.Application.CheckCapture;

namespace RDC_API.Infrastructure.CheckCapture;

/// <summary>
/// Loads <see cref="RdcApplicationSettings"/> from <c>dbo.RdcApplicationSettings</c> (id = 1) using Dapper.
/// </summary>
public sealed class SqlRdcApplicationSettingsRepository : IRdcApplicationSettingsRepository
{
    private readonly string _connectionString;
    private readonly ILogger<SqlRdcApplicationSettingsRepository> _logger;

    public SqlRdcApplicationSettingsRepository(
        IConfiguration configuration,
        ILogger<SqlRdcApplicationSettingsRepository> logger)
    {
        _connectionString = configuration.GetConnectionString("RdcDatabase")
            ?? throw new InvalidOperationException(
                "Connection string 'RdcDatabase' is missing. Add ConnectionStrings:RdcDatabase.");
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<RdcApplicationSettings?> GetAsync(CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT
                [FileStorageRootPath],
                [MinImageBytes],
                [MaxFrontImageBytes],
                [MaxRearImageBytes],
                [AllowedDpiList],
                [MinWidthInches],
                [MaxWidthInches],
                [MinHeightInches],
                [MaxHeightInches],
                [MaxCheckAmount]
            FROM [dbo].[RdcApplicationSettings]
            WHERE [RdcApplicationSettingsID] = 1;
            """;

        await using var connection = new SqlConnection(_connectionString);
        var cmd = new CommandDefinition(sql, cancellationToken: cancellationToken);
        var row = await connection.QueryFirstOrDefaultAsync<ApplicationSettingsRow>(cmd).ConfigureAwait(false);

        if (row is null)
        {
            _logger.LogWarning(
                "dbo.RdcApplicationSettings has no row for id 1; seed the table for production. Using in-memory WFED defaults where applicable.");
            return null;
        }

        var allowedDpi = ParseDpiList(row.AllowedDpiList);
        if (allowedDpi.Length == 0)
        {
            _logger.LogWarning("AllowedDpiList is empty or invalid in RdcApplicationSettings; using defaults.");
            allowedDpi = CheckCaptureOptions.WfedDefaults.AllowedDpi;
        }

        var fileRoot = row.FileStorageRootPath.Trim();
        if (string.IsNullOrEmpty(fileRoot))
        {
            _logger.LogWarning("FileStorageRootPath is empty in RdcApplicationSettings; image storage will fail until set.");
        }

        return new RdcApplicationSettings
        {
            FileStorageRootPath = fileRoot,
            MinImageBytes = row.MinImageBytes,
            MaxFrontImageBytes = row.MaxFrontImageBytes,
            MaxRearImageBytes = row.MaxRearImageBytes,
            AllowedDpi = allowedDpi,
            MinWidthInches = (double)row.MinWidthInches,
            MaxWidthInches = (double)row.MaxWidthInches,
            MinHeightInches = (double)row.MinHeightInches,
            MaxHeightInches = (double)row.MaxHeightInches,
            MaxCheckAmount = row.MaxCheckAmount
        };
    }

    private static int[] ParseDpiList(string raw)
    {
        var parts = raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var list = new List<int>();
        foreach (var p in parts)
        {
            if (int.TryParse(p, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var dpi))
                list.Add(dpi);
        }

        return list.OrderBy(x => x).Distinct().ToArray();
    }

    private sealed class ApplicationSettingsRow
    {
        public string FileStorageRootPath { get; init; } = string.Empty;

        public int MinImageBytes { get; init; }

        public int MaxFrontImageBytes { get; init; }

        public int MaxRearImageBytes { get; init; }

        public string AllowedDpiList { get; init; } = string.Empty;

        public decimal MinWidthInches { get; init; }

        public decimal MaxWidthInches { get; init; }

        public decimal MinHeightInches { get; init; }

        public decimal MaxHeightInches { get; init; }

        public decimal MaxCheckAmount { get; init; }
    }
}
