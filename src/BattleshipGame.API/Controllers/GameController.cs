using System.Security.Claims;
using BattleshipGame.Application.DTOs.Admin;
using BattleshipGame.Application.DTOs.Game;
using BattleshipGame.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BattleshipGame.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
[Produces("application/json")]
public class GameController : ControllerBase
{
    private readonly IGameService _gameService;
    private readonly ILogger<GameController> _logger;

    public GameController(IGameService gameService, ILogger<GameController> logger)
    {
        _gameService = gameService;
        _logger = logger;
    }

    private Guid CurrentUserId => Guid.Parse(User.FindFirstValue("uid") ?? User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    /// <summary>Create a new game room</summary>
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponseDto<GameDto>), 201)]
    public async Task<IActionResult> CreateGame([FromBody] CreateGameDto dto)
    {
        try
        {
            var game = await _gameService.CreateGameAsync(CurrentUserId, dto);
            return CreatedAtAction(nameof(GetGame), new { id = game.Id },
                ApiResponseDto<GameDto>.Ok(game, "Game created successfully."));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponseDto<object>.Fail(ex.Message));
        }
    }

    /// <summary>Join an existing game room</summary>
    [HttpPost("join")]
    [ProducesResponseType(typeof(ApiResponseDto<GameDto>), 200)]
    public async Task<IActionResult> JoinGame([FromBody] JoinGameDto dto)
    {
        try
        {
            var game = await _gameService.JoinGameAsync(CurrentUserId, dto);
            return Ok(ApiResponseDto<GameDto>.Ok(game, "Joined game successfully."));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponseDto<object>.Fail(ex.Message));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponseDto<object>.Fail(ex.Message));
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(ApiResponseDto<object>.Fail(ex.Message));
        }
    }

    /// <summary>Get game details by ID</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponseDto<GameDto>), 200)]
    public async Task<IActionResult> GetGame(Guid id)
    {
        try
        {
            var game = await _gameService.GetGameAsync(id, CurrentUserId);
            return Ok(ApiResponseDto<GameDto>.Ok(game));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponseDto<object>.Fail(ex.Message));
        }
    }

    /// <summary>List all open waiting games</summary>
    [HttpGet("waiting")]
    [ProducesResponseType(typeof(ApiResponseDto<PagedResultDto<GameListDto>>), 200)]
    public async Task<IActionResult> GetWaitingGames([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var games = await _gameService.GetWaitingGamesAsync(page, pageSize);
        return Ok(ApiResponseDto<PagedResultDto<GameListDto>>.Ok(games));
    }

    /// <summary>Get current user's game history</summary>
    [HttpGet("my-games")]
    [ProducesResponseType(typeof(ApiResponseDto<PagedResultDto<GameListDto>>), 200)]
    public async Task<IActionResult> GetMyGames([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var games = await _gameService.GetUserGamesAsync(CurrentUserId, page, pageSize);
        return Ok(ApiResponseDto<PagedResultDto<GameListDto>>.Ok(games));
    }

    /// <summary>Leave a game room</summary>
    [HttpDelete("{id:guid}/leave")]
    public async Task<IActionResult> LeaveGame(Guid id)
    {
        try
        {
            await _gameService.LeaveGameAsync(id, CurrentUserId);
            return Ok(ApiResponseDto<object>.Ok(null!, "Left game successfully."));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponseDto<object>.Fail(ex.Message));
        }
    }

    /// <summary>Place all ships on the board</summary>
    [HttpPost("{id:guid}/place-ships")]
    [ProducesResponseType(typeof(ApiResponseDto<GameDto>), 200)]
    public async Task<IActionResult> PlaceShips(Guid id, [FromBody] PlaceShipsDto dto)
    {
        try
        {
            var game = await _gameService.PlaceShipsAsync(id, CurrentUserId, dto);
            return Ok(ApiResponseDto<GameDto>.Ok(game, "Ships placed successfully."));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponseDto<object>.Fail(ex.Message));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponseDto<object>.Fail(ex.Message));
        }
    }

    /// <summary>Mark yourself as ready to start</summary>
    [HttpPost("{id:guid}/ready")]
    [ProducesResponseType(typeof(ApiResponseDto<GameDto>), 200)]
    public async Task<IActionResult> SetReady(Guid id)
    {
        try
        {
            var game = await _gameService.SetReadyAsync(id, CurrentUserId);
            return Ok(ApiResponseDto<GameDto>.Ok(game, "Ready! Waiting for opponent."));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponseDto<object>.Fail(ex.Message));
        }
    }

    /// <summary>Fire a shot at target cell</summary>
    [HttpPost("{id:guid}/fire")]
    [ProducesResponseType(typeof(ApiResponseDto<FireResultDto>), 200)]
    public async Task<IActionResult> FireShot(Guid id, [FromBody] FireShotDto dto)
    {
        try
        {
            var result = await _gameService.FireShotAsync(id, CurrentUserId, dto);
            return Ok(ApiResponseDto<FireResultDto>.Ok(result));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponseDto<object>.Fail(ex.Message));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponseDto<object>.Fail(ex.Message));
        }
    }

    /// <summary>Get your own board state</summary>
    [HttpGet("{id:guid}/my-board")]
    [ProducesResponseType(typeof(ApiResponseDto<BoardDto>), 200)]
    public async Task<IActionResult> GetMyBoard(Guid id)
    {
        try
        {
            var board = await _gameService.GetMyBoardAsync(id, CurrentUserId);
            return Ok(ApiResponseDto<BoardDto>.Ok(board));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponseDto<object>.Fail(ex.Message));
        }
    }

    /// <summary>Get enemy board state (hit/miss/sunk only)</summary>
    [HttpGet("{id:guid}/enemy-board")]
    [ProducesResponseType(typeof(ApiResponseDto<BoardDto>), 200)]
    public async Task<IActionResult> GetEnemyBoard(Guid id)
    {
        try
        {
            var board = await _gameService.GetEnemyBoardAsync(id, CurrentUserId);
            return Ok(ApiResponseDto<BoardDto>.Ok(board));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponseDto<object>.Fail(ex.Message));
        }
    }

    /// <summary>Get all turns for a game</summary>
    [HttpGet("{id:guid}/turns")]
    [ProducesResponseType(typeof(ApiResponseDto<IEnumerable<GameTurnDto>>), 200)]
    public async Task<IActionResult> GetTurns(Guid id)
    {
        var turns = await _gameService.GetGameTurnsAsync(id);
        return Ok(ApiResponseDto<IEnumerable<GameTurnDto>>.Ok(turns));
    }

    /// <summary>Get game statistics after game ends</summary>
    [HttpGet("{id:guid}/stats")]
    [ProducesResponseType(typeof(ApiResponseDto<GameStatsDto>), 200)]
    public async Task<IActionResult> GetStats(Guid id)
    {
        try
        {
            var stats = await _gameService.GetGameStatsAsync(id);
            return Ok(ApiResponseDto<GameStatsDto>.Ok(stats));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponseDto<object>.Fail(ex.Message));
        }
    }

    /// <summary>Abandon an in-progress game (counts as a loss)</summary>
    [HttpPost("{id:guid}/abandon")]
    public async Task<IActionResult> AbandonGame(Guid id)
    {
        try
        {
            await _gameService.AbandonGameAsync(id, CurrentUserId);
            return Ok(ApiResponseDto<object>.Ok(null!, "Game abandoned."));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponseDto<object>.Fail(ex.Message));
        }
    }
}
