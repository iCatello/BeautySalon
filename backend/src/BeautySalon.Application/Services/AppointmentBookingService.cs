namespace BeautySalon.Application.Services;

using BeautySalon.Application.Common.Interfaces;
using BeautySalon.Domain.Common.Enums;
using BeautySalon.Domain.Entities;
using Microsoft.EntityFrameworkCore;

/// <summary>
/// Creazione di un appuntamento con le STESSE regole del calcolo disponibilità (SlotPlanner) e senza
/// doppie prenotazioni: le richieste sullo stesso operatore sono serializzate con un advisory lock di
/// PostgreSQL dentro una transazione, e la verifica di disponibilità viene ripetuta DOPO aver preso il lock.
/// </summary>
public class AppointmentBookingService : IAppointmentBookingService
{
    private const string SlotNoLongerAvailable = "Lo slot scelto non è più disponibile. Seleziona un altro orario.";

    private readonly ISalonDbContext _context;
    private readonly IAvailabilityService _availability;

    public AppointmentBookingService(ISalonDbContext context, IAvailabilityService availability)
    {
        _context = context;
        _availability = availability;
    }

    public async Task<BookingResult> CreateAsync(BookingCommand cmd, CancellationToken ct = default)
    {
        if (cmd.Items is null || cmd.Items.Count == 0)
            return Fail(BookingFailure.Invalid, "Inserire almeno un servizio.");

        var startUtc = SalonTime.NormalizeUtc(cmd.StartUtc);

        var salon = await _context.Salons.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == cmd.SalonId && s.IsActive, ct);
        if (salon is null)
            return Fail(BookingFailure.Invalid, "Il salone specificato non esiste o non è attivo.");

        if (!await _context.Customers.AnyAsync(c => c.Id == cmd.CustomerId, ct))
            return Fail(BookingFailure.Invalid, "Cliente specificato non trovato.");

        var tz = SalonTime.Resolve(salon.TimeZoneId);
        var localDate = SalonTime.LocalDateOf(startUtc, tz);

        // Servizi: devono essere del salone e attivi
        var serviceIds = cmd.Items.Select(i => i.ServiceId).ToList();
        var distinctServiceIds = serviceIds.Distinct().ToList();
        var services = await _context.Services.AsNoTracking()
            .Where(s => s.SalonId == cmd.SalonId && s.IsActive && distinctServiceIds.Contains(s.Id))
            .ToListAsync(ct);

        foreach (var id in distinctServiceIds)
        {
            if (services.All(s => s.Id != id))
                return Fail(BookingFailure.Invalid, $"Servizio con ID {id} non trovato per questo salone.");
        }

        // Operatore di ogni servizio
        var requested = cmd.Items.Where(i => i.OperatorId.HasValue).Select(i => i.OperatorId!.Value).Distinct().ToList();
        var itemOperators = new Guid[cmd.Items.Count];

        if (!cmd.IsStaffBooking && requested.Count > 1)
            return Fail(BookingFailure.Invalid, "Per ora tutti i servizi devono essere eseguiti dallo stesso operatore.");

        if (requested.Count == 0 || (requested.Count > 1 && cmd.Items.Any(i => !i.OperatorId.HasValue)))
        {
            if (requested.Count > 1)
                return Fail(BookingFailure.Invalid, "Specificare l'operatore per ogni servizio.");

            // RF-DISP-06: primo operatore realmente disponibile nello slot richiesto
            var slots = await _availability.GetAvailableSlotsAsync(cmd.SalonId, localDate, serviceIds, null, ct);
            var pick = slots.FirstOrDefault(s => SameInstant(s.StartUtc, startUtc));
            if (pick is null)
                return Fail(BookingFailure.Conflict, SlotNoLongerAvailable);

            Array.Fill(itemOperators, pick.OperatorId);
        }
        else
        {
            for (var i = 0; i < cmd.Items.Count; i++)
                itemOperators[i] = cmd.Items[i].OperatorId ?? requested[0];
        }

        var operatorIds = itemOperators.Distinct().OrderBy(x => x).ToList();

        // Gli operatori devono appartenere al salone ed essere attivi
        var validOperators = await _context.Operators.AsNoTracking()
            .Where(o => operatorIds.Contains(o.Id) && o.SalonId == cmd.SalonId && o.IsActive)
            .Select(o => o.Id)
            .ToListAsync(ct);
        if (validOperators.Count != operatorIds.Count)
            return Fail(BookingFailure.Invalid, "Operatore non valido per questo salone.");

        // ... ed abilitati ai servizi richiesti
        var operatorServices = await _context.OperatorServices.AsNoTracking()
            .Where(os => operatorIds.Contains(os.OperatorId) && distinctServiceIds.Contains(os.ServiceId))
            .ToListAsync(ct);

        var steps = new List<PlanStep>(cmd.Items.Count);
        for (var i = 0; i < cmd.Items.Count; i++)
        {
            var single = SlotPlanner.BuildSteps(new[] { cmd.Items[i].ServiceId }, services, operatorServices, itemOperators[i]);
            if (single is null)
            {
                var name = services.First(s => s.Id == cmd.Items[i].ServiceId).Name;
                return Fail(BookingFailure.Invalid, $"L'operatore scelto non esegue il servizio '{name}'.");
            }

            steps.Add(single[0]);
        }

        var plan = SlotPlanner.Build(startUtc, steps);

        // RF-DISP-07 + anti double booking: lock per operatore, verifica e salvataggio nella stessa transazione
        var strategy = _context.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            _context.ChangeTracker.Clear();
            await using var tx = await _context.Database.BeginTransactionAsync(ct);

            // Ordine fisso (per Id) dei lock: nessun deadlock tra prenotazioni con più operatori
            foreach (var operatorId in operatorIds)
            {
                var key = operatorId.ToString();
                await _context.Database.ExecuteSqlInterpolatedAsync(
                    $"SELECT pg_advisory_xact_lock(hashtextextended({key}, 0))", ct);
            }

            if (!cmd.IsStaffBooking)
            {
                // Il cliente può prenotare solo uno slot offerto dal motore (orari, chiusure, assenze, pause, buffer)
                var slots = await _availability.GetAvailableSlotsAsync(cmd.SalonId, localDate, serviceIds, operatorIds[0], ct);
                if (!slots.Any(s => s.OperatorId == operatorIds[0] && SameInstant(s.StartUtc, startUtc)))
                    return Fail(BookingFailure.Conflict, SlotNoLongerAvailable);
            }
            else if (await HasConflictAsync(plan, ct))
            {
                return Fail(BookingFailure.Conflict, "L'operatore non è disponibile nell'orario richiesto.");
            }

            var appointment = new Appointment
            {
                SalonId = cmd.SalonId,
                CustomerId = cmd.CustomerId,
                Status = AppointmentStatus.Confirmed,
                TotalPrice = plan.TotalPrice,
                DepositAmount = cmd.IsStaffBooking ? cmd.DepositAmount : 0m,
                Notes = cmd.Notes,
                Source = cmd.IsStaffBooking ? "Manual" : "Online",
                Items = plan.Items.Select(i => new AppointmentItem
                {
                    ServiceId = i.ServiceId,
                    OperatorId = i.OperatorId,
                    StartUtc = i.StartUtc,
                    EndUtc = i.EndUtc,
                    AppliedPrice = i.Price
                }).ToList()
            };

            _context.Appointments.Add(appointment);
            await _context.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            return new BookingResult(BookingFailure.None, null, appointment.Id, appointment.Status, appointment.TotalPrice);
        });
    }

    public async Task<BookingResult> RescheduleAsync(Guid appointmentId, DateTime newStartUtc, CancellationToken ct = default)
    {
        var startUtc = SalonTime.NormalizeUtc(newStartUtc);

        var existing = await _context.Appointments.AsNoTracking()
            .Include(a => a.Items).ThenInclude(i => i.Service)
            .FirstOrDefaultAsync(a => a.Id == appointmentId, ct);

        if (existing is null || existing.Items.Count == 0)
            return Fail(BookingFailure.Invalid, "Prenotazione non trovata.");

        if (existing.Status is AppointmentStatus.Cancelled or AppointmentStatus.Completed or AppointmentStatus.NoShow)
            return Fail(BookingFailure.Conflict, "Solo gli appuntamenti attivi possono essere spostati.");

        if (startUtc < DateTime.UtcNow.AddMinutes(-5))
            return Fail(BookingFailure.Invalid, "Non si può spostare un appuntamento nel passato.");

        // Si mantengono servizi, operatori, durate e prezzi già concordati
        var ordered = existing.Items.OrderBy(i => i.StartUtc).ToList();
        var steps = ordered.Select(i => new PlanStep(
            i.ServiceId,
            i.OperatorId,
            Math.Max(1, (int)Math.Round((i.EndUtc - i.StartUtc).TotalMinutes)),
            i.Service.ProcessingTimeMinutes,
            i.Service.BufferTimeMinutes,
            i.AppliedPrice)).ToList();

        var plan = SlotPlanner.Build(startUtc, steps);
        var operatorIds = plan.Items.Select(i => i.OperatorId).Distinct().OrderBy(x => x).ToList();

        var strategy = _context.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            _context.ChangeTracker.Clear();
            await using var tx = await _context.Database.BeginTransactionAsync(ct);
            await LockOperatorsAsync(operatorIds, ct);

            if (await HasConflictAsync(plan, ct, excludeAppointmentId: appointmentId))
                return Fail(BookingFailure.Conflict, "L'operatore non è disponibile nel nuovo orario.");

            var tracked = await _context.Appointments.Include(a => a.Items).FirstAsync(a => a.Id == appointmentId, ct);
            var trackedItems = tracked.Items.OrderBy(i => i.StartUtc).ToList();
            for (var i = 0; i < trackedItems.Count && i < plan.Items.Count; i++)
            {
                trackedItems[i].StartUtc = plan.Items[i].StartUtc;
                trackedItems[i].EndUtc = plan.Items[i].EndUtc;
            }

            await _context.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            return new BookingResult(BookingFailure.None, null, tracked.Id, tracked.Status, tracked.TotalPrice);
        });
    }

    public async Task<BookingResult> ReinstateAsync(Guid appointmentId, AppointmentStatus newStatus, CancellationToken ct = default)
    {
        var existing = await _context.Appointments.AsNoTracking()
            .Include(a => a.Items).ThenInclude(i => i.Service)
            .FirstOrDefaultAsync(a => a.Id == appointmentId, ct);

        if (existing is null || existing.Items.Count == 0)
            return Fail(BookingFailure.Invalid, "Prenotazione non trovata.");

        var items = existing.Items.OrderBy(i => i.StartUtc).Select(i =>
        {
            var ranges = SlotPlanner.BusyRangesOf(i.StartUtc, i.EndUtc, i.Service.ProcessingTimeMinutes, i.Service.BufferTimeMinutes).ToList();
            var buffer = ranges.Count > 1 ? ranges[1] : new TimeRange(i.EndUtc, i.EndUtc);
            return new PlannedItem(i.ServiceId, i.OperatorId, i.StartUtc, i.EndUtc, i.AppliedPrice, ranges[0], buffer);
        }).ToList();

        var plan = new AppointmentPlan(items, items[0].StartUtc, items.Max(i => i.EndUtc), items.Sum(i => i.Price));
        var operatorIds = items.Select(i => i.OperatorId).Distinct().OrderBy(x => x).ToList();

        var strategy = _context.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            _context.ChangeTracker.Clear();
            await using var tx = await _context.Database.BeginTransactionAsync(ct);
            await LockOperatorsAsync(operatorIds, ct);

            if (await HasConflictAsync(plan, ct, excludeAppointmentId: appointmentId))
                return Fail(BookingFailure.Conflict, "Lo slot è stato nel frattempo occupato da un'altra prenotazione: impossibile ripristinare.");

            var tracked = await _context.Appointments.FirstAsync(a => a.Id == appointmentId, ct);
            tracked.Status = newStatus;
            tracked.CancellationReason = null;
            tracked.CancelledAtUtc = null;

            await _context.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            return new BookingResult(BookingFailure.None, null, tracked.Id, tracked.Status, tracked.TotalPrice);
        });
    }

    // Ordine fisso (per Id) dei lock: nessun deadlock tra operazioni con più operatori
    private async Task LockOperatorsAsync(IEnumerable<Guid> operatorIds, CancellationToken ct)
    {
        foreach (var operatorId in operatorIds)
        {
            var key = operatorId.ToString();
            await _context.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT pg_advisory_xact_lock(hashtextextended({key}, 0))", ct);
        }
    }

    /// <summary>True se un intervallo del piano si sovrappone a un altro appuntamento dello stesso operatore.</summary>
    private async Task<bool> HasConflictAsync(AppointmentPlan plan, CancellationToken ct, Guid? excludeAppointmentId = null)
    {
        var from = plan.StartUtc.AddHours(-12);
        var to = plan.EndUtc.AddHours(12);

        foreach (var operatorId in plan.Items.Select(i => i.OperatorId).Distinct())
        {
            var existing = await _context.AppointmentItems.AsNoTracking()
                .Where(ai => ai.OperatorId == operatorId
                             && (excludeAppointmentId == null || ai.AppointmentId != excludeAppointmentId)
                             && ai.StartUtc < to && ai.EndUtc > from
                             && ai.Appointment.Status != AppointmentStatus.Cancelled
                             && ai.Appointment.Status != AppointmentStatus.NoShow)
                .Select(ai => new { ai.StartUtc, ai.EndUtc, ai.Service.ProcessingTimeMinutes, ai.Service.BufferTimeMinutes })
                .ToListAsync(ct);

            var busy = existing
                .SelectMany(e => SlotPlanner.BusyRangesOf(e.StartUtc, e.EndUtc, e.ProcessingTimeMinutes, e.BufferTimeMinutes))
                .ToList();

            var mine = plan.Items
                .Where(i => i.OperatorId == operatorId)
                .SelectMany(i => new[] { i.Work, i.Buffer })
                .Where(r => r.EndUtc > r.StartUtc);

            if (mine.Any(m => busy.Any(b => b.Overlaps(m))))
                return true;
        }

        return false;
    }

    private static bool SameInstant(DateTime a, DateTime b) => Math.Abs((a - b).TotalSeconds) < 1;

    private static BookingResult Fail(BookingFailure failure, string message) => new(failure, message);
}
