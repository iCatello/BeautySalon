namespace BeautySalon.Domain.Entities;

using BeautySalon.Domain.Common;

public class Salon : BaseAuditableEntity
{
    public string Name { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string TimeZoneId { get; set; } = "Europe/Rome";
    public string? PhoneNumber { get; set; }

    public ICollection<Operator> Operators { get; set; } = new List<Operator>();
    public ICollection<Service> Services { get; set; } = new List<Service>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();

    public ICollection<CustomerSalon> CustomerSalons { get; set; } = new List<CustomerSalon>();

}