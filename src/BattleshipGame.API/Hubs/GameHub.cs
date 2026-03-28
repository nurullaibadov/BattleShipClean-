using System.Security.Claims;
using BattleshipGame.Application.DTOs.Game;
using BattleshipGame.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace BattleshipGame.API.Hubs;

[Authorize]
public class GameHub : Hub
{
    private readonly IGameService _gameService;
    private readonly ILogger<GameHub> _logger;

    // connectionId -> (userId, gameId)
    private static readonly Dictionary<string, (Guid UserId, Guid GameId)> _connections = new();

    public GameHub(IGameService gameService, ILogger<GameHub> logger)
    {
        _gameService = gameService;
        _logger = logger;
    }

    private Guid CurrentUserId => Guid.Parse(
        Context.User?.FindFirstValue("uid") ?? Context.User?.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private string CurrentUsername =>
        Context.User?.FindFirstValue("username") ?? Context.User?.FindFirstValue(ClaimTypes.Name) ?? "Unknown";

    public override async Task OnConnectedAsync()
    {
        _logger.LogInformation("User {UserId} connected: {ConnectionId}", CurrentUserId, Context.ConnectionId);
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        if (_connections.TryGetValue(Context.ConnectionId, out var info))
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, info.GameId.ToString());
            _connections.Remove(Context.ConnectionId);
            await Clients.Group(info.GameId.ToString()).SendAsync("PlayerDisconnected", new
            {
                UserId = info.UserId,
                Message = $"{CurrentUsername} disconnected."
            });
        }
        _logger.LogInformation("User {UserId} disconnected", CurrentUserId);
        await base.OnDisconnectedAsync(exception);
    }

    /// <summary>Join a game room SignalR group</summary>
    public async Task JoinGameRoom(Guid gameId)
    {
        var groupName = gameId.ToString();
        await Groups.AddToGroupAsync(Context.ConnectionId, groupName);
        _connections[Context.ConnectionId] = (CurrentUserId, gameId);

        await Clients.Group(groupName).SendAsync("PlayerJoined", new
        {
            UserId = CurrentUserId,
            Username = CurrentUsername,
            Message = $"{CurrentUsername} joined the room."
        });

        _logger.LogInformation("User {UserId} joined game room {GameId}", CurrentUserId, gameId);
    }

    /// <summary>Leave a game room SignalR group</summary>
    public async Task LeaveGameRoom(Guid gameId)
    {
        var groupName = gameId.ToString();
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupName);
        _connections.Remove(Context.ConnectionId);

        await Clients.Group(groupName).SendAsync("PlayerLeft", new
        {
            UserId = CurrentUserId,
            Username = CurrentUsername,
            Message = $"{CurrentUsername} left the room."
        });
    }

    /// <summary>Player placed ships — notify opponent setup is done</summary>
    public async Task NotifyShipsPlaced(Guid gameId)
    {
        await Clients.OthersInGroup(gameId.ToString()).SendAsync("OpponentShipsPlaced", new
        {
            UserId = CurrentUserId,
            Username = CurrentUsername
        });
    }

    /// <summary>Player is ready — notify opponent</summary>
    public async Task NotifyReady(Guid gameId)
    {
        await Clients.OthersInGroup(gameId.ToString()).SendAsync("OpponentReady", new
        {
            UserId = CurrentUserId,
            Username = CurrentUsername
        });
    }

    /// <summary>Notify all players in room of a shot result</summary>
    public async Task BroadcastShotResult(Guid gameId, FireResultDto result)
    {
        await Clients.Group(gameId.ToString()).SendAsync("ShotFired", new
        {
            ShooterId = CurrentUserId,
            ShooterUsername = CurrentUsername,
            Result = result
        });

        if (result.IsGameOver)
        {
            await Clients.Group(gameId.ToString()).SendAsync("GameOver", new
            {
                WinnerUserId = result.WinnerUserId,
                WinnerUsername = CurrentUsername
            });
        }
    }

    /// <summary>Send a chat message to all players in the room</summary>
    public async Task SendChatMessage(Guid gameId, string message)
    {
        if (string.IsNullOrWhiteSpace(message) || message.Length > 500) return;

        await Clients.Group(gameId.ToString()).SendAsync("ChatMessage", new ChatMessageResponseDto
        {
            Id = Guid.NewGuid(),
            GameId = gameId,
            SenderId = CurrentUserId,
            SenderUsername = CurrentUsername,
            Message = message.Trim(),
            IsSystem = false,
            SentAt = DateTime.UtcNow
        });
    }

    /// <summary>Notify opponents of turn timeout</summary>
    public async Task NotifyTurnTimeout(Guid gameId, Guid timedOutUserId)
    {
        await Clients.Group(gameId.ToString()).SendAsync("TurnTimeout", new
        {
            TimedOutUserId = timedOutUserId
        });
    }

    /// <summary>Ping-pong for keep-alive</summary>
    public async Task Ping() =>
        await Clients.Caller.SendAsync("Pong", DateTime.UtcNow);
}
