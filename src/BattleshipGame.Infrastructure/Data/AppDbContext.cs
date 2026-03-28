using BattleshipGame.Domain.Entities;
using BattleshipGame.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace BattleshipGame.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Game> Games => Set<Game>();
    public DbSet<GamePlayer> GamePlayers => Set<GamePlayer>();
    public DbSet<Ship> Ships => Set<Ship>();
    public DbSet<Cell> Cells => Set<Cell>();
    public DbSet<GameTurn> GameTurns => Set<GameTurn>();
    public DbSet<FriendRequest> FriendRequests => Set<FriendRequest>();
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();
    public DbSet<Leaderboard> Leaderboard => Set<Leaderboard>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        base.OnModelCreating(mb);
        mb.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        // Global query filter - soft delete
        mb.Entity<User>().HasQueryFilter(u => !u.IsDeleted);
        mb.Entity<Game>().HasQueryFilter(g => !g.IsDeleted);

        // User
        mb.Entity<User>(b =>
        {
            b.HasKey(u => u.Id);
            b.HasIndex(u => u.Email).IsUnique();
            b.HasIndex(u => u.Username).IsUnique();
            b.Property(u => u.Email).HasMaxLength(100).IsRequired();
            b.Property(u => u.Username).HasMaxLength(50).IsRequired();
            b.Property(u => u.PasswordHash).IsRequired();
            b.Property(u => u.Role).HasConversion<string>();
            b.Property(u => u.Status).HasConversion<string>();
        });

        // Game
        mb.Entity<Game>(b =>
        {
            b.HasKey(g => g.Id);
            b.HasIndex(g => g.RoomCode).IsUnique();
            b.Property(g => g.RoomCode).HasMaxLength(10).IsRequired();
            b.Property(g => g.Status).HasConversion<string>();
        });

        // GamePlayer
        mb.Entity<GamePlayer>(b =>
        {
            b.HasKey(gp => gp.Id);
            b.HasOne(gp => gp.Game).WithMany(g => g.GamePlayers).HasForeignKey(gp => gp.GameId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne(gp => gp.User).WithMany(u => u.GamePlayers).HasForeignKey(gp => gp.UserId).OnDelete(DeleteBehavior.Restrict);
            b.Property(gp => gp.Result).HasConversion<string>();
        });

        // Ship
        mb.Entity<Ship>(b =>
        {
            b.HasKey(s => s.Id);
            b.HasOne(s => s.GamePlayer).WithMany(gp => gp.Ships).HasForeignKey(s => s.GamePlayerId).OnDelete(DeleteBehavior.Cascade);
            b.Property(s => s.Type).HasConversion<string>();
            b.Property(s => s.Orientation).HasConversion<string>();
            b.Property(s => s.Name).HasMaxLength(50);
        });

        // Cell
        mb.Entity<Cell>(b =>
        {
            b.HasKey(c => c.Id);
            b.HasOne(c => c.GamePlayer).WithMany(gp => gp.Board).HasForeignKey(c => c.GamePlayerId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne(c => c.Ship).WithMany().HasForeignKey(c => c.ShipId).OnDelete(DeleteBehavior.SetNull).IsRequired(false);
            b.Property(c => c.State).HasConversion<string>();
            b.HasIndex(c => new { c.GamePlayerId, c.Row, c.Col }).IsUnique();
        });

        // GameTurn
        mb.Entity<GameTurn>(b =>
        {
            b.HasKey(t => t.Id);
            b.HasOne(t => t.Game).WithMany(g => g.Turns).HasForeignKey(t => t.GameId).OnDelete(DeleteBehavior.Cascade);
            b.Property(t => t.Result).HasConversion<string>();
        });

        // FriendRequest
        mb.Entity<FriendRequest>(b =>
        {
            b.HasKey(f => f.Id);
            b.HasOne(f => f.Sender).WithMany(u => u.SentFriendRequests).HasForeignKey(f => f.SenderId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(f => f.Receiver).WithMany(u => u.ReceivedFriendRequests).HasForeignKey(f => f.ReceiverId).OnDelete(DeleteBehavior.Restrict);
        });

        // Leaderboard
        mb.Entity<Leaderboard>(b =>
        {
            b.HasKey(l => l.Id);
            b.HasOne(l => l.User).WithMany().HasForeignKey(l => l.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        // Seed SuperAdmin
        var adminId = Guid.Parse("00000000-0000-0000-0000-000000000001");
        mb.Entity<User>().HasData(new User
        {
            Id = adminId,
            Username = "superadmin",
            Email = "admin@battleship.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@123456"),
            Role = UserRole.SuperAdmin,
            Status = PlayerStatus.Active,
            IsEmailVerified = true,
            CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        });
    }
}
