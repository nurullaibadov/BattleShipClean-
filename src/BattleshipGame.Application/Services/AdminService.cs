using BattleshipGame.Application.DTOs.Admin;
using BattleshipGame.Application.DTOs.Auth;
using BattleshipGame.Application.DTOs.Game;
using BattleshipGame.Application.Interfaces;
using BattleshipGame.Domain.Entities;
using BattleshipGame.Domain.Enums;
using BattleshipGame.Domain.Interfaces;

namespace BattleshipGame.Application.Services;

public class AdminService : IAdminService
{
    private readonly IUnitOfWork _uow;
    private readonly IPasswordService _passwordService;
    private readonly IEmailService _emailService;

    public AdminService(IUnitOfWork uow, IPasswordService passwordService, IEmailService emailService)
    {
        _uow = uow;
        _passwordService = passwordService;
        _emailService = emailService;
    }

    public async Task<DashboardStatsDto> GetDashboardStatsAsync()
    {
        var now = DateTime.UtcNow;
        var todayStart = now.Date;
        var weekStart = now.AddDays(-7).Date;
        var monthStart = now.AddDays(-30).Date;

        var allUsers = await _uow.Users.GetAllAsync();
        var userList = allUsers.Where(u => !u.IsDeleted).ToList();
        var allGames = await _uow.Games.GetAllAsync();
        var gameList = allGames.ToList();

        var dailyStats = new List<DailyStatDto>();
        for (int i = 6; i >= 0; i--)
        {
            var day = now.AddDays(-i).Date;
            dailyStats.Add(new DailyStatDto
            {
                Date = day,
                GamesPlayed = gameList.Count(g => g.CreatedAt.Date == day),
                NewUsers = userList.Count(u => u.CreatedAt.Date == day)
            });
        }

        return new DashboardStatsDto
        {
            TotalUsers = userList.Count,
            ActiveUsers = userList.Count(u => u.Status == PlayerStatus.Active),
            BannedUsers = userList.Count(u => u.Status == PlayerStatus.Banned),
            TotalGames = gameList.Count,
            ActiveGames = gameList.Count(g => g.Status == GameStatus.InProgress || g.Status == GameStatus.Waiting || g.Status == GameStatus.Setup),
            GamesToday = gameList.Count(g => g.CreatedAt.Date == todayStart),
            NewUsersToday = userList.Count(u => u.CreatedAt.Date == todayStart),
            NewUsersThisWeek = userList.Count(u => u.CreatedAt.Date >= weekStart),
            NewUsersThisMonth = userList.Count(u => u.CreatedAt.Date >= monthStart),
            DailyStats = dailyStats,
            RecentUsers = userList.OrderByDescending(u => u.CreatedAt).Take(5).Select(MapToAdminUserListDto).ToList(),
            RecentGames = gameList.OrderByDescending(g => g.CreatedAt).Take(5).Select(MapToAdminGameListDto).ToList()
        };
    }

    public async Task<PagedResultDto<AdminUserListDto>> GetUsersAsync(UserFilterDto filter)
    {
        var query = _uow.Users.Query().Where(u => !u.IsDeleted);

        if (!string.IsNullOrWhiteSpace(filter.Search))
            query = query.Where(u => u.Username.Contains(filter.Search) || u.Email.Contains(filter.Search) ||
                (u.FirstName != null && u.FirstName.Contains(filter.Search)));

        if (!string.IsNullOrWhiteSpace(filter.Role) && Enum.TryParse<UserRole>(filter.Role, out var role))
            query = query.Where(u => u.Role == role);

        if (!string.IsNullOrWhiteSpace(filter.Status) && Enum.TryParse<PlayerStatus>(filter.Status, out var status))
            query = query.Where(u => u.Status == status);

        var totalCount = query.Count();

        query = filter.SortBy?.ToLower() switch
        {
            "username" => filter.SortOrder == "asc" ? query.OrderBy(u => u.Username) : query.OrderByDescending(u => u.Username),
            "rating" => filter.SortOrder == "asc" ? query.OrderBy(u => u.Rating) : query.OrderByDescending(u => u.Rating),
            "totalgames" => filter.SortOrder == "asc" ? query.OrderBy(u => u.TotalGames) : query.OrderByDescending(u => u.TotalGames),
            _ => filter.SortOrder == "asc" ? query.OrderBy(u => u.CreatedAt) : query.OrderByDescending(u => u.CreatedAt)
        };

        var items = query.Skip((filter.Page - 1) * filter.PageSize).Take(filter.PageSize).ToList();

        return new PagedResultDto<AdminUserListDto>
        {
            Items = items.Select(MapToAdminUserListDto).ToList(),
            TotalCount = totalCount,
            Page = filter.Page,
            PageSize = filter.PageSize
        };
    }

    public async Task<AdminUserListDto> GetUserByIdAsync(Guid userId)
    {
        var user = await _uow.Users.GetByIdAsync(userId)
            ?? throw new KeyNotFoundException("User not found.");
        return MapToAdminUserListDto(user);
    }

    public async Task<AdminUserListDto> UpdateUserRoleAsync(Guid userId, UpdateUserRoleDto dto)
    {
        var user = await _uow.Users.GetByIdAsync(userId)
            ?? throw new KeyNotFoundException("User not found.");

        user.Role = dto.Role;
        user.UpdatedAt = DateTime.UtcNow;
        await _uow.Users.UpdateAsync(user);
        await _uow.SaveChangesAsync();
        return MapToAdminUserListDto(user);
    }

    public async Task<AdminUserListDto> BanUserAsync(Guid adminId, Guid userId, BanUserDto dto)
    {
        var user = await _uow.Users.GetByIdAsync(userId)
            ?? throw new KeyNotFoundException("User not found.");

        if (user.Role == UserRole.SuperAdmin)
            throw new InvalidOperationException("Cannot ban a SuperAdmin.");

        user.Status = PlayerStatus.Banned;
        user.BanReason = dto.Reason;
        user.BannedUntil = dto.BannedUntil;
        user.RefreshToken = null;
        user.RefreshTokenExpiry = null;
        user.UpdatedAt = DateTime.UtcNow;

        await _uow.Users.UpdateAsync(user);
        await _uow.SaveChangesAsync();

        await _emailService.SendBanNotificationAsync(user.Email, user.Username, dto.Reason, dto.BannedUntil);
        return MapToAdminUserListDto(user);
    }

    public async Task<AdminUserListDto> UnbanUserAsync(Guid userId)
    {
        var user = await _uow.Users.GetByIdAsync(userId)
            ?? throw new KeyNotFoundException("User not found.");

        user.Status = PlayerStatus.Active;
        user.BanReason = null;
        user.BannedUntil = null;
        user.UpdatedAt = DateTime.UtcNow;

        await _uow.Users.UpdateAsync(user);
        await _uow.SaveChangesAsync();
        return MapToAdminUserListDto(user);
    }

    public async Task DeleteUserAsync(Guid userId)
    {
        var user = await _uow.Users.GetByIdAsync(userId)
            ?? throw new KeyNotFoundException("User not found.");

        if (user.Role == UserRole.SuperAdmin)
            throw new InvalidOperationException("Cannot delete a SuperAdmin.");

        await _uow.Users.SoftDeleteAsync(user);
        await _uow.SaveChangesAsync();
    }

    public async Task<AdminUserListDto> CreateUserAsync(AdminCreateUserDto dto)
    {
        if (await _uow.Users.IsEmailTakenAsync(dto.Email))
            throw new InvalidOperationException("Email already registered.");
        if (await _uow.Users.IsUsernameTakenAsync(dto.Username))
            throw new InvalidOperationException("Username already taken.");

        var user = new User
        {
            Username = dto.Username,
            Email = dto.Email.ToLower(),
            PasswordHash = _passwordService.HashPassword(dto.Password),
            Role = dto.Role,
            Status = PlayerStatus.Active,
            IsEmailVerified = true
        };

        await _uow.Users.AddAsync(user);
        await _uow.SaveChangesAsync();
        return MapToAdminUserListDto(user);
    }

    public async Task<PagedResultDto<AdminGameListDto>> GetGamesAsync(GameFilterDto filter)
    {
        var query = _uow.Games.Query();

        if (!string.IsNullOrWhiteSpace(filter.Search))
            query = query.Where(g => g.RoomCode.Contains(filter.Search));

        if (!string.IsNullOrWhiteSpace(filter.Status) && Enum.TryParse<GameStatus>(filter.Status, out var status))
            query = query.Where(g => g.Status == status);

        if (filter.From.HasValue) query = query.Where(g => g.CreatedAt >= filter.From.Value);
        if (filter.To.HasValue) query = query.Where(g => g.CreatedAt <= filter.To.Value);

        var totalCount = query.Count();

        query = filter.SortOrder == "asc"
            ? query.OrderBy(g => g.CreatedAt)
            : query.OrderByDescending(g => g.CreatedAt);

        var items = query.Skip((filter.Page - 1) * filter.PageSize).Take(filter.PageSize).ToList();

        return new PagedResultDto<AdminGameListDto>
        {
            Items = items.Select(MapToAdminGameListDto).ToList(),
            TotalCount = totalCount,
            Page = filter.Page,
            PageSize = filter.PageSize
        };
    }

    public async Task<GameDto> GetGameDetailAsync(Guid gameId)
    {
        var game = await _uow.Games.GetWithPlayersAsync(gameId)
            ?? throw new KeyNotFoundException("Game not found.");

        return new GameDto
        {
            Id = game.Id,
            RoomCode = game.RoomCode,
            Status = game.Status.ToString(),
            BoardSize = game.BoardSize,
            IsPrivate = game.IsPrivate,
            MaxTurnTimeSeconds = game.MaxTurnTimeSeconds,
            CurrentTurnUserId = game.CurrentTurnUserId,
            WinnerUserId = game.WinnerUserId,
            TotalTurns = game.TotalTurns,
            CreatedAt = game.CreatedAt,
            StartedAt = game.StartedAt,
            FinishedAt = game.FinishedAt,
            Players = game.GamePlayers.Select(p => new GamePlayerDto
            {
                Id = p.Id,
                UserId = p.UserId,
                Username = p.User?.Username ?? "Unknown",
                AvatarUrl = p.User?.AvatarUrl,
                PlayerNumber = p.PlayerNumber,
                IsReady = p.IsReady,
                HasPlacedShips = p.HasPlacedShips,
                Result = p.Result?.ToString(),
                Rating = p.User?.Rating ?? 0
            }).ToList()
        };
    }

    public async Task<bool> ForceEndGameAsync(Guid gameId, Guid adminId)
    {
        var game = await _uow.Games.GetByIdAsync(gameId)
            ?? throw new KeyNotFoundException("Game not found.");

        game.Status = GameStatus.Abandoned;
        game.FinishedAt = DateTime.UtcNow;
        game.UpdatedAt = DateTime.UtcNow;
        await _uow.Games.UpdateAsync(game);
        await _uow.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteGameAsync(Guid gameId)
    {
        var game = await _uow.Games.GetByIdAsync(gameId)
            ?? throw new KeyNotFoundException("Game not found.");
        await _uow.Games.SoftDeleteAsync(game);
        await _uow.SaveChangesAsync();
        return true;
    }

    private static AdminUserListDto MapToAdminUserListDto(User u) => new()
    {
        Id = u.Id, Username = u.Username, Email = u.Email,
        FirstName = u.FirstName, LastName = u.LastName,
        Role = u.Role.ToString(), Status = u.Status.ToString(),
        IsEmailVerified = u.IsEmailVerified, Rating = u.Rating,
        TotalGames = u.TotalGames, TotalWins = u.TotalWins,
        CreatedAt = u.CreatedAt, LastLoginAt = u.LastLoginAt,
        BanReason = u.BanReason, BannedUntil = u.BannedUntil
    };

    private static AdminGameListDto MapToAdminGameListDto(Game g) => new()
    {
        Id = g.Id, RoomCode = g.RoomCode, Status = g.Status.ToString(),
        TotalTurns = g.TotalTurns, CreatedAt = g.CreatedAt,
        StartedAt = g.StartedAt, FinishedAt = g.FinishedAt,
        PlayerUsernames = g.GamePlayers?.Select(p => p.User?.Username ?? "Unknown").ToList() ?? new()
    };
}
