using Microsoft.EntityFrameworkCore;
using Society_Management.Data;
using Society_Management.Models.DTOs.Sync;
using Society_Management.Models.Entities;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Society_Management.Services;

/// <summary>
/// Conflict resolution strategies for offline sync
/// </summary>
public enum ConflictResolutionStrategy
{
    /// <summary>Last operation timestamp wins</summary>
    LastWriteWins,
    /// <summary>Client data always wins</summary>
    ClientWins,
    /// <summary>Server data always wins</summary>
    ServerWins,
    /// <summary>Merge fields automatically</summary>
    FieldLevelMerge,
    /// <summary>Require manual resolution</summary>
    ManualReview
}

/// <summary>
/// Duplicate detection strategies
/// </summary>
public enum DuplicateDetectionStrategy
{
    /// <summary>SHA256 hash of entire payload</summary>
    PayloadHash,
    /// <summary>Match on business key fields</summary>
    BusinessKey,
    /// <summary>Match on temp ID within time window</summary>
    TempIdWithinWindow,
    /// <summary>Combined payload hash + business key</summary>
    Combined
}

public interface IConflictResolutionService
{
    // Duplicate Detection
    Task<DuplicateCheckResult> CheckForDuplicateAsync(SyncOperation operation, Guid sessionId);
    Task<List<DuplicateMatch>> FindPotentialDuplicatesAsync(string entityType, object data, DateTime since, int limit = 10);

    // Conflict Detection
    Task<ConflictDetectionResult> DetectConflictAsync(SyncOperation operation, Guid? existingEntityId = null);
    Task<SequenceConflictResult> DetectSequenceConflictsAsync(List<SyncOperation> operations);

    // Conflict Resolution
    Task<MergeResult> MergeDataAsync(string entityType, object clientData, object serverData, ConflictResolutionStrategy strategy);
    Task<ResolveConflictResponse> ResolveConflictWithStrategyAsync(Guid conflictId, ConflictResolutionStrategy strategy, Guid userId, object? manualMergeData = null);
    Task<BatchResolveResult> BatchResolveConflictsAsync(List<BatchConflictResolution> resolutions, Guid userId);

    // Conflict Analysis
    Task<ConflictAnalysisReport> AnalyzeConflictsAsync(Guid? societyId, DateTime startDate, DateTime endDate);
    Task<List<ConflictPatternInfo>> GetConflictPatternsAsync(Guid? societyId, int daysBack = 30);

    // Idempotency
    Task<IdempotencyCheckResult> CheckIdempotencyAsync(string idempotencyKey, string entityType);
    Task RecordIdempotentOperationAsync(string idempotencyKey, string entityType, Guid resultEntityId, string payload);
}

public class ConflictResolutionService : IConflictResolutionService
{
    private readonly SocietyManagementDbContext _context;
    private readonly ILogger<ConflictResolutionService> _logger;

    // Field merge rules by entity type
    private static readonly Dictionary<string, List<string>> ServerAuthorityFields = new()
    {
        ["Visitor"] = ["VisitorId", "PassNumber", "CreatedAt", "CreatedBy"],
        ["Delivery"] = ["DeliveryId", "TrackingNumber", "CreatedAt", "CreatedBy"],
        ["Complaint"] = ["ComplaintId", "ComplaintNumber", "Status", "CreatedAt", "CreatedBy", "AssignedTo"]
    };

    private static readonly Dictionary<string, List<string>> ClientAuthorityFields = new()
    {
        ["Visitor"] = ["PhotoUrl", "SecurityRemarks", "Notes"],
        ["Delivery"] = ["PackagePhotoUrl", "CourierPhotoUrl", "Notes"],
        ["Complaint"] = ["Description", "Location"]
    };

    // Business key fields for duplicate detection
    private static readonly Dictionary<string, List<string>> BusinessKeyFields = new()
    {
        ["Visitor"] = ["Mobile", "UnitId", "EntryTime"],
        ["Delivery"] = ["AwbNumber", "CourierCompany", "UnitId"],
        ["Complaint"] = ["Subject", "Location", "RaisedBy"]
    };

    public ConflictResolutionService(
        SocietyManagementDbContext context,
        ILogger<ConflictResolutionService> logger)
    {
        _context = context;
        _logger = logger;
    }

    #region Duplicate Detection

    public async Task<DuplicateCheckResult> CheckForDuplicateAsync(SyncOperation operation, Guid sessionId)
    {
        var result = new DuplicateCheckResult
        {
            TempId = operation.TempId,
            EntityType = operation.EntityType,
            CheckedAt = DateTime.UtcNow
        };

        var payload = JsonSerializer.Serialize(operation.Data);
        var payloadHash = ComputeHash(payload);

        // Strategy 1: Exact payload hash match (24-hour window)
        var exactMatch = await _context.OfflineSyncOperations
            .Where(o => o.PayloadHash == payloadHash
                && o.EntityType == operation.EntityType
                && o.Status == "Success"
                && o.SessionId != sessionId
                && o.CreatedAt > DateTime.UtcNow.AddHours(-24))
            .Select(o => new { o.OperationId, o.ServerId, o.CreatedAt, o.SessionId })
            .FirstOrDefaultAsync();

        if (exactMatch != null)
        {
            result.IsDuplicate = true;
            result.DuplicateType = "ExactPayloadMatch";
            result.OriginalOperationId = exactMatch.OperationId;
            result.OriginalServerId = exactMatch.ServerId;
            result.OriginalTimestamp = exactMatch.CreatedAt;
            result.Confidence = 1.0m;
            result.RecommendedAction = "Skip";
            return result;
        }

        // Strategy 2: Same temp ID within session (retry detection)
        var tempIdMatch = await _context.OfflineSyncOperations
            .Where(o => o.TempId == operation.TempId
                && o.EntityType == operation.EntityType
                && o.Status == "Success"
                && o.CreatedAt > DateTime.UtcNow.AddHours(-24))
            .Select(o => new { o.OperationId, o.ServerId, o.CreatedAt, o.SessionId })
            .FirstOrDefaultAsync();

        if (tempIdMatch != null)
        {
            result.IsDuplicate = true;
            result.DuplicateType = "TempIdRetry";
            result.OriginalOperationId = tempIdMatch.OperationId;
            result.OriginalServerId = tempIdMatch.ServerId;
            result.OriginalTimestamp = tempIdMatch.CreatedAt;
            result.Confidence = 0.95m;
            result.RecommendedAction = "ReturnExistingId";
            return result;
        }

        // Strategy 3: Business key match (potential duplicate)
        var businessKeyDuplicate = await CheckBusinessKeyDuplicateAsync(operation);
        if (businessKeyDuplicate != null)
        {
            result.IsPotentialDuplicate = true;
            result.DuplicateType = "BusinessKeyMatch";
            result.OriginalServerId = businessKeyDuplicate.EntityId;
            result.OriginalTimestamp = businessKeyDuplicate.Timestamp;
            result.Confidence = businessKeyDuplicate.Confidence;
            result.RecommendedAction = businessKeyDuplicate.Confidence > 0.8m ? "ReviewOrMerge" : "Proceed";
            result.MatchedFields = businessKeyDuplicate.MatchedFields;
        }

        return result;
    }

    public async Task<List<DuplicateMatch>> FindPotentialDuplicatesAsync(string entityType, object data, DateTime since, int limit = 10)
    {
        var matches = new List<DuplicateMatch>();
        var jsonData = JsonSerializer.Serialize(data);

        switch (entityType)
        {
            case "Visitor":
                var visitorData = JsonSerializer.Deserialize<SyncVisitorEntry>(jsonData,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                if (visitorData != null)
                {
                    matches = await FindVisitorDuplicatesAsync(visitorData, since, limit);
                }
                break;

            case "Delivery":
                var deliveryData = JsonSerializer.Deserialize<SyncDeliveryEntry>(jsonData,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                if (deliveryData != null)
                {
                    matches = await FindDeliveryDuplicatesAsync(deliveryData, since, limit);
                }
                break;
        }

        return matches;
    }

    private async Task<List<DuplicateMatch>> FindVisitorDuplicatesAsync(SyncVisitorEntry data, DateTime since, int limit)
    {
        // Find visitors with same mobile + unit within time window
        var entryWindowStart = data.EntryTime.AddMinutes(-30);
        var entryWindowEnd = data.EntryTime.AddMinutes(30);

        return await _context.Visitors
            .Where(v => v.Mobile == data.Mobile
                && v.UnitId == data.UnitId
                && v.EntryTime >= entryWindowStart
                && v.EntryTime <= entryWindowEnd
                && v.CreatedAt > since)
            .OrderByDescending(v => v.CreatedAt)
            .Take(limit)
            .Select(v => new DuplicateMatch
            {
                EntityId = v.VisitorId,
                EntityType = "Visitor",
                Confidence = 0.9m,
                MatchedFields = new List<string> { "Mobile", "UnitId", "EntryTime" },
                Timestamp = v.CreatedAt,
                Summary = $"Visitor {v.Name} ({v.Mobile}) at Unit {v.UnitId}"
            })
            .ToListAsync();
    }

    private async Task<List<DuplicateMatch>> FindDeliveryDuplicatesAsync(SyncDeliveryEntry data, DateTime since, int limit)
    {
        // Find deliveries with same AWB number or same courier at unit
        return await _context.Deliveries
            .Where(d => (d.AwbNumber == data.AwbNumber && !string.IsNullOrEmpty(data.AwbNumber))
                || (d.UnitId == data.UnitId
                    && d.CourierCompany == data.CourierCompany
                    && d.EntryTime >= data.EntryTime.AddMinutes(-15)
                    && d.EntryTime <= data.EntryTime.AddMinutes(15)))
            .Where(d => d.CreatedAt > since)
            .OrderByDescending(d => d.CreatedAt)
            .Take(limit)
            .Select(d => new DuplicateMatch
            {
                EntityId = d.DeliveryId,
                EntityType = "Delivery",
                Confidence = !string.IsNullOrEmpty(d.AwbNumber) && d.AwbNumber == data.AwbNumber ? 0.95m : 0.7m,
                MatchedFields = !string.IsNullOrEmpty(d.AwbNumber) && d.AwbNumber == data.AwbNumber
                    ? new List<string> { "AwbNumber" }
                    : new List<string> { "UnitId", "CourierCompany", "EntryTime" },
                Timestamp = d.CreatedAt,
                Summary = $"Delivery from {d.CourierCompany} (AWB: {d.AwbNumber ?? "N/A"})"
            })
            .ToListAsync();
    }

    private async Task<BusinessKeyMatch?> CheckBusinessKeyDuplicateAsync(SyncOperation operation)
    {
        var jsonData = JsonSerializer.Serialize(operation.Data);

        switch (operation.EntityType)
        {
            case "Visitor":
                var visitorData = JsonSerializer.Deserialize<SyncVisitorEntry>(jsonData,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                if (visitorData != null)
                {
                    var visitor = await _context.Visitors
                        .Where(v => v.Mobile == visitorData.Mobile
                            && v.UnitId == visitorData.UnitId
                            && v.EntryTime >= visitorData.EntryTime.AddMinutes(-5)
                            && v.EntryTime <= visitorData.EntryTime.AddMinutes(5))
                        .FirstOrDefaultAsync();

                    if (visitor != null)
                    {
                        return new BusinessKeyMatch
                        {
                            EntityId = visitor.VisitorId,
                            Timestamp = visitor.CreatedAt,
                            Confidence = 0.85m,
                            MatchedFields = ["Mobile", "UnitId", "EntryTime"]
                        };
                    }
                }
                break;

            case "Delivery":
                var deliveryData = JsonSerializer.Deserialize<SyncDeliveryEntry>(jsonData,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                if (deliveryData != null && !string.IsNullOrEmpty(deliveryData.AwbNumber))
                {
                    var delivery = await _context.Deliveries
                        .Where(d => d.AwbNumber == deliveryData.AwbNumber)
                        .FirstOrDefaultAsync();

                    if (delivery != null)
                    {
                        return new BusinessKeyMatch
                        {
                            EntityId = delivery.DeliveryId,
                            Timestamp = delivery.CreatedAt,
                            Confidence = 0.95m,
                            MatchedFields = ["AwbNumber"]
                        };
                    }
                }
                break;
        }

        return null;
    }

    #endregion

    #region Conflict Detection

    public async Task<ConflictDetectionResult> DetectConflictAsync(SyncOperation operation, Guid? existingEntityId = null)
    {
        var result = new ConflictDetectionResult
        {
            TempId = operation.TempId,
            EntityType = operation.EntityType,
            CheckedAt = DateTime.UtcNow
        };

        // Only check conflicts for Update/Delete operations
        if (operation.OperationType == "Create" && !existingEntityId.HasValue)
        {
            result.HasConflict = false;
            return result;
        }

        var entityId = existingEntityId ?? operation.ServerId;
        if (!entityId.HasValue)
        {
            result.HasConflict = false;
            return result;
        }

        // Get server version of the entity
        var serverData = await GetServerEntityDataAsync(operation.EntityType, entityId.Value);
        if (serverData == null)
        {
            // Entity was deleted on server
            if (operation.OperationType != "Delete")
            {
                result.HasConflict = true;
                result.ConflictType = "DeletedOnServer";
                result.Description = "The record was deleted on the server";
                result.ServerEntityId = entityId;
                result.SuggestedStrategy = ConflictResolutionStrategy.ClientWins;
            }
            return result;
        }

        // Check for version mismatch (server modified after client timestamp)
        var serverModifiedAt = GetEntityModifiedAt(serverData);
        if (serverModifiedAt.HasValue && serverModifiedAt.Value > operation.ClientTimestamp)
        {
            result.HasConflict = true;
            result.ConflictType = "ModifiedOnServer";
            result.Description = $"Record was modified on server at {serverModifiedAt:u}";
            result.ServerEntityId = entityId;
            result.ServerData = serverData;
            result.ServerModifiedAt = serverModifiedAt;

            // Analyze fields to determine best strategy
            result.ConflictingFields = IdentifyConflictingFields(
                operation.EntityType,
                operation.Data,
                serverData);

            // Suggest strategy based on field analysis
            result.SuggestedStrategy = DetermineStrategy(operation.EntityType, result.ConflictingFields);
        }

        return result;
    }

    public async Task<SequenceConflictResult> DetectSequenceConflictsAsync(List<SyncOperation> operations)
    {
        var result = new SequenceConflictResult
        {
            CheckedAt = DateTime.UtcNow,
            TotalOperations = operations.Count
        };

        // Group by entity and check for out-of-order operations
        var entityGroups = operations
            .Where(o => o.ServerId.HasValue)
            .GroupBy(o => new { o.EntityType, o.ServerId });

        foreach (var group in entityGroups)
        {
            var orderedByClient = group.OrderBy(o => o.SequenceNumber).ToList();
            var orderedByTimestamp = group.OrderBy(o => o.ClientTimestamp).ToList();

            // Check if sequence matches timestamp order
            for (int i = 0; i < orderedByClient.Count; i++)
            {
                if (orderedByClient[i].TempId != orderedByTimestamp[i].TempId)
                {
                    result.HasSequenceConflicts = true;
                    result.Conflicts.Add(new SequenceConflict
                    {
                        EntityType = group.Key.EntityType,
                        EntityId = group.Key.ServerId!.Value,
                        Operations = group.Select(o => new SequenceConflictOperation
                        {
                            TempId = o.TempId,
                            SequenceNumber = o.SequenceNumber,
                            ClientTimestamp = o.ClientTimestamp,
                            OperationType = o.OperationType
                        }).ToList(),
                        Recommendation = "Reorder by timestamp"
                    });
                    break;
                }
            }
        }

        // Check for circular dependencies (e.g., checkout before check-in)
        var visitorOps = operations
            .Where(o => o.EntityType == "Visitor" || o.EntityType == "VisitorCheckout")
            .ToList();

        foreach (var checkout in visitorOps.Where(o => o.EntityType == "VisitorCheckout"))
        {
            var checkoutData = JsonSerializer.Deserialize<SyncVisitorCheckout>(
                JsonSerializer.Serialize(checkout.Data),
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            // If this checkout references a temp ID, ensure the check-in comes first
            if (checkoutData != null)
            {
                var relatedCheckIn = visitorOps
                    .FirstOrDefault(o => o.EntityType == "Visitor" &&
                        o.SequenceNumber > checkout.SequenceNumber);

                if (relatedCheckIn != null)
                {
                    result.HasSequenceConflicts = true;
                    result.Conflicts.Add(new SequenceConflict
                    {
                        EntityType = "Visitor",
                        Operations = new List<SequenceConflictOperation>
                        {
                            new() { TempId = checkout.TempId, SequenceNumber = checkout.SequenceNumber, ClientTimestamp = checkout.ClientTimestamp },
                            new() { TempId = relatedCheckIn.TempId, SequenceNumber = relatedCheckIn.SequenceNumber, ClientTimestamp = relatedCheckIn.ClientTimestamp }
                        },
                        Recommendation = "Checkout must come after check-in",
                        CanAutoReorder = true
                    });
                }
            }
        }

        // Provide reordered sequence if conflicts can be auto-resolved
        if (result.HasSequenceConflicts && result.Conflicts.All(c => c.CanAutoReorder))
        {
            result.CanAutoResolve = true;
            result.ReorderedOperations = operations
                .OrderBy(o => o.ClientTimestamp)
                .ThenBy(o => GetOperationPriority(o.EntityType, o.OperationType))
                .Select((o, idx) =>
                {
                    o.SequenceNumber = idx + 1;
                    return o;
                })
                .ToList();
        }

        return result;
    }

    private static int GetOperationPriority(string entityType, string operationType)
    {
        // Create operations before updates/deletes
        // Check-in before checkout
        return (entityType, operationType) switch
        {
            ("Visitor", "Create") => 1,
            ("Delivery", "Create") => 1,
            ("Complaint", "Create") => 1,
            ("VisitorCheckout", _) => 2,
            ("DeliveryStatus", _) => 2,
            (_, "Update") => 3,
            (_, "Delete") => 4,
            _ => 5
        };
    }

    #endregion

    #region Conflict Resolution

    public async Task<MergeResult> MergeDataAsync(string entityType, object clientData, object serverData, ConflictResolutionStrategy strategy)
    {
        var result = new MergeResult
        {
            Strategy = strategy,
            MergedAt = DateTime.UtcNow
        };

        switch (strategy)
        {
            case ConflictResolutionStrategy.ClientWins:
                result.MergedData = clientData;
                result.ChangesApplied = GetAllFieldNames(clientData);
                break;

            case ConflictResolutionStrategy.ServerWins:
                result.MergedData = serverData;
                result.ChangesApplied = [];
                break;

            case ConflictResolutionStrategy.LastWriteWins:
                var clientTs = GetTimestamp(clientData);
                var serverTs = GetTimestamp(serverData);
                if (clientTs >= serverTs)
                {
                    result.MergedData = clientData;
                    result.ChangesApplied = GetAllFieldNames(clientData);
                }
                else
                {
                    result.MergedData = serverData;
                    result.ChangesApplied = [];
                }
                break;

            case ConflictResolutionStrategy.FieldLevelMerge:
                result = await PerformFieldLevelMergeAsync(entityType, clientData, serverData);
                break;

            case ConflictResolutionStrategy.ManualReview:
                result.RequiresManualReview = true;
                result.ClientData = clientData;
                result.ServerData = serverData;
                result.ConflictingFields = IdentifyConflictingFields(entityType, clientData, serverData);
                break;
        }

        return result;
    }

    private async Task<MergeResult> PerformFieldLevelMergeAsync(string entityType, object clientData, object serverData)
    {
        var result = new MergeResult
        {
            Strategy = ConflictResolutionStrategy.FieldLevelMerge,
            MergedAt = DateTime.UtcNow
        };

        var clientJson = JsonSerializer.Serialize(clientData);
        var serverJson = JsonSerializer.Serialize(serverData);

        var clientDict = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(clientJson) ?? [];
        var serverDict = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(serverJson) ?? [];

        var merged = new Dictionary<string, object?>();
        var changesApplied = new List<string>();
        var conflictingFields = new List<FieldConflict>();

        // Get authority rules for this entity type
        var serverFields = ServerAuthorityFields.GetValueOrDefault(entityType, []);
        var clientFields = ClientAuthorityFields.GetValueOrDefault(entityType, []);

        foreach (var key in serverDict.Keys.Union(clientDict.Keys))
        {
            var hasClient = clientDict.TryGetValue(key, out var clientValue);
            var hasServer = serverDict.TryGetValue(key, out var serverValue);

            // Server authority fields - always use server value
            if (serverFields.Contains(key))
            {
                if (hasServer)
                {
                    merged[key] = ConvertJsonElement(serverValue);
                }
                continue;
            }

            // Client authority fields - always use client value
            if (clientFields.Contains(key))
            {
                if (hasClient && !IsNullOrEmpty(clientValue))
                {
                    merged[key] = ConvertJsonElement(clientValue);
                    changesApplied.Add(key);
                }
                else if (hasServer)
                {
                    merged[key] = ConvertJsonElement(serverValue);
                }
                continue;
            }

            // For other fields, use last-write-wins or non-null preference
            if (hasClient && hasServer)
            {
                var clientStr = clientValue.ToString();
                var serverStr = serverValue.ToString();

                if (clientStr != serverStr)
                {
                    // Prefer non-null/non-empty values
                    if (!IsNullOrEmpty(clientValue) && IsNullOrEmpty(serverValue))
                    {
                        merged[key] = ConvertJsonElement(clientValue);
                        changesApplied.Add(key);
                    }
                    else if (IsNullOrEmpty(clientValue) && !IsNullOrEmpty(serverValue))
                    {
                        merged[key] = ConvertJsonElement(serverValue);
                    }
                    else
                    {
                        // Both have values - use client (more recent)
                        merged[key] = ConvertJsonElement(clientValue);
                        changesApplied.Add(key);
                        conflictingFields.Add(new FieldConflict
                        {
                            FieldName = key,
                            ClientValue = clientStr,
                            ServerValue = serverStr,
                            Resolution = "ClientWins"
                        });
                    }
                }
                else
                {
                    merged[key] = ConvertJsonElement(serverValue);
                }
            }
            else if (hasClient)
            {
                merged[key] = ConvertJsonElement(clientValue);
                changesApplied.Add(key);
            }
            else if (hasServer)
            {
                merged[key] = ConvertJsonElement(serverValue);
            }
        }

        result.MergedData = merged;
        result.ChangesApplied = changesApplied;
        result.ConflictingFields = conflictingFields;

        return await Task.FromResult(result);
    }

    public async Task<ResolveConflictResponse> ResolveConflictWithStrategyAsync(
        Guid conflictId,
        ConflictResolutionStrategy strategy,
        Guid userId,
        object? manualMergeData = null)
    {
        var conflict = await _context.SyncConflicts
            .Include(c => c.Operation)
            .FirstOrDefaultAsync(c => c.ConflictId == conflictId);

        if (conflict == null)
        {
            return new ResolveConflictResponse
            {
                ConflictId = conflictId,
                Status = "NotFound",
                ErrorMessage = "Conflict not found"
            };
        }

        if (conflict.ResolvedAt.HasValue)
        {
            return new ResolveConflictResponse
            {
                ConflictId = conflictId,
                Status = "AlreadyResolved",
                EntityId = conflict.ServerEntityId
            };
        }

        try
        {
            object? clientData = conflict.ClientData != null
                ? JsonSerializer.Deserialize<object>(conflict.ClientData)
                : null;
            object? serverData = conflict.ServerData != null
                ? JsonSerializer.Deserialize<object>(conflict.ServerData)
                : null;

            MergeResult? mergeResult = null;

            if (strategy == ConflictResolutionStrategy.ManualReview && manualMergeData != null)
            {
                conflict.ResolvedData = JsonSerializer.Serialize(manualMergeData);
                conflict.Resolution = "Manual";
            }
            else if (clientData != null && serverData != null)
            {
                mergeResult = await MergeDataAsync(conflict.EntityType, clientData, serverData, strategy);
                conflict.ResolvedData = JsonSerializer.Serialize(mergeResult.MergedData);
                conflict.Resolution = strategy.ToString();
            }

            conflict.ResolvedBy = userId;
            conflict.ResolvedAt = DateTime.UtcNow;

            // Apply the resolution to the actual entity if needed
            if (conflict.ServerEntityId.HasValue && conflict.ResolvedData != null)
            {
                await ApplyResolvedDataAsync(conflict.EntityType, conflict.ServerEntityId.Value, conflict.ResolvedData, userId);
            }

            await _context.SaveChangesAsync();

            _logger.LogInformation(
                "Conflict {ConflictId} resolved with strategy {Strategy} by user {UserId}",
                conflictId, strategy, userId);

            return new ResolveConflictResponse
            {
                ConflictId = conflictId,
                Status = "Resolved",
                EntityId = conflict.ServerEntityId
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to resolve conflict {ConflictId}", conflictId);
            return new ResolveConflictResponse
            {
                ConflictId = conflictId,
                Status = "Failed",
                ErrorMessage = ex.Message
            };
        }
    }

    public async Task<BatchResolveResult> BatchResolveConflictsAsync(List<BatchConflictResolution> resolutions, Guid userId)
    {
        var result = new BatchResolveResult
        {
            ProcessedAt = DateTime.UtcNow,
            TotalRequested = resolutions.Count
        };

        foreach (var resolution in resolutions)
        {
            var response = await ResolveConflictWithStrategyAsync(
                resolution.ConflictId,
                resolution.Strategy,
                userId,
                resolution.ManualMergeData);

            if (response.Status == "Resolved")
            {
                result.SuccessCount++;
                result.Results.Add(new BatchResolveItem
                {
                    ConflictId = resolution.ConflictId,
                    Status = "Resolved",
                    EntityId = response.EntityId
                });
            }
            else
            {
                result.FailedCount++;
                result.Results.Add(new BatchResolveItem
                {
                    ConflictId = resolution.ConflictId,
                    Status = response.Status,
                    ErrorMessage = response.ErrorMessage
                });
            }
        }

        return result;
    }

    #endregion

    #region Conflict Analysis

    public async Task<ConflictAnalysisReport> AnalyzeConflictsAsync(Guid? societyId, DateTime startDate, DateTime endDate)
    {
        var query = _context.SyncConflicts
            .Include(c => c.Session)
            .Where(c => c.OccurredAt >= startDate && c.OccurredAt <= endDate);

        if (societyId.HasValue)
        {
            query = query.Where(c => c.Session!.SocietyId == societyId);
        }

        var conflicts = await query.ToListAsync();

        return new ConflictAnalysisReport
        {
            StartDate = startDate,
            EndDate = endDate,
            SocietyId = societyId,
            TotalConflicts = conflicts.Count,
            ResolvedConflicts = conflicts.Count(c => c.ResolvedAt.HasValue),
            PendingConflicts = conflicts.Count(c => !c.ResolvedAt.HasValue),
            ByType = conflicts
                .GroupBy(c => c.ConflictType)
                .ToDictionary(g => g.Key, g => g.Count()),
            ByEntityType = conflicts
                .GroupBy(c => c.EntityType)
                .ToDictionary(g => g.Key, g => g.Count()),
            ByResolution = conflicts
                .Where(c => c.Resolution != null)
                .GroupBy(c => c.Resolution!)
                .ToDictionary(g => g.Key, g => g.Count()),
            AverageResolutionTimeHours = conflicts
                .Where(c => c.ResolvedAt.HasValue)
                .Select(c => (c.ResolvedAt!.Value - c.OccurredAt).TotalHours)
                .DefaultIfEmpty(0)
                .Average(),
            DailyTrend = conflicts
                .GroupBy(c => c.OccurredAt.Date)
                .OrderBy(g => g.Key)
                .Select(g => new DailyConflictCount { Date = g.Key, Count = g.Count() })
                .ToList()
        };
    }

    public async Task<List<ConflictPatternInfo>> GetConflictPatternsAsync(Guid? societyId, int daysBack = 30)
    {
        var since = DateTime.UtcNow.AddDays(-daysBack);
        var patterns = new List<ConflictPatternInfo>();

        var query = _context.SyncConflicts
            .Include(c => c.Session)
            .Where(c => c.OccurredAt >= since);

        if (societyId.HasValue)
        {
            query = query.Where(c => c.Session!.SocietyId == societyId);
        }

        var conflicts = await query.ToListAsync();

        // Pattern: Same device repeated conflicts
        var devicePatterns = conflicts
            .GroupBy(c => c.Session!.DeviceId)
            .Where(g => g.Count() >= 5)
            .Select(g => new ConflictPatternInfo
            {
                PatternType = "DeviceRepeated",
                Description = $"Device {g.Key} has {g.Count()} conflicts",
                Count = g.Count(),
                AffectedEntities = g.Select(c => c.ServerEntityId).Distinct().Count(),
                Recommendation = "Check device time sync and connectivity"
            });
        patterns.AddRange(devicePatterns);

        // Pattern: Peak hours conflicts
        var hourlyGroups = conflicts.GroupBy(c => c.OccurredAt.Hour).OrderByDescending(g => g.Count()).Take(3);
        foreach (var group in hourlyGroups.Where(g => g.Count() > conflicts.Count / 24 * 2))
        {
            patterns.Add(new ConflictPatternInfo
            {
                PatternType = "PeakHourConflicts",
                Description = $"High conflicts at {group.Key}:00 ({group.Count()} conflicts)",
                Count = group.Count(),
                Recommendation = "Consider increasing sync frequency during peak hours"
            });
        }

        // Pattern: Entity type issues
        var entityTypeIssues = conflicts
            .GroupBy(c => c.EntityType)
            .Where(g => g.Count() >= 10)
            .Select(g => new ConflictPatternInfo
            {
                PatternType = "EntityTypeIssue",
                Description = $"{g.Key} has high conflict rate ({g.Count()} conflicts)",
                Count = g.Count(),
                Recommendation = $"Review {g.Key} sync logic and validation rules"
            });
        patterns.AddRange(entityTypeIssues);

        return patterns.OrderByDescending(p => p.Count).ToList();
    }

    #endregion

    #region Idempotency

    public async Task<IdempotencyCheckResult> CheckIdempotencyAsync(string idempotencyKey, string entityType)
    {
        var existing = await _context.OfflineSyncOperations
            .Where(o => o.PayloadHash == idempotencyKey
                && o.EntityType == entityType
                && o.Status == "Success")
            .OrderByDescending(o => o.CreatedAt)
            .FirstOrDefaultAsync();

        if (existing != null)
        {
            return new IdempotencyCheckResult
            {
                IsIdempotent = true,
                ExistingOperationId = existing.OperationId,
                ExistingEntityId = existing.ServerId,
                ProcessedAt = existing.ProcessedAt,
                Message = "Operation already processed"
            };
        }

        return new IdempotencyCheckResult
        {
            IsIdempotent = false
        };
    }

    public async Task RecordIdempotentOperationAsync(string idempotencyKey, string entityType, Guid resultEntityId, string payload)
    {
        // The operation recording is handled by the main sync service
        // This method ensures the idempotency key is stored for future checks
        _logger.LogDebug(
            "Recording idempotent operation: Key={Key}, Entity={Entity}, Result={ResultId}",
            idempotencyKey, entityType, resultEntityId);

        await Task.CompletedTask;
    }

    #endregion

    #region Helper Methods

    private async Task<object?> GetServerEntityDataAsync(string entityType, Guid entityId)
    {
        switch (entityType)
        {
            case "Visitor":
                return await _context.Visitors.FindAsync(entityId);
            case "Delivery":
                return await _context.Deliveries.FindAsync(entityId);
            case "Complaint":
                return await _context.Complaints.FindAsync(entityId);
            default:
                return null;
        }
    }

    private static DateTime? GetEntityModifiedAt(object entity)
    {
        var type = entity.GetType();
        var prop = type.GetProperty("UpdatedAt") ?? type.GetProperty("ModifiedAt");
        return prop?.GetValue(entity) as DateTime?;
    }

    private static DateTime GetTimestamp(object data)
    {
        var json = JsonSerializer.Serialize(data);
        var dict = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(json);

        if (dict != null)
        {
            if (dict.TryGetValue("ClientTimestamp", out var ts) && ts.ValueKind == JsonValueKind.String)
            {
                if (DateTime.TryParse(ts.GetString(), out var result))
                    return result;
            }
            if (dict.TryGetValue("UpdatedAt", out var updatedAt) && updatedAt.ValueKind == JsonValueKind.String)
            {
                if (DateTime.TryParse(updatedAt.GetString(), out var result))
                    return result;
            }
        }

        return DateTime.UtcNow;
    }

    private static List<FieldConflict> IdentifyConflictingFields(string entityType, object clientData, object serverData)
    {
        var conflicts = new List<FieldConflict>();

        var clientJson = JsonSerializer.Serialize(clientData);
        var serverJson = JsonSerializer.Serialize(serverData);

        var clientDict = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(clientJson) ?? [];
        var serverDict = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(serverJson) ?? [];

        foreach (var key in clientDict.Keys.Intersect(serverDict.Keys))
        {
            var clientVal = clientDict[key].ToString();
            var serverVal = serverDict[key].ToString();

            if (clientVal != serverVal)
            {
                conflicts.Add(new FieldConflict
                {
                    FieldName = key,
                    ClientValue = clientVal,
                    ServerValue = serverVal
                });
            }
        }

        return conflicts;
    }

    private static ConflictResolutionStrategy DetermineStrategy(string entityType, List<FieldConflict> conflicts)
    {
        // If only client-authority fields differ, use ClientWins
        var clientFields = ClientAuthorityFields.GetValueOrDefault(entityType, []);
        if (conflicts.All(c => clientFields.Contains(c.FieldName)))
        {
            return ConflictResolutionStrategy.ClientWins;
        }

        // If only server-authority fields differ, use ServerWins
        var serverFields = ServerAuthorityFields.GetValueOrDefault(entityType, []);
        if (conflicts.All(c => serverFields.Contains(c.FieldName)))
        {
            return ConflictResolutionStrategy.ServerWins;
        }

        // Mixed fields - use field-level merge
        return ConflictResolutionStrategy.FieldLevelMerge;
    }

    private async Task ApplyResolvedDataAsync(string entityType, Guid entityId, string resolvedData, Guid userId)
    {
        var data = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(resolvedData);
        if (data == null) return;

        switch (entityType)
        {
            case "Visitor":
                var visitor = await _context.Visitors.FindAsync(entityId);
                if (visitor != null)
                {
                    ApplyFieldUpdates(visitor, data);
                    visitor.UpdatedAt = DateTime.UtcNow;
                    visitor.UpdatedBy = userId;
                }
                break;

            case "Delivery":
                var delivery = await _context.Deliveries.FindAsync(entityId);
                if (delivery != null)
                {
                    ApplyFieldUpdates(delivery, data);
                    delivery.UpdatedAt = DateTime.UtcNow;
                    delivery.UpdatedBy = userId;
                }
                break;

            case "Complaint":
                var complaint = await _context.Complaints.FindAsync(entityId);
                if (complaint != null)
                {
                    ApplyFieldUpdates(complaint, data);
                    complaint.UpdatedAt = DateTime.UtcNow;
                    complaint.UpdatedBy = userId;
                }
                break;
        }
    }

    private static void ApplyFieldUpdates(object entity, Dictionary<string, JsonElement> data)
    {
        var type = entity.GetType();

        foreach (var (key, value) in data)
        {
            var prop = type.GetProperty(key);
            if (prop != null && prop.CanWrite)
            {
                try
                {
                    var convertedValue = ConvertJsonElement(value, prop.PropertyType);
                    prop.SetValue(entity, convertedValue);
                }
                catch
                {
                    // Skip fields that can't be converted
                }
            }
        }
    }

    private static object? ConvertJsonElement(JsonElement element, Type? targetType = null)
    {
        return element.ValueKind switch
        {
            JsonValueKind.String => element.GetString(),
            JsonValueKind.Number when targetType == typeof(int) || targetType == typeof(int?) => element.GetInt32(),
            JsonValueKind.Number when targetType == typeof(decimal) || targetType == typeof(decimal?) => element.GetDecimal(),
            JsonValueKind.Number => element.GetDouble(),
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            JsonValueKind.Null => null,
            _ => element.GetRawText()
        };
    }

    private static bool IsNullOrEmpty(JsonElement element)
    {
        return element.ValueKind == JsonValueKind.Null
            || element.ValueKind == JsonValueKind.Undefined
            || (element.ValueKind == JsonValueKind.String && string.IsNullOrEmpty(element.GetString()));
    }

    private static List<string> GetAllFieldNames(object data)
    {
        var json = JsonSerializer.Serialize(data);
        var dict = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(json);
        return dict?.Keys.ToList() ?? [];
    }

    private static string ComputeHash(string input)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    #endregion
}

#region DTO Classes for Conflict Resolution

public class DuplicateCheckResult
{
    public string TempId { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public bool IsDuplicate { get; set; }
    public bool IsPotentialDuplicate { get; set; }
    public string? DuplicateType { get; set; }
    public Guid? OriginalOperationId { get; set; }
    public Guid? OriginalServerId { get; set; }
    public DateTime? OriginalTimestamp { get; set; }
    public decimal Confidence { get; set; }
    public string? RecommendedAction { get; set; }
    public List<string>? MatchedFields { get; set; }
    public DateTime CheckedAt { get; set; }
}

public class DuplicateMatch
{
    public Guid EntityId { get; set; }
    public string EntityType { get; set; } = string.Empty;
    public decimal Confidence { get; set; }
    public List<string> MatchedFields { get; set; } = [];
    public DateTime Timestamp { get; set; }
    public string Summary { get; set; } = string.Empty;
}

public class BusinessKeyMatch
{
    public Guid EntityId { get; set; }
    public DateTime Timestamp { get; set; }
    public decimal Confidence { get; set; }
    public List<string> MatchedFields { get; set; } = [];
}

public class ConflictDetectionResult
{
    public string TempId { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public bool HasConflict { get; set; }
    public string? ConflictType { get; set; }
    public string? Description { get; set; }
    public Guid? ServerEntityId { get; set; }
    public object? ServerData { get; set; }
    public DateTime? ServerModifiedAt { get; set; }
    public List<FieldConflict>? ConflictingFields { get; set; }
    public ConflictResolutionStrategy SuggestedStrategy { get; set; }
    public DateTime CheckedAt { get; set; }
}

public class FieldConflict
{
    public string FieldName { get; set; } = string.Empty;
    public string? ClientValue { get; set; }
    public string? ServerValue { get; set; }
    public string? Resolution { get; set; }
}

public class SequenceConflictResult
{
    public bool HasSequenceConflicts { get; set; }
    public bool CanAutoResolve { get; set; }
    public List<SequenceConflict> Conflicts { get; set; } = [];
    public List<SyncOperation>? ReorderedOperations { get; set; }
    public int TotalOperations { get; set; }
    public DateTime CheckedAt { get; set; }
}

public class SequenceConflict
{
    public string EntityType { get; set; } = string.Empty;
    public Guid? EntityId { get; set; }
    public List<SequenceConflictOperation> Operations { get; set; } = [];
    public string Recommendation { get; set; } = string.Empty;
    public bool CanAutoReorder { get; set; }
}

public class SequenceConflictOperation
{
    public string TempId { get; set; } = string.Empty;
    public int SequenceNumber { get; set; }
    public DateTime ClientTimestamp { get; set; }
    public string? OperationType { get; set; }
}

public class MergeResult
{
    public ConflictResolutionStrategy Strategy { get; set; }
    public object? MergedData { get; set; }
    public object? ClientData { get; set; }
    public object? ServerData { get; set; }
    public List<string> ChangesApplied { get; set; } = [];
    public List<FieldConflict>? ConflictingFields { get; set; }
    public bool RequiresManualReview { get; set; }
    public DateTime MergedAt { get; set; }
}

public class BatchConflictResolution
{
    public Guid ConflictId { get; set; }
    public ConflictResolutionStrategy Strategy { get; set; }
    public object? ManualMergeData { get; set; }
}

public class BatchResolveResult
{
    public int TotalRequested { get; set; }
    public int SuccessCount { get; set; }
    public int FailedCount { get; set; }
    public List<BatchResolveItem> Results { get; set; } = [];
    public DateTime ProcessedAt { get; set; }
}

public class BatchResolveItem
{
    public Guid ConflictId { get; set; }
    public string Status { get; set; } = string.Empty;
    public Guid? EntityId { get; set; }
    public string? ErrorMessage { get; set; }
}

public class ConflictAnalysisReport
{
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public Guid? SocietyId { get; set; }
    public int TotalConflicts { get; set; }
    public int ResolvedConflicts { get; set; }
    public int PendingConflicts { get; set; }
    public Dictionary<string, int> ByType { get; set; } = [];
    public Dictionary<string, int> ByEntityType { get; set; } = [];
    public Dictionary<string, int> ByResolution { get; set; } = [];
    public double AverageResolutionTimeHours { get; set; }
    public List<DailyConflictCount> DailyTrend { get; set; } = [];
}

public class DailyConflictCount
{
    public DateTime Date { get; set; }
    public int Count { get; set; }
}

public class ConflictPatternInfo
{
    public string PatternType { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int Count { get; set; }
    public int AffectedEntities { get; set; }
    public string Recommendation { get; set; } = string.Empty;
}

public class IdempotencyCheckResult
{
    public bool IsIdempotent { get; set; }
    public Guid? ExistingOperationId { get; set; }
    public Guid? ExistingEntityId { get; set; }
    public DateTime? ProcessedAt { get; set; }
    public string? Message { get; set; }
}

#endregion
