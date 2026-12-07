using CarService.Api.Auth;
using CarService.Api.Dtos;
using CarService.Api.Errors;
using CarService.DAL.Data;
using CarService.DAL.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CarService.Api.Controllers;

[ApiController]
[Route("api/service-categories")]
[Authorize(Policy = Policies.AdminOnly)]
public class ServiceCategoriesController : ControllerBase
{
    private readonly AppDbContext _db;

    public ServiceCategoriesController(AppDbContext db)
    {
        _db = db;
    }

    // GET /api/service-categories
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<ServiceCategoryDto>>> GetAll(CancellationToken ct)
    {
        return await _db.ServiceCategories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => c.ToDto())
            .ToListAsync(ct);
    }

    // GET /api/service-categories/5
    [HttpGet("{id:int}")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ServiceCategoryDto>> GetById(int id, CancellationToken ct)
    {
        var category = await _db.ServiceCategories.FindAsync([id], ct)
            ?? throw new NotFoundException("Категорія послуг", id);

        return category.ToDto();
    }

    // GET /api/service-categories/5/services
    [HttpGet("{id:int}/services")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<ServiceListItemDto>>> GetServices(int id, CancellationToken ct)
    {
        if (!await _db.ServiceCategories.AnyAsync(c => c.Id == id, ct))
        {
            throw new NotFoundException("Категорія послуг", id);
        }

        return await _db.Services
            .AsNoTracking()
            .Where(s => s.ServiceCategoryId == id)
            .OrderBy(s => s.Code)
            .Select(s => new ServiceListItemDto(
                s.Id,
                s.Code,
                s.Name,
                s.ServiceCategory.Name,
                s.Price,
                s.NormHours))
            .ToListAsync(ct);
    }

    // POST /api/service-categories
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ServiceCategoryDto>> Create(SaveServiceCategoryDto dto, CancellationToken ct)
    {
        string normalizedName = dto.Name.Trim();

        if (await _db.ServiceCategories.AnyAsync(c => c.Name == normalizedName, ct))
        {
            throw new ConflictException($"Категорія послуг із назвою «{normalizedName}» уже існує.");
        }

        var category = new ServiceCategory
        {
            Name = normalizedName,
            Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim()
        };

        _db.ServiceCategories.Add(category);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetById), new { id = category.Id }, category.ToDto());
    }

    // PUT /api/service-categories/5
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(int id, SaveServiceCategoryDto dto, CancellationToken ct)
    {
        var category = await _db.ServiceCategories.FindAsync([id], ct)
            ?? throw new NotFoundException("Категорія послуг", id);

        string normalizedName = dto.Name.Trim();

        if (await _db.ServiceCategories.AnyAsync(c => c.Id != id && c.Name == normalizedName, ct))
        {
            throw new ConflictException($"Категорія послуг із назвою «{normalizedName}» уже існує.");
        }

        category.Name = normalizedName;
        category.Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim();

        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    // DELETE /api/service-categories/5
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var category = await _db.ServiceCategories.FindAsync([id], ct)
            ?? throw new NotFoundException("Категорія послуг", id);

        if (await _db.Services.AnyAsync(s => s.ServiceCategoryId == id, ct))
        {
            throw new ConflictException($"Неможливо видалити категорію з id {id}, оскільки в ній є послуги.");
        }

        _db.ServiceCategories.Remove(category);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }
}