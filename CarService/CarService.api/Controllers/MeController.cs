using CarService.Api.Auth;
using CarService.Api.Dtos;
using CarService.Api.Errors;
using CarService.DAL.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CarService.Api.Controllers;

[ApiController]
[Route("api/me")]
[Authorize]
public class MeController : ControllerBase
{
    private readonly AppDbContext _db;

    public MeController(AppDbContext db)
    {
        _db = db;
    }

    // GET /api/me
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<MeDto>> Get(CancellationToken ct)
    {
        var userId = User.GetUserId();

        var user = await _db.Users
            .AsNoTracking()
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw new NotFoundException("Користувач", userId);

        var client = await _db.Clients
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.UserId == userId, ct);

        return new MeDto(
            user.Id,
            user.Email,
            user.Role.Name,
            client?.Id,
            client?.FullName,
            client?.Phone);
    }
}