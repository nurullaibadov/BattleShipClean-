using BattleshipGame.Application.DTOs.Auth;
using BattleshipGame.Application.Interfaces;
using BattleshipGame.Domain.Entities;
using BattleshipGame.Domain.Enums;
using BattleshipGame.Domain.Interfaces;

namespace BattleshipGame.Application.Services;

public class AuthService : IAuthService
{
    private readonly IUnitOfWork _uow;
    private readonly IJwtService _jwtService;
    private readonly IPasswordService _passwordService;
    private readonly IEmailService _emailService;

    public AuthService(IUnitOfWork uow, IJwtService jwtService, IPasswordService passwordService, IEmailService emailService)
    {
        _uow = uow;
        _jwtService = jwtService;
        _passwordService = passwordService;
        _emailService = emailService;
    }

    public async Task<AuthResponseDto> RegisterAsync(RegisterDto dto)
    {
        if (await _uow.Users.IsEmailTakenAsync(dto.Email))
            throw new InvalidOperationException("Email is already registered.");

        if (await _uow.Users.IsUsernameTakenAsync(dto.Username))
            throw new InvalidOperationException("Username is already taken.");

        var verificationToken = _passwordService.GenerateRandomToken();

        var user = new User
        {
            Username = dto.Username,
            Email = dto.Email.ToLower().Trim(),
            PasswordHash = _passwordService.HashPassword(dto.Password),
            FirstName = dto.FirstName,
            LastName = dto.LastName,
            EmailVerificationToken = verificationToken,
            Role = UserRole.Player,
            Status = PlayerStatus.Active
        };

        await _uow.Users.AddAsync(user);
        await _uow.SaveChangesAsync();

        await _emailService.SendEmailVerificationAsync(user.Email, user.Username, verificationToken);
        await _emailService.SendWelcomeAsync(user.Email, user.Username);

        var accessToken = _jwtService.GenerateAccessToken(user);
        var refreshToken = _jwtService.GenerateRefreshToken();

        user.RefreshToken = refreshToken;
        user.RefreshTokenExpiry = DateTime.UtcNow.AddDays(30);
        await _uow.Users.UpdateAsync(user);
        await _uow.SaveChangesAsync();

        return new AuthResponseDto
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            ExpiresAt = _jwtService.GetAccessTokenExpiry(),
            User = MapToProfile(user)
        };
    }

    public async Task<AuthResponseDto> LoginAsync(LoginDto dto)
    {
        var user = dto.EmailOrUsername.Contains('@')
            ? await _uow.Users.GetByEmailAsync(dto.EmailOrUsername.ToLower())
            : await _uow.Users.GetByUsernameAsync(dto.EmailOrUsername);

        if (user == null || !_passwordService.VerifyPassword(dto.Password, user.PasswordHash))
            throw new UnauthorizedAccessException("Invalid credentials.");

        if (user.Status == PlayerStatus.Banned)
        {
            if (user.BannedUntil.HasValue && user.BannedUntil < DateTime.UtcNow)
            {
                user.Status = PlayerStatus.Active;
                user.BanReason = null;
                user.BannedUntil = null;
            }
            else
            {
                throw new UnauthorizedAccessException($"Account is banned. Reason: {user.BanReason}");
            }
        }

        if (user.IsDeleted)
            throw new UnauthorizedAccessException("Account not found.");

        var accessToken = _jwtService.GenerateAccessToken(user);
        var refreshToken = _jwtService.GenerateRefreshToken();

        user.RefreshToken = refreshToken;
        user.RefreshTokenExpiry = dto.RememberMe ? DateTime.UtcNow.AddDays(30) : DateTime.UtcNow.AddDays(1);
        user.LastLoginAt = DateTime.UtcNow;
        user.UpdatedAt = DateTime.UtcNow;

        await _uow.Users.UpdateAsync(user);
        await _uow.SaveChangesAsync();

        return new AuthResponseDto
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            ExpiresAt = _jwtService.GetAccessTokenExpiry(),
            User = MapToProfile(user)
        };
    }

    public async Task<AuthResponseDto> RefreshTokenAsync(string refreshToken)
    {
        var user = await _uow.Users.GetByRefreshTokenAsync(refreshToken);
        if (user == null || user.RefreshTokenExpiry < DateTime.UtcNow)
            throw new UnauthorizedAccessException("Invalid or expired refresh token.");

        var newAccessToken = _jwtService.GenerateAccessToken(user);
        var newRefreshToken = _jwtService.GenerateRefreshToken();

        user.RefreshToken = newRefreshToken;
        user.RefreshTokenExpiry = DateTime.UtcNow.AddDays(30);
        user.UpdatedAt = DateTime.UtcNow;

        await _uow.Users.UpdateAsync(user);
        await _uow.SaveChangesAsync();

        return new AuthResponseDto
        {
            AccessToken = newAccessToken,
            RefreshToken = newRefreshToken,
            ExpiresAt = _jwtService.GetAccessTokenExpiry(),
            User = MapToProfile(user)
        };
    }

    public async Task LogoutAsync(Guid userId)
    {
        var user = await _uow.Users.GetByIdAsync(userId);
        if (user == null) return;

        user.RefreshToken = null;
        user.RefreshTokenExpiry = null;
        user.UpdatedAt = DateTime.UtcNow;

        await _uow.Users.UpdateAsync(user);
        await _uow.SaveChangesAsync();
    }

    public async Task<bool> ForgotPasswordAsync(ForgotPasswordDto dto)
    {
        var user = await _uow.Users.GetByEmailAsync(dto.Email.ToLower());
        if (user == null) return true; // Don't reveal if email exists

        var token = _passwordService.GenerateRandomToken();
        user.PasswordResetToken = token;
        user.PasswordResetTokenExpiry = DateTime.UtcNow.AddHours(1);
        user.UpdatedAt = DateTime.UtcNow;

        await _uow.Users.UpdateAsync(user);
        await _uow.SaveChangesAsync();

        await _emailService.SendPasswordResetAsync(user.Email, user.Username, token);
        return true;
    }

    public async Task<bool> ResetPasswordAsync(ResetPasswordDto dto)
    {
        var user = await _uow.Users.GetByResetTokenAsync(dto.Token);
        if (user == null || user.Email.ToLower() != dto.Email.ToLower())
            throw new InvalidOperationException("Invalid reset token.");

        if (user.PasswordResetTokenExpiry < DateTime.UtcNow)
            throw new InvalidOperationException("Reset token has expired.");

        user.PasswordHash = _passwordService.HashPassword(dto.NewPassword);
        user.PasswordResetToken = null;
        user.PasswordResetTokenExpiry = null;
        user.RefreshToken = null;
        user.RefreshTokenExpiry = null;
        user.UpdatedAt = DateTime.UtcNow;

        await _uow.Users.UpdateAsync(user);
        await _uow.SaveChangesAsync();
        return true;
    }

    public async Task<bool> VerifyEmailAsync(VerifyEmailDto dto)
    {
        var user = await _uow.Users.GetByEmailAsync(dto.Email.ToLower());
        if (user == null || user.EmailVerificationToken != dto.Token)
            throw new InvalidOperationException("Invalid verification token.");

        user.IsEmailVerified = true;
        user.EmailVerificationToken = null;
        user.UpdatedAt = DateTime.UtcNow;

        await _uow.Users.UpdateAsync(user);
        await _uow.SaveChangesAsync();
        return true;
    }

    public async Task<bool> ResendVerificationEmailAsync(string email)
    {
        var user = await _uow.Users.GetByEmailAsync(email.ToLower());
        if (user == null || user.IsEmailVerified) return false;

        var token = _passwordService.GenerateRandomToken();
        user.EmailVerificationToken = token;
        user.UpdatedAt = DateTime.UtcNow;

        await _uow.Users.UpdateAsync(user);
        await _uow.SaveChangesAsync();

        await _emailService.SendEmailVerificationAsync(user.Email, user.Username, token);
        return true;
    }

    public async Task ChangePasswordAsync(Guid userId, ChangePasswordDto dto)
    {
        var user = await _uow.Users.GetByIdAsync(userId);
        if (user == null) throw new KeyNotFoundException("User not found.");

        if (!_passwordService.VerifyPassword(dto.CurrentPassword, user.PasswordHash))
            throw new UnauthorizedAccessException("Current password is incorrect.");

        user.PasswordHash = _passwordService.HashPassword(dto.NewPassword);
        user.RefreshToken = null;
        user.RefreshTokenExpiry = null;
        user.UpdatedAt = DateTime.UtcNow;

        await _uow.Users.UpdateAsync(user);
        await _uow.SaveChangesAsync();
    }

    public async Task<UserProfileDto> GetProfileAsync(Guid userId)
    {
        var user = await _uow.Users.GetByIdAsync(userId);
        if (user == null) throw new KeyNotFoundException("User not found.");
        return MapToProfile(user);
    }

    public async Task<UserProfileDto> UpdateProfileAsync(Guid userId, UpdateProfileDto dto)
    {
        var user = await _uow.Users.GetByIdAsync(userId);
        if (user == null) throw new KeyNotFoundException("User not found.");

        user.FirstName = dto.FirstName ?? user.FirstName;
        user.LastName = dto.LastName ?? user.LastName;
        user.AvatarUrl = dto.AvatarUrl ?? user.AvatarUrl;
        user.UpdatedAt = DateTime.UtcNow;

        await _uow.Users.UpdateAsync(user);
        await _uow.SaveChangesAsync();
        return MapToProfile(user);
    }

    private static UserProfileDto MapToProfile(User user) => new()
    {
        Id = user.Id,
        Username = user.Username,
        Email = user.Email,
        FirstName = user.FirstName,
        LastName = user.LastName,
        AvatarUrl = user.AvatarUrl,
        Role = user.Role.ToString(),
        IsEmailVerified = user.IsEmailVerified,
        TotalGames = user.TotalGames,
        TotalWins = user.TotalWins,
        TotalLosses = user.TotalLosses,
        Rating = user.Rating,
        CreatedAt = user.CreatedAt,
        LastLoginAt = user.LastLoginAt
    };
}
