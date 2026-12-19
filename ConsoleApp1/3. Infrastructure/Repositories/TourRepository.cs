using _1._Domain.Enums;
using _2._Application.Models;
using Microsoft.EntityFrameworkCore;
using _1._Domain.Entities;
using _2._Application.Interfaces;
using _3._Infrastructure.Persistence;
using System.Collections.Generic;
using System.Linq;

namespace _3._Infrastructure.Repositories;

public class TourRepository : ITourRepository
{
    private readonly TourDbContext _context;
    public TourRepository(TourDbContext context) => _context = context;
    public IReadOnlyList<Tour> GetAll() => _context.Tours.ToList();
    public Tour? GetById(int id) => _context.Tours.Find(id);

    public void Create(Tour tour)
    {
        _context.Tours.Add(tour);
        _context.SaveChanges();
    }

    public void Update(Tour tour)
    {
        _context.Tours.Update(tour);
        _context.SaveChanges();
    }

    public void Delete(Tour tour)
    {
        _context.Tours.Remove(tour);
        _context.SaveChanges();
    }

    private const string TextCollation = "Azeri_Latin_100_CI_AS";

    public List<Tour> SearchTours(string keyword)
    => _context.Tours.AsNoTracking()
            .Where(t => EF.Functions.Collate(t.Name, TextCollation).Contains(keyword)
                     || EF.Functions.Collate(t.Destination, TextCollation).Contains(keyword))
            .OrderBy(t => t.Id).ToList();

    public List<Tour> FilterTours(string? destination, decimal? minPrice, decimal? maxPrice, DateTime? startDate, DateTime? endDate, bool ascending)
    {
        var query = _context.Tours.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(destination))
        {
            var city = destination.Trim();
            query = query.Where(t => EF.Functions.Collate(t.Destination, TextCollation) == city);
        }
        if (minPrice.HasValue) query = query.Where(t => t.Price >= minPrice.Value);
        if (maxPrice.HasValue) query = query.Where(t => t.Price <= maxPrice.Value);
        if (startDate.HasValue) query = query.Where(t => t.StartDate >= startDate.Value.Date);
        if (endDate.HasValue && endDate.Value.Date < DateTime.MaxValue.Date)
        {
            var until = endDate.Value.Date.AddDays(1);
            query = query.Where(t => t.StartDate < until);
        }
        var sorted = ascending ? query.OrderBy(t => t.Price) : query.OrderByDescending(t => t.Price);
        return sorted.ThenBy(t => t.Id).ToList();
    }

    public List<TourBookingSummary> GetMostBookedTours(int topCount)
    {
        var totals = _context.Bookings.Where(b => b.Status == BookingStatus.Active)
            .GroupBy(b => b.TourId)
            .Select(g => new { TourId = g.Key, Seats = g.Sum(b => (long)b.SeatCount) });

        var ranked = from tour in _context.Tours
                     join total in totals on tour.Id equals total.TourId into matches
                     from match in matches.DefaultIfEmpty()
                     select new TourBookingSummary
                     {
                         TourId = tour.Id,
                         TourName = tour.Name,
                         TotalSeats = (long?)match.Seats ?? 0L
                     };
        return ranked.OrderByDescending(t => t.TotalSeats).ThenBy(t => t.TourId).Take(topCount).ToList();
    }

    public List<Tour> Upcoming(DateTime today)
    => _context.Tours.AsNoTracking().Where(t => t.StartDate >= today)
            .OrderBy(t => t.StartDate).ThenBy(t => t.Id).ToList();
}
