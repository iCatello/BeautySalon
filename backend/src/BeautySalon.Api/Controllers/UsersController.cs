namespace BeautySalon.Api.Controllers;

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BeautySalon.Api.DTOs;
using BeautySalon.Application.Common.Interfaces;
using BeautySalon.Domain.Entities;

[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    private readonly ISalonDbContext _context;

    public UsersController(ISalonDbContext context)
    {
        _context = context;
    }

    [HttpGet("profile")]
    public async Task<IActionResult> GetProfile([FromQuery] string email, CancellationToken ct)
    {
        var normalized = email.Trim().ToLowerInvariant();

        var user = await _context.Users
            .AsNoTracking()
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Salon)
            .FirstOrDefaultAsync(u => u.Email.ToLower() == normalized && u.IsActive, ct);

        if (user == null)
            return NotFound();

        return Ok(new
        {
            Id = user.Id,
            Email = user.Email,
            FirstName = user.FirstName,
            LastName = user.LastName,
            IsActive = user.IsActive,
            Roles = user.UserRoles.Select(ur => new
            {
                RoleName = ur.Role.Name,
                SalonId = ur.SalonId,
                SalonName = ur.Salon != null ? ur.Salon.Name : null
            })
        });
    }
}