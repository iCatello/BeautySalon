namespace BeautySalon.Application.Services;

using BeautySalon.Domain.Entities;

/// <summary>Intervallo di tempo [StartUtc, EndUtc).</summary>
public readonly record struct TimeRange(DateTime StartUtc, DateTime EndUtc)
{
    public bool Overlaps(TimeRange other) => StartUtc < other.EndUtc && other.StartUtc < EndUtc;
    public bool Contains(TimeRange other) => StartUtc <= other.StartUtc && other.EndUtc <= EndUtc;
}

/// <summary>Un servizio da eseguire, con durata/prezzo già risolti per l'operatore.</summary>
public record PlanStep(
    Guid ServiceId,
    Guid OperatorId,
    int DurationMinutes,
    int ProcessingMinutes,
    int BufferMinutes,
    decimal Price);

public record PlannedItem(
    Guid ServiceId,
    Guid OperatorId,
    DateTime StartUtc,
    DateTime EndUtc,
    decimal Price,
    /// <summary>Parte in cui l'operatore lavora davvero (durata meno tempo di posa).</summary>
    TimeRange Work,
    /// <summary>Tempo di riordino dopo il servizio (può essere vuoto).</summary>
    TimeRange Buffer);

public record AppointmentPlan(IReadOnlyList<PlannedItem> Items, DateTime StartUtc, DateTime EndUtc, decimal TotalPrice)
{
    public int TotalMinutes => (int)Math.Round((EndUtc - StartUtc).TotalMinutes);
    public IEnumerable<TimeRange> BusyRanges => Items.SelectMany(i => new[] { i.Work, i.Buffer }).Where(r => r.EndUtc > r.StartUtc);
}

/// <summary>
/// Regole di tempo condivise da calcolo disponibilità e creazione appuntamento (stesso risultato in entrambi).
///
///  - Durata del servizio: tempo che il cliente passa in salone per quel servizio.
///  - Tempo di posa: ultima parte della durata in cui l'operatore è LIBERO (il cliente attende).
///    L'operatore è occupato per (durata - posa).
///  - Buffer: tempo di riordino DOPO il servizio in cui l'operatore è occupato.
///  - Più servizi: in sequenza; il successivo inizia dopo la fine del precedente più il suo buffer.
///  - Un appuntamento salvato memorizza StartUtc/EndUtc del servizio (senza buffer): buffer e posa si
///    ricavano dal servizio, così modifiche successive al listino valgono anche per il passato.
/// </summary>
public static class SlotPlanner
{
    public static AppointmentPlan Build(DateTime startUtc, IReadOnlyList<PlanStep> steps)
    {
        var items = new List<PlannedItem>(steps.Count);
        var cursor = startUtc;
        decimal total = 0m;

        foreach (var step in steps)
        {
            var end = cursor.AddMinutes(step.DurationMinutes);
            var (work, buffer) = Ranges(cursor, end, step.ProcessingMinutes, step.BufferMinutes);

            items.Add(new PlannedItem(step.ServiceId, step.OperatorId, cursor, end, step.Price, work, buffer));
            total += step.Price;
            cursor = end.AddMinutes(Math.Max(0, step.BufferMinutes));
        }

        var planEnd = items.Count > 0 ? items[^1].EndUtc : startUtc;
        return new AppointmentPlan(items, startUtc, planEnd, total);
    }

    /// <summary>Intervalli in cui l'operatore è occupato per un servizio già memorizzato.</summary>
    public static IEnumerable<TimeRange> BusyRangesOf(DateTime startUtc, DateTime endUtc, int processingMinutes, int bufferMinutes)
    {
        var (work, buffer) = Ranges(startUtc, endUtc, processingMinutes, bufferMinutes);
        yield return work;
        if (buffer.EndUtc > buffer.StartUtc) yield return buffer;
    }

    private static (TimeRange Work, TimeRange Buffer) Ranges(DateTime start, DateTime end, int processing, int buffer)
    {
        var duration = Math.Max(1, (int)Math.Round((end - start).TotalMinutes));
        var posa = Math.Clamp(processing, 0, duration - 1); // l'operatore lavora almeno 1 minuto
        var workEnd = end.AddMinutes(-posa);
        var bufferEnd = end.AddMinutes(Math.Max(0, buffer));

        return (new TimeRange(start, workEnd), new TimeRange(end, bufferEnd));
    }

    /// <summary>
    /// Passi del piano per un operatore, con durata/prezzo personalizzati se presenti.
    /// Null se l'operatore non esegue uno dei servizi richiesti.
    /// </summary>
    public static List<PlanStep>? BuildSteps(
        IReadOnlyList<Guid> serviceIdsInOrder,
        IReadOnlyCollection<Service> services,
        IReadOnlyCollection<OperatorService> operatorServices,
        Guid operatorId)
    {
        var steps = new List<PlanStep>(serviceIdsInOrder.Count);
        foreach (var serviceId in serviceIdsInOrder)
        {
            var service = services.FirstOrDefault(s => s.Id == serviceId);
            var link = operatorServices.FirstOrDefault(os => os.ServiceId == serviceId && os.OperatorId == operatorId);
            if (service is null || link is null) return null;

            var duration = link.CustomDurationMinutes ?? service.DefaultDurationMinutes;
            if (duration <= 0) return null;

            steps.Add(new PlanStep(
                serviceId,
                operatorId,
                duration,
                service.ProcessingTimeMinutes,
                service.BufferTimeMinutes,
                link.CustomPrice ?? service.DefaultPrice));
        }

        return steps;
    }

    /// <summary>
    /// Finestre di lavoro [start, end) di un giorno, in ora locale, dopo aver tolto l'eventuale pausa.
    /// </summary>
    public static List<(TimeOnly Start, TimeOnly End)> SplitByBreak(
        TimeOnly start, TimeOnly end, TimeOnly? breakStart, TimeOnly? breakEnd)
    {
        var result = new List<(TimeOnly, TimeOnly)>();
        if (end <= start) return result;

        var hasBreak = breakStart.HasValue && breakEnd.HasValue
                       && breakStart.Value < breakEnd.Value
                       && breakStart.Value > start && breakEnd.Value < end;
        if (!hasBreak)
        {
            result.Add((start, end));
            return result;
        }

        result.Add((start, breakStart!.Value));
        result.Add((breakEnd!.Value, end));
        return result;
    }

    /// <summary>Intersezione di due insiemi di finestre locali.</summary>
    public static List<(TimeOnly Start, TimeOnly End)> Intersect(
        IReadOnlyList<(TimeOnly Start, TimeOnly End)> a,
        IReadOnlyList<(TimeOnly Start, TimeOnly End)> b)
    {
        var result = new List<(TimeOnly, TimeOnly)>();
        foreach (var x in a)
        {
            foreach (var y in b)
            {
                var s = x.Start > y.Start ? x.Start : y.Start;
                var e = x.End < y.End ? x.End : y.End;
                if (e > s) result.Add((s, e));
            }
        }

        return result.OrderBy(r => r.Item1).ToList();
    }
}
