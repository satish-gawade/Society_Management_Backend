using Microsoft.EntityFrameworkCore;
using Society_Management.Data;
using Society_Management.Models.Entities;
using Society_Management.Models.DTOs.Building;

namespace Society_Management.Services;

public interface IBuildingService
{
    // Building CRUD operations
    Task<BuildingResponseDto> CreateBuildingAsync(Guid societyId, CreateBuildingDto createDto);
    Task<BuildingResponseDto> GetBuildingAsync(Guid buildingId, Guid? societyScope = null);
    Task<BuildingResponseDto> UpdateBuildingAsync(Guid buildingId, UpdateBuildingDto updateDto, Guid? societyScope = null);
    Task<BuildingResponseDto> DeleteBuildingAsync(Guid buildingId, Guid? societyScope = null);
    Task<BuildingResponseDto> GetBuildingsAsync(Guid? societyId, BuildingSearchDto searchDto, Guid? societyScope = null);
    
    // Wing CRUD operations
    Task<WingResponseDto> CreateWingAsync(Guid buildingId, CreateWingDto createDto, Guid? societyScope = null);
    Task<WingResponseDto> GetWingAsync(Guid wingId, Guid? societyScope = null);
    Task<WingResponseDto> UpdateWingAsync(Guid wingId, UpdateWingDto updateDto, Guid? societyScope = null);
    Task<WingResponseDto> DeleteWingAsync(Guid wingId, Guid? societyScope = null);
    Task<WingResponseDto> GetWingsAsync(Guid buildingId, WingSearchDto searchDto, Guid? societyScope = null);
    Task<WingResponseDto> CreateMultipleWingsAsync(Guid buildingId, BulkWingCreateDto bulkDto, Guid? societyScope = null);
    
    // Utility methods
    Task<BuildingStatsDto> GetBuildingStatsAsync(Guid? societyId = null, Guid? societyScope = null);
    Task<FloorPlanDto> GetFloorPlanAsync(Guid buildingId, Guid? wingId = null, Guid? societyScope = null);
    Task<bool> BuildingExistsAsync(Guid buildingId, Guid? societyScope = null);
    Task<bool> WingExistsAsync(Guid wingId, Guid? societyScope = null);
    Task<bool> BuildingNameExistsAsync(Guid societyId, string name, Guid? excludeBuildingId = null);
    Task<bool> WingNameExistsAsync(Guid buildingId, string name, Guid? excludeWingId = null);
}

public class BuildingService : IBuildingService
{
    private readonly SocietyManagementDbContext _context;
    private readonly ILogger<BuildingService> _logger;

    public BuildingService(SocietyManagementDbContext context, ILogger<BuildingService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<BuildingResponseDto> CreateBuildingAsync(Guid societyId, CreateBuildingDto createDto)
    {
        try
        {
            // Verify society exists
            var society = await _context.Societies.FirstOrDefaultAsync(s => s.SocietyId == societyId);
            if (society == null)
            {
                return new BuildingResponseDto
                {
                    Success = false,
                    Message = "Society not found"
                };
            }

            // Check if building name already exists in the society
            var nameExists = await BuildingNameExistsAsync(societyId, createDto.Name);
            if (nameExists)
            {
                return new BuildingResponseDto
                {
                    Success = false,
                    Message = "A building with this name already exists in the society"
                };
            }

            var building = new Building
            {
                BuildingId = Guid.NewGuid(),
                SocietyId = societyId,
                Name = createDto.Name.Trim(),
                BuildingNumber = createDto.BuildingNumber?.Trim(),
                Description = createDto.Description?.Trim(),
                TotalFloors = createDto.TotalFloors,
                BuildingType = createDto.BuildingType?.Trim() ?? "Residential",
                ConstructionYear = createDto.ConstructionYear,
                Address = createDto.Address?.Trim(),
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            _context.Buildings.Add(building);

            // Create wings if provided
            if (createDto.Wings?.Any() == true)
            {
                var wings = new List<Wing>();
                foreach (var wingDto in createDto.Wings)
                {
                    var wing = new Wing
                    {
                        WingId = Guid.NewGuid(),
                        BuildingId = building.BuildingId,
                        Name = wingDto.Name.Trim(),
                        WingCode = wingDto.WingCode?.Trim(),
                        Description = wingDto.Description?.Trim(),
                        TotalFloors = wingDto.TotalFloors,
                        UnitsPerFloor = wingDto.UnitsPerFloor,
                        TotalUnits = wingDto.TotalFloors * wingDto.UnitsPerFloor,
                        StartingFloor = wingDto.StartingFloor,
                        EndingFloor = wingDto.StartingFloor + wingDto.TotalFloors - 1,
                        WingType = wingDto.WingType?.Trim(),
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow
                    };
                    wings.Add(wing);
                }

                building.TotalWings = wings.Count;
                building.TotalUnits = wings.Sum(w => w.TotalUnits);
                
                _context.Wings.AddRange(wings);
            }

            await _context.SaveChangesAsync();

            _logger.LogInformation("Building created successfully: {BuildingName} in society: {SocietyId}", 
                building.Name, societyId);

            // Return complete building with wings
            var createdBuilding = await GetBuildingWithDetailsAsync(building.BuildingId);
            var buildingDto = MapToBuildingDto(createdBuilding!);

            return new BuildingResponseDto
            {
                Success = true,
                Message = "Building created successfully",
                Building = buildingDto
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating building: {BuildingName} in society: {SocietyId}", 
                createDto.Name, societyId);
            return new BuildingResponseDto
            {
                Success = false,
                Message = "An error occurred while creating the building"
            };
        }
    }

    public async Task<BuildingResponseDto> GetBuildingAsync(Guid buildingId, Guid? societyScope = null)
    {
        try
        {
            var query = _context.Buildings
                .Include(b => b.Society)
                .Include(b => b.Wings)
                .AsQueryable();

            if (societyScope.HasValue)
            {
                query = query.Where(b => b.SocietyId == societyScope.Value);
            }

            var building = await query.FirstOrDefaultAsync(b => b.BuildingId == buildingId);

            if (building == null)
            {
                return new BuildingResponseDto
                {
                    Success = false,
                    Message = "Building not found"
                };
            }

            var buildingDto = MapToBuildingDto(building);

            return new BuildingResponseDto
            {
                Success = true,
                Message = "Building retrieved successfully",
                Building = buildingDto
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting building: {BuildingId}", buildingId);
            return new BuildingResponseDto
            {
                Success = false,
                Message = "An error occurred while retrieving the building"
            };
        }
    }

    public async Task<BuildingResponseDto> UpdateBuildingAsync(Guid buildingId, UpdateBuildingDto updateDto, Guid? societyScope = null)
    {
        try
        {
            var query = _context.Buildings.AsQueryable();

            if (societyScope.HasValue)
            {
                query = query.Where(b => b.SocietyId == societyScope.Value);
            }

            var building = await query.FirstOrDefaultAsync(b => b.BuildingId == buildingId);

            if (building == null)
            {
                return new BuildingResponseDto
                {
                    Success = false,
                    Message = "Building not found"
                };
            }

            // Check name uniqueness if name is being updated
            if (!string.IsNullOrEmpty(updateDto.Name) && 
                updateDto.Name.Trim() != building.Name)
            {
                var nameExists = await BuildingNameExistsAsync(building.SocietyId, updateDto.Name, buildingId);
                if (nameExists)
                {
                    return new BuildingResponseDto
                    {
                        Success = false,
                        Message = "A building with this name already exists in the society"
                    };
                }
            }

            // Update properties
            if (!string.IsNullOrEmpty(updateDto.Name))
                building.Name = updateDto.Name.Trim();
            
            if (updateDto.BuildingNumber != null)
                building.BuildingNumber = updateDto.BuildingNumber.Trim();
            
            if (updateDto.Description != null)
                building.Description = updateDto.Description.Trim();
            
            if (updateDto.TotalFloors.HasValue)
                building.TotalFloors = updateDto.TotalFloors.Value;
            
            if (updateDto.BuildingType != null)
                building.BuildingType = updateDto.BuildingType.Trim();
            
            if (updateDto.ConstructionYear.HasValue)
                building.ConstructionYear = updateDto.ConstructionYear.Value;
            
            if (updateDto.Address != null)
                building.Address = updateDto.Address.Trim();
            
            if (updateDto.IsActive.HasValue)
                building.IsActive = updateDto.IsActive.Value;

            building.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            _logger.LogInformation("Building updated successfully: {BuildingId}", buildingId);

            var updatedBuilding = await GetBuildingWithDetailsAsync(buildingId);
            var buildingDto = MapToBuildingDto(updatedBuilding!);

            return new BuildingResponseDto
            {
                Success = true,
                Message = "Building updated successfully",
                Building = buildingDto
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating building: {BuildingId}", buildingId);
            return new BuildingResponseDto
            {
                Success = false,
                Message = "An error occurred while updating the building"
            };
        }
    }

    public async Task<BuildingResponseDto> DeleteBuildingAsync(Guid buildingId, Guid? societyScope = null)
    {
        try
        {
            var query = _context.Buildings
                .Include(b => b.Wings)
                .Include(b => b.Units)
                .AsQueryable();

            if (societyScope.HasValue)
            {
                query = query.Where(b => b.SocietyId == societyScope.Value);
            }

            var building = await query.FirstOrDefaultAsync(b => b.BuildingId == buildingId);

            if (building == null)
            {
                return new BuildingResponseDto
                {
                    Success = false,
                    Message = "Building not found"
                };
            }

            // Check if building has associated data
            var hasWings = building.Wings.Any();
            var hasUnits = building.Units.Any();

            if (hasWings || hasUnits)
            {
                return new BuildingResponseDto
                {
                    Success = false,
                    Message = "Cannot delete building. It has associated wings or units. Please deactivate instead."
                };
            }

            _context.Buildings.Remove(building);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Building deleted successfully: {BuildingId}", buildingId);

            return new BuildingResponseDto
            {
                Success = true,
                Message = "Building deleted successfully"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting building: {BuildingId}", buildingId);
            return new BuildingResponseDto
            {
                Success = false,
                Message = "An error occurred while deleting the building"
            };
        }
    }

    public async Task<BuildingResponseDto> GetBuildingsAsync(Guid? societyId, BuildingSearchDto searchDto, Guid? societyScope = null)
    {
        try
        {
            // Validate page size
            if (searchDto.PageSize > 100) searchDto.PageSize = 100;
            if (searchDto.PageSize < 1) searchDto.PageSize = 20;
            if (searchDto.Page < 1) searchDto.Page = 1;

            var query = _context.Buildings
                .Include(b => b.Society)
                .AsQueryable();

            // Apply society scope
            if (societyScope.HasValue)
            {
                query = query.Where(b => b.SocietyId == societyScope.Value);
            }
            else if (societyId.HasValue)
            {
                query = query.Where(b => b.SocietyId == societyId.Value);
            }

            // Apply filters
            if (!string.IsNullOrEmpty(searchDto.Name))
            {
                query = query.Where(b => b.Name.Contains(searchDto.Name));
            }

            if (!string.IsNullOrEmpty(searchDto.BuildingNumber))
            {
                query = query.Where(b => b.BuildingNumber != null && 
                    b.BuildingNumber.Contains(searchDto.BuildingNumber));
            }

            if (!string.IsNullOrEmpty(searchDto.BuildingType))
            {
                query = query.Where(b => b.BuildingType != null && 
                    b.BuildingType.Contains(searchDto.BuildingType));
            }

            if (searchDto.IsActive.HasValue)
            {
                query = query.Where(b => b.IsActive == searchDto.IsActive.Value);
            }

            if (searchDto.MinFloors.HasValue)
            {
                query = query.Where(b => b.TotalFloors >= searchDto.MinFloors.Value);
            }

            if (searchDto.MaxFloors.HasValue)
            {
                query = query.Where(b => b.TotalFloors <= searchDto.MaxFloors.Value);
            }

            if (searchDto.CreatedAfter.HasValue)
            {
                query = query.Where(b => b.CreatedAt >= searchDto.CreatedAfter.Value);
            }

            if (searchDto.CreatedBefore.HasValue)
            {
                query = query.Where(b => b.CreatedAt <= searchDto.CreatedBefore.Value);
            }

            // Get total count
            var totalRecords = await query.CountAsync();
            var totalPages = (int)Math.Ceiling((double)totalRecords / searchDto.PageSize);

            // Apply sorting
            query = searchDto.SortBy.ToLower() switch
            {
                "name" => searchDto.SortDescending 
                    ? query.OrderByDescending(b => b.Name)
                    : query.OrderBy(b => b.Name),
                "buildingnumber" => searchDto.SortDescending 
                    ? query.OrderByDescending(b => b.BuildingNumber)
                    : query.OrderBy(b => b.BuildingNumber),
                "buildingtype" => searchDto.SortDescending 
                    ? query.OrderByDescending(b => b.BuildingType)
                    : query.OrderBy(b => b.BuildingType),
                "totalfloors" => searchDto.SortDescending 
                    ? query.OrderByDescending(b => b.TotalFloors)
                    : query.OrderBy(b => b.TotalFloors),
                _ => searchDto.SortDescending 
                    ? query.OrderByDescending(b => b.CreatedAt)
                    : query.OrderBy(b => b.CreatedAt)
            };

            // Apply pagination
            var buildings = await query
                .Skip((searchDto.Page - 1) * searchDto.PageSize)
                .Take(searchDto.PageSize)
                .ToListAsync();

            var buildingDtos = buildings.Select(MapToBuildingListDto).ToList();

            return new BuildingResponseDto
            {
                Success = true,
                Message = $"Retrieved {buildingDtos.Count} buildings",
                Buildings = buildingDtos,
                Page = searchDto.Page,
                PageSize = searchDto.PageSize,
                TotalRecords = totalRecords,
                TotalPages = totalPages
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting buildings for society: {SocietyId}", societyId);
            return new BuildingResponseDto
            {
                Success = false,
                Message = "An error occurred while retrieving buildings"
            };
        }
    }

    public async Task<WingResponseDto> CreateWingAsync(Guid buildingId, CreateWingDto createDto, Guid? societyScope = null)
    {
        try
        {
            var query = _context.Buildings.AsQueryable();

            if (societyScope.HasValue)
            {
                query = query.Where(b => b.SocietyId == societyScope.Value);
            }

            var building = await query.FirstOrDefaultAsync(b => b.BuildingId == buildingId);

            if (building == null)
            {
                return new WingResponseDto
                {
                    Success = false,
                    Message = "Building not found"
                };
            }

            // Check if wing name already exists in the building
            var nameExists = await WingNameExistsAsync(buildingId, createDto.Name);
            if (nameExists)
            {
                return new WingResponseDto
                {
                    Success = false,
                    Message = "A wing with this name already exists in the building"
                };
            }

            var wing = new Wing
            {
                WingId = Guid.NewGuid(),
                BuildingId = buildingId,
                Name = createDto.Name.Trim(),
                WingCode = createDto.WingCode?.Trim(),
                Description = createDto.Description?.Trim(),
                TotalFloors = createDto.TotalFloors,
                UnitsPerFloor = createDto.UnitsPerFloor,
                TotalUnits = createDto.TotalFloors * createDto.UnitsPerFloor,
                StartingFloor = createDto.StartingFloor,
                EndingFloor = createDto.StartingFloor + createDto.TotalFloors - 1,
                WingType = createDto.WingType?.Trim(),
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            _context.Wings.Add(wing);

            // Update building totals
            building.TotalWings = await _context.Wings.CountAsync(w => w.BuildingId == buildingId) + 1;
            building.TotalUnits += wing.TotalUnits;
            building.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            _logger.LogInformation("Wing created successfully: {WingName} in building: {BuildingId}", 
                wing.Name, buildingId);

            var createdWing = await GetWingWithDetailsAsync(wing.WingId);
            var wingDto = MapToWingDto(createdWing!);

            return new WingResponseDto
            {
                Success = true,
                Message = "Wing created successfully",
                Wing = wingDto
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating wing: {WingName} in building: {BuildingId}", 
                createDto.Name, buildingId);
            return new WingResponseDto
            {
                Success = false,
                Message = "An error occurred while creating the wing"
            };
        }
    }

    public async Task<WingResponseDto> GetWingAsync(Guid wingId, Guid? societyScope = null)
    {
        try
        {
            var query = _context.Wings
                .Include(w => w.Building)
                    .ThenInclude(b => b.Society)
                .AsQueryable();

            if (societyScope.HasValue)
            {
                query = query.Where(w => w.Building.SocietyId == societyScope.Value);
            }

            var wing = await query.FirstOrDefaultAsync(w => w.WingId == wingId);

            if (wing == null)
            {
                return new WingResponseDto
                {
                    Success = false,
                    Message = "Wing not found"
                };
            }

            var wingDto = MapToWingDto(wing);

            return new WingResponseDto
            {
                Success = true,
                Message = "Wing retrieved successfully",
                Wing = wingDto
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting wing: {WingId}", wingId);
            return new WingResponseDto
            {
                Success = false,
                Message = "An error occurred while retrieving the wing"
            };
        }
    }

    public async Task<WingResponseDto> UpdateWingAsync(Guid wingId, UpdateWingDto updateDto, Guid? societyScope = null)
    {
        try
        {
            var query = _context.Wings
                .Include(w => w.Building)
                .AsQueryable();

            if (societyScope.HasValue)
            {
                query = query.Where(w => w.Building.SocietyId == societyScope.Value);
            }

            var wing = await query.FirstOrDefaultAsync(w => w.WingId == wingId);

            if (wing == null)
            {
                return new WingResponseDto
                {
                    Success = false,
                    Message = "Wing not found"
                };
            }

            // Check name uniqueness if name is being updated
            if (!string.IsNullOrEmpty(updateDto.Name) && 
                updateDto.Name.Trim() != wing.Name)
            {
                var nameExists = await WingNameExistsAsync(wing.BuildingId, updateDto.Name, wingId);
                if (nameExists)
                {
                    return new WingResponseDto
                    {
                        Success = false,
                        Message = "A wing with this name already exists in the building"
                    };
                }
            }

            var oldTotalUnits = wing.TotalUnits;

            // Update properties
            if (!string.IsNullOrEmpty(updateDto.Name))
                wing.Name = updateDto.Name.Trim();
            
            if (updateDto.WingCode != null)
                wing.WingCode = updateDto.WingCode.Trim();
            
            if (updateDto.Description != null)
                wing.Description = updateDto.Description.Trim();
            
            if (updateDto.TotalFloors.HasValue)
                wing.TotalFloors = updateDto.TotalFloors.Value;
            
            if (updateDto.UnitsPerFloor.HasValue)
                wing.UnitsPerFloor = updateDto.UnitsPerFloor.Value;
            
            if (updateDto.StartingFloor.HasValue)
                wing.StartingFloor = updateDto.StartingFloor.Value;
            
            if (updateDto.WingType != null)
                wing.WingType = updateDto.WingType.Trim();
            
            if (updateDto.IsActive.HasValue)
                wing.IsActive = updateDto.IsActive.Value;

            // Recalculate totals
            wing.TotalUnits = wing.TotalFloors * wing.UnitsPerFloor;
            wing.EndingFloor = wing.StartingFloor + wing.TotalFloors - 1;
            wing.UpdatedAt = DateTime.UtcNow;

            // Update building totals if units changed
            var building = wing.Building;
            building.TotalUnits = building.TotalUnits - oldTotalUnits + wing.TotalUnits;
            building.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            _logger.LogInformation("Wing updated successfully: {WingId}", wingId);

            var updatedWing = await GetWingWithDetailsAsync(wingId);
            var wingDto = MapToWingDto(updatedWing!);

            return new WingResponseDto
            {
                Success = true,
                Message = "Wing updated successfully",
                Wing = wingDto
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating wing: {WingId}", wingId);
            return new WingResponseDto
            {
                Success = false,
                Message = "An error occurred while updating the wing"
            };
        }
    }

    public async Task<WingResponseDto> DeleteWingAsync(Guid wingId, Guid? societyScope = null)
    {
        try
        {
            var query = _context.Wings
                .Include(w => w.Building)
                .Include(w => w.Units)
                .AsQueryable();

            if (societyScope.HasValue)
            {
                query = query.Where(w => w.Building.SocietyId == societyScope.Value);
            }

            var wing = await query.FirstOrDefaultAsync(w => w.WingId == wingId);

            if (wing == null)
            {
                return new WingResponseDto
                {
                    Success = false,
                    Message = "Wing not found"
                };
            }

            // Check if wing has associated units
            var hasUnits = wing.Units.Any();

            if (hasUnits)
            {
                return new WingResponseDto
                {
                    Success = false,
                    Message = "Cannot delete wing. It has associated units. Please deactivate instead."
                };
            }

            // Update building totals
            var building = wing.Building;
            building.TotalWings = await _context.Wings.CountAsync(w => w.BuildingId == wing.BuildingId) - 1;
            building.TotalUnits -= wing.TotalUnits;
            building.UpdatedAt = DateTime.UtcNow;

            _context.Wings.Remove(wing);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Wing deleted successfully: {WingId}", wingId);

            return new WingResponseDto
            {
                Success = true,
                Message = "Wing deleted successfully"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting wing: {WingId}", wingId);
            return new WingResponseDto
            {
                Success = false,
                Message = "An error occurred while deleting the wing"
            };
        }
    }

    public async Task<WingResponseDto> GetWingsAsync(Guid buildingId, WingSearchDto searchDto, Guid? societyScope = null)
    {
        try
        {
            // Validate page size
            if (searchDto.PageSize > 100) searchDto.PageSize = 100;
            if (searchDto.PageSize < 1) searchDto.PageSize = 20;
            if (searchDto.Page < 1) searchDto.Page = 1;

            var query = _context.Wings
                .Include(w => w.Building)
                .Where(w => w.BuildingId == buildingId)
                .AsQueryable();

            if (societyScope.HasValue)
            {
                query = query.Where(w => w.Building.SocietyId == societyScope.Value);
            }

            // Apply filters
            if (!string.IsNullOrEmpty(searchDto.Name))
            {
                query = query.Where(w => w.Name.Contains(searchDto.Name));
            }

            if (!string.IsNullOrEmpty(searchDto.WingCode))
            {
                query = query.Where(w => w.WingCode != null && 
                    w.WingCode.Contains(searchDto.WingCode));
            }

            if (!string.IsNullOrEmpty(searchDto.WingType))
            {
                query = query.Where(w => w.WingType != null && 
                    w.WingType.Contains(searchDto.WingType));
            }

            if (searchDto.IsActive.HasValue)
            {
                query = query.Where(w => w.IsActive == searchDto.IsActive.Value);
            }

            if (searchDto.MinFloors.HasValue)
            {
                query = query.Where(w => w.TotalFloors >= searchDto.MinFloors.Value);
            }

            if (searchDto.MaxFloors.HasValue)
            {
                query = query.Where(w => w.TotalFloors <= searchDto.MaxFloors.Value);
            }

            if (searchDto.CreatedAfter.HasValue)
            {
                query = query.Where(w => w.CreatedAt >= searchDto.CreatedAfter.Value);
            }

            if (searchDto.CreatedBefore.HasValue)
            {
                query = query.Where(w => w.CreatedAt <= searchDto.CreatedBefore.Value);
            }

            // Get total count
            var totalRecords = await query.CountAsync();
            var totalPages = (int)Math.Ceiling((double)totalRecords / searchDto.PageSize);

            // Apply sorting
            query = searchDto.SortBy.ToLower() switch
            {
                "name" => searchDto.SortDescending 
                    ? query.OrderByDescending(w => w.Name)
                    : query.OrderBy(w => w.Name),
                "wingcode" => searchDto.SortDescending 
                    ? query.OrderByDescending(w => w.WingCode)
                    : query.OrderBy(w => w.WingCode),
                "wingtype" => searchDto.SortDescending 
                    ? query.OrderByDescending(w => w.WingType)
                    : query.OrderBy(w => w.WingType),
                "totalfloors" => searchDto.SortDescending 
                    ? query.OrderByDescending(w => w.TotalFloors)
                    : query.OrderBy(w => w.TotalFloors),
                "totalunits" => searchDto.SortDescending 
                    ? query.OrderByDescending(w => w.TotalUnits)
                    : query.OrderBy(w => w.TotalUnits),
                _ => searchDto.SortDescending 
                    ? query.OrderByDescending(w => w.CreatedAt)
                    : query.OrderBy(w => w.CreatedAt)
            };

            // Apply pagination
            var wings = await query
                .Skip((searchDto.Page - 1) * searchDto.PageSize)
                .Take(searchDto.PageSize)
                .ToListAsync();

            var wingDtos = wings.Select(MapToWingListDto).ToList();

            return new WingResponseDto
            {
                Success = true,
                Message = $"Retrieved {wingDtos.Count} wings",
                Wings = wingDtos,
                Page = searchDto.Page,
                PageSize = searchDto.PageSize,
                TotalRecords = totalRecords,
                TotalPages = totalPages
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting wings for building: {BuildingId}", buildingId);
            return new WingResponseDto
            {
                Success = false,
                Message = "An error occurred while retrieving wings"
            };
        }
    }

    public async Task<WingResponseDto> CreateMultipleWingsAsync(Guid buildingId, BulkWingCreateDto bulkDto, Guid? societyScope = null)
    {
        try
        {
            var query = _context.Buildings.AsQueryable();

            if (societyScope.HasValue)
            {
                query = query.Where(b => b.SocietyId == societyScope.Value);
            }

            var building = await query.FirstOrDefaultAsync(b => b.BuildingId == buildingId);

            if (building == null)
            {
                return new WingResponseDto
                {
                    Success = false,
                    Message = "Building not found"
                };
            }

            if (!bulkDto.Wings.Any())
            {
                return new WingResponseDto
                {
                    Success = false,
                    Message = "No wings provided"
                };
            }

            // Check for duplicate names within the batch and existing wings
            var wingNames = bulkDto.Wings.Select(w => w.Name.Trim().ToLower()).ToList();
            var duplicateNames = wingNames.GroupBy(n => n).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
            
            if (duplicateNames.Any())
            {
                return new WingResponseDto
                {
                    Success = false,
                    Message = $"Duplicate wing names found: {string.Join(", ", duplicateNames)}"
                };
            }

            // Check against existing wings
            var existingNames = await _context.Wings
                .Where(w => w.BuildingId == buildingId)
                .Where(w => wingNames.Contains(w.Name.ToLower()))
                .Select(w => w.Name)
                .ToListAsync();

            if (existingNames.Any())
            {
                return new WingResponseDto
                {
                    Success = false,
                    Message = $"Wing names already exist: {string.Join(", ", existingNames)}"
                };
            }

            var wings = new List<Wing>();
            var totalUnits = 0;

            foreach (var wingDto in bulkDto.Wings)
            {
                var wing = new Wing
                {
                    WingId = Guid.NewGuid(),
                    BuildingId = buildingId,
                    Name = wingDto.Name.Trim(),
                    WingCode = wingDto.WingCode?.Trim(),
                    Description = wingDto.Description?.Trim(),
                    TotalFloors = wingDto.TotalFloors,
                    UnitsPerFloor = wingDto.UnitsPerFloor,
                    TotalUnits = wingDto.TotalFloors * wingDto.UnitsPerFloor,
                    StartingFloor = wingDto.StartingFloor,
                    EndingFloor = wingDto.StartingFloor + wingDto.TotalFloors - 1,
                    WingType = wingDto.WingType?.Trim(),
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };
                wings.Add(wing);
                totalUnits += wing.TotalUnits;
            }

            _context.Wings.AddRange(wings);

            // Update building totals
            building.TotalWings = await _context.Wings.CountAsync(w => w.BuildingId == buildingId) + wings.Count;
            building.TotalUnits += totalUnits;
            building.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            _logger.LogInformation("Created {Count} wings in building: {BuildingId}", wings.Count, buildingId);

            var wingDtos = wings.Select(w => MapToWingListDto(w)).ToList();

            return new WingResponseDto
            {
                Success = true,
                Message = $"Successfully created {wings.Count} wings",
                Wings = wingDtos
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating multiple wings in building: {BuildingId}", buildingId);
            return new WingResponseDto
            {
                Success = false,
                Message = "An error occurred while creating wings"
            };
        }
    }

    public async Task<BuildingStatsDto> GetBuildingStatsAsync(Guid? societyId = null, Guid? societyScope = null)
    {
        try
        {
            var query = _context.Buildings.AsQueryable();

            if (societyScope.HasValue)
            {
                query = query.Where(b => b.SocietyId == societyScope.Value);
            }
            else if (societyId.HasValue)
            {
                query = query.Where(b => b.SocietyId == societyId.Value);
            }

            var totalBuildings = await query.CountAsync();
            var activeBuildings = await query.CountAsync(b => b.IsActive);
            var inactiveBuildings = totalBuildings - activeBuildings;
            
            var totalWings = await query.SumAsync(b => b.TotalWings);
            var totalUnits = await query.SumAsync(b => b.TotalUnits);
            var totalFloors = await query.SumAsync(b => b.TotalFloors);

            var buildingsByType = await query
                .Where(b => !string.IsNullOrEmpty(b.BuildingType))
                .GroupBy(b => b.BuildingType)
                .Select(g => new { Type = g.Key!, Count = g.Count() })
                .ToDictionaryAsync(x => x.Type, x => x.Count);

            var buildingsByFloorsRange = new Dictionary<string, int>
            {
                ["1-5 floors"] = await query.CountAsync(b => b.TotalFloors >= 1 && b.TotalFloors <= 5),
                ["6-10 floors"] = await query.CountAsync(b => b.TotalFloors >= 6 && b.TotalFloors <= 10),
                ["11-20 floors"] = await query.CountAsync(b => b.TotalFloors >= 11 && b.TotalFloors <= 20),
                ["21+ floors"] = await query.CountAsync(b => b.TotalFloors >= 21)
            };

            var recentBuildings = await query
                .OrderByDescending(b => b.CreatedAt)
                .Take(5)
                .Include(b => b.Society)
                .ToListAsync();

            var largestBuildings = await query
                .OrderByDescending(b => b.TotalUnits)
                .Take(5)
                .Include(b => b.Society)
                .ToListAsync();

            var averageFloorsPerBuilding = totalBuildings > 0 ? (double)totalFloors / totalBuildings : 0;
            var averageUnitsPerBuilding = totalBuildings > 0 ? (double)totalUnits / totalBuildings : 0;

            return new BuildingStatsDto
            {
                TotalBuildings = totalBuildings,
                ActiveBuildings = activeBuildings,
                InactiveBuildings = inactiveBuildings,
                TotalWings = totalWings,
                TotalUnits = totalUnits,
                TotalFloors = totalFloors,
                BuildingsByType = buildingsByType,
                BuildingsByFloorsRange = buildingsByFloorsRange,
                RecentBuildings = recentBuildings.Select(MapToBuildingListDto).ToList(),
                LargestBuildings = largestBuildings.Select(MapToBuildingListDto).ToList(),
                AverageFloorsPerBuilding = Math.Round(averageFloorsPerBuilding, 2),
                AverageUnitsPerBuilding = Math.Round(averageUnitsPerBuilding, 2)
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting building statistics for society: {SocietyId}", societyId);
            return new BuildingStatsDto();
        }
    }

    public async Task<FloorPlanDto> GetFloorPlanAsync(Guid buildingId, Guid? wingId = null, Guid? societyScope = null)
    {
        try
        {
            var query = _context.Buildings
                .Include(b => b.Wings)
                .Include(b => b.Units)
                .AsQueryable();

            if (societyScope.HasValue)
            {
                query = query.Where(b => b.SocietyId == societyScope.Value);
            }

            var building = await query.FirstOrDefaultAsync(b => b.BuildingId == buildingId);

            if (building == null)
            {
                return new FloorPlanDto();
            }

            var floorPlan = new FloorPlanDto
            {
                BuildingId = buildingId,
                BuildingName = building.Name
            };

            if (wingId.HasValue)
            {
                var wing = building.Wings.FirstOrDefault(w => w.WingId == wingId.Value);
                if (wing != null)
                {
                    floorPlan.WingId = wingId.Value;
                    floorPlan.WingName = wing.Name;

                    var wingUnits = building.Units.Where(u => u.WingId == wingId.Value).ToList();
                    floorPlan.Floors = GenerateFloorDetails(wing, wingUnits);
                }
            }
            else
            {
                // Generate floor plan for entire building
                var allUnits = building.Units.ToList();
                var allFloors = new List<FloorDetailsDto>();

                for (int floor = 1; floor <= building.TotalFloors; floor++)
                {
                    var floorUnits = allUnits.Where(u => u.Floor == floor).ToList();
                    allFloors.Add(new FloorDetailsDto
                    {
                        FloorNumber = floor,
                        FloorName = GetFloorName(floor),
                        TotalUnits = floorUnits.Count,
                        Units = floorUnits.Select(u => new UnitSummaryDto
                        {
                            UnitId = u.UnitId,
                            UnitNumber = u.FlatNumber ?? "N/A",
                            UnitType = "Apartment", // Default since Unit entity doesn't have UnitType
                            IsOccupied = u.Owner != null,
                            OwnerName = u.Owner?.FullName
                        }).ToList()
                    });
                }

                floorPlan.Floors = allFloors;
            }

            return floorPlan;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting floor plan for building: {BuildingId}, wing: {WingId}", 
                buildingId, wingId);
            return new FloorPlanDto();
        }
    }

    // Utility methods
    public async Task<bool> BuildingExistsAsync(Guid buildingId, Guid? societyScope = null)
    {
        try
        {
            var query = _context.Buildings.AsQueryable();

            if (societyScope.HasValue)
            {
                query = query.Where(b => b.SocietyId == societyScope.Value);
            }

            return await query.AnyAsync(b => b.BuildingId == buildingId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking building existence: {BuildingId}", buildingId);
            return false;
        }
    }

    public async Task<bool> WingExistsAsync(Guid wingId, Guid? societyScope = null)
    {
        try
        {
            var query = _context.Wings.Include(w => w.Building).AsQueryable();

            if (societyScope.HasValue)
            {
                query = query.Where(w => w.Building.SocietyId == societyScope.Value);
            }

            return await query.AnyAsync(w => w.WingId == wingId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking wing existence: {WingId}", wingId);
            return false;
        }
    }

    public async Task<bool> BuildingNameExistsAsync(Guid societyId, string name, Guid? excludeBuildingId = null)
    {
        try
        {
            var query = _context.Buildings
                .Where(b => b.SocietyId == societyId && b.Name.ToLower() == name.ToLower());

            if (excludeBuildingId.HasValue)
            {
                query = query.Where(b => b.BuildingId != excludeBuildingId.Value);
            }

            return await query.AnyAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking building name existence: {BuildingName} in society: {SocietyId}", 
                name, societyId);
            return false;
        }
    }

    public async Task<bool> WingNameExistsAsync(Guid buildingId, string name, Guid? excludeWingId = null)
    {
        try
        {
            var query = _context.Wings
                .Where(w => w.BuildingId == buildingId && w.Name.ToLower() == name.ToLower());

            if (excludeWingId.HasValue)
            {
                query = query.Where(w => w.WingId != excludeWingId.Value);
            }

            return await query.AnyAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking wing name existence: {WingName} in building: {BuildingId}", 
                name, buildingId);
            return false;
        }
    }

    // Private helper methods
    private async Task<Building?> GetBuildingWithDetailsAsync(Guid buildingId)
    {
        return await _context.Buildings
            .Include(b => b.Society)
            .Include(b => b.Wings)
            .FirstOrDefaultAsync(b => b.BuildingId == buildingId);
    }

    private async Task<Wing?> GetWingWithDetailsAsync(Guid wingId)
    {
        return await _context.Wings
            .Include(w => w.Building)
                .ThenInclude(b => b.Society)
            .FirstOrDefaultAsync(w => w.WingId == wingId);
    }

    private static BuildingDto MapToBuildingDto(Building building)
    {
        return new BuildingDto
        {
            BuildingId = building.BuildingId,
            SocietyId = building.SocietyId,
            Name = building.Name,
            BuildingNumber = building.BuildingNumber,
            Description = building.Description,
            TotalFloors = building.TotalFloors,
            TotalWings = building.TotalWings,
            TotalUnits = building.TotalUnits,
            BuildingType = building.BuildingType,
            ConstructionYear = building.ConstructionYear,
            Address = building.Address,
            IsActive = building.IsActive,
            CreatedAt = building.CreatedAt,
            UpdatedAt = building.UpdatedAt,
            SocietyName = building.Society?.Name ?? string.Empty,
            TimeAgo = GetTimeAgoString(building.CreatedAt),
            Wings = building.Wings?.Select(MapToWingDto).ToList() ?? new List<WingDto>()
        };
    }

    private static WingDto MapToWingDto(Wing wing)
    {
        var floors = new List<FloorInfoDto>();
        for (int floor = wing.StartingFloor; floor <= wing.EndingFloor; floor++)
        {
            floors.Add(new FloorInfoDto
            {
                FloorNumber = floor,
                FloorName = GetFloorName(floor),
                UnitsOnFloor = wing.UnitsPerFloor,
                UnitNumbers = GenerateUnitNumbers(floor, wing.UnitsPerFloor, wing.WingCode)
            });
        }

        return new WingDto
        {
            WingId = wing.WingId,
            BuildingId = wing.BuildingId,
            Name = wing.Name,
            WingCode = wing.WingCode,
            Description = wing.Description,
            TotalFloors = wing.TotalFloors,
            UnitsPerFloor = wing.UnitsPerFloor,
            TotalUnits = wing.TotalUnits,
            StartingFloor = wing.StartingFloor,
            EndingFloor = wing.EndingFloor,
            WingType = wing.WingType,
            IsActive = wing.IsActive,
            CreatedAt = wing.CreatedAt,
            UpdatedAt = wing.UpdatedAt,
            BuildingName = wing.Building?.Name ?? string.Empty,
            TimeAgo = GetTimeAgoString(wing.CreatedAt),
            Floors = floors
        };
    }

    private static BuildingListDto MapToBuildingListDto(Building building)
    {
        return new BuildingListDto
        {
            BuildingId = building.BuildingId,
            SocietyId = building.SocietyId,
            Name = building.Name,
            BuildingNumber = building.BuildingNumber,
            BuildingType = building.BuildingType,
            TotalFloors = building.TotalFloors,
            TotalWings = building.TotalWings,
            TotalUnits = building.TotalUnits,
            IsActive = building.IsActive,
            CreatedAt = building.CreatedAt,
            SocietyName = building.Society?.Name ?? string.Empty,
            TimeAgo = GetTimeAgoString(building.CreatedAt)
        };
    }

    private static WingListDto MapToWingListDto(Wing wing)
    {
        return new WingListDto
        {
            WingId = wing.WingId,
            BuildingId = wing.BuildingId,
            Name = wing.Name,
            WingCode = wing.WingCode,
            TotalFloors = wing.TotalFloors,
            UnitsPerFloor = wing.UnitsPerFloor,
            TotalUnits = wing.TotalUnits,
            IsActive = wing.IsActive,
            CreatedAt = wing.CreatedAt,
            BuildingName = wing.Building?.Name ?? string.Empty,
            TimeAgo = GetTimeAgoString(wing.CreatedAt)
        };
    }

    private static List<FloorDetailsDto> GenerateFloorDetails(Wing wing, List<Unit> units)
    {
        var floors = new List<FloorDetailsDto>();
        
        for (int floor = wing.StartingFloor; floor <= wing.EndingFloor; floor++)
        {
            var floorUnits = units.Where(u => u.Floor == floor).ToList();
            floors.Add(new FloorDetailsDto
            {
                FloorNumber = floor,
                FloorName = GetFloorName(floor),
                TotalUnits = floorUnits.Count,
                Units = floorUnits.Select(u => new UnitSummaryDto
                {
                    UnitId = u.UnitId,
                    UnitNumber = u.FlatNumber ?? "N/A",
                    UnitType = "Apartment", // Default since Unit entity doesn't have UnitType
                    IsOccupied = u.Owner != null,
                    OwnerName = u.Owner?.FullName
                }).ToList()
            });
        }
        
        return floors;
    }

    private static string GetFloorName(int floorNumber)
    {
        return floorNumber switch
        {
            0 => "Ground Floor",
            1 => "1st Floor",
            2 => "2nd Floor",
            3 => "3rd Floor",
            _ => $"{floorNumber}th Floor"
        };
    }

    private static List<string> GenerateUnitNumbers(int floorNumber, int unitsPerFloor, string? wingCode)
    {
        var unitNumbers = new List<string>();
        var floorPrefix = floorNumber.ToString().PadLeft(2, '0');
        
        for (int unit = 1; unit <= unitsPerFloor; unit++)
        {
            var unitSuffix = unit.ToString().PadLeft(2, '0');
            var unitNumber = wingCode != null 
                ? $"{wingCode}-{floorPrefix}{unitSuffix}"
                : $"{floorPrefix}{unitSuffix}";
            unitNumbers.Add(unitNumber);
        }
        
        return unitNumbers;
    }

    private static string GetTimeAgoString(DateTime dateTime)
    {
        var timeSpan = DateTime.UtcNow - dateTime;

        if (timeSpan.TotalDays >= 365)
            return $"{(int)(timeSpan.TotalDays / 365)} year{((int)(timeSpan.TotalDays / 365) == 1 ? "" : "s")} ago";

        if (timeSpan.TotalDays >= 30)
            return $"{(int)(timeSpan.TotalDays / 30)} month{((int)(timeSpan.TotalDays / 30) == 1 ? "" : "s")} ago";

        if (timeSpan.TotalDays >= 1)
            return $"{(int)timeSpan.TotalDays} day{((int)timeSpan.TotalDays == 1 ? "" : "s")} ago";

        if (timeSpan.TotalHours >= 1)
            return $"{(int)timeSpan.TotalHours} hour{((int)timeSpan.TotalHours == 1 ? "" : "s")} ago";

        if (timeSpan.TotalMinutes >= 1)
            return $"{(int)timeSpan.TotalMinutes} minute{((int)timeSpan.TotalMinutes == 1 ? "" : "s")} ago";

        return "Just now";
    }
}