using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using VeridexAda.Api.Configuration;
using VeridexAda.Api.Contracts;
using VeridexAda.Api.Storage;

namespace VeridexAda.Api.Services;

public class AuthService
{
    private readonly IUserRepository _userRepository;
    private readonly VeridexConfiguration _config;
    private readonly ILogger<AuthService> _logger;
    private readonly PasswordHasher<UserEntity> _passwordHasher = new();
    private readonly byte[] _signingKeyBytes;

    public AuthService(
        IUserRepository userRepository,
        VeridexConfiguration config,
        ILogger<AuthService> logger)
    {
        _userRepository = userRepository;
        _config = config;
        _logger = logger;
        _signingKeyBytes = DeriveSigningKey(config.Jwt.Secret);
    }

    public static byte[] DeriveSigningKey(string? rawSecret)
    {
        var secret = string.IsNullOrWhiteSpace(rawSecret)
            ? "VeridexAda_Default_Dev_Signing_Key_Replace_In_Production_2026"
            : rawSecret.Trim();
        return SHA256.HashData(Encoding.UTF8.GetBytes(secret));
    }

    public async Task SeedDefaultAdminAsync()
    {
        try
        {
            if (await _userRepository.AnyAdminExistsAsync())
            {
                return;
            }

            var email = (_config.Admin.Email ?? "admin@veridexsolutions.ai").Trim().ToLowerInvariant();
            var existing = await _userRepository.GetByEmailAsync(email);
            if (existing != null)
            {
                existing.Role = "admin";
                await _userRepository.UpdateAsync(existing);
                _logger.LogInformation("Promoted existing user {Email} to admin role.", email);
                return;
            }

            var admin = new UserEntity
            {
                Id = Guid.NewGuid().ToString(),
                Email = email,
                Name = string.IsNullOrWhiteSpace(_config.Admin.Name) ? "VeriDex Administrator" : _config.Admin.Name.Trim(),
                PasswordHash = string.Empty,
                Role = "admin",
                WidgetKey = GenerateWidgetKey(),
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            admin.PasswordHash = _passwordHasher.HashPassword(admin, _config.Admin.Password);

            await _userRepository.CreateAsync(admin);
            _logger.LogInformation("Seeded initial administrator account: {Email}", email);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Skipped admin account seeding on startup.");
        }
    }

    public async Task<(AuthResponse? Response, string? Error)> RegisterAsync(RegisterRequest request)
    {
        var name = (request.Name ?? "").Trim();
        var email = (request.Email ?? "").Trim().ToLowerInvariant();
        var password = request.Password ?? "";

        if (string.IsNullOrWhiteSpace(name) || name.Length < 2)
            return (null, "Please provide a valid full name (at least 2 characters).");

        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@') || !email.Contains('.'))
            return (null, "Please provide a valid email address.");

        if (password.Length < 8)
            return (null, "Password must be at least 8 characters long.");

        var existing = await _userRepository.GetByEmailAsync(email);
        if (existing != null)
            return (null, "An account with this email already exists.");

        var user = new UserEntity
        {
            Id = Guid.NewGuid().ToString(),
            Name = name,
            Email = email,
            PasswordHash = string.Empty,
            Role = "user",
            WidgetKey = GenerateWidgetKey(),
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            LastLoginAt = DateTime.UtcNow
        };
        user.PasswordHash = _passwordHasher.HashPassword(user, password);

        var refreshToken = GenerateRefreshToken();
        AddRefreshToken(user, refreshToken);

        await _userRepository.CreateAsync(user);
        return (BuildAuthResponse(user, refreshToken), null);
    }

    public async Task<(AuthResponse? Response, string? Error)> LoginAsync(LoginRequest request)
    {
        var email = (request.Email ?? "").Trim().ToLowerInvariant();
        var password = request.Password ?? "";

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            return (null, "Email and password are required.");

        var user = await _userRepository.GetByEmailAsync(email);
        if (user == null)
            return (null, "Invalid email or password.");

        if (!user.IsActive)
            return (null, "This account has been suspended by an administrator.");

        var verify = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password);
        if (verify == PasswordVerificationResult.Failed)
            return (null, "Invalid email or password.");

        if (verify == PasswordVerificationResult.SuccessRehashNeeded)
            user.PasswordHash = _passwordHasher.HashPassword(user, password);

        user.LastLoginAt = DateTime.UtcNow;
        var refreshToken = GenerateRefreshToken();
        AddRefreshToken(user, refreshToken);

        await _userRepository.UpdateAsync(user);
        return (BuildAuthResponse(user, refreshToken), null);
    }

    public async Task<(AuthResponse? Response, string? Error)> RefreshAsync(string refreshToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
            return (null, "Refresh token is required.");

        var hash = HashToken(refreshToken);
        var user = await _userRepository.GetByRefreshTokenHashAsync(hash);
        if (user == null)
            return (null, "Invalid or expired refresh token.");

        if (!user.IsActive)
            return (null, "This account has been suspended by an administrator.");

        var now = DateTime.UtcNow;
        var entry = user.RefreshTokens.FirstOrDefault(r => r.TokenHash == hash);
        if (entry == null || entry.ExpiresAt <= now)
        {
            user.RefreshTokens.RemoveAll(r => r.ExpiresAt <= now || r.TokenHash == hash);
            await _userRepository.UpdateAsync(user);
            return (null, "Refresh token has expired. Please sign in again.");
        }

        // Rotate refresh token
        user.RefreshTokens.RemoveAll(r => r.TokenHash == hash || r.ExpiresAt <= now);
        var nextRefreshToken = GenerateRefreshToken();
        AddRefreshToken(user, nextRefreshToken);

        await _userRepository.UpdateAsync(user);
        return (BuildAuthResponse(user, nextRefreshToken), null);
    }

    public async Task LogoutAsync(string userId, string? refreshToken)
    {
        var user = await _userRepository.GetByIdAsync(userId);
        if (user == null) return;

        if (!string.IsNullOrWhiteSpace(refreshToken))
        {
            var hash = HashToken(refreshToken);
            user.RefreshTokens.RemoveAll(r => r.TokenHash == hash);
        }
        else
        {
            user.RefreshTokens.Clear();
        }
        await _userRepository.UpdateAsync(user);
    }

    public async Task<(bool Success, string? Error)> ChangePasswordAsync(string userId, string currentPassword, string newPassword)
    {
        if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 8)
            return (false, "New password must be at least 8 characters long.");

        var user = await _userRepository.GetByIdAsync(userId);
        if (user == null)
            return (false, "User not found.");

        var verify = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, currentPassword);
        if (verify == PasswordVerificationResult.Failed)
            return (false, "Current password is incorrect.");

        user.PasswordHash = _passwordHasher.HashPassword(user, newPassword);
        user.RefreshTokens.Clear();
        await _userRepository.UpdateAsync(user);
        return (true, null);
    }

    public static UserDto MapToDto(UserEntity user) => new()
    {
        Id = user.Id,
        Name = user.Name,
        Email = user.Email,
        Role = user.Role,
        WidgetKey = user.WidgetKey,
        IsActive = user.IsActive,
        CreatedAt = user.CreatedAt,
        LastLoginAt = user.LastLoginAt
    };

    private AuthResponse BuildAuthResponse(UserEntity user, string refreshToken)
    {
        var expiresAt = DateTime.UtcNow.AddMinutes(Math.Max(15, _config.Jwt.AccessTokenMinutes));
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Name, user.Name),
            new Claim(ClaimTypes.Role, user.Role),
            new Claim("widgetKey", user.WidgetKey)
        };

        var creds = new SigningCredentials(new SymmetricSecurityKey(_signingKeyBytes), SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: _config.Jwt.Issuer,
            audience: _config.Jwt.Audience,
            claims: claims,
            expires: expiresAt,
            signingCredentials: creds);

        return new AuthResponse
        {
            AccessToken = new JwtSecurityTokenHandler().WriteToken(token),
            RefreshToken = refreshToken,
            ExpiresAt = expiresAt,
            User = MapToDto(user)
        };
    }

    private void AddRefreshToken(UserEntity user, string rawToken)
    {
        var now = DateTime.UtcNow;
        user.RefreshTokens.RemoveAll(r => r.ExpiresAt <= now);
        user.RefreshTokens.Add(new RefreshTokenEntry
        {
            TokenHash = HashToken(rawToken),
            CreatedAt = now,
            ExpiresAt = now.AddDays(Math.Max(1, _config.Jwt.RefreshTokenDays))
        });

        // Keep up to 10 active sessions per user (browser + mobile devices)
        if (user.RefreshTokens.Count > 10)
        {
            user.RefreshTokens = user.RefreshTokens
                .OrderByDescending(r => r.CreatedAt)
                .Take(10)
                .ToList();
        }
    }

    private static string GenerateWidgetKey()
    {
        var bytes = RandomNumberGenerator.GetBytes(12);
        return $"vk_live_{Convert.ToHexString(bytes).ToLowerInvariant()}";
    }

    private static string GenerateRefreshToken()
    {
        return Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');
    }

    private static string HashToken(string token)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    }
}
