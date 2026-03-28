using BattleshipGame.Domain.Entities;
using BattleshipGame.Domain.Enums;
using BattleshipGame.Domain.Interfaces;
using BattleshipGame.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace BattleshipGame.Infrastructure.Repositories;

public class UserRepository : GenericRepository<User>, IUserRepository
{
    public UserRepository(AppDbContext ctx) : base(ctx) { }

    public async Task<User?> GetByEmailAsync(string email) =>
        await _dbSet.FirstOrDefaultAsync(u => u.Email.ToLower() == email.ToLower());

    public async Task<User?> GetByUsernameAsync(string username) =>
        await _dbSet.FirstOrDefaultAsync(u => u.Username.ToLower() == username.ToLower());

    public async Task<User?> GetByRefreshTokenAsync(string refreshToken) =>
        await _dbSet.FirstOrDefaultAsync(u => u.RefreshToken == refreshToken);

    public async Task<User?> GetByResetTokenAsync(string token) =>
        await _dbSet.FirstOrDefaultAsync(u => u.PasswordResetToken == token);

    public async Task<IEnumerable<User>> GetTopPlayersByRatingAsync(int count) =>
        await _dbSet.OrderByDescending(u => u.Rating).Take(count).ToListAsync();

    public async Task<bool> IsEmailTakenAsync(string email, Guid? excludeId = null)
    {
        var q = _dbSet.Where(u => u.Email.ToLower() == email.ToLower());
        if (excludeId.HasValue) q = q.Where(u => u.Id != excludeId.Value);
        return await q.AnyAsync();
    }

    public async Task<bool> IsUsernameTakenAsync(string username, Guid? excludeId = null)
    {
        var q = _dbSet.Where(u => u.Username.ToLower() == username.ToLower());
        if (excludeId.HasValue) q = q.Where(u => u.Id != excludeId.Value);
        return await q.AnyAsync();
    }
}

public class GameRepository : GenericRepository<Game>, IGameRepository
{
    public GameRepository(AppDbContext ctx) : base(ctx) { }

    public async Task<Game?> GetByRoomCodeAsync(string roomCode) =>
        await _dbSet.Include(g => g.GamePlayers).ThenInclude(gp => gp.User)
            .FirstOrDefaultAsync(g => g.RoomCode == roomCode);

    public async Task<Game?> GetWithPlayersAsync(Guid gameId) =>
        await _dbSet.Include(g => g.GamePlayers).ThenInclude(gp => gp.User)
            .FirstOrDefaultAsync(g => g.Id == gameId);

    public async Task<Game?> GetFullGameAsync(Guid gameId) =>
        await _dbSet
            .Include(g => g.GamePlayers).ThenInclude(gp => gp.User)
            .Include(g => g.GamePlayers).ThenInclude(gp => gp.Ships)
            .Include(g => g.GamePlayers).ThenInclude(gp => gp.Board)
            .FirstOrDefaultAsync(g => g.Id == gameId);

    public async Task<IEnumerable<Game>> GetActiveGamesAsync() =>
        await _dbSet.Include(g => g.GamePlayers).ThenInclude(gp => gp.User)
            .Where(g => g.Status == GameStatus.InProgress || g.Status == GameStatus.Setup)
            .ToListAsync();

    public async Task<IEnumerable<Game>> GetUserGamesAsync(Guid userId, int page, int pageSize) =>
        await _dbSet.Include(g => g.GamePlayers).ThenInclude(gp => gp.User)
            .Where(g => g.GamePlayers.Any(p => p.UserId == userId))
            .OrderByDescending(g => g.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync();

    public async Task<IEnumerable<Game>> GetWaitingGamesAsync() =>
        await _dbSet.Include(g => g.GamePlayers).ThenInclude(gp => gp.User)
            .Where(g => g.Status == GameStatus.Waiting && !g.IsPrivate)
            .OrderByDescending(g => g.CreatedAt)
            .ToListAsync();

    public async Task<string> GenerateUniqueRoomCodeAsync()
    {
        string code;
        do
        {
            code = Guid.NewGuid().ToString("N")[..6].ToUpper();
        } while (await _dbSet.AnyAsync(g => g.RoomCode == code));
        return code;
    }
}

public class GamePlayerRepository : GenericRepository<GamePlayer>, IGamePlayerRepository
{
    public GamePlayerRepository(AppDbContext ctx) : base(ctx) { }

    public async Task<GamePlayer?> GetWithBoardAsync(Guid gamePlayerId) =>
        await _dbSet.Include(gp => gp.Ships).Include(gp => gp.Board)
            .FirstOrDefaultAsync(gp => gp.Id == gamePlayerId);

    public async Task<GamePlayer?> GetByGameAndUserAsync(Guid gameId, Guid userId) =>
        await _dbSet.FirstOrDefaultAsync(gp => gp.GameId == gameId && gp.UserId == userId);
}

public class ShipRepository : GenericRepository<Ship>, IShipRepository
{
    public ShipRepository(AppDbContext ctx) : base(ctx) { }

    public async Task<IEnumerable<Ship>> GetByGamePlayerAsync(Guid gamePlayerId) =>
        await _dbSet.Where(s => s.GamePlayerId == gamePlayerId).ToListAsync();

    public async Task DeleteByGamePlayerAsync(Guid gamePlayerId)
    {
        var ships = await _dbSet.Where(s => s.GamePlayerId == gamePlayerId).ToListAsync();
        _dbSet.RemoveRange(ships);
    }
}

public class CellRepository : GenericRepository<Cell>, ICellRepository
{
    public CellRepository(AppDbContext ctx) : base(ctx) { }

    public async Task<IEnumerable<Cell>> GetBoardAsync(Guid gamePlayerId) =>
        await _dbSet.Where(c => c.GamePlayerId == gamePlayerId).OrderBy(c => c.Row).ThenBy(c => c.Col).ToListAsync();

    public async Task<Cell?> GetCellAsync(Guid gamePlayerId, int row, int col) =>
        await _dbSet.FirstOrDefaultAsync(c => c.GamePlayerId == gamePlayerId && c.Row == row && c.Col == col);

    public async Task DeleteBoardAsync(Guid gamePlayerId)
    {
        var cells = await _dbSet.Where(c => c.GamePlayerId == gamePlayerId).ToListAsync();
        _dbSet.RemoveRange(cells);
    }

    public async Task BulkInsertAsync(IEnumerable<Cell> cells)
    {
        await _dbSet.AddRangeAsync(cells);
    }
}

public class GameTurnRepository : GenericRepository<GameTurn>, IGameTurnRepository
{
    public GameTurnRepository(AppDbContext ctx) : base(ctx) { }

    public async Task<IEnumerable<GameTurn>> GetGameTurnsAsync(Guid gameId) =>
        await _dbSet.Where(t => t.GameId == gameId).OrderBy(t => t.TurnNumber).ToListAsync();

    public async Task<int> GetTurnCountAsync(Guid gameId) =>
        await _dbSet.CountAsync(t => t.GameId == gameId);
}

public class LeaderboardRepository : GenericRepository<Leaderboard>, ILeaderboardRepository
{
    public LeaderboardRepository(AppDbContext ctx) : base(ctx) { }

    public async Task<IEnumerable<Leaderboard>> GetTopPlayersAsync(int count, int page, int pageSize) =>
        await _dbSet.Include(l => l.User)
            .OrderByDescending(l => l.Rating)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync();

    public async Task<Leaderboard?> GetByUserAsync(Guid userId) =>
        await _dbSet.FirstOrDefaultAsync(l => l.UserId == userId);

    public Task RefreshLeaderboardAsync() => Task.CompletedTask;
}
