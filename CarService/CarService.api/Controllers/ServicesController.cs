using CarService.Api.Auth;
using CarService.Api.Dtos;
using CarService.Api.Errors;
using CarService.Api.Extensions;
using CarService.Api.Pricing;
using CarService.DAL.Data;
using CarService.DAL.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CarService.Api.Controllers;

[ApiController]
[Route("api/services")]
[Authorize(Policy = Policies.AdminOnly)]
public class ServicesController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IServicePriceCalculator _priceCalculator;

    public ServicesController(AppDbContext db, IServicePriceCalculator priceCalculator)
    {
        _db = db;
        _priceCalculator = priceCalculator;
    }

    // GET /api/services
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<ServiceListItemDto>>> GetAll(
        [FromQuery] ServiceQuery query,
        CancellationToken ct)
    {
        IQueryable<Service> services = _db.Services.AsNoTracking();

        if (query.CategoryId is not null)
        {
            services = services.Where(s => s.ServiceCategoryId == query.CategoryId);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            string search = query.Search.Trim().ToLower();
            services = services.Where(s =>
                s.Name.ToLower().Contains(search) ||
                s.Code.ToLower().Contains(search));
        }

        services = (query.SortBy, query.Desc) switch
        {
            ("price", false) => services.OrderBy(s => s.Price).ThenBy(s => s.Id),
            ("price", true) => services.OrderByDescending(s => s.Price).ThenBy(s => s.Id),
            ("normHours", false) => services.OrderBy(s => s.NormHours).ThenBy(s => s.Id),
            ("normHours", true) => services.OrderByDescending(s => s.NormHours).ThenBy(s => s.Id),
            (_, true) => services.OrderByDescending(s => s.Code).ThenBy(s => s.Id),
            _ => services.OrderBy(s => s.Code).ThenBy(s => s.Id),
        };

        return await services
            .Select(s => new ServiceListItemDto(
                s.Id,
                s.Code,
                s.Name,
                s.ServiceCategory.Name,
                s.Price,
                s.NormHours))
            .ToPagedResultAsync(query, ct);
    }

    // GET /api/services/5
    [HttpGet("{id:int}")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ServiceDetailsDto>> GetById(int id, CancellationToken ct)
    {
        return await LoadDetailsAsync(id, ct)
            ?? throw new NotFoundException("Послуга", id);
    }

    // GET /api/services/by-code/EN-001
    [HttpGet("by-code/{code}")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ServiceDetailsDto>> GetByCode(string code, CancellationToken ct)
    {
        string normalizedCode = code.Trim().ToUpperInvariant();

        var service = await _db.Services
            .AsNoTracking()
            .Where(s => s.Code.ToUpper() == normalizedCode)
            .Select(s => new ServiceDetailsDto(
                s.Id,
                s.Code,
                s.Name,
                s.Price,
                s.NormHours,
                s.ServiceCategoryId,
                s.ServiceCategory.Name))
            .FirstOrDefaultAsync(ct);

        return service ?? throw new NotFoundException("Послуга", normalizedCode);
    }

    // GET /api/services/5/estimate
    [HttpGet("{id:int}/estimate")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<object>> GetEstimate(int id, CancellationToken ct)
    {
        var service = await _db.Services.FindAsync([id], ct)
            ?? throw new NotFoundException("Послуга", id);

        return Ok(new
        {
            service.Id,
            service.Code,
            service.Name,
            BasePrice = service.Price,
            PriceWithVat = _priceCalculator.CalculateWithVat(service.Price),
            Summary = _priceCalculator.FormatPriceSummary(service.Code, service.Price, service.NormHours)
        });
    }

    // POST /api/services
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ServiceDetailsDto>> Create(SaveServiceDto dto, CancellationToken ct)
    {
        if (!await _db.ServiceCategories.AnyAsync(c => c.Id == dto.ServiceCategoryId, ct))
        {
            throw new NotFoundException("Категорія послуг", dto.ServiceCategoryId);
        }

        string normalizedCode = dto.Code.Trim().ToUpperInvariant();

        if (await _db.Services.AnyAsync(s => s.Code.ToUpper() == normalizedCode, ct))
        {
            throw new ConflictException($"Послуга з кодом «{normalizedCode}» уже існує.");
        }

        var service = new Service
        {
            ServiceCategoryId = dto.ServiceCategoryId,
            Code = normalizedCode,
            Name = dto.Name.Trim(),
            Price = dto.Price,
            NormHours = dto.NormHours
        };

        _db.Services.Add(service);
        await _db.SaveChangesAsync(ct);

        var details = await LoadDetailsAsync(service.Id, ct);
        return CreatedAtAction(nameof(GetById), new { id = service.Id }, details);
    }

    // PUT /api/services/5
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(int id, SaveServiceDto dto, CancellationToken ct)
    {
        var service = await _db.Services.FindAsync([id], ct)
            ?? throw new NotFoundException("Послуга", id);

        if (!await _db.ServiceCategories.AnyAsync(c => c.Id == dto.ServiceCategoryId, ct))
        {
            throw new NotFoundException("Категорія послуг", dto.ServiceCategoryId);
        }

        string normalizedCode = dto.Code.Trim().ToUpperInvariant();

        if (await _db.Services.AnyAsync(s => s.Id != id && s.Code.ToUpper() == normalizedCode, ct))
        {
            throw new ConflictException($"Послуга з кодом «{normalizedCode}» уже існує.");
        }

        service.ServiceCategoryId = dto.ServiceCategoryId;
        service.Code = normalizedCode;
        service.Name = dto.Name.Trim();
        service.Price = dto.Price;
        service.NormHours = dto.NormHours;

        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    // DELETE /api/services/5
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var service = await _db.Services.FindAsync([id], ct)
            ?? throw new NotFoundException("Послуга", id);

        if (await _db.WorkOrderLines.AnyAsync(l => l.ServiceId == id, ct))
        {
            throw new ConflictException($"Неможливо видалити послугу з id {id}, оскільки вона використовується у замовленнях.");
        }

        _db.Services.Remove(service);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    private Task<ServiceDetailsDto?> LoadDetailsAsync(int id, CancellationToken ct)
    {
        return _db.Services
            .AsNoTracking()
            .Where(s => s.Id == id)
            .Select(s => new ServiceDetailsDto(
                s.Id,
                s.Code,
                s.Name,
                s.Price,
                s.NormHours,
                s.ServiceCategoryId,
                s.ServiceCategory.Name))
            .FirstOrDefaultAsync(ct);
    }
}