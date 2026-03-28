using BattleshipGame.Domain.Common;
using BattleshipGame.Domain.Enums;

namespace BattleshipGame.Domain.Entities;

public class Game : BaseEntity
{
    public string RoomCode { get; set; } = string.Empty;
    public GameStatus Status { get; set; } = GameStatus.Waiting;
    public int BoardSize { get; set; } = 10;
    public bool IsPrivate { get; set; } = false;
    public string? Password { get; set; }
    public int MaxTurnTimeSeconds { get; set; } = 60;
    public Guid? WinnerUserId { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? FinishedAt { get; set; }
    public int TotalTurns { get; set; } = 0;
    public Guid? CurrentTurnUserId { get; set; }

    // Navigation
    public ICollection<GamePlayer> GamePlayers { get; set; } = new List<GamePlayer>();
    public ICollection<GameTurn> Turns { get; set; } = new List<GameTurn>();
}

public class GamePlayer : BaseEntity
{
    public Guid GameId { get; set; }
    public Guid UserId { get; set; }
    public int PlayerNumber { get; set; } // 1 or 2
    public bool IsReady { get; set; } = false;
    public bool HasPlacedShips { get; set; } = false;
    public GameResult? Result { get; set; }
    public int? RatingChange { get; set; }

    // Navigation
    public Game Game { get; set; } = null!;
    public User User { get; set; } = null!;
    public ICollection<Ship> Ships { get; set; } = new List<Ship>();
    public ICollection<Cell> Board { get; set; } = new List<Cell>();
}

public class Ship : BaseEntity
{
    public Guid GamePlayerId { get; set; }
    public ShipType Type { get; set; }
    public int Size { get; set; }
    public int StartRow { get; set; }
    public int StartCol { get; set; }
    public ShipOrientation Orientation { get; set; }
    public bool IsSunk { get; set; } = false;
    public int HitsReceived { get; set; } = 0;
    public string Name { get; set; } = string.Empty;

    // Navigation
    public GamePlayer GamePlayer { get; set; } = null!;
}

public class Cell : BaseEntity
{
    public Guid GamePlayerId { get; set; }
    public int Row { get; set; }
    public int Col { get; set; }
    public CellState State { get; set; } = CellState.Empty;
    public Guid? ShipId { get; set; }

    // Navigation
    public GamePlayer GamePlayer { get; set; } = null!;
    public Ship? Ship { get; set; }
}

public class GameTurn : BaseEntity
{
    public Guid GameId { get; set; }
    public Guid AttackerUserId { get; set; }
    public Guid TargetUserId { get; set; }
    public int Row { get; set; }
    public int Col { get; set; }
    public TurnResult Result { get; set; }
    public int TurnNumber { get; set; }
    public Guid? ShipSunkId { get; set; }

    // Navigation
    public Game Game { get; set; } = null!;
}
