namespace BeautySalon.Application.Customers.Queries;


using BeautySalon.Application.Common.Interfaces;
using BeautySalon.Application.Salons.DTOs;
using MediatR;
using Microsoft.EntityFrameworkCore;

public record GetCustomerSalonsByEmailQuery(string Email) : IRequest<List<CustomerSalonDto>>;

public class GetCustomerSalonsByEmailQueryHandler
    : IRequestHandler<GetCustomerSalonsByEmailQuery, List<CustomerSalonDto>>
{
    private readonly ISalonDbContext _context;

    public GetCustomerSalonsByEmailQueryHandler(ISalonDbContext context)
    {
        _context = context;
    }

    public async Task<List<CustomerSalonDto>> Handle(
        GetCustomerSalonsByEmailQuery request,
        CancellationToken cancellationToken)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();

        return await _context.CustomerSalons
            .AsNoTracking()
            .Where(cs => cs.Customer.Email != null && cs.Customer.Email.ToLower() == normalizedEmail)
            .OrderByDescending(cs => cs.IsFavorite)
            .ThenBy(cs => cs.Salon.Name)
            .Select(cs => new CustomerSalonDto
            {
                SalonId = cs.SalonId,
                Name = cs.Salon.Name,
                Address = cs.Salon.Address,
                City = cs.Salon.City,
                PhoneNumber = cs.Salon.PhoneNumber,
                IsFavorite = cs.IsFavorite,
                JoinedAt = cs.JoinedAtUtc
            })
            .ToListAsync(cancellationToken);
    }
}