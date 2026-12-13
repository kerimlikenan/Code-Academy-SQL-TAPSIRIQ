using TourReservation.Domain.Entities;

namespace TourReservation.Application.Interfaces;

public interface IUserRepository
{
	Task<User?> GetByEmailAsync(string email);
	Task AddAsync(User user);
}
