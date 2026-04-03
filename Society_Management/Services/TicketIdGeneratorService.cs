using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Society_Management.Data;
using Society_Management.Models.Configuration;
using Society_Management.Models.Entities;

namespace Society_Management.Services;

/// <summary>
/// Generation methods for ticket IDs
/// </summary>
public enum TicketIdFormat
{
    /// <summary>
    /// Sequential format: PREFIX-YYYYMM-0001
    /// </summary>
    Sequential,

    /// <summary>
    /// UUID-based: PREFIX-xxxxxxxx-xxxx
    /// </summary>
    Uuid,

    /// <summary>
    /// Alphanumeric: PREFIX-YYYYMM-XXXX (random alphanumeric)
    /// </summary>
    Alphanumeric,

    /// <summary>
    /// Timestamp-based: PREFIX-YYYYMMDDHHmmss-XXX
    /// </summary>
    Timestamp,

    /// <summary>
    /// Short format: PREFIX-XXXXXX (6 char alphanumeric)
    /// </summary>
    Short
}

/// <summary>
/// Result of ticket ID generation
/// </summary>
public class TicketIdResult
{
    /// <summary>
    /// Whether generation was successful
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// The generated ticket ID
    /// </summary>
    public string TicketId { get; set; } = string.Empty;

    /// <summary>
    /// Error message if failed
    /// </summary>
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// Generation method used
    /// </summary>
    public TicketIdFormat Format { get; set; }

    /// <summary>
    /// Sequence number (for sequential format)
    /// </summary>
    public long? SequenceNumber { get; set; }

    /// <summary>
    /// Number of retry attempts made
    /// </summary>
    public int RetryAttempts { get; set; }
}

/// <summary>
/// Options for generating a ticket ID
/// </summary>
public class TicketIdOptions
{
    /// <summary>
    /// Module prefix (e.g., "CMP", "EXP")
    /// </summary>
    public string ModulePrefix { get; set; } = string.Empty;

    /// <summary>
    /// Society ID for scoped sequences (null for global)
    /// </summary>
    public Guid? SocietyId { get; set; }

    /// <summary>
    /// Entity ID to link (optional)
    /// </summary>
    public Guid? EntityId { get; set; }

    /// <summary>
    /// Entity type name (optional)
    /// </summary>
    public string? EntityType { get; set; }

    /// <summary>
    /// User generating the ID (optional)
    /// </summary>
    public Guid? UserId { get; set; }

    /// <summary>
    /// Override format (null = use default)
    /// </summary>
    public TicketIdFormat? Format { get; set; }

    /// <summary>
    /// Override sequence padding (null = use default)
    /// </summary>
    public int? SequencePadding { get; set; }

    /// <summary>
    /// Custom prefix to prepend (e.g., society code)
    /// </summary>
    public string? CustomPrefix { get; set; }
}

/// <summary>
/// Interface for ticket ID generation service
/// </summary>
public interface ITicketIdGeneratorService
{
    /// <summary>
    /// Generates a unique, collision-safe ticket ID
    /// </summary>
    Task<TicketIdResult> GenerateAsync(TicketIdOptions options);

    /// <summary>
    /// Generates a unique ticket ID with default options for a module
    /// </summary>
    Task<TicketIdResult> GenerateAsync(string modulePrefix, Guid? societyId = null, Guid? userId = null);

    /// <summary>
    /// Validates if a ticket ID already exists
    /// </summary>
    Task<bool> ExistsAsync(string ticketId, string modulePrefix);

    /// <summary>
    /// Gets the next sequence number without generating an ID
    /// </summary>
    Task<long> PeekNextSequenceAsync(string modulePrefix, Guid? societyId = null);

    /// <summary>
    /// Reserves a batch of sequential IDs
    /// </summary>
    Task<List<TicketIdResult>> GenerateBatchAsync(TicketIdOptions options, int count);

    /// <summary>
    /// Gets generation statistics for a module
    /// </summary>
    Task<TicketGenerationStats> GetStatisticsAsync(string modulePrefix, Guid? societyId = null);
}

/// <summary>
/// Statistics for ticket generation
/// </summary>
public class TicketGenerationStats
{
    public string ModulePrefix { get; set; } = string.Empty;
    public Guid? SocietyId { get; set; }
    public long TotalGenerated { get; set; }
    public long CurrentSequence { get; set; }
    public DateTime? LastGeneratedAt { get; set; }
    public string CurrentPeriod { get; set; } = string.Empty;
    public Dictionary<string, long> ByPeriod { get; set; } = [];
}

/// <summary>
/// Service for generating unique, collision-safe ticket IDs
/// Thread-safe implementation with database-backed sequences
/// </summary>
public class TicketIdGeneratorService : ITicketIdGeneratorService
{
    private readonly SocietyManagementDbContext _context;
    private readonly TicketIdSettings _settings;
    private readonly ILogger<TicketIdGeneratorService> _logger;
    private static readonly SemaphoreSlim _sequenceLock = new(1, 1);
    private static readonly char[] AlphanumericChars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789".ToCharArray();

    public TicketIdGeneratorService(
        SocietyManagementDbContext context,
        IOptions<TicketIdSettings> settings,
        ILogger<TicketIdGeneratorService> logger)
    {
        _context = context;
        _settings = settings.Value;
        _logger = logger;
    }

    /// <inheritdoc/>
    public async Task<TicketIdResult> GenerateAsync(TicketIdOptions options)
    {
        var result = new TicketIdResult();
        var retryAttempts = 0;
        var maxRetries = _settings.MaxRetryAttempts;

        // Get module config
        var moduleConfig = _settings.Modules.TryGetValue(options.ModulePrefix, out var config)
            ? config
            : new ModuleTicketConfig { Prefix = options.ModulePrefix, SequencePadding = _settings.SequencePadding };

        var format = options.Format ?? ParseFormat(_settings.DefaultFormat);
        var padding = options.SequencePadding ?? moduleConfig.SequencePadding;

        while (retryAttempts < maxRetries)
        {
            try
            {
                var ticketId = format switch
                {
                    TicketIdFormat.Sequential => await GenerateSequentialIdAsync(options, padding),
                    TicketIdFormat.Uuid => GenerateUuidId(options),
                    TicketIdFormat.Alphanumeric => await GenerateAlphanumericIdAsync(options, padding),
                    TicketIdFormat.Timestamp => GenerateTimestampId(options),
                    TicketIdFormat.Short => GenerateShortId(options),
                    _ => await GenerateSequentialIdAsync(options, padding)
                };

                // Check for collision
                if (await ExistsAsync(ticketId, options.ModulePrefix))
                {
                    retryAttempts++;
                    _logger.LogWarning("Ticket ID collision detected: {TicketId}, attempt {Attempt}", 
                        ticketId, retryAttempts);
                    continue;
                }

                // Log the generated ID for audit
                if (_settings.EnableAuditLogging)
                {
                    await LogGeneratedIdAsync(ticketId, options, format);
                }

                result.Success = true;
                result.TicketId = ticketId;
                result.Format = format;
                result.RetryAttempts = retryAttempts;

                _logger.LogDebug("Generated ticket ID: {TicketId} for module: {Module}", 
                    ticketId, options.ModulePrefix);

                return result;
            }
            catch (DbUpdateConcurrencyException)
            {
                // Concurrency conflict - retry
                retryAttempts++;
                _logger.LogWarning("Concurrency conflict generating ticket ID, attempt {Attempt}", retryAttempts);
                await Task.Delay(10 * retryAttempts); // Exponential backoff
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating ticket ID for module: {Module}", options.ModulePrefix);
                result.Success = false;
                result.ErrorMessage = ex.Message;
                return result;
            }
        }

        result.Success = false;
        result.ErrorMessage = $"Failed to generate unique ticket ID after {maxRetries} attempts";
        result.RetryAttempts = retryAttempts;

        _logger.LogError("Failed to generate unique ticket ID for module: {Module} after {Attempts} attempts",
            options.ModulePrefix, retryAttempts);

        return result;
    }

    /// <inheritdoc/>
    public async Task<TicketIdResult> GenerateAsync(string modulePrefix, Guid? societyId = null, Guid? userId = null)
    {
        return await GenerateAsync(new TicketIdOptions
        {
            ModulePrefix = modulePrefix,
            SocietyId = societyId,
            UserId = userId
        });
    }

    /// <inheritdoc/>
    public async Task<bool> ExistsAsync(string ticketId, string modulePrefix)
    {
        var hash = ComputeHash(ticketId);
        return await _context.Set<TicketIdLog>()
            .AnyAsync(t => t.IdHash == hash && t.ModulePrefix == modulePrefix);
    }

    /// <inheritdoc/>
    public async Task<long> PeekNextSequenceAsync(string modulePrefix, Guid? societyId = null)
    {
        var periodKey = GetPeriodKey();
        var sequence = await GetOrCreateSequenceAsync(modulePrefix, societyId, periodKey);
        return sequence.CurrentSequence + 1;
    }

    /// <inheritdoc/>
    public async Task<List<TicketIdResult>> GenerateBatchAsync(TicketIdOptions options, int count)
    {
        var results = new List<TicketIdResult>();

        await _sequenceLock.WaitAsync();
        try
        {
            for (int i = 0; i < count; i++)
            {
                var result = await GenerateAsync(options);
                results.Add(result);

                if (!result.Success)
                {
                    _logger.LogWarning("Batch generation stopped at {Index} due to failure", i);
                    break;
                }
            }
        }
        finally
        {
            _sequenceLock.Release();
        }

        return results;
    }

    /// <inheritdoc/>
    public async Task<TicketGenerationStats> GetStatisticsAsync(string modulePrefix, Guid? societyId = null)
    {
        var stats = new TicketGenerationStats
        {
            ModulePrefix = modulePrefix,
            SocietyId = societyId,
            CurrentPeriod = GetPeriodKey()
        };

        // Get current sequence
        var currentSequence = await _context.Set<TicketSequence>()
            .Where(s => s.ModulePrefix == modulePrefix && s.SocietyId == societyId)
            .OrderByDescending(s => s.PeriodKey)
            .FirstOrDefaultAsync();

        if (currentSequence != null)
        {
            stats.CurrentSequence = currentSequence.CurrentSequence;
            stats.LastGeneratedAt = currentSequence.LastUpdatedAt;
        }

        // Get totals
        stats.TotalGenerated = await _context.Set<TicketIdLog>()
            .Where(t => t.ModulePrefix == modulePrefix && t.SocietyId == societyId)
            .CountAsync();

        // Get by period (last 12 months)
        var tweleveMonthsAgo = DateTime.UtcNow.AddMonths(-12);
        var periodStats = await _context.Set<TicketIdLog>()
            .Where(t => t.ModulePrefix == modulePrefix && 
                       t.SocietyId == societyId && 
                       t.GeneratedAt >= tweleveMonthsAgo)
            .GroupBy(t => new { t.GeneratedAt.Year, t.GeneratedAt.Month })
            .Select(g => new { Period = $"{g.Key.Year}{g.Key.Month:D2}", Count = g.LongCount() })
            .ToListAsync();

        stats.ByPeriod = periodStats.ToDictionary(p => p.Period, p => p.Count);

        return stats;
    }

    #region Private Methods

    private async Task<string> GenerateSequentialIdAsync(TicketIdOptions options, int padding)
    {
        var periodKey = GetPeriodKey();
        
        await _sequenceLock.WaitAsync();
        try
        {
            var sequence = await GetOrCreateSequenceAsync(options.ModulePrefix, options.SocietyId, periodKey);
            
            // Increment sequence
            sequence.CurrentSequence++;
            sequence.TotalGenerated++;
            sequence.LastUpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            // Build ID: PREFIX-YYYYMM-XXXX
            var sequenceStr = sequence.CurrentSequence.ToString().PadLeft(padding, '0');
            var prefix = options.CustomPrefix != null 
                ? $"{options.CustomPrefix}-{options.ModulePrefix}" 
                : options.ModulePrefix;

            return $"{prefix}-{periodKey}-{sequenceStr}";
        }
        finally
        {
            _sequenceLock.Release();
        }
    }

    private static string GenerateUuidId(TicketIdOptions options)
    {
        var uuid = Guid.NewGuid().ToString("N")[..12].ToUpperInvariant();
        var prefix = options.CustomPrefix != null 
            ? $"{options.CustomPrefix}-{options.ModulePrefix}" 
            : options.ModulePrefix;

        return $"{prefix}-{uuid[..8]}-{uuid[8..]}";
    }

    private async Task<string> GenerateAlphanumericIdAsync(TicketIdOptions options, int padding)
    {
        var periodKey = GetPeriodKey();
        
        // Get sequence for uniqueness base
        await _sequenceLock.WaitAsync();
        try
        {
            var sequence = await GetOrCreateSequenceAsync(options.ModulePrefix, options.SocietyId, periodKey);
            sequence.CurrentSequence++;
            sequence.TotalGenerated++;
            sequence.LastUpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            // Convert sequence to alphanumeric
            var alphanumeric = ToAlphanumeric(sequence.CurrentSequence, padding);
            var prefix = options.CustomPrefix != null 
                ? $"{options.CustomPrefix}-{options.ModulePrefix}" 
                : options.ModulePrefix;

            return $"{prefix}-{periodKey}-{alphanumeric}";
        }
        finally
        {
            _sequenceLock.Release();
        }
    }

    private static string GenerateTimestampId(TicketIdOptions options)
    {
        var timestamp = DateTime.UtcNow.ToString("yyyyMMddHHmmss");
        var random = GenerateRandomAlphanumeric(3);
        var prefix = options.CustomPrefix != null 
            ? $"{options.CustomPrefix}-{options.ModulePrefix}" 
            : options.ModulePrefix;

        return $"{prefix}-{timestamp}-{random}";
    }

    private static string GenerateShortId(TicketIdOptions options)
    {
        var shortCode = GenerateRandomAlphanumeric(6);
        var prefix = options.CustomPrefix != null 
            ? $"{options.CustomPrefix}-{options.ModulePrefix}" 
            : options.ModulePrefix;

        return $"{prefix}-{shortCode}";
    }

    private async Task<TicketSequence> GetOrCreateSequenceAsync(
        string modulePrefix, Guid? societyId, string periodKey)
    {
        var sequence = await _context.Set<TicketSequence>()
            .FirstOrDefaultAsync(s => 
                s.ModulePrefix == modulePrefix && 
                s.SocietyId == societyId && 
                s.PeriodKey == periodKey);

        if (sequence == null)
        {
            sequence = new TicketSequence
            {
                SequenceId = Guid.NewGuid(),
                ModulePrefix = modulePrefix,
                SocietyId = societyId,
                PeriodKey = periodKey,
                CurrentSequence = 0,
                TotalGenerated = 0,
                LastUpdatedAt = DateTime.UtcNow
            };

            _context.Set<TicketSequence>().Add(sequence);
            await _context.SaveChangesAsync();
        }

        return sequence;
    }

    private async Task LogGeneratedIdAsync(string ticketId, TicketIdOptions options, TicketIdFormat format)
    {
        var log = new TicketIdLog
        {
            LogId = Guid.NewGuid(),
            TicketId = ticketId,
            ModulePrefix = options.ModulePrefix,
            SocietyId = options.SocietyId,
            EntityId = options.EntityId,
            EntityType = options.EntityType,
            GenerationMethod = format.ToString(),
            GeneratedAt = DateTime.UtcNow,
            GeneratedBy = options.UserId,
            IdHash = ComputeHash(ticketId)
        };

        _context.Set<TicketIdLog>().Add(log);
        await _context.SaveChangesAsync();
    }

    private static string GetPeriodKey()
    {
        return DateTime.UtcNow.ToString("yyyyMM");
    }

    private static string ComputeHash(string input)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(bytes)[..16];
    }

    private static string ToAlphanumeric(long number, int length)
    {
        var baseNum = AlphanumericChars.Length;
        var result = new char[length];

        for (int i = length - 1; i >= 0; i--)
        {
            result[i] = AlphanumericChars[number % baseNum];
            number /= baseNum;
        }

        return new string(result);
    }

    private static string GenerateRandomAlphanumeric(int length)
    {
        var result = new char[length];
        var bytes = RandomNumberGenerator.GetBytes(length);

        for (int i = 0; i < length; i++)
        {
            result[i] = AlphanumericChars[bytes[i] % AlphanumericChars.Length];
        }

        return new string(result);
    }

    private static TicketIdFormat ParseFormat(string format)
    {
        return format?.ToLowerInvariant() switch
        {
            "sequential" => TicketIdFormat.Sequential,
            "uuid" => TicketIdFormat.Uuid,
            "alphanumeric" => TicketIdFormat.Alphanumeric,
            "timestamp" => TicketIdFormat.Timestamp,
            "short" => TicketIdFormat.Short,
            _ => TicketIdFormat.Sequential
        };
    }

    #endregion
}
