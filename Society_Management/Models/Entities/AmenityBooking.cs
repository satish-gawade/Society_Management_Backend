using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Society_Management.Models.Entities;

[Table("AmenityBooking")]
public class AmenityBooking
{
    [Key]
    public Guid BookingId { get; set; }
    
    public Guid? AmenityId { get; set; }
    
    public Guid? UnitId { get; set; }
    
    public DateTime? SlotDate { get; set; }
    
    public byte Status { get; set; }

    // Navigation properties
    [ForeignKey("AmenityId")]
    public virtual Amenity? Amenity { get; set; }
    
    [ForeignKey("UnitId")]
    public virtual Unit? Unit { get; set; }
}