using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using RDC_API.Application.CheckCapture;
using RDC_API.Application.Development;
using RDC_API.Application.Wfed.Batch;
using Ardalis.Result;

namespace RDC_API.Infrastructure.Development;

/// <summary>
/// Thread-safe JSON file backing store for <see cref="RdcCheckDepositSqlRow"/> (Development only).
/// Persists <c>SQLDATA/RdcCheckDeposit.json</c> aligned with <c>dbo.RdcCheckDeposit</c>; dev-only batch state lives under <see cref="RdcCheckDepositJsonFile.LocalTest"/>.
/// </summary>
public sealed class LocalDepositJsonStore
{
    private readonly LocalTestSessionPaths _paths;
    private readonly ILogger<LocalDepositJsonStore> _logger;
    private readonly SemaphoreSlim _gate = new(1, 1);

    /// <summary>PascalCase property names matching SQL column identifiers.</summary>
    private static readonly JsonSerializerOptions SqlAlignedJsonOptions = new()
    {
        PropertyNamingPolicy = null,
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        PropertyNameCaseInsensitive = true,
    };

    private static readonly JsonSerializerOptions LegacyCamelCaseJsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
    };

    public LocalDepositJsonStore(LocalTestSessionPaths paths, ILogger<LocalDepositJsonStore> logger)
    {
        _paths = paths;
        _logger = logger;
    }

    public async Task<IReadOnlyList<RdcCheckDepositSqlRow>> LoadAllAsync(CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var file = await LoadFileUnlockedAsync(cancellationToken).ConfigureAwait(false);
            return file.RdcCheckDeposit;
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<RdcCheckDepositJsonFile> LoadFileUnlockedAsync(CancellationToken cancellationToken)
    {
        if (File.Exists(_paths.RdcCheckDepositJsonPath))
        {
            await using var fs = File.OpenRead(_paths.RdcCheckDepositJsonPath);
            var file = await JsonSerializer.DeserializeAsync<RdcCheckDepositJsonFile>(fs, SqlAlignedJsonOptions, cancellationToken)
                .ConfigureAwait(false);
            return NormalizeFile(file);
        }

        if (File.Exists(_paths.LegacyDepositsJsonPath))
        {
            await using var fs = File.OpenRead(_paths.LegacyDepositsJsonPath);
            var legacy = await JsonSerializer.DeserializeAsync<LegacyDepositsFileDto>(fs, LegacyCamelCaseJsonOptions, cancellationToken)
                .ConfigureAwait(false);
            return MigrateFromLegacy(legacy);
        }

        return new RdcCheckDepositJsonFile();
    }

    private static RdcCheckDepositJsonFile NormalizeFile(RdcCheckDepositJsonFile? file)
    {
        file ??= new RdcCheckDepositJsonFile();
        file.RdcCheckDeposit ??= new List<RdcCheckDepositSqlRow>();
        return file;
    }

    private static RdcCheckDepositJsonFile MigrateFromLegacy(LegacyDepositsFileDto? legacy)
    {
        var utc = DateTime.UtcNow;
        var file = new RdcCheckDepositJsonFile();
        if (legacy?.Deposits is null || legacy.Deposits.Count == 0)
            return file;

        var overlay = new RdcCheckDepositLocalTestOverlay();
        foreach (var r in legacy.Deposits)
        {
            var row = new RdcCheckDepositSqlRow
            {
                RdcCheckDepositID = r.RdcCheckDepositId,
                RecordDateTime = utc,
                LastUpdate = utc,
                BankingDate = r.BankingDate,
                SiteID = r.SiteId,
                AccountOrderItemID = r.AccountOrderItemId,
                AccountNumber = r.AccountNumber,
                RoutingNumber = r.RoutingNumber,
                CheckNumber = r.CheckNumber,
                Amount = r.Amount,
                EmployeeID = r.EmployeeId,
                StatusTypeID = r.StatusTypeId,
                DeviceID = r.DeviceId,
                AppVersion = r.AppVersion,
                IPAddress = r.IpAddress,
                ImageFingerprintSha256 = r.ImageFingerprintSha256,
                FrontImageStoredPath = r.FrontImageStoredPath,
                RearImageStoredPath = r.RearImageStoredPath,
                SubmissionGuid = r.SubmissionGuid,
                DepositAccountNumber = r.DepositAccountNumber,
            };
            file.RdcCheckDeposit.Add(row);
            if (r.ActiveBatchCorrelationId is { } batchId)
                overlay.ActiveBatchCorrelationIdByRdcCheckDepositID[row.RdcCheckDepositID] = batchId;
        }

        if (overlay.ActiveBatchCorrelationIdByRdcCheckDepositID.Count > 0)
            file.LocalTest = overlay;

        return file;
    }

    private async Task SaveFileUnlockedAsync(RdcCheckDepositJsonFile file, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(_paths.SqlDataDirectory);
        var normalized = NormalizeFile(file);
        var tmp = _paths.RdcCheckDepositJsonPath + ".tmp";
        await using (var fs = File.Create(tmp))
        {
            await JsonSerializer.SerializeAsync(fs, normalized, SqlAlignedJsonOptions, cancellationToken).ConfigureAwait(false);
        }

        File.Move(tmp, _paths.RdcCheckDepositJsonPath, overwrite: true);

        if (File.Exists(_paths.LegacyDepositsJsonPath))
        {
            try
            {
                File.Delete(_paths.LegacyDepositsJsonPath);
            }
            catch (IOException ex)
            {
                _logger.LogWarning(ex, "Could not remove legacy deposits.json after migrating to RdcCheckDeposit.json.");
            }
        }
    }

    public async Task<Result> PrecheckActiveMicrDuplicateAsync(MicrCaptureData micr, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var file = await LoadFileUnlockedAsync(cancellationToken).ConfigureAwait(false);
            var routing = micr.RoutingNumber.Trim();
            var check = micr.CheckNumber.Trim();
            var amount = micr.Amount;
            if (file.RdcCheckDeposit.Any(r =>
                    ActiveStatus(r.StatusTypeID) &&
                    string.Equals(r.RoutingNumber, routing, StringComparison.Ordinal) &&
                    string.Equals(r.CheckNumber, check, StringComparison.Ordinal) &&
                    r.Amount == amount))
            {
                return Result.Conflict(
                    "A check with the same routing number, check number, and amount is already queued, processing, or deposited (all locations).");
            }

            return Result.Success();
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<Result> PrecheckActiveImageDuplicateAsync(string imageFingerprintSha256Hex, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var file = await LoadFileUnlockedAsync(cancellationToken).ConfigureAwait(false);
            if (file.RdcCheckDeposit.Any(r =>
                    ActiveStatus(r.StatusTypeID) &&
                    string.Equals(r.ImageFingerprintSha256, imageFingerprintSha256Hex, StringComparison.OrdinalIgnoreCase)))
            {
                return Result.Conflict(
                    "The same front and rear images were already submitted while an earlier item is still active.");
            }

            return Result.Success();
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<Result<(long RdcCheckDepositId, Guid SubmissionGuid)>> TryEnqueueAsync(
        CheckCapturePayload payload,
        Guid submissionGuid,
        string imageFingerprintSha256Hex,
        string resolvedCreditAccountDigits,
        StoredCheckImagePaths storedImagePaths,
        DateOnly bankingDate,
        CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var file = await LoadFileUnlockedAsync(cancellationToken).ConfigureAwait(false);
            var rows = file.RdcCheckDeposit;
            var routing = payload.Micr.RoutingNumber.Trim();
            var check = payload.Micr.CheckNumber.Trim();
            var amount = payload.Micr.Amount;

            if (rows.Any(r =>
                    ActiveStatus(r.StatusTypeID) &&
                    string.Equals(r.RoutingNumber, routing, StringComparison.Ordinal) &&
                    string.Equals(r.CheckNumber, check, StringComparison.Ordinal) &&
                    r.Amount == amount))
            {
                return Result<(long, Guid)>.Conflict(
                    "A check with the same routing number, check number, and amount is already queued, processing, or deposited (all locations).");
            }

            if (rows.Any(r =>
                    ActiveStatus(r.StatusTypeID) &&
                    string.Equals(r.ImageFingerprintSha256, imageFingerprintSha256Hex, StringComparison.OrdinalIgnoreCase)))
            {
                return Result<(long, Guid)>.Conflict(
                    "The same front and rear images were already submitted while an earlier item is still active.");
            }

            var nextId = rows.Count == 0 ? 1 : rows.Max(r => r.RdcCheckDepositID) + 1;
            var utc = DateTime.UtcNow;
            var row = new RdcCheckDepositSqlRow
            {
                RdcCheckDepositID = nextId,
                RecordDateTime = utc,
                LastUpdate = utc,
                BankingDate = bankingDate,
                SiteID = payload.SiteId,
                AccountOrderItemID = payload.AccountOrderItemId,
                AccountNumber = Truncate(payload.Micr.AccountNumber.Trim(), 50),
                RoutingNumber = Truncate(routing, 50),
                CheckNumber = Truncate(check, 50),
                Amount = amount,
                EmployeeID = payload.EmployeeId,
                StatusTypeID = 1,
                DeviceID = Truncate(payload.DeviceId, 50),
                AppVersion = Truncate(payload.AppVersion, 50),
                IPAddress = Truncate(payload.IpAddress, 50),
                ImageFingerprintSha256 = imageFingerprintSha256Hex,
                FrontImageStoredPath = Truncate(storedImagePaths.RelativeFrontPath, 1024),
                RearImageStoredPath = Truncate(storedImagePaths.RelativeRearPath, 1024),
                SubmissionGuid = submissionGuid,
                DepositAccountNumber = Truncate(resolvedCreditAccountDigits, 17),
            };
            rows.Add(row);
            await SaveFileUnlockedAsync(file, cancellationToken).ConfigureAwait(false);
            _logger.LogInformation("Dev local DB: enqueued RdcCheckDepositID {Id}", nextId);
            return Result.Success((nextId, submissionGuid));
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<IReadOnlyList<WfedQueuedDepositDetail>> GetQueuedForBankingDayAsync(
        DateOnly bankingDate,
        CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var file = await LoadFileUnlockedAsync(cancellationToken).ConfigureAwait(false);
            return file.RdcCheckDeposit
                .Where(r => r.StatusTypeID == 1 && r.BankingDate == bankingDate)
                .OrderBy(r => r.RdcCheckDepositID)
                .Select(ToDetail)
                .ToList();
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<IReadOnlyList<WfedQueuedDepositDetail>> GetDetailsByIdsAsync(
        IReadOnlyList<long> ids,
        CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var set = ids.ToHashSet();
            var file = await LoadFileUnlockedAsync(cancellationToken).ConfigureAwait(false);
            return file.RdcCheckDeposit
                .Where(r => set.Contains(r.RdcCheckDepositID))
                .OrderBy(r => r.RdcCheckDepositID)
                .Select(ToDetail)
                .ToList();
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<IReadOnlyList<RdcCheckDepositSqlRow>> GetByBatchCorrelationIdAsync(
        Guid batchCorrelationId,
        CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var file = await LoadFileUnlockedAsync(cancellationToken).ConfigureAwait(false);
            var overlay = file.LocalTest?.ActiveBatchCorrelationIdByRdcCheckDepositID;
            if (overlay is null || overlay.Count == 0)
                return Array.Empty<RdcCheckDepositSqlRow>();

            return file.RdcCheckDeposit
                .Where(r =>
                    overlay.TryGetValue(r.RdcCheckDepositID, out var g) &&
                    g == batchCorrelationId)
                .OrderBy(r => r.RdcCheckDepositID)
                .ToList();
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<Result> TransitionToProcessingAsync(
        IReadOnlyList<long> rdcCheckDepositIds,
        Guid batchCorrelationId,
        CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var file = await LoadFileUnlockedAsync(cancellationToken).ConfigureAwait(false);
            var rows = file.RdcCheckDeposit;
            var utc = DateTime.UtcNow;
            var updated = 0;
            file.LocalTest ??= new RdcCheckDepositLocalTestOverlay();
            var map = file.LocalTest.ActiveBatchCorrelationIdByRdcCheckDepositID;
            foreach (var id in rdcCheckDepositIds)
            {
                var r = rows.FirstOrDefault(x => x.RdcCheckDepositID == id);
                if (r is null || r.StatusTypeID != 1)
                    continue;
                r.StatusTypeID = 2;
                r.LastUpdate = utc;
                map[id] = batchCorrelationId;
                updated++;
            }

            if (updated != rdcCheckDepositIds.Count)
            {
                return Result.Error(
                    "Could not move all deposits to Processing; another process may have changed status, or ids are invalid.");
            }

            await SaveFileUnlockedAsync(file, cancellationToken).ConfigureAwait(false);
            return Result.Success();
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<Result> TransitionToDepositedAsync(
        IReadOnlyList<long> rdcCheckDepositIds,
        CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var file = await LoadFileUnlockedAsync(cancellationToken).ConfigureAwait(false);
            var rows = file.RdcCheckDeposit;
            var utc = DateTime.UtcNow;
            foreach (var id in rdcCheckDepositIds)
            {
                var r = rows.FirstOrDefault(x => x.RdcCheckDepositID == id);
                if (r is null || r.StatusTypeID != 2)
                    return Result.Error(
                        "Could not mark all deposits as Deposited; expected rows were not in Processing status.");
                r.StatusTypeID = 4;
                r.LastUpdate = utc;
                file.LocalTest?.ActiveBatchCorrelationIdByRdcCheckDepositID.Remove(id);
            }

            await SaveFileUnlockedAsync(file, cancellationToken).ConfigureAwait(false);
            return Result.Success();
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<Result> RevertToQueuedAsync(
        IReadOnlyList<long> rdcCheckDepositIds,
        CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var file = await LoadFileUnlockedAsync(cancellationToken).ConfigureAwait(false);
            var rows = file.RdcCheckDeposit;
            var utc = DateTime.UtcNow;
            foreach (var id in rdcCheckDepositIds)
            {
                var r = rows.FirstOrDefault(x => x.RdcCheckDepositID == id);
                if (r is null || r.StatusTypeID != 2)
                    continue;
                r.StatusTypeID = 1;
                r.LastUpdate = utc;
                file.LocalTest?.ActiveBatchCorrelationIdByRdcCheckDepositID.Remove(id);
            }

            await SaveFileUnlockedAsync(file, cancellationToken).ConfigureAwait(false);
            return Result.Success();
        }
        finally
        {
            _gate.Release();
        }
    }

    private static WfedQueuedDepositDetail ToDetail(RdcCheckDepositSqlRow r) =>
        new(
            r.RdcCheckDepositID,
            r.SiteID,
            r.BankingDate,
            r.RoutingNumber,
            r.AccountNumber,
            r.CheckNumber,
            r.Amount,
            r.DepositAccountNumber,
            r.FrontImageStoredPath,
            r.RearImageStoredPath,
            r.ImageFingerprintSha256,
            r.EmployeeID,
            r.SubmissionGuid);

    private static bool ActiveStatus(int statusTypeId) => statusTypeId is 1 or 2 or 4;

    private static string Truncate(string value, int max) =>
        value.Length <= max ? value : value[..max];

    private sealed class LegacyDepositsFileDto
    {
        public List<LegacyDepositRow>? Deposits { get; set; }
    }

    private sealed class LegacyDepositRow
    {
        public long RdcCheckDepositId { get; set; }

        public Guid SubmissionGuid { get; set; }

        public DateOnly BankingDate { get; set; }

        public int SiteId { get; set; }

        public int AccountOrderItemId { get; set; }

        public string AccountNumber { get; set; } = string.Empty;

        public string RoutingNumber { get; set; } = string.Empty;

        public string CheckNumber { get; set; } = string.Empty;

        public decimal Amount { get; set; }

        public int EmployeeId { get; set; }

        public int StatusTypeId { get; set; }

        public string DeviceId { get; set; } = string.Empty;

        public string AppVersion { get; set; } = string.Empty;

        public string IpAddress { get; set; } = string.Empty;

        public string ImageFingerprintSha256 { get; set; } = string.Empty;

        public string FrontImageStoredPath { get; set; } = string.Empty;

        public string RearImageStoredPath { get; set; } = string.Empty;

        public string? DepositAccountNumber { get; set; }

        public Guid? ActiveBatchCorrelationId { get; set; }
    }
}
