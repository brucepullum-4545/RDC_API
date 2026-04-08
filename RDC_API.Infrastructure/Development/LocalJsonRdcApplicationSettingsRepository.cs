using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using RDC_API.Application.CheckCapture;
using RDC_API.Application.Development;

namespace RDC_API.Infrastructure.Development;

/// <summary>
/// Loads <see cref="RdcApplicationSettings"/> from <c>SQLDATA/RdcApplicationSettings.json</c> when
/// <c>Development:DevLocalDb</c> (LOCALTEST session) — no SQL Server / LocalDB.
/// </summary>
public sealed class LocalJsonRdcApplicationSettingsRepository : IRdcApplicationSettingsRepository
{
    private readonly LocalTestSessionPaths _paths;
    private readonly ILogger<LocalJsonRdcApplicationSettingsRepository> _logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = null,
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public LocalJsonRdcApplicationSettingsRepository(
        LocalTestSessionPaths paths,
        ILogger<LocalJsonRdcApplicationSettingsRepository> logger)
    {
        _paths = paths;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<RdcApplicationSettings?> GetAsync(CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(_paths.SqlDataDirectory);
        var path = _paths.RdcApplicationSettingsJsonPath;
        if (!File.Exists(path))
            await WriteDefaultFileAsync(path, cancellationToken).ConfigureAwait(false);

        await using var fs = File.OpenRead(path);
        var row = await JsonSerializer.DeserializeAsync<RdcApplicationSettingsSqlRow>(fs, JsonOptions, cancellationToken)
            .ConfigureAwait(false);
        if (row is null)
        {
            _logger.LogWarning("RdcApplicationSettings.json deserialized to null; using WFED defaults.");
            return null;
        }

        var allowedDpi = ParseDpiList(row.AllowedDpiList);
        if (allowedDpi.Length == 0)
        {
            _logger.LogWarning("AllowedDpiList is empty or invalid; using defaults.");
            allowedDpi = CheckCaptureOptions.WfedDefaults.AllowedDpi;
        }

        var fileRoot = row.FileStorageRootPath.Trim();
        if (string.IsNullOrEmpty(fileRoot))
            _logger.LogWarning("FileStorageRootPath is empty in RdcApplicationSettings.json.");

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

    private static async Task WriteDefaultFileAsync(string path, CancellationToken cancellationToken)
    {
        // Aligns with dbo seed 02_Seed_RdcApplicationSettings.sql
        var row = new RdcApplicationSettingsSqlRow
        {
            RdcApplicationSettingsID = 1,
            FileStorageRootPath = "App_Data/CheckImages",
            MinImageBytes = 500,
            MaxFrontImageBytes = 130_000,
            MaxRearImageBytes = 100_000,
            AllowedDpiList = "200,240",
            MinWidthInches = 5.5m,
            MaxWidthInches = 8.75m,
            MinHeightInches = 2.25m,
            MaxHeightInches = 4.5m,
            MaxCheckAmount = 99_999_999.99m,
        };
        await using var fs = File.Create(path);
        await JsonSerializer.SerializeAsync(fs, row, JsonOptions, cancellationToken).ConfigureAwait(false);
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
}
