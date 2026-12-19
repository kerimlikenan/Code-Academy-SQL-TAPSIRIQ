using _1._Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace _1._Domain.Entities
{
	public sealed record SeatPrice(int Count, decimal UnitPrice);

    public class Booking
	{
		public int Id { get; set; }
		public int TourId { get; set; }
		public int? UserId { get; set; }
		public User? User { get; set; }
		public string CustomerName { get; set; } = string.Empty;
		public int SeatCount { get; set; }
		public decimal PriceAtBooking { get; set; }
		public string? PriceHistoryJson { get; private set; }

        public SeatPrice[] Prices() => PriceHistoryJson == null
            ? [new SeatPrice(SeatCount, PriceAtBooking)]
            : System.Text.Json.JsonSerializer.Deserialize<SeatPrice[]>(PriceHistoryJson)!;

        public decimal TotalPrice => Prices().Sum(p => p.Count * p.UnitPrice);

        public SeatPrice[] Quote(int tourId, int seats, decimal currentPrice)
        {
            if (tourId != TourId) return [new SeatPrice(seats, currentPrice)];
            // Keep the oldest seats first when reducing the reservation.
            var result = new List<SeatPrice>();
            int remaining = seats;
            foreach (var part in Prices())
            {
                if (remaining == 0) break;
                int kept = Math.Min(part.Count, remaining);
                result.Add(new SeatPrice(kept, part.UnitPrice));
                remaining -= kept;
            }
            if (remaining > 0)
            {
                if (result.Count > 0 && result[^1].UnitPrice == currentPrice)
                    result[^1] = new SeatPrice(result[^1].Count + remaining, currentPrice);
                else result.Add(new SeatPrice(remaining, currentPrice));
            }
            return result.ToArray();
        }

        public void ApplyPrices(SeatPrice[] prices)
        {
            SeatCount = prices.Sum(p => p.Count);
            PriceAtBooking = prices[0].UnitPrice;
            PriceHistoryJson = prices.Length == 1 ? null : System.Text.Json.JsonSerializer.Serialize(prices);
        }
		public BookingStatus Status { get; set; } = BookingStatus.Active;
		public DateTime CreatedAt { get; set; }
		public Tour? Tour { get; set; }
	}
}
