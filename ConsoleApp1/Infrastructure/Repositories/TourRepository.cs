using Microsoft.EntityFrameworkCore;
using TourReservation.Application.Interfaces;
using TourReservation.Domain.Entities;
using TourReservation.Infrastructure.Data;

namespace TourReservation.Infrastructure.Repositories;

public class TourRepository : GenericRepository<Tour>, ITourRepository
{
	public TourRepository(AppDbContext context) : base(context)
	{
	}

	public async Task<IReadOnlyList<Tour>> SearchAsync(string keyword)
	{
		var pattern = $"%{keyword.Trim()}%";
		return await Context.Tours
			.AsNoTracking()
			.Where(x => EF.Functions.Like(x.Name, pattern)
					 || EF.Functions.Like(x.Destination, pattern))
			.ToListAsync();
	}
}
