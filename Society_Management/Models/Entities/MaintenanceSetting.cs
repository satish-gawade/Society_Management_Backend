using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Society_Management.Models.Entities;

[Table("MaintenanceSettings")]
public class MaintenanceSetting
{
    [Key]
    public Guid SettingId { get; set; }

    [Required]
    public Guid SocietyId { get; set; }

    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    // Charge Configuration
    [Required]
    [Column(TypeName = "decimal(10,2)")]
    public decimal BaseAmount { get; set; }

    [Required]
    [StringLength(20)]
    public string ChargeFrequency { get; set; } = "Monthly"; // Monthly, Quarterly, Yearly

    [Required]
    [StringLength(20)]
    public string ChargeType { get; set; } = "Fixed"; // Fixed, PerSqFt, PerUnit

    [Column(TypeName = "decimal(8,2)")]
    public decimal? RatePerSqFt { get; set; }

    // Due Date Configuration
    [Required]
    public int DueDay { get; set; } = 5; // Day of month (1-31)

    public int GracePeriodDays { get; set; } = 7;

    // Late Fee Configuration
    public bool EnableLateFee { get; set; } = true;

    [StringLength(20)]
    public string LateFeeType { get; set; } = "Fixed"; // Fixed, Percentage

    [Column(TypeName = "decimal(10,2)")]
    public decimal? LateFeeAmount { get; set; }

    [Column(TypeName = "decimal(5,2)")]
    public decimal? LateFeePercentage { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    public decimal? MaxLateFee { get; set; }

    // Applicability
    [StringLength(20)]
    public string ApplicableToUnits { get; set; } = "All"; // All, Occupied, Owner

    public bool IsActive { get; set; } = true;

    // Auto-generation settings
    public bool AutoGenerateBills { get; set; } = true;

    public int BillGenerationDay { get; set; } = 1; // Day of month to generate bills

    // Audit fields
    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    [StringLength(100)]
    public string? CreatedBy { get; set; }

    [StringLength(100)]
    public string? UpdatedBy { get; set; }

    // Navigation properties
    [ForeignKey("SocietyId")]
    public virtual Society Society { get; set; } = null!;
}