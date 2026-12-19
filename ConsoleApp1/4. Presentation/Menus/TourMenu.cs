using _1._Domain.Entities;
using _2._Application.Services;
namespace _4._Presentation.Menus;

public class TourMenu(TourService tours)
{
    public void Show()
    {
        string[] items = ["Bütün marşrutlar", "Ad və istiqamət üzrə axtar", "Boş yerlər", "Populyar turlar", "Qiymət və tarix filtri", "Yeni tur", "Turu redaktə et", "Turu sil", "Turun detalları"];
        if (!tours.IsAdmin) items = [.. items[..5], items[8]];
        while (true)
        {
            int n = Menu("01   /   Turlar", "Geri", items);
            if (n == 0) return;
            Run(items[n - 1], () => Execute(!tours.IsAdmin && n == 6 ? 9 : n));
        }
    }
    void Execute(int n)
    {
        if (n == 1) { Cards(tours.GetAll(), Ticket); return; }
        if (n == 2) { Cards(tours.SearchTours(Text("Ad və ya istiqamət")), Ticket); return; }
        if (n == 4)
        {
            Cards(tours.GetMostBookedTours(Number("İlk neçə tur?")), x =>
                Line($"#{x.TourId}  {x.TourName}    /    {x.TotalSeats} yer tutulub", ConsoleColor.Cyan));
            return;
        }
        if (n == 5)
        {
            Line("Meyarı ötürmək üçün Enter basın.");
            var dest = Ask("İstiqamət", s => s == "" ? null : TourService.DestinationError(s));
            var min = Money("Minimum qiymət", true);
            var max = Money("Maksimum qiymət", true, min);
            var from = Day("İlk tarix", true);
            var to = Day("Son tarix", true, from);
            Cards(tours.FilterTours(dest, min, max, from, to, Asc("Qiymət")), Ticket);
            return;
        }
        Tour? old = null;
        int used = 0;
        if (n != 6)
        {
            old = tours.GetById(Number("Tur ID"));
            if (old == null) { Error("Tur tapılmadı."); return; }
            Ticket(old);
            long free = tours.GetAvailableSeats(old.Id) ?? 0;
            used = (int)(old.Capacity - free);
            int filled = (int)Math.Clamp(20L * used / Math.Max(1, old.Capacity), 0, 20);
            Capacity(filled, free);
            if (n == 8 && Confirm("Turu həmişəlik silmək istəyirsiniz?")) Save(() => tours.Delete(old.Id));
            if (n != 7) return;
        }
        bool locked = old != null && used > 0;
        if (locked) Line($"Aktiv rezervasiya var. İstiqamət ({old!.Destination}) və tarix ({old.StartDate:dd.MM.yyyy}) dəyişdirilə bilməz.", ConsoleColor.Yellow);
        var t = new Tour
        {
            Id = old?.Id ?? 0,
            Name = Text("Turun adı", old?.Name),
            Destination = locked ? old!.Destination : Ask("İstiqamət", TourService.DestinationError, initial: old?.Destination),
            StartDate = locked ? old!.StartDate : Day("Yola düşmə", false, DateTime.Today, old?.StartDate)!.Value,
            Price = Money("Bir nəfər üçün qiymət / AZN", initial: old?.Price)!.Value,
            Capacity = int.Parse(Ask("Ümumi yer sayı", s => int.TryParse(s, out var c) && c >= Math.Max(1, used) ? null : $"Ən azı {Math.Max(1, used)} yer olmalıdır.", false, old?.Capacity.ToString()))
        };
        Ticket(t);
        if (Confirm("Yadda saxlanılsın?")) Save(() => old == null ? tours.Create(t) : tours.Update(old.Id, t));
    }
}

