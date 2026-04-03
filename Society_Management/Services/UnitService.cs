using Microsoft.EntityFrameworkCore;
using Society_Management.Data;
using Society_Management.Models.Entities;
using Society_Management.Models.DTOs.Unit;

namespace Society_Management.Services;

public interface IUnitService
{
    // Unit CRUD operations
    Task<UnitResponseDto> CreateUnitAsync(Guid societyId, CreateUnitDto createDto);
    Task<UnitResponseDto> GetUnitAsync(Guid unitId, Guid? societyScope = null);
    Task<UnitResponseDto> UpdateUnitAsync(Guid unitId, UpdateUnitDto updateDto, Guid? societyScope = null);
    Task<UnitResponseDto> DeleteUnitAsync(Guid unitId, Guid? societyScope = null);
    Task<UnitResponseDto> GetUnitsAsync(Guid? societyId, UnitSearchDto searchDto, Guid? societyScope = null);
    
    // Bulk operations
    Task<UnitResponseDto> CreateBulkUnitsAsync(Guid societyId, BulkUnitCreateDto bulkDto);
    
    // Owner assignment operations
    Task<UnitResponseDto> AssignOwnerAsync(Guid unitId, AssignOwnerDto assignDto, Guid? societyScope = null);
    Task<UnitResponseDto> RemoveOwnerAsync(Guid unitId, Guid? societyScope = null);
    Task<UnitResponseDto> TransferUnitAsync(Guid unitId, UnitTransferDto transferDto, Guid? societyScope = null);
    
    // Occupancy management
    Task<UnitResponseDto> ChangeOccupancyAsync(Guid unitId, ChangeOccupancyDto occupancyDto, Guid? societyScope = null);
    
    // Utility methods
    Task<UnitStatsDto> GetUnitStatsAsync(Guid? societyId = null, Guid? buildingId = null, Guid? wingId = null, Guid? societyScope = null);
    Task<UnitOccupancyHistoryDto> GetUnitOccupancyHistoryAsync(Guid unitId, Guid? societyScope = null);
    Task<bool> UnitExistsAsync(Guid unitId, Guid? societyScope = null);
    Task<bool> UnitNumberExistsAsync(Guid societyId, string unitNumber, Guid? excludeUnitId = null);
    Task<List<UnitListDto>> GetAvailableUnitsAsync(Guid societyId, Guid? buildingId = null, Guid? wingId = null);
    Task<List<UnitListDto>> GetUserUnitsAsync(Guid userId, Guid? societyScope = null);

    // Unit member management
    Task<UnitMemberResponseDto> AddUnitMemberAsync(Guid unitId, AddUnitMemberDto memberDto, Guid? societyScope = null, Guid? currentUserId = null);
    Task<UnitMemberResponseDto> GetUnitMemberAsync(Guid unitId, Guid memberId, Guid? societyScope = null);
    Task<UnitMemberResponseDto> UpdateUnitMemberAsync(Guid unitId, Guid memberId, UpdateUnitMemberDto updateDto, Guid? societyScope = null, Guid? currentUserId = null);
    Task<UnitMemberResponseDto> RemoveUnitMemberAsync(Guid unitId, Guid memberId, Guid? societyScope = null);
    Task<UnitMemberResponseDto> GetUnitMembersAsync(Guid unitId, UnitMemberSearchDto searchDto, Guid? societyScope = null);
    Task<UnitMemberResponseDto> BulkAddUnitMembersAsync(Guid unitId, BulkAddUnitMembersDto bulkDto, Guid? societyScope = null, Guid? currentUserId = null);
    Task<UnitMemberStatsDto> GetUnitMemberStatsAsync(Guid unitId, Guid? societyScope = null);
    Task<List<RelationshipTypeDto>> GetAvailableRelationshipTypesAsync();
    Task<List<UnitMemberHistoryDto>> GetUserUnitHistoryAsync(Guid userId, Guid? societyScope = null);

    // Occupancy tracking and history
    Task<OccupancyChangeResponseDto> PostOccupancyChangeAsync(Guid unitId, OccupancyChangeDto changeDto, Guid? societyScope = null, Guid? currentUserId = null);
    Task<OccupancyHistoryResponseDto> GetOccupancyHistoryAsync(Guid? societyId, OccupancyHistorySearchDto searchDto, Guid? societyScope = null);
    Task<OccupancyStatsDto> GetOccupancyStatsAsync(Guid? societyId = null, Guid? buildingId = null, Guid? wingId = null, Guid? societyScope = null);
    Task<List<OccupancyStatusDto>> GetAvailableOccupancyStatusesAsync();
    Task<OccupancyChangeValidationDto> ValidateOccupancyChangeAsync(Guid unitId, OccupancyChangeDto changeDto, Guid? societyScope = null);

    // Additional methods for bill history access
    Task<Unit?> GetUnitByIdAsync(Guid unitId);
    Task<bool> HasUserAccessToUnitAsync(Guid unitId, Guid userId);
}

public class UnitService : IUnitService
{
    private readonly SocietyManagementDbContext _context;
    private readonly ILogger<UnitService> _logger;

    public UnitService(SocietyManagementDbContext context, ILogger<UnitService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<UnitResponseDto> CreateUnitAsync(Guid societyId, CreateUnitDto createDto)
    {
        try
        {
            // Verify society exists
            var society = await _context.Societies.FirstOrDefaultAsync(s => s.SocietyId == societyId);
            if (society == null)
            {
                return new UnitResponseDto
                {
                    Success = false,
                    Message = "Society not found"
                };
            }

            // Check if unit number already exists in the society
            var numberExists = await UnitNumberExistsAsync(societyId, createDto.UnitNumber);
            if (numberExists)
            {
                return new UnitResponseDto
                {
                    Success = false,
                    Message = "A unit with this number already exists in the society"
                };
            }

            // Validate building/wing if provided
            if (createDto.BuildingId.HasValue)
            {
                var building = await _context.Buildings
                    .FirstOrDefaultAsync(b => b.BuildingId == createDto.BuildingId.Value && b.SocietyId == societyId);
                if (building == null)
                {
                    return new UnitResponseDto
                    {
                        Success = false,
                        Message = "Building not found in the specified society"
                    };
                }
            }

            if (createDto.WingId.HasValue)
            {
                var wing = await _context.Wings
                    .Include(w => w.Building)
                    .FirstOrDefaultAsync(w => w.WingId == createDto.WingId.Value);
                if (wing == null || wing.Building.SocietyId != societyId)
                {
                    return new UnitResponseDto
                    {
                        Success = false,
                        Message = "Wing not found in the specified society"
                    };
                }
            }

            // Validate primary owner if provided
            if (createDto.PrimaryOwnerId.HasValue)
            {
                var owner = await _context.Users
                    .FirstOrDefaultAsync(u => u.UserId == createDto.PrimaryOwnerId.Value && u.SocietyId == societyId);
                if (owner == null)
                {
                    return new UnitResponseDto
                    {
                        Success = false,
                        Message = "Primary owner not found in the specified society"
                    };
                }
            }

            // Validate tenant if provided
            if (createDto.CurrentTenantId.HasValue)
            {
                var tenant = await _context.Users
                    .FirstOrDefaultAsync(u => u.UserId == createDto.CurrentTenantId.Value);
                if (tenant == null)
                {
                    return new UnitResponseDto
                    {
                        Success = false,
                        Message = "Current tenant not found"
                    };
                }
            }

            var unit = new Unit
            {
                UnitId = Guid.NewGuid(),
                SocietyId = societyId,
                BuildingId = createDto.BuildingId,
                WingId = createDto.WingId,
                UnitNumber = createDto.UnitNumber.Trim(),
                Floor = createDto.Floor,
                UnitType = createDto.UnitType?.Trim(),
                CarpetArea = createDto.CarpetArea,
                BuiltUpArea = createDto.BuiltUpArea,
                OccupancyStatus = createDto.OccupancyStatus?.Trim() ?? "Vacant",
                PrimaryOwnerId = createDto.PrimaryOwnerId,
                CurrentTenantId = createDto.CurrentTenantId,
                OccupiedSince = createDto.OccupiedSince,
                MonthlyRent = createDto.MonthlyRent,
                Bedrooms = createDto.Bedrooms,
                Bathrooms = createDto.Bathrooms,
                HasBalcony = createDto.HasBalcony,
                HasParking = createDto.HasParking,
                Description = createDto.Description?.Trim(),
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            _context.Units.Add(unit);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Unit created successfully: {UnitNumber} in society: {SocietyId}", 
                unit.UnitNumber, societyId);

            var createdUnit = await GetUnitWithDetailsAsync(unit.UnitId);
            var unitDto = MapToUnitDto(createdUnit!);

            return new UnitResponseDto
            {
                Success = true,
                Message = "Unit created successfully",
                Unit = unitDto
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating unit: {UnitNumber} in society: {SocietyId}", 
                createDto.UnitNumber, societyId);
            return new UnitResponseDto
            {
                Success = false,
                Message = "An error occurred while creating the unit"
            };
        }
    }

    public async Task<UnitResponseDto> GetUnitAsync(Guid unitId, Guid? societyScope = null)
    {
        try
        {
            var query = _context.Units
                .Include(u => u.Society)
                .Include(u => u.Building)
                .Include(u => u.Wing)
                .Include(u => u.PrimaryOwner)
                .Include(u => u.CurrentTenant)
                .Include(u => u.Users)
                .AsQueryable();

            if (societyScope.HasValue)
            {
                query = query.Where(u => u.SocietyId == societyScope.Value);
            }

            var unit = await query.FirstOrDefaultAsync(u => u.UnitId == unitId);

            if (unit == null)
            {
                return new UnitResponseDto
                {
                    Success = false,
                    Message = "Unit not found"
                };
            }

            var unitDto = MapToUnitDto(unit);

            return new UnitResponseDto
            {
                Success = true,
                Message = "Unit retrieved successfully",
                Unit = unitDto
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting unit: {UnitId}", unitId);
            return new UnitResponseDto
            {
                Success = false,
                Message = "An error occurred while retrieving the unit"
            };
        }
    }

    public async Task<UnitResponseDto> UpdateUnitAsync(Guid unitId, UpdateUnitDto updateDto, Guid? societyScope = null)
    {
        try
        {
            var query = _context.Units.AsQueryable();

            if (societyScope.HasValue)
            {
                query = query.Where(u => u.SocietyId == societyScope.Value);
            }

            var unit = await query.FirstOrDefaultAsync(u => u.UnitId == unitId);

            if (unit == null)
            {
                return new UnitResponseDto
                {
                    Success = false,
                    Message = "Unit not found"
                };
            }

            // Check unit number uniqueness if being updated
            if (!string.IsNullOrEmpty(updateDto.UnitNumber) && 
                updateDto.UnitNumber.Trim() != unit.UnitNumber)
            {
                var numberExists = await UnitNumberExistsAsync(unit.SocietyId, updateDto.UnitNumber, unitId);
                if (numberExists)
                {
                    return new UnitResponseDto
                    {
                        Success = false,
                        Message = "A unit with this number already exists in the society"
                    };
                }
            }

            // Validate primary owner if provided
            if (updateDto.PrimaryOwnerId.HasValue)
            {
                var owner = await _context.Users
                    .FirstOrDefaultAsync(u => u.UserId == updateDto.PrimaryOwnerId.Value && u.SocietyId == unit.SocietyId);
                if (owner == null)
                {
                    return new UnitResponseDto
                    {
                        Success = false,
                        Message = "Primary owner not found in the unit's society"
                    };
                }
            }

            // Update properties
            if (!string.IsNullOrEmpty(updateDto.UnitNumber))
                unit.UnitNumber = updateDto.UnitNumber.Trim();
            
            if (updateDto.Floor.HasValue)
                unit.Floor = updateDto.Floor.Value;
            
            if (updateDto.UnitType != null)
                unit.UnitType = updateDto.UnitType.Trim();
            
            if (updateDto.CarpetArea.HasValue)
                unit.CarpetArea = updateDto.CarpetArea.Value;
            
            if (updateDto.BuiltUpArea.HasValue)
                unit.BuiltUpArea = updateDto.BuiltUpArea.Value;
            
            if (!string.IsNullOrEmpty(updateDto.OccupancyStatus))
                unit.OccupancyStatus = updateDto.OccupancyStatus.Trim();
            
            if (updateDto.PrimaryOwnerId.HasValue)
                unit.PrimaryOwnerId = updateDto.PrimaryOwnerId.Value;
            
            if (updateDto.CurrentTenantId.HasValue)
                unit.CurrentTenantId = updateDto.CurrentTenantId.Value;
            
            if (updateDto.OccupiedSince.HasValue)
                unit.OccupiedSince = updateDto.OccupiedSince.Value;
            
            if (updateDto.MonthlyRent.HasValue)
                unit.MonthlyRent = updateDto.MonthlyRent.Value;
            
            if (updateDto.Bedrooms.HasValue)
                unit.Bedrooms = updateDto.Bedrooms.Value;
            
            if (updateDto.Bathrooms.HasValue)
                unit.Bathrooms = updateDto.Bathrooms.Value;
            
            if (updateDto.HasBalcony.HasValue)
                unit.HasBalcony = updateDto.HasBalcony.Value;
            
            if (updateDto.HasParking.HasValue)
                unit.HasParking = updateDto.HasParking.Value;
            
            if (updateDto.Description != null)
                unit.Description = updateDto.Description.Trim();
            
            if (updateDto.IsActive.HasValue)
                unit.IsActive = updateDto.IsActive.Value;

            unit.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            _logger.LogInformation("Unit updated successfully: {UnitId}", unitId);

            var updatedUnit = await GetUnitWithDetailsAsync(unitId);
            var unitDto = MapToUnitDto(updatedUnit!);

            return new UnitResponseDto
            {
                Success = true,
                Message = "Unit updated successfully",
                Unit = unitDto
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating unit: {UnitId}", unitId);
            return new UnitResponseDto
            {
                Success = false,
                Message = "An error occurred while updating the unit"
            };
        }
    }

    public async Task<UnitResponseDto> DeleteUnitAsync(Guid unitId, Guid? societyScope = null)
    {
        try
        {
            var query = _context.Units
                .Include(u => u.Users)
                .Include(u => u.Bills)
                .Include(u => u.Visitors)
                .AsQueryable();

            if (societyScope.HasValue)
            {
                query = query.Where(u => u.SocietyId == societyScope.Value);
            }

            var unit = await query.FirstOrDefaultAsync(u => u.UnitId == unitId);

            if (unit == null)
            {
                return new UnitResponseDto
                {
                    Success = false,
                    Message = "Unit not found"
                };
            }

            // Check if unit has associated data
            var hasUsers = unit.Users.Any();
            var hasBills = unit.Bills.Any();
            var hasVisitors = unit.Visitors.Any();

            if (hasUsers || hasBills || hasVisitors)
            {
                return new UnitResponseDto
                {
                    Success = false,
                    Message = "Cannot delete unit. It has associated users, bills, or visitors. Please deactivate instead."
                };
            }

            _context.Units.Remove(unit);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Unit deleted successfully: {UnitId}", unitId);

            return new UnitResponseDto
            {
                Success = true,
                Message = "Unit deleted successfully"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting unit: {UnitId}", unitId);
            return new UnitResponseDto
            {
                Success = false,
                Message = "An error occurred while deleting the unit"
            };
        }
    }

    public async Task<UnitResponseDto> GetUnitsAsync(Guid? societyId, UnitSearchDto searchDto, Guid? societyScope = null)
    {
        try
        {
            // Validate page size
            if (searchDto.PageSize > 100) searchDto.PageSize = 100;
            if (searchDto.PageSize < 1) searchDto.PageSize = 20;
            if (searchDto.Page < 1) searchDto.Page = 1;

            var query = _context.Units
                .Include(u => u.Society)
                .Include(u => u.Building)
                .Include(u => u.Wing)
                .Include(u => u.PrimaryOwner)
                .Include(u => u.CurrentTenant)
                .Include(u => u.Users)
                .AsQueryable();

            // Apply society scope
            if (societyScope.HasValue)
            {
                query = query.Where(u => u.SocietyId == societyScope.Value);
            }
            else if (societyId.HasValue)
            {
                query = query.Where(u => u.SocietyId == societyId.Value);
            }

            // Apply filters
            if (!string.IsNullOrEmpty(searchDto.UnitNumber))
            {
                query = query.Where(u => u.UnitNumber.Contains(searchDto.UnitNumber));
            }

            if (searchDto.Floor.HasValue)
            {
                query = query.Where(u => u.Floor == searchDto.Floor.Value);
            }

            if (!string.IsNullOrEmpty(searchDto.UnitType))
            {
                query = query.Where(u => u.UnitType != null && u.UnitType.Contains(searchDto.UnitType));
            }

            if (!string.IsNullOrEmpty(searchDto.OccupancyStatus))
            {
                query = query.Where(u => u.OccupancyStatus.Contains(searchDto.OccupancyStatus));
            }

            if (searchDto.BuildingId.HasValue)
            {
                query = query.Where(u => u.BuildingId == searchDto.BuildingId.Value);
            }

            if (searchDto.WingId.HasValue)
            {
                query = query.Where(u => u.WingId == searchDto.WingId.Value);
            }

            if (searchDto.PrimaryOwnerId.HasValue)
            {
                query = query.Where(u => u.PrimaryOwnerId == searchDto.PrimaryOwnerId.Value);
            }

            if (searchDto.IsActive.HasValue)
            {
                query = query.Where(u => u.IsActive == searchDto.IsActive.Value);
            }

            if (searchDto.HasParking.HasValue)
            {
                query = query.Where(u => u.HasParking == searchDto.HasParking.Value);
            }

            if (searchDto.HasBalcony.HasValue)
            {
                query = query.Where(u => u.HasBalcony == searchDto.HasBalcony.Value);
            }

            if (searchDto.MinBedrooms.HasValue)
            {
                query = query.Where(u => u.Bedrooms >= searchDto.MinBedrooms.Value);
            }

            if (searchDto.MaxBedrooms.HasValue)
            {
                query = query.Where(u => u.Bedrooms <= searchDto.MaxBedrooms.Value);
            }

            if (searchDto.MinCarpetArea.HasValue)
            {
                query = query.Where(u => u.CarpetArea >= searchDto.MinCarpetArea.Value);
            }

            if (searchDto.MaxCarpetArea.HasValue)
            {
                query = query.Where(u => u.CarpetArea <= searchDto.MaxCarpetArea.Value);
            }

            if (searchDto.MinRent.HasValue)
            {
                query = query.Where(u => u.MonthlyRent >= searchDto.MinRent.Value);
            }

            if (searchDto.MaxRent.HasValue)
            {
                query = query.Where(u => u.MonthlyRent <= searchDto.MaxRent.Value);
            }

            if (searchDto.OccupiedAfter.HasValue)
            {
                query = query.Where(u => u.OccupiedSince >= searchDto.OccupiedAfter.Value);
            }

            if (searchDto.OccupiedBefore.HasValue)
            {
                query = query.Where(u => u.OccupiedSince <= searchDto.OccupiedBefore.Value);
            }

            if (searchDto.CreatedAfter.HasValue)
            {
                query = query.Where(u => u.CreatedAt >= searchDto.CreatedAfter.Value);
            }

            if (searchDto.CreatedBefore.HasValue)
            {
                query = query.Where(u => u.CreatedAt <= searchDto.CreatedBefore.Value);
            }

            // Get total count
            var totalRecords = await query.CountAsync();
            var totalPages = (int)Math.Ceiling((double)totalRecords / searchDto.PageSize);

            // Apply sorting
            query = searchDto.SortBy.ToLower() switch
            {
                "unitnumber" => searchDto.SortDescending 
                    ? query.OrderByDescending(u => u.UnitNumber)
                    : query.OrderBy(u => u.UnitNumber),
                "floor" => searchDto.SortDescending 
                    ? query.OrderByDescending(u => u.Floor)
                    : query.OrderBy(u => u.Floor),
                "unittype" => searchDto.SortDescending 
                    ? query.OrderByDescending(u => u.UnitType)
                    : query.OrderBy(u => u.UnitType),
                "occupancystatus" => searchDto.SortDescending 
                    ? query.OrderByDescending(u => u.OccupancyStatus)
                    : query.OrderBy(u => u.OccupancyStatus),
                "carpetarea" => searchDto.SortDescending 
                    ? query.OrderByDescending(u => u.CarpetArea)
                    : query.OrderBy(u => u.CarpetArea),
                "monthlyrent" => searchDto.SortDescending 
                    ? query.OrderByDescending(u => u.MonthlyRent)
                    : query.OrderBy(u => u.MonthlyRent),
                _ => searchDto.SortDescending 
                    ? query.OrderByDescending(u => u.CreatedAt)
                    : query.OrderBy(u => u.CreatedAt)
            };

            // Apply pagination
            var units = await query
                .Skip((searchDto.Page - 1) * searchDto.PageSize)
                .Take(searchDto.PageSize)
                .ToListAsync();

            var unitDtos = units.Select(MapToUnitListDto).ToList();

            return new UnitResponseDto
            {
                Success = true,
                Message = $"Retrieved {unitDtos.Count} units",
                Units = unitDtos,
                Page = searchDto.Page,
                PageSize = searchDto.PageSize,
                TotalRecords = totalRecords,
                TotalPages = totalPages
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting units for society: {SocietyId}", societyId);
            return new UnitResponseDto
            {
                Success = false,
                Message = "An error occurred while retrieving units"
            };
        }
    }

    public async Task<UnitResponseDto> CreateBulkUnitsAsync(Guid societyId, BulkUnitCreateDto bulkDto)
    {
        try
        {
            // Verify society exists
            var society = await _context.Societies.FirstOrDefaultAsync(s => s.SocietyId == societyId);
            if (society == null)
            {
                return new UnitResponseDto
                {
                    Success = false,
                    Message = "Society not found"
                };
            }

            var units = new List<Unit>();
            var conflictingNumbers = new List<string>();

            for (int floor = bulkDto.StartFloor; floor <= bulkDto.EndFloor; floor++)
            {
                for (int unitNum = 1; unitNum <= bulkDto.UnitsPerFloor; unitNum++)
                {
                    var unitNumber = $"{bulkDto.UnitNumberPrefix}{floor:00}{unitNum:00}";
                    
                    // Check if unit number exists
                    var exists = await UnitNumberExistsAsync(societyId, unitNumber);
                    if (exists)
                    {
                        conflictingNumbers.Add(unitNumber);
                        continue;
                    }

                    var unit = new Unit
                    {
                        UnitId = Guid.NewGuid(),
                        SocietyId = societyId,
                        BuildingId = bulkDto.BuildingId,
                        WingId = bulkDto.WingId,
                        UnitNumber = unitNumber,
                        Floor = floor,
                        UnitType = bulkDto.UnitType?.Trim(),
                        CarpetArea = bulkDto.CarpetArea,
                        BuiltUpArea = bulkDto.BuiltUpArea,
                        OccupancyStatus = "Vacant",
                        Bedrooms = bulkDto.Bedrooms,
                        Bathrooms = bulkDto.Bathrooms,
                        HasBalcony = bulkDto.HasBalcony,
                        HasParking = bulkDto.HasParking,
                        Description = bulkDto.Description?.Trim(),
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow
                    };

                    units.Add(unit);
                }
            }

            if (conflictingNumbers.Any())
            {
                return new UnitResponseDto
                {
                    Success = false,
                    Message = $"The following unit numbers already exist: {string.Join(", ", conflictingNumbers)}"
                };
            }

            if (!units.Any())
            {
                return new UnitResponseDto
                {
                    Success = false,
                    Message = "No units to create"
                };
            }

            _context.Units.AddRange(units);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Created {Count} units in bulk for society: {SocietyId}", units.Count, societyId);

            var unitDtos = units.Select(u => MapToUnitListDto(u)).ToList();

            return new UnitResponseDto
            {
                Success = true,
                Message = $"Successfully created {units.Count} units",
                Units = unitDtos
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating bulk units for society: {SocietyId}", societyId);
            return new UnitResponseDto
            {
                Success = false,
                Message = "An error occurred while creating units"
            };
        }
    }

    public async Task<UnitResponseDto> AssignOwnerAsync(Guid unitId, AssignOwnerDto assignDto, Guid? societyScope = null)
    {
        try
        {
            var query = _context.Units.AsQueryable();

            if (societyScope.HasValue)
            {
                query = query.Where(u => u.SocietyId == societyScope.Value);
            }

            var unit = await query.FirstOrDefaultAsync(u => u.UnitId == unitId);

            if (unit == null)
            {
                return new UnitResponseDto
                {
                    Success = false,
                    Message = "Unit not found"
                };
            }

            // Validate user exists in same society
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.UserId == assignDto.UserId && u.SocietyId == unit.SocietyId);
            if (user == null)
            {
                return new UnitResponseDto
                {
                    Success = false,
                    Message = "User not found in the unit's society"
                };
            }

            if (assignDto.IsPrimaryOwner)
            {
                unit.PrimaryOwnerId = assignDto.UserId;
                unit.OccupancyStatus = "Occupied";
                unit.OccupiedSince = assignDto.AssignmentDate ?? DateTime.UtcNow;
            }

            unit.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            _logger.LogInformation("Owner assigned to unit: {UnitId}, User: {UserId}", unitId, assignDto.UserId);

            var updatedUnit = await GetUnitWithDetailsAsync(unitId);
            var unitDto = MapToUnitDto(updatedUnit!);

            return new UnitResponseDto
            {
                Success = true,
                Message = "Owner assigned successfully",
                Unit = unitDto
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error assigning owner to unit: {UnitId}", unitId);
            return new UnitResponseDto
            {
                Success = false,
                Message = "An error occurred while assigning owner"
            };
        }
    }

    public async Task<UnitResponseDto> RemoveOwnerAsync(Guid unitId, Guid? societyScope = null)
    {
        try
        {
            var query = _context.Units.AsQueryable();

            if (societyScope.HasValue)
            {
                query = query.Where(u => u.SocietyId == societyScope.Value);
            }

            var unit = await query.FirstOrDefaultAsync(u => u.UnitId == unitId);

            if (unit == null)
            {
                return new UnitResponseDto
                {
                    Success = false,
                    Message = "Unit not found"
                };
            }

            unit.PrimaryOwnerId = null;
            unit.CurrentTenantId = null;
            unit.OccupancyStatus = "Vacant";
            unit.OccupiedSince = null;
            unit.MonthlyRent = null;
            unit.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            _logger.LogInformation("Owner removed from unit: {UnitId}", unitId);

            var updatedUnit = await GetUnitWithDetailsAsync(unitId);
            var unitDto = MapToUnitDto(updatedUnit!);

            return new UnitResponseDto
            {
                Success = true,
                Message = "Owner removed successfully",
                Unit = unitDto
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error removing owner from unit: {UnitId}", unitId);
            return new UnitResponseDto
            {
                Success = false,
                Message = "An error occurred while removing owner"
            };
        }
    }

    public async Task<UnitResponseDto> TransferUnitAsync(Guid unitId, UnitTransferDto transferDto, Guid? societyScope = null)
    {
        try
        {
            var query = _context.Units.AsQueryable();

            if (societyScope.HasValue)
            {
                query = query.Where(u => u.SocietyId == societyScope.Value);
            }

            var unit = await query.FirstOrDefaultAsync(u => u.UnitId == unitId);

            if (unit == null)
            {
                return new UnitResponseDto
                {
                    Success = false,
                    Message = "Unit not found"
                };
            }

            // Validate new owner exists in same society
            var newOwner = await _context.Users
                .FirstOrDefaultAsync(u => u.UserId == transferDto.NewOwnerId && u.SocietyId == unit.SocietyId);
            if (newOwner == null)
            {
                return new UnitResponseDto
                {
                    Success = false,
                    Message = "New owner not found in the unit's society"
                };
            }

            unit.PrimaryOwnerId = transferDto.NewOwnerId;
            if (transferDto.ClearCurrentTenant)
            {
                unit.CurrentTenantId = null;
                unit.MonthlyRent = null;
            }
            unit.OccupiedSince = transferDto.TransferDate ?? DateTime.UtcNow;
            unit.OccupancyStatus = "Occupied";
            unit.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            _logger.LogInformation("Unit transferred: {UnitId} to new owner: {NewOwnerId}", unitId, transferDto.NewOwnerId);

            var updatedUnit = await GetUnitWithDetailsAsync(unitId);
            var unitDto = MapToUnitDto(updatedUnit!);

            return new UnitResponseDto
            {
                Success = true,
                Message = "Unit transferred successfully",
                Unit = unitDto
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error transferring unit: {UnitId}", unitId);
            return new UnitResponseDto
            {
                Success = false,
                Message = "An error occurred while transferring unit"
            };
        }
    }

    public async Task<UnitResponseDto> ChangeOccupancyAsync(Guid unitId, ChangeOccupancyDto occupancyDto, Guid? societyScope = null)
    {
        try
        {
            var query = _context.Units.AsQueryable();

            if (societyScope.HasValue)
            {
                query = query.Where(u => u.SocietyId == societyScope.Value);
            }

            var unit = await query.FirstOrDefaultAsync(u => u.UnitId == unitId);

            if (unit == null)
            {
                return new UnitResponseDto
                {
                    Success = false,
                    Message = "Unit not found"
                };
            }

            // Validate tenant if provided
            if (occupancyDto.CurrentTenantId.HasValue)
            {
                var tenant = await _context.Users
                    .FirstOrDefaultAsync(u => u.UserId == occupancyDto.CurrentTenantId.Value);
                if (tenant == null)
                {
                    return new UnitResponseDto
                    {
                        Success = false,
                        Message = "Tenant not found"
                    };
                }
            }

            unit.OccupancyStatus = occupancyDto.OccupancyStatus.Trim();
            unit.CurrentTenantId = occupancyDto.CurrentTenantId;
            unit.OccupiedSince = occupancyDto.OccupiedSince ?? DateTime.UtcNow;
            unit.MonthlyRent = occupancyDto.MonthlyRent;
            unit.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            _logger.LogInformation("Unit occupancy changed: {UnitId} to {Status}", unitId, occupancyDto.OccupancyStatus);

            var updatedUnit = await GetUnitWithDetailsAsync(unitId);
            var unitDto = MapToUnitDto(updatedUnit!);

            return new UnitResponseDto
            {
                Success = true,
                Message = "Unit occupancy changed successfully",
                Unit = unitDto
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error changing unit occupancy: {UnitId}", unitId);
            return new UnitResponseDto
            {
                Success = false,
                Message = "An error occurred while changing unit occupancy"
            };
        }
    }

    public async Task<UnitStatsDto> GetUnitStatsAsync(Guid? societyId = null, Guid? buildingId = null, Guid? wingId = null, Guid? societyScope = null)
    {
        try
        {
            var query = _context.Units.AsQueryable();

            // Apply scopes
            if (societyScope.HasValue)
            {
                query = query.Where(u => u.SocietyId == societyScope.Value);
            }
            else if (societyId.HasValue)
            {
                query = query.Where(u => u.SocietyId == societyId.Value);
            }

            if (buildingId.HasValue)
            {
                query = query.Where(u => u.BuildingId == buildingId.Value);
            }

            if (wingId.HasValue)
            {
                query = query.Where(u => u.WingId == wingId.Value);
            }

            var totalUnits = await query.CountAsync();
            var occupiedUnits = await query.CountAsync(u => u.OccupancyStatus == "Occupied");
            var vacantUnits = await query.CountAsync(u => u.OccupancyStatus == "Vacant");
            var underMaintenanceUnits = await query.CountAsync(u => u.OccupancyStatus == "UnderMaintenance");
            var activeUnits = await query.CountAsync(u => u.IsActive);
            var inactiveUnits = totalUnits - activeUnits;

            var unitsByType = await query
                .Where(u => !string.IsNullOrEmpty(u.UnitType))
                .GroupBy(u => u.UnitType)
                .Select(g => new { Type = g.Key!, Count = g.Count() })
                .ToDictionaryAsync(x => x.Type, x => x.Count);

            var unitsByOccupancyStatus = await query
                .GroupBy(u => u.OccupancyStatus)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Status, x => x.Count);

            var unitsByFloor = await query
                .GroupBy(u => u.Floor)
                .Select(g => new { Floor = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Floor, x => x.Count);

            var unitsByBuilding = await query
                .Include(u => u.Building)
                .Where(u => u.Building != null)
                .GroupBy(u => u.Building!.Name)
                .Select(g => new { Building = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Building, x => x.Count);

            var unitsByWing = await query
                .Include(u => u.Wing)
                .Where(u => u.Wing != null)
                .GroupBy(u => u.Wing!.Name)
                .Select(g => new { Wing = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Wing, x => x.Count);

            var avgCarpetArea = await query
                .Where(u => u.CarpetArea.HasValue)
                .AverageAsync(u => u.CarpetArea);

            var avgBuiltUpArea = await query
                .Where(u => u.BuiltUpArea.HasValue)
                .AverageAsync(u => u.BuiltUpArea);

            var avgMonthlyRent = await query
                .Where(u => u.MonthlyRent.HasValue)
                .AverageAsync(u => u.MonthlyRent);

            var totalResidents = await query
                .Include(u => u.Users)
                .SumAsync(u => u.Users.Count);

            var occupancyRate = totalUnits > 0 ? (double)occupiedUnits / totalUnits * 100 : 0;

            var recentUnits = await query
                .Include(u => u.Society)
                .Include(u => u.Building)
                .Include(u => u.Wing)
                .Include(u => u.PrimaryOwner)
                .Include(u => u.Users)
                .OrderByDescending(u => u.CreatedAt)
                .Take(5)
                .ToListAsync();

            var largestUnits = await query
                .Include(u => u.Society)
                .Include(u => u.Building)
                .Include(u => u.Wing)
                .Include(u => u.PrimaryOwner)
                .Include(u => u.Users)
                .Where(u => u.CarpetArea.HasValue)
                .OrderByDescending(u => u.CarpetArea)
                .Take(5)
                .ToListAsync();

            var highestRentUnits = await query
                .Include(u => u.Society)
                .Include(u => u.Building)
                .Include(u => u.Wing)
                .Include(u => u.PrimaryOwner)
                .Include(u => u.Users)
                .Where(u => u.MonthlyRent.HasValue)
                .OrderByDescending(u => u.MonthlyRent)
                .Take(5)
                .ToListAsync();

            return new UnitStatsDto
            {
                TotalUnits = totalUnits,
                OccupiedUnits = occupiedUnits,
                VacantUnits = vacantUnits,
                UnderMaintenanceUnits = underMaintenanceUnits,
                ActiveUnits = activeUnits,
                InactiveUnits = inactiveUnits,
                UnitsByType = unitsByType,
                UnitsByOccupancyStatus = unitsByOccupancyStatus,
                UnitsByFloor = unitsByFloor,
                UnitsByBuilding = unitsByBuilding,
                UnitsByWing = unitsByWing,
                AverageCarpetArea = avgCarpetArea,
                AverageBuiltUpArea = avgBuiltUpArea,
                AverageMonthlyRent = avgMonthlyRent,
                TotalResidents = totalResidents,
                OccupancyRate = Math.Round(occupancyRate, 2),
                RecentUnits = recentUnits.Select(MapToUnitListDto).ToList(),
                LargestUnits = largestUnits.Select(MapToUnitListDto).ToList(),
                HighestRentUnits = highestRentUnits.Select(MapToUnitListDto).ToList()
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting unit statistics");
            return new UnitStatsDto();
        }
    }

    public async Task<UnitOccupancyHistoryDto> GetUnitOccupancyHistoryAsync(Guid unitId, Guid? societyScope = null)
    {
        try
        {
            var query = _context.Units
                .Include(u => u.PrimaryOwner)
                .Include(u => u.CurrentTenant)
                .AsQueryable();

            if (societyScope.HasValue)
            {
                query = query.Where(u => u.SocietyId == societyScope.Value);
            }

            var unit = await query.FirstOrDefaultAsync(u => u.UnitId == unitId);

            if (unit == null)
            {
                return new UnitOccupancyHistoryDto();
            }

            // For now, return current occupancy. In a real system, you'd have an occupancy history table
            var history = new List<OccupancyPeriodDto>();

            if (unit.PrimaryOwnerId.HasValue && unit.OccupiedSince.HasValue)
            {
                var monthsDuration = (int)(DateTime.UtcNow - unit.OccupiedSince.Value).TotalDays / 30;
                history.Add(new OccupancyPeriodDto
                {
                    OccupantId = unit.PrimaryOwnerId.Value,
                    OccupantName = unit.PrimaryOwner?.FullName,
                    OccupancyType = "Owner",
                    StartDate = unit.OccupiedSince.Value,
                    EndDate = null,
                    MonthlyRent = null,
                    Status = "Active",
                    DurationInMonths = monthsDuration
                });
            }

            if (unit.CurrentTenantId.HasValue && unit.CurrentTenantId != unit.PrimaryOwnerId)
            {
                var monthsDuration = unit.OccupiedSince.HasValue 
                    ? (int)(DateTime.UtcNow - unit.OccupiedSince.Value).TotalDays / 30 : 0;
                history.Add(new OccupancyPeriodDto
                {
                    OccupantId = unit.CurrentTenantId.Value,
                    OccupantName = unit.CurrentTenant?.FullName,
                    OccupancyType = "Tenant",
                    StartDate = unit.OccupiedSince ?? DateTime.UtcNow,
                    EndDate = null,
                    MonthlyRent = unit.MonthlyRent,
                    Status = "Active",
                    DurationInMonths = monthsDuration
                });
            }

            return new UnitOccupancyHistoryDto
            {
                UnitId = unitId,
                UnitNumber = unit.UnitNumber,
                OccupancyHistory = history
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting unit occupancy history: {UnitId}", unitId);
            return new UnitOccupancyHistoryDto();
        }
    }

    public async Task<bool> UnitExistsAsync(Guid unitId, Guid? societyScope = null)
    {
        try
        {
            var query = _context.Units.AsQueryable();

            if (societyScope.HasValue)
            {
                query = query.Where(u => u.SocietyId == societyScope.Value);
            }

            return await query.AnyAsync(u => u.UnitId == unitId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking unit existence: {UnitId}", unitId);
            return false;
        }
    }

    public async Task<bool> UnitNumberExistsAsync(Guid societyId, string unitNumber, Guid? excludeUnitId = null)
    {
        try
        {
            var query = _context.Units
                .Where(u => u.SocietyId == societyId && u.UnitNumber.ToLower() == unitNumber.ToLower());

            if (excludeUnitId.HasValue)
            {
                query = query.Where(u => u.UnitId != excludeUnitId.Value);
            }

            return await query.AnyAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking unit number existence: {UnitNumber} in society: {SocietyId}", 
                unitNumber, societyId);
            return false;
        }
    }

    public async Task<List<UnitListDto>> GetAvailableUnitsAsync(Guid societyId, Guid? buildingId = null, Guid? wingId = null)
    {
        try
        {
            var query = _context.Units
                .Include(u => u.Building)
                .Include(u => u.Wing)
                .Where(u => u.SocietyId == societyId && u.IsActive && u.OccupancyStatus == "Vacant");

            if (buildingId.HasValue)
            {
                query = query.Where(u => u.BuildingId == buildingId.Value);
            }

            if (wingId.HasValue)
            {
                query = query.Where(u => u.WingId == wingId.Value);
            }

            var units = await query
                .OrderBy(u => u.UnitNumber)
                .ToListAsync();

            return units.Select(MapToUnitListDto).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting available units for society: {SocietyId}", societyId);
            return new List<UnitListDto>();
        }
    }

    public async Task<List<UnitListDto>> GetUserUnitsAsync(Guid userId, Guid? societyScope = null)
    {
        try
        {
            var query = _context.Units
                .Include(u => u.Building)
                .Include(u => u.Wing)
                .Where(u => u.PrimaryOwnerId == userId || u.CurrentTenantId == userId || u.Users.Any(us => us.UserId == userId));

            if (societyScope.HasValue)
            {
                query = query.Where(u => u.SocietyId == societyScope.Value);
            }

            var units = await query
                .OrderBy(u => u.UnitNumber)
                .ToListAsync();

            return units.Select(MapToUnitListDto).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting user units: {UserId}", userId);
            return new List<UnitListDto>();
        }
    }

    // Private helper methods
    private async Task<Unit?> GetUnitWithDetailsAsync(Guid unitId)
    {
        return await _context.Units
            .Include(u => u.Society)
            .Include(u => u.Building)
            .Include(u => u.Wing)
            .Include(u => u.PrimaryOwner)
            .Include(u => u.CurrentTenant)
            .Include(u => u.Users)
            .FirstOrDefaultAsync(u => u.UnitId == unitId);
    }

    private static UnitDto MapToUnitDto(Unit unit)
    {
        int? occupancyDuration = null;
        if (unit.OccupiedSince.HasValue)
        {
            occupancyDuration = (int)(DateTime.UtcNow - unit.OccupiedSince.Value).TotalDays / 30;
        }

        return new UnitDto
        {
            UnitId = unit.UnitId,
            SocietyId = unit.SocietyId,
            BuildingId = unit.BuildingId,
            WingId = unit.WingId,
            UnitNumber = unit.UnitNumber,
            Floor = unit.Floor,
            UnitType = unit.UnitType,
            CarpetArea = unit.CarpetArea,
            BuiltUpArea = unit.BuiltUpArea,
            OccupancyStatus = unit.OccupancyStatus,
            PrimaryOwnerId = unit.PrimaryOwnerId,
            CurrentTenantId = unit.CurrentTenantId,
            OccupiedSince = unit.OccupiedSince,
            MonthlyRent = unit.MonthlyRent,
            Bedrooms = unit.Bedrooms,
            Bathrooms = unit.Bathrooms,
            HasBalcony = unit.HasBalcony,
            HasParking = unit.HasParking,
            Description = unit.Description,
            IsActive = unit.IsActive,
            CreatedAt = unit.CreatedAt,
            UpdatedAt = unit.UpdatedAt,
            SocietyName = unit.Society?.Name ?? string.Empty,
            BuildingName = unit.Building?.Name,
            WingName = unit.Wing?.Name,
            PrimaryOwnerName = unit.PrimaryOwner?.FullName,
            CurrentTenantName = unit.CurrentTenant?.FullName,
            FormattedAddress = FormatUnitAddress(unit),
            TimeAgo = GetTimeAgoString(unit.CreatedAt),
            FloorName = GetFloorName(unit.Floor),
            OccupancyDuration = occupancyDuration,
            Residents = unit.Users.Select(u => new UserSummaryDto
            {
                UserId = u.UserId,
                FullName = u.FullName,
                Mobile = u.Mobile,
                Email = u.Email,
                RelationshipType = u.UserId == unit.PrimaryOwnerId ? "Owner" :
                                u.UserId == unit.CurrentTenantId ? "Tenant" : "Family Member",
                IsPrimary = u.UserId == unit.PrimaryOwnerId,
                MovedInDate = unit.OccupiedSince
            }).ToList()
        };
    }

    private static UnitListDto MapToUnitListDto(Unit unit)
    {
        return new UnitListDto
        {
            UnitId = unit.UnitId,
            SocietyId = unit.SocietyId,
            UnitNumber = unit.UnitNumber,
            Floor = unit.Floor,
            UnitType = unit.UnitType,
            OccupancyStatus = unit.OccupancyStatus,
            BuildingName = unit.Building?.Name,
            WingName = unit.Wing?.Name,
            PrimaryOwnerName = unit.PrimaryOwner?.FullName,
            CurrentTenantName = unit.CurrentTenant?.FullName,
            IsActive = unit.IsActive,
            CreatedAt = unit.CreatedAt,
            FormattedAddress = FormatUnitAddress(unit),
            TimeAgo = GetTimeAgoString(unit.CreatedAt),
            FloorName = GetFloorName(unit.Floor),
            ResidentCount = unit.Users?.Count ?? 0
        };
    }

    private static string FormatUnitAddress(Unit unit)
    {
        var parts = new List<string>();

        if (!string.IsNullOrEmpty(unit.UnitNumber))
            parts.Add($"Unit {unit.UnitNumber}");

        if (unit.Wing != null)
            parts.Add(unit.Wing.Name);

        if (unit.Building != null)
            parts.Add(unit.Building.Name);

        parts.Add(GetFloorName(unit.Floor));

        return string.Join(", ", parts);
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

    #region Unit Member Management

    public async Task<UnitMemberResponseDto> AddUnitMemberAsync(Guid unitId, AddUnitMemberDto memberDto, Guid? societyScope = null, Guid? currentUserId = null)
    {
        try
        {
            // Verify unit exists and user has access
            var unit = await _context.Units
                .Include(u => u.UnitMembers)
                .FirstOrDefaultAsync(u => u.UnitId == unitId && (!societyScope.HasValue || u.SocietyId == societyScope));

            if (unit == null)
            {
                return new UnitMemberResponseDto
                {
                    Success = false,
                    Message = "Unit not found or access denied"
                };
            }

            // Verify user exists and is in the same society
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.UserId == memberDto.UserId && u.SocietyId == unit.SocietyId);

            if (user == null)
            {
                return new UnitMemberResponseDto
                {
                    Success = false,
                    Message = "User not found in this society"
                };
            }

            // Check if user is already a member of this unit
            var existingMember = await _context.UnitMembers
                .FirstOrDefaultAsync(um => um.UnitId == unitId && um.UserId == memberDto.UserId && um.IsActive);

            if (existingMember != null)
            {
                return new UnitMemberResponseDto
                {
                    Success = false,
                    Message = "User is already a member of this unit"
                };
            }

            // If this is marked as primary, ensure no other primary member exists
            if (memberDto.IsPrimary)
            {
                var existingPrimary = await _context.UnitMembers
                    .AnyAsync(um => um.UnitId == unitId && um.IsPrimary && um.IsActive);

                if (existingPrimary)
                {
                    return new UnitMemberResponseDto
                    {
                        Success = false,
                        Message = "A primary member already exists for this unit"
                    };
                }
            }

            var unitMember = new UnitMember
            {
                UnitMemberId = Guid.NewGuid(),
                UnitId = unitId,
                UserId = memberDto.UserId,
                RelationshipType = memberDto.RelationshipType,
                IsPrimary = memberDto.IsPrimary,
                MoveInDate = memberDto.MoveInDate ?? DateTime.UtcNow,
                Notes = memberDto.Notes,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = currentUserId
            };

            _context.UnitMembers.Add(unitMember);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Unit member added: {UserId} to unit: {UnitId} as {RelationshipType}", 
                memberDto.UserId, unitId, memberDto.RelationshipType);

            // Retrieve the created member with user details
            var createdMember = await _context.UnitMembers
                .Include(um => um.User)
                .FirstAsync(um => um.UnitMemberId == unitMember.UnitMemberId);

            return new UnitMemberResponseDto
            {
                Success = true,
                Message = "Unit member added successfully",
                Member = MapToUnitMemberDto(createdMember)
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error adding unit member: {UserId} to unit: {UnitId}", memberDto.UserId, unitId);
            return new UnitMemberResponseDto
            {
                Success = false,
                Message = "An error occurred while adding unit member"
            };
        }
    }

    public async Task<UnitMemberResponseDto> GetUnitMemberAsync(Guid unitId, Guid memberId, Guid? societyScope = null)
    {
        try
        {
            var unitMember = await _context.UnitMembers
                .Include(um => um.User)
                .Include(um => um.Unit)
                .FirstOrDefaultAsync(um => um.UnitMemberId == memberId && um.UnitId == unitId && 
                    (!societyScope.HasValue || um.Unit.SocietyId == societyScope));

            if (unitMember == null)
            {
                return new UnitMemberResponseDto
                {
                    Success = false,
                    Message = "Unit member not found"
                };
            }

            return new UnitMemberResponseDto
            {
                Success = true,
                Message = "Unit member retrieved successfully",
                Member = MapToUnitMemberDto(unitMember)
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting unit member: {MemberId} for unit: {UnitId}", memberId, unitId);
            return new UnitMemberResponseDto
            {
                Success = false,
                Message = "An error occurred while retrieving unit member"
            };
        }
    }

    public async Task<UnitMemberResponseDto> UpdateUnitMemberAsync(Guid unitId, Guid memberId, UpdateUnitMemberDto updateDto, Guid? societyScope = null, Guid? currentUserId = null)
    {
        try
        {
            var unitMember = await _context.UnitMembers
                .Include(um => um.User)
                .Include(um => um.Unit)
                .FirstOrDefaultAsync(um => um.UnitMemberId == memberId && um.UnitId == unitId && 
                    (!societyScope.HasValue || um.Unit.SocietyId == societyScope));

            if (unitMember == null)
            {
                return new UnitMemberResponseDto
                {
                    Success = false,
                    Message = "Unit member not found"
                };
            }

            // If setting as primary, ensure no other primary exists
            if (updateDto.IsPrimary == true && !unitMember.IsPrimary)
            {
                var existingPrimary = await _context.UnitMembers
                    .AnyAsync(um => um.UnitId == unitId && um.IsPrimary && um.IsActive && um.UnitMemberId != memberId);

                if (existingPrimary)
                {
                    return new UnitMemberResponseDto
                    {
                        Success = false,
                        Message = "Another primary member already exists for this unit"
                    };
                }
            }

            // Update fields
            if (!string.IsNullOrEmpty(updateDto.RelationshipType))
                unitMember.RelationshipType = updateDto.RelationshipType;

            if (updateDto.IsPrimary.HasValue)
                unitMember.IsPrimary = updateDto.IsPrimary.Value;

            if (updateDto.MoveInDate.HasValue)
                unitMember.MoveInDate = updateDto.MoveInDate.Value;

            if (updateDto.MoveOutDate.HasValue)
                unitMember.MoveOutDate = updateDto.MoveOutDate.Value;

            if (updateDto.IsActive.HasValue)
                unitMember.IsActive = updateDto.IsActive.Value;

            if (updateDto.Notes != null)
                unitMember.Notes = updateDto.Notes;

            unitMember.UpdatedAt = DateTime.UtcNow;
            unitMember.UpdatedBy = currentUserId;

            await _context.SaveChangesAsync();

            _logger.LogInformation("Unit member updated: {MemberId} for unit: {UnitId}", memberId, unitId);

            return new UnitMemberResponseDto
            {
                Success = true,
                Message = "Unit member updated successfully",
                Member = MapToUnitMemberDto(unitMember)
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating unit member: {MemberId} for unit: {UnitId}", memberId, unitId);
            return new UnitMemberResponseDto
            {
                Success = false,
                Message = "An error occurred while updating unit member"
            };
        }
    }

    public async Task<UnitMemberResponseDto> RemoveUnitMemberAsync(Guid unitId, Guid memberId, Guid? societyScope = null)
    {
        try
        {
            var unitMember = await _context.UnitMembers
                .Include(um => um.Unit)
                .FirstOrDefaultAsync(um => um.UnitMemberId == memberId && um.UnitId == unitId && 
                    (!societyScope.HasValue || um.Unit.SocietyId == societyScope));

            if (unitMember == null)
            {
                return new UnitMemberResponseDto
                {
                    Success = false,
                    Message = "Unit member not found"
                };
            }

            // Soft delete by setting IsActive to false and MoveOutDate
            unitMember.IsActive = false;
            unitMember.MoveOutDate = DateTime.UtcNow;
            unitMember.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            _logger.LogInformation("Unit member removed: {MemberId} from unit: {UnitId}", memberId, unitId);

            return new UnitMemberResponseDto
            {
                Success = true,
                Message = "Unit member removed successfully"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error removing unit member: {MemberId} from unit: {UnitId}", memberId, unitId);
            return new UnitMemberResponseDto
            {
                Success = false,
                Message = "An error occurred while removing unit member"
            };
        }
    }

    public async Task<UnitMemberResponseDto> GetUnitMembersAsync(Guid unitId, UnitMemberSearchDto searchDto, Guid? societyScope = null)
    {
        try
        {
            // Verify unit exists and user has access
            var unitExists = await _context.Units
                .AnyAsync(u => u.UnitId == unitId && (!societyScope.HasValue || u.SocietyId == societyScope));

            if (!unitExists)
            {
                return new UnitMemberResponseDto
                {
                    Success = false,
                    Message = "Unit not found or access denied"
                };
            }

            // Validate page size
            if (searchDto.PageSize > 100) searchDto.PageSize = 100;
            if (searchDto.PageSize < 1) searchDto.PageSize = 20;
            if (searchDto.Page < 1) searchDto.Page = 1;

            var query = _context.UnitMembers
                .Include(um => um.User)
                .Where(um => um.UnitId == unitId)
                .AsQueryable();

            // Apply filters
            if (searchDto.UserId.HasValue)
                query = query.Where(um => um.UserId == searchDto.UserId.Value);

            if (!string.IsNullOrEmpty(searchDto.RelationshipType))
                query = query.Where(um => um.RelationshipType == searchDto.RelationshipType);

            if (searchDto.IsPrimary.HasValue)
                query = query.Where(um => um.IsPrimary == searchDto.IsPrimary.Value);

            if (!searchDto.IncludeInactive)
                query = query.Where(um => um.IsActive);
            else if (searchDto.IsActive.HasValue)
                query = query.Where(um => um.IsActive == searchDto.IsActive.Value);

            if (searchDto.MoveInAfter.HasValue)
                query = query.Where(um => um.MoveInDate >= searchDto.MoveInAfter.Value);

            if (searchDto.MoveInBefore.HasValue)
                query = query.Where(um => um.MoveInDate <= searchDto.MoveInBefore.Value);

            if (searchDto.MoveOutAfter.HasValue)
                query = query.Where(um => um.MoveOutDate >= searchDto.MoveOutAfter.Value);

            if (searchDto.MoveOutBefore.HasValue)
                query = query.Where(um => um.MoveOutDate <= searchDto.MoveOutBefore.Value);

            // Get total count
            var totalRecords = await query.CountAsync();
            var totalPages = (int)Math.Ceiling((double)totalRecords / searchDto.PageSize);

            // Apply pagination and ordering
            var unitMembers = await query
                .OrderByDescending(um => um.CreatedAt)
                .Skip((searchDto.Page - 1) * searchDto.PageSize)
                .Take(searchDto.PageSize)
                .ToListAsync();

            var memberDtos = unitMembers.Select(MapToUnitMemberDto).ToList();

            return new UnitMemberResponseDto
            {
                Success = true,
                Message = $"Retrieved {memberDtos.Count} unit members",
                Members = memberDtos,
                Page = searchDto.Page,
                PageSize = searchDto.PageSize,
                TotalRecords = totalRecords,
                TotalPages = totalPages
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting unit members for unit: {UnitId}", unitId);
            return new UnitMemberResponseDto
            {
                Success = false,
                Message = "An error occurred while retrieving unit members"
            };
        }
    }

    public async Task<UnitMemberResponseDto> BulkAddUnitMembersAsync(Guid unitId, BulkAddUnitMembersDto bulkDto, Guid? societyScope = null, Guid? currentUserId = null)
    {
        try
        {
            var unit = await _context.Units
                .FirstOrDefaultAsync(u => u.UnitId == unitId && (!societyScope.HasValue || u.SocietyId == societyScope));

            if (unit == null)
            {
                return new UnitMemberResponseDto
                {
                    Success = false,
                    Message = "Unit not found or access denied"
                };
            }

            var addedMembers = new List<UnitMember>();
            var errors = new List<string>();

            foreach (var memberDto in bulkDto.Members)
            {
                try
                {
                    // Verify user exists
                    var user = await _context.Users
                        .FirstOrDefaultAsync(u => u.UserId == memberDto.UserId && u.SocietyId == unit.SocietyId);

                    if (user == null)
                    {
                        errors.Add($"User {memberDto.UserId} not found in this society");
                        continue;
                    }

                    // Check if already exists
                    var existingMember = await _context.UnitMembers
                        .FirstOrDefaultAsync(um => um.UnitId == unitId && um.UserId == memberDto.UserId && um.IsActive);

                    if (existingMember != null && !bulkDto.OverwriteExisting)
                    {
                        errors.Add($"User {user.FullName} is already a member of this unit");
                        continue;
                    }

                    if (existingMember != null && bulkDto.OverwriteExisting)
                    {
                        // Update existing member
                        existingMember.RelationshipType = memberDto.RelationshipType;
                        existingMember.IsPrimary = memberDto.IsPrimary;
                        existingMember.MoveInDate = memberDto.MoveInDate ?? existingMember.MoveInDate;
                        existingMember.Notes = memberDto.Notes ?? existingMember.Notes;
                        existingMember.UpdatedAt = DateTime.UtcNow;
                        existingMember.UpdatedBy = currentUserId;
                        addedMembers.Add(existingMember);
                    }
                    else
                    {
                        // Add new member
                        var unitMember = new UnitMember
                        {
                            UnitMemberId = Guid.NewGuid(),
                            UnitId = unitId,
                            UserId = memberDto.UserId,
                            RelationshipType = memberDto.RelationshipType,
                            IsPrimary = memberDto.IsPrimary,
                            MoveInDate = memberDto.MoveInDate ?? DateTime.UtcNow,
                            Notes = memberDto.Notes,
                            CreatedAt = DateTime.UtcNow,
                            CreatedBy = currentUserId
                        };

                        _context.UnitMembers.Add(unitMember);
                        addedMembers.Add(unitMember);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error adding member {UserId} in bulk operation", memberDto.UserId);
                    errors.Add($"Failed to add member {memberDto.UserId}: {ex.Message}");
                }
            }

            await _context.SaveChangesAsync();

            var message = $"Successfully processed {addedMembers.Count} members";
            if (errors.Any())
            {
                message += $". {errors.Count} errors occurred: {string.Join("; ", errors.Take(3))}";
                if (errors.Count > 3) message += "...";
            }

            return new UnitMemberResponseDto
            {
                Success = addedMembers.Any(),
                Message = message
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in bulk add unit members for unit: {UnitId}", unitId);
            return new UnitMemberResponseDto
            {
                Success = false,
                Message = "An error occurred during bulk member addition"
            };
        }
    }

    public async Task<UnitMemberStatsDto> GetUnitMemberStatsAsync(Guid unitId, Guid? societyScope = null)
    {
        try
        {
            var query = _context.UnitMembers
                .Include(um => um.User)
                .Include(um => um.Unit)
                .Where(um => um.UnitId == unitId && (!societyScope.HasValue || um.Unit.SocietyId == societyScope));

            var totalMembers = await query.CountAsync();
            var activeMembers = await query.CountAsync(um => um.IsActive);
            var inactiveMembers = totalMembers - activeMembers;
            var primaryMembers = await query.CountAsync(um => um.IsPrimary && um.IsActive);

            var relationshipBreakdown = await query
                .Where(um => um.IsActive)
                .GroupBy(um => um.RelationshipType)
                .Select(g => new { RelationshipType = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.RelationshipType, x => x.Count);

            var activeMembers_list = await query.Where(um => um.IsActive).ToListAsync();

            var averageResidency = activeMembers_list.Any() 
                ? (int)activeMembers_list.Average(um => (DateTime.UtcNow - um.MoveInDate).TotalDays / 30)
                : 0;

            var oldestMoveIn = await query.Where(um => um.IsActive)
                .OrderBy(um => um.MoveInDate)
                .Select(um => um.MoveInDate)
                .FirstOrDefaultAsync();

            var mostRecentMoveIn = await query.Where(um => um.IsActive)
                .OrderByDescending(um => um.MoveInDate)
                .Select(um => um.MoveInDate)
                .FirstOrDefaultAsync();

            var thisMonth = DateTime.UtcNow.Date.AddDays(-DateTime.UtcNow.Day + 1);
            var movedInThisMonth = await query.CountAsync(um => um.MoveInDate >= thisMonth);
            var movedOutThisMonth = await query.CountAsync(um => um.MoveOutDate.HasValue && um.MoveOutDate >= thisMonth);

            var recentMembers = await query
                .Where(um => um.IsActive)
                .OrderByDescending(um => um.CreatedAt)
                .Take(5)
                .ToListAsync();

            return new UnitMemberStatsDto
            {
                TotalMembers = totalMembers,
                ActiveMembers = activeMembers,
                InactiveMembers = inactiveMembers,
                PrimaryMembers = primaryMembers,
                MembersByRelationshipType = relationshipBreakdown,
                AverageResidencyDurationMonths = averageResidency,
                OldestMoveInDate = oldestMoveIn == default ? null : oldestMoveIn,
                MostRecentMoveInDate = mostRecentMoveIn == default ? null : mostRecentMoveIn,
                MembersMovedInThisMonth = movedInThisMonth,
                MembersMovedOutThisMonth = movedOutThisMonth,
                RecentMembers = recentMembers.Select(MapToUnitMemberDto).ToList()
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting unit member statistics for unit: {UnitId}", unitId);
            return new UnitMemberStatsDto();
        }
    }

    public async Task<List<RelationshipTypeDto>> GetAvailableRelationshipTypesAsync()
    {
        return new List<RelationshipTypeDto>
        {
            new RelationshipTypeDto { Type = "Owner", Description = "Primary or secondary owner of the unit", IsPrimaryEligible = true },
            new RelationshipTypeDto { Type = "Tenant", Description = "Renter of the unit", IsPrimaryEligible = true },
            new RelationshipTypeDto { Type = "Spouse", Description = "Spouse of the owner/tenant", IsPrimaryEligible = false },
            new RelationshipTypeDto { Type = "Child", Description = "Son or daughter", IsPrimaryEligible = false },
            new RelationshipTypeDto { Type = "Parent", Description = "Father or mother", IsPrimaryEligible = false },
            new RelationshipTypeDto { Type = "Sibling", Description = "Brother or sister", IsPrimaryEligible = false },
            new RelationshipTypeDto { Type = "Relative", Description = "Other family member", IsPrimaryEligible = false },
            new RelationshipTypeDto { Type = "Guest", Description = "Temporary resident", IsPrimaryEligible = false },
            new RelationshipTypeDto { Type = "Caretaker", Description = "Live-in caretaker", IsPrimaryEligible = false }
        };
    }

    public async Task<List<UnitMemberHistoryDto>> GetUserUnitHistoryAsync(Guid userId, Guid? societyScope = null)
    {
        try
        {
            var query = _context.UnitMembers
                .Include(um => um.Unit)
                .Where(um => um.UserId == userId);

            if (societyScope.HasValue)
                query = query.Where(um => um.Unit.SocietyId == societyScope.Value);

            var memberships = await query
                .OrderByDescending(um => um.MoveInDate)
                .ToListAsync();

            return memberships.Select(um => new UnitMemberHistoryDto
            {
                UnitMemberId = um.UnitMemberId,
                UnitId = um.UnitId,
                UnitNumber = um.Unit.UnitNumber,
                UserFullName = um.User?.FullName ?? "Unknown",
                RelationshipType = um.RelationshipType,
                MoveInDate = um.MoveInDate,
                MoveOutDate = um.MoveOutDate,
                IsActive = um.IsActive,
                ResidencyDurationMonths = (int)(((um.MoveOutDate ?? DateTime.UtcNow) - um.MoveInDate).TotalDays / 30),
                Status = um.IsActive ? "Current" : "Moved Out"
            }).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting unit history for user: {UserId}", userId);
            return new List<UnitMemberHistoryDto>();
        }
    }

    private static UnitMemberDto MapToUnitMemberDto(UnitMember unitMember)
    {
        int? residencyDuration = null;
        if (unitMember.IsActive)
        {
            residencyDuration = (int)(DateTime.UtcNow - unitMember.MoveInDate).TotalDays / 30;
        }
        else if (unitMember.MoveOutDate.HasValue)
        {
            residencyDuration = (int)(unitMember.MoveOutDate.Value - unitMember.MoveInDate).TotalDays / 30;
        }

        return new UnitMemberDto
        {
            UnitMemberId = unitMember.UnitMemberId,
            UnitId = unitMember.UnitId,
            UserId = unitMember.UserId,
            UserFullName = unitMember.User?.FullName ?? "Unknown",
            UserMobile = unitMember.User?.Mobile,
            UserEmail = unitMember.User?.Email,
            UserProfilePhotoUrl = unitMember.User?.ProfilePhotoUrl,
            RelationshipType = unitMember.RelationshipType,
            IsPrimary = unitMember.IsPrimary,
            MoveInDate = unitMember.MoveInDate,
            MoveOutDate = unitMember.MoveOutDate,
            IsActive = unitMember.IsActive,
            Notes = unitMember.Notes,
            CreatedAt = unitMember.CreatedAt,
            UpdatedAt = unitMember.UpdatedAt,
            TimeAgo = GetTimeAgoString(unitMember.CreatedAt),
            ResidencyDuration = residencyDuration
        };
    }

    #endregion

    #region Occupancy Tracking and History

    public async Task<OccupancyChangeResponseDto> PostOccupancyChangeAsync(Guid unitId, OccupancyChangeDto changeDto, Guid? societyScope = null, Guid? currentUserId = null)
    {
        try
        {
            // Get the current unit with all related data
            var unit = await _context.Units
                .Include(u => u.PrimaryOwner)
                .Include(u => u.CurrentTenant)
                .FirstOrDefaultAsync(u => u.UnitId == unitId && (!societyScope.HasValue || u.SocietyId == societyScope));

            if (unit == null)
            {
                return new OccupancyChangeResponseDto
                {
                    Success = false,
                    Message = "Unit not found or access denied"
                };
            }

            // Validate the occupancy change
            var validation = await ValidateOccupancyChangeAsync(unitId, changeDto, societyScope);
            if (!validation.IsValid)
            {
                return new OccupancyChangeResponseDto
                {
                    Success = false,
                    Message = string.Join("; ", validation.ValidationErrors)
                };
            }

            // Store previous values for history
            var previousOccupancyStatus = unit.OccupancyStatus;
            var previousOwnerId = unit.PrimaryOwnerId;
            var previousTenantId = unit.CurrentTenantId;
            var previousOccupiedSince = unit.OccupiedSince;
            var previousMonthlyRent = unit.MonthlyRent;

            // Determine change type
            var changeType = DetermineChangeType(changeDto, unit);

            // Update unit with new values
            unit.OccupancyStatus = changeDto.OccupancyStatus;
            unit.OccupiedSince = changeDto.OccupiedSince ?? DateTime.UtcNow;
            unit.MonthlyRent = changeDto.MonthlyRent;
            unit.UpdatedAt = DateTime.UtcNow;

            // Update owner/tenant based on occupancy status
            switch (changeDto.OccupancyStatus.ToUpper())
            {
                case "OWNEROCCUPIED":
                    if (changeDto.NewOwnerId.HasValue)
                        unit.PrimaryOwnerId = changeDto.NewOwnerId;
                    unit.CurrentTenantId = null;
                    break;
                case "TENANTOCCUPIED":
                    if (changeDto.NewTenantId.HasValue)
                        unit.CurrentTenantId = changeDto.NewTenantId;
                    break;
                case "VACANT":
                    unit.CurrentTenantId = null;
                    unit.MonthlyRent = null;
                    unit.OccupiedSince = null;
                    break;
                case "UNDERMAINTENANCE":
                    unit.CurrentTenantId = null;
                    break;
            }

            // Create occupancy history entry
            var historyEntry = new UnitOccupancyHistory
            {
                OccupancyHistoryId = Guid.NewGuid(),
                UnitId = unitId,
                PreviousOwnerId = previousOwnerId,
                NewOwnerId = unit.PrimaryOwnerId,
                PreviousTenantId = previousTenantId,
                NewTenantId = unit.CurrentTenantId,
                PreviousOccupancyStatus = previousOccupancyStatus,
                NewOccupancyStatus = changeDto.OccupancyStatus,
                ChangeType = changeType,
                PreviousOccupiedSince = previousOccupiedSince,
                NewOccupiedSince = unit.OccupiedSince,
                PreviousMonthlyRent = previousMonthlyRent,
                NewMonthlyRent = unit.MonthlyRent,
                ChangeReason = changeDto.ChangeReason,
                Notes = changeDto.Notes,
                ChangeDate = changeDto.OccupiedSince ?? DateTime.UtcNow,
                ChangedBy = currentUserId
            };

            _context.UnitOccupancyHistories.Add(historyEntry);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Occupancy change posted for unit: {UnitId} from {PreviousStatus} to {NewStatus} by user: {UserId}", 
                unitId, previousOccupancyStatus, changeDto.OccupancyStatus, currentUserId);

            // Load the history entry with navigation properties for response
            var savedHistoryEntry = await _context.UnitOccupancyHistories
                .Include(h => h.PreviousOwner)
                .Include(h => h.NewOwner)
                .Include(h => h.PreviousTenant)
                .Include(h => h.NewTenant)
                .Include(h => h.ChangedByUser)
                .Include(h => h.Unit)
                .FirstAsync(h => h.OccupancyHistoryId == historyEntry.OccupancyHistoryId);

            return new OccupancyChangeResponseDto
            {
                Success = true,
                Message = $"Occupancy status changed from {previousOccupancyStatus} to {changeDto.OccupancyStatus}",
                Unit = MapToUnitDto(unit),
                HistoryEntry = MapToOccupancyHistoryDto(savedHistoryEntry)
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error posting occupancy change for unit: {UnitId}", unitId);
            return new OccupancyChangeResponseDto
            {
                Success = false,
                Message = "An error occurred while updating occupancy status"
            };
        }
    }

    public async Task<OccupancyHistoryResponseDto> GetOccupancyHistoryAsync(Guid? societyId, OccupancyHistorySearchDto searchDto, Guid? societyScope = null)
    {
        try
        {
            // Validate page size
            if (searchDto.PageSize > 100) searchDto.PageSize = 100;
            if (searchDto.PageSize < 1) searchDto.PageSize = 20;
            if (searchDto.Page < 1) searchDto.Page = 1;

            var query = _context.UnitOccupancyHistories
                .Include(h => h.Unit)
                .Include(h => h.PreviousOwner)
                .Include(h => h.NewOwner)
                .Include(h => h.PreviousTenant)
                .Include(h => h.NewTenant)
                .Include(h => h.ChangedByUser)
                .AsQueryable();

            // Apply society scope
            if (societyId.HasValue)
                query = query.Where(h => h.Unit.SocietyId == societyId.Value);

            if (societyScope.HasValue)
                query = query.Where(h => h.Unit.SocietyId == societyScope.Value);

            // Apply filters
            if (searchDto.UnitId.HasValue)
                query = query.Where(h => h.UnitId == searchDto.UnitId.Value);

            if (searchDto.UserId.HasValue)
                query = query.Where(h => h.PreviousOwnerId == searchDto.UserId.Value || 
                                       h.NewOwnerId == searchDto.UserId.Value ||
                                       h.PreviousTenantId == searchDto.UserId.Value ||
                                       h.NewTenantId == searchDto.UserId.Value);

            if (!string.IsNullOrEmpty(searchDto.OccupancyStatus))
                query = query.Where(h => h.NewOccupancyStatus == searchDto.OccupancyStatus);

            if (!string.IsNullOrEmpty(searchDto.ChangeType))
                query = query.Where(h => h.ChangeType == searchDto.ChangeType);

            if (searchDto.FromDate.HasValue)
                query = query.Where(h => h.ChangeDate >= searchDto.FromDate.Value);

            if (searchDto.ToDate.HasValue)
                query = query.Where(h => h.ChangeDate <= searchDto.ToDate.Value);

            if (searchDto.ChangedBy.HasValue)
                query = query.Where(h => h.ChangedBy == searchDto.ChangedBy.Value);

            // Apply sorting
            query = searchDto.SortBy?.ToLower() switch
            {
                "changedate" => searchDto.SortDescending ? query.OrderByDescending(h => h.ChangeDate) : query.OrderBy(h => h.ChangeDate),
                "changetype" => searchDto.SortDescending ? query.OrderByDescending(h => h.ChangeType) : query.OrderBy(h => h.ChangeType),
                "occupancystatus" => searchDto.SortDescending ? query.OrderByDescending(h => h.NewOccupancyStatus) : query.OrderBy(h => h.NewOccupancyStatus),
                "unit" => searchDto.SortDescending ? query.OrderByDescending(h => h.Unit.UnitNumber) : query.OrderBy(h => h.Unit.UnitNumber),
                _ => searchDto.SortDescending ? query.OrderByDescending(h => h.ChangeDate) : query.OrderBy(h => h.ChangeDate)
            };

            // Get total count
            var totalRecords = await query.CountAsync();
            var totalPages = (int)Math.Ceiling((double)totalRecords / searchDto.PageSize);

            // Apply pagination
            var history = await query
                .Skip((searchDto.Page - 1) * searchDto.PageSize)
                .Take(searchDto.PageSize)
                .ToListAsync();

            var historyDtos = history.Select(MapToOccupancyHistoryDto).ToList();

            return new OccupancyHistoryResponseDto
            {
                Success = true,
                Message = $"Retrieved {historyDtos.Count} occupancy history records",
                History = historyDtos,
                Page = searchDto.Page,
                PageSize = searchDto.PageSize,
                TotalRecords = totalRecords,
                TotalPages = totalPages
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting occupancy history for society: {SocietyId}", societyId);
            return new OccupancyHistoryResponseDto
            {
                Success = false,
                Message = "An error occurred while retrieving occupancy history"
            };
        }
    }

    public async Task<OccupancyStatsDto> GetOccupancyStatsAsync(Guid? societyId = null, Guid? buildingId = null, Guid? wingId = null, Guid? societyScope = null)
    {
        try
        {
            var query = _context.UnitOccupancyHistories
                .Include(h => h.Unit)
                .AsQueryable();

            // Apply filters
            if (societyId.HasValue)
                query = query.Where(h => h.Unit.SocietyId == societyId.Value);

            if (societyScope.HasValue)
                query = query.Where(h => h.Unit.SocietyId == societyScope.Value);

            if (buildingId.HasValue)
                query = query.Where(h => h.Unit.BuildingId == buildingId.Value);

            if (wingId.HasValue)
                query = query.Where(h => h.Unit.WingId == wingId.Value);

            var totalChanges = await query.CountAsync();

            var changesByType = await query
                .GroupBy(h => h.ChangeType)
                .Select(g => new { ChangeType = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.ChangeType, x => x.Count);

            var changesByStatus = await query
                .GroupBy(h => h.NewOccupancyStatus)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Status, x => x.Count);

            var thisMonth = DateTime.UtcNow.Date.AddDays(-DateTime.UtcNow.Day + 1);
            var thisYear = new DateTime(DateTime.UtcNow.Year, 1, 1);

            var changesThisMonth = await query
                .Where(h => h.ChangeDate >= thisMonth)
                .GroupBy(h => h.ChangeType)
                .Select(g => new { ChangeType = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.ChangeType, x => x.Count);

            var changesThisYear = await query
                .Where(h => h.ChangeDate >= thisYear)
                .GroupBy(h => h.ChangeType)
                .Select(g => new { ChangeType = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.ChangeType, x => x.Count);

            var rentChanges = await query
                .Where(h => h.PreviousMonthlyRent.HasValue && h.NewMonthlyRent.HasValue)
                .ToListAsync();

            var averageRentChange = rentChanges.Any() 
                ? rentChanges.Average(h => (h.NewMonthlyRent ?? 0) - (h.PreviousMonthlyRent ?? 0))
                : 0;

            var unitsWithOwnerChanges = await query
                .Where(h => h.PreviousOwnerId != h.NewOwnerId && (h.PreviousOwnerId.HasValue || h.NewOwnerId.HasValue))
                .Select(h => h.UnitId)
                .Distinct()
                .CountAsync();

            var unitsWithTenantChanges = await query
                .Where(h => h.PreviousTenantId != h.NewTenantId && (h.PreviousTenantId.HasValue || h.NewTenantId.HasValue))
                .Select(h => h.UnitId)
                .Distinct()
                .CountAsync();

            var unitsVacatedThisMonth = await query
                .Where(h => h.ChangeDate >= thisMonth && h.NewOccupancyStatus == "Vacant")
                .Select(h => h.UnitId)
                .Distinct()
                .CountAsync();

            var unitsOccupiedThisMonth = await query
                .Where(h => h.ChangeDate >= thisMonth && h.NewOccupancyStatus != "Vacant" && h.PreviousOccupancyStatus == "Vacant")
                .Select(h => h.UnitId)
                .Distinct()
                .CountAsync();

            var recentChanges = await query
                .Include(h => h.Unit)
                .Include(h => h.PreviousOwner)
                .Include(h => h.NewOwner)
                .Include(h => h.PreviousTenant)
                .Include(h => h.NewTenant)
                .Include(h => h.ChangedByUser)
                .OrderByDescending(h => h.ChangeDate)
                .Take(5)
                .ToListAsync();

            return new OccupancyStatsDto
            {
                TotalOccupancyChanges = totalChanges,
                ChangesByType = changesByType,
                ChangesByStatus = changesByStatus,
                ChangesThisMonth = changesThisMonth,
                ChangesThisYear = changesThisYear,
                AverageRentChange = averageRentChange,
                UnitsWithOwnerChanges = unitsWithOwnerChanges,
                UnitsWithTenantChanges = unitsWithTenantChanges,
                UnitsVacatedThisMonth = unitsVacatedThisMonth,
                UnitsOccupiedThisMonth = unitsOccupiedThisMonth,
                RecentChanges = recentChanges.Select(MapToOccupancyHistoryDto).ToList()
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting occupancy statistics");
            return new OccupancyStatsDto();
        }
    }

    public async Task<List<OccupancyStatusDto>> GetAvailableOccupancyStatusesAsync()
    {
        return await Task.FromResult(new List<OccupancyStatusDto>
        {
            new OccupancyStatusDto { Status = "Vacant", Description = "Unit is vacant and available", RequiresOwner = false, RequiresTenant = false, AllowsRent = false },
            new OccupancyStatusDto { Status = "OwnerOccupied", Description = "Unit is occupied by the owner", RequiresOwner = true, RequiresTenant = false, AllowsRent = false },
            new OccupancyStatusDto { Status = "TenantOccupied", Description = "Unit is rented to a tenant", RequiresOwner = false, RequiresTenant = true, AllowsRent = true },
            new OccupancyStatusDto { Status = "UnderMaintenance", Description = "Unit is under maintenance or renovation", RequiresOwner = false, RequiresTenant = false, AllowsRent = false }
        });
    }

    public async Task<OccupancyChangeValidationDto> ValidateOccupancyChangeAsync(Guid unitId, OccupancyChangeDto changeDto, Guid? societyScope = null)
    {
        var validation = new OccupancyChangeValidationDto
        {
            UnitId = unitId,
            NewOccupancyStatus = changeDto.OccupancyStatus,
            NewOwnerId = changeDto.NewOwnerId,
            NewTenantId = changeDto.NewTenantId
        };

        try
        {
            // Check if unit exists
            var unit = await _context.Units
                .FirstOrDefaultAsync(u => u.UnitId == unitId && (!societyScope.HasValue || u.SocietyId == societyScope));

            if (unit == null)
            {
                validation.ValidationErrors.Add("Unit not found or access denied");
                return validation;
            }

            var availableStatuses = await GetAvailableOccupancyStatusesAsync();
            var statusInfo = availableStatuses.FirstOrDefault(s => s.Status.Equals(changeDto.OccupancyStatus, StringComparison.OrdinalIgnoreCase));

            if (statusInfo == null)
            {
                validation.ValidationErrors.Add($"Invalid occupancy status: {changeDto.OccupancyStatus}");
                return validation;
            }

            // Validate owner requirement
            if (statusInfo.RequiresOwner && !changeDto.NewOwnerId.HasValue && !unit.PrimaryOwnerId.HasValue)
            {
                validation.ValidationErrors.Add("Owner is required for this occupancy status");
            }

            // Validate tenant requirement
            if (statusInfo.RequiresTenant && !changeDto.NewTenantId.HasValue)
            {
                validation.ValidationErrors.Add("Tenant is required for this occupancy status");
            }

            // Validate rent
            if (statusInfo.AllowsRent && changeDto.MonthlyRent.HasValue && changeDto.MonthlyRent <= 0)
            {
                validation.ValidationErrors.Add("Monthly rent must be greater than 0");
            }

            if (!statusInfo.AllowsRent && changeDto.MonthlyRent.HasValue)
            {
                validation.Warnings.Add("Monthly rent will be ignored for this occupancy status");
            }

            // Check if owner exists and belongs to the same society
            if (changeDto.NewOwnerId.HasValue)
            {
                var owner = await _context.Users
                    .FirstOrDefaultAsync(u => u.UserId == changeDto.NewOwnerId.Value && u.SocietyId == unit.SocietyId);

                if (owner == null)
                {
                    validation.ValidationErrors.Add("Owner not found in this society");
                }
            }

            // Check if tenant exists and belongs to the same society
            if (changeDto.NewTenantId.HasValue)
            {
                var tenant = await _context.Users
                    .FirstOrDefaultAsync(u => u.UserId == changeDto.NewTenantId.Value && u.SocietyId == unit.SocietyId);

                if (tenant == null)
                {
                    validation.ValidationErrors.Add("Tenant not found in this society");
                }
            }

            // Add warnings for significant changes
            if (unit.OccupancyStatus != changeDto.OccupancyStatus)
            {
                validation.Warnings.Add($"Occupancy status will change from {unit.OccupancyStatus} to {changeDto.OccupancyStatus}");
            }

            return validation;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating occupancy change for unit: {UnitId}", unitId);
            validation.ValidationErrors.Add("An error occurred during validation");
            return validation;
        }
    }

    private string DetermineChangeType(OccupancyChangeDto changeDto, Unit unit)
    {
        if (!string.IsNullOrEmpty(changeDto.ChangeType))
            return changeDto.ChangeType;

        if (unit.OccupancyStatus == "Vacant" && changeDto.OccupancyStatus != "Vacant")
            return "NewOccupancy";

        if (unit.OccupancyStatus != "Vacant" && changeDto.OccupancyStatus == "Vacant")
            return "Vacancy";

        if (changeDto.NewOwnerId.HasValue && changeDto.NewOwnerId != unit.PrimaryOwnerId)
            return "OwnerChange";

        if (changeDto.NewTenantId.HasValue && changeDto.NewTenantId != unit.CurrentTenantId)
            return "TenantChange";

        return "StatusChange";
    }

    private static OccupancyHistoryDto MapToOccupancyHistoryDto(UnitOccupancyHistory history)
    {
        return new OccupancyHistoryDto
        {
            OccupancyHistoryId = history.OccupancyHistoryId,
            UnitId = history.UnitId,
            UnitNumber = history.Unit?.UnitNumber ?? "Unknown",
            PreviousOwnerId = history.PreviousOwnerId,
            PreviousOwnerName = history.PreviousOwner?.FullName,
            NewOwnerId = history.NewOwnerId,
            NewOwnerName = history.NewOwner?.FullName,
            PreviousTenantId = history.PreviousTenantId,
            PreviousTenantName = history.PreviousTenant?.FullName,
            NewTenantId = history.NewTenantId,
            NewTenantName = history.NewTenant?.FullName,
            PreviousOccupancyStatus = history.PreviousOccupancyStatus,
            NewOccupancyStatus = history.NewOccupancyStatus,
            ChangeType = history.ChangeType,
            PreviousOccupiedSince = history.PreviousOccupiedSince,
            NewOccupiedSince = history.NewOccupiedSince,
            PreviousMonthlyRent = history.PreviousMonthlyRent,
            NewMonthlyRent = history.NewMonthlyRent,
            ChangeReason = history.ChangeReason,
            Notes = history.Notes,
            ChangeDate = history.ChangeDate,
            ChangedBy = history.ChangedBy,
            ChangedByName = history.ChangedByUser?.FullName,
            TimeAgo = GetTimeAgoString(history.ChangeDate)
        };
    }

    #endregion

    #region Additional Methods for Bill History Access

    public async Task<Unit?> GetUnitByIdAsync(Guid unitId)
    {
        try
        {
            return await _context.Units
                .Include(u => u.PrimaryOwner)
                .Include(u => u.CurrentTenant)
                .FirstOrDefaultAsync(u => u.UnitId == unitId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting unit by ID: {UnitId}", unitId);
            return null;
        }
    }

    public async Task<bool> HasUserAccessToUnitAsync(Guid unitId, Guid userId)
    {
        try
        {
            // Check if user is the primary owner
            var isOwner = await _context.Units
                .AnyAsync(u => u.UnitId == unitId && u.PrimaryOwnerId == userId);

            if (isOwner) return true;

            // Check if user is the current tenant
            var isTenant = await _context.Units
                .AnyAsync(u => u.UnitId == unitId && u.CurrentTenantId == userId);

            if (isTenant) return true;

            // Check if user is a unit member (family member)
            var isMember = await _context.UnitMembers
                .AnyAsync(um => um.UnitId == unitId && um.UserId == userId && um.IsActive);

            return isMember;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking user access to unit. UnitId: {UnitId}, UserId: {UserId}", unitId, userId);
            return false;
        }
    }

    #endregion
}