using System.ComponentModel.DataAnnotations;

namespace Society_Management.Models.DTOs.Billing;

public class BillStatusUpdateRequestDto
{
    public List<Guid>? BillIds { get; set; }
    public Guid? SocietyId { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public bool ForceUpdate { get; set; } = false;
    public string? CurrentStatus { get; set; } // Filter by current status before update
}

public class BillStatusUpdateResultDto
{
    public Guid BillId { get; set; }
    public string BillNumber { get; set; } = string.Empty;
    public string UnitNumber { get; set; } = string.Empty;
    public string PreviousStatus { get; set; } = string.Empty;
    public string NewStatus { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public decimal TotalPaid { get; set; }
    public decimal RemainingAmount { get; set; }
    public DateTime DueDate { get; set; }
    public int DaysOverdue { get; set; }
    public bool WasUpdated { get; set; }
    public string UpdateReason { get; set; } = string.Empty;
    public DateTime UpdatedAt { get; set; }
}

public class BillStatusUpdateResponseDto
{
    public bool IsSuccess { get; set; } = true;
    public string? ErrorMessage { get; set; }
    public int TotalProcessed { get; set; }
    public int BillsUpdated { get; set; }
    public int BillsSkipped { get; set; }
    public List<BillStatusUpdateResultDto> Results { get; set; } = new();
    public BillStatusSummaryDto Summary { get; set; } = new();
}

public class BillStatusSummaryDto
{
    public int TotalBills { get; set; }
    public int PaidBills { get; set; }
    public int PendingBills { get; set; }
    public int OverdueBills { get; set; }
    public int CancelledBills { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal TotalPaid { get; set; }
    public decimal TotalPending { get; set; }
    public decimal TotalOverdue { get; set; }
    public DateTime LastStatusUpdate { get; set; }
}

public class BillStatusHistoryDto
{
    public Guid HistoryId { get; set; }
    public Guid BillId { get; set; }
    public string BillNumber { get; set; } = string.Empty;
    public string PreviousStatus { get; set; } = string.Empty;
    public string NewStatus { get; set; } = string.Empty;
    public string UpdateMethod { get; set; } = string.Empty; // Automatic, Manual, Payment
    public string UpdateReason { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public decimal TotalPaid { get; set; }
    public DateTime UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }
    public string? UpdatedByName { get; set; }
}

public class BillStatusValidationDto
{
    public Guid BillId { get; set; }
    public bool IsValid { get; set; } = true;
    public List<string> ValidationErrors { get; set; } = new();
    public List<string> Warnings { get; set; } = new();
    public string RecommendedStatus { get; set; } = string.Empty;
    public string CurrentStatus { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public decimal TotalPaid { get; set; }
    public DateTime DueDate { get; set; }
    public bool IsOverdue { get; set; }
}

public class BillStatusConfigurationDto
{
    public int GracePeriodDays { get; set; } = 0; // Days after due date before marking overdue
    public bool AutoUpdateOnPayment { get; set; } = true;
    public bool AutoUpdateOnDueDate { get; set; } = true;
    public decimal PartialPaymentThreshold { get; set; } = 0.01m; // Minimum amount to consider as payment
    public bool AllowManualOverride { get; set; } = true;
    public List<string> ValidStatuses { get; set; } = new() { "Pending", "Paid", "Overdue", "Cancelled" };
}

public class BillStatusPaymentSummaryDto
{
    public Guid BillId { get; set; }
    public string BillNumber { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public List<PaymentDetailDto> Payments { get; set; } = new();
    public decimal TotalPaid { get; set; }
    public decimal RemainingAmount { get; set; }
    public bool IsFullyPaid { get; set; }
    public DateTime? LastPaymentDate { get; set; }
}

public class PaymentDetailDto
{
    public Guid PaymentId { get; set; }
    public decimal Amount { get; set; }
    public DateTime PaymentDate { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? TransactionReference { get; set; }
}

public class BulkBillStatusUpdateDto
{
    [Required]
    public List<BillStatusChangeDto> StatusChanges { get; set; } = new();
    public string? Reason { get; set; }
    public bool ValidateBeforeUpdate { get; set; } = true;
}

public class BillStatusChangeDto
{
    [Required]
    public Guid BillId { get; set; }
    [Required]
    public string NewStatus { get; set; } = string.Empty;
    public string? Reason { get; set; }
    public bool ForceUpdate { get; set; } = false;
}

public class BillStatusReportDto
{
    public Guid? SocietyId { get; set; }
    public string? SocietyName { get; set; }
    public DateTime ReportDate { get; set; }
    public BillStatusSummaryDto Summary { get; set; } = new();
    public List<BillStatusTrendDto> MonthlyTrends { get; set; } = new();
    public List<BillStatusByUnitTypeDto> StatusByUnitType { get; set; } = new();
    public List<BillStatusUpdateResultDto> RecentStatusChanges { get; set; } = new();
}

public class BillStatusTrendDto
{
    public int Year { get; set; }
    public int Month { get; set; }
    public string MonthName { get; set; } = string.Empty;
    public int TotalBills { get; set; }
    public int PaidBills { get; set; }
    public int PendingBills { get; set; }
    public int OverdueBills { get; set; }
    public decimal PaymentRate { get; set; }
    public decimal AveragePaymentTime { get; set; } // Days from generation to payment
}

public class BillStatusByUnitTypeDto
{
    public string UnitType { get; set; } = string.Empty;
    public int TotalBills { get; set; }
    public int PaidBills { get; set; }
    public int PendingBills { get; set; }
    public int OverdueBills { get; set; }
    public decimal PaymentRate { get; set; }
}