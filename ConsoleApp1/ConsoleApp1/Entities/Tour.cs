namespace TourReservation.Domain.Entities;

public class Tour
{
	public int Id { get; set; }
	public string Name { get; set; } = string.Empty;
	public string Destination { get; set; } = string.Empty;
	public DateTime StartDate { get; set; }
	public decimal Price { get; set; }
	public int Capacity { get; set; }

	public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
}
