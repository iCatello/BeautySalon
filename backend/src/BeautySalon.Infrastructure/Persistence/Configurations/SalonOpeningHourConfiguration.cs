namespace BeautySalon.Infrastructure.Persistence.Configurations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using BeautySalon.Domain.Entities;

public class SalonOpeningHourConfiguration : IEntityTypeConfiguration<SalonOpeningHour>
{
    public void Configure(EntityTypeBuilder<SalonOpeningHour> builder)
    {
        builder.ToTable("salon_opening_hours");
        builder.HasKey(x => x.Id);

        builder.HasOne(x => x.Salon)
            .WithMany(s => s.OpeningHours)
            .HasForeignKey(x => x.SalonId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
