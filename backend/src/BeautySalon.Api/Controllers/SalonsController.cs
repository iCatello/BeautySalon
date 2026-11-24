namespace BeautySalon.Api.Controllers;

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BeautySalon.Application.Common.Interfaces;
using BeautySalon.Domain.Entities;

[ApiController]
[Route("api/[controller]")]
public class SalonsController : ControllerBase
{
    private readonly ISalonDbContext _context;

    public SalonsController(ISalonDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<Salon>>> GetAll(CancellationToken ct)
    {
        return await _context.Salons
            .AsNoTracking()
            .ToListAsync(ct);
    }

    [HttpPost]
    public async Task<ActionResult<Salon>> Create(CreateSalonRequest request, CancellationToken ct)
    {
        var salon = new Salon
        {
            Name = request.Name,
            Address = request.Address,
            City = request.City,
            PhoneNumber = request.PhoneNumber,
            TimeZoneId = request.TimeZoneId ?? "Europe/Rome"
        };

        _context.Salons.Add(salon);
        await _context.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetAll), new { id = salon.Id }, salon);
    }
}

public record CreateSalonRequest(
    string Name,
    string Address,
    string City,
    string? PhoneNumber,
    string? TimeZoneId);