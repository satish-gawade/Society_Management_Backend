using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Society_Management.Models.Entities;

/// <summary>
/// Entity for tracking ticket ID sequences per society and module
/// Ensures collision-safe sequential numbering across restarts
/// </summary>
[Table("TicketSequences")]
public class TicketSequence
{
    /// <summary>
    /// Primary key
    /// </summary>
    [Key]
    public Guid SequenceId { get; set; }

    /// <summary>
    /// Society ID (null for global sequences)
    /// </summary>
    public Guid? SocietyId { get; set; }

    /// <summary>
    /// Module/category for the sequence (e.g., "CMP" for complaints, "EXP" for expenses)
    /// </summary>
    [Required]
    [MaxLength(20)]
    public string ModulePrefix { get; set; } = string.Empty;

    /// <summary>
    /// Year and month for monthly sequences (YYYYMM format)
    /// </summary>
    [Required]
    [MaxLength(6)]
    public string PeriodKey { get; set; } = string.Empty;

    /// <summary>
    /// Current sequence number
    /// </summary>
    [Required]
    public long CurrentSequence { get; set; } = 0;

    /// <summary>
    /// Row version for optimistic concurrency
    /// </summary>
    [Timestamp]
    public byte[] RowVersion { get; set; } = [];

    /// <summary>
    /// Last updated timestamp
    /// </summary>
    public DateTime LastUpdatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Total tickets generated for this sequence
    /// </summary>
    public long TotalGenerated { get; set; } = 0;

    // Navigation properties
    [ForeignKey(nameof(SocietyId))]
    public Society? Society { get; set; }
}

/// <summary>
/// Entity for logging generated ticket IDs for audit and collision detection
/// </summary>
[Table("TicketIdLogs")]
public class TicketIdLog
{
    /// <summary>
    /// Primary key
    /// </summary>
    [Key]
    public Guid LogId { get; set; }

    /// <summary>
    /// The generated ticket ID
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string TicketId { get; set; } = string.Empty;

    /// <summary>
    /// Module that generated this ID
    /// </summary>
    [Required]
    [MaxLength(20)]
    public string ModulePrefix { get; set; } = string.Empty;

    /// <summary>
    /// Society ID (null for global)
    /// </summary>
    public Guid? SocietyId { get; set; }

    /// <summary>
    /// Entity ID this ticket belongs to
    /// </summary>
    public Guid? EntityId { get; set; }

    /// <summary>
    /// Entity type (Complaint, Expense, etc.)
    /// </summary>
    [MaxLength(50)]
    public string? EntityType { get; set; }

    /// <summary>
    /// Generation method used
    /// </summary>
    [Required]
    [MaxLength(30)]
    public string GenerationMethod { get; set; } = string.Empty;

    /// <summary>
    /// When the ID was generated
    /// </summary>
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// User who triggered generation (if applicable)
    /// </summary>
    public Guid? GeneratedBy { get; set; }

    /// <summary>
    /// Hash for quick collision detection
    /// </summary>
    [MaxLength(64)]
    public string? IdHash { get; set; }
}
