using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Society_Management.Models.Entities;

[Table("Building")]
public class Building
{
    [Key]
    public Guid BuildingId { get; set; }

    [Required]
    public Guid SocietyId { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(10)]
    public string? BuildingNumber { get; set; }

    [MaxLength(500)]
    public string? Description { get; set; }

    public int TotalFloors { get; set; } = 0;

    public int TotalWings { get; set; } = 0;

    public int TotalUnits { get; set; } = 0;

    [MaxLength(100)]
    public string? BuildingType { get; set; } // Residential, Commercial, Mixed

    public DateTime? ConstructionYear { get; set; }

    [MaxLength(200)]
    public string? Address { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    // Navigation properties
    [ForeignKey("SocietyId")]
    public virtual Society Society { get; set; } = null!;

    public virtual ICollection<Wing> Wings { get; set; } = new List<Wing>();

    public virtual ICollection<Unit> Units { get; set; } = new List<Unit>();
}