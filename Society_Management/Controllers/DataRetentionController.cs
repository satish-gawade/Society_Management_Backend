using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Society_Management.Models.DTOs.DataRetention;
using Society_Management.Services;
using System.Security.Claims;

namespace Society_Management.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DataRetentionController : ControllerBase
{
    private readonly IDataRetentionService _retentionService;
    private readonly ILogger<DataRetentionController> _logger;

    public DataRetentionController(
        IDataRetentionService retentionService,
        ILogger<DataRetentionController> logger)
    {
        _retentionService = retentionService;
        _logger = logger;
    }

    private Guid GetUserId() => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new UnauthorizedAccessException());

    #region Policy Endpoints

    /// <summary>
    /// Create a new data retention policy
    /// </summary>
    [HttpPost("policies")]
    [Authorize(Policy = "SuperAdminOnly")]
    [ProducesResponseType(typeof(DataRetentionPolicyResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<DataRetentionPolicyResponse>> CreatePolicy([FromBody] CreateDataRetentionPolicyRequest request)
    {
        try
        {
            var userId = GetUserId();
            var policy = await _retentionService.CreatePolicyAsync(request, userId);

            _logger.LogInformation("User {UserId} created retention policy {PolicyName}", userId, request.PolicyName);

            return CreatedAtAction(nameof(GetPolicyById), new { policyId = policy.PolicyId }, policy);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating retention policy");
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Update an existing policy
    /// </summary>
    [HttpPut("policies/{policyId:guid}")]
    [Authorize(Policy = "SuperAdminOnly")]
    [ProducesResponseType(typeof(DataRetentionPolicyResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DataRetentionPolicyResponse>> UpdatePolicy(Guid policyId, [FromBody] UpdateDataRetentionPolicyRequest request)
    {
        try
        {
            var userId = GetUserId();
            var policy = await _retentionService.UpdatePolicyAsync(policyId, request, userId);

            _logger.LogInformation("User {UserId} updated retention policy {PolicyId}", userId, policyId);

            return Ok(policy);
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { message = $"Policy {policyId} not found" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating retention policy {PolicyId}", policyId);
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Get policy by ID
    /// </summary>
    [HttpGet("policies/{policyId:guid}")]
    [Authorize(Policy = "AdminRoles")]
    [ProducesResponseType(typeof(DataRetentionPolicyResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DataRetentionPolicyResponse>> GetPolicyById(Guid policyId)
    {
        var policy = await _retentionService.GetPolicyByIdAsync(policyId);
        if (policy == null)
            return NotFound(new { message = $"Policy {policyId} not found" });

        return Ok(policy);
    }

    /// <summary>
    /// Get all policies with filtering
    /// </summary>
    [HttpGet("policies")]
    [Authorize(Policy = "AdminRoles")]
    [ProducesResponseType(typeof(DataRetentionPolicyListResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<DataRetentionPolicyListResponse>> GetPolicies([FromQuery] DataRetentionPolicyQuery query)
    {
        var result = await _retentionService.GetPoliciesAsync(query);
        return Ok(result);
    }

    /// <summary>
    /// Delete a policy
    /// </summary>
    [HttpDelete("policies/{policyId:guid}")]
    [Authorize(Policy = "SuperAdminOnly")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> DeletePolicy(Guid policyId)
    {
        try
        {
            var userId = GetUserId();
            var result = await _retentionService.DeletePolicyAsync(policyId);

            if (!result)
                return NotFound(new { message = $"Policy {policyId} not found" });

            _logger.LogWarning("User {UserId} deleted retention policy {PolicyId}", userId, policyId);

            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Toggle policy active status
    /// </summary>
    [HttpPatch("policies/{policyId:guid}/status")]
    [Authorize(Policy = "SuperAdminOnly")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> TogglePolicyStatus(Guid policyId, [FromQuery] bool isActive)
    {
        var userId = GetUserId();
        var result = await _retentionService.TogglePolicyStatusAsync(policyId, isActive, userId);

        if (!result)
            return NotFound(new { message = $"Policy {policyId} not found" });

        _logger.LogInformation("User {UserId} toggled policy {PolicyId} to {Status}", userId, policyId, isActive);

        return Ok(new { message = $"Policy status updated to {(isActive ? "active" : "inactive")}" });
    }

    #endregion

    #region Blob Lifecycle Rules

    /// <summary>
    /// Create a blob lifecycle rule
    /// </summary>
    [HttpPost("blob-rules")]
    [Authorize(Policy = "SuperAdminOnly")]
    [ProducesResponseType(typeof(BlobLifecycleRuleResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<BlobLifecycleRuleResponse>> CreateBlobLifecycleRule([FromBody] CreateBlobLifecycleRuleRequest request)
    {
        var rule = await _retentionService.CreateBlobLifecycleRuleAsync(request);
        return CreatedAtAction(nameof(GetBlobLifecycleRules), null, rule);
    }

    /// <summary>
    /// Update a blob lifecycle rule
    /// </summary>
    [HttpPut("blob-rules/{ruleId:guid}")]
    [Authorize(Policy = "SuperAdminOnly")]
    [ProducesResponseType(typeof(BlobLifecycleRuleResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BlobLifecycleRuleResponse>> UpdateBlobLifecycleRule(Guid ruleId, [FromBody] UpdateBlobLifecycleRuleRequest request)
    {
        try
        {
            var rule = await _retentionService.UpdateBlobLifecycleRuleAsync(ruleId, request);
            return Ok(rule);
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { message = $"Rule {ruleId} not found" });
        }
    }

    /// <summary>
    /// Get all blob lifecycle rules
    /// </summary>
    [HttpGet("blob-rules")]
    [Authorize(Policy = "AdminRoles")]
    [ProducesResponseType(typeof(List<BlobLifecycleRuleResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<BlobLifecycleRuleResponse>>> GetBlobLifecycleRules([FromQuery] Guid? societyId = null)
    {
        var rules = await _retentionService.GetBlobLifecycleRulesAsync(societyId);
        return Ok(rules);
    }

    /// <summary>
    /// Delete a blob lifecycle rule
    /// </summary>
    [HttpDelete("blob-rules/{ruleId:guid}")]
    [Authorize(Policy = "SuperAdminOnly")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteBlobLifecycleRule(Guid ruleId)
    {
        var result = await _retentionService.DeleteBlobLifecycleRuleAsync(ruleId);
        if (!result)
            return NotFound(new { message = $"Rule {ruleId} not found" });

        return NoContent();
    }

    #endregion

    #region Legal Holds

    /// <summary>
    /// Create a legal/compliance hold
    /// </summary>
    [HttpPost("holds")]
    [Authorize(Policy = "SuperAdminOnly")]
    [ProducesResponseType(typeof(DataRetentionHoldResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<DataRetentionHoldResponse>> CreateHold([FromBody] CreateDataRetentionHoldRequest request)
    {
        var userId = GetUserId();
        var hold = await _retentionService.CreateHoldAsync(request, userId);

        _logger.LogWarning("User {UserId} created {HoldType} hold {HoldName} on {EntityType}. Case: {CaseRef}",
            userId, request.HoldType, request.HoldName, request.EntityType, request.CaseReference);

        return CreatedAtAction(nameof(GetHoldById), new { holdId = hold.HoldId }, hold);
    }

    /// <summary>
    /// Release a legal hold
    /// </summary>
    [HttpPost("holds/{holdId:guid}/release")]
    [Authorize(Policy = "SuperAdminOnly")]
    [ProducesResponseType(typeof(DataRetentionHoldResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<DataRetentionHoldResponse>> ReleaseHold(Guid holdId, [FromBody] ReleaseDataRetentionHoldRequest request)
    {
        try
        {
            var userId = GetUserId();
            var hold = await _retentionService.ReleaseHoldAsync(holdId, request, userId);

            _logger.LogWarning("User {UserId} released hold {HoldId}. Reason: {Reason}",
                userId, holdId, request.ReleaseReason);

            return Ok(hold);
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { message = $"Hold {holdId} not found" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Get hold by ID
    /// </summary>
    [HttpGet("holds/{holdId:guid}")]
    [Authorize(Policy = "AdminRoles")]
    [ProducesResponseType(typeof(DataRetentionHoldResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DataRetentionHoldResponse>> GetHoldById(Guid holdId)
    {
        var hold = await _retentionService.GetHoldByIdAsync(holdId);
        if (hold == null)
            return NotFound(new { message = $"Hold {holdId} not found" });

        return Ok(hold);
    }

    /// <summary>
    /// Get all holds with filtering
    /// </summary>
    [HttpGet("holds")]
    [Authorize(Policy = "AdminRoles")]
    [ProducesResponseType(typeof(DataRetentionHoldListResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<DataRetentionHoldListResponse>> GetHolds([FromQuery] DataRetentionHoldQuery query)
    {
        var result = await _retentionService.GetHoldsAsync(query);
        return Ok(result);
    }

    /// <summary>
    /// Check if an entity is on hold
    /// </summary>
    [HttpGet("holds/check")]
    [Authorize(Policy = "AdminRoles")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public async Task<IActionResult> CheckEntityHold([FromQuery] string entityType, [FromQuery] Guid entityId)
    {
        var isOnHold = await _retentionService.IsEntityOnHoldAsync(entityType, entityId);
        return Ok(new { entityType, entityId, isOnHold });
    }

    #endregion

    #region Execution

    /// <summary>
    /// Execute a retention policy manually
    /// </summary>
    [HttpPost("execute")]
    [Authorize(Policy = "SuperAdminOnly")]
    [ProducesResponseType(typeof(ManualExecutionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ManualExecutionResponse>> ExecutePolicy([FromBody] ManualExecutionRequest request)
    {
        try
        {
            var userId = GetUserId();

            _logger.LogWarning("User {UserId} initiating manual retention execution for policy {PolicyId}. Preview: {IsPreview}",
                userId, request.PolicyId, request.PreviewOnly);

            var result = await _retentionService.ExecutePolicyAsync(request, userId);

            return Ok(result);
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { message = $"Policy {request.PolicyId} not found" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error executing retention policy {PolicyId}", request.PolicyId);
            return BadRequest(new { message = "Failed to execute policy", error = ex.Message });
        }
    }

    /// <summary>
    /// Get execution logs
    /// </summary>
    [HttpGet("executions")]
    [Authorize(Policy = "AdminRoles")]
    [ProducesResponseType(typeof(ExecutionLogListResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ExecutionLogListResponse>> GetExecutionLogs([FromQuery] ExecutionLogQuery query)
    {
        var result = await _retentionService.GetExecutionLogsAsync(query);
        return Ok(result);
    }

    /// <summary>
    /// Get execution log by ID
    /// </summary>
    [HttpGet("executions/{executionId:guid}")]
    [Authorize(Policy = "AdminRoles")]
    [ProducesResponseType(typeof(DataRetentionExecutionLogResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DataRetentionExecutionLogResponse>> GetExecutionLogById(Guid executionId)
    {
        var log = await _retentionService.GetExecutionLogByIdAsync(executionId);
        if (log == null)
            return NotFound(new { message = $"Execution log {executionId} not found" });

        return Ok(log);
    }

    #endregion

    #region Dashboard & Analytics

    /// <summary>
    /// Get retention dashboard overview
    /// </summary>
    [HttpGet("dashboard")]
    [Authorize(Policy = "AdminRoles")]
    [ProducesResponseType(typeof(RetentionDashboardResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<RetentionDashboardResponse>> GetDashboard([FromQuery] Guid? societyId = null)
    {
        var dashboard = await _retentionService.GetDashboardAsync(societyId);
        return Ok(dashboard);
    }

    /// <summary>
    /// Get supported entity types for retention
    /// </summary>
    [HttpGet("entity-types")]
    [Authorize(Policy = "AdminRoles")]
    [ProducesResponseType(typeof(SupportedEntityTypesResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<SupportedEntityTypesResponse>> GetSupportedEntityTypes([FromQuery] Guid? societyId = null)
    {
        var result = await _retentionService.GetSupportedEntityTypesAsync(societyId);
        return Ok(result);
    }

    /// <summary>
    /// Generate compliance report
    /// </summary>
    [HttpPost("reports/compliance")]
    [Authorize(Policy = "AdminRoles")]
    [ProducesResponseType(typeof(RetentionComplianceReport), StatusCodes.Status200OK)]
    public async Task<ActionResult<RetentionComplianceReport>> GenerateComplianceReport([FromBody] RetentionComplianceReportRequest request)
    {
        var report = await _retentionService.GenerateComplianceReportAsync(request);

        _logger.LogInformation("User {UserId} generated retention compliance report for society {SocietyId}",
            GetUserId(), request.SocietyId);

        return Ok(report);
    }

    #endregion

    #region System Operations

    /// <summary>
    /// Seed default retention policies (SuperAdmin only)
    /// </summary>
    [HttpPost("seed-defaults")]
    [Authorize(Policy = "SuperAdminOnly")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> SeedDefaultPolicies()
    {
        var userId = GetUserId();

        _logger.LogInformation("User {UserId} initiated seeding of default retention policies", userId);

        await _retentionService.SeedDefaultPoliciesAsync();

        return Ok(new { message = "Default retention policies seeded successfully" });
    }

    /// <summary>
    /// Get standard retention periods
    /// </summary>
    [HttpGet("standard-periods")]
    [Authorize(Policy = "AdminRoles")]
    [ProducesResponseType(typeof(DefaultRetentionPeriods), StatusCodes.Status200OK)]
    public IActionResult GetStandardRetentionPeriods()
    {
        var periods = new DefaultRetentionPeriods
        {
            FinancialRecordsDays = Models.Entities.RetentionPeriods.FinancialRecordsDays,
            ComplianceRecordsDays = Models.Entities.RetentionPeriods.ComplianceRecordsDays,
            AuditLogsDays = Models.Entities.RetentionPeriods.AuditLogsDays,
            OperationalRecordsDays = Models.Entities.RetentionPeriods.OperationalRecordsDays,
            VisitorRecordsDays = Models.Entities.RetentionPeriods.VisitorRecordsDays,
            SessionDataDays = Models.Entities.RetentionPeriods.SessionDataDays,
            TemporaryFilesDays = Models.Entities.RetentionPeriods.TemporaryFilesDays
        };

        return Ok(new
        {
            periods,
            summary = new
            {
                financialRecordsYears = Models.Entities.RetentionPeriods.FinancialRecordsYears,
                complianceRecordsYears = Models.Entities.RetentionPeriods.ComplianceRecordsYears,
                auditLogsYears = Models.Entities.RetentionPeriods.AuditLogsYears,
                operationalRecordsYears = Models.Entities.RetentionPeriods.OperationalRecordsYears,
                visitorRecordsYears = Models.Entities.RetentionPeriods.VisitorRecordsYears
            }
        });
    }

    #endregion
}
