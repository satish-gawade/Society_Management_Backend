using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using Society_Management.Models.Configuration;

namespace Society_Management.Services;

public interface IPasswordService
{
    (byte[] hash, byte[] salt) HashPassword(string password);
    bool VerifyPassword(string password, byte[] hash, byte[] salt);
    bool ValidatePasswordStrength(string password, out List<string> errors);
    string GenerateSecurePassword(int length = 12);
}

public class PasswordService : IPasswordService
{
    private readonly CredentialLoginSettings _settings;
    private readonly ILogger<PasswordService> _logger;

    public PasswordService(IOptions<CredentialLoginSettings> settings, ILogger<PasswordService> logger)
    {
        _settings = settings.Value;
        _logger = logger;
    }

    public (byte[] hash, byte[] salt) HashPassword(string password)
    {
        try
        {
            // Generate a random salt
            var salt = new byte[32];
            RandomNumberGenerator.Fill(salt);
            
            // Hash the password with the salt using PBKDF2
            var hash = Rfc2898DeriveBytes.Pbkdf2(
                Encoding.UTF8.GetBytes(password),
                salt,
                100000, // iterations
                HashAlgorithmName.SHA256,
                32);

            return (hash, salt);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error hashing password");
            throw;
        }
    }

    public bool VerifyPassword(string password, byte[] hash, byte[] salt)
    {
        try
        {
            // Hash the provided password with the stored salt
            var testHash = Rfc2898DeriveBytes.Pbkdf2(
                Encoding.UTF8.GetBytes(password),
                salt,
                100000, // iterations
                HashAlgorithmName.SHA256,
                32);

            // Use constant-time comparison to prevent timing attacks
            return CryptographicOperations.FixedTimeEquals(testHash, hash);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error verifying password");
            return false;
        }
    }

    public bool ValidatePasswordStrength(string password, out List<string> errors)
    {
        errors = new List<string>();

        if (string.IsNullOrEmpty(password))
        {
            errors.Add("Password is required");
            return false;
        }

        if (password.Length < _settings.PasswordMinLength)
        {
            errors.Add($"Password must be at least {_settings.PasswordMinLength} characters long");
        }

        if (_settings.RequireUppercase && !Regex.IsMatch(password, @"[A-Z]"))
        {
            errors.Add("Password must contain at least one uppercase letter");
        }

        if (_settings.RequireLowercase && !Regex.IsMatch(password, @"[a-z]"))
        {
            errors.Add("Password must contain at least one lowercase letter");
        }

        if (_settings.RequireNumbers && !Regex.IsMatch(password, @"\d"))
        {
            errors.Add("Password must contain at least one number");
        }

        if (_settings.RequireSpecialChars && !Regex.IsMatch(password, @"[!@#$%^&*(),.?"":{}<>]"))
        {
            errors.Add("Password must contain at least one special character");
        }

        // Check for common weak passwords
        var weakPasswords = new[] { "password", "123456", "qwerty", "admin", "user", "welcome" };
        if (weakPasswords.Any(weak => password.ToLower().Contains(weak)))
        {
            errors.Add("Password contains common weak patterns");
        }

        return !errors.Any();
    }

    public string GenerateSecurePassword(int length = 12)
    {
        const string upperCase = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        const string lowerCase = "abcdefghijklmnopqrstuvwxyz";
        const string numbers = "0123456789";
        const string specialChars = "!@#$%^&*()";
        
        var allChars = upperCase + lowerCase + numbers + specialChars;
        var random = new Random();
        var password = new StringBuilder();

        // Ensure at least one character from each required category
        if (_settings.RequireUppercase)
            password.Append(upperCase[random.Next(upperCase.Length)]);
        if (_settings.RequireLowercase)
            password.Append(lowerCase[random.Next(lowerCase.Length)]);
        if (_settings.RequireNumbers)
            password.Append(numbers[random.Next(numbers.Length)]);
        if (_settings.RequireSpecialChars)
            password.Append(specialChars[random.Next(specialChars.Length)]);

        // Fill the rest of the password length
        for (int i = password.Length; i < length; i++)
        {
            password.Append(allChars[random.Next(allChars.Length)]);
        }

        // Shuffle the password characters
        var passwordArray = password.ToString().ToCharArray();
        for (int i = 0; i < passwordArray.Length; i++)
        {
            int j = random.Next(i, passwordArray.Length);
            (passwordArray[i], passwordArray[j]) = (passwordArray[j], passwordArray[i]);
        }

        return new string(passwordArray);
    }
}