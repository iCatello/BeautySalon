using BeautySalon.Application.Services;
using Xunit;

namespace BeautySalon.Application.Tests;

public class SalonTimeTests
{
    private static readonly TimeZoneInfo Rome = TimeZoneInfo.FindSystemTimeZoneById("Europe/Rome");

    [Fact]
    public void LocalToUtc_Inverno_UsaUtcPiuUno()
    {
        var utc = SalonTime.LocalToUtc(new DateOnly(2027, 1, 15), new TimeOnly(9, 0), Rome);
        Assert.Equal(new DateTime(2027, 1, 15, 8, 0, 0, DateTimeKind.Utc), utc);
        Assert.Equal(DateTimeKind.Utc, utc.Kind);
    }

    [Fact]
    public void LocalToUtc_Estate_UsaUtcPiuDue()
    {
        var utc = SalonTime.LocalToUtc(new DateOnly(2027, 7, 15), new TimeOnly(9, 0), Rome);
        Assert.Equal(new DateTime(2027, 7, 15, 7, 0, 0, DateTimeKind.Utc), utc);
    }

    [Fact]
    public void LocalToUtc_OraInesistenteNelCambioOra_NonLanciaEdEAvanti()
    {
        // 28/03/2027 alle 02:30 a Roma non esiste (si passa da 02:00 a 03:00)
        var utc = SalonTime.LocalToUtc(new DateOnly(2027, 3, 28), new TimeOnly(2, 30), Rome);
        Assert.Equal(new DateTime(2027, 3, 28, 1, 0, 0, DateTimeKind.Utc), utc); // = 03:00 ora legale
    }

    [Fact]
    public void LocalToUtc_GiornoDelCambioOraLegale_Dura23Ore()
    {
        var start = SalonTime.LocalToUtc(new DateOnly(2027, 3, 28), TimeOnly.MinValue, Rome);
        var end = SalonTime.LocalToUtc(new DateOnly(2027, 3, 29), TimeOnly.MinValue, Rome);
        Assert.Equal(23, (end - start).TotalHours);
    }

    [Fact]
    public void LocalToUtc_GiornoDelRitornoOraSolare_Dura25Ore()
    {
        var start = SalonTime.LocalToUtc(new DateOnly(2027, 10, 31), TimeOnly.MinValue, Rome);
        var end = SalonTime.LocalToUtc(new DateOnly(2027, 11, 1), TimeOnly.MinValue, Rome);
        Assert.Equal(25, (end - start).TotalHours);
    }

    [Fact]
    public void UtcToLocal_E_LocalDateOf_AttraversanoLaMezzanotte()
    {
        // 23:30 UTC del 14/07 sono le 01:30 del 15/07 a Roma
        var utc = new DateTime(2027, 7, 14, 23, 30, 0, DateTimeKind.Utc);
        Assert.Equal(new DateOnly(2027, 7, 15), SalonTime.LocalDateOf(utc, Rome));
    }

    [Fact]
    public void NormalizeUtc_GestisceTuttiIKind()
    {
        var unspecified = new DateTime(2027, 1, 1, 10, 0, 0, DateTimeKind.Unspecified);
        Assert.Equal(DateTimeKind.Utc, SalonTime.NormalizeUtc(unspecified).Kind);
        Assert.Equal(10, SalonTime.NormalizeUtc(unspecified).Hour);

        var utc = new DateTime(2027, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        Assert.Equal(utc, SalonTime.NormalizeUtc(utc));
    }

    [Fact]
    public void Resolve_FusoSconosciuto_RipieghiaSuUtc()
    {
        Assert.Equal(TimeZoneInfo.Utc, SalonTime.Resolve("Fuso/Inesistente"));
        Assert.Equal(TimeZoneInfo.Utc, SalonTime.Resolve(null));
    }

    [Fact]
    public void ChiusuraRicorrente_ACavalloDAnno_VieneRiconosciuta()
    {
        var start = new DateOnly(2026, 12, 24);
        var end = new DateOnly(2027, 1, 6);

        Assert.True(SalonTime.IsDateInRecurringRange(new DateOnly(2027, 12, 24), start, end));
        Assert.True(SalonTime.IsDateInRecurringRange(new DateOnly(2027, 12, 31), start, end));
        Assert.True(SalonTime.IsDateInRecurringRange(new DateOnly(2028, 1, 3), start, end));
        Assert.True(SalonTime.IsDateInRecurringRange(new DateOnly(2028, 1, 6), start, end));
        Assert.False(SalonTime.IsDateInRecurringRange(new DateOnly(2028, 1, 7), start, end));
        Assert.False(SalonTime.IsDateInRecurringRange(new DateOnly(2027, 12, 23), start, end));
        Assert.False(SalonTime.IsDateInRecurringRange(new DateOnly(2027, 6, 15), start, end));
    }

    [Fact]
    public void ChiusuraRicorrente_29Febbraio_NonLanciaInAnnoNonBisestile()
    {
        var feb29 = new DateOnly(2028, 2, 29);

        // Prima dava ArgumentOutOfRangeException costruendo DateOnly(2027, 2, 29)
        Assert.False(SalonTime.IsDateInRecurringRange(new DateOnly(2027, 3, 1), feb29, feb29));
        Assert.True(SalonTime.IsDateInRecurringRange(new DateOnly(2032, 2, 29), feb29, feb29));
    }

    [Fact]
    public void ChiusuraRicorrente_NellAnno_IntervalloNormale()
    {
        var start = new DateOnly(2026, 8, 10);
        var end = new DateOnly(2026, 8, 20);

        Assert.True(SalonTime.IsDateInRecurringRange(new DateOnly(2030, 8, 15), start, end));
        Assert.False(SalonTime.IsDateInRecurringRange(new DateOnly(2030, 8, 21), start, end));
    }
}
