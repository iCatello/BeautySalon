namespace BeautySalon.Api.Controllers;

using BeautySalon.Api.DTOs;
using BeautySalon.Application.Common.Interfaces;
using BeautySalon.Domain.Common.Enums;
using BeautySalon.Domain.Entities;
using BeautySalon.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class AppointmentsController : ControllerBase
{
    private readonly ISalonDbContext _context;
    private readonly ICurrentUser _currentUser;
    private readonly IAppointmentBookingService _booking;

    public AppointmentsController(ISalonDbContext context, ICurrentUser currentUser, IAppointmentBookingService booking)
    {
        _context = context;
        _currentUser = currentUser;
        _booking = booking;
    }

    /// <summary>
    /// Visibilità: Admin tutto; SalonAdmin gli appuntamenti dei propri saloni; Operator i propri;
    /// Customer solo i propri.
    /// </summary>
    private bool CanView(Appointment a)
    {
        if (_currentUser.IsSalonAdminOf(a.SalonId)) return true;
        if (_currentUser.CustomerId is Guid customerId && a.CustomerId == customerId) return true;
        var myOperatorIds = _currentUser.OperatorIds;
        return a.Items.Any(i => myOperatorIds.Contains(i.OperatorId));
    }

    // GET: api/appointments?salonId=...&operatorId=...&fromUtc=...&toUtc=...
    [HttpGet]
    public async Task<ActionResult<IEnumerable<AppointmentResponse>>> GetAll(
        [FromQuery] Guid? salonId,
        [FromQuery] Guid? operatorId,
        [FromQuery] Guid? customerId,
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

        if (!_currentUser.IsAdmin)
        {
            var managedSalons = _currentUser.SalonAdminSalonIds.ToList();
            var myOperatorIds = _currentUser.OperatorIds.ToList();
            var myCustomerId = _currentUser.CustomerId ?? Guid.Empty;
            query = query.Where(a => managedSalons.Contains(a.SalonId)
                                     || a.Items.Any(i => myOperatorIds.Contains(i.OperatorId))
                                     || a.CustomerId == myCustomerId);
        }

        if (salonId.HasValue)
            query = query.Where(a => a.SalonId == salonId.Value);

        if (operatorId.HasValue)
            query = query.Where(a => a.Items.Any(i => i.OperatorId == operatorId.Value));

        if (customerId.HasValue)
            query = query.Where(a => a.CustomerId == customerId.Value);

        if (fromUtc.HasValue)
            query = query.Where(a => a.Items.Any(i => i.StartUtc >= fromUtc.Value));

        if (toUtc.HasValue)
            query = query.Where(a => a.Items.Any(i => i.EndUtc <= toUtc.Value));

        var list = await query
            .OrderByDescending(a => a.Items.Min(i => i.StartUtc))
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

        if (!CanView(appointment))
            return Forbid();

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

        // Chi prenota: lo staff del salone può prenotare per qualsiasi cliente; il cliente solo per se stesso.
        var isManager = _currentUser.IsSalonAdminOf(request.SalonId);
        Guid customerId;
        if (isManager)
        {
            customerId = request.CustomerId;
        }
        else if (_currentUser.CustomerId is Guid ownCustomerId)
        {
            if (request.CustomerId != Guid.Empty && request.CustomerId != ownCustomerId)
                return Forbid();
            customerId = ownCustomerId;
        }
        else
        {
            return Forbid();
        }

        // Disponibilità, orari, chiusure, assenze, buffer e anti double booking: tutto in IAppointmentBookingService.
        var result = await _booking.CreateAsync(new BookingCommand(
            request.SalonId,
            customerId,
            request.StartUtc,
            request.Items.Select(i => new BookingItemInput(i.ServiceId, i.OperatorId)).ToList(),
            // La caparra la decide solo il salone: un cliente non può impostarla.
            isManager ? request.DepositAmount : 0m,
            IsStaffBooking: isManager), ct);

        if (!result.Success)
        {
            return result.Failure == BookingFailure.Conflict
                ? Conflict(result.Message)
                : BadRequest(result.Message);
        }

        return CreatedAtAction(
            nameof(GetById),
            new { id = result.AppointmentId },
            new { Id = result.AppointmentId, result.Status, result.TotalPrice });
    }

    public record RescheduleRequest(DateTime StartUtc);

    // POST: api/appointments/{id}/reschedule  (solo staff del salone)
    [HttpPost("{id:guid}/reschedule")]
    public async Task<IActionResult> Reschedule(Guid id, [FromBody] RescheduleRequest request, CancellationToken ct)
    {
        var salonId = await _context.Appointments
            .AsNoTracking()
            .Where(a => a.Id == id)
            .Select(a => (Guid?)a.SalonId)
            .FirstOrDefaultAsync(ct);

        if (salonId is null) return NotFound("Prenotazione non trovata.");
        if (!_currentUser.IsSalonAdminOf(salonId.Value)) return Forbid();

        var result = await _booking.RescheduleAsync(id, request.StartUtc, ct);
        if (result.Success) return NoContent();
        return result.Failure == BookingFailure.Conflict ? Conflict(result.Message) : BadRequest(result.Message);
    }

    // PATCH: api/appointments/{id}/status
    [HttpPatch("{id:guid}/status")]
    public async Task<IActionResult> UpdateStatus(
        Guid id,
        [FromBody] UpdateAppointmentStatusRequest request,
        CancellationToken ct)
    {
        var appointment = await _context.Appointments
            .Include(a => a.Items)
            .FirstOrDefaultAsync(a => a.Id == id, ct);
        if (appointment is null)
            return NotFound("Prenotazione non trovata.");

        // Salone / Admin: qualsiasi stato. Cliente: solo annullare il PROPRIO appuntamento.
        // Operatore: solo Completato / Non presentato sui PROPRI appuntamenti.
        if (!_currentUser.IsSalonAdminOf(appointment.SalonId))
        {
            var isOwnCustomer = _currentUser.CustomerId is Guid cid && appointment.CustomerId == cid;
            var myOperatorIds = _currentUser.OperatorIds;
            var isAssignedOperator = appointment.Items.Any(i => myOperatorIds.Contains(i.OperatorId));

            var allowed = (isOwnCustomer && request.Status == AppointmentStatus.Cancelled)
                          || (isAssignedOperator && (request.Status == AppointmentStatus.Completed
                                                     || request.Status == AppointmentStatus.NoShow));
            if (!allowed)
                return Forbid();

            if (appointment.Status is AppointmentStatus.Cancelled or AppointmentStatus.Completed or AppointmentStatus.NoShow)
                return Conflict("L'appuntamento è già concluso o annullato e non può più essere modificato.");

            // RF-CLI-05: il cliente annulla in autonomia solo entro il limite stabilito dal salone.
            if (isOwnCustomer && request.Status == AppointmentStatus.Cancelled && appointment.Items.Count > 0)
        {
                var freeHours = await _context.Salons
                    .AsNoTracking()
                    .Where(s => s.Id == appointment.SalonId)
                    .Select(s => s.FreeCancellationHours)
                    .FirstAsync(ct);

                var firstStartUtc = appointment.Items.Min(i => i.StartUtc);
                if (DateTime.UtcNow > firstStartUtc.AddHours(-freeHours))
                    return Conflict($"L'annullamento online è consentito fino a {freeHours} ore prima dell'appuntamento. Contatta direttamente il salone.");
            }
        }

        // Riattivare un appuntamento annullato/non presentato: lo slot potrebbe essere stato occupato nel frattempo.
        var reinstating = (request.Status is AppointmentStatus.Confirmed or AppointmentStatus.Draft)
                          && appointment.Status is AppointmentStatus.Cancelled or AppointmentStatus.NoShow;
        if (reinstating)
        {
            var reinstated = await _booking.ReinstateAsync(appointment.Id, request.Status, ct);
            return reinstated.Success ? NoContent() : Conflict(reinstated.Message);
        }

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