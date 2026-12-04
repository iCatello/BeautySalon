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

    public CustomersController(IMediator mediator, ISalonDbContext context)
    {
        _mediator = mediator;
        _context = context;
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

    [HttpGet]
    [Authorize(Policy = "StaffOnly")]
    public async Task<IActionResult> GetCustomers([FromQuery] Guid? salonId, CancellationToken ct)
    {
        var query = _context.Customers.AsNoTracking().AsQueryable();

        if (salonId.HasValue)
        {
            query = query.Where(c => c.CustomerSalons.Any(cs => cs.SalonId == salonId.Value));
        }

        var customers = await query
            .OrderBy(c => c.LastName).ThenBy(c => c.FirstName)
            .Select(c => new
            {
                c.Id,
                c.FirstName,
                c.LastName,
                c.Email,
                c.PhoneNumber
            })
            .ToListAsync(ct);

        return Ok(customers);
    }
}
