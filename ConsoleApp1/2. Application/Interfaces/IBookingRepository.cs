using _1._Domain.Enums;
using _1._Domain.Entities;
using System.Collections.Generic;

namespace _2._Application.Interfaces;

public interface IBookingRepository
{
    long CountActiveSeats(int tourId, int? excludeBookingId = null);
    IReadOnlyList<Booking> GetAll(int? userId);
    Booking? GetById(int id);
    void Create(Booking booking);
    void Update(Booking booking);
    void Delete(Booking booking);
    IReadOnlyList<Booking> GetByTourId(int tourId, int? userId = null);
    List<Booking> SearchBookings(string keyword, int? userId);
    List<Booking> FilterBookings(BookingStatus? status, DateTime? startDate, DateTime? endDate, bool ascending, int? userId);
}
