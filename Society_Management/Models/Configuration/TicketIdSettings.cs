namespace Society_Management.Models.Configuration;

/// <summary>
/// Configuration settings for ticket ID generation
/// </summary>
public class TicketIdSettings
{
    /// <summary>
    /// Default format for ticket IDs
    /// </summary>
    public string DefaultFormat { get; set; } = "Sequential";

    /// <summary>
    /// Whether to include society prefix in IDs
    /// </summary>
    public bool IncludeSocietyPrefix { get; set; } = false;

    /// <summary>
    /// Maximum retry attempts for collision resolution
    /// </summary>
    public int MaxRetryAttempts { get; set; } = 5;

    /// <summary>
    /// Whether to log all generated IDs for audit
    /// </summary>
    public bool EnableAuditLogging { get; set; } = true;

    /// <summary>
    /// Sequence padding length (e.g., 4 = 0001, 6 = 000001)
    /// </summary>
    public int SequencePadding { get; set; } = 4;

    /// <summary>
    /// Whether to use monthly reset for sequences
    /// </summary>
    public bool MonthlyReset { get; set; } = true;

    /// <summary>
    /// Module-specific configurations
    /// </summary>
    public Dictionary<string, ModuleTicketConfig> Modules { get; set; } = new()
    {
        ["CMP"] = new ModuleTicketConfig { Prefix = "CMP", Description = "Complaints", SequencePadding = 4 },
        ["EXP"] = new ModuleTicketConfig { Prefix = "EXP", Description = "Expenses", SequencePadding = 5 },
        ["PAY"] = new ModuleTicketConfig { Prefix = "PAY", Description = "Payments", SequencePadding = 6 },
        ["RCP"] = new ModuleTicketConfig { Prefix = "RCP", Description = "Receipts", SequencePadding = 6 },
        ["BIL"] = new ModuleTicketConfig { Prefix = "BIL", Description = "Bills", SequencePadding = 5 },
        ["TKT"] = new ModuleTicketConfig { Prefix = "TKT", Description = "Support Tickets", SequencePadding = 4 },
        ["REQ"] = new ModuleTicketConfig { Prefix = "REQ", Description = "Requests", SequencePadding = 4 },
        ["VIS"] = new ModuleTicketConfig { Prefix = "VIS", Description = "Visitors", SequencePadding = 5 }
    };
}

/// <summary>
/// Configuration for a specific module's ticket ID format
/// </summary>
public class ModuleTicketConfig
{
    /// <summary>
    /// Module prefix (e.g., "CMP", "EXP")
    /// </summary>
    public string Prefix { get; set; } = string.Empty;

    /// <summary>
    /// Human-readable description
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Sequence padding for this module
    /// </summary>
    public int SequencePadding { get; set; } = 4;

    /// <summary>
    /// Custom format override (null = use default)
    /// </summary>
    public string? FormatOverride { get; set; }

    /// <summary>
    /// Whether this module uses society-scoped sequences
    /// </summary>
    public bool SocietyScoped { get; set; } = true;
}

/// <summary>
/// Configuration settings for complaint auto-close and feedback
/// </summary>
public class ComplaintSettings
{
    /// <summary>
    /// Number of days after resolution before auto-close
    /// </summary>
    public int AutoCloseDaysAfterResolution { get; set; } = 7;

    /// <summary>
    /// Whether auto-close is enabled
    /// </summary>
    public bool AutoCloseEnabled { get; set; } = true;

    /// <summary>
    /// Default rating when auto-closed (assumed satisfied)
    /// </summary>
    public int DefaultRatingOnAutoClose { get; set; } = 4;

    /// <summary>
    /// Whether to send reminder email before auto-close
    /// </summary>
    public bool SendReminderBeforeAutoClose { get; set; } = true;

    /// <summary>
    /// Days before auto-close to send reminder
    /// </summary>
    public int ReminderDaysBeforeAutoClose { get; set; } = 2;

    /// <summary>
    /// Interval in hours between auto-close job runs
    /// </summary>
    public int AutoCloseJobIntervalHours { get; set; } = 4;

    /// <summary>
    /// Batch size for auto-close processing
    /// </summary>
    public int AutoCloseBatchSize { get; set; } = 100;

    /// <summary>
    /// Whether to mark auto-closed complaints as satisfied
    /// </summary>
    public bool AssumesSatisfiedOnAutoClose { get; set; } = true;

    /// <summary>
    /// Auto-close system message
    /// </summary>
    public string AutoCloseSystemMessage { get; set; } = "Complaint automatically closed after {0} days without response. If you have any concerns, please reopen the complaint.";
}
