using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Society_Management.Models.Entities;

[Table("ParkingSlot")]
public class ParkingSlot
{
    [Key]
    public Guid SlotId { get; set; }
    
    public Guid? SocietyId { get; set; }
    
    [MaxLength(50)]
    public string? SlotCode { get; set; }
    
    public Guid? UnitId { get; set; }

    // Navigation properties
    [ForeignKey("SocietyId")]
    public virtual Society? Society { get; set; }
    
    [ForeignKey("UnitId")]
    public virtual Unit? Unit { get; set; }
}