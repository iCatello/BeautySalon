namespace BeautySalon.Api.Controllers;

using System.Security.Claims;
using BeautySalon.Application.Common.Interfaces;
using BeautySalon.Application.Customers.Queries;
using BeautySalon.Application.Salons.DTOs;
using BeautySalon.Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class CustomersController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ISalonDbContext _context;
    private readonly ICurrentUser _currentUser;

    public CustomersController(IMediator mediator, ISalonDbContext context, ICurrentUser currentUser)
    {
        _mediator = mediator;
        _context = context;
        _currentUser = currentUser;
    }

    [HttpGet("me/salons")]
    [ProducesResponseType(typeof(List<CustomerSalonDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<CustomerSalonDto>>> GetMySalons()
    {
        var email = User.FindFirstValue(ClaimTypes.Email) ?? User.FindFirstValue("email");
        if (string.IsNullOrEmpty(email)) return Unauthorized();

        var result = await _mediator.Send(new GetCustomerSalonsByEmailQuery(email));
        return Ok(result);
    }

    [HttpPost("me/salons/{salonId:guid}")]
    public async Task<IActionResult> JoinSalon(Guid salonId, CancellationToken ct)
    {
        var email = User.FindFirstValue(ClaimTypes.Email) ?? User.FindFirstValue("email");
        if (string.IsNullOrEmpty(email)) return Unauthorized();

        var customer = await _context.Customers
            .FirstOrDefaultAsync(c => c.Email != null && c.Email.ToLower() == email.ToLower(), ct);
        if (customer is null) return NotFound("Profilo cliente non trovato.");

        var salonExists = await _context.Salons.AnyAsync(s => s.Id == salonId && s.IsActive, ct);
        if (!salonExists) return NotFound("Salone non trovato.");

        var exists = await _context.CustomerSalons
            .AnyAsync(cs => cs.CustomerId == customer.Id && cs.SalonId == salonId, ct);

        if (!exists)
        {
            _context.CustomerSalons.Add(new CustomerSalon
            {
                CustomerId = customer.Id,
                SalonId = salonId,
                JoinedAtUtc = DateTime.UtcNow,
                Source = "Manual"
            });
            await _context.SaveChangesAsync(ct);
        }

        return NoContent();
    }

    public record CreateCustomerRequest(Guid SalonId, string FirstName, string LastName, string? Email, string? PhoneNumber, string? Notes);
    public record UpdateCustomerRequest(string FirstName, string LastName, string? Email, string? PhoneNumber, string? Notes);

    /// <summary>
    /// Inserimento manuale di un cliente da parte del salone (telefono, walk-in). Se l'email esiste già
    /// il cliente viene solo collegato al salone, senza modificarne i dati.
    /// </summary>
    [HttpPost]
    [Authorize(Policy = "SalonAdminOrAdmin")]
    public async Task<IActionResult> CreateCustomer([FromBody] CreateCustomerRequest request, CancellationToken ct)
    {
        if (!_currentUser.IsSalonAdminOf(request.SalonId)) return Forbid();

        var firstName = request.FirstName?.Trim() ?? string.Empty;
        var lastName = request.LastName?.Trim() ?? string.Empty;
        if (firstName.Length == 0 || lastName.Length == 0)
            return BadRequest("Nome e cognome sono obbligatori.");

        if (!await _context.Salons.AnyAsync(s => s.Id == request.SalonId, ct))
            return BadRequest("Salone non trovato.");

        var email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim().ToLowerInvariant();
        if (email is not null && !email.Contains('@'))
            return BadRequest("Email non valida.");

        var customer = email is null
            ? null
            : await _context.Customers.FirstOrDefaultAsync(c => c.Email != null && c.Email.ToLower() == email, ct);

        var isNew = customer is null;
        if (customer is null)
        {
            customer = new Customer { FirstName = firstName, LastName = lastName, Email = email, PhoneNumber = request.PhoneNumber?.Trim() };
            _context.Customers.Add(customer);
        }

        var alreadyLinked = !isNew && await _context.CustomerSalons.AnyAsync(
            cs => cs.CustomerId == customer.Id && cs.SalonId == request.SalonId, ct);
        if (!alreadyLinked)
        {
            _context.CustomerSalons.Add(new CustomerSalon
            {
                CustomerId = customer.Id,
                SalonId = request.SalonId,
                JoinedAtUtc = DateTime.UtcNow,
                Source = "Manual",
                Notes = request.Notes?.Trim()
            });
        }

        try
        {
            await _context.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            return Conflict("Esiste già un cliente con questa email.");
        }

        return Ok(new { customer.Id, customer.FirstName, customer.LastName, customer.Email, customer.PhoneNumber, created = isNew, linkedExisting = !isNew });
    }

    /// <summary>
    /// Modifica di un cliente del salone. Se il cliente ha un account proprio, nome ed email restano
    /// quelli dell'account (li gestisce lui): lo staff può cambiare solo telefono e note del salone.
    /// </summary>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = "SalonAdminOrAdmin")]
    public async Task<IActionResult> UpdateCustomer(Guid id, [FromQuery] Guid salonId, [FromBody] UpdateCustomerRequest request, CancellationToken ct)
    {
        if (!_currentUser.IsSalonAdminOf(salonId)) return Forbid();

        var link = await _context.CustomerSalons.FirstOrDefaultAsync(cs => cs.CustomerId == id && cs.SalonId == salonId, ct);
        if (link is null) return NotFound("Cliente non trovato in questo salone.");

        var customer = await _context.Customers.FirstAsync(c => c.Id == id, ct);

        customer.PhoneNumber = request.PhoneNumber?.Trim();
        link.Notes = request.Notes?.Trim();

        if (customer.UserId is null)
        {
            var firstName = request.FirstName?.Trim() ?? string.Empty;
            var lastName = request.LastName?.Trim() ?? string.Empty;
            if (firstName.Length == 0 || lastName.Length == 0)
                return BadRequest("Nome e cognome sono obbligatori.");

            var email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim().ToLowerInvariant();
            if (email is not null && !email.Contains('@'))
                return BadRequest("Email non valida.");

            customer.FirstName = firstName;
            customer.LastName = lastName;
            customer.Email = email;
        }

        try
        {
            await _context.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            return Conflict("Esiste già un cliente con questa email.");
        }

        return NoContent();
    }

    [HttpGet]
    [Authorize(Policy = "StaffOnly")]
    public async Task<IActionResult> GetCustomers([FromQuery] Guid? salonId, CancellationToken ct)
    {
        var query = _context.Customers.AsNoTracking().AsQueryable();

        // L'anagrafica clienti (email, telefono) è visibile solo allo staff dei propri saloni.
        if (salonId.HasValue)
        {
            if (!_currentUser.IsStaffOf(salonId.Value)) return Forbid();
            query = query.Where(c => c.CustomerSalons.Any(cs => cs.SalonId == salonId.Value));
        }
        else if (!_currentUser.IsAdmin)
        {
            var mySalonIds = _currentUser.SalonAdminSalonIds.Concat(_currentUser.OperatorSalonIds).Distinct().ToList();
            query = query.Where(c => c.CustomerSalons.Any(cs => mySalonIds.Contains(cs.SalonId)));
        }

        var notesSalonId = salonId ?? Guid.Empty;

        var customers = await query
            .OrderBy(c => c.LastName).ThenBy(c => c.FirstName)
            .Select(c => new
            {
                c.Id,
                c.FirstName,
                c.LastName,
                c.Email,
                c.PhoneNumber,
                HasAccount = c.UserId != null,
                Notes = c.CustomerSalons.Where(cs => cs.SalonId == notesSalonId).Select(cs => cs.Notes).FirstOrDefault(),
                JoinedAtUtc = c.CustomerSalons.Where(cs => cs.SalonId == notesSalonId).Select(cs => (DateTime?)cs.JoinedAtUtc).FirstOrDefault(),
                AppointmentsCount = c.Appointments.Count(a => a.SalonId == notesSalonId && a.Status != BeautySalon.Domain.Common.Enums.AppointmentStatus.Cancelled)
            })
            .ToListAsync(ct);

        return Ok(customers);
    }
}
