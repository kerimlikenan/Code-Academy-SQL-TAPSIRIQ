using TourReservation.Domain.Entities;
using TourReservation.Domain.Interfaces;

namespace TourReservation.Application.Interfaces;

public interface ITourRepository : IRepository<Tour>
{
	Task<IReadOnlyList<Tour>> SearchAsync(string keyword);
}
