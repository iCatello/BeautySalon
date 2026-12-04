namespace BeautySalon.Domain.Entities;

using BeautySalon.Domain.Common;

public class Salon : BaseAuditableEntity
{
    public string Name { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string TimeZoneId { get; set; } = "Europe/Rome";
    public string? PhoneNumber { get; set; }
    public string? Email { get; set; }
    public string? Description { get; set; }
    public string? LogoUrl { get; set; }
    public string? JoinCode { get; set; }
    public bool IsActive { get; set; } = true;

    // Impostazioni di prenotazione
    public int MinAdvanceMinutes { get; set; } = 60;
    public int MaxAdvanceDays { get; set; } = 60;
    public int FreeCancellationHours { get; set; } = 24;
    public int SlotIntervalMinutes { get; set; } = 15;

    public ICollection<Operator> Operators { get; set; } = new List<Operator>();
    public ICollection<Service> Services { get; set; } = new List<Service>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    public ICollection<CustomerSalon> CustomerSalons { get; set; } = new List<CustomerSalon>();
    public ICollection<SalonOpeningHour> OpeningHours { get; set; } = new List<SalonOpeningHour>();
    public ICollection<SalonClosure> Closures { get; set; } = new List<SalonClosure>();

}