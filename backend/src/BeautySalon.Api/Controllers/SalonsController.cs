namespace BeautySalon.Api.Controllers;

using System.Security.Claims;
using System.Security.Cryptography;
using BeautySalon.Application.Common.Interfaces;
using BeautySalon.Api.Auth;
using BeautySalon.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[ApiController]
[Route("api/[controller]")]
public class SalonsController : ControllerBase
{
    private readonly ISalonDbContext _context;
    private readonly ICurrentUser _currentUser;

    public SalonsController(ISalonDbContext context, ICurrentUser currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public record CreateSalonRequest(string Name, string Address, string City, string? PhoneNumber, string? Email, string? Description);
    public record UpdateSalonRequest(string Name, string Address, string City, string? PhoneNumber, string? Email, string? Description, bool IsActive, int MinAdvanceMinutes, int MaxAdvanceDays, int FreeCancellationHours, int SlotIntervalMinutes);
    public record OpeningHourItem(DayOfWeek DayOfWeek, TimeOnly OpenTime, TimeOnly CloseTime, TimeOnly? BreakStartTime, TimeOnly? BreakEndTime);
    public record CreateClosureRequest(DateOnly StartDate, DateOnly EndDate, string? Reason, bool IsRecurringYearly);

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetSalons(CancellationToken ct)
    {
        var salons = await _context.Salons
            .AsNoTracking()
            .Where(s => s.IsActive)
            .OrderBy(s => s.Name)
            .Select(s => new
            {
                s.Id,
                s.Name,
                s.Address,
                s.City,
                s.PhoneNumber,
                s.Email,
                s.Description,
                s.TimeZoneId,
                s.IsActive
            })
            .ToListAsync(ct);

        return Ok(salons);
    }

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetSalon(Guid id, CancellationToken ct)
    {
        var salon = await _context.Salons
            .AsNoTracking()
            .Where(s => s.Id == id)
            .Select(s => new
            {
                s.Id,
                s.Name,
                s.Address,
                s.City,
                s.PhoneNumber,
                s.Email,
                s.Description,
                s.TimeZoneId,
                s.IsActive,
                s.JoinCode,
                s.MinAdvanceMinutes,
                s.MaxAdvanceDays,
                s.FreeCancellationHours,
                s.SlotIntervalMinutes
            })
            .FirstOrDefaultAsync(ct);

        if (salon is null) return NotFound();

        // Il codice di invito (QR) è visibile solo a chi gestisce il salone.
        return Ok(new
        {
            salon.Id,
            salon.Name,
            salon.Address,
            salon.City,
            salon.PhoneNumber,
            salon.Email,
            salon.Description,
            salon.TimeZoneId,
            salon.IsActive,
            JoinCode = _currentUser.IsSalonAdminOf(salon.Id) ? salon.JoinCode : null,
            salon.MinAdvanceMinutes,
            salon.MaxAdvanceDays,
            salon.FreeCancellationHours,
            salon.SlotIntervalMinutes
        });
    }

    public record SetActiveRequest(bool IsActive);

    /// <summary>Elenco di TUTTI i saloni (anche disattivati) con numeri e responsabili: area Admin.</summary>
    [HttpGet("admin/overview")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> AdminOverview(CancellationToken ct)
    {
        var salons = await _context.Salons.AsNoTracking()
            .OrderBy(s => s.Name)
            .Select(s => new { s.Id, s.Name, s.Address, s.City, s.PhoneNumber, s.Email, s.IsActive, s.TimeZoneId })
            .ToListAsync(ct);

        var operators = await _context.Operators.AsNoTracking().Where(o => o.IsActive)
            .GroupBy(o => o.SalonId).Select(g => new { SalonId = g.Key, Count = g.Count() }).ToListAsync(ct);
        var services = await _context.Services.AsNoTracking().Where(x => x.IsActive)
            .GroupBy(x => x.SalonId).Select(g => new { SalonId = g.Key, Count = g.Count() }).ToListAsync(ct);
        var customers = await _context.CustomerSalons.AsNoTracking()
            .GroupBy(cs => cs.SalonId).Select(g => new { SalonId = g.Key, Count = g.Count() }).ToListAsync(ct);
        var managers = await _context.UserRoles.AsNoTracking()
            .Where(ur => ur.Role.Name == RoleNames.SalonAdmin && ur.SalonId != null)
            .Select(ur => new { SalonId = ur.SalonId!.Value, UserId = ur.UserId, ur.User.Email, ur.User.FirstName, ur.User.LastName, ur.User.IsActive })
            .ToListAsync(ct);

        return Ok(salons.Select(s => new
        {
            s.Id, s.Name, s.Address, s.City, s.PhoneNumber, s.Email, s.IsActive, s.TimeZoneId,
            OperatorsCount = operators.FirstOrDefault(x => x.SalonId == s.Id)?.Count ?? 0,
            ServicesCount = services.FirstOrDefault(x => x.SalonId == s.Id)?.Count ?? 0,
            CustomersCount = customers.FirstOrDefault(x => x.SalonId == s.Id)?.Count ?? 0,
            Managers = managers.Where(m => m.SalonId == s.Id).Select(m => new { m.UserId, m.Email, m.FirstName, m.LastName, m.IsActive })
        }));
    }

    /// <summary>Disattiva o riattiva un salone. Un salone disattivato sparisce dall'elenco pubblico e non riceve prenotazioni; i dati restano.</summary>
    [HttpPut("{id:guid}/active")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> SetActive(Guid id, [FromBody] SetActiveRequest request, CancellationToken ct)
    {
        var salon = await _context.Salons.FirstOrDefaultAsync(s => s.Id == id, ct);
        if (salon is null) return NotFound();

        salon.IsActive = request.IsActive;
        await _context.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> CreateSalon([FromBody] CreateSalonRequest request, CancellationToken ct)
    {
        var salon = new Salon
        {
            Name = request.Name,
            Address = request.Address,
            City = request.City,
            PhoneNumber = request.PhoneNumber,
            Email = request.Email,
            Description = request.Description,
            JoinCode = GenerateJoinCode(),
            IsActive = true
        };

        _context.Salons.Add(salon);
        await _context.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetSalon), new { id = salon.Id }, new { salon.Id, salon.Name, salon.JoinCode });
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = "SalonAdminOrAdmin")]
    public async Task<IActionResult> UpdateSalon(Guid id, [FromBody] UpdateSalonRequest request, CancellationToken ct)
    {
        if (!_currentUser.IsSalonAdminOf(id)) return Forbid();
        var salon = await _context.Salons.FindAsync(new object[] { id }, ct);
        if (salon is null) return NotFound();

        salon.Name = request.Name;
        salon.Address = request.Address;
        salon.City = request.City;
        salon.PhoneNumber = request.PhoneNumber;
        salon.Email = request.Email;
        salon.Description = request.Description;
        salon.IsActive = request.IsActive;
        salon.MinAdvanceMinutes = request.MinAdvanceMinutes;
        salon.MaxAdvanceDays = request.MaxAdvanceDays;
        salon.FreeCancellationHours = request.FreeCancellationHours;
        salon.SlotIntervalMinutes = request.SlotIntervalMinutes > 0 ? request.SlotIntervalMinutes : 15;

        await _context.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpGet("{id:guid}/opening-hours")]
    [AllowAnonymous]
    public async Task<IActionResult> GetOpeningHours(Guid id, CancellationToken ct)
    {
        var hours = await _context.SalonOpeningHours
            .AsNoTracking()
            .Where(h => h.SalonId == id)
            .OrderBy(h => h.DayOfWeek)
            .Select(h => new { h.Id, h.DayOfWeek, h.OpenTime, h.CloseTime, h.BreakStartTime, h.BreakEndTime })
            .ToListAsync(ct);

        return Ok(hours);
    }

    [HttpPut("{id:guid}/opening-hours")]
    [Authorize(Policy = "SalonAdminOrAdmin")]
    public async Task<IActionResult> UpdateOpeningHours(Guid id, [FromBody] List<OpeningHourItem> items, CancellationToken ct)
    {
        if (!_currentUser.IsSalonAdminOf(id)) return Forbid();
        var existing = await _context.SalonOpeningHours.Where(h => h.SalonId == id).ToListAsync(ct);
        _context.SalonOpeningHours.RemoveRange(existing);

        foreach (var item in items)
        {
            _context.SalonOpeningHours.Add(new SalonOpeningHour
            {
                SalonId = id,
                DayOfWeek = item.DayOfWeek,
                OpenTime = item.OpenTime,
                CloseTime = item.CloseTime,
                BreakStartTime = item.BreakStartTime,
                BreakEndTime = item.BreakEndTime
            });
        }

        await _context.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpGet("{id:guid}/closures")]
    [AllowAnonymous]
    public async Task<IActionResult> GetClosures(Guid id, CancellationToken ct)
    {
        var closures = await _context.SalonClosures
            .AsNoTracking()
            .Where(c => c.SalonId == id)
            .OrderBy(c => c.StartDate)
            .Select(c => new { c.Id, c.StartDate, c.EndDate, c.Reason, c.IsRecurringYearly })
            .ToListAsync(ct);

        return Ok(closures);
    }

    [HttpPost("{id:guid}/closures")]
    [Authorize(Policy = "SalonAdminOrAdmin")]
    public async Task<IActionResult> AddClosure(Guid id, [FromBody] CreateClosureRequest request, CancellationToken ct)
    {
        if (!_currentUser.IsSalonAdminOf(id)) return Forbid();
        var closure = new SalonClosure
        {
            SalonId = id,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            Reason = request.Reason,
            IsRecurringYearly = request.IsRecurringYearly
        };

        _context.SalonClosures.Add(closure);
        await _context.SaveChangesAsync(ct);
        return Ok(new { closure.Id, closure.StartDate, closure.EndDate, closure.Reason, closure.IsRecurringYearly });
    }

    [HttpDelete("{id:guid}/closures/{closureId:guid}")]
    [Authorize(Policy = "SalonAdminOrAdmin")]
    public async Task<IActionResult> DeleteClosure(Guid id, Guid closureId, CancellationToken ct)
    {
        if (!_currentUser.IsSalonAdminOf(id)) return Forbid();
        var closure = await _context.SalonClosures.FirstOrDefaultAsync(c => c.Id == closureId && c.SalonId == id, ct);
        if (closure is null) return NotFound();

        _context.SalonClosures.Remove(closure);
        await _context.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/qr/regenerate")]
    [Authorize(Policy = "SalonAdminOrAdmin")]
    public async Task<IActionResult> RegenerateQrCode(Guid id, CancellationToken ct)
    {
        if (!_currentUser.IsSalonAdminOf(id)) return Forbid();
        var salon = await _context.Salons.FindAsync(new object[] { id }, ct);
        if (salon is null) return NotFound();

        salon.JoinCode = GenerateJoinCode();
        await _context.SaveChangesAsync(ct);

        return Ok(new { joinCode = salon.JoinCode });
    }

    [HttpGet("join/{code}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetByJoinCode(string code, CancellationToken ct)
    {
        var salon = await _context.Salons
            .AsNoTracking()
            .Where(s => s.JoinCode == code && s.IsActive)
            .Select(s => new { s.Id, s.Name, s.Address, s.City, s.Description })
            .FirstOrDefaultAsync(ct);

        return salon is null ? NotFound("Codice salone non valido.") : Ok(salon);
    }

    [HttpPost("join/{code}")]
    [Authorize]
    public async Task<IActionResult> JoinByCode(string code, CancellationToken ct)
    {
        var email = User.FindFirstValue(ClaimTypes.Email) ?? User.FindFirstValue("email");
        if (string.IsNullOrEmpty(email)) return Unauthorized();

        var salon = await _context.Salons.FirstOrDefaultAsync(s => s.JoinCode == code && s.IsActive, ct);
        if (salon is null) return NotFound("Codice salone non valido.");

        var customer = await _context.Customers
            .FirstOrDefaultAsync(c => c.Email != null && c.Email.ToLower() == email.ToLower(), ct);

        if (customer is null) return NotFound("Profilo cliente non trovato.");

        var alreadyJoined = await _context.CustomerSalons
            .AnyAsync(cs => cs.CustomerId == customer.Id && cs.SalonId == salon.Id, ct);

        if (!alreadyJoined)
        {
            _context.CustomerSalons.Add(new CustomerSalon
            {
                CustomerId = customer.Id,
                SalonId = salon.Id,
                JoinedAtUtc = DateTime.UtcNow,
                Source = "QR"
            });
            await _context.SaveChangesAsync(ct);
        }

        return Ok(new { salonId = salon.Id, salonName = salon.Name });
    }

    private static string GenerateJoinCode()
    {
        return Convert.ToHexString(RandomNumberGenerator.GetBytes(6)).ToLowerInvariant();
    }
}
