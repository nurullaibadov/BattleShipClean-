using BattleshipGame.Domain.Common;

namespace BattleshipGame.Domain.Entities;

public class FriendRequest : BaseEntity
{
    public Guid SenderId { get; set; }
    public Guid ReceiverId { get; set; }
    public bool IsAccepted { get; set; } = false;
    public bool IsRejected { get; set; } = false;
    public DateTime? RespondedAt { get; set; }

    // Navigation
    public User Sender { get; set; } = null!;
    public User Receiver { get; set; } = null!;
}

public class ChatMessage : BaseEntity
{
    public Guid GameId { get; set; }
    public Guid SenderId { get; set; }
    public string Message { get; set; } = string.Empty;
    public bool IsSystem { get; set; } = false;
}

public class Leaderboard : BaseEntity
{
    public Guid UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public int Rating { get; set; }
    public int TotalGames { get; set; }
    public int TotalWins { get; set; }
    public double WinRate { get; set; }
    public int Rank { get; set; }
    public DateTime LastUpdated { get; set; } = DateTime.UtcNow;

    // Navigation
    public User User { get; set; } = null!;
}

public class AuditLog : BaseEntity
{
    public Guid? UserId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public string? EntityId { get; set; }
    public string? OldValues { get; set; }
    public string? NewValues { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
}
