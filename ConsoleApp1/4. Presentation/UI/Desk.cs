global using static _4._Presentation.UI.Desk;
using System.Globalization;
using _1._Domain.Entities;
using _1._Domain.Enums;
using Microsoft.EntityFrameworkCore;
using _3._Infrastructure.Persistence;
namespace _4._Presentation.UI;

internal sealed class Back : Exception;
internal static partial class Desk
{
    static bool Live => !Console.IsOutputRedirected && !Console.IsInputRedirected;
    public static string Profile = "";
    public static TourDbContext Db = null!;
    public static void Error(string text) => Line("!  " + text, ConsoleColor.Red);
    public static void Pause()
    {
        if (!Live) return;
        Line();
        Line("Enter  /  davam et", ConsoleColor.Cyan);
        while (WaitKey().Key is not (ConsoleKey.Enter or ConsoleKey.Escape)) { }
    }
    public static int Menu(string title, string zero, string[] items, bool hero = false, string info = "")
    {
        int pos = 1;
        while (true)
        {
            drawing.Clear();
            scroll = 0;
            if (!Defer(() => MenuBody(title, zero, items, hero, info, pos))) MenuBody(title, zero, items, hero, info, pos);
            if (!Live)
            {
                if (int.TryParse(Read(), out int n) && n >= 0 && n <= items.Length) return n;
                Error("Menyudan nömrə seçin."); continue;
            }
            ConsoleKeyInfo k;
            try { k = WaitKey(); } finally { Console.CursorVisible = true; }
            if (k.Key == ConsoleKey.Escape) return 0;
            if (k.Key == ConsoleKey.Enter) return pos;
            if (k.KeyChar >= '0' && k.KeyChar <= '0' + items.Length) return k.KeyChar - '0';
            if (k.Key == ConsoleKey.UpArrow) pos = pos == 1 ? items.Length : pos - 1;
            if (k.Key == ConsoleKey.DownArrow) pos = pos % items.Length + 1;
        }
    }
    static string Read(bool secret = false)
    {
        if (!Live) return Console.ReadLine() ?? throw new EndOfStreamException();
        var value = new System.Text.StringBuilder();
        while (true)
        {
            var shown = secret ? new string('*', value.Length) : value.ToString();
            var k = WaitKey(shown);
            if (k.Key == ConsoleKey.Escape) throw new Back();
            if (k.Key == ConsoleKey.Enter) { Line("> " + shown); return value.ToString(); }
            if (k.Key == ConsoleKey.Backspace && value.Length > 0) value.Length--;
            else if (!char.IsControl(k.KeyChar)) value.Append(k.KeyChar);
        }
    }
    public static string Ask(string label, Func<string, string?> check, bool secret = false, string? initial = null)
    {
        while (true)
        {
            Line(label + (initial == null ? "" : $"  [{initial}]"), ConsoleColor.Cyan);
            if (!Live) Console.Write("  > ");
            string raw = Read(secret);
            string s = secret ? raw : raw.Trim();
            if (s == "" && initial != null) s = initial;
            string? error = check(s);
            if (error == null) return s;
            Error(error);
        }
    }
    public static string Text(string label, string? initial = null, bool optional = false) =>
        Ask(label, s => optional && s == "" ? null : s.Length is > 0 and <= 200 && !s.Any(char.IsControl)
            && s.Any(char.IsLetterOrDigit) ? null : "1-200 simvol daxil edin. Hərf və ya rəqəm olmalıdır.", false, initial);
    public static int Number(string label, int? initial = null, int max = int.MaxValue) =>
        int.Parse(Ask(label, s => int.TryParse(s, out int n) && n > 0 && n <= max ? null :
            $"1 ilə {max} arasında tam ədəd daxil edin.", false, initial?.ToString()));
    public static decimal? Money(string label, bool optional = false, decimal? min = null, decimal? initial = null)
    {
        decimal n = 0;
        var s = Ask(label, v => optional && v == "" ? null :
            !System.Text.RegularExpressions.Regex.IsMatch(v, @"^[0-9]{1,16}([.,][0-9]{1,2})?$") ||
            !decimal.TryParse(v.Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out n)
            ? "Qiyməti 45 və ya 45,50 formasında yazın." : n < min ? "Maksimum qiymət minimumdan az ola bilməz." : null,
            false, initial?.ToString("0.00", CultureInfo.InvariantCulture));
        return s == "" ? null : n;
    }
    public static DateTime? Day(string label, bool optional = false, DateTime? min = null, DateTime? initial = null)
    {
        DateTime date = default;
        string s = Ask(label + "  /  gg.aa.iiii", v => optional && v == "" ? null :
            !DateTime.TryParseExact(v, ["dd.MM.yyyy", "yyyy-MM-dd"], CultureInfo.InvariantCulture, DateTimeStyles.None, out date)
            ? "Düzgün tarix yazın. Məsələn, 25.08.2030" : date < min ? $"Ən erkən tarix {min:dd.MM.yyyy}" : null,
            false, initial?.ToString("dd.MM.yyyy"));
        return s == "" ? null : date;
    }
    public static bool Asc(string label) => Ask(label + "   1 Artan   2 Azalan", s => s is "1" or "2" ? null : "1 və ya 2 seçin.") == "1";
    public static bool Confirm(string message) => Ask(message + "  [b/X]", s => s is "b" or "B" or "x" or "X" or "" ? null : "Bəli üçün B, xeyr üçün X.") is "b" or "B";
    public static void Run(string title, Action action)
    {
        Page(title);
        Line("Esc  geri    /    Enter  mövcud dəyəri saxla", ConsoleColor.DarkCyan);
        try { action(); }
        catch (Back) { return; }
        catch (Exception ex) when (ex is DbUpdateException or Microsoft.Data.SqlClient.SqlException)
        { Error("Baza əməliyyatı tamamlanmadı. Məlumatları yeniləyib yoxlayın."); }
        finally { Db.ChangeTracker.Clear(); }
        Pause();
    }
    public static void Save(Func<string> action)
    {
        Db.ChangeTracker.Clear();
        using var tx = Db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable);
        string result = action();
        tx.Commit();
        Rule();
        Line(result, ConsoleColor.Yellow);
    }
    public static void Cards<T>(IEnumerable<T> rows, Action<T> draw)
    {
        var list = rows.ToList();
        if (list.Count == 0) { Line("Uyğun nəticə yoxdur.", ConsoleColor.Yellow); return; }
        int size = Live ? Math.Clamp((Console.WindowHeight - 10) / 4, 1, 8) : list.Count;
        for (int i = 0; i < list.Count; i += size)
        {
            if (i > 0) { Line("Enter  növbəti səhifə    Esc  geri", ConsoleColor.Cyan); if (WaitKey().Key == ConsoleKey.Escape) throw new Back(); Page("Nəticələr"); }
            Line($"{i + 1}-{Math.Min(i + size, list.Count)}  /  {list.Count}", ConsoleColor.DarkCyan);
            foreach (var row in list.Skip(i).Take(size)) { draw(row); Line(); }
        }
    }
    public static void Ticket(Tour t)
    {
        Strip($"{(t.Id == 0 ? "YENİ" : $"#{t.Id:000}")}   {t.Name}   ->   {t.Destination}", "", White, Tile);
        Line($"{t.StartDate:dd.MM.yyyy}    /    {t.Price:0.00} AZN / nəfər    /    {t.Capacity} yer", ConsoleColor.Cyan);
    }
    public static void BookingPrice(SeatPrice[] prices)
    {
        foreach (var part in prices)
            Line($"{part.Count} yer   /   Adambaşına: {part.UnitPrice:0.00} AZN", ConsoleColor.Cyan);
        Line($"Ümumi məbləğ: {prices.Sum(p => p.Count * p.UnitPrice):0.00} AZN", ConsoleColor.Yellow);
    }
    public static void Ticket(Booking b)
    {
        Strip($"#{b.Id:000}   {b.CustomerName}    /    Tur #{b.TourId}    /    {b.SeatCount} yer", "", White, Tile);
        BookingPrice(b.Prices());
        bool active = b.Status == BookingStatus.Active;
        Line($"{(active ? "Aktiv" : "Ləğv edilib")}    /    {b.CreatedAt:dd.MM.yyyy HH:mm}", active ? ConsoleColor.Green : ConsoleColor.Yellow);
    }
}



