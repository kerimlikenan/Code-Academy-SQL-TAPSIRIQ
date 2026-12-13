namespace TourReservation.Application.DTOs;

public record CreateTourDto(string Name, string Destination, DateTime StartDate, decimal Price, int Capacity);
