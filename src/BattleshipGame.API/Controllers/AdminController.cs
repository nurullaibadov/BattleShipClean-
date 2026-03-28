using System.Security.Claims;
using BattleshipGame.Application.DTOs.Admin;
using BattleshipGame.Application.DTOs.Auth;
using BattleshipGame.Application.DTOs.Game;
using BattleshipGame.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BattleshipGame.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin,SuperAdmin")]
[Produces("application/json")]
public class AdminController : ControllerBase
{
    private readonly IAdminService _adminService;
    private readonly ILogger<AdminController> _logger;

    public AdminController(IAdminService adminService, ILogger<AdminController> logger)
    {
        _adminService = adminService;
        _logger = logger;
    }

    private Guid CurrentUserId => Guid.Parse(User.FindFirstValue("uid") ?? User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    // ─── Dashboard ───────────────────────────────────────────────

    /// <summary>Get dashboard statistics</summary>
    [HttpGet("dashboard")]
    [ProducesResponseType(typeof(ApiResponseDto<DashboardStatsDto>), 200)]
    public async Task<IActionResult> GetDashboard()
    {
        var stats = await _adminService.GetDashboardStatsAsync();
        return Ok(ApiResponseDto<DashboardStatsDto>.Ok(stats));
    }

    // ─── User Management ─────────────────────────────────────────

    /// <summary>Get paginated user list with filters</summary>
    [HttpGet("users")]
    [ProducesResponseType(typeof(ApiResponseDto<PagedResultDto<AdminUserListDto>>), 200)]
    public async Task<IActionResult> GetUsers([FromQuery] UserFilterDto filter)
    {
        var users = await _adminService.GetUsersAsync(filter);
        return Ok(ApiResponseDto<PagedResultDto<AdminUserListDto>>.Ok(users));
    }

    /// <summary>Get user details by ID</summary>
    [HttpGet("users/{id:guid}")]
    [ProducesResponseType(typeof(ApiResponseDto<AdminUserListDto>), 200)]
    public async Task<IActionResult> GetUser(Guid id)
    {
        try
        {
            var user = await _adminService.GetUserByIdAsync(id);
            return Ok(ApiResponseDto<AdminUserListDto>.Ok(user));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponseDto<object>.Fail(ex.Message));
        }
    }

    /// <summary>Create a new user (admin)</summary>
    [HttpPost("users")]
    [ProducesResponseType(typeof(ApiResponseDto<AdminUserListDto>), 201)]
    public async Task<IActionResult> CreateUser([FromBody] AdminCreateUserDto dto)
    {
        try
        {
            var user = await _adminService.CreateUserAsync(dto);
            return CreatedAtAction(nameof(GetUser), new { id = user.Id },
                ApiResponseDto<AdminUserListDto>.Ok(user, "User created."));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponseDto<object>.Fail(ex.Message));
        }
    }

    /// <summary>Update user role</summary>
    [HttpPut("users/{id:guid}/role")]
    [Authorize(Roles = "SuperAdmin")]
    [ProducesResponseType(typeof(ApiResponseDto<AdminUserListDto>), 200)]
    public async Task<IActionResult> UpdateUserRole(Guid id, [FromBody] UpdateUserRoleDto dto)
    {
        try
        {
            var user = await _adminService.UpdateUserRoleAsync(id, dto);
            return Ok(ApiResponseDto<AdminUserListDto>.Ok(user, "Role updated."));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponseDto<object>.Fail(ex.Message));
        }
    }

    /// <summary>Ban a user</summary>
    [HttpPost("users/{id:guid}/ban")]
    [ProducesResponseType(typeof(ApiResponseDto<AdminUserListDto>), 200)]
    public async Task<IActionResult> BanUser(Guid id, [FromBody] BanUserDto dto)
    {
        try
        {
            var user = await _adminService.BanUserAsync(CurrentUserId, id, dto);
            return Ok(ApiResponseDto<AdminUserListDto>.Ok(user, "User banned."));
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

    /// <summary>Unban a user</summary>
    [HttpPost("users/{id:guid}/unban")]
    [ProducesResponseType(typeof(ApiResponseDto<AdminUserListDto>), 200)]
    public async Task<IActionResult> UnbanUser(Guid id)
    {
        try
        {
            var user = await _adminService.UnbanUserAsync(id);
            return Ok(ApiResponseDto<AdminUserListDto>.Ok(user, "User unbanned."));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponseDto<object>.Fail(ex.Message));
        }
    }

    /// <summary>Soft-delete a user account</summary>
    [HttpDelete("users/{id:guid}")]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<IActionResult> DeleteUser(Guid id)
    {
        try
        {
            await _adminService.DeleteUserAsync(id);
            return Ok(ApiResponseDto<object>.Ok(null!, "User deleted."));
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

    // ─── Game Management ─────────────────────────────────────────

    /// <summary>Get paginated game list with filters</summary>
    [HttpGet("games")]
    [ProducesResponseType(typeof(ApiResponseDto<PagedResultDto<AdminGameListDto>>), 200)]
    public async Task<IActionResult> GetGames([FromQuery] GameFilterDto filter)
    {
        var games = await _adminService.GetGamesAsync(filter);
        return Ok(ApiResponseDto<PagedResultDto<AdminGameListDto>>.Ok(games));
    }

    /// <summary>Get full game details</summary>
    [HttpGet("games/{id:guid}")]
    [ProducesResponseType(typeof(ApiResponseDto<GameDto>), 200)]
    public async Task<IActionResult> GetGame(Guid id)
    {
        try
        {
            var game = await _adminService.GetGameDetailAsync(id);
            return Ok(ApiResponseDto<GameDto>.Ok(game));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponseDto<object>.Fail(ex.Message));
        }
    }

    /// <summary>Force end a game</summary>
    [HttpPost("games/{id:guid}/force-end")]
    public async Task<IActionResult> ForceEndGame(Guid id)
    {
        try
        {
            await _adminService.ForceEndGameAsync(id, CurrentUserId);
            return Ok(ApiResponseDto<object>.Ok(null!, "Game ended."));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponseDto<object>.Fail(ex.Message));
        }
    }

    /// <summary>Delete a game record</summary>
    [HttpDelete("games/{id:guid}")]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<IActionResult> DeleteGame(Guid id)
    {
        try
        {
            await _adminService.DeleteGameAsync(id);
            return Ok(ApiResponseDto<object>.Ok(null!, "Game deleted."));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponseDto<object>.Fail(ex.Message));
        }
    }
}
