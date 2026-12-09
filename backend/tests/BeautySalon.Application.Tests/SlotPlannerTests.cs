using BeautySalon.Application.Services;
using BeautySalon.Domain.Entities;
using Xunit;

namespace BeautySalon.Application.Tests;

public class SlotPlannerTests
{
    private static readonly DateTime T0 = new(2027, 5, 10, 8, 0, 0, DateTimeKind.Utc);
    private static readonly Guid Op = Guid.NewGuid();

    private static PlanStep Step(int duration, int posa = 0, int buffer = 0, decimal price = 10m, Guid? op = null) =>
        new(Guid.NewGuid(), op ?? Op, duration, posa, buffer, price);

    [Fact]
    public void Plan_ServizioConPosaEBuffer_SeparaLavoroEBuffer()
    {
        // 60 minuti totali, ultimi 30 di posa, 15 di riordino
        var plan = SlotPlanner.Build(T0, new[] { Step(60, posa: 30, buffer: 15) });
        var item = plan.Items[0];

        Assert.Equal(T0, item.StartUtc);
        Assert.Equal(T0.AddMinutes(60), item.EndUtc);
        Assert.Equal(new TimeRange(T0, T0.AddMinutes(30)), item.Work);       // l'operatore lavora 30'
        Assert.Equal(new TimeRange(T0.AddMinutes(60), T0.AddMinutes(75)), item.Buffer);
        Assert.Equal(T0.AddMinutes(60), plan.EndUtc);                          // la fine non include il buffer
        Assert.Equal(60, plan.TotalMinutes);
    }

    [Fact]
    public void Plan_DueServizi_IlSecondoParteDopoFineEBufferDelPrimo()
    {
        var plan = SlotPlanner.Build(T0, new[] { Step(30, buffer: 10, price: 20m), Step(45, price: 35m) });

        Assert.Equal(T0.AddMinutes(40), plan.Items[1].StartUtc);
        Assert.Equal(T0.AddMinutes(85), plan.EndUtc);
        Assert.Equal(55m, plan.TotalPrice);
        Assert.Equal(85, plan.TotalMinutes);
    }

    [Fact]
    public void Plan_PosaMaggioreDellaDurata_L_OperatoreLavoraAlmenoUnMinuto()
    {
        var plan = SlotPlanner.Build(T0, new[] { Step(20, posa: 50) });
        Assert.Equal(new TimeRange(T0, T0.AddMinutes(1)), plan.Items[0].Work);
    }

    [Fact]
    public void Plan_SenzaPosaNeBuffer_BufferVuoto()
    {
        var plan = SlotPlanner.Build(T0, new[] { Step(30) });
        Assert.Equal(new TimeRange(T0, T0.AddMinutes(30)), plan.Items[0].Work);
        Assert.Equal(plan.Items[0].Buffer.StartUtc, plan.Items[0].Buffer.EndUtc);
        Assert.Single(plan.BusyRanges.ToList()); // il buffer vuoto non conta
    }

    [Fact]
    public void BusyRangesOf_DaUnAppuntamentoSalvato_CoincideConIlPiano()
    {
        var plan = SlotPlanner.Build(T0, new[] { Step(60, posa: 30, buffer: 15) });
        var fromStored = SlotPlanner.BusyRangesOf(T0, T0.AddMinutes(60), 30, 15).ToList();

        Assert.True(plan.BusyRanges.SequenceEqual(fromStored));
    }

    [Fact]
    public void TimeRange_AdiacentiNonSiSovrappongono_ContainsEOverlap()
    {
        var a = new TimeRange(T0, T0.AddMinutes(30));
        var b = new TimeRange(T0.AddMinutes(30), T0.AddMinutes(60));

        Assert.False(a.Overlaps(b));
        Assert.True(a.Overlaps(new TimeRange(T0.AddMinutes(29), T0.AddMinutes(31))));
        Assert.True(new TimeRange(T0, T0.AddMinutes(60)).Contains(a));
        Assert.False(a.Contains(new TimeRange(T0, T0.AddMinutes(31))));
    }

    [Fact]
    public void SplitByBreak_ConPausa_DueFinestre()
    {
        var r = SlotPlanner.SplitByBreak(new TimeOnly(9, 0), new TimeOnly(19, 0), new TimeOnly(13, 0), new TimeOnly(15, 0));
        Assert.Equal(2, r.Count);
        Assert.Equal((new TimeOnly(9, 0), new TimeOnly(13, 0)), r[0]);
        Assert.Equal((new TimeOnly(15, 0), new TimeOnly(19, 0)), r[1]);
    }

    [Fact]
    public void SplitByBreak_PausaFuoriDalTurnoOInvalida_UnaFinestra()
    {
        Assert.Single(SlotPlanner.SplitByBreak(new TimeOnly(9, 0), new TimeOnly(13, 0), new TimeOnly(14, 0), new TimeOnly(15, 0)));
        Assert.Single(SlotPlanner.SplitByBreak(new TimeOnly(9, 0), new TimeOnly(19, 0), new TimeOnly(15, 0), new TimeOnly(13, 0)));
        Assert.Single(SlotPlanner.SplitByBreak(new TimeOnly(9, 0), new TimeOnly(19, 0), null, null));
        Assert.Empty(SlotPlanner.SplitByBreak(new TimeOnly(19, 0), new TimeOnly(9, 0), null, null));
    }

    [Fact]
    public void Intersect_TurnoOperatoreConAperturaSalone()
    {
        var shift = new List<(TimeOnly, TimeOnly)> { (new TimeOnly(8, 0), new TimeOnly(20, 0)) };
        var salon = new List<(TimeOnly, TimeOnly)>
        {
            (new TimeOnly(9, 0), new TimeOnly(13, 0)),
            (new TimeOnly(15, 0), new TimeOnly(19, 0))
        };

        var r = SlotPlanner.Intersect(shift, salon);

        Assert.Equal(2, r.Count);
        Assert.Equal((new TimeOnly(9, 0), new TimeOnly(13, 0)), r[0]);
        Assert.Equal((new TimeOnly(15, 0), new TimeOnly(19, 0)), r[1]);
        Assert.Empty(SlotPlanner.Intersect(
            new List<(TimeOnly, TimeOnly)> { (new TimeOnly(6, 0), new TimeOnly(8, 0)) }, salon));
    }

    [Fact]
    public void BuildSteps_UsaDurataEPrezzoPersonalizzatiDell_Operatore()
    {
        var service = new Service { DefaultDurationMinutes = 30, DefaultPrice = 20m, ProcessingTimeMinutes = 10, BufferTimeMinutes = 5 };
        var link = new OperatorService { ServiceId = service.Id, OperatorId = Op, CustomDurationMinutes = 45, CustomPrice = 25m };

        var steps = SlotPlanner.BuildSteps(new[] { service.Id }, new[] { service }, new[] { link }, Op);

        Assert.NotNull(steps);
        Assert.Equal(45, steps![0].DurationMinutes);
        Assert.Equal(25m, steps[0].Price);
        Assert.Equal(10, steps[0].ProcessingMinutes);
        Assert.Equal(5, steps[0].BufferMinutes);
    }

    [Fact]
    public void BuildSteps_OperatoreNonAbilitatoAlServizio_RestituisceNull()
    {
        var service = new Service { DefaultDurationMinutes = 30, DefaultPrice = 20m };
        var altroOperatore = new OperatorService { ServiceId = service.Id, OperatorId = Guid.NewGuid() };

        Assert.Null(SlotPlanner.BuildSteps(new[] { service.Id }, new[] { service }, new[] { altroOperatore }, Op));
    }

    [Fact]
    public void BuildSteps_DefaultSeNonPersonalizzato()
    {
        var service = new Service { DefaultDurationMinutes = 30, DefaultPrice = 20m };
        var link = new OperatorService { ServiceId = service.Id, OperatorId = Op };

        var steps = SlotPlanner.BuildSteps(new[] { service.Id }, new[] { service }, new[] { link }, Op);

        Assert.Equal(30, steps![0].DurationMinutes);
        Assert.Equal(20m, steps[0].Price);
    }
}
