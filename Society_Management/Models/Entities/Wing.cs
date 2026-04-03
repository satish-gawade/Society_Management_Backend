using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Society_Management.Models.Entities;

[Table("Wing")]
public class Wing
{
    [Key]
    public Guid WingId { get; set; }

    [Required]
    public Guid BuildingId { get; set; }

    [Required]
    [MaxLength(50)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(10)]
    public string? WingCode { get; set; } // A, B, C, etc.

    [MaxLength(500)]
    public string? Description { get; set; }

    public int TotalFloors { get; set; } = 0;

    public int UnitsPerFloor { get; set; } = 0;

    public int TotalUnits { get; set; } = 0;

    public int StartingFloor { get; set; } = 1; // Some wings might start from Ground, 1st, etc.

    public int EndingFloor { get; set; } = 1;

    [MaxLength(100)]
    public string? WingType { get; set; } // North Wing, South Wing, Tower A, etc.

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    // Navigation properties
    [ForeignKey("BuildingId")]
    public virtual Building Building { get; set; } = null!;

    public virtual ICollection<Unit> Units { get; set; } = new List<Unit>();
}