namespace TourReservation.Application.DTOs;

public record CreateBookingDto(int TourId, string CustomerName, int SeatCount);
