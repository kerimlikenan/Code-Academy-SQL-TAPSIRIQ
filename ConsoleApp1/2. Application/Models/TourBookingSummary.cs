namespace _2._Application.Models;

public class TourBookingSummary
{
	public int TourId { get; set; }
	public string TourName { get; set; } = string.Empty;
	public long TotalSeats { get; set; }
}