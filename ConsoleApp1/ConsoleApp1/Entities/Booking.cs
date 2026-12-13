using TourReservation.Domain.Enums;

namespace TourReservation.Domain.Entities;

public class Booking
{
	public int Id { get; set; }
	public int TourId { get; set; }
	public string CustomerName { get; set; } = string.Empty;
	public int SeatCount { get; set; }
	public BookingStatus Status { get; set; } = BookingStatus.Active;
	public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

	public Tour? Tour { get; set; }
}
