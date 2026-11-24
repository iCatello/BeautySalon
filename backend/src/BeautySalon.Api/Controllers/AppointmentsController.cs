namespace BeautySalon.Api.Controllers;

using BeautySalon.Api.DTOs;
using BeautySalon.Application.Common.Interfaces;
using BeautySalon.Domain.Common.Enums;
using BeautySalon.Domain.Entities;
using BeautySalon.Domain.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[ApiController]
[Route("api/[controller]")]
public class AppointmentsController : ControllerBase
{
    private readonly ISalonDbContext _context;

    public AppointmentsController(ISalonDbContext context)
    {
        _context = context;
    }

    // GET: api/appointments?salonId=...&operatorId=...&fromUtc=...&toUtc=...
    [HttpGet]
    public async Task<ActionResult<IEnumerable<AppointmentResponse>>> GetAll(
        [FromQuery] Guid? salonId,
        [FromQuery] Guid? operatorId,
        [FromQuery] DateTime? fromUtc,
        [FromQuery] DateTime? toUtc,
        CancellationToken ct)
    {
        var query = _context.Appointments
            .AsNoTracking()
            .Include(a => a.Customer)
            .Include(a => a.Items)
                .ThenInclude(i => i.Service)
            .Include(a => a.Items)
                .ThenInclude(i => i.Operator)
            .AsQueryable();

        if (salonId.HasValue)
            query = query.Where(a => a.SalonId == salonId.Value);

        if (operatorId.HasValue)
            query = query.Where(a => a.Items.Any(i => i.OperatorId == operatorId.Value));

        if (fromUtc.HasValue)
            query = query.Where(a => a.Items.Any(i => i.StartUtc >= fromUtc.Value));

        if (toUtc.HasValue)
            query = query.Where(a => a.Items.Any(i => i.EndUtc <= toUtc.Value));

        var list = await query
            .OrderByDescending(a => a.CreatedAtUtc)
            .Select(a => new AppointmentResponse(
                a.Id,
                a.SalonId,
                a.CustomerId,
                $"{a.Customer.FirstName} {a.Customer.LastName}",
                a.Customer.PhoneNumber,
                a.Status,
                a.TotalPrice,
                a.DepositAmount,
                a.CancellationReason,
                a.CancelledAtUtc,
                a.Items.Select(i => new AppointmentItemResponse(
                    i.Id,
                    i.ServiceId,
                    i.Service.Name,
                    i.OperatorId,
                    $"{i.Operator.FirstName} {i.Operator.LastName}",
                    i.StartUtc,
                    i.EndUtc,
                    i.AppliedPrice
                )).ToList()
            ))
            .ToListAsync(ct);

        return Ok(list);
    }

    // GET: api/appointments/{id}
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<AppointmentResponse>> GetById(Guid id, CancellationToken ct)
    {
        var appointment = await _context.Appointments
            .AsNoTracking()
            .Include(a => a.Customer)
            .Include(a => a.Items)
                .ThenInclude(i => i.Service)
            .Include(a => a.Items)
                .ThenInclude(i => i.Operator)
            .FirstOrDefaultAsync(a => a.Id == id, ct);

        if (appointment is null)
            return NotFound("Prenotazione non trovata.");

        return Ok(new AppointmentResponse(
            appointment.Id,
            appointment.SalonId,
            appointment.CustomerId,
            $"{appointment.Customer.FirstName} {appointment.Customer.LastName}",
            appointment.Customer.PhoneNumber,
            appointment.Status,
            appointment.TotalPrice,
            appointment.DepositAmount,
            appointment.CancellationReason,
            appointment.CancelledAtUtc,
            appointment.Items.Select(i => new AppointmentItemResponse(
                i.Id,
                i.ServiceId,
                i.Service.Name,
                i.OperatorId,
                $"{i.Operator.FirstName} {i.Operator.LastName}",
                i.StartUtc,
                i.EndUtc,
                i.AppliedPrice
            )).ToList()
        ));
    }

    // POST: api/appointments
    [HttpPost]
    public async Task<ActionResult<AppointmentResponse>> Create(
        [FromBody] CreateAppointmentRequest request,
        CancellationToken ct)
    {
        if (request.Items == null || request.Items.Count == 0)
            return BadRequest("Inserire almeno un servizio.");

        var customerExists = await _context.Customers.AnyAsync(c => c.Id == request.CustomerId, ct);
        if (!customerExists)
            return BadRequest("Cliente specificato non trovato.");

        var currentStartUtc = request.StartUtc;
        decimal calculatedTotalPrice = 0;
        var appointmentItems = new List<AppointmentItem>();

        foreach (var item in request.Items)
        {
            var service = await _context.Services.FirstOrDefaultAsync(s => s.Id == item.ServiceId, ct);
            if (service is null)
                return BadRequest($"Servizio con ID {item.ServiceId} non trovato.");

            // Se l'operatore non è specificato, seleziona il primo disponibile abilitato
            Guid chosenOperatorId;
            if (item.OperatorId.HasValue)
            {
                chosenOperatorId = item.OperatorId.Value;
            }
            else
            {
                var availableOp = await _context.OperatorServices
                    .Where(os => os.ServiceId == service.Id && os.Operator.SalonId == request.SalonId)
                    .Select(os => os.OperatorId)
                    .FirstOrDefaultAsync(ct);

                if (availableOp == Guid.Empty)
                    return BadRequest($"Nessun operatore disponibile per il servizio '{service.Name}'.");

                chosenOperatorId = availableOp;
            }

            var opService = await _context.OperatorServices
                .FirstOrDefaultAsync(os => os.ServiceId == service.Id && os.OperatorId == chosenOperatorId, ct);

            var duration = opService?.CustomDurationMinutes ?? service.DefaultDurationMinutes;
            var price = opService?.CustomPrice ?? service.DefaultPrice;
            var endUtc = currentStartUtc.AddMinutes(duration);

            // Verifica collisione su DB per l'operatore
            var hasOverlap = await _context.AppointmentItems
                .AnyAsync(ai => ai.OperatorId == chosenOperatorId &&
                                ai.Appointment.Status != AppointmentStatus.Cancelled &&
                                ai.Appointment.Status != AppointmentStatus.NoShow &&
                                ai.StartUtc < endUtc && currentStartUtc < ai.EndUtc, ct);

            if (hasOverlap)
                return Conflict($"L'operatore non è più disponibile dalle {currentStartUtc:HH:mm} alle {endUtc:HH:mm}.");

            calculatedTotalPrice += price;

            appointmentItems.Add(new AppointmentItem
            {
                ServiceId = service.Id,
                OperatorId = chosenOperatorId,
                StartUtc = currentStartUtc,
                EndUtc = endUtc,
                AppliedPrice = price
            });

            // L'appuntamento successivo inizia al termine del precedente
            currentStartUtc = endUtc;
        }

        var appointment = new Appointment
        {
            SalonId = request.SalonId,
            CustomerId = request.CustomerId,
            Status = AppointmentStatus.Confirmed,
            TotalPrice = calculatedTotalPrice,
            DepositAmount = request.DepositAmount,
            Items = appointmentItems
        };

        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetById), new { id = appointment.Id }, new { appointment.Id, appointment.Status, TotalPrice = calculatedTotalPrice });
    }

    // PATCH: api/appointments/{id}/status
    [HttpPatch("{id:guid}/status")]
    public async Task<IActionResult> UpdateStatus(
        Guid id,
        [FromBody] UpdateAppointmentStatusRequest request,
        CancellationToken ct)
    {
        var appointment = await _context.Appointments.FirstOrDefaultAsync(a => a.Id == id, ct);
        if (appointment is null)
            return NotFound("Prenotazione non trovata.");

        appointment.Status = request.Status;

        if (request.Status == AppointmentStatus.Cancelled)
        {
            appointment.CancellationReason = request.Reason ?? "Cancellata dall'amministratore/cliente";
            appointment.CancelledAtUtc = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync(ct);
        return NoContent();
    }
}