using CarService.Api.Auth;
using CarService.Api.Dtos;
using CarService.Api.Extensions;
using CarService.DAL.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CarService.Api.Controllers;

[ApiController]
[Route("api/clients")]
[Authorize(Policy = Policies.StaffOnly)]
public class ClientsController : ControllerBase
{
    private readonly AppDbContext _db;

    public ClientsController(AppDbContext db)
    {
        _db = db;
    }

    // GET /api/clients?page=1
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResult<ClientListItemDto>>> GetAll(
        [FromQuery] PageQuery query,
        CancellationToken ct)
    {
        return await _db.Clients
            .AsNoTracking()
            .OrderBy(c => c.FullName)
            .ThenBy(c => c.Id)
            .Select(c => new ClientListItemDto(
                c.Id,
                c.FullName,
                c.Phone,
                c.User != null ? c.User.Email : null,
                c.WorkOrders.Count))
            .ToPagedResultAsync(query, ct);
    }
}