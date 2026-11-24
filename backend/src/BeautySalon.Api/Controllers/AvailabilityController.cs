namespace BeautySalon.Api.Controllers;

using BeautySalon.Api.DTOs;
using BeautySalon.Application.Common.Interfaces;
using BeautySalon.Domain.Common.Enums;
using BeautySalon.Domain.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[ApiController]
[Route("api/[controller]")]
public class AvailabilityController : ControllerBase
{
    private readonly ISalonDbContext _context;

    public AvailabilityController(ISalonDbContext context)
    {
        _context = context;
    }

    [HttpPost("slots")]
    public async Task<ActionResult<IEnumerable<AvailableSlotDto>>> GetAvailableSlots(
        [FromBody] AvailabilityQuery query,
        CancellationToken ct)
    {
        if (query.ServiceIds == null || query.ServiceIds.Count == 0)
            return BadRequest("Selezionare almeno un servizio.");

        var salon = await _context.Salons
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == query.SalonId, ct);

        if (salon is null)
            return NotFound("Salone non trovato.");

        // Identifica gli operatori candidati
        var operatorsQuery = _context.Operators
            .AsNoTracking()
            .Where(o => o.SalonId == query.SalonId && o.IsActive);

        if (query.OperatorId.HasValue)
        {
            operatorsQuery = operatorsQuery.Where(o => o.Id == query.OperatorId.Value);
        }

        var candidateOperators = await operatorsQuery
            .Include(o => o.OperatorServices)
            .Include(o => o.WorkingSchedules)
            .ToListAsync(ct);

        var services = await _context.Services
            .AsNoTracking()
            .Where(s => query.ServiceIds.Contains(s.Id))
            .ToListAsync(ct);

        if (services.Count != query.ServiceIds.Count)
            return BadRequest("Uno o più servizi selezionati non sono validi.");

        var dayOfWeek = query.Date.DayOfWeek;
        var dayStartUtc = query.Date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var dayEndUtc = query.Date.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);

        var availableSlots = new List<AvailableSlotDto>();

        foreach (var op in candidateOperators)
        {
            // 1. Verifica che l'operatore possa eseguire TUTTI i servizi richiesti
            var canPerformAll = query.ServiceIds.All(sid =>
                op.OperatorServices.Any(os => os.ServiceId == sid));

            if (!canPerformAll)
                continue;

            // 2. Calcolo durata totale e prezzo totale per l'operatore
            int totalDurationMinutes = 0;
            decimal totalPrice = 0;
            int maxBufferMinutes = 0;

            foreach (var service in services)
            {
                var opService = op.OperatorServices.First(os => os.ServiceId == service.Id);
                var duration = opService.CustomDurationMinutes ?? service.DefaultDurationMinutes;
                var price = opService.CustomPrice ?? service.DefaultPrice;

                totalDurationMinutes += duration;
                totalPrice += price;
                maxBufferMinutes = Math.Max(maxBufferMinutes, service.BufferTimeMinutes);
            }

            var totalBlockMinutes = totalDurationMinutes + maxBufferMinutes;

            // 3. Orario di lavoro per il giorno della settimana
            var schedule = op.WorkingSchedules.FirstOrDefault(ws => ws.DayOfWeek == dayOfWeek);
            if (schedule is null)
                continue; // Non lavora in questo giorno

            // 4. Carica assenze dell'operatore nel giorno
            var absences = await _context.OperatorAbsences
                .AsNoTracking()
                .Where(a => a.OperatorId == op.Id && a.StartUtc < dayEndUtc && a.EndUtc > dayStartUtc)
                .ToListAsync(ct);

            // 5. Carica appuntamenti già presi nel giorno
            var existingItems = await _context.AppointmentItems
                .AsNoTracking()
                .Where(ai => ai.OperatorId == op.Id &&
                             ai.Appointment.Status != AppointmentStatus.Cancelled &&
                             ai.Appointment.Status != AppointmentStatus.NoShow &&
                             ai.StartUtc < dayEndUtc && ai.EndUtc > dayStartUtc)
                .ToListAsync(ct);

            // 6. Genera finestre temporali di lavoro escludendo la pausa pranzo
            var workWindows = new List<(DateTime Start, DateTime End)>();
            var shiftStartUtc = query.Date.ToDateTime(schedule.StartTime, DateTimeKind.Utc);
            var shiftEndUtc = query.Date.ToDateTime(schedule.EndTime, DateTimeKind.Utc);

            if (schedule.BreakStartTime.HasValue && schedule.BreakEndTime.HasValue)
            {
                var breakStartUtc = query.Date.ToDateTime(schedule.BreakStartTime.Value, DateTimeKind.Utc);
                var breakEndUtc = query.Date.ToDateTime(schedule.BreakEndTime.Value, DateTimeKind.Utc);

                if (shiftStartUtc < breakStartUtc)
                    workWindows.Add((shiftStartUtc, breakStartUtc));
                if (breakEndUtc < shiftEndUtc)
                    workWindows.Add((breakEndUtc, shiftEndUtc));
            }
            else
            {
                workWindows.Add((shiftStartUtc, shiftEndUtc));
            }

            // 7. Scansione a slot (passo di 15 minuti)
            var slotInterval = TimeSpan.FromMinutes(15);
            var requiredDuration = TimeSpan.FromMinutes(totalBlockMinutes);

            foreach (var window in workWindows)
            {
                var currentSlotStart = window.Start;

                while (currentSlotStart + requiredDuration <= window.End)
                {
                    var currentSlotEnd = currentSlotStart.AddMinutes(totalDurationMinutes);
                    var currentBlockEnd = currentSlotStart.Add(requiredDuration);

                    // Verifica sovrapposizione con assenze
                    bool overlapsAbsence = absences.Any(a =>
                        currentSlotStart < a.EndUtc && currentBlockEnd > a.StartUtc);

                    // Verifica sovrapposizione con altri appuntamenti
                    bool overlapsAppointment = existingItems.Any(ai =>
                        currentSlotStart < ai.EndUtc && currentBlockEnd > ai.StartUtc);

                    if (!overlapsAbsence && !overlapsAppointment)
                    {
                        availableSlots.Add(new AvailableSlotDto(
                            op.Id,
                            $"{op.FirstName} {op.LastName}",
                            currentSlotStart,
                            currentSlotEnd,
                            totalDurationMinutes,
                            totalPrice
                        ));
                    }

                    currentSlotStart = currentSlotStart.Add(slotInterval);
                }
            }
        }

        return Ok(availableSlots.OrderBy(s => s.StartUtc).ThenBy(s => s.OperatorName));
    }
}