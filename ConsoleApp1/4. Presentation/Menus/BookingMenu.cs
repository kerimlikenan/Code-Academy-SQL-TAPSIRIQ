using _1._Domain.Entities;
using _1._Domain.Enums;
using _2._Application.Services;
namespace _4._Presentation.Menus;

public class BookingMenu(BookingService bookings, TourService tours, string? fullName)
{
    public void Show()
    {
        string[] items = ["Rezervasiyalar", "ID ilə bax", "Tur üzrə bax", "Müştəri axtar", "Status və tarix filtri", "Yer ayır", "Redaktə et", "Ləğv et", "Həmişəlik sil"];
        while (true)
        {
            int n = Menu("02   /   Rezervasiyalar", "Geri", items);
            if (n == 0) return;
            Run(items[n - 1], () => Execute(n));
        }
    }
    void Execute(int n)
    {
        if (n == 1) { Cards(bookings.GetAll(), Ticket); return; }
        if (n == 3) { Cards(bookings.GetBookingsByTour(Number("Tur ID")), Ticket); return; }
        if (n == 4) { Cards(bookings.SearchBookings(Text("Müştərinin adı")), Ticket); return; }
        if (n == 5)
        {
            Line("Meyarı ötürmək üçün Enter basın.");
            var status = Ask("1 Aktiv   2 Ləğv edilib", s => s is "" or "1" or "2" ? null : "1, 2 və ya Enter seçin.");
            var from = Day("İlk tarix", true);
            var to = Day("Son tarix", true, from);
            Cards(bookings.FilterBookings(status == "1" ? BookingStatus.Active : status == "2" ? BookingStatus.Cancelled : null, from, to, Asc("Yer sayı")), Ticket);
            return;
        }
        Booking? old = null;
        if (n != 6)
        {
            old = bookings.GetById(Number("Rezervasiya ID"));
            if (old == null) { Error("Rezervasiya tapılmadı."); return; }
            Ticket(old);
            if (n == 2) return;
            if (n == 9)
            {
                if (Confirm("Qeyd tarixçədən də silinəcək. Davam edilsin?")) Save(() => bookings.Delete(old.Id));
                return;
            }
            if (old.Status == BookingStatus.Cancelled) { Error("Rezervasiya artıq ləğv edilib."); return; }
            if (n == 8)
            {
                if (Confirm("Yerlər boşalacaq, qeyd tarixçədə qalacaq. Ləğv edilsin?")) Save(() => bookings.CancelBooking(old.Id));
                return;
            }
        }
        var upcoming = tours.Upcoming();
        if (upcoming.Count == 0) { Line("Qarşıda tur yoxdur."); return; }
        Cards(upcoming, Ticket);
        Tour? tour;
        long available;
        do
        {
            tour = tours.GetById(Number("Tur ID", old?.TourId));
            if (tour == null || tour.StartDate.Date < DateTime.Today) { Error("Qarşıdakı turlardan birini seçin."); available = 0; continue; }
            available = (tours.GetAvailableSeats(tour.Id) ?? 0) + (old?.TourId == tour.Id ? old.SeatCount : 0);
            if (available <= 0) { Error("Boş yer yoxdur."); return; }
        } while (tour == null || available <= 0);
        Ticket(tour);
        string name = NameValidator.Normalize(Ask("Müştərinin adı və soyadı (Enter ilə göstərilən adı seçin)",
            NameValidator.Validate, false, NameValidator.Normalize(old?.CustomerName ?? fullName)));
        int seats = Number($"Yer sayı / maksimum {available}", old?.SeatCount, (int)available);
        SeatPrice[] prices = old?.Quote(tour.Id, seats, tour.Price) ?? [new SeatPrice(seats, tour.Price)];
        Line($"{name}   /   {seats} nəfər", ConsoleColor.White);
        BookingPrice(prices);
        if (Confirm("Təsdiqləyirsiniz?")) Save(() => old == null ?
            bookings.Create(new Booking { TourId = tour.Id, CustomerName = name, SeatCount = seats }, tour.Price) :
            bookings.Update(old.Id, tour.Id, name, seats, prices));
    }
}
