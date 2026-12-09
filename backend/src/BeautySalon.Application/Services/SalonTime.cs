namespace BeautySalon.Application.Services;

/// <summary>Conversioni tra ora locale del salone e UTC, sicure anche nei cambi ora legale/solare.</summary>
public static class SalonTime
{
    public static TimeZoneInfo Resolve(string? timeZoneId)
    {
        if (string.IsNullOrWhiteSpace(timeZoneId)) return TimeZoneInfo.Utc;
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            return TimeZoneInfo.Utc;
        }
    }

    /// <summary>
    /// Ora locale (senza fuso) -> UTC. Un'ora che non esiste (salto dell'ora legale, es. 02:30 del
    /// 28/03) viene spostata in avanti fino al primo istante valido invece di lanciare un'eccezione.
    /// Un'ora ambigua (ritorno all'ora solare) usa l'ora solare.
    /// </summary>
    public static DateTime LocalToUtc(DateTime local, TimeZoneInfo tz)
    {
        var unspecified = DateTime.SpecifyKind(local, DateTimeKind.Unspecified);
        var guard = 0;
        while (tz.IsInvalidTime(unspecified) && guard++ < 8)
            unspecified = unspecified.AddMinutes(30);

        return TimeZoneInfo.ConvertTimeToUtc(unspecified, tz);
    }

    public static DateTime LocalToUtc(DateOnly date, TimeOnly time, TimeZoneInfo tz) =>
        LocalToUtc(date.ToDateTime(time), tz);

    public static DateTime UtcToLocal(DateTime utc, TimeZoneInfo tz) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), tz);

    public static DateOnly LocalDateOf(DateTime utc, TimeZoneInfo tz) =>
        DateOnly.FromDateTime(UtcToLocal(utc, tz));

    /// <summary>Normalizza un DateTime ricevuto da JSON a UTC (un valore senza fuso è considerato UTC).</summary>
    public static DateTime NormalizeUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };

    /// <summary>
    /// Chiusura ricorrente ogni anno (festività): confronta solo mese e giorno, quindi funziona
    /// per il 29 febbraio (anni non bisestili) e per intervalli a cavallo d'anno (es. 24/12 - 06/01).
    /// </summary>
    public static bool IsDateInRecurringRange(DateOnly target, DateOnly start, DateOnly end)
    {
        var t = target.Month * 100 + target.Day;
        var s = start.Month * 100 + start.Day;
        var e = end.Month * 100 + end.Day;

        return s <= e
            ? t >= s && t <= e
            : t >= s || t <= e;
    }
}
