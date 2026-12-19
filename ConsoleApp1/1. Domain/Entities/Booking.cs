using _1._Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text.Json;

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

        // Eyni qiymətli yerlər üçün ayrıca JSON saxlamağa ehtiyac yoxdur.
        public SeatPrice[] Prices()
        {
            if (PriceHistoryJson == null)
                return [new SeatPrice(SeatCount, PriceAtBooking)];

            return JsonSerializer.Deserialize<SeatPrice[]>(PriceHistoryJson)!;
        }

        public decimal TotalPrice => Prices().Sum(p => p.Count * p.UnitPrice);

        public SeatPrice[] Quote(int tourId, int seats, decimal currentPrice)
        {
            if (tourId != TourId) return [new SeatPrice(seats, currentPrice)];
            // Əvvəl alınan yerləri saxlayırıq. Say azalanda son alınanlar çıxır.
            var result = new List<SeatPrice>();
            int remaining = seats;
            foreach (var group in Prices())
            {
                int kept = Math.Min(group.Count, remaining);
                result.Add(new SeatPrice(kept, group.UnitPrice));
                remaining -= kept;
                if (remaining == 0) return result.ToArray();
            }

            // Yalnız əlavə yerlər cari qiymətlə alınır.
            int last = result.Count - 1;
            if (last >= 0 && result[last].UnitPrice == currentPrice)
                result[last] = new SeatPrice(result[last].Count + remaining, currentPrice);
            else
                result.Add(new SeatPrice(remaining, currentPrice));

            return result.ToArray();
        }

        public void ApplyPrices(SeatPrice[] prices)
        {
            SeatCount = prices.Sum(p => p.Count);
            PriceAtBooking = prices[0].UnitPrice;
            PriceHistoryJson = prices.Length == 1 ? null : JsonSerializer.Serialize(prices);
        }
        public BookingStatus Status { get; set; } = BookingStatus.Active;
        public DateTime CreatedAt { get; set; }
        public Tour? Tour { get; set; }
    }
}
