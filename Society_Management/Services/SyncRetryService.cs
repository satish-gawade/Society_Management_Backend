using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Society_Management.Data;
using Society_Management.Models.DTOs.Sync;
using Society_Management.Models.Entities;
using System.Diagnostics;
using System.Text.Json;

namespace Society_Management.Services;

public interface ISyncRetryService
{
    // Retry queue operations
    Task<Guid> QueueForRetryAsync(OfflineSyncOperation operation, string errorCode, string? errorMessage, Exception? exception = null);
    Task<RetryItemListResponse> GetRetryItemsAsync(RetryItemQuery query);
    Task<RetryItemDetail?> GetRetryItemByIdAsync(Guid retryId);
    Task<ManualRetryResponse> ManualRetryAsync(ManualRetryRequest request, Guid userId);
    Task<int> ProcessPendingRetriesAsync(int batchSize);

    // Dead-letter operations
    Task<DeadLetterListResponse> GetDeadLetterItemsAsync(DeadLetterQuery query);
    Task<DeadLetterItemDetail?> GetDeadLetterItemByIdAsync(Guid deadLetterId);
    Task<RequeueDeadLetterResponse> RequeueDeadLetterItemsAsync(RequeueDeadLetterRequest request, Guid userId);
    Task<DiscardDeadLetterResponse> DiscardDeadLetterItemsAsync(DiscardDeadLetterRequest request, Guid userId);

    // Statistics and health
    Task<ErrorStatisticsResponse> GetErrorStatisticsAsync(ErrorStatisticsQuery query);
    Task<SyncHealthResponse> GetSyncHealthAsync();
    Task<RetryQueueStatistics> GetRetryQueueStatisticsAsync(Guid? societyId = null);

    // Cleanup
    Task<int> CleanupOldRecordsAsync(int retainDays);

    // Utility
    bool IsRetryableError(string errorCode);
    TimeSpan CalculateNextRetryDelay(int retryCount);
}

public class SyncRetryService : ISyncRetryService
{
    private readonly SocietyManagementDbContext _context;
    private readonly ILogger<SyncRetryService> _logger;
    private readonly SyncRetrySettings _settings;
    private readonly IOfflineSyncService _syncService;
    private readonly IServiceBusDeadLetterSender? _serviceBusSender;

    private static readonly Random _jitterRandom = new();

    public SyncRetryService(
        SocietyManagementDbContext context,
        ILogger<SyncRetryService> logger,
        IOptions<SyncRetrySettings> settings,
        IOfflineSyncService syncService,
        IServiceBusDeadLetterSender? serviceBusSender = null)
    {
        _context = context;
        _logger = logger;
        _settings = settings.Value;
        _syncService = syncService;
        _serviceBusSender = serviceBusSender;

        if (_settings.EnableServiceBusDeadLetter && _serviceBusSender == null)
        {
            _logger.LogWarning("Service Bus dead-letter is enabled but no sender is configured. Messages will be stored locally only.");
        }
    }

    #region Retry Queue Operations

    public async Task<Guid> QueueForRetryAsync(
        OfflineSyncOperation operation,
        string errorCode,
        string? errorMessage,
        Exception? exception = null)
    {
        // Check if error is retryable
        if (!IsRetryableError(errorCode))
        {
            _logger.LogInformation(
                "Error {ErrorCode} is not retryable, sending directly to dead-letter: {TempId}",
                errorCode, operation.TempId);

            await SendToDeadLetterAsync(operation, errorCode, errorMessage, "NonRetryableError", 0, null);
            return Guid.Empty;
        }

        var session = await _context.OfflineSyncSessions.FindAsync(operation.SessionId);

        var retryItem = new SyncRetryItem
        {
            RetryId = Guid.NewGuid(),
            OriginalOperationId = operation.OperationId,
            SessionId = operation.SessionId,
            UserId = session?.UserId ?? Guid.Empty,
            SocietyId = session?.SocietyId,
            DeviceId = session?.DeviceType ?? "Unknown",
            EntityType = operation.EntityType,
            OperationType = operation.OperationType,
            TempId = operation.TempId,
            ServerId = operation.ServerId,
            Payload = operation.Payload,
            PayloadHash = operation.PayloadHash,
            ErrorCode = errorCode,
            ErrorMessage = errorMessage?.Length > 2000 ? errorMessage[..2000] : errorMessage,
            ExceptionType = exception?.GetType().FullName,
            StackTrace = exception?.StackTrace,
            RetryCount = 0,
            MaxRetries = _settings.MaxRetryAttempts,
            Status = "Pending",
            Priority = GetPriority(operation.EntityType),
            NextRetryAt = DateTime.UtcNow.Add(CalculateNextRetryDelay(0)),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            RetryHistory = JsonSerializer.Serialize(new List<RetryAttemptInfo>
            {
                new()
                {
                    AttemptNumber = 0,
                    AttemptedAt = DateTime.UtcNow,
                    Result = "Initial Failure",
                    ErrorCode = errorCode,
                    ErrorMessage = errorMessage,
                    DurationMs = 0
                }
            })
        };

        _context.Set<SyncRetryItem>().Add(retryItem);
        await _context.SaveChangesAsync();

        _logger.LogInformation(
            "Queued operation for retry: RetryId={RetryId}, TempId={TempId}, ErrorCode={ErrorCode}, NextRetry={NextRetry}",
            retryItem.RetryId, operation.TempId, errorCode, retryItem.NextRetryAt);

        // Update error statistics
        await UpdateErrorStatisticsAsync(session?.SocietyId, errorCode, operation.EntityType);

        return retryItem.RetryId;
    }

    public async Task<RetryItemListResponse> GetRetryItemsAsync(RetryItemQuery query)
    {
        var queryable = _context.Set<SyncRetryItem>().AsQueryable();

        if (query.SocietyId.HasValue)
            queryable = queryable.Where(r => r.SocietyId == query.SocietyId);

        if (query.UserId.HasValue)
            queryable = queryable.Where(r => r.UserId == query.UserId);

        if (!string.IsNullOrEmpty(query.DeviceId))
            queryable = queryable.Where(r => r.DeviceId == query.DeviceId);

        if (!string.IsNullOrEmpty(query.EntityType))
            queryable = queryable.Where(r => r.EntityType == query.EntityType);

        if (!string.IsNullOrEmpty(query.ErrorCode))
            queryable = queryable.Where(r => r.ErrorCode == query.ErrorCode);

        if (!string.IsNullOrEmpty(query.Status))
            queryable = queryable.Where(r => r.Status == query.Status);

        if (query.CreatedAfter.HasValue)
            queryable = queryable.Where(r => r.CreatedAt >= query.CreatedAfter);

        if (query.CreatedBefore.HasValue)
            queryable = queryable.Where(r => r.CreatedAt <= query.CreatedBefore);

        var totalCount = await queryable.CountAsync();

        var items = await queryable
            .OrderBy(r => r.Priority)
            .ThenBy(r => r.NextRetryAt)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(r => new RetryItemSummary
            {
                RetryId = r.RetryId,
                OriginalOperationId = r.OriginalOperationId,
                TempId = r.TempId,
                EntityType = r.EntityType,
                OperationType = r.OperationType,
                ErrorCode = r.ErrorCode,
                ErrorMessage = r.ErrorMessage,
                RetryCount = r.RetryCount,
                MaxRetries = r.MaxRetries,
                Status = r.Status,
                NextRetryAt = r.NextRetryAt,
                LastRetryAt = r.LastRetryAt,
                CreatedAt = r.CreatedAt
            })
            .ToListAsync();

        return new RetryItemListResponse
        {
            Items = items,
            TotalCount = totalCount,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalPages = (int)Math.Ceiling(totalCount / (double)query.PageSize),
            Statistics = await GetRetryQueueStatisticsAsync(query.SocietyId)
        };
    }

    public async Task<RetryItemDetail?> GetRetryItemByIdAsync(Guid retryId)
    {
        var item = await _context.Set<SyncRetryItem>()
            .FirstOrDefaultAsync(r => r.RetryId == retryId);

        if (item == null) return null;

        var history = !string.IsNullOrEmpty(item.RetryHistory)
            ? JsonSerializer.Deserialize<List<RetryAttemptInfo>>(item.RetryHistory) ?? []
            : [];

        return new RetryItemDetail
        {
            RetryId = item.RetryId,
            OriginalOperationId = item.OriginalOperationId,
            SessionId = item.SessionId,
            UserId = item.UserId,
            SocietyId = item.SocietyId,
            DeviceId = item.DeviceId,
            TempId = item.TempId,
            ServerId = item.ServerId,
            EntityType = item.EntityType,
            OperationType = item.OperationType,
            ErrorCode = item.ErrorCode,
            ErrorMessage = item.ErrorMessage,
            ExceptionType = item.ExceptionType,
            StackTrace = item.StackTrace,
            RetryCount = item.RetryCount,
            MaxRetries = item.MaxRetries,
            Status = item.Status,
            Priority = item.Priority,
            NextRetryAt = item.NextRetryAt,
            LastRetryAt = item.LastRetryAt,
            CreatedAt = item.CreatedAt,
            SucceededAt = item.SucceededAt,
            ResultServerId = item.ResultServerId,
            Payload = !string.IsNullOrEmpty(item.Payload)
                ? JsonSerializer.Deserialize<object>(item.Payload)
                : null,
            RetryHistory = history
        };
    }

    public async Task<ManualRetryResponse> ManualRetryAsync(ManualRetryRequest request, Guid userId)
    {
        var stopwatch = Stopwatch.StartNew();
        var response = new ManualRetryResponse
        {
            ProcessedAt = DateTime.UtcNow
        };

        List<SyncRetryItem> itemsToRetry;

        if (request.RetryIds?.Any() == true)
        {
            itemsToRetry = await _context.Set<SyncRetryItem>()
                .Where(r => request.RetryIds.Contains(r.RetryId))
                .Where(r => r.Status == "Pending" || r.Status == "Failed")
                .ToListAsync();
        }
        else if (request.Filter != null)
        {
            var query = _context.Set<SyncRetryItem>()
                .Where(r => r.Status == "Pending" || r.Status == "Failed");

            if (request.Filter.SocietyId.HasValue)
                query = query.Where(r => r.SocietyId == request.Filter.SocietyId);

            if (!string.IsNullOrEmpty(request.Filter.DeviceId))
                query = query.Where(r => r.DeviceId == request.Filter.DeviceId);

            if (!string.IsNullOrEmpty(request.Filter.EntityType))
                query = query.Where(r => r.EntityType == request.Filter.EntityType);

            if (!string.IsNullOrEmpty(request.Filter.ErrorCode))
                query = query.Where(r => r.ErrorCode == request.Filter.ErrorCode);

            itemsToRetry = await query.Take(_settings.ProcessingBatchSize).ToListAsync();
        }
        else
        {
            return response;
        }

        response.TotalQueued = itemsToRetry.Count;

        foreach (var item in itemsToRetry)
        {
            try
            {
                if (request.ResetRetryCount)
                {
                    item.RetryCount = 0;
                }

                if (request.ProcessImmediately)
                {
                    var result = await ProcessSingleRetryAsync(item);
                    response.Results.Add(new RetryResultItem
                    {
                        RetryId = item.RetryId,
                        TempId = item.TempId,
                        Status = item.Status,
                        ResultServerId = item.ResultServerId,
                        ErrorCode = result.Success ? null : item.ErrorCode,
                        ErrorMessage = result.Success ? null : item.ErrorMessage
                    });

                    if (result.Success)
                        response.SuccessCount++;
                    else
                        response.FailedCount++;
                }
                else
                {
                    item.Status = "Pending";
                    item.NextRetryAt = DateTime.UtcNow;
                    item.UpdatedAt = DateTime.UtcNow;
                    response.SkippedCount++;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing manual retry for {RetryId}", item.RetryId);
                response.FailedCount++;
                response.Results.Add(new RetryResultItem
                {
                    RetryId = item.RetryId,
                    TempId = item.TempId,
                    Status = "Failed",
                    ErrorMessage = ex.Message
                });
            }
        }

        await _context.SaveChangesAsync();
        response.ProcessingDurationMs = stopwatch.ElapsedMilliseconds;

        _logger.LogInformation(
            "Manual retry completed: Success={Success}, Failed={Failed}, Duration={Duration}ms",
            response.SuccessCount, response.FailedCount, response.ProcessingDurationMs);

        return response;
    }

    public async Task<int> ProcessPendingRetriesAsync(int batchSize)
    {
        var now = DateTime.UtcNow;
        var processedCount = 0;

        var pendingItems = await _context.Set<SyncRetryItem>()
            .Where(r => r.Status == "Pending" && r.NextRetryAt <= now)
            .OrderBy(r => r.Priority)
            .ThenBy(r => r.NextRetryAt)
            .Take(batchSize)
            .ToListAsync();

        foreach (var item in pendingItems)
        {
            try
            {
                await ProcessSingleRetryAsync(item);
                processedCount++;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error processing retry {RetryId}", item.RetryId);
            }
        }

        if (processedCount > 0)
        {
            await _context.SaveChangesAsync();
            _logger.LogInformation("Processed {Count} retry items", processedCount);
        }

        return processedCount;
    }

    private async Task<(bool Success, Guid? ServerId)> ProcessSingleRetryAsync(SyncRetryItem item)
    {
        var stopwatch = Stopwatch.StartNew();
        item.Status = "Processing";
        item.RetryCount++;
        item.LastRetryAt = DateTime.UtcNow;
        item.UpdatedAt = DateTime.UtcNow;

        var history = !string.IsNullOrEmpty(item.RetryHistory)
            ? JsonSerializer.Deserialize<List<RetryAttemptInfo>>(item.RetryHistory) ?? []
            : [];

        try
        {
            // Recreate the operation from the stored data
            var payload = !string.IsNullOrEmpty(item.Payload)
                ? JsonSerializer.Deserialize<object>(item.Payload)
                : new object();

            var operation = new SyncOperation
            {
                TempId = item.TempId,
                EntityType = item.EntityType,
                OperationType = item.OperationType,
                ServerId = item.ServerId,
                Data = payload!,
                SequenceNumber = 0,
                ClientTimestamp = item.CreatedAt
            };

            // Get session info for context
            var session = await _context.OfflineSyncSessions
                .FirstOrDefaultAsync(s => s.SessionId == item.SessionId);

            if (session == null)
            {
                throw new InvalidOperationException("Original session not found");
            }

            // Process the operation (this would call back into OfflineSyncService)
            // For now, we'll simulate the retry logic
            var result = await RetryOperationAsync(item, operation, session);

            if (result.Success)
            {
                item.Status = "Succeeded";
                item.SucceededAt = DateTime.UtcNow;
                item.ResultServerId = result.ServerId;

                history.Add(new RetryAttemptInfo
                {
                    AttemptNumber = item.RetryCount,
                    AttemptedAt = DateTime.UtcNow,
                    Result = "Success",
                    DurationMs = stopwatch.ElapsedMilliseconds
                });

                // Update statistics
                await UpdateSuccessStatisticsAsync(item);

                _logger.LogInformation(
                    "Retry succeeded: RetryId={RetryId}, TempId={TempId}, ServerId={ServerId}, Attempts={Attempts}",
                    item.RetryId, item.TempId, result.ServerId, item.RetryCount);

                return (true, result.ServerId);
            }
            else
            {
                throw new Exception(result.ErrorMessage ?? "Retry failed");
            }
        }
        catch (Exception ex)
        {
            history.Add(new RetryAttemptInfo
            {
                AttemptNumber = item.RetryCount,
                AttemptedAt = DateTime.UtcNow,
                Result = "Failed",
                ErrorCode = item.ErrorCode,
                ErrorMessage = ex.Message,
                DurationMs = stopwatch.ElapsedMilliseconds
            });

            if (item.RetryCount >= item.MaxRetries)
            {
                // Move to dead-letter
                item.Status = "DeadLettered";
                await SendToDeadLetterFromRetryAsync(item, history);

                _logger.LogWarning(
                    "Max retries exceeded, dead-lettered: RetryId={RetryId}, TempId={TempId}",
                    item.RetryId, item.TempId);
            }
            else
            {
                item.Status = "Pending";
                item.NextRetryAt = DateTime.UtcNow.Add(CalculateNextRetryDelay(item.RetryCount));
                item.ErrorMessage = ex.Message;

                _logger.LogInformation(
                    "Retry failed, scheduling next attempt: RetryId={RetryId}, NextRetry={NextRetry}",
                    item.RetryId, item.NextRetryAt);
            }

            return (false, null);
        }
        finally
        {
            item.RetryHistory = JsonSerializer.Serialize(history);
        }
    }

    private async Task<(bool Success, Guid? ServerId, string? ErrorMessage)> RetryOperationAsync(
        SyncRetryItem item,
        SyncOperation operation,
        OfflineSyncSession session)
    {
        // This is a simplified retry - in production, this would integrate more closely
        // with the OfflineSyncService to actually reprocess the operation
        try
        {
            // For demonstration, we'll just check if the original operation can be recovered
            var originalOp = await _context.OfflineSyncOperations
                .FirstOrDefaultAsync(o => o.OperationId == item.OriginalOperationId);

            if (originalOp == null)
            {
                return (false, null, "Original operation not found");
            }

            // Simulate success for certain conditions (in production, actually retry the operation)
            // This would integrate with the actual sync processing logic

            return (false, null, "Retry processing not fully implemented - integrate with OfflineSyncService");
        }
        catch (Exception ex)
        {
            return (false, null, ex.Message);
        }
    }

    #endregion

    #region Dead-Letter Operations

    private async Task SendToDeadLetterAsync(
        OfflineSyncOperation operation,
        string errorCode,
        string? errorMessage,
        string reason,
        int totalRetries,
        List<RetryAttemptInfo>? history)
    {
        var session = await _context.OfflineSyncSessions.FindAsync(operation.SessionId);

        var deadLetterItem = new SyncDeadLetterItem
        {
            DeadLetterId = Guid.NewGuid(),
            OriginalOperationId = operation.OperationId,
            SessionId = operation.SessionId,
            UserId = session?.UserId ?? Guid.Empty,
            SocietyId = session?.SocietyId,
            DeviceId = session?.DeviceType ?? "Unknown",
            EntityType = operation.EntityType,
            OperationType = operation.OperationType,
            TempId = operation.TempId,
            Payload = operation.Payload,
            Reason = reason,
            LastErrorCode = errorCode,
            LastErrorMessage = errorMessage,
            TotalRetries = totalRetries,
            RetryHistory = history != null ? JsonSerializer.Serialize(history) : null,
            Status = "Pending",
            CreatedAt = DateTime.UtcNow
        };

        _context.Set<SyncDeadLetterItem>().Add(deadLetterItem);
        await _context.SaveChangesAsync();

        // Send to Service Bus if enabled and configured
        if (_serviceBusSender != null)
        {
            await SendToServiceBusAsync(deadLetterItem);
        }

        _logger.LogWarning(
            "Operation dead-lettered: DeadLetterId={DeadLetterId}, TempId={TempId}, Reason={Reason}",
            deadLetterItem.DeadLetterId, operation.TempId, reason);
    }

    private async Task SendToDeadLetterFromRetryAsync(SyncRetryItem retryItem, List<RetryAttemptInfo> history)
    {
        var deadLetterItem = new SyncDeadLetterItem
        {
            DeadLetterId = Guid.NewGuid(),
            RetryItemId = retryItem.RetryId,
            OriginalOperationId = retryItem.OriginalOperationId,
            SessionId = retryItem.SessionId,
            UserId = retryItem.UserId,
            SocietyId = retryItem.SocietyId,
            DeviceId = retryItem.DeviceId,
            EntityType = retryItem.EntityType,
            OperationType = retryItem.OperationType,
            TempId = retryItem.TempId,
            Payload = retryItem.Payload,
            Reason = "MaxRetriesExceeded",
            LastErrorCode = retryItem.ErrorCode,
            LastErrorMessage = retryItem.ErrorMessage,
            TotalRetries = retryItem.RetryCount,
            RetryHistory = JsonSerializer.Serialize(history),
            Status = "Pending",
            CreatedAt = DateTime.UtcNow
        };

        _context.Set<SyncDeadLetterItem>().Add(deadLetterItem);

        // Update statistics
        await UpdateDeadLetterStatisticsAsync(retryItem);

        // Send to Service Bus if enabled and configured
        if (_serviceBusSender != null)
        {
            await SendToServiceBusAsync(deadLetterItem);
        }
    }

    private async Task SendToServiceBusAsync(SyncDeadLetterItem item)
    {
        try
        {
            var payload = new
            {
                item.DeadLetterId,
                item.OriginalOperationId,
                item.EntityType,
                item.OperationType,
                item.TempId,
                item.LastErrorCode,
                item.LastErrorMessage,
                item.TotalRetries,
                item.Reason,
                item.CreatedAt
            };

            var result = await _serviceBusSender!.SendMessageAsync(
                item.DeadLetterId.ToString(),
                $"SyncDeadLetter:{item.EntityType}",
                payload);

            if (result.Success)
            {
                item.SentToServiceBus = true;
                item.ServiceBusMessageId = result.MessageId;

                _logger.LogInformation(
                    "Dead-letter item sent to Service Bus: {DeadLetterId}",
                    item.DeadLetterId);
            }
            else
            {
                _logger.LogWarning(
                    "Failed to send dead-letter to Service Bus: {DeadLetterId}, Error: {Error}",
                    item.DeadLetterId, result.Error);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send dead-letter to Service Bus: {DeadLetterId}", item.DeadLetterId);
        }
    }

    public async Task<DeadLetterListResponse> GetDeadLetterItemsAsync(DeadLetterQuery query)
    {
        var queryable = _context.Set<SyncDeadLetterItem>().AsQueryable();

        if (query.SocietyId.HasValue)
            queryable = queryable.Where(d => d.SocietyId == query.SocietyId);

        if (!string.IsNullOrEmpty(query.EntityType))
            queryable = queryable.Where(d => d.EntityType == query.EntityType);

        if (!string.IsNullOrEmpty(query.Reason))
            queryable = queryable.Where(d => d.Reason == query.Reason);

        if (!string.IsNullOrEmpty(query.Status))
            queryable = queryable.Where(d => d.Status == query.Status);

        if (query.CreatedAfter.HasValue)
            queryable = queryable.Where(d => d.CreatedAt >= query.CreatedAfter);

        if (query.CreatedBefore.HasValue)
            queryable = queryable.Where(d => d.CreatedAt <= query.CreatedBefore);

        var totalCount = await queryable.CountAsync();

        var items = await queryable
            .OrderByDescending(d => d.CreatedAt)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(d => new DeadLetterItemSummary
            {
                DeadLetterId = d.DeadLetterId,
                OriginalOperationId = d.OriginalOperationId,
                TempId = d.TempId,
                EntityType = d.EntityType,
                OperationType = d.OperationType,
                Reason = d.Reason,
                LastErrorCode = d.LastErrorCode,
                LastErrorMessage = d.LastErrorMessage,
                TotalRetries = d.TotalRetries,
                Status = d.Status,
                CreatedAt = d.CreatedAt
            })
            .ToListAsync();

        return new DeadLetterListResponse
        {
            Items = items,
            TotalCount = totalCount,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalPages = (int)Math.Ceiling(totalCount / (double)query.PageSize),
            Statistics = await GetDeadLetterStatisticsAsync(query.SocietyId)
        };
    }

    public async Task<DeadLetterItemDetail?> GetDeadLetterItemByIdAsync(Guid deadLetterId)
    {
        var item = await _context.Set<SyncDeadLetterItem>()
            .FirstOrDefaultAsync(d => d.DeadLetterId == deadLetterId);

        if (item == null) return null;

        var history = !string.IsNullOrEmpty(item.RetryHistory)
            ? JsonSerializer.Deserialize<List<RetryAttemptInfo>>(item.RetryHistory) ?? []
            : [];

        return new DeadLetterItemDetail
        {
            DeadLetterId = item.DeadLetterId,
            RetryItemId = item.RetryItemId,
            OriginalOperationId = item.OriginalOperationId,
            SessionId = item.SessionId,
            UserId = item.UserId,
            SocietyId = item.SocietyId,
            DeviceId = item.DeviceId,
            TempId = item.TempId,
            EntityType = item.EntityType,
            OperationType = item.OperationType,
            Reason = item.Reason,
            LastErrorCode = item.LastErrorCode,
            LastErrorMessage = item.LastErrorMessage,
            TotalRetries = item.TotalRetries,
            Status = item.Status,
            SentToServiceBus = item.SentToServiceBus,
            ServiceBusMessageId = item.ServiceBusMessageId,
            ReviewNotes = item.ReviewNotes,
            ReviewedBy = item.ReviewedBy,
            ReviewedAt = item.ReviewedAt,
            CreatedAt = item.CreatedAt,
            Payload = !string.IsNullOrEmpty(item.Payload)
                ? JsonSerializer.Deserialize<object>(item.Payload)
                : null,
            RetryHistory = history
        };
    }

    public async Task<RequeueDeadLetterResponse> RequeueDeadLetterItemsAsync(
        RequeueDeadLetterRequest request,
        Guid userId)
    {
        var response = new RequeueDeadLetterResponse
        {
            ProcessedAt = DateTime.UtcNow
        };

        if (request.DeadLetterIds == null || !request.DeadLetterIds.Any())
            return response;

        var items = await _context.Set<SyncDeadLetterItem>()
            .Where(d => request.DeadLetterIds.Contains(d.DeadLetterId))
            .Where(d => d.Status == "Pending")
            .ToListAsync();

        response.TotalRequested = request.DeadLetterIds.Count;

        foreach (var item in items)
        {
            try
            {
                // Create new retry item
                var retryItem = new SyncRetryItem
                {
                    RetryId = Guid.NewGuid(),
                    OriginalOperationId = item.OriginalOperationId,
                    SessionId = item.SessionId,
                    UserId = item.UserId,
                    SocietyId = item.SocietyId,
                    DeviceId = item.DeviceId,
                    EntityType = item.EntityType,
                    OperationType = item.OperationType,
                    TempId = item.TempId,
                    Payload = item.Payload,
                    ErrorCode = item.LastErrorCode,
                    ErrorMessage = $"Requeued from dead-letter: {item.LastErrorMessage}",
                    RetryCount = request.ResetRetryCount ? 0 : item.TotalRetries,
                    MaxRetries = request.NewMaxRetries ?? _settings.MaxRetryAttempts,
                    Status = "Pending",
                    Priority = GetPriority(item.EntityType),
                    NextRetryAt = request.ProcessImmediately ? DateTime.UtcNow : DateTime.UtcNow.Add(CalculateNextRetryDelay(0)),
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                _context.Set<SyncRetryItem>().Add(retryItem);

                // Update dead-letter status
                item.Status = "Requeued";
                item.ReviewedBy = userId;
                item.ReviewedAt = DateTime.UtcNow;
                item.ReviewNotes = "Requeued for retry";

                response.RequeuedCount++;
                response.Results.Add(new RequeueResultItem
                {
                    DeadLetterId = item.DeadLetterId,
                    NewRetryId = retryItem.RetryId,
                    Status = "Requeued"
                });

                _logger.LogInformation(
                    "Dead-letter requeued: DeadLetterId={DeadLetterId}, NewRetryId={RetryId}",
                    item.DeadLetterId, retryItem.RetryId);
            }
            catch (Exception ex)
            {
                response.FailedCount++;
                response.Results.Add(new RequeueResultItem
                {
                    DeadLetterId = item.DeadLetterId,
                    Status = "Failed",
                    ErrorMessage = ex.Message
                });
            }
        }

        await _context.SaveChangesAsync();
        return response;
    }

    public async Task<DiscardDeadLetterResponse> DiscardDeadLetterItemsAsync(
        DiscardDeadLetterRequest request,
        Guid userId)
    {
        var response = new DiscardDeadLetterResponse
        {
            TotalRequested = request.DeadLetterIds.Count,
            ProcessedAt = DateTime.UtcNow
        };

        var items = await _context.Set<SyncDeadLetterItem>()
            .Where(d => request.DeadLetterIds.Contains(d.DeadLetterId))
            .Where(d => d.Status == "Pending")
            .ToListAsync();

        foreach (var item in items)
        {
            try
            {
                item.Status = "Discarded";
                item.ReviewedBy = userId;
                item.ReviewedAt = DateTime.UtcNow;
                item.ReviewNotes = request.Reason;
                response.DiscardedCount++;
            }
            catch
            {
                response.FailedCount++;
            }
        }

        await _context.SaveChangesAsync();

        _logger.LogInformation(
            "Dead-letter items discarded: Count={Count}, Reason={Reason}",
            response.DiscardedCount, request.Reason);

        return response;
    }

    private async Task<DeadLetterStatistics> GetDeadLetterStatisticsAsync(Guid? societyId)
    {
        var query = _context.Set<SyncDeadLetterItem>().AsQueryable();

        if (societyId.HasValue)
            query = query.Where(d => d.SocietyId == societyId);

        var stats = await query
            .GroupBy(d => 1)
            .Select(g => new
            {
                Total = g.Count(),
                PendingReview = g.Count(d => d.Status == "Pending"),
                Requeued = g.Count(d => d.Status == "Requeued"),
                Discarded = g.Count(d => d.Status == "Discarded")
            })
            .FirstOrDefaultAsync();

        var byReason = await query
            .GroupBy(d => d.Reason)
            .Select(g => new { Reason = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Reason, x => x.Count);

        var byEntityType = await query
            .GroupBy(d => d.EntityType)
            .Select(g => new { Type = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Type, x => x.Count);

        var byErrorCode = await query
            .GroupBy(d => d.LastErrorCode)
            .Select(g => new { Code = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Code, x => x.Count);

        return new DeadLetterStatistics
        {
            TotalCount = stats?.Total ?? 0,
            PendingReviewCount = stats?.PendingReview ?? 0,
            RequeuedCount = stats?.Requeued ?? 0,
            DiscardedCount = stats?.Discarded ?? 0,
            ByReason = byReason,
            ByEntityType = byEntityType,
            ByErrorCode = byErrorCode
        };
    }

    #endregion

    #region Statistics and Health

    public async Task<ErrorStatisticsResponse> GetErrorStatisticsAsync(ErrorStatisticsQuery query)
    {
        var startDate = query.StartDate ?? DateTime.UtcNow.AddDays(-30);
        var endDate = query.EndDate ?? DateTime.UtcNow;

        var retryQuery = _context.Set<SyncRetryItem>()
            .Where(r => r.CreatedAt >= startDate && r.CreatedAt <= endDate);

        if (query.SocietyId.HasValue)
            retryQuery = retryQuery.Where(r => r.SocietyId == query.SocietyId);

        if (!string.IsNullOrEmpty(query.EntityType))
            retryQuery = retryQuery.Where(r => r.EntityType == query.EntityType);

        if (!string.IsNullOrEmpty(query.ErrorCode))
            retryQuery = retryQuery.Where(r => r.ErrorCode == query.ErrorCode);

        var retryStats = await retryQuery
            .GroupBy(r => 1)
            .Select(g => new
            {
                Total = g.Count(),
                Succeeded = g.Count(r => r.Status == "Succeeded"),
                DeadLettered = g.Count(r => r.Status == "DeadLettered"),
                AvgRetries = g.Where(r => r.Status == "Succeeded").Average(r => (decimal?)r.RetryCount) ?? 0
            })
            .FirstOrDefaultAsync();

        var byErrorCode = await retryQuery
            .GroupBy(r => r.ErrorCode)
            .Select(g => new ErrorCodeStats
            {
                ErrorCode = g.Key,
                TotalCount = g.Count(),
                SucceededCount = g.Count(r => r.Status == "Succeeded"),
                DeadLetteredCount = g.Count(r => r.Status == "DeadLettered"),
                AvgRetries = g.Average(r => (decimal)r.RetryCount),
                IsRetryable = _settings.RetryableErrorCodes.Contains(g.Key)
            })
            .ToDictionaryAsync(x => x.ErrorCode, x => x);

        foreach (var stat in byErrorCode.Values)
        {
            stat.SuccessRate = stat.TotalCount > 0
                ? Math.Round(stat.SucceededCount * 100m / stat.TotalCount, 1)
                : 0;
        }

        var byEntityType = await retryQuery
            .GroupBy(r => r.EntityType)
            .Select(g => new { Type = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Type, x => x.Count);

        var response = new ErrorStatisticsResponse
        {
            StartDate = startDate,
            EndDate = endDate,
            SocietyId = query.SocietyId,
            TotalErrors = retryStats?.Total ?? 0,
            TotalRetried = retryStats?.Total ?? 0,
            TotalSucceeded = retryStats?.Succeeded ?? 0,
            TotalDeadLettered = retryStats?.DeadLettered ?? 0,
            SuccessRate = retryStats?.Total > 0
                ? Math.Round((retryStats.Succeeded * 100m / retryStats.Total), 1)
                : 0,
            AvgRetriesBeforeSuccess = retryStats?.AvgRetries ?? 0,
            ByErrorCode = byErrorCode,
            ByEntityType = byEntityType
        };

        // Daily trend
        response.DailyTrend = await retryQuery
            .GroupBy(r => r.CreatedAt.Date)
            .OrderBy(g => g.Key)
            .Select(g => new DailyErrorStats
            {
                Date = g.Key,
                TotalErrors = g.Count(),
                Retried = g.Count(),
                Succeeded = g.Count(r => r.Status == "Succeeded"),
                DeadLettered = g.Count(r => r.Status == "DeadLettered")
            })
            .ToListAsync();

        return response;
    }

    public async Task<SyncHealthResponse> GetSyncHealthAsync()
    {
        var response = new SyncHealthResponse
        {
            CheckedAt = DateTime.UtcNow,
            IsHealthy = true
        };

        // Retry queue health
        var pendingRetries = await _context.Set<SyncRetryItem>()
            .Where(r => r.Status == "Pending")
            .ToListAsync();

        var stuckThreshold = DateTime.UtcNow.AddHours(-1);
        var stuckCount = pendingRetries.Count(r => r.NextRetryAt < stuckThreshold);

        var last24h = DateTime.UtcNow.AddDays(-1);
        var recentRetries = await _context.Set<SyncRetryItem>()
            .Where(r => r.CreatedAt >= last24h)
            .ToListAsync();

        var successRate = recentRetries.Count > 0
            ? recentRetries.Count(r => r.Status == "Succeeded") * 100.0 / recentRetries.Count
            : 100;

        response.RetryQueue = new RetryQueueHealth
        {
            IsHealthy = stuckCount == 0 && successRate >= 50,
            PendingCount = pendingRetries.Count,
            StuckCount = stuckCount,
            OldestPending = pendingRetries.MinBy(r => r.NextRetryAt)?.NextRetryAt,
            SuccessRateLast24h = successRate
        };

        if (stuckCount > 0)
        {
            response.Warnings.Add($"{stuckCount} retry items are stuck (past scheduled time)");
            response.IsHealthy = false;
        }

        if (successRate < 50)
        {
            response.Warnings.Add($"Low retry success rate: {successRate:F1}%");
        }

        // Dead-letter queue health
        var unreviewedDeadLetters = await _context.Set<SyncDeadLetterItem>()
            .Where(d => d.Status == "Pending")
            .ToListAsync();

        response.DeadLetterQueue = new DeadLetterQueueHealth
        {
            IsHealthy = unreviewedDeadLetters.Count < 100,
            TotalCount = await _context.Set<SyncDeadLetterItem>().CountAsync(),
            UnreviewedCount = unreviewedDeadLetters.Count,
            OldestUnreviewed = unreviewedDeadLetters.MinBy(d => d.CreatedAt)?.CreatedAt
        };

        if (unreviewedDeadLetters.Count >= 100)
        {
            response.Warnings.Add($"{unreviewedDeadLetters.Count} dead-letter items awaiting review");
        }

        // Service Bus health
        if (_settings.EnableServiceBusDeadLetter)
        {
            var isServiceBusConnected = _serviceBusSender != null;
            response.ServiceBus = new ServiceBusHealth
            {
                IsConnected = isServiceBusConnected,
                QueueExists = isServiceBusConnected
            };

            if (!isServiceBusConnected)
            {
                response.Errors.Add("Service Bus connection not established");
                response.IsHealthy = false;
            }
        }

        return response;
    }

    public async Task<RetryQueueStatistics> GetRetryQueueStatisticsAsync(Guid? societyId = null)
    {
        var query = _context.Set<SyncRetryItem>().AsQueryable();

        if (societyId.HasValue)
            query = query.Where(r => r.SocietyId == societyId);

        var stats = await query
            .GroupBy(r => 1)
            .Select(g => new
            {
                Pending = g.Count(r => r.Status == "Pending"),
                Processing = g.Count(r => r.Status == "Processing"),
                Succeeded = g.Count(r => r.Status == "Succeeded"),
                Failed = g.Count(r => r.Status == "Failed" || r.Status == "DeadLettered"),
                DeadLettered = g.Count(r => r.Status == "DeadLettered")
            })
            .FirstOrDefaultAsync();

        var byErrorCode = await query
            .Where(r => r.Status == "Pending")
            .GroupBy(r => r.ErrorCode)
            .Select(g => new { Code = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Code, x => x.Count);

        var byEntityType = await query
            .Where(r => r.Status == "Pending")
            .GroupBy(r => r.EntityType)
            .Select(g => new { Type = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Type, x => x.Count);

        var oldestPending = await query
            .Where(r => r.Status == "Pending")
            .OrderBy(r => r.CreatedAt)
            .Select(r => r.CreatedAt)
            .FirstOrDefaultAsync();

        var nextScheduled = await query
            .Where(r => r.Status == "Pending")
            .OrderBy(r => r.NextRetryAt)
            .Select(r => r.NextRetryAt)
            .FirstOrDefaultAsync();

        return new RetryQueueStatistics
        {
            PendingCount = stats?.Pending ?? 0,
            ProcessingCount = stats?.Processing ?? 0,
            SucceededCount = stats?.Succeeded ?? 0,
            FailedCount = stats?.Failed ?? 0,
            DeadLetteredCount = stats?.DeadLettered ?? 0,
            OldestPendingAt = oldestPending == default ? null : oldestPending,
            NextScheduledRetry = nextScheduled == default ? null : nextScheduled,
            ByErrorCode = byErrorCode,
            ByEntityType = byEntityType
        };
    }

    #endregion

    #region Cleanup

    public async Task<int> CleanupOldRecordsAsync(int retainDays)
    {
        var cutoff = DateTime.UtcNow.AddDays(-retainDays);
        var count = 0;

        // Clean up succeeded retry items
        var succeededItems = await _context.Set<SyncRetryItem>()
            .Where(r => r.Status == "Succeeded" && r.SucceededAt < cutoff)
            .ToListAsync();

        _context.Set<SyncRetryItem>().RemoveRange(succeededItems);
        count += succeededItems.Count;

        // Clean up discarded dead-letter items
        var discardedItems = await _context.Set<SyncDeadLetterItem>()
            .Where(d => d.Status == "Discarded" && d.ReviewedAt < cutoff)
            .ToListAsync();

        _context.Set<SyncDeadLetterItem>().RemoveRange(discardedItems);
        count += discardedItems.Count;

        if (count > 0)
        {
            await _context.SaveChangesAsync();
            _logger.LogInformation("Cleaned up {Count} old sync retry/dead-letter records", count);
        }

        return count;
    }

    #endregion

    #region Utility Methods

    public bool IsRetryableError(string errorCode)
    {
        if (_settings.NonRetryableErrorCodes.Contains(errorCode))
            return false;

        return _settings.RetryableErrorCodes.Contains(errorCode) ||
               !_settings.NonRetryableErrorCodes.Contains(errorCode);
    }

    public TimeSpan CalculateNextRetryDelay(int retryCount)
    {
        // Exponential backoff with jitter
        var baseDelay = _settings.InitialRetryDelaySeconds * Math.Pow(_settings.RetryBackoffMultiplier, retryCount);
        var maxDelay = _settings.MaxRetryDelaySeconds;
        var delay = Math.Min(baseDelay, maxDelay);

        // Add jitter
        var jitterPercent = _settings.RetryJitterPercent / 100.0;
        var jitter = delay * jitterPercent * (_jitterRandom.NextDouble() * 2 - 1);
        delay += jitter;

        return TimeSpan.FromSeconds(Math.Max(delay, _settings.InitialRetryDelaySeconds));
    }

    private static int GetPriority(string entityType) => entityType switch
    {
        "Visitor" => 1,  // Highest priority - real-time security
        "Delivery" => 2,
        "Complaint" => 3,
        _ => 5
    };

    private async Task UpdateErrorStatisticsAsync(Guid? societyId, string errorCode, string entityType)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var stat = await _context.Set<SyncErrorStatistic>()
            .FirstOrDefaultAsync(s =>
                s.SocietyId == societyId &&
                s.StatDate == today &&
                s.ErrorCode == errorCode &&
                s.EntityType == entityType &&
                s.Hour == null);

        if (stat == null)
        {
            stat = new SyncErrorStatistic
            {
                StatisticId = Guid.NewGuid(),
                SocietyId = societyId,
                StatDate = today,
                ErrorCode = errorCode,
                EntityType = entityType,
                TotalCount = 0,
                CreatedAt = DateTime.UtcNow
            };
            _context.Set<SyncErrorStatistic>().Add(stat);
        }

        stat.TotalCount++;
        stat.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
    }

    private async Task UpdateSuccessStatisticsAsync(SyncRetryItem item)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var stat = await _context.Set<SyncErrorStatistic>()
            .FirstOrDefaultAsync(s =>
                s.SocietyId == item.SocietyId &&
                s.StatDate == today &&
                s.ErrorCode == item.ErrorCode &&
                s.EntityType == item.EntityType &&
                s.Hour == null);

        if (stat != null)
        {
            stat.RetriedSuccessCount++;
            stat.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }
    }

    private async Task UpdateDeadLetterStatisticsAsync(SyncRetryItem item)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var stat = await _context.Set<SyncErrorStatistic>()
            .FirstOrDefaultAsync(s =>
                s.SocietyId == item.SocietyId &&
                s.StatDate == today &&
                s.ErrorCode == item.ErrorCode &&
                s.EntityType == item.EntityType &&
                s.Hour == null);

        if (stat != null)
        {
            stat.DeadLetteredCount++;
            stat.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }
    }

    #endregion
}
