using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Society_Management.Models.Entities;

[Table("Amenity")]
public class Amenity
{
    [Key]
    public Guid AmenityId { get; set; }
    
    public Guid? SocietyId { get; set; }
    
    [MaxLength(100)]
    public string? Name { get; set; }
    
    [Column(TypeName = "decimal(10,2)")]
    public decimal? Fee { get; set; }

    // Navigation properties
    [ForeignKey("SocietyId")]
    public virtual Society? Society { get; set; }
    
    public virtual ICollection<AmenityBooking> AmenityBookings { get; set; } = new List<AmenityBooking>();
}