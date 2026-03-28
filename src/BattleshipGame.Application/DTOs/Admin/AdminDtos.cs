using System.ComponentModel.DataAnnotations;
using BattleshipGame.Domain.Enums;

namespace BattleshipGame.Application.DTOs.Admin;

public class AdminUserListDto
{
    public Guid Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string Role { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public bool IsEmailVerified { get; set; }
    public int Rating { get; set; }
    public int TotalGames { get; set; }
    public int TotalWins { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public string? BanReason { get; set; }
    public DateTime? BannedUntil { get; set; }
}

public class BanUserDto
{
    [Required]
    public string Reason { get; set; } = string.Empty;
    public DateTime? BannedUntil { get; set; }
}

public class UpdateUserRoleDto
{
    [Required]
    public UserRole Role { get; set; }
}

public class AdminCreateUserDto
{
    [Required, MinLength(3), MaxLength(50)]
    public string Username { get; set; } = string.Empty;

    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required, MinLength(8)]
    public string Password { get; set; } = string.Empty;

    public UserRole Role { get; set; } = UserRole.Player;
}

public class DashboardStatsDto
{
    public int TotalUsers { get; set; }
    public int ActiveUsers { get; set; }
    public int BannedUsers { get; set; }
    public int TotalGames { get; set; }
    public int ActiveGames { get; set; }
    public int GamesToday { get; set; }
    public int NewUsersToday { get; set; }
    public int NewUsersThisWeek { get; set; }
    public int NewUsersThisMonth { get; set; }
    public List<DailyStatDto> DailyStats { get; set; } = new();
    public List<AdminUserListDto> RecentUsers { get; set; } = new();
    public List<AdminGameListDto> RecentGames { get; set; } = new();
}

public class DailyStatDto
{
    public DateTime Date { get; set; }
    public int GamesPlayed { get; set; }
    public int NewUsers { get; set; }
}

public class AdminGameListDto
{
    public Guid Id { get; set; }
    public string RoomCode { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public int TotalTurns { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? FinishedAt { get; set; }
    public List<string> PlayerUsernames { get; set; } = new();
    public string? WinnerUsername { get; set; }
}

public class PagedResultDto<T>
{
    public List<T> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
    public bool HasNextPage => Page < TotalPages;
    public bool HasPreviousPage => Page > 1;
}

public class UserFilterDto
{
    public string? Search { get; set; }
    public string? Role { get; set; }
    public string? Status { get; set; }
    public string? SortBy { get; set; } = "CreatedAt";
    public string? SortOrder { get; set; } = "desc";
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public class GameFilterDto
{
    public string? Search { get; set; }
    public string? Status { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public string? SortBy { get; set; } = "CreatedAt";
    public string? SortOrder { get; set; } = "desc";
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public class ApiResponseDto<T>
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public T? Data { get; set; }
    public List<string>? Errors { get; set; }

    public static ApiResponseDto<T> Ok(T data, string? message = null) =>
        new() { Success = true, Data = data, Message = message };

    public static ApiResponseDto<T> Fail(string message, List<string>? errors = null) =>
        new() { Success = false, Message = message, Errors = errors };
}
