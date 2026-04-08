using System.Data;
using System.Data.Common;
using Ardalis.Result;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RDC_API.Application.CheckCapture;

namespace RDC_API.Infrastructure.CheckCapture;

/// <summary>
/// SQL Server persistence for <c>rdc.CheckDeposit</c> with duplicate detection (MICR key + image hash) and status queued.
/// </summary>
public sealed class SqlCheckCaptureSubmissionRepository : ICheckCaptureSubmissionRepository
{
    private const int QueuedStatusTypeId = 1;
    private const int MaxVarchar50 = 50;
    private const int MaxAccountDigits = 17;
    private const int MaxStoredPath = 1024;

    private readonly string _connectionString;
    private readonly ILogger<SqlCheckCaptureSubmissionRepository> _logger;

    public SqlCheckCaptureSubmissionRepository(
        IConfiguration configuration,
        ILogger<SqlCheckCaptureSubmissionRepository> logger)
    {
        _connectionString = configuration.GetConnectionString("RdcDatabase")
            ?? throw new InvalidOperationException(
                "Connection string 'RdcDatabase' is missing. Add ConnectionStrings:RdcDatabase.");
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<Result> PrecheckActiveMicrDuplicateAsync(
        MicrCaptureData micr,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

        var exists = await ExistsActiveMicrDuplicateReadOnlyAsync(
            connection,
            micr.RoutingNumber.Trim(),
            micr.CheckNumber.Trim(),
            micr.Amount,
            cancellationToken).ConfigureAwait(false);

        if (exists)
        {
            return Result.Conflict(
                "A check with the same routing number, check number, and amount is already queued, processing, or deposited (all locations).");
        }

        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result> PrecheckActiveImageDuplicateAsync(
        string imageFingerprintSha256Hex,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

        var exists = await ExistsActiveImageDuplicateReadOnlyAsync(
            connection,
            imageFingerprintSha256Hex,
            cancellationToken).ConfigureAwait(false);

        if (exists)
        {
            return Result.Conflict(
                "The same front and rear images were already submitted while an earlier item is still active.");
        }

        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result<(long RdcCheckDepositId, Guid SubmissionGuid)>> TryEnqueueAsync(
        CheckCapturePayload payload,
        Guid submissionGuid,
        string imageFingerprintSha256Hex,
        string resolvedCreditAccountDigits,
        StoredCheckImagePaths storedImagePaths,
        DateOnly bankingDate,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        await using DbTransaction dbTransaction = await connection.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);
        var transaction = (SqlTransaction)dbTransaction;

        try
        {
            if (await ExistsActiveMicrDuplicateAsync(
                    connection,
                    transaction,
                    payload.Micr.RoutingNumber.Trim(),
                    payload.Micr.CheckNumber.Trim(),
                    payload.Micr.Amount,
                    cancellationToken))
            {
                await transaction.RollbackAsync(cancellationToken);
                return Result<(long RdcCheckDepositId, Guid SubmissionGuid)>.Conflict(
                    "A check with the same routing number, check number, and amount is already queued, processing, or deposited (all locations).");
            }

            if (await ExistsActiveImageDuplicateAsync(
                    connection,
                    transaction,
                    imageFingerprintSha256Hex,
                    cancellationToken))
            {
                await transaction.RollbackAsync(cancellationToken);
                return Result<(long RdcCheckDepositId, Guid SubmissionGuid)>.Conflict(
                    "The same front and rear images were already submitted while an earlier item is still active.");
            }

            var id = await InsertQueuedAsync(
                connection,
                transaction,
                submissionGuid,
                payload,
                imageFingerprintSha256Hex,
                resolvedCreditAccountDigits,
                storedImagePaths,
                bankingDate,
                cancellationToken);

            await transaction.CommitAsync(cancellationToken);
            return Result.Success((id, submissionGuid));
        }
        catch (SqlException ex) when (IsUniqueConstraintViolation(ex))
        {
            await TryRollbackAsync(transaction, cancellationToken);
            _logger.LogWarning(
                ex,
                "Unique constraint prevented duplicate check capture (race); concurrent submission rejected.");
            return Result<(long RdcCheckDepositId, Guid SubmissionGuid)>.Conflict(
                "This check duplicates an existing submission (routing/check number/amount or images).");
        }
    }

    private static async Task TryRollbackAsync(DbTransaction transaction, CancellationToken cancellationToken)
    {
        try
        {
            await transaction.RollbackAsync(cancellationToken);
        }
        catch (Exception)
        {
            // ignored — original exception is more important
        }
    }

    private static bool IsUniqueConstraintViolation(SqlException ex) =>
        ex.Number is 2601 or 2627;

    private static async Task<bool> ExistsActiveMicrDuplicateReadOnlyAsync(
        SqlConnection connection,
        string routing,
        string checkNumber,
        decimal amount,
        CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT 1
            FROM [rdc].[CheckDeposit]
            WHERE RoutingNumber = @RoutingNumber
              AND CheckNumber = @CheckNumber
              AND Amount = @Amount
              AND StatusTypeID IN (1, 2, 4);
            """;

        var cmd = new CommandDefinition(
            sql,
            new
            {
                RoutingNumber = Truncate(routing, MaxVarchar50),
                CheckNumber = Truncate(checkNumber, MaxVarchar50),
                Amount = amount
            },
            cancellationToken: cancellationToken);

        var found = await connection.QueryFirstOrDefaultAsync<int?>(cmd).ConfigureAwait(false);
        return found.HasValue;
    }

    private static async Task<bool> ExistsActiveMicrDuplicateAsync(
        SqlConnection connection,
        SqlTransaction transaction,
        string routing,
        string checkNumber,
        decimal amount,
        CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT 1
            FROM [rdc].[CheckDeposit] WITH (UPDLOCK, HOLDLOCK)
            WHERE RoutingNumber = @RoutingNumber
              AND CheckNumber = @CheckNumber
              AND Amount = @Amount
              AND StatusTypeID IN (1, 2, 4);
            """;

        var cmd = new CommandDefinition(
            sql,
            new
            {
                RoutingNumber = Truncate(routing, MaxVarchar50),
                CheckNumber = Truncate(checkNumber, MaxVarchar50),
                Amount = amount
            },
            transaction,
            cancellationToken: cancellationToken);

        var found = await connection.QueryFirstOrDefaultAsync<int?>(cmd).ConfigureAwait(false);
        return found.HasValue;
    }

    private static async Task<bool> ExistsActiveImageDuplicateReadOnlyAsync(
        SqlConnection connection,
        string imageFingerprintSha256Hex,
        CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT 1
            FROM [rdc].[CheckDeposit]
            WHERE ImageFingerprintSha256 = @ImageFingerprintSha256
              AND StatusTypeID IN (1, 2, 4);
            """;

        var cmd = new CommandDefinition(
            sql,
            new { ImageFingerprintSha256 = imageFingerprintSha256Hex },
            cancellationToken: cancellationToken);

        var found = await connection.QueryFirstOrDefaultAsync<int?>(cmd).ConfigureAwait(false);
        return found.HasValue;
    }

    private static async Task<bool> ExistsActiveImageDuplicateAsync(
        SqlConnection connection,
        SqlTransaction transaction,
        string imageFingerprintSha256Hex,
        CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT 1
            FROM [rdc].[CheckDeposit] WITH (UPDLOCK, HOLDLOCK)
            WHERE ImageFingerprintSha256 = @ImageFingerprintSha256
              AND StatusTypeID IN (1, 2, 4);
            """;

        var cmd = new CommandDefinition(
            sql,
            new { ImageFingerprintSha256 = imageFingerprintSha256Hex },
            transaction,
            cancellationToken: cancellationToken);

        var found = await connection.QueryFirstOrDefaultAsync<int?>(cmd).ConfigureAwait(false);
        return found.HasValue;
    }

    private static async Task<long> InsertQueuedAsync(
        SqlConnection connection,
        SqlTransaction transaction,
        Guid submissionGuid,
        CheckCapturePayload payload,
        string imageFingerprintSha256Hex,
        string resolvedCreditAccountDigits,
        StoredCheckImagePaths storedImagePaths,
        DateOnly bankingDate,
        CancellationToken cancellationToken)
    {
        const string sql = """
            INSERT INTO [rdc].[CheckDeposit] (
                BankingDate,
                SiteID,
                AccountOrderItemID,
                AccountNumber,
                RoutingNumber,
                CheckNumber,
                Amount,
                EmployeeID,
                StatusTypeID,
                DeviceID,
                AppVersion,
                IPAddress,
                ImageFingerprintSha256,
                FrontImageStoredPath,
                RearImageStoredPath,
                SubmissionGuid,
                DepositAccountNumber)
            OUTPUT INSERTED.RdcCheckDepositID
            VALUES (
                @BankingDate,
                @SiteID,
                @AccountOrderItemID,
                @AccountNumber,
                @RoutingNumber,
                @CheckNumber,
                @Amount,
                @EmployeeID,
                @StatusTypeID,
                @DeviceID,
                @AppVersion,
                @IPAddress,
                @ImageFingerprintSha256,
                @FrontImageStoredPath,
                @RearImageStoredPath,
                @SubmissionGuid,
                @DepositAccountNumber);
            """;

        var param = new
        {
            BankingDate = bankingDate,
            SiteID = payload.SiteId,
            AccountOrderItemID = payload.AccountOrderItemId,
            AccountNumber = Truncate(payload.Micr.AccountNumber.Trim(), MaxVarchar50),
            RoutingNumber = Truncate(payload.Micr.RoutingNumber.Trim(), MaxVarchar50),
            CheckNumber = Truncate(payload.Micr.CheckNumber.Trim(), MaxVarchar50),
            Amount = payload.Micr.Amount,
            EmployeeID = payload.EmployeeId,
            StatusTypeID = QueuedStatusTypeId,
            DeviceID = Truncate(payload.DeviceId, MaxVarchar50),
            AppVersion = Truncate(payload.AppVersion, MaxVarchar50),
            IPAddress = Truncate(payload.IpAddress, MaxVarchar50),
            ImageFingerprintSha256 = imageFingerprintSha256Hex,
            FrontImageStoredPath = Truncate(storedImagePaths.RelativeFrontPath, MaxStoredPath),
            RearImageStoredPath = Truncate(storedImagePaths.RelativeRearPath, MaxStoredPath),
            SubmissionGuid = submissionGuid,
            DepositAccountNumber = Truncate(resolvedCreditAccountDigits, MaxAccountDigits)
        };

        var cmd = new CommandDefinition(sql, param, transaction, cancellationToken: cancellationToken);
        return await connection.QuerySingleAsync<long>(cmd).ConfigureAwait(false);
    }

    private static string Truncate(string value, int maxLen) =>
        value.Length <= maxLen ? value : value[..maxLen];
}
