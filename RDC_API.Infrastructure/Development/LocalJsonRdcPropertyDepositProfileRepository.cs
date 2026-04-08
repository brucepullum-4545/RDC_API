using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using RDC_API.Application.Development;
using RDC_API.Application.Wfed;

namespace RDC_API.Infrastructure.Development;

/// <summary>
/// Loads <see cref="RdcPropertyDepositProfile"/> rows from <c>SQLDATA/RdcPropertyDepositProfile.json</c> when using LOCALTEST (no SQL Server).
/// </summary>
public sealed class LocalJsonRdcPropertyDepositProfileRepository : IRdcPropertyDepositProfileRepository
{
    private readonly LocalTestSessionPaths _paths;
    private readonly ILogger<LocalJsonRdcPropertyDepositProfileRepository> _logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = null,
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public LocalJsonRdcPropertyDepositProfileRepository(
        LocalTestSessionPaths paths,
        ILogger<LocalJsonRdcPropertyDepositProfileRepository> logger)
    {
        _paths = paths;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<RdcPropertyDepositProfile?> GetActiveBySiteIdAsync(int siteId, CancellationToken cancellationToken = default)
    {
        var rows = await LoadRowsAsync(cancellationToken).ConfigureAwait(false);
        var row = rows.FirstOrDefault(r => r.IsActive && r.SiteID == siteId);
        return row is null ? null : ToDomain(row);
    }

    /// <inheritdoc />
    public async Task<RdcPropertyDepositProfile?> GetActiveByPropertyLocationKeyAsync(
        string propertyLocationKey,
        CancellationToken cancellationToken = default)
    {
        var key = propertyLocationKey.Trim();
        var rows = await LoadRowsAsync(cancellationToken).ConfigureAwait(false);
        var row = rows.FirstOrDefault(r => r.IsActive && string.Equals(r.PropertyLocationKey, key, StringComparison.Ordinal));
        return row is null ? null : ToDomain(row);
    }

    private async Task<List<RdcPropertyDepositProfileSqlRow>> LoadRowsAsync(CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(_paths.SqlDataDirectory);
        var path = _paths.RdcPropertyDepositProfileJsonPath;
        if (!File.Exists(path))
            await WriteDefaultFileAsync(path, cancellationToken).ConfigureAwait(false);

        await using var fs = File.OpenRead(path);
        var file = await JsonSerializer.DeserializeAsync<RdcPropertyDepositProfileJsonFile>(fs, JsonOptions, cancellationToken)
            .ConfigureAwait(false);
        return file?.RdcPropertyDepositProfile ?? new List<RdcPropertyDepositProfileSqlRow>();
    }

    private async Task WriteDefaultFileAsync(string path, CancellationToken cancellationToken)
    {
        // Matches rdc-api-tester Property A / B presets (two sites for LOCALTEST demos).
        var utc = DateTime.UtcNow;
        var file = new RdcPropertyDepositProfileJsonFile
        {
            RdcPropertyDepositProfile = new List<RdcPropertyDepositProfileSqlRow>
            {
                new()
                {
                    RdcPropertyDepositProfileID = 1,
                    RecordCreatedUtc = utc,
                    RecordUpdatedUtc = utc,
                    SiteID = 10001,
                    PropertyLocationKey = "PS-DEN-CENTRAL-042",
                    DisplayName = "LOCALTEST default property",
                    IsActive = true,
                    WellsFargoDdaAccountNumber = "01234567890123456",
                    WellsFargoDdaRoutingNumber = "121000248",
                    WfedVendorId = "DEV",
                    WfedClientEceNumber = "LOCAL",
                    CashLetterIdPattern = null,
                    DepositBundleMethod = (byte)WfedDepositBundleMethod.Large,
                    UseTestFileIndicator = true,
                    ImmediateDestinationRoutingNumber = null,
                    ImmediateOriginRoutingNumber = null,
                    ImmediateOriginName = null,
                    CompanyDiscretionaryData = null,
                    RowVersionBase64 = null,
                },
                new()
                {
                    RdcPropertyDepositProfileID = 2,
                    RecordCreatedUtc = utc,
                    RecordUpdatedUtc = utc,
                    SiteID = 10002,
                    PropertyLocationKey = "PS-PHX-NORTH-118",
                    DisplayName = "LOCALTEST Property B",
                    IsActive = true,
                    WellsFargoDdaAccountNumber = "09876543210987654",
                    WellsFargoDdaRoutingNumber = "322271627",
                    WfedVendorId = "DEV",
                    WfedClientEceNumber = "LOCAL",
                    CashLetterIdPattern = null,
                    DepositBundleMethod = (byte)WfedDepositBundleMethod.Small,
                    UseTestFileIndicator = true,
                    ImmediateDestinationRoutingNumber = null,
                    ImmediateOriginRoutingNumber = null,
                    ImmediateOriginName = null,
                    CompanyDiscretionaryData = null,
                    RowVersionBase64 = null,
                },
            },
        };

        await using var fs = File.Create(path);
        await JsonSerializer.SerializeAsync(fs, file, JsonOptions, cancellationToken).ConfigureAwait(false);
        _logger.LogInformation("Wrote default {Path} for LOCALTEST property deposit profiles.", path);
    }

    private static RdcPropertyDepositProfile ToDomain(RdcPropertyDepositProfileSqlRow r)
    {
        var rowVersion = Array.Empty<byte>();
        if (!string.IsNullOrWhiteSpace(r.RowVersionBase64))
        {
            try
            {
                rowVersion = Convert.FromBase64String(r.RowVersionBase64);
            }
            catch
            {
                /* keep empty */
            }
        }

        return new RdcPropertyDepositProfile
        {
            RdcPropertyDepositProfileId = r.RdcPropertyDepositProfileID,
            RecordCreatedUtc = new DateTimeOffset(DateTime.SpecifyKind(r.RecordCreatedUtc, DateTimeKind.Utc)),
            RecordUpdatedUtc = new DateTimeOffset(DateTime.SpecifyKind(r.RecordUpdatedUtc, DateTimeKind.Utc)),
            SiteId = r.SiteID,
            PropertyLocationKey = r.PropertyLocationKey,
            DisplayName = r.DisplayName,
            IsActive = r.IsActive,
            WellsFargoDdaAccountNumber = r.WellsFargoDdaAccountNumber,
            WellsFargoDdaRoutingNumber = r.WellsFargoDdaRoutingNumber,
            WfedVendorId = r.WfedVendorId,
            WfedClientEceNumber = r.WfedClientEceNumber,
            CashLetterIdPattern = r.CashLetterIdPattern,
            DepositBundleMethod = (WfedDepositBundleMethod)r.DepositBundleMethod,
            UseTestFileIndicator = r.UseTestFileIndicator,
            ImmediateDestinationRoutingNumber = r.ImmediateDestinationRoutingNumber,
            ImmediateOriginRoutingNumber = r.ImmediateOriginRoutingNumber,
            ImmediateOriginName = r.ImmediateOriginName,
            CompanyDiscretionaryData = r.CompanyDiscretionaryData,
            RowVersion = rowVersion,
        };
    }
}
