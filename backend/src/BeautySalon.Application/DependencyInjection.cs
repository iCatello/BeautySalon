using BeautySalon.Application.Common.Interfaces;
using BeautySalon.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace BeautySalon.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IAvailabilityService, AvailabilityService>();
        services.AddScoped<IAppointmentBookingService, AppointmentBookingService>();
        services.AddScoped<IUserProvisioningService, UserProvisioningService>();
        return services;
    }
}
