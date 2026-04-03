using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Society_Management.Authorization.Attributes;
using Society_Management.Models.DTOs.Building;
using Society_Management.Services;

namespace Society_Management.Controllers;

[Authorize]
[ApiController]
[Route("api/societies/{societyId}/buildings")]
public class BuildingsController : ControllerBase
{
    private readonly IBuildingService _buildingService;
    private readonly ILogger<BuildingsController> _logger;

    public BuildingsController(IBuildingService buildingService, ILogger<BuildingsController> logger)
    {
        _buildingService = buildingService;
        _logger = logger;
    }

    private Guid? GetUserSocietyScope()
    {
        var userSocietyId = User.FindFirst("SocietyId")?.Value;
        return string.IsNullOrEmpty(userSocietyId) ? null : Guid.Parse(userSocietyId);
    }

    /// <summary>
    /// Create a new building in a society
    /// </summary>
    [HttpPost]
    [SocietyAdmin]
    public async Task<ActionResult<BuildingResponseDto>> CreateBuilding(Guid societyId, [FromBody] CreateBuildingDto createDto)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new BuildingResponseDto
                {
                    Success = false,
                    Message = "Invalid input data"
                });
            }

            var result = await _buildingService.CreateBuildingAsync(societyId, createDto);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Building created: {BuildingName} in society: {SocietyId} by user: {UserId}", 
                createDto.Name, societyId, User.FindFirst("UserId")?.Value);

            return CreatedAtAction(nameof(GetBuilding), 
                new { societyId = societyId, id = result.Building!.BuildingId }, result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating building: {BuildingName} in society: {SocietyId}", 
                createDto.Name, societyId);
            return StatusCode(500, new BuildingResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred"
            });
        }
    }

    /// <summary>
    /// Get building by ID
    /// </summary>
    [HttpGet("{id}")]
    [SocietyScope]
    public async Task<ActionResult<BuildingResponseDto>> GetBuilding(Guid societyId, Guid id)
    {
        try
        {
            var societyScope = GetUserSocietyScope();
            var result = await _buildingService.GetBuildingAsync(id, societyScope);

            if (!result.Success)
            {
                return NotFound(result);
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting building: {BuildingId} in society: {SocietyId}", id, societyId);
            return StatusCode(500, new BuildingResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred"
            });
        }
    }

    /// <summary>
    /// Update building
    /// </summary>
    [HttpPut("{id}")]
    [SocietyAdmin]
    public async Task<ActionResult<BuildingResponseDto>> UpdateBuilding(Guid societyId, Guid id, [FromBody] UpdateBuildingDto updateDto)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new BuildingResponseDto
                {
                    Success = false,
                    Message = "Invalid input data"
                });
            }

            var societyScope = GetUserSocietyScope();
            var result = await _buildingService.UpdateBuildingAsync(id, updateDto, societyScope);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Building updated: {BuildingId} in society: {SocietyId} by user: {UserId}", 
                id, societyId, User.FindFirst("UserId")?.Value);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating building: {BuildingId} in society: {SocietyId}", id, societyId);
            return StatusCode(500, new BuildingResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred"
            });
        }
    }

    /// <summary>
    /// Delete building
    /// </summary>
    [HttpDelete("{id}")]
    [SocietyAdmin]
    public async Task<ActionResult<BuildingResponseDto>> DeleteBuilding(Guid societyId, Guid id)
    {
        try
        {
            var societyScope = GetUserSocietyScope();
            var result = await _buildingService.DeleteBuildingAsync(id, societyScope);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Building deleted: {BuildingId} in society: {SocietyId} by user: {UserId}", 
                id, societyId, User.FindFirst("UserId")?.Value);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting building: {BuildingId} in society: {SocietyId}", id, societyId);
            return StatusCode(500, new BuildingResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred"
            });
        }
    }

    /// <summary>
    /// Get buildings in a society with search and pagination
    /// </summary>
    [HttpGet]
    [SocietyScope]
    public async Task<ActionResult<BuildingResponseDto>> GetBuildings(Guid societyId, [FromQuery] BuildingSearchDto searchDto)
    {
        try
        {
            var societyScope = GetUserSocietyScope();
            var result = await _buildingService.GetBuildingsAsync(societyId, searchDto, societyScope);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting buildings in society: {SocietyId}", societyId);
            return StatusCode(500, new BuildingResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred"
            });
        }
    }

    /// <summary>
    /// Get building statistics for a society
    /// </summary>
    [HttpGet("stats")]
    [SocietyScope]
    public async Task<ActionResult<BuildingStatsDto>> GetBuildingStats(Guid societyId)
    {
        try
        {
            var societyScope = GetUserSocietyScope();
            var stats = await _buildingService.GetBuildingStatsAsync(societyId, societyScope);
            return Ok(stats);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting building statistics for society: {SocietyId}", societyId);
            return StatusCode(500, new BuildingStatsDto());
        }
    }

    /// <summary>
    /// Check if building exists
    /// </summary>
    [HttpGet("{id}/exists")]
    [SocietyScope]
    public async Task<ActionResult<bool>> BuildingExists(Guid societyId, Guid id)
    {
        try
        {
            var societyScope = GetUserSocietyScope();
            var exists = await _buildingService.BuildingExistsAsync(id, societyScope);
            return Ok(exists);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking building existence: {BuildingId} in society: {SocietyId}", 
                id, societyId);
            return StatusCode(500, false);
        }
    }

    /// <summary>
    /// Get floor plan for a building
    /// </summary>
    [HttpGet("{id}/floorplan")]
    [SocietyScope]
    public async Task<ActionResult<FloorPlanDto>> GetFloorPlan(Guid societyId, Guid id, [FromQuery] Guid? wingId = null)
    {
        try
        {
            var societyScope = GetUserSocietyScope();
            var floorPlan = await _buildingService.GetFloorPlanAsync(id, wingId, societyScope);
            return Ok(floorPlan);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting floor plan for building: {BuildingId} in society: {SocietyId}", 
                id, societyId);
            return StatusCode(500, new FloorPlanDto());
        }
    }

    /// <summary>
    /// Activate/Deactivate building
    /// </summary>
    [HttpPatch("{id}/status")]
    [SocietyAdmin]
    public async Task<ActionResult<BuildingResponseDto>> UpdateBuildingStatus(Guid societyId, Guid id, [FromBody] bool isActive)
    {
        try
        {
            var updateDto = new UpdateBuildingDto { IsActive = isActive };
            var societyScope = GetUserSocietyScope();
            var result = await _buildingService.UpdateBuildingAsync(id, updateDto, societyScope);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Building status updated: {BuildingId} to {Status} by user: {UserId}", 
                id, isActive ? "Active" : "Inactive", User.FindFirst("UserId")?.Value);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating building status: {BuildingId} in society: {SocietyId}", 
                id, societyId);
            return StatusCode(500, new BuildingResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred"
            });
        }
    }
}

// Wings Controller - separate controller for wing-specific operations
[Authorize]
[ApiController]
[Route("api/buildings/{buildingId}/wings")]
public class WingsController : ControllerBase
{
    private readonly IBuildingService _buildingService;
    private readonly ILogger<WingsController> _logger;

    public WingsController(IBuildingService buildingService, ILogger<WingsController> logger)
    {
        _buildingService = buildingService;
        _logger = logger;
    }

    private Guid? GetUserSocietyScope()
    {
        var userSocietyId = User.FindFirst("SocietyId")?.Value;
        return string.IsNullOrEmpty(userSocietyId) ? null : Guid.Parse(userSocietyId);
    }

    /// <summary>
    /// Create a new wing in a building
    /// </summary>
    [HttpPost]
    [SocietyAdmin]
    public async Task<ActionResult<WingResponseDto>> CreateWing(Guid buildingId, [FromBody] CreateWingDto createDto)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new WingResponseDto
                {
                    Success = false,
                    Message = "Invalid input data"
                });
            }

            var societyScope = GetUserSocietyScope();
            var result = await _buildingService.CreateWingAsync(buildingId, createDto, societyScope);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Wing created: {WingName} in building: {BuildingId} by user: {UserId}", 
                createDto.Name, buildingId, User.FindFirst("UserId")?.Value);

            return CreatedAtAction(nameof(GetWing), 
                new { buildingId = buildingId, id = result.Wing!.WingId }, result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating wing: {WingName} in building: {BuildingId}", 
                createDto.Name, buildingId);
            return StatusCode(500, new WingResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred"
            });
        }
    }

    /// <summary>
    /// Create multiple wings in a building
    /// </summary>
    [HttpPost("bulk")]
    [SocietyAdmin]
    public async Task<ActionResult<WingResponseDto>> CreateMultipleWings(Guid buildingId, [FromBody] BulkWingCreateDto bulkDto)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new WingResponseDto
                {
                    Success = false,
                    Message = "Invalid input data"
                });
            }

            var societyScope = GetUserSocietyScope();
            var result = await _buildingService.CreateMultipleWingsAsync(buildingId, bulkDto, societyScope);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Created {Count} wings in building: {BuildingId} by user: {UserId}", 
                bulkDto.Wings.Count, buildingId, User.FindFirst("UserId")?.Value);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating multiple wings in building: {BuildingId}", buildingId);
            return StatusCode(500, new WingResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred"
            });
        }
    }

    /// <summary>
    /// Get wing by ID
    /// </summary>
    [HttpGet("{id}")]
    [SocietyScope]
    public async Task<ActionResult<WingResponseDto>> GetWing(Guid buildingId, Guid id)
    {
        try
        {
            var societyScope = GetUserSocietyScope();
            var result = await _buildingService.GetWingAsync(id, societyScope);

            if (!result.Success)
            {
                return NotFound(result);
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting wing: {WingId} in building: {BuildingId}", id, buildingId);
            return StatusCode(500, new WingResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred"
            });
        }
    }

    /// <summary>
    /// Update wing
    /// </summary>
    [HttpPut("{id}")]
    [SocietyAdmin]
    public async Task<ActionResult<WingResponseDto>> UpdateWing(Guid buildingId, Guid id, [FromBody] UpdateWingDto updateDto)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new WingResponseDto
                {
                    Success = false,
                    Message = "Invalid input data"
                });
            }

            var societyScope = GetUserSocietyScope();
            var result = await _buildingService.UpdateWingAsync(id, updateDto, societyScope);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Wing updated: {WingId} in building: {BuildingId} by user: {UserId}", 
                id, buildingId, User.FindFirst("UserId")?.Value);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating wing: {WingId} in building: {BuildingId}", id, buildingId);
            return StatusCode(500, new WingResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred"
            });
        }
    }

    /// <summary>
    /// Delete wing
    /// </summary>
    [HttpDelete("{id}")]
    [SocietyAdmin]
    public async Task<ActionResult<WingResponseDto>> DeleteWing(Guid buildingId, Guid id)
    {
        try
        {
            var societyScope = GetUserSocietyScope();
            var result = await _buildingService.DeleteWingAsync(id, societyScope);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Wing deleted: {WingId} in building: {BuildingId} by user: {UserId}", 
                id, buildingId, User.FindFirst("UserId")?.Value);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting wing: {WingId} in building: {BuildingId}", id, buildingId);
            return StatusCode(500, new WingResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred"
            });
        }
    }

    /// <summary>
    /// Get wings in a building with search and pagination
    /// </summary>
    [HttpGet]
    [SocietyScope]
    public async Task<ActionResult<WingResponseDto>> GetWings(Guid buildingId, [FromQuery] WingSearchDto searchDto)
    {
        try
        {
            var societyScope = GetUserSocietyScope();
            var result = await _buildingService.GetWingsAsync(buildingId, searchDto, societyScope);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting wings in building: {BuildingId}", buildingId);
            return StatusCode(500, new WingResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred"
            });
        }
    }

    /// <summary>
    /// Check if wing exists
    /// </summary>
    [HttpGet("{id}/exists")]
    [SocietyScope]
    public async Task<ActionResult<bool>> WingExists(Guid buildingId, Guid id)
    {
        try
        {
            var societyScope = GetUserSocietyScope();
            var exists = await _buildingService.WingExistsAsync(id, societyScope);
            return Ok(exists);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking wing existence: {WingId} in building: {BuildingId}", 
                id, buildingId);
            return StatusCode(500, false);
        }
    }

    /// <summary>
    /// Activate/Deactivate wing
    /// </summary>
    [HttpPatch("{id}/status")]
    [SocietyAdmin]
    public async Task<ActionResult<WingResponseDto>> UpdateWingStatus(Guid buildingId, Guid id, [FromBody] bool isActive)
    {
        try
        {
            var updateDto = new UpdateWingDto { IsActive = isActive };
            var societyScope = GetUserSocietyScope();
            var result = await _buildingService.UpdateWingAsync(id, updateDto, societyScope);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Wing status updated: {WingId} to {Status} by user: {UserId}", 
                id, isActive ? "Active" : "Inactive", User.FindFirst("UserId")?.Value);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating wing status: {WingId} in building: {BuildingId}", 
                id, buildingId);
            return StatusCode(500, new WingResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred"
            });
        }
    }
}