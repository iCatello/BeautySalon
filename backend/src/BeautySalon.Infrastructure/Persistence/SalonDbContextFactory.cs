namespace BeautySalon.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

public class SalonDbContextFactory : IDesignTimeDbContextFactory<SalonDbContext>
{
    public SalonDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<SalonDbContext>();

        // Solo per i comandi design-time (dotnet ef). La password NON sta nel codice:
        // imposta la variabile d'ambiente ConnectionStrings__Database prima di lanciare "dotnet ef".
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Database")
            ?? "Host=localhost;Port=5432;Database=salon_db;Username=salon_user";

        optionsBuilder.UseNpgsql(connectionString, b =>
        {
            b.MigrationsAssembly(typeof(SalonDbContext).Assembly.FullName);
        })
        .UseSnakeCaseNamingConvention();

        return new SalonDbContext(optionsBuilder.Options);
    }
}