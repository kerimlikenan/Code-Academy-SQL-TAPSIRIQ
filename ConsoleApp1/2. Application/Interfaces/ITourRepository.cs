using _1._Domain.Enums;
using _2._Application.Models;
using _1._Domain.Entities;
using System.Collections.Generic;

namespace _2._Application.Interfaces;

public interface ITourRepository
{
	IReadOnlyList<Tour> GetAll();
	Tour? GetById(int id);
	void Create(Tour tour);
	void Update(Tour tour);
	void Delete(Tour tour);
    List<Tour> SearchTours(string keyword);
    List<Tour> FilterTours(string? destination, decimal? minPrice, decimal? maxPrice, DateTime? startDate, DateTime? endDate, bool ascending);
    List<TourBookingSummary> GetMostBookedTours(int topCount);
    List<Tour> Upcoming(DateTime today);
}
