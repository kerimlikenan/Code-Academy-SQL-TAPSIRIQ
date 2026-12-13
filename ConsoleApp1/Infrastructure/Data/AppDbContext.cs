using Microsoft.EntityFrameworkCore;
using TourReservation.Domain.Entities;

namespace TourReservation.Infrastructure.Data;

public class AppDbContext : DbContext
{
	public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
	{
	}

	public DbSet<Tour> Tours => Set<Tour>();
	public DbSet<Booking> Bookings => Set<Booking>();
	public DbSet<User> Users => Set<User>();

	protected override void OnModelCreating(ModelBuilder modelBuilder)
	{
		modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
	}
}
