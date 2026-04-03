using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using Society_Management.Data;
using Society_Management.Models.DTOs.User;
using Society_Management.Models.Entities;

namespace Society_Management.Services;

public interface IImportHistoryService
{
    Task<ImportHistory> CreateImportRecordAsync(string importId, Guid societyId, Guid importedBy, string importType, UserImportDto? importSettings = null);
    Task UpdateImportProgressAsync(string importId, int processedRecords, int successfulRecords, int failedRecords);
    Task CompleteImportAsync(string importId, UserImportResultDto result);
    Task FailImportAsync(string importId, string errorMessage, List<UserImportError>? errors = null);
    Task<ImportHistory?> GetImportHistoryAsync(string importId);
    Task<List<ImportHistory>> GetUserImportHistoryAsync(Guid userId, int take = 10);
    Task<List<ImportHistory>> GetSocietyImportHistoryAsync(Guid societyId, int take = 20);
    Task<ImportHistoryStatsDto> GetImportStatsAsync(Guid? societyId = null, DateTime? fromDate = null, DateTime? toDate = null);
    Task CleanupOldImportHistoryAsync(int retentionDays = 90);
}

public class ImportHistoryService : IImportHistoryService
{
    private readonly SocietyManagementDbContext _context;
    private readonly ILogger<ImportHistoryService> _logger;

    public ImportHistoryService(SocietyManagementDbContext context, ILogger<ImportHistoryService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<ImportHistory> CreateImportRecordAsync(string importId, Guid societyId, Guid importedBy, string importType, UserImportDto? importSettings = null)
    {
        try
        {
            var importHistory = new ImportHistory
            {
                ImportHistoryId = Guid.NewGuid(),
                ImportId = importId,
                SocietyId = societyId,
                ImportedBy = importedBy,
                ImportType = importType,
                FileName = importSettings?.CsvFile.FileName,
                FileSize = importSettings?.CsvFile.Length,
                Status = "PROCESSING",
                ImportSettings = importSettings != null ? JsonSerializer.Serialize(new
                {
                    UpdateExistingUsers = importSettings.UpdateExistingUsers,
                    SendWelcomeNotifications = importSettings.SendWelcomeNotifications,
                    AssignDefaultRole = importSettings.AssignDefaultRole
                }) : null,
                StartedAt = DateTime.UtcNow
            };

            _context.ImportHistories.Add(importHistory);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Import history record created: {ImportId}", importId);
            return importHistory;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating import history record for {ImportId}", importId);
            throw;
        }
    }

    public async Task UpdateImportProgressAsync(string importId, int processedRecords, int successfulRecords, int failedRecords)
    {
        try
        {
            var importHistory = await _context.ImportHistories
                .FirstOrDefaultAsync(ih => ih.ImportId == importId);

            if (importHistory != null)
            {
                importHistory.ProcessedRecords = processedRecords;
                importHistory.SuccessfulRecords = successfulRecords;
                importHistory.FailedRecords = failedRecords;

                await _context.SaveChangesAsync();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating import progress for {ImportId}", importId);
        }
    }

    public async Task CompleteImportAsync(string importId, UserImportResultDto result)
    {
        try
        {
            var importHistory = await _context.ImportHistories
                .FirstOrDefaultAsync(ih => ih.ImportId == importId);

            if (importHistory != null)
            {
                importHistory.Status = result.Success ? "COMPLETED" : "FAILED";
                importHistory.TotalRecords = result.TotalRecords;
                importHistory.ProcessedRecords = result.TotalRecords;
                importHistory.SuccessfulRecords = result.SuccessfulImports;
                importHistory.FailedRecords = result.FailedImports;
                importHistory.CompletedAt = DateTime.UtcNow;
                
                // Store detailed results and errors
                importHistory.ImportResults = JsonSerializer.Serialize(new
                {
                    Message = result.Message,
                    UpdatedUsers = result.UpdatedUsers,
                    ImportedUsers = result.ImportedUsers.Take(100).ToList(), // Limit to prevent large JSON
                    TotalImportedUsers = result.ImportedUsers.Count
                });

                if (result.Errors.Any())
                {
                    importHistory.ErrorDetails = JsonSerializer.Serialize(result.Errors.Take(50).ToList()); // Limit errors
                }

                await _context.SaveChangesAsync();

                _logger.LogInformation("Import completed: {ImportId}, Success: {Success}, Records: {Total}",
                    importId, result.Success, result.TotalRecords);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error completing import for {ImportId}", importId);
        }
    }

    public async Task FailImportAsync(string importId, string errorMessage, List<UserImportError>? errors = null)
    {
        try
        {
            var importHistory = await _context.ImportHistories
                .FirstOrDefaultAsync(ih => ih.ImportId == importId);

            if (importHistory != null)
            {
                importHistory.Status = "FAILED";
                importHistory.CompletedAt = DateTime.UtcNow;
                importHistory.ErrorDetails = JsonSerializer.Serialize(new
                {
                    ErrorMessage = errorMessage,
                    Errors = errors?.Take(50).ToList() ?? new List<UserImportError>()
                });

                await _context.SaveChangesAsync();

                _logger.LogWarning("Import failed: {ImportId}, Error: {ErrorMessage}", importId, errorMessage);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error marking import as failed for {ImportId}", importId);
        }
    }

    public async Task<ImportHistory?> GetImportHistoryAsync(string importId)
    {
        try
        {
            return await _context.ImportHistories
                .Include(ih => ih.Society)
                .Include(ih => ih.ImportedByUser)
                .FirstOrDefaultAsync(ih => ih.ImportId == importId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving import history for {ImportId}", importId);
            return null;
        }
    }

    public async Task<List<ImportHistory>> GetUserImportHistoryAsync(Guid userId, int take = 10)
    {
        try
        {
            return await _context.ImportHistories
                .Include(ih => ih.Society)
                .Where(ih => ih.ImportedBy == userId)
                .OrderByDescending(ih => ih.StartedAt)
                .Take(take)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving import history for user {UserId}", userId);
            return new List<ImportHistory>();
        }
    }

    public async Task<List<ImportHistory>> GetSocietyImportHistoryAsync(Guid societyId, int take = 20)
    {
        try
        {
            return await _context.ImportHistories
                .Include(ih => ih.ImportedByUser)
                .Where(ih => ih.SocietyId == societyId)
                .OrderByDescending(ih => ih.StartedAt)
                .Take(take)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving import history for society {SocietyId}", societyId);
            return new List<ImportHistory>();
        }
    }

    public async Task<ImportHistoryStatsDto> GetImportStatsAsync(Guid? societyId = null, DateTime? fromDate = null, DateTime? toDate = null)
    {
        try
        {
            var query = _context.ImportHistories.AsQueryable();

            if (societyId.HasValue)
            {
                query = query.Where(ih => ih.SocietyId == societyId.Value);
            }

            if (fromDate.HasValue)
            {
                query = query.Where(ih => ih.StartedAt >= fromDate.Value);
            }

            if (toDate.HasValue)
            {
                query = query.Where(ih => ih.StartedAt <= toDate.Value.AddDays(1));
            }

            var totalImports = await query.CountAsync();
            var successfulImports = await query.CountAsync(ih => ih.Status == "COMPLETED");
            var failedImports = await query.CountAsync(ih => ih.Status == "FAILED");
            var totalUsersImported = await query.Where(ih => ih.Status == "COMPLETED").SumAsync(ih => ih.SuccessfulRecords);
            var totalErrors = await query.Where(ih => ih.Status == "COMPLETED").SumAsync(ih => ih.FailedRecords);

            var averageDuration = await query
                .Where(ih => ih.CompletedAt.HasValue)
                .Select(ih => EF.Functions.DateDiffMinute(ih.StartedAt, ih.CompletedAt.Value))
                .DefaultIfEmpty(0)
                .AverageAsync();

            var largestImport = await query
                .Where(ih => ih.Status == "COMPLETED")
                .OrderByDescending(ih => ih.TotalRecords)
                .Select(ih => new { ih.TotalRecords, ih.FileName, ih.StartedAt })
                .FirstOrDefaultAsync();

            var recentActivity = await query
                .OrderByDescending(ih => ih.StartedAt)
                .Take(5)
                .Select(ih => new { ih.ImportId, ih.Status, ih.TotalRecords, ih.StartedAt, ih.ImportType })
                .ToListAsync();

            return new ImportHistoryStatsDto
            {
                TotalImports = totalImports,
                SuccessfulImports = successfulImports,
                FailedImports = failedImports,
                TotalUsersImported = totalUsersImported,
                TotalErrors = totalErrors,
                SuccessRate = totalImports > 0 ? (double)successfulImports / totalImports * 100 : 0,
                AverageDurationMinutes = averageDuration,
                LargestImport = largestImport != null ? new ImportSummary
                {
                    TotalRecords = largestImport.TotalRecords,
                    FileName = largestImport.FileName,
                    ImportedAt = largestImport.StartedAt
                } : null,
                RecentActivity = recentActivity.Select(ra => new ImportSummary
                {
                    ImportId = ra.ImportId,
                    Status = ra.Status,
                    TotalRecords = ra.TotalRecords,
                    ImportedAt = ra.StartedAt,
                    ImportType = ra.ImportType
                }).ToList()
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calculating import statistics");
            return new ImportHistoryStatsDto();
        }
    }

    public async Task CleanupOldImportHistoryAsync(int retentionDays = 90)
    {
        try
        {
            var cutoffDate = DateTime.UtcNow.AddDays(-retentionDays);
            
            var oldRecords = await _context.ImportHistories
                .Where(ih => ih.StartedAt < cutoffDate && ih.Status != "PROCESSING")
                .ToListAsync();

            if (oldRecords.Any())
            {
                _context.ImportHistories.RemoveRange(oldRecords);
                await _context.SaveChangesAsync();

                _logger.LogInformation("Cleaned up {Count} old import history records older than {Days} days",
                    oldRecords.Count, retentionDays);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error cleaning up old import history records");
        }
    }
}

// Additional DTOs for import history
public class ImportHistoryStatsDto
{
    public int TotalImports { get; set; }
    public int SuccessfulImports { get; set; }
    public int FailedImports { get; set; }
    public int TotalUsersImported { get; set; }
    public int TotalErrors { get; set; }
    public double SuccessRate { get; set; }
    public double AverageDurationMinutes { get; set; }
    public ImportSummary? LargestImport { get; set; }
    public List<ImportSummary> RecentActivity { get; set; } = new List<ImportSummary>();
}

public class ImportSummary
{
    public string ImportId { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public int TotalRecords { get; set; }
    public string? FileName { get; set; }
    public DateTime ImportedAt { get; set; }
    public string ImportType { get; set; } = string.Empty;
}