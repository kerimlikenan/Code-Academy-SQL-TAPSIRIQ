using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using TourReservation.Domain.Entities;
using TourReservation.Domain.Enums;

namespace TourReservation.Infrastructure.Data.Configurations;

public class BookingConfiguration : IEntityTypeConfiguration<Booking>
{
	public void Configure(EntityTypeBuilder<Booking> builder)
	{
		builder.ToTable("Bookings");
		builder.HasKey(x => x.Id);
		builder.Property(x => x.CustomerName).HasMaxLength(200).IsRequired();
		builder.Property(x => x.Status)
			.HasConversion(new EnumToStringConverter<BookingStatus>());

		builder.HasOne(x => x.Tour)
			.WithMany(x => x.Bookings)
			.HasForeignKey(x => x.TourId)
			.OnDelete(DeleteBehavior.Restrict);
	}
}
