using BattleshipGame.Application.DTOs.Admin;
using BattleshipGame.Application.DTOs.Auth;
using BattleshipGame.Application.DTOs.Game;

namespace BattleshipGame.Application.Interfaces;

public interface IAuthService
{
    Task<AuthResponseDto> RegisterAsync(RegisterDto dto);
    Task<AuthResponseDto> LoginAsync(LoginDto dto);
    Task<AuthResponseDto> RefreshTokenAsync(string refreshToken);
    Task LogoutAsync(Guid userId);
    Task<bool> ForgotPasswordAsync(ForgotPasswordDto dto);
    Task<bool> ResetPasswordAsync(ResetPasswordDto dto);
    Task<bool> VerifyEmailAsync(VerifyEmailDto dto);
    Task<bool> ResendVerificationEmailAsync(string email);
    Task ChangePasswordAsync(Guid userId, ChangePasswordDto dto);
    Task<UserProfileDto> GetProfileAsync(Guid userId);
    Task<UserProfileDto> UpdateProfileAsync(Guid userId, UpdateProfileDto dto);
}

public interface IGameService
{
    Task<GameDto> CreateGameAsync(Guid userId, CreateGameDto dto);
    Task<GameDto> JoinGameAsync(Guid userId, JoinGameDto dto);
    Task<GameDto> GetGameAsync(Guid gameId, Guid requestingUserId);
    Task<PagedResultDto<GameListDto>> GetWaitingGamesAsync(int page, int pageSize);
    Task<PagedResultDto<GameListDto>> GetUserGamesAsync(Guid userId, int page, int pageSize);
    Task<bool> LeaveGameAsync(Guid gameId, Guid userId);
    Task<GameDto> PlaceShipsAsync(Guid gameId, Guid userId, PlaceShipsDto dto);
    Task<GameDto> SetReadyAsync(Guid gameId, Guid userId);
    Task<FireResultDto> FireShotAsync(Guid gameId, Guid userId, FireShotDto dto);
    Task<BoardDto> GetMyBoardAsync(Guid gameId, Guid userId);
    Task<BoardDto> GetEnemyBoardAsync(Guid gameId, Guid userId);
    Task<IEnumerable<GameTurnDto>> GetGameTurnsAsync(Guid gameId);
    Task<GameStatsDto> GetGameStatsAsync(Guid gameId);
    Task<bool> AbandonGameAsync(Guid gameId, Guid userId);
}

public interface ILeaderboardService
{
    Task<PagedResultDto<LeaderboardDto>> GetLeaderboardAsync(int page, int pageSize);
    Task<LeaderboardDto?> GetUserRankAsync(Guid userId);
    Task RefreshLeaderboardAsync();
}

public interface IAdminService
{
    Task<DashboardStatsDto> GetDashboardStatsAsync();
    Task<PagedResultDto<AdminUserListDto>> GetUsersAsync(UserFilterDto filter);
    Task<AdminUserListDto> GetUserByIdAsync(Guid userId);
    Task<AdminUserListDto> UpdateUserRoleAsync(Guid userId, UpdateUserRoleDto dto);
    Task<AdminUserListDto> BanUserAsync(Guid adminId, Guid userId, BanUserDto dto);
    Task<AdminUserListDto> UnbanUserAsync(Guid userId);
    Task DeleteUserAsync(Guid userId);
    Task<AdminUserListDto> CreateUserAsync(AdminCreateUserDto dto);
    Task<PagedResultDto<AdminGameListDto>> GetGamesAsync(GameFilterDto filter);
    Task<GameDto> GetGameDetailAsync(Guid gameId);
    Task<bool> ForceEndGameAsync(Guid gameId, Guid adminId);
    Task<bool> DeleteGameAsync(Guid gameId);
}

public interface IEmailService
{
    Task SendEmailVerificationAsync(string email, string username, string token);
    Task SendPasswordResetAsync(string email, string username, string token);
    Task SendWelcomeAsync(string email, string username);
    Task SendBanNotificationAsync(string email, string username, string reason, DateTime? bannedUntil);
}

public interface IJwtService
{
    string GenerateAccessToken(Domain.Entities.User user);
    string GenerateRefreshToken();
    Guid? ValidateToken(string token);
    DateTime GetAccessTokenExpiry();
}

public interface IPasswordService
{
    string HashPassword(string password);
    bool VerifyPassword(string password, string hash);
    string GenerateRandomToken();
}

public interface ICacheService
{
    Task<T?> GetAsync<T>(string key);
    Task SetAsync<T>(string key, T value, TimeSpan? expiry = null);
    Task RemoveAsync(string key);
    Task<bool> ExistsAsync(string key);
}
