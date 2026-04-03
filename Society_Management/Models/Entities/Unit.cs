using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Society_Management.Models.Entities;

[Table("Unit")]
public class Unit
{
    [Key]
    public Guid UnitId { get; set; }

    [Required]
    public Guid SocietyId { get; set; }

    public Guid? BuildingId { get; set; }

    public Guid? WingId { get; set; }

    [Required]
    [MaxLength(20)]
    public string UnitNumber { get; set; } = string.Empty; // Changed from FlatNumber

    public int Floor { get; set; } = 1;

    [MaxLength(100)]
    public string? UnitType { get; set; } // 1BHK, 2BHK, 3BHK, etc.

    public decimal? CarpetArea { get; set; } // in sq ft

    public decimal? BuiltUpArea { get; set; } // in sq ft

    [MaxLength(50)]
    public string OccupancyStatus { get; set; } = "Vacant"; // Vacant, Occupied, UnderMaintenance

    public Guid? PrimaryOwnerId { get; set; }

    public Guid? CurrentTenantId { get; set; }

    public DateTime? OccupiedSince { get; set; }

    public decimal? MonthlyRent { get; set; }

    public int? Bedrooms { get; set; }

    public int? Bathrooms { get; set; }

    public bool? HasBalcony { get; set; }

    public bool? HasParking { get; set; }

    [MaxLength(500)]
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    // Legacy support - will be removed in next version
    [Obsolete("Use UnitNumber instead")]
    [MaxLength(20)]
    public string? FlatNumber { get; set; }

    [Obsolete("Use PrimaryOwnerId instead")]
    public Guid? OwnerUserId { get; set; }

    // Navigation properties
    [ForeignKey("SocietyId")]
    public virtual Society Society { get; set; } = null!;

    [ForeignKey("BuildingId")]
    public virtual Building? Building { get; set; }

    [ForeignKey("WingId")]
    public virtual Wing? Wing { get; set; }

    [ForeignKey("PrimaryOwnerId")]
    public virtual User? PrimaryOwner { get; set; }

    [ForeignKey("CurrentTenantId")]
    public virtual User? CurrentTenant { get; set; }

    // Legacy navigation property - will be removed in next version
    [Obsolete("Use PrimaryOwner instead")]
    [ForeignKey("OwnerUserId")]
    public virtual User? Owner { get; set; }

    // Related entities
    public virtual ICollection<User> Users { get; set; } = new List<User>();
    public virtual ICollection<UnitMember> UnitMembers { get; set; } = new List<UnitMember>();
    public virtual ICollection<UnitOccupancyHistory> OccupancyHistory { get; set; } = new List<UnitOccupancyHistory>();
    public virtual ICollection<Bill> Bills { get; set; } = new List<Bill>();
    public virtual ICollection<Visitor> Visitors { get; set; } = new List<Visitor>();
    public virtual ICollection<AmenityBooking> AmenityBookings { get; set; } = new List<AmenityBooking>();
    public virtual ICollection<Complaint> Complaints { get; set; } = new List<Complaint>();
    public virtual ICollection<Ledger> Ledgers { get; set; } = new List<Ledger>();
    public virtual ICollection<SosEvent> SosEvents { get; set; } = new List<SosEvent>();
    public virtual ICollection<ParkingSlot> ParkingSlots { get; set; } = new List<ParkingSlot>();
}