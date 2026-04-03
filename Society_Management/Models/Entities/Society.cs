using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Society_Management.Models.Entities;

[Table("Society")]
public class Society
{
    [Key]
    public Guid SocietyId { get; set; }

    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? RegistrationNumber { get; set; }

    [MaxLength(500)]
    public string? Address { get; set; }

    [MaxLength(100)]
    public string? City { get; set; }

    [MaxLength(100)]
    public string? State { get; set; }

    [MaxLength(10)]
    public string? PinCode { get; set; }

    [MaxLength(100)]
    public string? Country { get; set; }

    [MaxLength(200)]
    public string? ContactEmail { get; set; }

    [MaxLength(30)]
    public string? ContactPhone { get; set; }

    [MaxLength(100)]
    public string? ContactPersonName { get; set; }

    [MaxLength(100)]
    public string? ContactPersonDesignation { get; set; }

    // Tax Details
    [MaxLength(50)]
    public string? GstNumber { get; set; }

    [MaxLength(50)]
    public string? PanNumber { get; set; }

    [MaxLength(50)]
    public string? TanNumber { get; set; }

    // Additional Society Information
    public int? TotalBuildings { get; set; }

    public int? TotalUnits { get; set; }

    public DateTime? EstablishedDate { get; set; }

    [MaxLength(1000)]
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    // Navigation properties
    public virtual ICollection<Building> Buildings { get; set; } = new List<Building>();
    public virtual ICollection<User> Users { get; set; } = new List<User>();
    public virtual ICollection<Unit> Units { get; set; } = new List<Unit>();
    public virtual ICollection<Bill> Bills { get; set; } = new List<Bill>();
    public virtual ICollection<Complaint> Complaints { get; set; } = new List<Complaint>();
    public virtual ICollection<Visitor> Visitors { get; set; } = new List<Visitor>();
    public virtual ICollection<Amenity> Amenities { get; set; } = new List<Amenity>();
    public virtual ICollection<Vendor> Vendors { get; set; } = new List<Vendor>();
    public virtual ICollection<ParkingSlot> ParkingSlots { get; set; } = new List<ParkingSlot>();
    public virtual ICollection<HouseHelp> HouseHelps { get; set; } = new List<HouseHelp>();
    public virtual ICollection<SosEvent> SosEvents { get; set; } = new List<SosEvent>();
    public virtual ICollection<MaintenanceSetting> MaintenanceSettings { get; set; } = new List<MaintenanceSetting>();
}