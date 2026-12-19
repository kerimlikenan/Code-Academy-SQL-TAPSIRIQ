using _1._Domain.Entities;
using _2._Application.Interfaces;
using _2._Application.Models;
using System;

namespace _2._Application.Services;

public class TourService
{
    private readonly ITourRepository _tourRepository;
    private readonly IBookingRepository _bookingRepository;

    public bool IsAdmin { get; }
    public TourService(ITourRepository tourRepository, IBookingRepository bookingRepository, User user)
    {
        IsAdmin = user.Role == UserRole.Admin;
        _tourRepository = tourRepository;
        _bookingRepository = bookingRepository;
    }

    public static string? DestinationError(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return "İstiqamət boş ola bilməz.";
        if (value.Length > 200) return "İstiqamət 200 simvoldan uzun ola bilməz.";
        if (value.Any(char.IsNumber)) return "İstiqamətdə rəqəm ola bilməz.";
        if (!System.Text.RegularExpressions.Regex.IsMatch(value.Trim(),
            @"\A\p{L}+(?:(?: +| *- *|['’])\p{L}+)*\z"))
            return "İstiqamətdə yalnız hərflər, boşluq, defis və apostrof ola bilər.";
        return null;
    }

    private static string? ValidateTour(Tour tour, Tour? original = null)
    {
        if (tour.StartDate.Date < DateTime.Today) return "Keçmiş tarix seçilə bilməz.";
        if (tour.Price > 9999999999999999.99m || decimal.Round(tour.Price, 2) != tour.Price) return "Qiymət yanlışdır.";
        if (tour.Name?.Length > 200) return "Mətn 200 simvoldan uzun ola bilməz.";
        if (string.IsNullOrWhiteSpace(tour.Name)) { return "Turun adı boş ola bilməz."; }
        if (original == null || original.Destination != tour.Destination)
        {
            string? error = DestinationError(tour.Destination);
            if (error != null) return error;
        }
        if (tour.Price < 0) { return "Qiymət mənfi ola bilməz."; }
        if (tour.Capacity <= 0) { return "Tutum müsbət olmalıdır."; }
        return null;
    }

    public string Create(Tour tour)
    {
        if (!IsAdmin) return "Bu əməliyyat yalnız admin üçündür.";
        string? error = ValidateTour(tour);
        if (error != null) return error;

        _tourRepository.Create(tour);
        return "Tur yaradıldı.";
    }

    public string Update(int id, Tour updatedTour)
    {
        if (!IsAdmin) return "Bu əməliyyat yalnız admin üçündür.";
        Tour? tour = _tourRepository.GetById(id);
        if (tour == null) { return "Tur tapılmadı."; }
        string? error = ValidateTour(updatedTour, tour);
        if (error != null) return error;

        long usedSeats = _bookingRepository.CountActiveSeats(id);
        if (usedSeats > 0 && tour.Destination != updatedTour.Destination)
            return "Aktiv rezervasiyası olan turun istiqaməti dəyişdirilə bilməz.";
        if (usedSeats > 0 && tour.StartDate != updatedTour.StartDate)
            return "Aktiv rezervasiyası olan turun başlama tarixi dəyişdirilə bilməz.";
        if (updatedTour.Capacity < usedSeats) { return "Tutum aktiv rezervasiyalardakı yer sayından az ola bilməz."; }
        tour.Name = updatedTour.Name;
        tour.Destination = updatedTour.Destination;
        tour.StartDate = updatedTour.StartDate;
        tour.Price = updatedTour.Price;
        tour.Capacity = updatedTour.Capacity;
        _tourRepository.Update(tour);
        return "Tur yeniləndi.";
    }

    public string Delete(int id)
    {
        if (!IsAdmin) return "Bu əməliyyat yalnız admin üçündür.";
        Tour? tour = _tourRepository.GetById(id);
        if (tour == null) { return "Tur tapılmadı."; }
        if (_bookingRepository.GetByTourId(id).Count > 0) { return "Rezervasiyası olan tur siline bilməz."; }
        _tourRepository.Delete(tour);
        return "Tur silindi.";
    }

    public IReadOnlyList<Tour> GetAll()
    {
        return _tourRepository.GetAll();
    }

    public Tour? GetById(int id)
    {
        return _tourRepository.GetById(id);
    }

    public long? GetAvailableSeats(int tourId)
    {
        Tour? tour = _tourRepository.GetById(tourId);
        if (tour == null) { return null; }
        return tour.Capacity - _bookingRepository.CountActiveSeats(tourId);
    }

    public List<Tour> SearchTours(string keyword)
        => _tourRepository.SearchTours(keyword);

    public List<Tour> FilterTours(string? destination, decimal? minPrice, decimal? maxPrice, DateTime? startDate, DateTime? endDate, bool ascending)
        => _tourRepository.FilterTours(destination, minPrice, maxPrice, startDate, endDate, ascending);

    public List<TourBookingSummary> GetMostBookedTours(int topCount)
        => topCount <= 0 ? [] : _tourRepository.GetMostBookedTours(topCount);

    public List<Tour> Upcoming()
        => _tourRepository.Upcoming(DateTime.Today);
}
