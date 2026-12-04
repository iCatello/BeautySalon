namespace BeautySalon.Api.Controllers;

using System.Security.Claims;
using BeautySalon.Application.Common.Interfaces;
using BeautySalon.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    private readonly ISalonDbContext _context;
    private readonly IConfiguration _configuration;

    public UsersController(ISalonDbContext context, IConfiguration configuration)
    {
        _context = context;
        _configuration = configuration;
    }

    public record SyncUserRequest(string Email, string FirstName, string LastName);
    public record UpdateMeRequest(string FirstName, string LastName, string? PhoneNumber);
    public record AssignRoleRequest(string RoleName, Guid? SalonId);

    [HttpPost("sync")]
    [AllowAnonymous] // Protetto da X-Internal-Secret condiviso con NextAuth server-side
    public async Task<IActionResult> SyncUser([FromBody] SyncUserRequest request, CancellationToken ct)
    {
        var expectedSecret = _configuration["Jwt:Secret"]
            ?? Environment.GetEnvironmentVariable("AUTH_SECRET");
        var providedSecret = Request.Headers["X-Internal-Secret"].FirstOrDefault();

        if (!string.IsNullOrEmpty(expectedSecret) && providedSecret != expectedSecret)
            return Unauthorized("Secret interno non valido.");

        if (string.IsNullOrWhiteSpace(request.Email))
            return BadRequest("Email obbligatoria.");

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var user = await _context.Users
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail, ct);

        if (user is null)
        {
            user = new User
            {
                Email = normalizedEmail,
                FirstName = request.FirstName ?? "",
                LastName = request.LastName ?? "",
                IsActive = true
            };
            _context.Users.Add(user);

            // Crea anche il record Customer collegato (RF-AUTH-04)
            var existingCustomer = await _context.Customers
                .FirstOrDefaultAsync(c => c.Email != null && c.Email.ToLower() == normalizedEmail, ct);

            if (existingCustomer is null)
            {
                _context.Customers.Add(new Customer
                {
                    Email = normalizedEmail,
                    FirstName = request.FirstName ?? "",
                    LastName = request.LastName ?? "",
                    UserId = user.Id
                });
            }
            else if (existingCustomer.UserId is null)
            {
                existingCustomer.UserId = user.Id;
            }

            // Assegna ruolo Customer di default
            var customerRole = await _context.Roles.FirstOrDefaultAsync(r => r.Name == "Customer", ct);
            if (customerRole != null)
            {
                _context.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = customerRole.Id, SalonId = null });
            }

            // Seed primo Admin se ADMIN_EMAIL corrisponde (RF-AUTH-05)
            var adminEmail = Environment.GetEnvironmentVariable("ADMIN_EMAIL")?.Trim().ToLowerInvariant();
            if (!string.IsNullOrEmpty(adminEmail) && adminEmail == normalizedEmail)
            {
                var adminRole = await _context.Roles.FirstOrDefaultAsync(r => r.Name == "Admin", ct);
                if (adminRole != null)
                {
                    _context.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = adminRole.Id, SalonId = null });
                }
            }

            await _context.SaveChangesAsync(ct);

            user = await _context.Users
                .AsNoTracking()
                .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
                .FirstAsync(u => u.Id == user.Id, ct);
        }

        return Ok(new
        {
            id = user.Id,
            email = user.Email,
            firstName = user.FirstName,
            lastName = user.LastName,
            isActive = user.IsActive,
            roles = user.UserRoles.Select(ur => new
            {
                roleName = ur.Role.Name,
                salonId = ur.SalonId
            })
        });
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> GetMe(CancellationToken ct)
    {
        var email = User.FindFirstValue(ClaimTypes.Email) ?? User.FindFirstValue("email");
        if (string.IsNullOrEmpty(email))
            return Unauthorized();

        var user = await _context.Users
            .AsNoTracking()
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Email.ToLower() == email.ToLower(), ct);

        if (user is null)
            return NotFound();

        var customer = await _context.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.UserId == user.Id, ct);

        return Ok(new
        {
            id = user.Id,
            email = user.Email,
            firstName = user.FirstName,
            lastName = user.LastName,
            phoneNumber = customer?.PhoneNumber,
            isActive = user.IsActive,
            roles = user.UserRoles.Select(ur => new
            {
                roleName = ur.Role.Name,
                salonId = ur.SalonId
            })
        });
    }

    [HttpPut("me")]
    [Authorize]
    public async Task<IActionResult> UpdateMe([FromBody] UpdateMeRequest request, CancellationToken ct)
    {
        var email = User.FindFirstValue(ClaimTypes.Email) ?? User.FindFirstValue("email");
        if (string.IsNullOrEmpty(email))
            return Unauthorized();

        var user = await _context.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == email.ToLower(), ct);
        if (user is null)
            return NotFound();

        user.FirstName = request.FirstName;
        user.LastName = request.LastName;

        var customer = await _context.Customers.FirstOrDefaultAsync(c => c.UserId == user.Id, ct);
        if (customer != null)
        {
            customer.FirstName = request.FirstName;
            customer.LastName = request.LastName;
            customer.PhoneNumber = request.PhoneNumber;
        }

        await _context.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpGet]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> GetAllUsers(CancellationToken ct)
    {
        var users = await _context.Users
            .AsNoTracking()
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .OrderBy(u => u.Email)
            .Select(u => new
            {
                u.Id,
                u.Email,
                u.FirstName,
                u.LastName,
                u.IsActive,
                Roles = u.UserRoles.Select(ur => new { roleName = ur.Role.Name, salonId = ur.SalonId })
            })
            .ToListAsync(ct);

        return Ok(users);
    }

    [HttpPost("{id:guid}/roles")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> AssignRole(Guid id, [FromBody] AssignRoleRequest request, CancellationToken ct)
    {
        var user = await _context.Users.FindAsync(new object[] { id }, ct);
        if (user is null) return NotFound("Utente non trovato.");

        var role = await _context.Roles.FirstOrDefaultAsync(r => r.Name == request.RoleName, ct);
        if (role is null) return BadRequest("Ruolo non valido.");

        var exists = await _context.UserRoles.AnyAsync(
            ur => ur.UserId == id && ur.RoleId == role.Id && ur.SalonId == request.SalonId, ct);
        if (exists) return Conflict("Ruolo già assegnato.");

        _context.UserRoles.Add(new UserRole
        {
            UserId = id,
            RoleId = role.Id,
            SalonId = request.SalonId
        });

        await _context.SaveChangesAsync(ct);
        return NoContent();
    }
}
