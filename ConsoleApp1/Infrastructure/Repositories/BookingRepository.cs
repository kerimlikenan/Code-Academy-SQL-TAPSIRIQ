using Microsoft.EntityFrameworkCore;
using TourReservation.Application.Interfaces;
using TourReservation.Domain.Entities;
using TourReservation.Infrastructure.Data;

namespace TourReservation.Infrastructure.Repositories;

public class BookingRepository : GenericRepository<Booking>, IBookingRepository
{
	public BookingRepository(AppDbContext context) : base(context)
	{
	}

	public async Task<IReadOnlyList<Booking>> GetByTourAsync(int tourId) =>
		await Context.Bookings.AsNoTracking().Where(x => x.TourId == tourId).ToListAsync();

	public async Task<IReadOnlyList<Booking>> SearchAsync(string customerName)
	{
		var pattern = $"%{customerName.Trim()}%";
		return await Context.Bookings.AsNoTracking()
			.Where(x => EF.Functions.Like(x.CustomerName, pattern))
			.ToListAsync();
	}
}
