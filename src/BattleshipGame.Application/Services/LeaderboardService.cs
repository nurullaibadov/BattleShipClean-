using BattleshipGame.Application.DTOs.Admin;
using BattleshipGame.Application.DTOs.Game;
using BattleshipGame.Application.Interfaces;
using BattleshipGame.Domain.Interfaces;

namespace BattleshipGame.Application.Services;

public class LeaderboardService : ILeaderboardService
{
    private readonly IUnitOfWork _uow;

    public LeaderboardService(IUnitOfWork uow) => _uow = uow;

    public async Task<PagedResultDto<LeaderboardDto>> GetLeaderboardAsync(int page, int pageSize)
    {
        var topPlayers = await _uow.Users.GetTopPlayersByRatingAsync(1000);
        var playerList = topPlayers.Where(u => !u.IsDeleted).ToList();
        var total = playerList.Count;

        var paged = playerList
            .OrderByDescending(u => u.Rating)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select((u, i) => new LeaderboardDto
            {
                Rank = (page - 1) * pageSize + i + 1,
                UserId = u.Id,
                Username = u.Username,
                AvatarUrl = u.AvatarUrl,
                Rating = u.Rating,
                TotalGames = u.TotalGames,
                TotalWins = u.TotalWins,
                WinRate = u.TotalGames > 0 ? Math.Round((double)u.TotalWins / u.TotalGames * 100, 2) : 0
            }).ToList();

        return new PagedResultDto<LeaderboardDto>
        {
            Items = paged,
            TotalCount = total,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<LeaderboardDto?> GetUserRankAsync(Guid userId)
    {
        var allPlayers = await _uow.Users.GetTopPlayersByRatingAsync(1000);
        var sortedPlayers = allPlayers.Where(u => !u.IsDeleted).OrderByDescending(u => u.Rating).ToList();
        var user = sortedPlayers.FirstOrDefault(u => u.Id == userId);
        if (user == null) return null;

        var rank = sortedPlayers.IndexOf(user) + 1;
        return new LeaderboardDto
        {
            Rank = rank,
            UserId = user.Id,
            Username = user.Username,
            AvatarUrl = user.AvatarUrl,
            Rating = user.Rating,
            TotalGames = user.TotalGames,
            TotalWins = user.TotalWins,
            WinRate = user.TotalGames > 0 ? Math.Round((double)user.TotalWins / user.TotalGames * 100, 2) : 0
        };
    }

    public Task RefreshLeaderboardAsync() => Task.CompletedTask;
}
