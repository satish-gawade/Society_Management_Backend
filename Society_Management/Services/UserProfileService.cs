using Microsoft.EntityFrameworkCore;
using Society_Management.Data;
using Society_Management.Models.DTOs.User;
using Society_Management.Models.Entities;
using Society_Management.Models.Enums;
using Society_Management.Authorization.Services;

namespace Society_Management.Services;

public interface IUserProfileService
{
    Task<UserProfileDto?> GetUserProfileAsync(Guid userId);
    Task<ProfileOperationResponseDto> UpdateProfileAsync(Guid userId, UpdateProfileDto dto);
    Task<ProfileOperationResponseDto> AdminUpdateUserAsync(Guid userId, AdminUpdateUserDto dto);
    Task<ProfileOperationResponseDto> CreateUserAsync(CreateUserDto dto);
    Task<UserListDto> SearchUsersAsync(UserSearchDto searchDto, Guid? societyScope = null);
    Task<ProfileOperationResponseDto> UpdateUserStatusAsync(Guid userId, UpdateUserStatusDto dto);
    Task<ProfileOperationResponseDto> UpdateMobileAsync(Guid userId, UpdateMobileDto dto);
    Task<ProfilePhotoResponseDto> UpdateProfilePhotoAsync(Guid userId, IFormFile photoFile);
    Task<string?> GetProfilePhotoUrlAsync(Guid userId);
    Task<bool> IsMobileUniqueInSocietyAsync(string mobile, Guid societyId, Guid? excludeUserId = null);
    Task<bool> IsUsernameUniqueAsync(string username, Guid? excludeUserId = null);
}

public class UserProfileService : IUserProfileService
{
    private readonly SocietyManagementDbContext _context;
    private readonly IBlobStorageService _blobStorageService;
    private readonly IOtpService _otpService;
    private readonly ISocietyAuthorizationService _authService;
    private readonly ILogger<UserProfileService> _logger;

    public UserProfileService(
        SocietyManagementDbContext context,
        IBlobStorageService blobStorageService,
        IOtpService otpService,
        ISocietyAuthorizationService authService,
        ILogger<UserProfileService> logger)
    {
        _context = context;
        _blobStorageService = blobStorageService;
        _otpService = otpService;
        _authService = authService;
        _logger = logger;
    }

    public async Task<UserProfileDto?> GetUserProfileAsync(Guid userId)
    {
        try
        {
            var user = await _context.Users
                .Include(u => u.Society)
                .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
                .FirstOrDefaultAsync(u => u.UserId == userId);

            if (user == null)
                return null;

            return MapToProfileDto(user);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting user profile for userId: {UserId}", userId);
            return null;
        }
    }

    public async Task<ProfileOperationResponseDto> UpdateProfileAsync(Guid userId, UpdateProfileDto dto)
    {
        try
        {
            var user = await _context.Users
                .Include(u => u.Society)
                .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
                .FirstOrDefaultAsync(u => u.UserId == userId);

            if (user == null)
            {
                return new ProfileOperationResponseDto
                {
                    Success = false,
                    Message = "User not found"
                };
            }

            var updated = false;

            // Update full name
            if (!string.IsNullOrEmpty(dto.FullName) && dto.FullName != user.FullName)
            {
                user.FullName = dto.FullName.Trim();
                updated = true;
            }

            // Update email
            if (!string.IsNullOrEmpty(dto.Email) && dto.Email != user.Email)
            {
                user.Email = dto.Email.Trim();
                updated = true;
            }

            // Handle profile photo upload
            string? photoUrl = null;
            if (dto.ProfilePhoto != null)
            {
                if (!_blobStorageService.ValidateImageFile(dto.ProfilePhoto, out var validationErrors))
                {
                    return new ProfileOperationResponseDto
                    {
                        Success = false,
                        Message = "Invalid image file: " + string.Join(", ", validationErrors),
                        Errors = validationErrors
                    };
                }

                photoUrl = await _blobStorageService.UploadProfilePhotoAsync(dto.ProfilePhoto, userId);
                if (photoUrl != null)
                {
                    user.ProfilePhotoUrl = photoUrl;
                    updated = true;
                }
            }

            if (updated)
            {
                await _context.SaveChangesAsync();
                _logger.LogInformation("User profile updated for userId: {UserId}", userId);
            }

            var updatedProfile = await GetUserProfileAsync(userId);
            return new ProfileOperationResponseDto
            {
                Success = true,
                Message = updated ? "Profile updated successfully" : "No changes made",
                User = updatedProfile
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating profile for userId: {UserId}", userId);
            return new ProfileOperationResponseDto
            {
                Success = false,
                Message = "An error occurred while updating profile"
            };
        }
    }

    public async Task<ProfileOperationResponseDto> AdminUpdateUserAsync(Guid userId, AdminUpdateUserDto dto)
    {
        try
        {
            var user = await _context.Users
                .Include(u => u.Society)
                .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
                .FirstOrDefaultAsync(u => u.UserId == userId);

            if (user == null)
            {
                return new ProfileOperationResponseDto
                {
                    Success = false,
                    Message = "User not found"
                };
            }

            var errors = new List<string>();
            var updated = false;

            // Update full name
            if (!string.IsNullOrEmpty(dto.FullName) && dto.FullName != user.FullName)
            {
                user.FullName = dto.FullName.Trim();
                updated = true;
            }

            // Update mobile with uniqueness validation
            if (!string.IsNullOrEmpty(dto.Mobile) && dto.Mobile != user.Mobile)
            {
                if (user.SocietyId.HasValue && !await IsMobileUniqueInSocietyAsync(dto.Mobile, user.SocietyId.Value, userId))
                {
                    errors.Add("Mobile number already exists in this society");
                }
                else
                {
                    user.Mobile = dto.Mobile.Trim();
                    updated = true;
                }
            }

            // Update email
            if (!string.IsNullOrEmpty(dto.Email) && dto.Email != user.Email)
            {
                user.Email = dto.Email.Trim();
                updated = true;
            }

            // Update username with uniqueness validation
            if (!string.IsNullOrEmpty(dto.Username) && dto.Username != user.Username)
            {
                if (!await IsUsernameUniqueAsync(dto.Username, userId))
                {
                    errors.Add("Username already exists");
                }
                else
                {
                    user.Username = dto.Username.Trim();
                    updated = true;
                }
            }

            // Update status
            if (dto.Status.HasValue && dto.Status.Value != user.Status)
            {
                user.Status = dto.Status.Value;
                updated = true;
            }

            // Update password change requirement
            if (dto.RequirePasswordChange.HasValue && dto.RequirePasswordChange.Value != user.RequirePasswordChange)
            {
                user.RequirePasswordChange = dto.RequirePasswordChange.Value;
                updated = true;
            }

            // Handle profile photo upload
            if (dto.ProfilePhoto != null)
            {
                if (!_blobStorageService.ValidateImageFile(dto.ProfilePhoto, out var validationErrors))
                {
                    errors.AddRange(validationErrors);
                }
                else
                {
                    var photoUrl = await _blobStorageService.UploadProfilePhotoAsync(dto.ProfilePhoto, userId);
                    if (photoUrl != null)
                    {
                        user.ProfilePhotoUrl = photoUrl;
                        updated = true;
                    }
                }
            }

            if (errors.Any())
            {
                return new ProfileOperationResponseDto
                {
                    Success = false,
                    Message = "Validation failed",
                    Errors = errors
                };
            }

            if (updated)
            {
                await _context.SaveChangesAsync();
                _logger.LogInformation("User profile updated by admin for userId: {UserId}", userId);
            }

            var updatedProfile = await GetUserProfileAsync(userId);
            return new ProfileOperationResponseDto
            {
                Success = true,
                Message = updated ? "User updated successfully" : "No changes made",
                User = updatedProfile
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating user by admin for userId: {UserId}", userId);
            return new ProfileOperationResponseDto
            {
                Success = false,
                Message = "An error occurred while updating user"
            };
        }
    }

    public async Task<ProfileOperationResponseDto> CreateUserAsync(CreateUserDto dto)
    {
        try
        {
            var errors = new List<string>();

            // Validate mobile uniqueness in society
            if (!await IsMobileUniqueInSocietyAsync(dto.Mobile, dto.SocietyId))
            {
                errors.Add("Mobile number already exists in this society");
            }

            // Validate username uniqueness if provided
            if (!string.IsNullOrEmpty(dto.Username) && !await IsUsernameUniqueAsync(dto.Username))
            {
                errors.Add("Username already exists");
            }

            // Validate society exists
            var society = await _context.Societies.FindAsync(dto.SocietyId);
            if (society == null)
            {
                errors.Add("Society not found");
            }

            if (errors.Any())
            {
                return new ProfileOperationResponseDto
                {
                    Success = false,
                    Message = "Validation failed",
                    Errors = errors
                };
            }

            // Create user
            var user = new User
            {
                UserId = Guid.NewGuid(),
                SocietyId = dto.SocietyId,
                FullName = dto.FullName.Trim(),
                Mobile = dto.Mobile.Trim(),
                Email = string.IsNullOrEmpty(dto.Email) ? null : dto.Email.Trim(),
                Username = string.IsNullOrEmpty(dto.Username) ? null : dto.Username.Trim(),
                Status = dto.Status,
                RequirePasswordChange = dto.RequirePasswordChange,
                CreatedAt = DateTime.UtcNow
            };

            _context.Users.Add(user);

            // Assign roles
            var roleEntities = await _context.Roles
                .Where(r => dto.Roles.Contains(r.Name))
                .ToListAsync();

            foreach (var role in roleEntities)
            {
                var userRole = new UserRole
                {
                    UserRoleId = Guid.NewGuid(),
                    UserId = user.UserId,
                    RoleId = role.RoleId,
                    SocietyId = dto.SocietyId
                };
                _context.UserRoles.Add(userRole);
            }

            // Handle profile photo upload
            if (dto.ProfilePhoto != null)
            {
                if (_blobStorageService.ValidateImageFile(dto.ProfilePhoto, out var validationErrors))
                {
                    var photoUrl = await _blobStorageService.UploadProfilePhotoAsync(dto.ProfilePhoto, user.UserId);
                    if (photoUrl != null)
                    {
                        user.ProfilePhotoUrl = photoUrl;
                    }
                }
            }

            await _context.SaveChangesAsync();
            _logger.LogInformation("New user created: {UserId}", user.UserId);

            var createdProfile = await GetUserProfileAsync(user.UserId);
            return new ProfileOperationResponseDto
            {
                Success = true,
                Message = "User created successfully",
                User = createdProfile
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating user");
            return new ProfileOperationResponseDto
            {
                Success = false,
                Message = "An error occurred while creating user"
            };
        }
    }

    public async Task<UserListDto> SearchUsersAsync(UserSearchDto searchDto, Guid? societyScope = null)
    {
        try
        {
            var query = _context.Users
                .Include(u => u.Society)
                .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
                .AsQueryable();

            // Apply society scope
            if (societyScope.HasValue)
            {
                query = query.Where(u => u.SocietyId == societyScope.Value);
            }
            else if (searchDto.SocietyId.HasValue)
            {
                query = query.Where(u => u.SocietyId == searchDto.SocietyId.Value);
            }

            // Apply search term
            if (!string.IsNullOrEmpty(searchDto.SearchTerm))
            {
                var searchTerm = searchDto.SearchTerm.ToLower();
                query = query.Where(u => 
                    (u.FullName != null && u.FullName.ToLower().Contains(searchTerm)) ||
                    (u.Mobile != null && u.Mobile.Contains(searchTerm)) ||
                    (u.Email != null && u.Email.ToLower().Contains(searchTerm)) ||
                    (u.Username != null && u.Username.ToLower().Contains(searchTerm)));
            }

            // Apply status filter
            if (searchDto.Status.HasValue)
            {
                query = query.Where(u => u.Status == searchDto.Status.Value);
            }

            // Apply role filter
            if (searchDto.Roles != null && searchDto.Roles.Any())
            {
                query = query.Where(u => u.UserRoles.Any(ur => searchDto.Roles.Contains(ur.Role.Name)));
            }

            // Get total count before pagination
            var totalCount = await query.CountAsync();

            // Apply sorting
            query = searchDto.SortBy.ToLower() switch
            {
                "fullname" => searchDto.SortDescending ? 
                    query.OrderByDescending(u => u.FullName) : 
                    query.OrderBy(u => u.FullName),
                "mobile" => searchDto.SortDescending ? 
                    query.OrderByDescending(u => u.Mobile) : 
                    query.OrderBy(u => u.Mobile),
                "email" => searchDto.SortDescending ? 
                    query.OrderByDescending(u => u.Email) : 
                    query.OrderBy(u => u.Email),
                "createdat" => searchDto.SortDescending ? 
                    query.OrderByDescending(u => u.CreatedAt) : 
                    query.OrderBy(u => u.CreatedAt),
                _ => searchDto.SortDescending ? 
                    query.OrderByDescending(u => u.FullName) : 
                    query.OrderBy(u => u.FullName)
            };

            // Apply pagination
            var users = await query
                .Skip((searchDto.Page - 1) * searchDto.PageSize)
                .Take(searchDto.PageSize)
                .ToListAsync();

            var userProfiles = users.Select(MapToProfileDto).ToList();
            var totalPages = (int)Math.Ceiling((double)totalCount / searchDto.PageSize);

            return new UserListDto
            {
                Users = userProfiles,
                TotalCount = totalCount,
                Page = searchDto.Page,
                PageSize = searchDto.PageSize,
                TotalPages = totalPages,
                HasNextPage = searchDto.Page < totalPages,
                HasPreviousPage = searchDto.Page > 1
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching users");
            return new UserListDto();
        }
    }

    public async Task<ProfileOperationResponseDto> UpdateUserStatusAsync(Guid userId, UpdateUserStatusDto dto)
    {
        try
        {
            var user = await _context.Users.FindAsync(userId);
            if (user == null)
            {
                return new ProfileOperationResponseDto
                {
                    Success = false,
                    Message = "User not found"
                };
            }

            user.Status = dto.Status;
            await _context.SaveChangesAsync();

            _logger.LogInformation("User status updated for userId: {UserId} to status: {Status}. Reason: {Reason}", 
                userId, dto.Status, dto.Reason);

            var updatedProfile = await GetUserProfileAsync(userId);
            return new ProfileOperationResponseDto
            {
                Success = true,
                Message = "User status updated successfully",
                User = updatedProfile
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating user status for userId: {UserId}", userId);
            return new ProfileOperationResponseDto
            {
                Success = false,
                Message = "An error occurred while updating user status"
            };
        }
    }

    public async Task<ProfileOperationResponseDto> UpdateMobileAsync(Guid userId, UpdateMobileDto dto)
    {
        try
        {
            var user = await _context.Users.FindAsync(userId);
            if (user == null)
            {
                return new ProfileOperationResponseDto
                {
                    Success = false,
                    Message = "User not found"
                };
            }

            // Verify OTP for mobile change
            var (isValidOtp, _) = await _otpService.VerifyOtpAsync(dto.Mobile, user.SocietyId, dto.Otp);
            if (!isValidOtp)
            {
                return new ProfileOperationResponseDto
                {
                    Success = false,
                    Message = "Invalid OTP"
                };
            }

            // Check mobile uniqueness in society
            if (user.SocietyId.HasValue && !await IsMobileUniqueInSocietyAsync(dto.Mobile, user.SocietyId.Value, userId))
            {
                return new ProfileOperationResponseDto
                {
                    Success = false,
                    Message = "Mobile number already exists in this society"
                };
            }

            user.Mobile = dto.Mobile.Trim();
            await _context.SaveChangesAsync();

            _logger.LogInformation("Mobile number updated for userId: {UserId}", userId);

            var updatedProfile = await GetUserProfileAsync(userId);
            return new ProfileOperationResponseDto
            {
                Success = true,
                Message = "Mobile number updated successfully",
                User = updatedProfile
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating mobile for userId: {UserId}", userId);
            return new ProfileOperationResponseDto
            {
                Success = false,
                Message = "An error occurred while updating mobile number"
            };
        }
    }

    public async Task<bool> IsMobileUniqueInSocietyAsync(string mobile, Guid societyId, Guid? excludeUserId = null)
    {
        try
        {
            var query = _context.Users
                .Where(u => u.Mobile == mobile && u.SocietyId == societyId);

            if (excludeUserId.HasValue)
            {
                query = query.Where(u => u.UserId != excludeUserId.Value);
            }

            return !await query.AnyAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking mobile uniqueness");
            return false;
        }
    }

    public async Task<bool> IsUsernameUniqueAsync(string username, Guid? excludeUserId = null)
    {
        try
        {
            var query = _context.Users.Where(u => u.Username == username);

            if (excludeUserId.HasValue)
            {
                query = query.Where(u => u.UserId != excludeUserId.Value);
            }

            return !await query.AnyAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking username uniqueness");
            return false;
        }
    }

    public async Task<ProfilePhotoResponseDto> UpdateProfilePhotoAsync(Guid userId, IFormFile photoFile)
    {
        try
        {
            // Validate file
            if (!_blobStorageService.ValidateImageFile(photoFile, out var validationErrors))
            {
                return new ProfilePhotoResponseDto
                {
                    Success = false,
                    Message = "File validation failed",
                    Errors = validationErrors
                };
            }

            // Find user
            var user = await _context.Users.FindAsync(userId);
            if (user == null)
            {
                return new ProfilePhotoResponseDto
                {
                    Success = false,
                    Message = "User not found"
                };
            }

            // Delete existing profile photo if exists
            if (!string.IsNullOrEmpty(user.ProfilePhotoUrl))
            {
                await _blobStorageService.DeleteProfilePhotoAsync(user.ProfilePhotoUrl);
            }

            // Upload new profile photo
            var blobUrl = await _blobStorageService.UploadProfilePhotoAsync(photoFile, userId);

            if (string.IsNullOrEmpty(blobUrl))
            {
                return new ProfilePhotoResponseDto
                {
                    Success = false,
                    Message = "Failed to upload profile photo"
                };
            }

            // Update user's profile photo URL
            user.ProfilePhotoUrl = blobUrl;
            await _context.SaveChangesAsync();

            // Generate SAS URL for secure access
            var sasUrl = await _blobStorageService.GenerateSasUrlAsync(ExtractBlobNameFromUrl(blobUrl));

            _logger.LogInformation("Profile photo updated successfully for user {UserId}", userId);

            return new ProfilePhotoResponseDto
            {
                Success = true,
                Message = "Profile photo updated successfully",
                PhotoUrl = sasUrl ?? blobUrl // Use SAS URL if available, fallback to blob URL
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating profile photo for user {UserId}", userId);
            return new ProfilePhotoResponseDto
            {
                Success = false,
                Message = "An error occurred while updating profile photo"
            };
        }
    }

    public async Task<string?> GetProfilePhotoUrlAsync(Guid userId)
    {
        try
        {
            var user = await _context.Users
                .Where(u => u.UserId == userId)
                .Select(u => u.ProfilePhotoUrl)
                .FirstOrDefaultAsync();

            if (string.IsNullOrEmpty(user))
                return null;

            // Generate SAS URL for secure access
            var blobName = ExtractBlobNameFromUrl(user);
            var sasUrl = await _blobStorageService.GenerateSasUrlAsync(blobName);

            return sasUrl ?? user; // Return SAS URL if available, fallback to blob URL
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting profile photo URL for user {UserId}", userId);
            return null;
        }
    }

    private static string ExtractBlobNameFromUrl(string blobUrl)
    {
        if (string.IsNullOrEmpty(blobUrl))
            return string.Empty;

        try
        {
            var uri = new Uri(blobUrl);
            // Skip the container name and get the blob name
            return uri.Segments.Skip(2).Aggregate((a, b) => a + b).TrimEnd('/');
        }
        catch
        {
            return string.Empty;
        }
    }

    private static UserProfileDto MapToProfileDto(User user)
    {
        return new UserProfileDto
        {
            UserId = user.UserId,
            SocietyId = user.SocietyId,
            SocietyName = user.Society?.Name,
            FullName = user.FullName,
            Mobile = user.Mobile,
            Email = user.Email,
            Username = user.Username,
            ProfilePhotoUrl = user.ProfilePhotoUrl,
            Status = user.Status,
            CreatedAt = user.CreatedAt,
            LastPasswordChange = user.LastPasswordChange,
            RequirePasswordChange = user.RequirePasswordChange,
            Roles = user.UserRoles.Select(ur => ur.Role.Name).ToList()
        };
    }
}