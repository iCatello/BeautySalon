namespace BeautySalon.Application;

using Microsoft.Extensions.DependencyInjection;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Qui verranno registrati MediatR, FluentValidation e automapper
        return services;
    }
}