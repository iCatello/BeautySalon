namespace BeautySalon.Application.Services;

using BeautySalon.Application.Common.Interfaces;
using BeautySalon.Domain.Common.Enums;
using BeautySalon.Domain.Enums;
using Microsoft.EntityFrameworkCore;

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

        var tz = ResolveTimeZone(salon.TimeZoneId);
        var nowUtc = DateTime.UtcNow;
        var nowLocal = TimeZoneInfo.ConvertTimeFromUtc(nowUtc, tz);
        var todayLocal = DateOnly.FromDateTime(nowLocal);

        // RF-DISP-02: escludi date nel passato o oltre MaxAdvanceDays
        if (date < todayLocal || date > todayLocal.AddDays(salon.MaxAdvanceDays))
            return Array.Empty<AvailableSlotResult>();

        // Verifica chiusure salone (singole, intervalli o ricorrenze annuali)
        var isClosed = salon.Closures.Any(c =>
            (!c.IsRecurringYearly && date >= c.StartDate && date <= c.EndDate) ||
            (c.IsRecurringYearly && IsDateInRecurringRange(date, c.StartDate, c.EndDate)));

        if (isClosed)
            return Array.Empty<AvailableSlotResult>();

        // Orari di apertura del salone per quel giorno (se configurati)
        var dayOpeningHours = salon.OpeningHours
            .Where(oh => oh.DayOfWeek == date.DayOfWeek)
            .ToList();

        // Carica servizi richiesti appartenenti al salone e attivi
        var services = await _context.Services
            .AsNoTracking()
            .Where(s => s.SalonId == salonId && s.IsActive && serviceIds.Contains(s.Id))
            .ToListAsync(ct);

        if (services.Count != serviceIds.Distinct().Count())
            return Array.Empty<AvailableSlotResult>();

        // Carica operatori candidati con turni e competenze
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

        // Carica in blocco assenze e appuntamenti del giorno (conversione locale -> UTC)
        var dayStartLocal = date.ToDateTime(TimeOnly.MinValue);
        var dayEndLocal = date.AddDays(1).ToDateTime(TimeOnly.MinValue);
        var dayStartUtc = TimeZoneInfo.ConvertTimeToUtc(dayStartLocal, tz);
        var dayEndUtc = TimeZoneInfo.ConvertTimeToUtc(dayEndLocal, tz);

        var opIds = candidateOperators.Select(o => o.Id).ToList();

        var allAbsences = await _context.OperatorAbsences
            .AsNoTracking()
            .Where(a => opIds.Contains(a.OperatorId) && a.StartUtc < dayEndUtc && a.EndUtc > dayStartUtc)
            .ToListAsync(ct);

        var allBookedItems = await _context.AppointmentItems
            .AsNoTracking()
            .Where(ai => opIds.Contains(ai.OperatorId)
                && ai.StartUtc < dayEndUtc
                && ai.EndUtc > dayStartUtc
                && ai.Appointment.Status != AppointmentStatus.Cancelled)
            .ToListAsync(ct);

        var minAllowedUtc = nowUtc.AddMinutes(salon.MinAdvanceMinutes);
        var slotInterval = TimeSpan.FromMinutes(salon.SlotIntervalMinutes > 0 ? salon.SlotIntervalMinutes : 15);
        var results = new List<AvailableSlotResult>();

        foreach (var op in candidateOperators)
        {
            var canPerformAll = serviceIds.All(sid => op.OperatorServices.Any(os => os.ServiceId == sid));
            if (!canPerformAll)
                continue;

            var schedule = op.WorkingSchedules.FirstOrDefault(ws => ws.DayOfWeek == date.DayOfWeek);
            if (schedule is null)
                continue;

            // Calcola durata totale, tempo di posa e prezzo
            int totalDurationMinutes = 0;
            decimal totalPrice = 0m;
            foreach (var sid in serviceIds)
            {
                var svc = services.First(s => s.Id == sid);
                var opSvc = op.OperatorServices.First(os => os.ServiceId == sid);
                var dur = opSvc.CustomDurationMinutes ?? svc.DefaultDurationMinutes;
                // RF-DISP-04: buffer applicato dopo ciascun servizio
                totalDurationMinutes += dur + svc.BufferTimeMinutes;
                totalPrice += opSvc.CustomPrice ?? svc.DefaultPrice;
            }

            if (totalDurationMinutes <= 0)
                continue;

            // Conversione turno locale -> UTC (RF-DISP-01)
            var shiftStartLocal = date.ToDateTime(schedule.StartTime);
            var shiftEndLocal = date.ToDateTime(schedule.EndTime);

            // Intersezione con orario apertura salone se configurato
            if (dayOpeningHours.Count > 0)
            {
                var salonOpen = dayOpeningHours.Min(oh => oh.OpenTime);
                var salonClose = dayOpeningHours.Max(oh => oh.CloseTime);
                if (schedule.StartTime < salonOpen) shiftStartLocal = date.ToDateTime(salonOpen);
                if (schedule.EndTime > salonClose) shiftEndLocal = date.ToDateTime(salonClose);
            }

            if (shiftEndLocal <= shiftStartLocal)
                continue;

            var shiftStartUtc = TimeZoneInfo.ConvertTimeToUtc(shiftStartLocal, tz);
            var shiftEndUtc = TimeZoneInfo.ConvertTimeToUtc(shiftEndLocal, tz);

            DateTime? breakStartUtc = schedule.BreakStartTime.HasValue
                ? TimeZoneInfo.ConvertTimeToUtc(date.ToDateTime(schedule.BreakStartTime.Value), tz)
                : null;
            DateTime? breakEndUtc = schedule.BreakEndTime.HasValue
                ? TimeZoneInfo.ConvertTimeToUtc(date.ToDateTime(schedule.BreakEndTime.Value), tz)
                : null;

            var opAbsences = allAbsences.Where(a => a.OperatorId == op.Id).ToList();
            var opBooked = allBookedItems.Where(b => b.OperatorId == op.Id).ToList();

            var currentStartUtc = shiftStartUtc;
            while (currentStartUtc.AddMinutes(totalDurationMinutes) <= shiftEndUtc)
            {
                var currentEndUtc = currentStartUtc.AddMinutes(totalDurationMinutes);

                if (currentStartUtc >= minAllowedUtc)
                {
                    bool overlapsBreak = breakStartUtc.HasValue && breakEndUtc.HasValue &&
                        currentStartUtc < breakEndUtc.Value && currentEndUtc > breakStartUtc.Value;

                    bool overlapsAbsence = opAbsences.Any(a =>
                        currentStartUtc < a.EndUtc && currentEndUtc > a.StartUtc);

                    bool overlapsBooking = opBooked.Any(b =>
                        currentStartUtc < b.EndUtc && currentEndUtc > b.StartUtc);

                    if (!overlapsBreak && !overlapsAbsence && !overlapsBooking)
                    {
                        results.Add(new AvailableSlotResult(
                            op.Id,
                            $"{op.FirstName} {op.LastName}".Trim(),
                            currentStartUtc,
                            currentEndUtc,
                            totalDurationMinutes,
                            totalPrice));
                    }
                }

                currentStartUtc = currentStartUtc.Add(slotInterval);
            }
        }

        return results.OrderBy(r => r.StartUtc).ThenBy(r => r.OperatorName).ToList();
    }

    private static TimeZoneInfo ResolveTimeZone(string timeZoneId)
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch
        {
            return TimeZoneInfo.Utc;
        }
    }

    private static bool IsDateInRecurringRange(DateOnly target, DateOnly start, DateOnly end)
    {
        var s = new DateOnly(target.Year, start.Month, start.Day);
        var e = new DateOnly(target.Year, end.Month, end.Day);
        return target >= s && target <= e;
    }
}
