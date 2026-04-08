using System.Data;
using Ardalis.Result;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RDC_API.Application.Wfed.Batch;

namespace RDC_API.Infrastructure.Wfed;

/// <summary>
/// Production status transitions on <c>rdc.CheckDeposit</c> for the WFED cutoff pipeline.
/// </summary>
public sealed class SqlWfedDepositLifecycleRepository : IWfedDepositLifecycleRepository
{
    private const int Queued = 1;
    private const int Processing = 2;
    private const int Deposited = 4;

    private readonly string _connectionString;
    private readonly ILogger<SqlWfedDepositLifecycleRepository> _logger;

    public SqlWfedDepositLifecycleRepository(
        IConfiguration configuration,
        ILogger<SqlWfedDepositLifecycleRepository> logger)
    {
        _connectionString = configuration.GetConnectionString("RdcDatabase")
            ?? throw new InvalidOperationException(
                "Connection string 'RdcDatabase' is missing. Add ConnectionStrings:RdcDatabase.");
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<Result> TransitionToProcessingAsync(
        IReadOnlyList<long> rdcCheckDepositIds,
        Guid batchCorrelationId,
        CancellationToken cancellationToken)
    {
        if (rdcCheckDepositIds.Count == 0)
            return Result.Success();

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

        await using var tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken)
            .ConfigureAwait(false);

        const string sql = """
            UPDATE [rdc].[CheckDeposit]
            SET StatusTypeID = @Processing,
                LastUpdate = SYSUTCDATETIME()
            WHERE RdcCheckDepositID IN @Ids
              AND StatusTypeID = @Queued;
            """;

        var affected = await connection.ExecuteAsync(
            new CommandDefinition(
                sql,
                new { Processing, Queued, Ids = rdcCheckDepositIds },
                tx,
                cancellationToken: cancellationToken)).ConfigureAwait(false);

        if (affected != rdcCheckDepositIds.Count)
        {
            await tx.RollbackAsync(cancellationToken).ConfigureAwait(false);
            _logger.LogWarning(
                "TransitionToProcessing expected {Expected} rows, updated {Actual}; batch {BatchId}",
                rdcCheckDepositIds.Count,
                affected,
                batchCorrelationId);
            return Result.Error(
                "Could not move all deposits to Processing; another process may have changed status, or ids are invalid.");
        }

        await tx.CommitAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result> TransitionToDepositedAsync(
        IReadOnlyList<long> rdcCheckDepositIds,
        CancellationToken cancellationToken)
    {
        if (rdcCheckDepositIds.Count == 0)
            return Result.Success();

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

        const string sql = """
            UPDATE [rdc].[CheckDeposit]
            SET StatusTypeID = @Deposited,
                LastUpdate = SYSUTCDATETIME()
            WHERE RdcCheckDepositID IN @Ids
              AND StatusTypeID = @Processing;
            """;

        var affected = await connection.ExecuteAsync(
            new CommandDefinition(
                sql,
                new { Deposited, Processing, Ids = rdcCheckDepositIds },
                cancellationToken: cancellationToken)).ConfigureAwait(false);

        if (affected != rdcCheckDepositIds.Count)
        {
            return Result.Error(
                "Could not mark all deposits as Deposited; expected rows were not in Processing status.");
        }

        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result> RevertToQueuedAsync(
        IReadOnlyList<long> rdcCheckDepositIds,
        CancellationToken cancellationToken)
    {
        if (rdcCheckDepositIds.Count == 0)
            return Result.Success();

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

        const string sql = """
            UPDATE [rdc].[CheckDeposit]
            SET StatusTypeID = @Queued,
                LastUpdate = SYSUTCDATETIME()
            WHERE RdcCheckDepositID IN @Ids
              AND StatusTypeID = @Processing;
            """;

        await connection.ExecuteAsync(
            new CommandDefinition(
                sql,
                new { Queued, Processing, Ids = rdcCheckDepositIds },
                cancellationToken: cancellationToken)).ConfigureAwait(false);

        return Result.Success();
    }
}
