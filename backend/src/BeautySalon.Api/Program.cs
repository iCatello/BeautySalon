using Microsoft.EntityFrameworkCore;
using BeautySalon.Application;
using BeautySalon.Infrastructure;
using BeautySalon.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

// Registrazione Layer
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddControllers();

// Swagger per .NET 8
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "Beauty Salon API",
        Version = "v1"
    });
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// Registra tutti gli handler presenti nel layer Application
builder.Services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssembly(typeof(BeautySalon.Application.Common.Interfaces.ISalonDbContext).Assembly));

var app = builder.Build();
app.UseCors("AllowAll");
using (var scope = app.Services.CreateScope())
{
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    try
    {
        var context = scope.ServiceProvider.GetRequiredService<SalonDbContext>();
        logger.LogInformation("Verifica e applicazione migrazioni PostgreSQL in corso...");
        await context.Database.MigrateAsync();
        logger.LogInformation("Database PostgreSQL allineato con successo.");
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Errore durante l'applicazione delle migrazioni al database.");
        throw;
    }
}

// ABILITA SWAGGER SEMPRE (senza if)
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Beauty Salon API v1");
    c.RoutePrefix = "swagger";
});

app.UseAuthorization();
app.MapControllers();

app.Run();