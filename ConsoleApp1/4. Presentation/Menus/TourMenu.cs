using _1._Domain.Entities;
using _2._Application.Services;
namespace _4._Presentation.Menus;

public class TourMenu(TourService tours)
{
    public void Show()
    {
        var options = new List<(string Label, Action RunOption)>
        {
            ("Bütün marşrutlar", () => Cards(tours.GetAll(), Ticket)),
            ("Ad və istiqamət üzrə axtar", () => Cards(tours.SearchTours(Text("Ad və ya istiqamət")), Ticket)),
            ("Boş yerlər", () => ShowTour()),
            ("Populyar turlar", ShowPopularTours),
            ("Qiymət və tarix filtri", Filter)
        };
        if (tours.IsAdmin)
        {
            options.Add(("Yeni tur", () => EditForm(null, 0)));
            options.Add(("Turu redaktə et", Edit));
            options.Add(("Turu sil", Delete));
        }
        options.Add(("Turun detalları", () => ShowTour()));
        ShowMenu("01   /   Turlar", options);
    }

    private void ShowPopularTours()
    {
        int count = Number("İlk neçə tur?");
        Cards(tours.GetMostBookedTours(count), x =>
            Line($"#{x.TourId}  {x.TourName}    /    {x.TotalSeats} yer tutulub", ConsoleColor.Cyan));
    }

    private void Filter()
    {
        Line("Meyarı ötürmək üçün Enter basın.");
        var dest = Ask("İstiqamət", s => s == "" ? null : TourService.DestinationError(s));
        var min = Money("Minimum qiymət", true);
        var max = Money("Maksimum qiymət", true, min);
        var from = Day("İlk tarix", true);
        var to = Day("Son tarix", true, from);
        Cards(tours.FilterTours(dest, min, max, from, to, Asc("Qiymət")), Ticket);
    }

    private (Tour? Tour, int UsedSeats) ShowTour()
    {
        var tour = tours.GetById(Number("Tur ID"));
        if (tour == null)
        {
            Error("Tur tapılmadı.");
            return (null, 0);
        }
        Ticket(tour);
        long free = tours.GetAvailableSeats(tour.Id) ?? 0;
        int used = (int)(tour.Capacity - free);
        int filled = (int)Math.Clamp(20L * used / Math.Max(1, tour.Capacity), 0, 20);
        Capacity(filled, free);
        return (tour, used);
    }

    private void Delete()
    {
        var (tour, _) = ShowTour();
        if (tour != null && Confirm("Turu həmişəlik silmək istəyirsiniz?"))
            Save(() => tours.Delete(tour.Id));
    }

    private void Edit()
    {
        var (tour, used) = ShowTour();
        if (tour != null) EditForm(tour, used);
    }

    private static int ReadCapacity(int used, int? previous)
    {
        int minimum = Math.Max(1, used);
        string? Validate(string input)
        {
            if (int.TryParse(input, out int value) && value >= minimum) return null;
            return $"Ən azı {minimum} yer olmalıdır.";
        }
        return int.Parse(Ask("Ümumi yer sayı", Validate, initial: previous?.ToString()));
    }

    private void EditForm(Tour? old, int used)
    {
        bool locked = old != null && used > 0;
        if (locked) Line($"Aktiv rezervasiya var. İstiqamət ({old!.Destination}) və tarix ({old.StartDate:dd.MM.yyyy}) dəyişdirilə bilməz.", ConsoleColor.Yellow);
        var t = new Tour
        {
            Id = old?.Id ?? 0,
            Name = Text("Turun adı", old?.Name),
            Destination = locked ? old!.Destination : Ask("İstiqamət", TourService.DestinationError, initial: old?.Destination),
            StartDate = locked ? old!.StartDate : Day("Yola düşmə", false, DateTime.Today, old?.StartDate)!.Value,
            Price = Money("Bir nəfər üçün qiymət / AZN", initial: old?.Price)!.Value,
            Capacity = ReadCapacity(used, old?.Capacity)
        };
        Ticket(t);
        if (Confirm("Yadda saxlanılsın?")) Save(() => old == null ? tours.Create(t) : tours.Update(old.Id, t));
    }
}
