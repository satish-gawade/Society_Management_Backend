using System.ComponentModel.DataAnnotations;

namespace Society_Management.Models.DTOs.Billing;

// Late Fee Calculation DTOs
public class LateFeeCalculationRequestDto
{
    public Guid? BillId { get; set; }
    public Guid? SocietyId { get; set; }
    public DateTime? CalculationDate { get; set; }
    public bool ForceRecalculation { get; set; } = false;
}

public class LateFeeCalculationResultDto
{
    public Guid BillId { get; set; }
    public string BillNumber { get; set; } = string.Empty;
    public string UnitNumber { get; set; } = string.Empty;
    public decimal OriginalAmount { get; set; }
    public decimal PreviousLateFee { get; set; }
    public decimal CalculatedLateFee { get; set; }
    public decimal NewTotalAmount { get; set; }
    public int DaysOverdue { get; set; }
    public DateTime DueDate { get; set; }
    public DateTime CalculationDate { get; set; }
    public string LateFeeType { get; set; } = string.Empty;
    public decimal? LateFeeRate { get; set; }
    public decimal? MaxLateFee { get; set; }
    public string CalculationNotes { get; set; } = string.Empty;
    public bool WasUpdated { get; set; }
}

public class LateFeeCalculationResponseDto : BillPdfBaseResponseDto
{
    public LateFeeCalculationResultDto? Result { get; set; }
    public List<LateFeeCalculationResultDto> Results { get; set; } = new();
    public int TotalProcessed { get; set; }
    public int BillsUpdated { get; set; }
    public int BillsSkipped { get; set; }
    public decimal TotalLateFees { get; set; }
    public bool IsSuccess { get; set; } = true;
    public string? ErrorMessage { get; set; }
}

public class LateFeeStatsDto
{
    public int TotalOverdueBills { get; set; }
    public int BillsWithLateFees { get; set; }
    public decimal TotalLateFeeAmount { get; set; }
    public decimal AverageLateFeeAmount { get; set; }
    public int BillsProcessedToday { get; set; }
    public decimal LateFeeCollectedToday { get; set; }
    public Dictionary<string, int> LateFeesByDaysOverdue { get; set; } = new();
    public Dictionary<string, decimal> LateFeeAmountsByType { get; set; } = new();
    public List<LateFeeBillSummaryDto> TopOverdueBills { get; set; } = new();
    public DateTime LastProcessedAt { get; set; }
}

public class LateFeeBillSummaryDto
{
    public Guid BillId { get; set; }
    public string BillNumber { get; set; } = string.Empty;
    public string UnitNumber { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;
    public decimal OriginalAmount { get; set; }
    public decimal LateFeeAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public int DaysOverdue { get; set; }
    public DateTime DueDate { get; set; }
    public DateTime? LastLateFeeCalculation { get; set; }
}

public class LateFeeHistoryDto
{
    public Guid HistoryId { get; set; }
    public Guid BillId { get; set; }
    public decimal PreviousLateFee { get; set; }
    public decimal CalculatedLateFee { get; set; }
    public decimal LateFeeApplied { get; set; }
    public int DaysOverdue { get; set; }
    public DateTime CalculationDate { get; set; }
    public string CalculationMethod { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
    public bool IsManualAdjustment { get; set; }
    public string? ProcessedBy { get; set; }
}

public class ManualLateFeeAdjustmentDto
{
    [Required]
    public Guid BillId { get; set; }
    
    [Required]
    [Range(0, double.MaxValue, ErrorMessage = "Late fee amount must be non-negative")]
    public decimal LateFeeAmount { get; set; }
    
    public string? Reason { get; set; }
    
    public bool ReplaceExistingLateFee { get; set; } = true;
}

public class LateFeeScheduleDto
{
    public Guid SettingId { get; set; }
    public string SettingName { get; set; } = string.Empty;
    public Guid SocietyId { get; set; }
    public string SocietyName { get; set; } = string.Empty;
    public bool EnableLateFee { get; set; }
    public string LateFeeType { get; set; } = string.Empty;
    public decimal? LateFeeAmount { get; set; }
    public decimal? LateFeePercentage { get; set; }
    public decimal? MaxLateFee { get; set; }
    public int GracePeriodDays { get; set; }
    public int OverdueBillsCount { get; set; }
    public decimal EstimatedLateFees { get; set; }
}

public class LateFeeProcessingJobDto
{
    public Guid JobId { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime? EndTime { get; set; }
    public string Status { get; set; } = string.Empty; // Running, Completed, Failed
    public int BillsProcessed { get; set; }
    public int BillsUpdated { get; set; }
    public decimal TotalLateFees { get; set; }
    public string? ErrorMessage { get; set; }
    public List<string> ProcessingLog { get; set; } = new();
}