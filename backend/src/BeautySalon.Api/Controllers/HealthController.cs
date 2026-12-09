namespace BeautySalon.Api.Controllers;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using BeautySalon.Infrastructure.Persistence;

[ApiController]
[Route("api/[controller]")]
[AllowAnonymous]
public class HealthController : ControllerBase
{
    private readonly SalonDbContext _context;

    public HealthController(SalonDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> CheckAsync(CancellationToken ct)
    {
        var canConnect = await _context.Database.CanConnectAsync(ct);
        return Ok(new
        {
            status = "Healthy",
            database = canConnect ? "Connected" : "Disconnected",
            timestamp = DateTime.UtcNow
        });
    }
}