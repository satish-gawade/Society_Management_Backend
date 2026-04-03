namespace Society_Management.Models.Enums;

public enum UserStatus : byte
{
    Inactive = 0,
    Active = 1,
    Suspended = 2
}

public enum BillStatus : byte
{
    Pending = 0,
    Paid = 1,
    Overdue = 2,
    Cancelled = 3
}

public enum PaymentStatus : byte
{
    Failed = 0,
    Success = 1,
    Pending = 2,
    Refunded = 3
}

public enum ComplaintStatus : byte
{
    Open = 0,
    Assigned = 1,
    InProgress = 2,
    Resolved = 3,
    Closed = 4
}

public enum AmenityBookingStatus : byte
{
    Requested = 0,
    Approved = 1,
    Rejected = 2,
    Cancelled = 3,
    Completed = 4
}

public enum LedgerType : byte
{
    Credit = 1,
    Debit = 2
}

public enum OtpStatus : byte
{
    Active = 0,
    Used = 1,
    Expired = 2,
    Blocked = 3
}

public enum SosType
{
    Personal,
    Medical,
    Fire,
    Security,
    Infrastructure
}

public enum ComplaintUrgency
{
    Low = 1,
    Medium = 2,
    High = 3
}