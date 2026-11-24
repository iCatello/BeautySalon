namespace BeautySalon.Domain.Entities;

public class OperatorService
{
    public Guid OperatorId { get; set; }
    public Operator Operator { get; set; } = null!;

    public Guid ServiceId { get; set; }
    public Service Service { get; set; } = null!;

    public int? CustomDurationMinutes { get; set; }
    public decimal? CustomPrice { get; set; }
}