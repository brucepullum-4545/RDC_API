using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using RDC_API.Application.Wfed;

namespace RDC_API.Infrastructure.Wfed;

/// <summary>
/// SQL Server access for <see cref="RdcPropertyDepositProfile"/> (Dapper).
/// </summary>
public sealed class SqlRdcPropertyDepositProfileRepository : IRdcPropertyDepositProfileRepository
{
    private readonly string _connectionString;

    public SqlRdcPropertyDepositProfileRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("RdcDatabase")
            ?? throw new InvalidOperationException(
                "Connection string 'RdcDatabase' is missing. Add ConnectionStrings:RdcDatabase.");
    }

    /// <inheritdoc />
    public async Task<RdcPropertyDepositProfile?> GetActiveBySiteIdAsync(int siteId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT
                [RdcPropertyDepositProfileID],
                [RecordCreatedUtc],
                [RecordUpdatedUtc],
                [SiteID],
                [PropertyLocationKey],
                [DisplayName],
                [IsActive],
                [WellsFargoDdaAccountNumber],
                [WellsFargoDdaRoutingNumber],
                [WfedVendorId],
                [WfedClientEceNumber],
                [CashLetterIdPattern],
                [DepositBundleMethod],
                [UseTestFileIndicator],
                [ImmediateDestinationRoutingNumber],
                [ImmediateOriginRoutingNumber],
                [ImmediateOriginName],
                [CompanyDiscretionaryData],
                [RowVersion]
            FROM [dbo].[RdcPropertyDepositProfile]
            WHERE [SiteID] = @SiteID AND [IsActive] = 1;
            """;

        await using var connection = new SqlConnection(_connectionString);
        var cmd = new CommandDefinition(sql, new { SiteID = siteId }, cancellationToken: cancellationToken);
        var row = await connection.QueryFirstOrDefaultAsync<RdcPropertyDepositProfileRow>(cmd).ConfigureAwait(false);
        return row is null ? null : ToDomain(row);
    }

    /// <inheritdoc />
    public async Task<RdcPropertyDepositProfile?> GetActiveByPropertyLocationKeyAsync(
        string propertyLocationKey,
        CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT
                [RdcPropertyDepositProfileID],
                [RecordCreatedUtc],
                [RecordUpdatedUtc],
                [SiteID],
                [PropertyLocationKey],
                [DisplayName],
                [IsActive],
                [WellsFargoDdaAccountNumber],
                [WellsFargoDdaRoutingNumber],
                [WfedVendorId],
                [WfedClientEceNumber],
                [CashLetterIdPattern],
                [DepositBundleMethod],
                [UseTestFileIndicator],
                [ImmediateDestinationRoutingNumber],
                [ImmediateOriginRoutingNumber],
                [ImmediateOriginName],
                [CompanyDiscretionaryData],
                [RowVersion]
            FROM [dbo].[RdcPropertyDepositProfile]
            WHERE [PropertyLocationKey] = @PropertyLocationKey AND [IsActive] = 1;
            """;

        await using var connection = new SqlConnection(_connectionString);
        var cmd = new CommandDefinition(sql, new { PropertyLocationKey = propertyLocationKey.Trim() }, cancellationToken: cancellationToken);
        var row = await connection.QueryFirstOrDefaultAsync<RdcPropertyDepositProfileRow>(cmd).ConfigureAwait(false);
        return row is null ? null : ToDomain(row);
    }

    private static RdcPropertyDepositProfile ToDomain(RdcPropertyDepositProfileRow r) =>
        new()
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
            RowVersion = r.RowVersion
        };

    /// <summary>Dapper materialization type (column names match SELECT aliases).</summary>
    private sealed class RdcPropertyDepositProfileRow
    {
        public long RdcPropertyDepositProfileID { get; init; }

        public DateTime RecordCreatedUtc { get; init; }

        public DateTime RecordUpdatedUtc { get; init; }

        public int SiteID { get; init; }

        public string PropertyLocationKey { get; init; } = string.Empty;

        public string? DisplayName { get; init; }

        public bool IsActive { get; init; }

        public string WellsFargoDdaAccountNumber { get; init; } = string.Empty;

        public string WellsFargoDdaRoutingNumber { get; init; } = string.Empty;

        public string? WfedVendorId { get; init; }

        public string? WfedClientEceNumber { get; init; }

        public string? CashLetterIdPattern { get; init; }

        public byte DepositBundleMethod { get; init; }

        public bool UseTestFileIndicator { get; init; }

        public string? ImmediateDestinationRoutingNumber { get; init; }

        public string? ImmediateOriginRoutingNumber { get; init; }

        public string? ImmediateOriginName { get; init; }

        public string? CompanyDiscretionaryData { get; init; }

        public byte[] RowVersion { get; init; } = [];
    }
}
