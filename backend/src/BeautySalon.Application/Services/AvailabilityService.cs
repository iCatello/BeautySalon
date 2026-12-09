namespace BeautySalon.Application.Services;

using BeautySalon.Application.Common.Interfaces;
using BeautySalon.Domain.Common.Enums;
using Microsoft.EntityFrameworkCore;

/// <summary>
/// Calcolo degli slot liberi. Regola: slot libero = (turno operatore ∩ apertura salone) − pause − assenze
/// − chiusure − appuntamenti esistenti (con buffer e tempo di posa), tutto nel fuso orario del salone.
/// Le stesse regole (SlotPlanner) sono usate anche dalla creazione dell'appuntamento.
/// </summary>
public class AvailabilityService : IAvailabilityService
{
    private readonly ISalonDbContext _context;

    public AvailabilityService(ISalonDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<AvailableSlotResult>> GetAvailableSlotsAsync(
        Guid salonId,
        DateOnly date,
        IReadOnlyList<Guid> serviceIds,
        Guid? operatorId = null,
        CancellationToken ct = default)
    {
        if (serviceIds == null || serviceIds.Count == 0)
            return Array.Empty<AvailableSlotResult>();

        var salon = await _context.Salons
            .AsNoTracking()
            .Include(s => s.OpeningHours)
            .Include(s => s.Closures)
            .FirstOrDefaultAsync(s => s.Id == salonId && s.IsActive, ct);

        if (salon is null)
            return Array.Empty<AvailableSlotResult>();

        var tz = SalonTime.Resolve(salon.TimeZoneId);
        var nowUtc = DateTime.UtcNow;
        var todayLocal = SalonTime.LocalDateOf(nowUtc, tz);

        // RF-DISP-02: niente date nel passato o oltre l'anticipo massimo
        if (date < todayLocal || date > todayLocal.AddDays(salon.MaxAdvanceDays))
            return Array.Empty<AvailableSlotResult>();

        // Chiusure del salone (singole, intervalli o ricorrenze annuali)
        var isClosed = salon.Closures.Any(c => c.IsRecurringYearly
            ? SalonTime.IsDateInRecurringRange(date, c.StartDate, c.EndDate)
            : date >= c.StartDate && date <= c.EndDate);
        if (isClosed)
            return Array.Empty<AvailableSlotResult>();

        // Finestre di apertura del salone (ora locale, già senza pausa).
        // null = nessun orario configurato per il salone -> nessun vincolo oltre ai turni.
        // Orari configurati ma nessuna fascia per questo giorno -> chiuso.
        List<(TimeOnly Start, TimeOnly End)>? salonWindows = null;
        if (salon.OpeningHours.Count > 0)
        {
            salonWindows = new List<(TimeOnly, TimeOnly)>();
            foreach (var oh in salon.OpeningHours.Where(oh => oh.DayOfWeek == date.DayOfWeek))
                salonWindows.AddRange(SlotPlanner.SplitByBreak(oh.OpenTime, oh.CloseTime, oh.BreakStartTime, oh.BreakEndTime));

            if (salonWindows.Count == 0)
                return Array.Empty<AvailableSlotResult>();
        }

        var distinctServiceIds = serviceIds.Distinct().ToList();
        var services = await _context.Services
            .AsNoTracking()
            .Where(s => s.SalonId == salonId && s.IsActive && distinctServiceIds.Contains(s.Id))
            .ToListAsync(ct);

        if (services.Count != distinctServiceIds.Count)
            return Array.Empty<AvailableSlotResult>();

        var operatorsQuery = _context.Operators
            .AsNoTracking()
            .Where(o => o.SalonId == salonId && o.IsActive);

        if (operatorId.HasValue)
            operatorsQuery = operatorsQuery.Where(o => o.Id == operatorId.Value);

        var candidateOperators = await operatorsQuery
            .Include(o => o.OperatorServices)
            .Include(o => o.WorkingSchedules)
            .ToListAsync(ct);

        if (candidateOperators.Count == 0)
            return Array.Empty<AvailableSlotResult>();

        // Assenze e appuntamenti in blocco (una query per tutti gli operatori)
        var dayStartUtc = SalonTime.LocalToUtc(date, TimeOnly.MinValue, tz);
        var dayEndUtc = SalonTime.LocalToUtc(date.AddDays(1), TimeOnly.MinValue, tz);
        var opIds = candidateOperators.Select(o => o.Id).ToList();

        var absences = await _context.OperatorAbsences
            .AsNoTracking()
            .Where(a => opIds.Contains(a.OperatorId) && a.StartUtc < dayEndUtc && a.EndUtc > dayStartUtc)
            .ToListAsync(ct);

        // Il buffer di un appuntamento del giorno prima può arrivare nel giorno: finestra allargata
        var bookedItems = await _context.AppointmentItems
            .AsNoTracking()
            .Where(ai => opIds.Contains(ai.OperatorId)
                         && ai.StartUtc < dayEndUtc
                         && ai.EndUtc > dayStartUtc.AddHours(-12)
                         && ai.Appointment.Status != AppointmentStatus.Cancelled
                         && ai.Appointment.Status != AppointmentStatus.NoShow)
            .Select(ai => new
            {
                ai.OperatorId,
                ai.StartUtc,
                ai.EndUtc,
                ai.Service.ProcessingTimeMinutes,
                ai.Service.BufferTimeMinutes
            })
            .ToListAsync(ct);

        var minAllowedUtc = nowUtc.AddMinutes(salon.MinAdvanceMinutes);
        var interval = salon.SlotIntervalMinutes > 0 ? salon.SlotIntervalMinutes : 15;
        var results = new List<AvailableSlotResult>();

        foreach (var op in candidateOperators)
        {
            var steps = SlotPlanner.BuildSteps(serviceIds, services, op.OperatorServices.ToList(), op.Id);
            if (steps is null)
                continue; // l'operatore non esegue tutti i servizi richiesti

            // Turno dell'operatore (con pausa) ∩ apertura del salone
            var opWindows = op.WorkingSchedules
                .Where(ws => ws.DayOfWeek == date.DayOfWeek)
                .SelectMany(ws => SlotPlanner.SplitByBreak(ws.StartTime, ws.EndTime, ws.BreakStartTime, ws.BreakEndTime))
                .ToList();
            if (opWindows.Count == 0)
                continue;

            var windowsLocal = salonWindows is null ? opWindows : SlotPlanner.Intersect(opWindows, salonWindows);
            if (windowsLocal.Count == 0)
                continue;

            var windowsUtc = windowsLocal
                .Select(w => new TimeRange(SalonTime.LocalToUtc(date, w.Start, tz), SalonTime.LocalToUtc(date, w.End, tz)))
                .ToList();

            // Intervalli in cui l'operatore è occupato: assenze + appuntamenti (con posa e buffer)
            var busy = new List<TimeRange>();
            busy.AddRange(absences.Where(a => a.OperatorId == op.Id).Select(a => new TimeRange(a.StartUtc, a.EndUtc)));
            foreach (var b in bookedItems.Where(b => b.OperatorId == op.Id))
                busy.AddRange(SlotPlanner.BusyRangesOf(b.StartUtc, b.EndUtc, b.ProcessingTimeMinutes, b.BufferTimeMinutes));

            for (var w = 0; w < windowsLocal.Count; w++)
            {
                var startMin = windowsLocal[w].Start.Hour * 60 + windowsLocal[w].Start.Minute;
                var endMin = windowsLocal[w].End.Hour * 60 + windowsLocal[w].End.Minute;

                // Slot allineati alla griglia dell'orologio (es. :00, :15, :30, :45)
                var first = (startMin + interval - 1) / interval * interval;

                for (var minute = first; minute < endMin; minute += interval)
                {
                    var candidateStartUtc = SalonTime.LocalToUtc(
                        date, TimeOnly.FromTimeSpan(TimeSpan.FromMinutes(minute)), tz);

                    if (candidateStartUtc < minAllowedUtc)
                        continue;

                    var plan = SlotPlanner.Build(candidateStartUtc, steps);

                    if (!FitsInWindows(plan, windowsUtc))
                        continue;

                    if (plan.BusyRanges.Any(r => busy.Any(b => b.Overlaps(r))))
                        continue;

                    results.Add(new AvailableSlotResult(
                        op.Id,
                        $"{op.FirstName} {op.LastName}".Trim(),
                        plan.StartUtc,
                        plan.EndUtc,
                        plan.TotalMinutes,
                        plan.TotalPrice));
                }
            }
        }

        return results.OrderBy(r => r.StartUtc).ThenBy(r => r.OperatorName).ToList();
    }

    /// <summary>
    /// Ogni parte "di lavoro" deve stare in una finestra (non può attraversare pausa o chiusura) e
    /// il cliente deve poter finire (anche la posa) entro la chiusura della finestra dell'ultimo servizio.
    /// Il buffer finale può invece sforare l'orario di chiusura.
    /// </summary>
    private static bool FitsInWindows(AppointmentPlan plan, IReadOnlyList<TimeRange> windows)
    {
        foreach (var item in plan.Items)
        {
            if (!windows.Any(w => w.Contains(item.Work)))
                return false;
        }

        var last = plan.Items[^1];
        var lastWindow = windows.First(w => w.Contains(last.Work));
        return plan.EndUtc <= lastWindow.EndUtc;
    }
}
