namespace TourReservation.Application.DTOs;

public record RegisterDto(string FullName, string Email, string Password, string ConfirmPassword);
