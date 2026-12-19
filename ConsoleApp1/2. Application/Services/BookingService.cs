using _1._Domain.Entities;
using _1._Domain.Enums;
using _2._Application.Interfaces;
using System;

namespace _2._Application.Services;

public class BookingService
{
    private readonly ITourRepository _tourRepository;
    private readonly IBookingRepository _bookingRepository;
    private readonly User _currentUser;
    private bool CanAccess(Booking booking) => _currentUser.Role == UserRole.Admin || booking.UserId == _currentUser.Id;

    public BookingService(ITourRepository tourRepository, IBookingRepository bookingRepository, User currentUser)
    {
        _tourRepository = tourRepository;
        _bookingRepository = bookingRepository;
        _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
    }

    private string? ValidateTour(Tour tour, int seats, int? bookingId = null)
    {
        if (tour.StartDate.Date < DateTime.Today) return "Turun tarixi keçib.";

        long occupied = _bookingRepository.CountActiveSeats(tour.Id, bookingId);
        if (occupied + seats > tour.Capacity) return "Kifayət qədər boş yer yoxdur.";
        return null;
    }

    public string Create(Booking booking, decimal? confirmedPrice = null)
    {
        booking.CustomerName = NameValidator.Normalize(booking.CustomerName);
        booking.User = null;
        booking.UserId = _currentUser.Id;
        if (booking.SeatCount <= 0) return "Yer sayı müsbət olmalıdır.";
        string? nameError = NameValidator.Validate(booking.CustomerName);
        if (nameError != null) return nameError;

        var tour = _tourRepository.GetById(booking.TourId);
        if (tour == null) return "Tur tapılmadı.";
        string? tourError = ValidateTour(tour, booking.SeatCount);
        if (tourError != null) return tourError;

        if (confirmedPrice.HasValue && confirmedPrice != tour.Price)
            return "Turun qiyməti dəyişib. Yeni qiyməti yoxlayıb yenidən cəhd edin.";
        booking.ApplyPrices([new SeatPrice(booking.SeatCount, tour.Price)]);
        booking.Status = BookingStatus.Active;
        booking.CreatedAt = DateTime.Now;
        _bookingRepository.Create(booking);
        return "Rezervasiya yaradıldı.";
    }

    public string CancelBooking(int id)
    {
        Booking? booking = GetById(id);
        if (booking == null)
        {
            return "Rezervasiya tapılmadı.";
        }
        if (booking.Status == BookingStatus.Cancelled)
        {
            return "Rezervasiya artıq ləğv edilib.";
        }
        booking.Status = BookingStatus.Cancelled;
        _bookingRepository.Update(booking);
        return "Rezervasiya ləğv edildi.";
    }

    public string Update(int id, int tourId, string customerName, int seatCount, SeatPrice[]? confirmedPrices = null)
    {
        Booking? booking = GetById(id);
        if (booking == null) { return "Rezervasiya tapılmadı."; }
        if (booking.Status != BookingStatus.Active) return "Ləğv edilmiş rezervasiya dəyişdirilə bilməz.";
        if (seatCount <= 0) return "Yer sayı müsbət olmalıdır.";
        string? nameError = NameValidator.Validate(customerName);
        if (nameError != null) return nameError;

        var tour = _tourRepository.GetById(tourId);
        if (tour == null) return "Tur tapılmadı.";
        string? tourError = ValidateTour(tour, seatCount, id);
        if (tourError != null) return tourError;

        var prices = booking.Quote(tourId, seatCount, tour.Price);
        if (confirmedPrices != null && !prices.SequenceEqual(confirmedPrices))
            return "Qiymət dəyişib. Yeni məbləği yoxlayıb yenidən cəhd edin.";
        booking.ApplyPrices(prices);
        booking.TourId = tourId;
        booking.CustomerName = NameValidator.Normalize(customerName);

        _bookingRepository.Update(booking);
        return "Rezervasiya yeniləndi.";
    }

    public IReadOnlyList<Booking> GetAll()
    {
        return _bookingRepository.GetAll(OwnerId);
    }

    public Booking? GetById(int id)
    {
        Booking? booking = _bookingRepository.GetById(id);
        return booking != null && CanAccess(booking) ? booking : null;
    }

    public string Delete(int id)
    {
        Booking? booking = GetById(id);
        if (booking == null) { return "Rezervasiya tapılmadı."; }
        _bookingRepository.Delete(booking);
        return "Rezervasiya silindi.";
    }
    public IReadOnlyList<Booking> GetBookingsByTour(int tourId)
    {
        return _bookingRepository.GetByTourId(tourId, OwnerId);
    }
    private int? OwnerId => _currentUser.Role == UserRole.Admin ? null : _currentUser.Id;

    public List<Booking> SearchBookings(string keyword)
        => _bookingRepository.SearchBookings(keyword, OwnerId);

    public List<Booking> FilterBookings(BookingStatus? status, DateTime? startDate, DateTime? endDate, bool ascending)
        => _bookingRepository.FilterBookings(status, startDate, endDate, ascending, OwnerId);
}
