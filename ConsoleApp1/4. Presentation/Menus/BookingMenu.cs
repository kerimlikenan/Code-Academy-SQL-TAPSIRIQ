using _1._Domain.Entities;
using _1._Domain.Enums;
using _2._Application.Services;
namespace _4._Presentation.Menus;

public class BookingMenu(BookingService bookings, TourService tours, string? fullName)
{
    public void Show()
    {
        ShowMenu("02   /   Rezervasiyalar",
        [
            ("Rezervasiyalar", () => Cards(bookings.GetAll(), Ticket)),
            ("ID ilə bax", () => SelectBooking()),
            ("Tur üzrə bax", () => Cards(bookings.GetBookingsByTour(Number("Tur ID")), Ticket)),
            ("Müştəri axtar", () => Cards(bookings.SearchBookings(Text("Müştərinin adı")), Ticket)),
            ("Status və tarix filtri", Filter),
            ("Yer ayır", () => EditForm(null)),
            ("Redaktə et", Edit),
            ("Ləğv et", Cancel),
            ("Həmişəlik sil", Delete)
        ]);
    }

    private void Filter()
    {
        Line("Meyarı ötürmək üçün Enter basın.");
        var choice = Ask("1 Aktiv   2 Ləğv edilib", s => s is "" or "1" or "2" ? null : "1, 2 və ya Enter seçin.");
        BookingStatus? status = null;
        if (choice == "1") status = BookingStatus.Active;
        if (choice == "2") status = BookingStatus.Cancelled;
        var from = Day("İlk tarix", true);
        var to = Day("Son tarix", true, from);
        Cards(bookings.FilterBookings(status, from, to, Asc("Yer sayı")), Ticket);
    }

    private Booking? SelectBooking(bool activeOnly = false)
    {
        var booking = bookings.GetById(Number("Rezervasiya ID"));
        if (booking == null)
        {
            Error("Rezervasiya tapılmadı.");
            return null;
        }
        Ticket(booking);
        if (activeOnly && booking.Status == BookingStatus.Cancelled)
        {
            Error("Rezervasiya artıq ləğv edilib.");
            return null;
        }
        return booking;
    }

    private void Delete()
    {
        var booking = SelectBooking();
        if (booking != null && Confirm("Qeyd tarixçədən də silinəcək. Davam edilsin?"))
            Save(() => bookings.Delete(booking.Id));
    }

    private void Cancel()
    {
        var booking = SelectBooking(activeOnly: true);
        if (booking != null && Confirm("Yerlər boşalacaq, qeyd tarixçədə qalacaq. Ləğv edilsin?"))
            Save(() => bookings.CancelBooking(booking.Id));
    }

    private void Edit()
    {
        var booking = SelectBooking(activeOnly: true);
        if (booking != null) EditForm(booking);
    }

    private void EditForm(Booking? old)
    {
        var upcoming = tours.Upcoming();
        if (upcoming.Count == 0) { Line("Qarşıda tur yoxdur."); return; }
        Cards(upcoming, Ticket);
        Tour? tour = null;
        while (tour == null)
        {
            var selected = tours.GetById(Number("Tur ID", old?.TourId));
            if (selected == null || selected.StartDate.Date < DateTime.Today)
                Error("Qarşıdakı turlardan birini seçin.");
            else
                tour = selected;
        }

        long available = tours.GetAvailableSeats(tour.Id) ?? 0;
        // Eyni turda öz yerlərimizi yenidən seçə bilərik.
        if (old?.TourId == tour.Id) available += old.SeatCount;
        if (available <= 0)
        {
            Error("Boş yer yoxdur.");
            return;
        }
        Ticket(tour);
        string name = NameValidator.Normalize(Ask("Müştərinin adı və soyadı (Enter ilə göstərilən adı seçin)",
            NameValidator.Validate, false, NameValidator.Normalize(old?.CustomerName ?? fullName)));
        int seats = Number($"Yer sayı / maksimum {available}", old?.SeatCount, (int)available);
        SeatPrice[] prices = old?.Quote(tour.Id, seats, tour.Price) ?? [new SeatPrice(seats, tour.Price)];
        Line($"{name}   /   {seats} nəfər", ConsoleColor.White);
        BookingPrice(prices);
        if (!Confirm("Təsdiqləyirsiniz?")) return;
        if (old == null)
        {
            var booking = new Booking { TourId = tour.Id, CustomerName = name, SeatCount = seats };
            Save(() => bookings.Create(booking, tour.Price));
        }
        else
        {
            Save(() => bookings.Update(old.Id, tour.Id, name, seats, prices));
        }
    }
}
