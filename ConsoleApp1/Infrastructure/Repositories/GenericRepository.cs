using Microsoft.EntityFrameworkCore;
using TourReservation.Domain.Interfaces;
using TourReservation.Infrastructure.Data;

namespace TourReservation.Infrastructure.Repositories;

public class GenericRepository<T> : IRepository<T> where T : class
{
	protected readonly AppDbContext Context;
	protected readonly DbSet<T> Set;

	public GenericRepository(AppDbContext context)
	{
		Context = context;
		Set = context.Set<T>();
	}

	public async Task<T?> GetByIdAsync(int id) => await Set.FindAsync(id);

	public async Task<IReadOnlyList<T>> GetAllAsync() => await Set.AsNoTracking().ToListAsync();

	public async Task AddAsync(T entity)
	{
		await Set.AddAsync(entity);
		await Context.SaveChangesAsync();
	}

	public async Task UpdateAsync(T entity)
	{
		Set.Update(entity);
		await Context.SaveChangesAsync();
	}

	public async Task DeleteAsync(int id)
	{
		var entity = await Set.FindAsync(id);
		if (entity is null) return;

		Set.Remove(entity);
		await Context.SaveChangesAsync();
	}
}
