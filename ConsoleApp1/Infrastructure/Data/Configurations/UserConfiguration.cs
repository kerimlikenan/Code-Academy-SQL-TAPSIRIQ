using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TourReservation.Domain.Entities;

namespace TourReservation.Infrastructure.Data.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
	public void Configure(EntityTypeBuilder<User> builder)
	{
		builder.ToTable("Users");
		builder.HasKey(x => x.Id);
		builder.Property(x => x.FullName).HasMaxLength(200).IsRequired();
		builder.Property(x => x.Email).HasMaxLength(320).IsRequired();
		builder.Property(x => x.PasswordHash).HasMaxLength(500).IsRequired();
		builder.HasIndex(x => x.Email).IsUnique();
	}
}
