namespace BeautySalon.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

public class SalonDbContextFactory : IDesignTimeDbContextFactory<SalonDbContext>
{
    public SalonDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<SalonDbContext>();

        var connectionString = "Host=localhost;Port=5432;Database=salon_db;Username=salon_user;Password=SuperSecretPassword2026!";

        optionsBuilder.UseNpgsql(connectionString, b =>
        {
            b.MigrationsAssembly(typeof(SalonDbContext).Assembly.FullName);
        })
        .UseSnakeCaseNamingConvention();

        return new SalonDbContext(optionsBuilder.Options);
    }
}