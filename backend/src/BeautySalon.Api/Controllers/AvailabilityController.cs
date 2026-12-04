namespace BeautySalon.Api.Controllers;

using BeautySalon.Api.DTOs;
using BeautySalon.Application.Common.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/[controller]")]
[AllowAnonymous]
public class AvailabilityController : ControllerBase
{
    private readonly IAvailabilityService _availabilityService;

    public AvailabilityController(IAvailabilityService availabilityService)
    {
        _availabilityService = availabilityService;
    }

    [HttpPost("slots")]
    public async Task<ActionResult<IEnumerable<AvailableSlotDto>>> GetAvailableSlots(
        [FromBody] AvailabilityQuery query,
        CancellationToken ct)
    {
        if (query.ServiceIds == null || query.ServiceIds.Count == 0)
            return BadRequest("Selezionare almeno un servizio.");

        var slots = await _availabilityService.GetAvailableSlotsAsync(
            query.SalonId,
            query.Date,
            query.ServiceIds,
            query.OperatorId,
            ct);

        return Ok(slots.Select(s => new AvailableSlotDto(
            s.OperatorId,
            s.OperatorName,
            s.StartUtc,
            s.EndUtc,
            s.TotalDurationMinutes,
            s.TotalPrice)));
    }
}
