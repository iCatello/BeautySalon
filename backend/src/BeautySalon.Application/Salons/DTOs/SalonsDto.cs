namespace BeautySalon.Application.Salons.DTOs;
public class CustomerSalonDto
{
    public Guid SalonId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public bool IsFavorite { get; set; }
    public DateTime JoinedAt { get; set; }
}