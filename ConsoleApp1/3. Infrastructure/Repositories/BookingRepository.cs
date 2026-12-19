using _1._Domain.Enums;
using Microsoft.EntityFrameworkCore;
using _1._Domain.Entities;
using _2._Application.Interfaces;
using _3._Infrastructure.Persistence;
using System.Collections.Generic;
using System.Linq;

namespace _3._Infrastructure.Repositories;

public class BookingRepository : IBookingRepository
{
    private readonly TourDbContext _context;
    public BookingRepository(TourDbContext context) => _context = context;
    public IReadOnlyList<Booking> GetAll(int? userId) => Visible(userId).ToList();
    public Booking? GetById(int id) => _context.Bookings.Find(id);
    public IReadOnlyList<Booking> GetByTourId(int tourId, int? userId = null) => Visible(userId).Where(b => b.TourId == tourId).ToList();

    public void Create(Booking booking)
    {
        _context.Bookings.Add(booking);
        _context.SaveChanges();
    }

    public void Update(Booking booking)
    {
        _context.Bookings.Update(booking);
        _context.SaveChanges();
    }

    public void Delete(Booking booking)
    {
        _context.Bookings.Remove(booking);
        _context.SaveChanges();
    }


    // Redaktə zamanı həmin rezervasiyanın əvvəlki yerlərini ikinci dəfə saymırıq.
    public long CountActiveSeats(int tourId, int? excludeBookingId = null)
    {
        var active = _context.Bookings.Where(b => b.TourId == tourId && b.Status == BookingStatus.Active);
        if (excludeBookingId.HasValue)
            active = active.Where(b => b.Id != excludeBookingId.Value);

        return active.Sum(b => (long)b.SeatCount);
    }

    private const string TextCollation = "Azeri_Latin_100_CI_AS";
    private IQueryable<Booking> Visible(int? userId)
    {
        var query = _context.Bookings.AsNoTracking();
        return userId.HasValue ? query.Where(b => b.UserId == userId.Value) : query;
    }

    public List<Booking> SearchBookings(string keyword, int? userId)
    => Visible(userId)
            .Where(b => EF.Functions.Collate(b.CustomerName, TextCollation).Contains(keyword))
            .OrderBy(b => b.Id).ToList();

    public List<Booking> FilterBookings(BookingStatus? status, DateTime? startDate, DateTime? endDate, bool ascending, int? userId)
    {
        var query = Visible(userId);
        if (status.HasValue) query = query.Where(b => b.Status == status.Value);
        if (startDate.HasValue) query = query.Where(b => b.CreatedAt >= startDate.Value.Date);
        if (endDate.HasValue && endDate.Value.Date < DateTime.MaxValue.Date)
        {
            var until = endDate.Value.Date.AddDays(1);
            query = query.Where(b => b.CreatedAt < until);
        }
        var sorted = ascending ? query.OrderBy(b => b.SeatCount) : query.OrderByDescending(b => b.SeatCount);
        return sorted.ThenBy(b => b.Id).ToList();
    }
}
