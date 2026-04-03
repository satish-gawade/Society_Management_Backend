using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Society_Management.Models.Entities;

[Table("BillGenerationEvents")]
public class BillGenerationEvent
{
    [Key]
    public Guid EventId { get; set; }
    
    [Required]
    [StringLength(50)]
    public string EventType { get; set; } = string.Empty;
    
    [Required]
    public Guid SocietyId { get; set; }
    
    public Guid? MaintenanceSettingId { get; set; }
    
    [Required]
    public string EventData { get; set; } = string.Empty; // JSON data
    
    public bool IsProcessed { get; set; } = false;
    
    public DateTime CreatedAt { get; set; }
    
    public DateTime? ProcessedAt { get; set; }
    
    [StringLength(1000)]
    public string? ErrorMessage { get; set; }
    
    public int RetryCount { get; set; } = 0;
    
    public DateTime? NextRetryAt { get; set; }

    // Navigation properties
    [ForeignKey("SocietyId")]
    public virtual Society Society { get; set; } = null!;
    
    [ForeignKey("MaintenanceSettingId")]
    public virtual MaintenanceSetting? MaintenanceSetting { get; set; }
}