using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using RDC_API.Application.Wfed.Batch;

namespace RDC_API.Infrastructure.Wfed;

/// <summary>Reads <c>dbo.RdcCheckDeposit</c> for WFED batching (Dapper).</summary>
public sealed class SqlWfedQueuedDepositRepository : IWfedQueuedDepositRepository
{
    private readonly string _connectionString;

    public SqlWfedQueuedDepositRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("RdcDatabase")
            ?? throw new InvalidOperationException(
                "Connection string 'RdcDatabase' is missing. Add ConnectionStrings:RdcDatabase.");
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<WfedQueuedDepositDetail>> GetQueuedForBankingDayAsync(
        DateOnly bankingDate,
        CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT
                RdcCheckDepositID AS RdcCheckDepositId,
                SiteID AS SiteId,
                BankingDate,
                RoutingNumber,
                AccountNumber,
                CheckNumber,
                Amount,
                DepositAccountNumber,
                FrontImageStoredPath,
                RearImageStoredPath,
                ImageFingerprintSha256 AS ImageFingerprintSha256Hex,
                EmployeeID AS EmployeeId,
                SubmissionGuid
            FROM dbo.RdcCheckDeposit
            WHERE StatusTypeID = 1
              AND BankingDate = @BankingDate
            ORDER BY RdcCheckDepositID;
            """;

        await using var connection = new SqlConnection(_connectionString);
        var rows = await connection.QueryAsync<WfedQueuedDepositDetail>(
            new CommandDefinition(sql, new { BankingDate = bankingDate }, cancellationToken: cancellationToken));
        return rows.AsList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<WfedQueuedDepositDetail>> GetDetailsByIdsAsync(
        IReadOnlyList<long> rdcCheckDepositIds,
        CancellationToken cancellationToken)
    {
        if (rdcCheckDepositIds.Count == 0)
            return Array.Empty<WfedQueuedDepositDetail>();

        const string sql = """
            SELECT
                RdcCheckDepositID AS RdcCheckDepositId,
                SiteID AS SiteId,
                BankingDate,
                RoutingNumber,
                AccountNumber,
                CheckNumber,
                Amount,
                DepositAccountNumber,
                FrontImageStoredPath,
                RearImageStoredPath,
                ImageFingerprintSha256 AS ImageFingerprintSha256Hex,
                EmployeeID AS EmployeeId,
                SubmissionGuid
            FROM dbo.RdcCheckDeposit
            WHERE RdcCheckDepositID IN @Ids
            ORDER BY RdcCheckDepositID;
            """;

        await using var connection = new SqlConnection(_connectionString);
        var rows = await connection.QueryAsync<WfedQueuedDepositDetail>(
            new CommandDefinition(sql, new { Ids = rdcCheckDepositIds }, cancellationToken: cancellationToken));
        return rows.AsList();
    }
}
