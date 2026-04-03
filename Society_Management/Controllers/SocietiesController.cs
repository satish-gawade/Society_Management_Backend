using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Society_Management.Authorization.Attributes;
using Society_Management.Models.DTOs.Society;
using Society_Management.Services;

namespace Society_Management.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class SocietiesController : ControllerBase
{
    private readonly ISocietyService _societyService;
    private readonly ILogger<SocietiesController> _logger;

    public SocietiesController(ISocietyService societyService, ILogger<SocietiesController> logger)
    {
        _societyService = societyService;
        _logger = logger;
    }

    /// <summary>
    /// Create a new society - SuperAdmin only
    /// </summary>
    [HttpPost]
    [SuperAdminOnly]
    public async Task<ActionResult<SocietyResponseDto>> CreateSociety([FromBody] CreateSocietyDto createDto)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new SocietyResponseDto
                {
                    Success = false,
                    Message = "Invalid input data",
                });
            }

            var result = await _societyService.CreateSocietyAsync(createDto);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Society created successfully: {SocietyName} by user: {UserId}", 
                createDto.Name, User.FindFirst("UserId")?.Value);

            return CreatedAtAction(nameof(GetSociety), 
                new { id = result.Society!.SocietyId }, result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating society: {SocietyName}", createDto.Name);
            return StatusCode(500, new SocietyResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred"
            });
        }
    }

    /// <summary>
    /// Get society by ID
    /// </summary>
    [HttpGet("{id}")]
    [SocietyScope]
    public async Task<ActionResult<SocietyResponseDto>> GetSociety(Guid id)
    {
        try
        {
            var result = await _societyService.GetSocietyAsync(id);

            if (!result.Success)
            {
                return NotFound(result);
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting society: {SocietyId}", id);
            return StatusCode(500, new SocietyResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred"
            });
        }
    }

    /// <summary>
    /// Update society - SuperAdmin only
    /// </summary>
    [HttpPut("{id}")]
    [SuperAdminOnly]
    public async Task<ActionResult<SocietyResponseDto>> UpdateSociety(Guid id, [FromBody] UpdateSocietyDto updateDto)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new SocietyResponseDto
                {
                    Success = false,
                    Message = "Invalid input data"
                });
            }

            var result = await _societyService.UpdateSocietyAsync(id, updateDto);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Society updated successfully: {SocietyId} by user: {UserId}", 
                id, User.FindFirst("UserId")?.Value);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating society: {SocietyId}", id);
            return StatusCode(500, new SocietyResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred"
            });
        }
    }

    /// <summary>
    /// Delete society - SuperAdmin only (soft delete recommended)
    /// </summary>
    [HttpDelete("{id}")]
    [SuperAdminOnly]
    public async Task<ActionResult<SocietyResponseDto>> DeleteSociety(Guid id)
    {
        try
        {
            var result = await _societyService.DeleteSocietyAsync(id);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Society deleted successfully: {SocietyId} by user: {UserId}", 
                id, User.FindFirst("UserId")?.Value);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting society: {SocietyId}", id);
            return StatusCode(500, new SocietyResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred"
            });
        }
    }

    /// <summary>
    /// Get societies with search and pagination
    /// </summary>
    [HttpGet]
    [SocietyScope]
    public async Task<ActionResult<SocietyResponseDto>> GetSocieties([FromQuery] SocietySearchDto searchDto)
    {
        try
        {
            var result = await _societyService.GetSocietiesAsync(searchDto);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting societies");
            return StatusCode(500, new SocietyResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred"
            });
        }
    }

    /// <summary>
    /// Get society statistics - SuperAdmin only
    /// </summary>
    [HttpGet("stats")]
    [SuperAdminOnly]
    public async Task<ActionResult<SocietyStatsDto>> GetSocietyStats()
    {
        try
        {
            var stats = await _societyService.GetSocietyStatsAsync();
            return Ok(stats);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting society statistics");
            return StatusCode(500, new SocietyStatsDto());
        }
    }

    /// <summary>
    /// Check if society exists
    /// </summary>
    [HttpGet("{id}/exists")]
    [SocietyScope]
    public async Task<ActionResult<bool>> SocietyExists(Guid id)
    {
        try
        {
            var exists = await _societyService.SocietyExistsAsync(id);
            return Ok(exists);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking society existence: {SocietyId}", id);
            return StatusCode(500, false);
        }
    }

    /// <summary>
    /// Check if registration number exists
    /// </summary>
    [HttpGet("registration/{registrationNumber}/exists")]
    [SuperAdminOnly]
    public async Task<ActionResult<bool>> RegistrationNumberExists(string registrationNumber)
    {
        try
        {
            var exists = await _societyService.RegistrationNumberExistsAsync(registrationNumber);
            return Ok(exists);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking registration number existence: {RegistrationNumber}", registrationNumber);
            return StatusCode(500, false);
        }
    }

    /// <summary>
    /// Activate/Deactivate society - SuperAdmin only
    /// </summary>
    [HttpPatch("{id}/status")]
    [SuperAdminOnly]
    public async Task<ActionResult<SocietyResponseDto>> UpdateSocietyStatus(Guid id, [FromBody] bool isActive)
    {
        try
        {
            var updateDto = new UpdateSocietyDto { IsActive = isActive };
            var result = await _societyService.UpdateSocietyAsync(id, updateDto);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Society status updated: {SocietyId} to {Status} by user: {UserId}", 
                id, isActive ? "Active" : "Inactive", User.FindFirst("UserId")?.Value);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating society status: {SocietyId}", id);
            return StatusCode(500, new SocietyResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred"
            });
        }
    }
}