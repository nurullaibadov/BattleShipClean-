using System.Security.Claims;
using BattleshipGame.Application.DTOs.Admin;
using BattleshipGame.Application.DTOs.Game;
using BattleshipGame.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BattleshipGame.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class LeaderboardController : ControllerBase
{
    private readonly ILeaderboardService _leaderboardService;

    public LeaderboardController(ILeaderboardService leaderboardService)
        => _leaderboardService = leaderboardService;

    private Guid? CurrentUserId
    {
        get
        {
            var val = User.FindFirstValue("uid") ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
            return Guid.TryParse(val, out var id) ? id : null;
        }
    }

    /// <summary>Get global leaderboard</summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponseDto<PagedResultDto<LeaderboardDto>>), 200)]
    public async Task<IActionResult> GetLeaderboard([FromQuery] int page = 1, [FromQuery] int pageSize = 50)
    {
        var result = await _leaderboardService.GetLeaderboardAsync(page, pageSize);
        return Ok(ApiResponseDto<PagedResultDto<LeaderboardDto>>.Ok(result));
    }

    /// <summary>Get current user's rank (requires auth)</summary>
    [HttpGet("my-rank")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponseDto<LeaderboardDto>), 200)]
    public async Task<IActionResult> GetMyRank()
    {
        if (CurrentUserId == null) return Unauthorized();
        var rank = await _leaderboardService.GetUserRankAsync(CurrentUserId.Value);
        return Ok(ApiResponseDto<LeaderboardDto?>.Ok(rank));
    }

    /// <summary>Get rank of a specific user</summary>
    [HttpGet("user/{userId:guid}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponseDto<LeaderboardDto>), 200)]
    public async Task<IActionResult> GetUserRank(Guid userId)
    {
        var rank = await _leaderboardService.GetUserRankAsync(userId);
        if (rank == null) return NotFound(ApiResponseDto<object>.Fail("User not found in leaderboard."));
        return Ok(ApiResponseDto<LeaderboardDto>.Ok(rank));
    }
}
