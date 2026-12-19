using Microsoft.EntityFrameworkCore;
using _1._Domain.Entities;

namespace _3._Infrastructure.Persistence;

public class TourDbContext : DbContext
{
	public TourDbContext(DbContextOptions<TourDbContext> options) : base(options) { }

	public DbSet<Tour> Tours => Set<Tour>();
	public DbSet<Booking> Bookings => Set<Booking>();
	public DbSet<User> Users => Set<User>();

	public void EnsureBookingPrices()
	{
		// Old bookings have no price history. Snapshot the current price once.
		using var tx = Database.BeginTransaction();
		Database.ExecuteSqlRaw("""
			IF COL_LENGTH(N'dbo.Bookings', N'PriceHistoryJson') IS NULL
			    ALTER TABLE dbo.Bookings ADD PriceHistoryJson nvarchar(max) NULL;
			IF COL_LENGTH(N'dbo.Bookings', N'PriceAtBooking') IS NULL
			BEGIN
			    ALTER TABLE dbo.Bookings ADD PriceAtBooking decimal(18,2) NULL;
			    EXEC(N'UPDATE b SET PriceAtBooking = t.Price
			           FROM dbo.Bookings b JOIN dbo.Tours t ON b.TourId = t.Id');
			    EXEC(N'ALTER TABLE dbo.Bookings ALTER COLUMN PriceAtBooking decimal(18,2) NOT NULL');
			END
			""");
		tx.Commit();
	}

	protected override void OnModelCreating(ModelBuilder modelBuilder)
	{
		modelBuilder.Entity<Booking>().Property(b => b.PriceAtBooking).HasPrecision(18, 2);
		modelBuilder.Entity<Tour>().Property(t => t.Price).HasPrecision(18, 2);
		modelBuilder.Entity<User>().Property(u => u.UserName).HasMaxLength(128).IsRequired();
		modelBuilder.Entity<User>().HasIndex(u => u.UserName).IsUnique();
		modelBuilder.Entity<User>().Property(u => u.FullName).HasMaxLength(200);
		modelBuilder.Entity<User>().Property(u => u.Email).HasMaxLength(254).UseCollation("Latin1_General_100_CI_AS");
		modelBuilder.Entity<User>().HasIndex(u => u.Email).IsUnique().HasFilter("[Email] IS NOT NULL");
		modelBuilder.Entity<Booking>().HasOne(b => b.User).WithMany().HasForeignKey(b => b.UserId).OnDelete(DeleteBehavior.Restrict);
		modelBuilder.Entity<Booking>().HasOne(b => b.Tour).WithMany().HasForeignKey(b => b.TourId).OnDelete(DeleteBehavior.Restrict);
	}
}