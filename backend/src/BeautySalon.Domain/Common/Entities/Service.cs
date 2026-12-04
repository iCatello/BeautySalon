namespace BeautySalon.Domain.Entities;

using BeautySalon.Domain.Common;

public class Service : BaseAuditableEntity
{
    public Guid SalonId { get; set; }
    public Salon Salon { get; set; } = null!;

    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal DefaultPrice { get; set; }
    public int DefaultDurationMinutes { get; set; }
    public int ProcessingTimeMinutes { get; set; } = 0;
    public int BufferTimeMinutes { get; set; } = 0;
    public string? Category { get; set; }
    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; } = 0;

    public ICollection<OperatorService> OperatorServices { get; set; } = new List<OperatorService>();
}