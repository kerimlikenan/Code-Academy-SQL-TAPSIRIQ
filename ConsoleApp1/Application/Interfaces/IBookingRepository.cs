using TourReservation.Domain.Entities;
using TourReservation.Domain.Interfaces;

namespace TourReservation.Application.Interfaces;

public interface IBookingRepository : IRepository<Booking>
{
	Task<IReadOnlyList<Booking>> GetByTourAsync(int tourId);
	Task<IReadOnlyList<Booking>> SearchAsync(string customerName);
}
