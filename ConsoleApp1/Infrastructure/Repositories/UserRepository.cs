using Microsoft.EntityFrameworkCore;
using TourReservation.Application.Interfaces;
using TourReservation.Domain.Entities;
using TourReservation.Infrastructure.Data;

namespace TourReservation.Infrastructure.Repositories;

public class UserRepository : IUserRepository
{
	private readonly AppDbContext _context;

	public UserRepository(AppDbContext context) => _context = context;

	public async Task<User?> GetByEmailAsync(string email) =>
		await _context.Users.SingleOrDefaultAsync(x => x.Email == email.Trim().ToLower());

	public async Task AddAsync(User user)
	{
		await _context.Users.AddAsync(user);
		await _context.SaveChangesAsync();
	}
}
