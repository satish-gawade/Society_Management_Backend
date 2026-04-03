namespace Society_Management.Services;

public interface IFileUploadService
{
    Task<string?> UploadProfilePhotoAsync(IFormFile file, Guid userId);
    Task<bool> DeleteProfilePhotoAsync(string photoUrl);
    bool IsValidImageFile(IFormFile file);
    string GetProfilePhotoUrl(string fileName);
}

public class FileUploadService : IFileUploadService
{
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<FileUploadService> _logger;
    private readonly long _maxFileSizeBytes = 5 * 1024 * 1024; // 5MB
    private readonly string[] _allowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };
    private readonly string _uploadPath = "uploads/profile-photos";

    public FileUploadService(
        IWebHostEnvironment environment,
        ILogger<FileUploadService> logger)
    {
        _environment = environment;
        _logger = logger;
    }

    public async Task<string?> UploadProfilePhotoAsync(IFormFile file, Guid userId)
    {
        try
        {
            if (!IsValidImageFile(file))
            {
                return null;
            }

            // Create upload directory if it doesn't exist
            var uploadDir = Path.Combine(_environment.WebRootPath, _uploadPath);
            Directory.CreateDirectory(uploadDir);

            // Generate unique filename
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            var fileName = $"{userId}_{DateTime.UtcNow.Ticks}{extension}";
            var filePath = Path.Combine(uploadDir, fileName);

            // Delete existing profile photo if it exists
            await DeleteExistingProfilePhotoAsync(userId);

            // Save new file
            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            _logger.LogInformation("Profile photo uploaded for user {UserId}: {FileName}", userId, fileName);
            
            return GetProfilePhotoUrl(fileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading profile photo for user {UserId}", userId);
            return null;
        }
    }

    public async Task<bool> DeleteProfilePhotoAsync(string photoUrl)
    {
        try
        {
            if (string.IsNullOrEmpty(photoUrl))
                return true;

            // Extract filename from URL
            var fileName = Path.GetFileName(photoUrl);
            var filePath = Path.Combine(_environment.WebRootPath, _uploadPath, fileName);

            if (File.Exists(filePath))
            {
                File.Delete(filePath);
                _logger.LogInformation("Profile photo deleted: {FileName}", fileName);
            }

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting profile photo: {PhotoUrl}", photoUrl);
            return false;
        }
    }

    public bool IsValidImageFile(IFormFile file)
    {
        if (file == null || file.Length == 0)
            return false;

        // Check file size
        if (file.Length > _maxFileSizeBytes)
            return false;

        // Check file extension
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!_allowedExtensions.Contains(extension))
            return false;

        // Check MIME type
        var allowedMimeTypes = new[] { "image/jpeg", "image/jpg", "image/png", "image/webp" };
        if (!allowedMimeTypes.Contains(file.ContentType.ToLowerInvariant()))
            return false;

        return true;
    }

    public string GetProfilePhotoUrl(string fileName)
    {
        return $"/{_uploadPath}/{fileName}";
    }

    private async Task DeleteExistingProfilePhotoAsync(Guid userId)
    {
        try
        {
            var uploadDir = Path.Combine(_environment.WebRootPath, _uploadPath);
            if (!Directory.Exists(uploadDir))
                return;

            // Find existing profile photos for this user
            var existingFiles = Directory.GetFiles(uploadDir, $"{userId}_*");
            foreach (var file in existingFiles)
            {
                File.Delete(file);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting existing profile photos for user {UserId}", userId);
        }
    }
}