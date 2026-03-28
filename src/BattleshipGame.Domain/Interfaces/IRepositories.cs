using System.Linq.Expressions;
using BattleshipGame.Domain.Common;

namespace BattleshipGame.Domain.Interfaces;

public interface IGenericRepository<T> where T : BaseEntity
{
    Task<T?> GetByIdAsync(Guid id);
    Task<IEnumerable<T>> GetAllAsync();
    Task<IEnumerable<T>> FindAsync(Expression<Func<T, bool>> predicate);
    Task<T?> FirstOrDefaultAsync(Expression<Func<T, bool>> predicate);
    Task<bool> ExistsAsync(Expression<Func<T, bool>> predicate);
    Task<int> CountAsync(Expression<Func<T, bool>>? predicate = null);
    Task<T> AddAsync(T entity);
    Task<IEnumerable<T>> AddRangeAsync(IEnumerable<T> entities);
    Task UpdateAsync(T entity);
    Task DeleteAsync(T entity);
    Task SoftDeleteAsync(T entity);
    IQueryable<T> Query();
}

public interface IUserRepository : IGenericRepository<Entities.User>
{
    Task<Entities.User?> GetByEmailAsync(string email);
    Task<Entities.User?> GetByUsernameAsync(string username);
    Task<Entities.User?> GetByRefreshTokenAsync(string refreshToken);
    Task<Entities.User?> GetByResetTokenAsync(string token);
    Task<IEnumerable<Entities.User>> GetTopPlayersByRatingAsync(int count);
    Task<bool> IsEmailTakenAsync(string email, Guid? excludeId = null);
    Task<bool> IsUsernameTakenAsync(string username, Guid? excludeId = null);
}

public interface IGameRepository : IGenericRepository<Entities.Game>
{
    Task<Entities.Game?> GetByRoomCodeAsync(string roomCode);
    Task<Entities.Game?> GetWithPlayersAsync(Guid gameId);
    Task<Entities.Game?> GetFullGameAsync(Guid gameId);
    Task<IEnumerable<Entities.Game>> GetActiveGamesAsync();
    Task<IEnumerable<Entities.Game>> GetUserGamesAsync(Guid userId, int page, int pageSize);
    Task<IEnumerable<Entities.Game>> GetWaitingGamesAsync();
    Task<string> GenerateUniqueRoomCodeAsync();
}

public interface IGamePlayerRepository : IGenericRepository<Entities.GamePlayer>
{
    Task<Entities.GamePlayer?> GetWithBoardAsync(Guid gamePlayerId);
    Task<Entities.GamePlayer?> GetByGameAndUserAsync(Guid gameId, Guid userId);
}

public interface IShipRepository : IGenericRepository<Entities.Ship>
{
    Task<IEnumerable<Entities.Ship>> GetByGamePlayerAsync(Guid gamePlayerId);
    Task DeleteByGamePlayerAsync(Guid gamePlayerId);
}

public interface ICellRepository : IGenericRepository<Entities.Cell>
{
    Task<IEnumerable<Entities.Cell>> GetBoardAsync(Guid gamePlayerId);
    Task<Entities.Cell?> GetCellAsync(Guid gamePlayerId, int row, int col);
    Task DeleteBoardAsync(Guid gamePlayerId);
    Task BulkInsertAsync(IEnumerable<Entities.Cell> cells);
}

public interface IGameTurnRepository : IGenericRepository<Entities.GameTurn>
{
    Task<IEnumerable<Entities.GameTurn>> GetGameTurnsAsync(Guid gameId);
    Task<int> GetTurnCountAsync(Guid gameId);
}

public interface ILeaderboardRepository : IGenericRepository<Entities.Leaderboard>
{
    Task<IEnumerable<Entities.Leaderboard>> GetTopPlayersAsync(int count, int page, int pageSize);
    Task<Entities.Leaderboard?> GetByUserAsync(Guid userId);
    Task RefreshLeaderboardAsync();
}

public interface IUnitOfWork : IDisposable
{
    IUserRepository Users { get; }
    IGameRepository Games { get; }
    IGamePlayerRepository GamePlayers { get; }
    IShipRepository Ships { get; }
    ICellRepository Cells { get; }
    IGameTurnRepository GameTurns { get; }
    ILeaderboardRepository Leaderboard { get; }
    Task<int> SaveChangesAsync();
    Task BeginTransactionAsync();
    Task CommitTransactionAsync();
    Task RollbackTransactionAsync();
}
