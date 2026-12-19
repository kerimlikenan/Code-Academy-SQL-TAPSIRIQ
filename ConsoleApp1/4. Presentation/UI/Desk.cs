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
    // Hər seçim öz adı və işə salacağı metodla birlikdə verilir.
    public static void ShowMenu(string title, List<(string Label, Action RunOption)> options)
    {
        var labels = options.Select(option => option.Label).ToArray();
        while (true)
        {
            int choice = Menu(title, "Geri", labels);
            if (choice == 0) return;
            var option = options[choice - 1];
            Run(option.Label, option.RunOption);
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
        string? Validate(string input)
        {
            if (optional && input == "") return null;
            bool validFormat = System.Text.RegularExpressions.Regex.IsMatch(input, @"^[0-9]{1,16}([.,][0-9]{1,2})?$");
            if (!validFormat || !decimal.TryParse(input.Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out n))
                return "Qiyməti 45 və ya 45,50 formasında yazın.";
            if (n < min) return "Maksimum qiymət minimumdan az ola bilməz.";
            return null;
        }

        string value = Ask(label, Validate, initial: initial?.ToString("0.00", CultureInfo.InvariantCulture));
        return value == "" ? null : n;
    }

    public static DateTime? Day(string label, bool optional = false, DateTime? min = null, DateTime? initial = null)
    {
        DateTime date = default;
        string? Validate(string input)
        {
            if (optional && input == "") return null;
            string[] formats = ["dd.MM.yyyy", "yyyy-MM-dd"];
            if (!DateTime.TryParseExact(input, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
                return "Düzgün tarix yazın. Məsələn, 25.08.2030";
            if (date < min) return $"Ən erkən tarix {min:dd.MM.yyyy}";
            return null;
        }

        string value = Ask(label + "  /  gg.aa.iiii", Validate, initial: initial?.ToString("dd.MM.yyyy"));
        return value == "" ? null : date;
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
        int size = Live ? Math.Clamp((Console.WindowHeight - 10) / (typeof(T) == typeof(Booking) ? 6 : 4), 1, 8) : list.Count;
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
        Detail($"{t.StartDate:dd.MM.yyyy}   /   {t.Capacity} yer", $"{t.Price:0.00} AZN / nəfər", Mint);
    }
    public static void BookingPrice(SeatPrice[] prices)
    {
        foreach (var part in prices)
            Detail($"{part.Count} yer", $"{part.UnitPrice:0.00} AZN / nəfər", White);
        Detail("Ümumi məbləğ", $"{prices.Sum(p => p.Count * p.UnitPrice):0.00} AZN", Gold);
    }
    public static void Ticket(Booking b)
    {
        Strip($"#{b.Id:000}   {b.CustomerName}    /    Tur #{b.TourId}    /    {b.SeatCount} yer", "", White, Tile);
        bool active = b.Status == BookingStatus.Active;
        Detail($"{b.CreatedAt:dd.MM.yyyy HH:mm}", active ? "AKTİV" : "LƏĞV EDİLİB", active ? Mint : Coral);
        BookingPrice(b.Prices());
    }
}

