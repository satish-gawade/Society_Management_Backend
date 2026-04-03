using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Society_Management.Authorization.Attributes;
using Society_Management.Models.DTOs.Unit;
using Society_Management.Services;

namespace Society_Management.Controllers;

[Authorize]
[ApiController]
[Route("api/societies/{societyId}/units")]
public class UnitsController : ControllerBase
{
    private readonly IUnitService _unitService;
    private readonly ILogger<UnitsController> _logger;

    public UnitsController(IUnitService unitService, ILogger<UnitsController> logger)
    {
        _unitService = unitService;
        _logger = logger;
    }

    private Guid? GetUserSocietyScope()
    {
        var userSocietyId = User.FindFirst("SocietyId")?.Value;
        return string.IsNullOrEmpty(userSocietyId) ? null : Guid.Parse(userSocietyId);
    }

    /// <summary>
    /// Create a new unit in a society
    /// </summary>
    [HttpPost]
    [SocietyAdmin]
    public async Task<ActionResult<UnitResponseDto>> CreateUnit(Guid societyId, [FromBody] CreateUnitDto createDto)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new UnitResponseDto
                {
                    Success = false,
                    Message = "Invalid input data"
                });
            }

            var result = await _unitService.CreateUnitAsync(societyId, createDto);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Unit created: {UnitNumber} in society: {SocietyId} by user: {UserId}", 
                createDto.UnitNumber, societyId, User.FindFirst("UserId")?.Value);

            return CreatedAtAction(nameof(GetUnit), 
                new { societyId = societyId, id = result.Unit!.UnitId }, result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating unit: {UnitNumber} in society: {SocietyId}", 
                createDto.UnitNumber, societyId);
            return StatusCode(500, new UnitResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred"
            });
        }
    }

    /// <summary>
    /// Create multiple units in bulk
    /// </summary>
    [HttpPost("bulk")]
    [SocietyAdmin]
    public async Task<ActionResult<UnitResponseDto>> CreateBulkUnits(Guid societyId, [FromBody] BulkUnitCreateDto bulkDto)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new UnitResponseDto
                {
                    Success = false,
                    Message = "Invalid input data"
                });
            }

            var result = await _unitService.CreateBulkUnitsAsync(societyId, bulkDto);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Bulk units created in society: {SocietyId} by user: {UserId}", 
                societyId, User.FindFirst("UserId")?.Value);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating bulk units in society: {SocietyId}", societyId);
            return StatusCode(500, new UnitResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred"
            });
        }
    }

    /// <summary>
    /// Get unit by ID
    /// </summary>
    [HttpGet("{id}")]
    [SocietyScope]
    public async Task<ActionResult<UnitResponseDto>> GetUnit(Guid societyId, Guid id)
    {
        try
        {
            var societyScope = GetUserSocietyScope();
            var result = await _unitService.GetUnitAsync(id, societyScope);

            if (!result.Success)
            {
                return NotFound(result);
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting unit: {UnitId} in society: {SocietyId}", id, societyId);
            return StatusCode(500, new UnitResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred"
            });
        }
    }

    /// <summary>
    /// Update unit
    /// </summary>
    [HttpPut("{id}")]
    [SocietyAdmin]
    public async Task<ActionResult<UnitResponseDto>> UpdateUnit(Guid societyId, Guid id, [FromBody] UpdateUnitDto updateDto)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new UnitResponseDto
                {
                    Success = false,
                    Message = "Invalid input data"
                });
            }

            var societyScope = GetUserSocietyScope();
            var result = await _unitService.UpdateUnitAsync(id, updateDto, societyScope);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Unit updated: {UnitId} in society: {SocietyId} by user: {UserId}", 
                id, societyId, User.FindFirst("UserId")?.Value);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating unit: {UnitId} in society: {SocietyId}", id, societyId);
            return StatusCode(500, new UnitResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred"
            });
        }
    }

    /// <summary>
    /// Delete unit
    /// </summary>
    [HttpDelete("{id}")]
    [SocietyAdmin]
    public async Task<ActionResult<UnitResponseDto>> DeleteUnit(Guid societyId, Guid id)
    {
        try
        {
            var societyScope = GetUserSocietyScope();
            var result = await _unitService.DeleteUnitAsync(id, societyScope);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Unit deleted: {UnitId} in society: {SocietyId} by user: {UserId}", 
                id, societyId, User.FindFirst("UserId")?.Value);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting unit: {UnitId} in society: {SocietyId}", id, societyId);
            return StatusCode(500, new UnitResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred"
            });
        }
    }

    /// <summary>
    /// Get units in a society with search and pagination
    /// </summary>
    [HttpGet]
    [SocietyScope]
    public async Task<ActionResult<UnitResponseDto>> GetUnits(Guid societyId, [FromQuery] UnitSearchDto searchDto)
    {
        try
        {
            var societyScope = GetUserSocietyScope();
            var result = await _unitService.GetUnitsAsync(societyId, searchDto, societyScope);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting units in society: {SocietyId}", societyId);
            return StatusCode(500, new UnitResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred"
            });
        }
    }

    /// <summary>
    /// Get available (vacant) units
    /// </summary>
    [HttpGet("available")]
    [SocietyScope]
    public async Task<ActionResult<List<UnitListDto>>> GetAvailableUnits(Guid societyId, [FromQuery] Guid? buildingId = null, [FromQuery] Guid? wingId = null)
    {
        try
        {
            var units = await _unitService.GetAvailableUnitsAsync(societyId, buildingId, wingId);
            return Ok(units);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting available units in society: {SocietyId}", societyId);
            return StatusCode(500, new List<UnitListDto>());
        }
    }

    /// <summary>
    /// Get unit statistics for a society
    /// </summary>
    [HttpGet("stats")]
    [SocietyScope]
    public async Task<ActionResult<UnitStatsDto>> GetUnitStats(Guid societyId, [FromQuery] Guid? buildingId = null, [FromQuery] Guid? wingId = null)
    {
        try
        {
            var societyScope = GetUserSocietyScope();
            var stats = await _unitService.GetUnitStatsAsync(societyId, buildingId, wingId, societyScope);
            return Ok(stats);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting unit statistics for society: {SocietyId}", societyId);
            return StatusCode(500, new UnitStatsDto());
        }
    }

    /// <summary>
    /// Check if unit exists
    /// </summary>
    [HttpGet("{id}/exists")]
    [SocietyScope]
    public async Task<ActionResult<bool>> UnitExists(Guid societyId, Guid id)
    {
        try
        {
            var societyScope = GetUserSocietyScope();
            var exists = await _unitService.UnitExistsAsync(id, societyScope);
            return Ok(exists);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking unit existence: {UnitId} in society: {SocietyId}", 
                id, societyId);
            return StatusCode(500, false);
        }
    }

    /// <summary>
    /// Get unit occupancy history
    /// </summary>
    [HttpGet("{id}/occupancy-history")]
    [SocietyScope]
    public async Task<ActionResult<UnitOccupancyHistoryDto>> GetUnitOccupancyHistory(Guid societyId, Guid id)
    {
        try
        {
            var societyScope = GetUserSocietyScope();
            var history = await _unitService.GetUnitOccupancyHistoryAsync(id, societyScope);
            return Ok(history);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting unit occupancy history: {UnitId} in society: {SocietyId}", 
                id, societyId);
            return StatusCode(500, new UnitOccupancyHistoryDto());
        }
    }

    /// <summary>
    /// Assign primary owner to unit
    /// </summary>
    [HttpPost("{id}/assign-owner")]
    [SocietyAdmin]
    public async Task<ActionResult<UnitResponseDto>> AssignOwner(Guid societyId, Guid id, [FromBody] AssignOwnerDto assignDto)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new UnitResponseDto
                {
                    Success = false,
                    Message = "Invalid input data"
                });
            }

            var societyScope = GetUserSocietyScope();
            var result = await _unitService.AssignOwnerAsync(id, assignDto, societyScope);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Owner assigned to unit: {UnitId} in society: {SocietyId} by user: {UserId}", 
                id, societyId, User.FindFirst("UserId")?.Value);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error assigning owner to unit: {UnitId} in society: {SocietyId}", id, societyId);
            return StatusCode(500, new UnitResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred"
            });
        }
    }

    /// <summary>
    /// Remove owner from unit
    /// </summary>
    [HttpDelete("{id}/remove-owner")]
    [SocietyAdmin]
    public async Task<ActionResult<UnitResponseDto>> RemoveOwner(Guid societyId, Guid id)
    {
        try
        {
            var societyScope = GetUserSocietyScope();
            var result = await _unitService.RemoveOwnerAsync(id, societyScope);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Owner removed from unit: {UnitId} in society: {SocietyId} by user: {UserId}", 
                id, societyId, User.FindFirst("UserId")?.Value);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error removing owner from unit: {UnitId} in society: {SocietyId}", id, societyId);
            return StatusCode(500, new UnitResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred"
            });
        }
    }

    /// <summary>
    /// Transfer unit ownership
    /// </summary>
    [HttpPost("{id}/transfer")]
    [SocietyAdmin]
    public async Task<ActionResult<UnitResponseDto>> TransferUnit(Guid societyId, Guid id, [FromBody] UnitTransferDto transferDto)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new UnitResponseDto
                {
                    Success = false,
                    Message = "Invalid input data"
                });
            }

            var societyScope = GetUserSocietyScope();
            var result = await _unitService.TransferUnitAsync(id, transferDto, societyScope);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Unit transferred: {UnitId} in society: {SocietyId} by user: {UserId}", 
                id, societyId, User.FindFirst("UserId")?.Value);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error transferring unit: {UnitId} in society: {SocietyId}", id, societyId);
            return StatusCode(500, new UnitResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred"
            });
        }
    }

    /// <summary>
    /// Change unit occupancy status
    /// </summary>
    [HttpPatch("{id}/occupancy")]
    [SocietyAdmin]
    public async Task<ActionResult<UnitResponseDto>> ChangeOccupancy(Guid societyId, Guid id, [FromBody] ChangeOccupancyDto occupancyDto)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new UnitResponseDto
                {
                    Success = false,
                    Message = "Invalid input data"
                });
            }

            var societyScope = GetUserSocietyScope();
            var result = await _unitService.ChangeOccupancyAsync(id, occupancyDto, societyScope);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Unit occupancy changed: {UnitId} in society: {SocietyId} by user: {UserId}", 
                id, societyId, User.FindFirst("UserId")?.Value);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error changing unit occupancy: {UnitId} in society: {SocietyId}", id, societyId);
            return StatusCode(500, new UnitResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred"
            });
        }
    }

    /// <summary>
    /// Activate/Deactivate unit
    /// </summary>
    [HttpPatch("{id}/status")]
    [SocietyAdmin]
    public async Task<ActionResult<UnitResponseDto>> UpdateUnitStatus(Guid societyId, Guid id, [FromBody] bool isActive)
    {
        try
        {
            var updateDto = new UpdateUnitDto { IsActive = isActive };
            var societyScope = GetUserSocietyScope();
            var result = await _unitService.UpdateUnitAsync(id, updateDto, societyScope);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Unit status updated: {UnitId} to {Status} by user: {UserId}", 
                id, isActive ? "Active" : "Inactive", User.FindFirst("UserId")?.Value);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating unit status: {UnitId} in society: {SocietyId}", 
                id, societyId);
            return StatusCode(500, new UnitResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred"
            });
        }
    }

    #region Unit Member Management

    /// <summary>
    /// Add a member to a unit (family member)
    /// </summary>
    [HttpPost("{id}/members")]
    [SocietyAdmin]
    public async Task<ActionResult<UnitMemberResponseDto>> AddUnitMember(Guid societyId, Guid id, [FromBody] AddUnitMemberDto memberDto)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new UnitMemberResponseDto
                {
                    Success = false,
                    Message = "Invalid input data"
                });
            }

            var societyScope = GetUserSocietyScope();
            var currentUserId = User.FindFirst("UserId")?.Value;
            var currentUserIdGuid = string.IsNullOrEmpty(currentUserId) ? (Guid?)null : Guid.Parse(currentUserId);

            var result = await _unitService.AddUnitMemberAsync(id, memberDto, societyScope, currentUserIdGuid);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Unit member added: {UserId} to unit: {UnitId} in society: {SocietyId} by user: {CurrentUserId}", 
                memberDto.UserId, id, societyId, currentUserId);

            return CreatedAtAction(nameof(GetUnitMember), 
                new { societyId = societyId, id = id, memberId = result.Member!.UnitMemberId }, result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error adding unit member: {UserId} to unit: {UnitId} in society: {SocietyId}", 
                memberDto.UserId, id, societyId);
            return StatusCode(500, new UnitMemberResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred"
            });
        }
    }

    /// <summary>
    /// Get all members of a unit
    /// </summary>
    [HttpGet("{id}/members")]
    [SocietyScope]
    public async Task<ActionResult<UnitMemberResponseDto>> GetUnitMembers(Guid societyId, Guid id, [FromQuery] UnitMemberSearchDto searchDto)
    {
        try
        {
            var societyScope = GetUserSocietyScope();
            var result = await _unitService.GetUnitMembersAsync(id, searchDto, societyScope);

            if (!result.Success)
            {
                return NotFound(result);
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting unit members for unit: {UnitId} in society: {SocietyId}", id, societyId);
            return StatusCode(500, new UnitMemberResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred"
            });
        }
    }

    /// <summary>
    /// Get a specific unit member
    /// </summary>
    [HttpGet("{id}/members/{memberId}")]
    [SocietyScope]
    public async Task<ActionResult<UnitMemberResponseDto>> GetUnitMember(Guid societyId, Guid id, Guid memberId)
    {
        try
        {
            var societyScope = GetUserSocietyScope();
            var result = await _unitService.GetUnitMemberAsync(id, memberId, societyScope);

            if (!result.Success)
            {
                return NotFound(result);
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting unit member: {MemberId} for unit: {UnitId} in society: {SocietyId}", 
                memberId, id, societyId);
            return StatusCode(500, new UnitMemberResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred"
            });
        }
    }

    /// <summary>
    /// Update a unit member
    /// </summary>
    [HttpPut("{id}/members/{memberId}")]
    [SocietyAdmin]
    public async Task<ActionResult<UnitMemberResponseDto>> UpdateUnitMember(Guid societyId, Guid id, Guid memberId, [FromBody] UpdateUnitMemberDto updateDto)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new UnitMemberResponseDto
                {
                    Success = false,
                    Message = "Invalid input data"
                });
            }

            var societyScope = GetUserSocietyScope();
            var currentUserId = User.FindFirst("UserId")?.Value;
            var currentUserIdGuid = string.IsNullOrEmpty(currentUserId) ? (Guid?)null : Guid.Parse(currentUserId);

            var result = await _unitService.UpdateUnitMemberAsync(id, memberId, updateDto, societyScope, currentUserIdGuid);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Unit member updated: {MemberId} for unit: {UnitId} in society: {SocietyId} by user: {CurrentUserId}", 
                memberId, id, societyId, currentUserId);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating unit member: {MemberId} for unit: {UnitId} in society: {SocietyId}", 
                memberId, id, societyId);
            return StatusCode(500, new UnitMemberResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred"
            });
        }
    }

    /// <summary>
    /// Remove a member from a unit
    /// </summary>
    [HttpDelete("{id}/members/{memberId}")]
    [SocietyAdmin]
    public async Task<ActionResult<UnitMemberResponseDto>> RemoveUnitMember(Guid societyId, Guid id, Guid memberId)
    {
        try
        {
            var societyScope = GetUserSocietyScope();
            var result = await _unitService.RemoveUnitMemberAsync(id, memberId, societyScope);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Unit member removed: {MemberId} from unit: {UnitId} in society: {SocietyId} by user: {UserId}", 
                memberId, id, societyId, User.FindFirst("UserId")?.Value);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error removing unit member: {MemberId} from unit: {UnitId} in society: {SocietyId}", 
                memberId, id, societyId);
            return StatusCode(500, new UnitMemberResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred"
            });
        }
    }

    /// <summary>
    /// Add multiple members to a unit in bulk
    /// </summary>
    [HttpPost("{id}/members/bulk")]
    [SocietyAdmin]
    public async Task<ActionResult<UnitMemberResponseDto>> BulkAddUnitMembers(Guid societyId, Guid id, [FromBody] BulkAddUnitMembersDto bulkDto)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new UnitMemberResponseDto
                {
                    Success = false,
                    Message = "Invalid input data"
                });
            }

            var societyScope = GetUserSocietyScope();
            var currentUserId = User.FindFirst("UserId")?.Value;
            var currentUserIdGuid = string.IsNullOrEmpty(currentUserId) ? (Guid?)null : Guid.Parse(currentUserId);

            var result = await _unitService.BulkAddUnitMembersAsync(id, bulkDto, societyScope, currentUserIdGuid);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Bulk unit members added to unit: {UnitId} in society: {SocietyId} by user: {CurrentUserId}", 
                id, societyId, currentUserId);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error bulk adding unit members to unit: {UnitId} in society: {SocietyId}", 
                id, societyId);
            return StatusCode(500, new UnitMemberResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred"
            });
        }
    }

    /// <summary>
    /// Get unit member statistics
    /// </summary>
    [HttpGet("{id}/members/stats")]
    [SocietyScope]
    public async Task<ActionResult<UnitMemberStatsDto>> GetUnitMemberStats(Guid societyId, Guid id)
    {
        try
        {
            var societyScope = GetUserSocietyScope();
            var stats = await _unitService.GetUnitMemberStatsAsync(id, societyScope);
            return Ok(stats);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting unit member statistics for unit: {UnitId} in society: {SocietyId}", 
                id, societyId);
            return StatusCode(500, new UnitMemberStatsDto());
        }
    }

    /// <summary>
    /// Get available relationship types for unit members
    /// </summary>
    [HttpGet("relationship-types")]
    [SocietyScope]
    public async Task<ActionResult<List<RelationshipTypeDto>>> GetAvailableRelationshipTypes(Guid societyId)
    {
        try
        {
            var relationshipTypes = await _unitService.GetAvailableRelationshipTypesAsync();
            return Ok(relationshipTypes);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting available relationship types");
            return StatusCode(500, new List<RelationshipTypeDto>());
        }
    }

    #endregion

    #region Occupancy Management

    /// <summary>
    /// Post occupancy change for a unit (owner occupied/vacant/tenant)
    /// </summary>
    [HttpPost("{id}/occupancy")]
    [SocietyAdmin]
    public async Task<ActionResult<OccupancyChangeResponseDto>> PostOccupancyChange(Guid societyId, Guid id, [FromBody] OccupancyChangeDto changeDto)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new OccupancyChangeResponseDto
                {
                    Success = false,
                    Message = "Invalid input data"
                });
            }

            var societyScope = GetUserSocietyScope();
            var currentUserId = User.FindFirst("UserId")?.Value;
            var currentUserIdGuid = string.IsNullOrEmpty(currentUserId) ? (Guid?)null : Guid.Parse(currentUserId);

            var result = await _unitService.PostOccupancyChangeAsync(id, changeDto, societyScope, currentUserIdGuid);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Occupancy change posted for unit: {UnitId} to status: {Status} in society: {SocietyId} by user: {UserId}", 
                id, changeDto.OccupancyStatus, societyId, currentUserId);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error posting occupancy change for unit: {UnitId} in society: {SocietyId}", id, societyId);
            return StatusCode(500, new OccupancyChangeResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred"
            });
        }
    }

    /// <summary>
    /// Get occupancy history for units in a society
    /// </summary>
    [HttpGet("occupancy-history")]
    [SocietyScope]
    public async Task<ActionResult<OccupancyHistoryResponseDto>> GetOccupancyHistory(Guid societyId, [FromQuery] OccupancyHistorySearchDto searchDto)
    {
        try
        {
            var societyScope = GetUserSocietyScope();
            var result = await _unitService.GetOccupancyHistoryAsync(societyId, searchDto, societyScope);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting occupancy history for society: {SocietyId}", societyId);
            return StatusCode(500, new OccupancyHistoryResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred"
            });
        }
    }

    /// <summary>
    /// Get occupancy statistics for a society
    /// </summary>
    [HttpGet("occupancy-stats")]
    [SocietyScope]
    public async Task<ActionResult<OccupancyStatsDto>> GetOccupancyStats(Guid societyId, [FromQuery] Guid? buildingId = null, [FromQuery] Guid? wingId = null)
    {
        try
        {
            var societyScope = GetUserSocietyScope();
            var stats = await _unitService.GetOccupancyStatsAsync(societyId, buildingId, wingId, societyScope);
            return Ok(stats);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting occupancy statistics for society: {SocietyId}", societyId);
            return StatusCode(500, new OccupancyStatsDto());
        }
    }

    /// <summary>
    /// Get available occupancy statuses
    /// </summary>
    [HttpGet("occupancy-statuses")]
    [SocietyScope]
    public async Task<ActionResult<List<OccupancyStatusDto>>> GetAvailableOccupancyStatuses(Guid societyId)
    {
        try
        {
            var statuses = await _unitService.GetAvailableOccupancyStatusesAsync();
            return Ok(statuses);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting available occupancy statuses");
            return StatusCode(500, new List<OccupancyStatusDto>());
        }
    }

    /// <summary>
    /// Validate occupancy change before submission
    /// </summary>
    [HttpPost("{id}/occupancy/validate")]
    [SocietyScope]
    public async Task<ActionResult<OccupancyChangeValidationDto>> ValidateOccupancyChange(Guid societyId, Guid id, [FromBody] OccupancyChangeDto changeDto)
    {
        try
        {
            var societyScope = GetUserSocietyScope();
            var validation = await _unitService.ValidateOccupancyChangeAsync(id, changeDto, societyScope);
            return Ok(validation);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating occupancy change for unit: {UnitId} in society: {SocietyId}", id, societyId);
            return StatusCode(500, new OccupancyChangeValidationDto
            {
                UnitId = id,
                NewOccupancyStatus = changeDto.OccupancyStatus,
                ValidationErrors = new List<string> { "An error occurred during validation" }
            });
        }
    }

    #endregion
}

// Additional controller for user-specific unit operations
[Authorize]
[ApiController]
[Route("api/users/{userId}/units")]
public class UserUnitsController : ControllerBase
{
    private readonly IUnitService _unitService;
    private readonly ILogger<UserUnitsController> _logger;

    public UserUnitsController(IUnitService unitService, ILogger<UserUnitsController> logger)
    {
        _unitService = unitService;
        _logger = logger;
    }

    private Guid? GetUserSocietyScope()
    {
        var userSocietyId = User.FindFirst("SocietyId")?.Value;
        return string.IsNullOrEmpty(userSocietyId) ? null : Guid.Parse(userSocietyId);
    }

    /// <summary>
    /// Get units associated with a specific user
    /// </summary>
    [HttpGet]
    [SocietyScope]
    public async Task<ActionResult<List<UnitListDto>>> GetUserUnits(Guid userId)
    {
        try
        {
            var societyScope = GetUserSocietyScope();
            var units = await _unitService.GetUserUnitsAsync(userId, societyScope);
            return Ok(units);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting units for user: {UserId}", userId);
            return StatusCode(500, new List<UnitListDto>());
        }
    }

    /// <summary>
    /// Get unit membership history for a specific user
    /// </summary>
    [HttpGet("history")]
    [SocietyScope]
    public async Task<ActionResult<List<UnitMemberHistoryDto>>> GetUserUnitHistory(Guid userId)
    {
        try
        {
            var societyScope = GetUserSocietyScope();
            var history = await _unitService.GetUserUnitHistoryAsync(userId, societyScope);
            return Ok(history);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting unit history for user: {UserId}", userId);
            return StatusCode(500, new List<UnitMemberHistoryDto>());
        }
    }
}