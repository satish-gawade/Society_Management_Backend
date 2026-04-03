using Microsoft.EntityFrameworkCore;
using Society_Management.Data;
using Society_Management.Models.DTOs.Sync;
using Society_Management.Models.Entities;
using System.Diagnostics;
using System.Security.Cryptography;

namespace Society_Management.Services;

public interface IChunkedUploadService
{
    // Upload lifecycle
    Task<InitiateChunkedUploadResponse> InitiateUploadAsync(InitiateChunkedUploadRequest request, Guid userId, string? ipAddress);
    Task<UploadChunkResponse> UploadChunkAsync(UploadChunkRequest request, Guid userId);
    Task<CompleteChunkedUploadResponse> CompleteUploadAsync(CompleteChunkedUploadRequest request, Guid userId);
    Task<CancelUploadResponse> CancelUploadAsync(CancelUploadRequest request, Guid userId);

    // Status and resume
    Task<UploadStatusResponse> GetUploadStatusAsync(Guid uploadId, Guid userId);
    Task<ResumeUploadResponse> ResumeUploadAsync(ResumeUploadRequest request, Guid userId);
    Task<UploadListResponse> GetUploadsAsync(UploadListQuery query, Guid userId);

    // Association
    Task<AssociateMediaResponse> AssociateMediaAsync(AssociateMediaRequest request, Guid userId);

    // Cleanup
    Task<int> CleanupExpiredUploadsAsync();
}

public class ChunkedUploadService : IChunkedUploadService
{
    private readonly SocietyManagementDbContext _context;
    private readonly ILogger<ChunkedUploadService> _logger;
    private readonly IBlobStorageService _blobStorageService;

    private const string ChunkedUploadContainer = "chunked-uploads";
    private const string SyncMediaContainer = "sync-media";
    private const int DefaultExpiryHours = 24;
    private const int MaxChunkSizeBytes = 5 * 1024 * 1024; // 5MB
    private const int DefaultChunkSizeBytes = 1 * 1024 * 1024; // 1MB
    private const long MaxFileSizeBytes = 500 * 1024 * 1024; // 500MB

    public ChunkedUploadService(
        SocietyManagementDbContext context,
        ILogger<ChunkedUploadService> logger,
        IBlobStorageService blobStorageService)
    {
        _context = context;
        _logger = logger;
        _blobStorageService = blobStorageService;
    }

    #region Upload Lifecycle

    public async Task<InitiateChunkedUploadResponse> InitiateUploadAsync(
        InitiateChunkedUploadRequest request,
        Guid userId,
        string? ipAddress)
    {
        // Validate file size
        if (request.TotalSizeBytes > MaxFileSizeBytes)
        {
            return new InitiateChunkedUploadResponse
            {
                Status = "Failed",
                Message = $"File size exceeds maximum allowed ({MaxFileSizeBytes / (1024 * 1024)}MB)"
            };
        }

        // Validate chunk size
        var chunkSize = Math.Clamp(request.ChunkSizeBytes, 65536, MaxChunkSizeBytes);
        var totalChunks = (int)Math.Ceiling((double)request.TotalSizeBytes / chunkSize);

        // Check for existing upload with same temp ID (resume scenario)
        var existingUpload = await _context.Set<ChunkedUpload>()
            .FirstOrDefaultAsync(u =>
                u.TempMediaId == request.TempMediaId &&
                u.DeviceId == request.DeviceId &&
                u.UserId == userId &&
                u.Status != "Completed" &&
                u.Status != "Failed" &&
                u.Status != "Cancelled" &&
                u.ExpiresAt > DateTime.UtcNow);

        if (existingUpload != null)
        {
            // Return existing upload for resume
            return new InitiateChunkedUploadResponse
            {
                UploadId = existingUpload.UploadId,
                TempMediaId = existingUpload.TempMediaId,
                TotalChunks = existingUpload.TotalChunks,
                ChunkSizeBytes = existingUpload.ChunkSizeBytes,
                ExpiresAt = existingUpload.ExpiresAt,
                Status = "Resumable",
                Message = "Existing upload found. Use resume endpoint to continue."
            };
        }

        // Create new upload record
        var upload = new ChunkedUpload
        {
            UploadId = Guid.NewGuid(),
            UserId = userId,
            SocietyId = request.SocietyId,
            DeviceId = request.DeviceId,
            TempMediaId = request.TempMediaId,
            FileName = request.FileName,
            ContentType = request.ContentType,
            MediaType = request.MediaType,
            TotalSizeBytes = request.TotalSizeBytes,
            ChunkSizeBytes = chunkSize,
            TotalChunks = totalChunks,
            ChunksReceived = 0,
            BytesUploaded = 0,
            Status = "Initialized",
            ContainerName = ChunkedUploadContainer,
            BlobPath = $"{userId}/{request.TempMediaId}",
            ExpectedFileHash = request.ExpectedFileHash,
            EntityType = request.EntityType,
            EntityId = request.EntityId,
            FieldName = request.FieldName,
            IpAddress = ipAddress,
            ExpiresAt = DateTime.UtcNow.AddHours(DefaultExpiryHours),
            CreatedAt = DateTime.UtcNow,
            LastActivityAt = DateTime.UtcNow
        };

        _context.Set<ChunkedUpload>().Add(upload);

        // Pre-create part records
        for (int i = 1; i <= totalChunks; i++)
        {
            var offset = (long)(i - 1) * chunkSize;
            var partSize = (int)Math.Min(chunkSize, request.TotalSizeBytes - offset);

            var part = new ChunkedUploadPart
            {
                PartId = Guid.NewGuid(),
                UploadId = upload.UploadId,
                PartNumber = i,
                SizeBytes = partSize,
                Offset = offset,
                Status = "Pending"
            };

            _context.Set<ChunkedUploadPart>().Add(part);
        }

        await _context.SaveChangesAsync();

        _logger.LogInformation(
            "Chunked upload initiated: UploadId={UploadId}, File={FileName}, Size={Size}bytes, Chunks={Chunks}",
            upload.UploadId, request.FileName, request.TotalSizeBytes, totalChunks);

        return new InitiateChunkedUploadResponse
        {
            UploadId = upload.UploadId,
            TempMediaId = upload.TempMediaId,
            TotalChunks = totalChunks,
            ChunkSizeBytes = chunkSize,
            ExpiresAt = upload.ExpiresAt,
            Status = "Initialized",
            Message = $"Upload initialized. Send {totalChunks} chunks of {chunkSize} bytes each."
        };
    }

    public async Task<UploadChunkResponse> UploadChunkAsync(UploadChunkRequest request, Guid userId)
    {
        var upload = await _context.Set<ChunkedUpload>()
            .Include(u => u.Parts)
            .FirstOrDefaultAsync(u => u.UploadId == request.UploadId && u.UserId == userId);

        if (upload == null)
        {
            return new UploadChunkResponse
            {
                UploadId = request.UploadId,
                ChunkNumber = request.ChunkNumber,
                Status = "NotFound",
                ErrorMessage = "Upload not found"
            };
        }

        if (upload.Status == "Completed")
        {
            return new UploadChunkResponse
            {
                UploadId = request.UploadId,
                ChunkNumber = request.ChunkNumber,
                Status = "AlreadyCompleted",
                IsComplete = true,
                ErrorMessage = "Upload already completed"
            };
        }

        if (upload.ExpiresAt < DateTime.UtcNow)
        {
            upload.Status = "Expired";
            await _context.SaveChangesAsync();

            return new UploadChunkResponse
            {
                UploadId = request.UploadId,
                ChunkNumber = request.ChunkNumber,
                Status = "Expired",
                ErrorMessage = "Upload has expired"
            };
        }

        // Find the part
        var part = upload.Parts.FirstOrDefault(p => p.PartNumber == request.ChunkNumber);
        if (part == null)
        {
            return new UploadChunkResponse
            {
                UploadId = request.UploadId,
                ChunkNumber = request.ChunkNumber,
                Status = "InvalidChunk",
                ErrorMessage = $"Invalid chunk number. Expected 1-{upload.TotalChunks}"
            };
        }

        // Check if already received (unless retry)
        if (part.Status == "Received" || part.Status == "Verified")
        {
            if (!request.IsRetry)
            {
                return CreateChunkResponse(upload, request.ChunkNumber, "AlreadyReceived");
            }
        }

        try
        {
            // Decode chunk data
            var chunkBytes = Convert.FromBase64String(request.ChunkData);

            // Verify chunk size
            if (chunkBytes.Length != part.SizeBytes)
            {
                _logger.LogWarning(
                    "Chunk size mismatch: Expected={Expected}, Received={Received}",
                    part.SizeBytes, chunkBytes.Length);

                // Allow slight variance for last chunk
                if (request.ChunkNumber != upload.TotalChunks || chunkBytes.Length > part.SizeBytes)
                {
                    return new UploadChunkResponse
                    {
                        UploadId = request.UploadId,
                        ChunkNumber = request.ChunkNumber,
                        Status = "SizeMismatch",
                        ErrorMessage = $"Expected {part.SizeBytes} bytes, received {chunkBytes.Length}"
                    };
                }

                // Update actual size for last chunk
                part.SizeBytes = chunkBytes.Length;
            }

            // Verify chunk hash if provided
            if (!string.IsNullOrEmpty(request.ChunkHash))
            {
                var computedHash = ComputeMD5Hash(chunkBytes);
                if (!computedHash.Equals(request.ChunkHash, StringComparison.OrdinalIgnoreCase))
                {
                    return new UploadChunkResponse
                    {
                        UploadId = request.UploadId,
                        ChunkNumber = request.ChunkNumber,
                        Status = "HashMismatch",
                        ErrorMessage = "Chunk hash verification failed"
                    };
                }
                part.ChunkHash = computedHash;
            }

            // Store chunk in blob storage
            var chunkBlobPath = $"{upload.BlobPath}/chunk_{request.ChunkNumber:D5}";
            using var stream = new MemoryStream(chunkBytes);

            var uploadResult = await _blobStorageService.UploadFileAsync(
                ChunkedUploadContainer,
                chunkBlobPath,
                stream,
                "application/octet-stream");

            if (!uploadResult.Success)
            {
                part.Status = "Failed";
                part.ErrorMessage = "Failed to store chunk";
                await _context.SaveChangesAsync();

                return new UploadChunkResponse
                {
                    UploadId = request.UploadId,
                    ChunkNumber = request.ChunkNumber,
                    Status = "StorageFailed",
                    ErrorMessage = "Failed to store chunk in blob storage"
                };
            }

            // Update part record
            part.TempBlobPath = chunkBlobPath;
            part.Status = "Received";
            part.ReceivedAt = DateTime.UtcNow;

            // Update upload record
            if (upload.Status == "Initialized")
            {
                upload.Status = "InProgress";
            }

            // Recalculate received chunks
            var receivedParts = upload.Parts.Count(p => p.Status == "Received" || p.Status == "Verified");
            upload.ChunksReceived = receivedParts;
            upload.BytesUploaded = upload.Parts
                .Where(p => p.Status == "Received" || p.Status == "Verified")
                .Sum(p => (long)p.SizeBytes);
            upload.LastActivityAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            _logger.LogDebug(
                "Chunk uploaded: UploadId={UploadId}, Chunk={Chunk}/{Total}",
                upload.UploadId, request.ChunkNumber, upload.TotalChunks);

            return CreateChunkResponse(upload, request.ChunkNumber, "Received");
        }
        catch (FormatException)
        {
            return new UploadChunkResponse
            {
                UploadId = request.UploadId,
                ChunkNumber = request.ChunkNumber,
                Status = "InvalidData",
                ErrorMessage = "Invalid base64 chunk data"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to upload chunk {Chunk} for upload {UploadId}",
                request.ChunkNumber, request.UploadId);

            return new UploadChunkResponse
            {
                UploadId = request.UploadId,
                ChunkNumber = request.ChunkNumber,
                Status = "Failed",
                ErrorMessage = "An error occurred while processing the chunk"
            };
        }
    }

    public async Task<CompleteChunkedUploadResponse> CompleteUploadAsync(
        CompleteChunkedUploadRequest request,
        Guid userId)
    {
        var stopwatch = Stopwatch.StartNew();

        var upload = await _context.Set<ChunkedUpload>()
            .Include(u => u.Parts)
            .FirstOrDefaultAsync(u => u.UploadId == request.UploadId && u.UserId == userId);

        if (upload == null)
        {
            return new CompleteChunkedUploadResponse
            {
                UploadId = request.UploadId,
                Status = "NotFound",
                ErrorMessage = "Upload not found"
            };
        }

        if (upload.Status == "Completed")
        {
            return new CompleteChunkedUploadResponse
            {
                UploadId = upload.UploadId,
                TempMediaId = upload.TempMediaId,
                ServerUrl = upload.ServerUrl,
                Status = "AlreadyCompleted",
                FileHash = upload.FileHash,
                HashVerified = true,
                FileSizeBytes = upload.TotalSizeBytes,
                ProcessingDurationMs = stopwatch.ElapsedMilliseconds
            };
        }

        // Check all chunks received
        var missingChunks = upload.Parts
            .Where(p => p.Status != "Received" && p.Status != "Verified")
            .Select(p => p.PartNumber)
            .ToList();

        if (missingChunks.Any())
        {
            return new CompleteChunkedUploadResponse
            {
                UploadId = upload.UploadId,
                TempMediaId = upload.TempMediaId,
                Status = "MissingChunks",
                ErrorMessage = $"Missing chunks: {string.Join(", ", missingChunks.Take(10))}"
            };
        }

        try
        {
            // Assemble chunks into final file
            var orderedParts = upload.Parts.OrderBy(p => p.PartNumber).ToList();
            using var finalStream = new MemoryStream();
            using var hashAlgorithm = SHA256.Create();

            foreach (var part in orderedParts)
            {
                // Download chunk from blob storage
                var chunkStream = await _blobStorageService.DownloadFileAsync(
                    ChunkedUploadContainer,
                    part.TempBlobPath!);

                if (chunkStream == null)
                {
                    upload.Status = "Failed";
                    upload.ErrorMessage = $"Failed to retrieve chunk {part.PartNumber}";
                    await _context.SaveChangesAsync();

                    return new CompleteChunkedUploadResponse
                    {
                        UploadId = upload.UploadId,
                        TempMediaId = upload.TempMediaId,
                        Status = "AssemblyFailed",
                        ErrorMessage = $"Failed to retrieve chunk {part.PartNumber}"
                    };
                }

                await chunkStream.CopyToAsync(finalStream);
                await chunkStream.DisposeAsync();
            }

            // Compute final hash
            finalStream.Position = 0;
            var hashBytes = await hashAlgorithm.ComputeHashAsync(finalStream);
            var computedHash = Convert.ToHexString(hashBytes).ToLowerInvariant();

            // Verify hash if expected
            var expectedHash = request.FinalFileHash ?? upload.ExpectedFileHash;
            var hashVerified = string.IsNullOrEmpty(expectedHash) ||
                computedHash.Equals(expectedHash, StringComparison.OrdinalIgnoreCase);

            if (!hashVerified)
            {
                upload.Status = "Failed";
                upload.ErrorMessage = "File hash verification failed";
                await _context.SaveChangesAsync();

                return new CompleteChunkedUploadResponse
                {
                    UploadId = upload.UploadId,
                    TempMediaId = upload.TempMediaId,
                    Status = "HashMismatch",
                    FileHash = computedHash,
                    HashVerified = false,
                    ErrorMessage = "File hash does not match expected hash",
                    ProcessingDurationMs = stopwatch.ElapsedMilliseconds
                };
            }

            // Upload final file to sync-media container
            var extension = GetExtension(upload.ContentType);
            var finalBlobPath = $"{upload.UserId}/{upload.TempMediaId}_{Guid.NewGuid()}{extension}";

            finalStream.Position = 0;
            var uploadResult = await _blobStorageService.UploadFileAsync(
                SyncMediaContainer,
                finalBlobPath,
                finalStream,
                upload.ContentType);

            if (!uploadResult.Success || string.IsNullOrEmpty(uploadResult.FileUrl))
            {
                upload.Status = "Failed";
                upload.ErrorMessage = "Failed to store final file";
                await _context.SaveChangesAsync();

                return new CompleteChunkedUploadResponse
                {
                    UploadId = upload.UploadId,
                    TempMediaId = upload.TempMediaId,
                    Status = "StorageFailed",
                    ErrorMessage = "Failed to store final file",
                    ProcessingDurationMs = stopwatch.ElapsedMilliseconds
                };
            }

            // Update upload record
            upload.Status = "Completed";
            upload.ServerUrl = uploadResult.FileUrl;
            upload.FileHash = computedHash;
            upload.CompletedAt = DateTime.UtcNow;

            // Auto-associate if requested and entity info provided
            var isAssociated = false;
            if (request.AutoAssociate && upload.EntityId.HasValue && !string.IsNullOrEmpty(upload.EntityType))
            {
                isAssociated = await ApplyMediaAssociationAsync(upload, userId);
            }

            await _context.SaveChangesAsync();

            // Cleanup temporary chunks
            _ = CleanupChunksAsync(upload);

            _logger.LogInformation(
                "Chunked upload completed: UploadId={UploadId}, File={FileName}, Size={Size}bytes, Duration={Duration}ms",
                upload.UploadId, upload.FileName, upload.TotalSizeBytes, stopwatch.ElapsedMilliseconds);

            return new CompleteChunkedUploadResponse
            {
                UploadId = upload.UploadId,
                TempMediaId = upload.TempMediaId,
                ServerUrl = upload.ServerUrl,
                Status = "Completed",
                FileHash = computedHash,
                HashVerified = hashVerified,
                FileSizeBytes = upload.TotalSizeBytes,
                IsAssociated = isAssociated,
                EntityId = upload.EntityId,
                ProcessingDurationMs = stopwatch.ElapsedMilliseconds
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to complete upload {UploadId}", request.UploadId);

            upload.Status = "Failed";
            upload.ErrorMessage = "Assembly failed: " + ex.Message;
            await _context.SaveChangesAsync();

            return new CompleteChunkedUploadResponse
            {
                UploadId = upload.UploadId,
                TempMediaId = upload.TempMediaId,
                Status = "Failed",
                ErrorMessage = "An error occurred while completing the upload",
                ProcessingDurationMs = stopwatch.ElapsedMilliseconds
            };
        }
    }

    public async Task<CancelUploadResponse> CancelUploadAsync(CancelUploadRequest request, Guid userId)
    {
        var upload = await _context.Set<ChunkedUpload>()
            .FirstOrDefaultAsync(u => u.UploadId == request.UploadId && u.UserId == userId);

        if (upload == null)
        {
            return new CancelUploadResponse
            {
                UploadId = request.UploadId,
                Status = "NotFound",
                Message = "Upload not found"
            };
        }

        if (upload.Status == "Completed")
        {
            return new CancelUploadResponse
            {
                UploadId = upload.UploadId,
                Status = "AlreadyCompleted",
                Message = "Cannot cancel completed upload"
            };
        }

        upload.Status = "Cancelled";
        upload.ErrorMessage = request.Reason ?? "Cancelled by user";
        await _context.SaveChangesAsync();

        // Cleanup chunks
        _ = CleanupChunksAsync(upload);

        _logger.LogInformation("Chunked upload cancelled: UploadId={UploadId}", upload.UploadId);

        return new CancelUploadResponse
        {
            UploadId = upload.UploadId,
            Status = "Cancelled",
            Message = "Upload cancelled successfully"
        };
    }

    #endregion

    #region Status and Resume

    public async Task<UploadStatusResponse> GetUploadStatusAsync(Guid uploadId, Guid userId)
    {
        var upload = await _context.Set<ChunkedUpload>()
            .Include(u => u.Parts)
            .FirstOrDefaultAsync(u => u.UploadId == uploadId && u.UserId == userId);

        if (upload == null)
        {
            return new UploadStatusResponse
            {
                UploadId = uploadId,
                Status = "NotFound"
            };
        }

        var receivedChunks = upload.Parts
            .Where(p => p.Status == "Received" || p.Status == "Verified")
            .Select(p => p.PartNumber)
            .OrderBy(n => n)
            .ToList();

        var missingChunks = Enumerable.Range(1, upload.TotalChunks)
            .Except(receivedChunks)
            .ToList();

        return new UploadStatusResponse
        {
            UploadId = upload.UploadId,
            TempMediaId = upload.TempMediaId,
            FileName = upload.FileName,
            Status = upload.Status,
            TotalSizeBytes = upload.TotalSizeBytes,
            BytesUploaded = upload.BytesUploaded,
            TotalChunks = upload.TotalChunks,
            ChunksReceived = upload.ChunksReceived,
            ProgressPercent = upload.TotalSizeBytes > 0
                ? Math.Round(upload.BytesUploaded * 100m / upload.TotalSizeBytes, 1)
                : 0,
            ReceivedChunks = receivedChunks,
            MissingChunks = missingChunks,
            ServerUrl = upload.ServerUrl,
            ExpiresAt = upload.ExpiresAt,
            LastActivityAt = upload.LastActivityAt,
            CreatedAt = upload.CreatedAt,
            CompletedAt = upload.CompletedAt,
            ErrorMessage = upload.ErrorMessage
        };
    }

    public async Task<ResumeUploadResponse> ResumeUploadAsync(ResumeUploadRequest request, Guid userId)
    {
        var upload = await _context.Set<ChunkedUpload>()
            .Include(u => u.Parts)
            .FirstOrDefaultAsync(u => u.UploadId == request.UploadId && u.UserId == userId);

        if (upload == null)
        {
            return new ResumeUploadResponse
            {
                UploadId = request.UploadId,
                Status = "NotFound",
                Message = "Upload not found"
            };
        }

        if (upload.Status == "Completed")
        {
            return new ResumeUploadResponse
            {
                UploadId = upload.UploadId,
                Status = "Completed",
                Message = "Upload is already completed"
            };
        }

        if (upload.Status == "Failed" || upload.Status == "Cancelled")
        {
            return new ResumeUploadResponse
            {
                UploadId = upload.UploadId,
                Status = "Failed",
                Message = $"Upload is {upload.Status.ToLower()} and cannot be resumed"
            };
        }

        // Extend expiry
        var newExpiry = DateTime.UtcNow.AddHours(DefaultExpiryHours);
        upload.ExpiresAt = newExpiry;
        upload.LastActivityAt = DateTime.UtcNow;

        if (upload.Status == "Expired")
        {
            upload.Status = "InProgress";
        }

        await _context.SaveChangesAsync();

        var receivedChunks = upload.Parts
            .Where(p => p.Status == "Received" || p.Status == "Verified")
            .Select(p => p.PartNumber)
            .OrderBy(n => n)
            .ToList();

        var missingChunks = Enumerable.Range(1, upload.TotalChunks)
            .Except(receivedChunks)
            .ToList();

        return new ResumeUploadResponse
        {
            UploadId = upload.UploadId,
            Status = "Resumable",
            ChunkSizeBytes = upload.ChunkSizeBytes,
            TotalChunks = upload.TotalChunks,
            MissingChunks = missingChunks,
            ReceivedChunks = receivedChunks,
            NewExpiresAt = newExpiry,
            Message = missingChunks.Count > 0
                ? $"Resume upload. Missing {missingChunks.Count} chunks."
                : "All chunks received. Call complete endpoint."
        };
    }

    public async Task<UploadListResponse> GetUploadsAsync(UploadListQuery query, Guid userId)
    {
        var queryable = _context.Set<ChunkedUpload>()
            .Where(u => u.UserId == userId);

        if (!string.IsNullOrEmpty(query.DeviceId))
            queryable = queryable.Where(u => u.DeviceId == query.DeviceId);

        if (!string.IsNullOrEmpty(query.Status))
            queryable = queryable.Where(u => u.Status == query.Status);

        if (!string.IsNullOrEmpty(query.MediaType))
            queryable = queryable.Where(u => u.MediaType == query.MediaType);

        if (query.Since.HasValue)
            queryable = queryable.Where(u => u.CreatedAt >= query.Since);

        var totalCount = await queryable.CountAsync();

        var uploads = await queryable
            .OrderByDescending(u => u.CreatedAt)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(u => new UploadSummary
            {
                UploadId = u.UploadId,
                TempMediaId = u.TempMediaId,
                FileName = u.FileName,
                MediaType = u.MediaType,
                Status = u.Status,
                TotalSizeBytes = u.TotalSizeBytes,
                BytesUploaded = u.BytesUploaded,
                ProgressPercent = u.TotalSizeBytes > 0
                    ? Math.Round(u.BytesUploaded * 100m / u.TotalSizeBytes, 1)
                    : 0,
                ServerUrl = u.ServerUrl,
                CreatedAt = u.CreatedAt,
                ExpiresAt = u.ExpiresAt
            })
            .ToListAsync();

        return new UploadListResponse
        {
            Uploads = uploads,
            TotalCount = totalCount,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalPages = (int)Math.Ceiling(totalCount / (double)query.PageSize)
        };
    }

    #endregion

    #region Association

    public async Task<AssociateMediaResponse> AssociateMediaAsync(AssociateMediaRequest request, Guid userId)
    {
        var upload = await _context.Set<ChunkedUpload>()
            .FirstOrDefaultAsync(u => u.UploadId == request.UploadId && u.UserId == userId);

        if (upload == null)
        {
            return new AssociateMediaResponse
            {
                UploadId = request.UploadId,
                Status = "NotFound",
                ErrorMessage = "Upload not found"
            };
        }

        if (upload.Status != "Completed")
        {
            return new AssociateMediaResponse
            {
                UploadId = request.UploadId,
                Status = "UploadNotComplete",
                ErrorMessage = $"Upload is not complete (status: {upload.Status})"
            };
        }

        // Update association info
        upload.EntityType = request.EntityType;
        upload.EntityId = request.EntityId;
        upload.FieldName = request.FieldName;

        var applied = await ApplyMediaAssociationAsync(upload, userId);

        if (!applied)
        {
            return new AssociateMediaResponse
            {
                UploadId = request.UploadId,
                Status = "EntityNotFound",
                ErrorMessage = $"{request.EntityType} with ID {request.EntityId} not found"
            };
        }

        // Create association record
        var association = new MediaAssociation
        {
            AssociationId = Guid.NewGuid(),
            UploadId = upload.UploadId,
            EntityType = request.EntityType,
            EntityId = request.EntityId,
            FieldName = request.FieldName,
            ServerUrl = upload.ServerUrl!,
            IsApplied = true,
            AssociatedBy = userId,
            AppliedAt = DateTime.UtcNow
        };

        _context.Set<MediaAssociation>().Add(association);
        await _context.SaveChangesAsync();

        _logger.LogInformation(
            "Media associated: UploadId={UploadId}, Entity={EntityType}:{EntityId}, Field={Field}",
            upload.UploadId, request.EntityType, request.EntityId, request.FieldName);

        return new AssociateMediaResponse
        {
            UploadId = upload.UploadId,
            AssociationId = association.AssociationId,
            Status = "Associated",
            ServerUrl = upload.ServerUrl,
            EntityType = request.EntityType,
            EntityId = request.EntityId
        };
    }

    private async Task<bool> ApplyMediaAssociationAsync(ChunkedUpload upload, Guid userId)
    {
        if (string.IsNullOrEmpty(upload.EntityType) || !upload.EntityId.HasValue || string.IsNullOrEmpty(upload.ServerUrl))
            return false;

        switch (upload.EntityType)
        {
            case "Visitor":
                var visitor = await _context.Visitors.FindAsync(upload.EntityId.Value);
                if (visitor == null) return false;

                SetEntityField(visitor, upload.FieldName ?? "PhotoUrl", upload.ServerUrl);
                visitor.UpdatedAt = DateTime.UtcNow;
                visitor.UpdatedBy = userId;
                break;

            case "Delivery":
                var delivery = await _context.Deliveries.FindAsync(upload.EntityId.Value);
                if (delivery == null) return false;

                SetEntityField(delivery, upload.FieldName ?? "PackagePhotoUrl", upload.ServerUrl);
                delivery.UpdatedAt = DateTime.UtcNow;
                delivery.UpdatedBy = userId;
                break;

            case "Complaint":
                var complaint = await _context.Complaints.FindAsync(upload.EntityId.Value);
                if (complaint == null) return false;

                // For complaints, add as attachment
                var attachment = new ComplaintAttachment
                {
                    AttachmentId = Guid.NewGuid(),
                    ComplaintId = upload.EntityId.Value,
                    FileName = upload.FileName,
                    OriginalFileName = upload.FileName,
                    ContentType = upload.ContentType,
                    FileType = upload.MediaType == "Video" ? "Video" : "Image",
                    BlobUrl = upload.ServerUrl,
                    ContainerName = SyncMediaContainer,
                    FileSize = upload.TotalSizeBytes,
                    UploadedBy = userId,
                    UploadedAt = DateTime.UtcNow
                };
                _context.ComplaintAttachments.Add(attachment);
                break;

            default:
                return false;
        }

        await _context.SaveChangesAsync();
        return true;
    }

    private static void SetEntityField(object entity, string fieldName, string value)
    {
        var prop = entity.GetType().GetProperty(fieldName);
        if (prop != null && prop.CanWrite && prop.PropertyType == typeof(string))
        {
            prop.SetValue(entity, value);
        }
    }

    #endregion

    #region Cleanup

    public async Task<int> CleanupExpiredUploadsAsync()
    {
        var expiredUploads = await _context.Set<ChunkedUpload>()
            .Where(u => u.ExpiresAt < DateTime.UtcNow && u.Status != "Completed")
            .ToListAsync();

        var count = 0;
        foreach (var upload in expiredUploads)
        {
            upload.Status = "Expired";
            await CleanupChunksAsync(upload);
            count++;
        }

        if (count > 0)
        {
            await _context.SaveChangesAsync();
            _logger.LogInformation("Cleaned up {Count} expired chunked uploads", count);
        }

        return count;
    }

    private async Task CleanupChunksAsync(ChunkedUpload upload)
    {
        try
        {
            // Load parts if not already loaded
            if (!_context.Entry(upload).Collection(u => u.Parts).IsLoaded)
            {
                await _context.Entry(upload).Collection(u => u.Parts).LoadAsync();
            }

            foreach (var part in upload.Parts.Where(p => !string.IsNullOrEmpty(p.TempBlobPath)))
            {
                try
                {
                    await _blobStorageService.DeleteFileAsync(ChunkedUploadContainer, part.TempBlobPath!);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to delete chunk blob: {Path}", part.TempBlobPath);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to cleanup chunks for upload {UploadId}", upload.UploadId);
        }
    }

    #endregion

    #region Helpers

    private UploadChunkResponse CreateChunkResponse(ChunkedUpload upload, int chunkNumber, string status)
    {
        var receivedChunks = upload.Parts.Count(p => p.Status == "Received" || p.Status == "Verified");
        var missingChunks = upload.Parts
            .Where(p => p.Status != "Received" && p.Status != "Verified")
            .Select(p => p.PartNumber)
            .ToList();

        return new UploadChunkResponse
        {
            UploadId = upload.UploadId,
            ChunkNumber = chunkNumber,
            Status = status,
            ChunksReceived = receivedChunks,
            TotalChunks = upload.TotalChunks,
            BytesUploaded = upload.BytesUploaded,
            TotalBytes = upload.TotalSizeBytes,
            ProgressPercent = upload.TotalSizeBytes > 0
                ? Math.Round(upload.BytesUploaded * 100m / upload.TotalSizeBytes, 1)
                : 0,
            IsComplete = receivedChunks == upload.TotalChunks,
            MissingChunks = missingChunks.Count > 0 ? missingChunks : null
        };
    }

    private static string ComputeMD5Hash(byte[] data)
    {
        var hashBytes = MD5.HashData(data);
        return Convert.ToHexString(hashBytes).ToLowerInvariant();
    }

    private static string GetExtension(string? contentType) => contentType?.ToLower() switch
    {
        "image/jpeg" or "image/jpg" => ".jpg",
        "image/png" => ".png",
        "image/webp" => ".webp",
        "image/gif" => ".gif",
        "video/mp4" => ".mp4",
        "video/quicktime" => ".mov",
        "video/x-msvideo" => ".avi",
        "video/webm" => ".webm",
        "application/pdf" => ".pdf",
        _ => ".bin"
    };

    #endregion
}
