using System.ComponentModel.DataAnnotations;
using BattleshipGame.Domain.Enums;

namespace BattleshipGame.Application.DTOs.Game;

public class CreateGameDto
{
    public bool IsPrivate { get; set; } = false;
    public string? Password { get; set; }
    public int BoardSize { get; set; } = 10;
    public int MaxTurnTimeSeconds { get; set; } = 60;
}

public class JoinGameDto
{
    [Required]
    public string RoomCode { get; set; } = string.Empty;
    public string? Password { get; set; }
}

public class PlaceShipDto
{
    [Required]
    public ShipType ShipType { get; set; }

    [Required, Range(0, 9)]
    public int StartRow { get; set; }

    [Required, Range(0, 9)]
    public int StartCol { get; set; }

    [Required]
    public ShipOrientation Orientation { get; set; }
}

public class PlaceShipsDto
{
    [Required, MinLength(5), MaxLength(5)]
    public List<PlaceShipDto> Ships { get; set; } = new();
}

public class FireShotDto
{
    [Required, Range(0, 9)]
    public int Row { get; set; }

    [Required, Range(0, 9)]
    public int Col { get; set; }
}

public class GameDto
{
    public Guid Id { get; set; }
    public string RoomCode { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public int BoardSize { get; set; }
    public bool IsPrivate { get; set; }
    public int MaxTurnTimeSeconds { get; set; }
    public Guid? CurrentTurnUserId { get; set; }
    public Guid? WinnerUserId { get; set; }
    public int TotalTurns { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? FinishedAt { get; set; }
    public List<GamePlayerDto> Players { get; set; } = new();
}

public class GamePlayerDto
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string? AvatarUrl { get; set; }
    public int PlayerNumber { get; set; }
    public bool IsReady { get; set; }
    public bool HasPlacedShips { get; set; }
    public string? Result { get; set; }
    public int Rating { get; set; }
}

public class BoardDto
{
    public Guid GamePlayerId { get; set; }
    public Guid UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public List<List<CellDto>> Grid { get; set; } = new();
    public List<ShipDto> Ships { get; set; } = new();
}

public class CellDto
{
    public int Row { get; set; }
    public int Col { get; set; }
    public string State { get; set; } = string.Empty;
    public bool HasShip { get; set; }
}

public class ShipDto
{
    public Guid Id { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int Size { get; set; }
    public int StartRow { get; set; }
    public int StartCol { get; set; }
    public string Orientation { get; set; } = string.Empty;
    public bool IsSunk { get; set; }
    public int HitsReceived { get; set; }
}

public class FireResultDto
{
    public int Row { get; set; }
    public int Col { get; set; }
    public string Result { get; set; } = string.Empty;
    public string? ShipSunkName { get; set; }
    public bool IsGameOver { get; set; }
    public Guid? WinnerUserId { get; set; }
    public int TurnNumber { get; set; }
}

public class GameTurnDto
{
    public int TurnNumber { get; set; }
    public Guid AttackerUserId { get; set; }
    public string AttackerUsername { get; set; } = string.Empty;
    public int Row { get; set; }
    public int Col { get; set; }
    public string Result { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class GameListDto
{
    public Guid Id { get; set; }
    public string RoomCode { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public bool IsPrivate { get; set; }
    public int PlayerCount { get; set; }
    public int BoardSize { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<string> PlayerUsernames { get; set; } = new();
}

public class GameStatsDto
{
    public Guid GameId { get; set; }
    public int TotalTurns { get; set; }
    public string? WinnerUsername { get; set; }
    public TimeSpan? Duration { get; set; }
    public List<PlayerStatsDto> PlayerStats { get; set; } = new();
}

public class PlayerStatsDto
{
    public string Username { get; set; } = string.Empty;
    public int ShotsHit { get; set; }
    public int ShotsMissed { get; set; }
    public int ShipsSunk { get; set; }
    public double Accuracy { get; set; }
    public string? Result { get; set; }
    public int? RatingChange { get; set; }
}

public class ChatMessageDto
{
    public string Message { get; set; } = string.Empty;
}

public class ChatMessageResponseDto
{
    public Guid Id { get; set; }
    public Guid GameId { get; set; }
    public Guid SenderId { get; set; }
    public string SenderUsername { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public bool IsSystem { get; set; }
    public DateTime SentAt { get; set; }
}

public class LeaderboardDto
{
    public int Rank { get; set; }
    public Guid UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string? AvatarUrl { get; set; }
    public int Rating { get; set; }
    public int TotalGames { get; set; }
    public int TotalWins { get; set; }
    public double WinRate { get; set; }
}
