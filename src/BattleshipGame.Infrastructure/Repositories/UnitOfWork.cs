using BattleshipGame.Domain.Interfaces;
using BattleshipGame.Infrastructure.Data;
using BattleshipGame.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore.Storage;

namespace BattleshipGame.Infrastructure.Repositories;

public class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _context;
    private IDbContextTransaction? _transaction;

    public IUserRepository Users { get; }
    public IGameRepository Games { get; }
    public IGamePlayerRepository GamePlayers { get; }
    public IShipRepository Ships { get; }
    public ICellRepository Cells { get; }
    public IGameTurnRepository GameTurns { get; }
    public ILeaderboardRepository Leaderboard { get; }

    public UnitOfWork(AppDbContext context)
    {
        _context = context;
        Users = new UserRepository(context);
        Games = new GameRepository(context);
        GamePlayers = new GamePlayerRepository(context);
        Ships = new ShipRepository(context);
        Cells = new CellRepository(context);
        GameTurns = new GameTurnRepository(context);
        Leaderboard = new LeaderboardRepository(context);
    }

    public async Task<int> SaveChangesAsync() => await _context.SaveChangesAsync();

    public async Task BeginTransactionAsync() =>
        _transaction = await _context.Database.BeginTransactionAsync();

    public async Task CommitTransactionAsync()
    {
        if (_transaction != null)
        {
            await _transaction.CommitAsync();
            await _transaction.DisposeAsync();
            _transaction = null;
        }
    }

    public async Task RollbackTransactionAsync()
    {
        if (_transaction != null)
        {
            await _transaction.RollbackAsync();
            await _transaction.DisposeAsync();
            _transaction = null;
        }
    }

    public void Dispose()
    {
        _transaction?.Dispose();
        _context.Dispose();
    }
}
