using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TourReservation.Domain.Entities;

namespace TourReservation.Infrastructure.Data.Configurations;

public class TourConfiguration : IEntityTypeConfiguration<Tour>
{
	public void Configure(EntityTypeBuilder<Tour> builder)
	{
		builder.ToTable("Tours");
		builder.HasKey(x => x.Id);
		builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
		builder.Property(x => x.Destination).HasMaxLength(200).IsRequired();
		builder.Property(x => x.Price).HasPrecision(18, 2);
		builder.Property(x => x.Capacity).IsRequired();
	}
}
