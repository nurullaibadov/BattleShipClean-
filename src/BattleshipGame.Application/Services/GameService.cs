using BattleshipGame.Application.DTOs.Game;
using BattleshipGame.Application.DTOs.Admin;
using BattleshipGame.Application.Interfaces;
using BattleshipGame.Domain.Entities;
using BattleshipGame.Domain.Enums;
using BattleshipGame.Domain.Interfaces;

namespace BattleshipGame.Application.Services;

public class GameService : IGameService
{
    private readonly IUnitOfWork _uow;
    private static readonly Dictionary<ShipType, string> ShipNames = new()
    {
        { ShipType.Carrier, "Aircraft Carrier" },
        { ShipType.Battleship, "Battleship" },
        { ShipType.Cruiser, "Cruiser" },
        { ShipType.Submarine, "Submarine" },
        { ShipType.Destroyer, "Destroyer" }
    };

    public GameService(IUnitOfWork uow) => _uow = uow;

    public async Task<GameDto> CreateGameAsync(Guid userId, CreateGameDto dto)
    {
        var user = await _uow.Users.GetByIdAsync(userId)
            ?? throw new KeyNotFoundException("User not found.");

        if (user.Status == PlayerStatus.Banned)
            throw new InvalidOperationException("Banned users cannot create games.");

        var roomCode = await _uow.Games.GenerateUniqueRoomCodeAsync();

        var game = new Game
        {
            RoomCode = roomCode,
            Status = GameStatus.Waiting,
            IsPrivate = dto.IsPrivate,
            Password = dto.Password,
            BoardSize = dto.BoardSize,
            MaxTurnTimeSeconds = dto.MaxTurnTimeSeconds
        };

        await _uow.Games.AddAsync(game);
        await _uow.SaveChangesAsync();

        var gamePlayer = new GamePlayer
        {
            GameId = game.Id,
            UserId = userId,
            PlayerNumber = 1
        };

        await _uow.GamePlayers.AddAsync(gamePlayer);
        await _uow.SaveChangesAsync();

        var fullGame = await _uow.Games.GetWithPlayersAsync(game.Id);
        return MapToGameDto(fullGame!);
    }

    public async Task<GameDto> JoinGameAsync(Guid userId, JoinGameDto dto)
    {
        var game = await _uow.Games.GetWithPlayersAsync(
            (await _uow.Games.GetByRoomCodeAsync(dto.RoomCode))?.Id ?? Guid.Empty)
            ?? throw new KeyNotFoundException("Game not found.");

        if (game.Status != GameStatus.Waiting)
            throw new InvalidOperationException("Game is not accepting players.");

        if (game.GamePlayers.Count >= 2)
            throw new InvalidOperationException("Game is full.");

        if (game.GamePlayers.Any(p => p.UserId == userId))
            throw new InvalidOperationException("You are already in this game.");

        if (game.IsPrivate && !string.IsNullOrEmpty(game.Password) && game.Password != dto.Password)
            throw new UnauthorizedAccessException("Invalid game password.");

        var gamePlayer = new GamePlayer
        {
            GameId = game.Id,
            UserId = userId,
            PlayerNumber = 2
        };

        await _uow.GamePlayers.AddAsync(gamePlayer);

        if (game.GamePlayers.Count + 1 == 2)
        {
            game.Status = GameStatus.Setup;
            game.UpdatedAt = DateTime.UtcNow;
            await _uow.Games.UpdateAsync(game);
        }

        await _uow.SaveChangesAsync();

        var fullGame = await _uow.Games.GetWithPlayersAsync(game.Id);
        return MapToGameDto(fullGame!);
    }

    public async Task<GameDto> GetGameAsync(Guid gameId, Guid requestingUserId)
    {
        var game = await _uow.Games.GetWithPlayersAsync(gameId)
            ?? throw new KeyNotFoundException("Game not found.");
        return MapToGameDto(game);
    }

    public async Task<PagedResultDto<GameListDto>> GetWaitingGamesAsync(int page, int pageSize)
    {
        var games = await _uow.Games.GetWaitingGamesAsync();
        var list = games.ToList();
        var paged = list.Skip((page - 1) * pageSize).Take(pageSize);

        return new PagedResultDto<GameListDto>
        {
            Items = paged.Select(MapToGameListDto).ToList(),
            TotalCount = list.Count,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<PagedResultDto<GameListDto>> GetUserGamesAsync(Guid userId, int page, int pageSize)
    {
        var games = await _uow.Games.GetUserGamesAsync(userId, page, pageSize);
        var allGames = await _uow.Games.GetUserGamesAsync(userId, 1, int.MaxValue);

        return new PagedResultDto<GameListDto>
        {
            Items = games.Select(MapToGameListDto).ToList(),
            TotalCount = allGames.Count(),
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<bool> LeaveGameAsync(Guid gameId, Guid userId)
    {
        var game = await _uow.Games.GetWithPlayersAsync(gameId)
            ?? throw new KeyNotFoundException("Game not found.");

        if (game.Status == GameStatus.InProgress)
            return await AbandonGameAsync(gameId, userId);

        var player = game.GamePlayers.FirstOrDefault(p => p.UserId == userId);
        if (player == null) return false;

        await _uow.GamePlayers.DeleteAsync(player);

        if (!game.GamePlayers.Any(p => p.UserId != userId))
        {
            game.Status = GameStatus.Abandoned;
            game.UpdatedAt = DateTime.UtcNow;
            await _uow.Games.UpdateAsync(game);
        }
        else
        {
            game.Status = GameStatus.Waiting;
            game.UpdatedAt = DateTime.UtcNow;
            await _uow.Games.UpdateAsync(game);
        }

        await _uow.SaveChangesAsync();
        return true;
    }

    public async Task<GameDto> PlaceShipsAsync(Guid gameId, Guid userId, PlaceShipsDto dto)
    {
        var game = await _uow.Games.GetFullGameAsync(gameId)
            ?? throw new KeyNotFoundException("Game not found.");

        if (game.Status != GameStatus.Setup)
            throw new InvalidOperationException("Game is not in setup phase.");

        var gamePlayer = game.GamePlayers.FirstOrDefault(p => p.UserId == userId)
            ?? throw new InvalidOperationException("You are not in this game.");

        ValidateShipPlacements(dto.Ships, game.BoardSize);

        // Delete existing ships and board
        await _uow.Ships.DeleteByGamePlayerAsync(gamePlayer.Id);
        await _uow.Cells.DeleteBoardAsync(gamePlayer.Id);
        await _uow.SaveChangesAsync();

        // Create board
        var cells = new List<Cell>();
        for (int r = 0; r < game.BoardSize; r++)
            for (int c = 0; c < game.BoardSize; c++)
                cells.Add(new Cell { GamePlayerId = gamePlayer.Id, Row = r, Col = c, State = CellState.Empty });

        await _uow.Cells.BulkInsertAsync(cells);

        // Place ships
        foreach (var shipDto in dto.Ships)
        {
            var ship = new Ship
            {
                GamePlayerId = gamePlayer.Id,
                Type = shipDto.ShipType,
                Size = (int)shipDto.ShipType,
                StartRow = shipDto.StartRow,
                StartCol = shipDto.StartCol,
                Orientation = shipDto.Orientation,
                Name = ShipNames[shipDto.ShipType]
            };
            await _uow.Ships.AddAsync(ship);
        }

        gamePlayer.HasPlacedShips = true;
        gamePlayer.UpdatedAt = DateTime.UtcNow;
        await _uow.GamePlayers.UpdateAsync(gamePlayer);
        await _uow.SaveChangesAsync();

        var updatedGame = await _uow.Games.GetWithPlayersAsync(gameId);
        return MapToGameDto(updatedGame!);
    }

    public async Task<GameDto> SetReadyAsync(Guid gameId, Guid userId)
    {
        var game = await _uow.Games.GetWithPlayersAsync(gameId)
            ?? throw new KeyNotFoundException("Game not found.");

        var gamePlayer = game.GamePlayers.FirstOrDefault(p => p.UserId == userId)
            ?? throw new InvalidOperationException("You are not in this game.");

        if (!gamePlayer.HasPlacedShips)
            throw new InvalidOperationException("Place your ships before marking as ready.");

        gamePlayer.IsReady = true;
        gamePlayer.UpdatedAt = DateTime.UtcNow;
        await _uow.GamePlayers.UpdateAsync(gamePlayer);

        // Check if all players ready
        if (game.GamePlayers.All(p => p.IsReady || p.UserId == userId) &&
            game.GamePlayers.Count == 2)
        {
            var otherPlayer = game.GamePlayers.First(p => p.UserId != userId);
            if (otherPlayer.IsReady)
            {
                game.Status = GameStatus.InProgress;
                game.StartedAt = DateTime.UtcNow;
                game.CurrentTurnUserId = game.GamePlayers.First(p => p.PlayerNumber == 1).UserId;
                game.UpdatedAt = DateTime.UtcNow;
                await _uow.Games.UpdateAsync(game);
            }
        }

        await _uow.SaveChangesAsync();

        var updatedGame = await _uow.Games.GetWithPlayersAsync(gameId);
        return MapToGameDto(updatedGame!);
    }

    public async Task<FireResultDto> FireShotAsync(Guid gameId, Guid userId, FireShotDto dto)
    {
        var game = await _uow.Games.GetFullGameAsync(gameId)
            ?? throw new KeyNotFoundException("Game not found.");

        if (game.Status != GameStatus.InProgress)
            throw new InvalidOperationException("Game is not in progress.");

        if (game.CurrentTurnUserId != userId)
            throw new InvalidOperationException("It is not your turn.");

        var attackerPlayer = game.GamePlayers.FirstOrDefault(p => p.UserId == userId)
            ?? throw new InvalidOperationException("You are not in this game.");

        var targetPlayer = game.GamePlayers.FirstOrDefault(p => p.UserId != userId)
            ?? throw new InvalidOperationException("Target player not found.");

        var targetCell = await _uow.Cells.GetCellAsync(targetPlayer.Id, dto.Row, dto.Col)
            ?? throw new InvalidOperationException("Invalid cell.");

        if (targetCell.State == CellState.Hit || targetCell.State == CellState.Miss || targetCell.State == CellState.Sunk)
            throw new InvalidOperationException("Cell already targeted.");

        TurnResult result;
        string? shipSunkName = null;
        Ship? sunkShip = null;

        if (targetCell.ShipId.HasValue)
        {
            var ship = await _uow.Ships.GetByIdAsync(targetCell.ShipId.Value);
            if (ship != null)
            {
                ship.HitsReceived++;
                targetCell.State = CellState.Hit;
                result = TurnResult.Hit;

                if (ship.HitsReceived >= ship.Size)
                {
                    ship.IsSunk = true;
                    result = TurnResult.Sunk;
                    shipSunkName = ship.Name;
                    sunkShip = ship;

                    // Mark all ship cells as Sunk
                    var shipCells = await _uow.Cells.FindAsync(c => c.ShipId == ship.Id);
                    foreach (var cell in shipCells)
                    {
                        cell.State = CellState.Sunk;
                        await _uow.Cells.UpdateAsync(cell);
                    }
                }
                else
                {
                    await _uow.Cells.UpdateAsync(targetCell);
                }
                await _uow.Ships.UpdateAsync(ship);
            }
            else
            {
                targetCell.State = CellState.Miss;
                result = TurnResult.Miss;
                await _uow.Cells.UpdateAsync(targetCell);
            }
        }
        else
        {
            targetCell.State = CellState.Miss;
            result = TurnResult.Miss;
            await _uow.Cells.UpdateAsync(targetCell);
        }

        // Check win condition
        bool isGameOver = false;
        Guid? winnerId = null;
        var targetShips = await _uow.Ships.GetByGamePlayerAsync(targetPlayer.Id);
        if (targetShips.All(s => s.IsSunk))
        {
            result = TurnResult.Win;
            isGameOver = true;
            winnerId = userId;
            game.Status = GameStatus.Finished;
            game.WinnerUserId = userId;
            game.FinishedAt = DateTime.UtcNow;

            attackerPlayer.Result = GameResult.Win;
            targetPlayer.Result = GameResult.Loss;
            attackerPlayer.RatingChange = 25;
            targetPlayer.RatingChange = -15;

            // Update user stats
            var attacker = await _uow.Users.GetByIdAsync(userId);
            var target = await _uow.Users.GetByIdAsync(targetPlayer.UserId);
            if (attacker != null) { attacker.TotalGames++; attacker.TotalWins++; attacker.Rating += 25; attacker.UpdatedAt = DateTime.UtcNow; await _uow.Users.UpdateAsync(attacker); }
            if (target != null) { target.TotalGames++; target.TotalLosses++; target.Rating = Math.Max(0, target.Rating - 15); target.UpdatedAt = DateTime.UtcNow; await _uow.Users.UpdateAsync(target); }

            await _uow.GamePlayers.UpdateAsync(attackerPlayer);
            await _uow.GamePlayers.UpdateAsync(targetPlayer);
        }
        else
        {
            game.CurrentTurnUserId = targetPlayer.UserId;
        }

        game.TotalTurns++;
        game.UpdatedAt = DateTime.UtcNow;
        await _uow.Games.UpdateAsync(game);

        var turn = new GameTurn
        {
            GameId = gameId,
            AttackerUserId = userId,
            TargetUserId = targetPlayer.UserId,
            Row = dto.Row,
            Col = dto.Col,
            Result = result,
            TurnNumber = game.TotalTurns,
            ShipSunkId = sunkShip?.Id
        };
        await _uow.GameTurns.AddAsync(turn);
        await _uow.SaveChangesAsync();

        return new FireResultDto
        {
            Row = dto.Row,
            Col = dto.Col,
            Result = result.ToString(),
            ShipSunkName = shipSunkName,
            IsGameOver = isGameOver,
            WinnerUserId = winnerId,
            TurnNumber = game.TotalTurns
        };
    }

    public async Task<BoardDto> GetMyBoardAsync(Guid gameId, Guid userId)
    {
        var gamePlayer = await _uow.GamePlayers.GetByGameAndUserAsync(gameId, userId)
            ?? throw new KeyNotFoundException("Game player not found.");

        var cells = await _uow.Cells.GetBoardAsync(gamePlayer.Id);
        var ships = await _uow.Ships.GetByGamePlayerAsync(gamePlayer.Id);
        var user = await _uow.Users.GetByIdAsync(userId);

        return BuildBoardDto(gamePlayer, cells, ships, user!, showShips: true);
    }

    public async Task<BoardDto> GetEnemyBoardAsync(Guid gameId, Guid userId)
    {
        var myPlayer = await _uow.GamePlayers.GetByGameAndUserAsync(gameId, userId)
            ?? throw new KeyNotFoundException("Game player not found.");

        var game = await _uow.Games.GetWithPlayersAsync(gameId)!;
        var enemyPlayer = game!.GamePlayers.FirstOrDefault(p => p.UserId != userId)
            ?? throw new KeyNotFoundException("Enemy player not found.");

        var cells = await _uow.Cells.GetBoardAsync(enemyPlayer.Id);
        var ships = await _uow.Ships.GetByGamePlayerAsync(enemyPlayer.Id);
        var user = await _uow.Users.GetByIdAsync(enemyPlayer.UserId);

        // Only show sunk ships to enemy
        return BuildBoardDto(enemyPlayer, cells, ships.Where(s => s.IsSunk), user!, showShips: false);
    }

    public async Task<IEnumerable<GameTurnDto>> GetGameTurnsAsync(Guid gameId)
    {
        var turns = await _uow.GameTurns.GetGameTurnsAsync(gameId);
        var result = new List<GameTurnDto>();

        foreach (var t in turns)
        {
            var attacker = await _uow.Users.GetByIdAsync(t.AttackerUserId);
            result.Add(new GameTurnDto
            {
                TurnNumber = t.TurnNumber,
                AttackerUserId = t.AttackerUserId,
                AttackerUsername = attacker?.Username ?? "Unknown",
                Row = t.Row,
                Col = t.Col,
                Result = t.Result.ToString(),
                CreatedAt = t.CreatedAt
            });
        }
        return result;
    }

    public async Task<GameStatsDto> GetGameStatsAsync(Guid gameId)
    {
        var game = await _uow.Games.GetWithPlayersAsync(gameId)
            ?? throw new KeyNotFoundException("Game not found.");

        var turns = await _uow.GameTurns.GetGameTurnsAsync(gameId);
        var winnerUser = game.WinnerUserId.HasValue ? await _uow.Users.GetByIdAsync(game.WinnerUserId.Value) : null;

        var playerStats = new List<PlayerStatsDto>();
        foreach (var gp in game.GamePlayers)
        {
            var user = await _uow.Users.GetByIdAsync(gp.UserId);
            var playerTurns = turns.Where(t => t.AttackerUserId == gp.UserId).ToList();
            var hits = playerTurns.Count(t => t.Result == TurnResult.Hit || t.Result == TurnResult.Sunk || t.Result == TurnResult.Win);
            var misses = playerTurns.Count(t => t.Result == TurnResult.Miss);
            var ships = await _uow.Ships.GetByGamePlayerAsync(gp.Id);
            var enemyPlayer = game.GamePlayers.FirstOrDefault(p => p.UserId != gp.UserId);
            var sunkShips = 0;
            if (enemyPlayer != null)
            {
                var enemyShips = await _uow.Ships.GetByGamePlayerAsync(enemyPlayer.Id);
                sunkShips = enemyShips.Count(s => s.IsSunk);
            }

            playerStats.Add(new PlayerStatsDto
            {
                Username = user?.Username ?? "Unknown",
                ShotsHit = hits,
                ShotsMissed = misses,
                ShipsSunk = sunkShips,
                Accuracy = playerTurns.Count > 0 ? Math.Round((double)hits / playerTurns.Count * 100, 2) : 0,
                Result = gp.Result?.ToString(),
                RatingChange = gp.RatingChange
            });
        }

        return new GameStatsDto
        {
            GameId = gameId,
            TotalTurns = game.TotalTurns,
            WinnerUsername = winnerUser?.Username,
            Duration = game.StartedAt.HasValue && game.FinishedAt.HasValue
                ? game.FinishedAt - game.StartedAt
                : null,
            PlayerStats = playerStats
        };
    }

    public async Task<bool> AbandonGameAsync(Guid gameId, Guid userId)
    {
        var game = await _uow.Games.GetWithPlayersAsync(gameId)
            ?? throw new KeyNotFoundException("Game not found.");

        var losingPlayer = game.GamePlayers.FirstOrDefault(p => p.UserId == userId);
        var winningPlayer = game.GamePlayers.FirstOrDefault(p => p.UserId != userId);

        if (losingPlayer != null) { losingPlayer.Result = GameResult.Abandoned; await _uow.GamePlayers.UpdateAsync(losingPlayer); }
        if (winningPlayer != null) { winningPlayer.Result = GameResult.Win; await _uow.GamePlayers.UpdateAsync(winningPlayer); }

        game.Status = GameStatus.Abandoned;
        game.WinnerUserId = winningPlayer?.UserId;
        game.FinishedAt = DateTime.UtcNow;
        game.UpdatedAt = DateTime.UtcNow;
        await _uow.Games.UpdateAsync(game);

        await _uow.SaveChangesAsync();
        return true;
    }

    private void ValidateShipPlacements(List<PlaceShipDto> ships, int boardSize)
    {
        var requiredShips = new HashSet<ShipType>
        {
            ShipType.Carrier, ShipType.Battleship, ShipType.Cruiser,
            ShipType.Submarine, ShipType.Destroyer
        };

        if (ships.Count != 5)
            throw new InvalidOperationException("You must place exactly 5 ships.");

        var placedTypes = ships.Select(s => s.ShipType).ToHashSet();
        if (!requiredShips.SetEquals(placedTypes))
            throw new InvalidOperationException("Invalid ship types. Place one of each: Carrier, Battleship, Cruiser, Submarine, Destroyer.");

        // Collision detection
        var occupiedCells = new HashSet<(int, int)>();
        foreach (var ship in ships)
        {
            int size = (int)ship.ShipType;
            for (int i = 0; i < size; i++)
            {
                int r = ship.Orientation == ShipOrientation.Vertical ? ship.StartRow + i : ship.StartRow;
                int c = ship.Orientation == ShipOrientation.Horizontal ? ship.StartCol + i : ship.StartCol;

                if (r >= boardSize || c >= boardSize)
                    throw new InvalidOperationException($"Ship {ship.ShipType} is out of bounds.");

                if (!occupiedCells.Add((r, c)))
                    throw new InvalidOperationException("Ships cannot overlap.");
            }
        }
    }

    private BoardDto BuildBoardDto(GamePlayer gp, IEnumerable<Cell> cells, IEnumerable<Ship> ships, Domain.Entities.User user, bool showShips)
    {
        var grid = new List<List<CellDto>>();
        var cellList = cells.ToList();

        for (int r = 0; r < 10; r++)
        {
            var row = new List<CellDto>();
            for (int c = 0; c < 10; c++)
            {
                var cell = cellList.FirstOrDefault(x => x.Row == r && x.Col == c);
                var state = cell?.State ?? CellState.Empty;
                var hasShip = cell?.ShipId.HasValue ?? false;

                row.Add(new CellDto
                {
                    Row = r,
                    Col = c,
                    State = state.ToString(),
                    HasShip = showShips && hasShip
                });
            }
            grid.Add(row);
        }

        return new BoardDto
        {
            GamePlayerId = gp.Id,
            UserId = gp.UserId,
            Username = user.Username,
            Grid = grid,
            Ships = ships.Select(s => new ShipDto
            {
                Id = s.Id,
                Type = s.Type.ToString(),
                Name = s.Name,
                Size = s.Size,
                StartRow = s.StartRow,
                StartCol = s.StartCol,
                Orientation = s.Orientation.ToString(),
                IsSunk = s.IsSunk,
                HitsReceived = s.HitsReceived
            }).ToList()
        };
    }

    private static GameDto MapToGameDto(Game game) => new()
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

    private static GameListDto MapToGameListDto(Game game) => new()
    {
        Id = game.Id,
        RoomCode = game.RoomCode,
        Status = game.Status.ToString(),
        IsPrivate = game.IsPrivate,
        PlayerCount = game.GamePlayers?.Count ?? 0,
        BoardSize = game.BoardSize,
        CreatedAt = game.CreatedAt,
        PlayerUsernames = game.GamePlayers?.Select(p => p.User?.Username ?? "Unknown").ToList() ?? new()
    };
}
