using System.Runtime.InteropServices;
namespace _4._Presentation.UI;

internal static partial class Desk
{
    const int Ink = 0x0B1928, Tile = 0x152D42, White = 0xF3F8FF, Mist = 0xABC6D8,
        Mint = 0x62E5C0, Gold = 0xFFBE78, Coral = 0xFF897D;
    [DllImport("kernel32.dll")] static extern IntPtr GetStdHandle(int id);
    [DllImport("kernel32.dll")] static extern bool GetConsoleMode(IntPtr h, out uint mode);
    [DllImport("kernel32.dll")] static extern bool SetConsoleMode(IntPtr h, uint mode);
    static readonly bool Rich = EnableColors();
    static bool EnableColors()
    {
        if (!Live || Environment.GetEnvironmentVariable("NO_COLOR") != null) return false;
        if (!OperatingSystem.IsWindows()) return Environment.GetEnvironmentVariable("TERM") != "dumb";
        var handle = GetStdHandle(-11);
        return GetConsoleMode(handle, out var mode) && SetConsoleMode(handle, mode | 4);
    }
    static string Rgb(int c) => $"{c >> 16};{(c >> 8) & 255};{c & 255}";
    static string Fit(string text, int width)
    {
        if (width <= 0) return "";
        if (text.Length <= width) return text.PadRight(width);
        if (width < 4) return text.Substring(0, width);
        return text.Substring(0, width - 3) + "...";
    }

    static void Paint(string s, int fg, int bg)
    {
        if (rendering) { rows[^1].Add((s, fg, bg)); return; }
        if (Rich) Console.Write($"\x1b[38;2;{Rgb(fg)};48;2;{Rgb(bg)}m{s}");
        else
        {
            if (Live)
            {
                Console.BackgroundColor = bg switch { Mint => ConsoleColor.Cyan, Gold => ConsoleColor.Yellow, Coral => ConsoleColor.Red, Tile => ConsoleColor.DarkBlue, _ => ConsoleColor.Black };
                Console.ForegroundColor = fg switch { Ink => ConsoleColor.Black, Gold => ConsoleColor.Yellow, Mint => ConsoleColor.Cyan, Coral => ConsoleColor.Red, _ => ConsoleColor.White };
            }
            Console.Write(s);
        }
    }
    static void Start() { if (rendering) rows.Add([]); Paint(new string(' ', Margin), White, Ink); }
    static void End()
    {
        if (rendering) return;
        if (Rich) Console.Write($"\x1b[38;2;{Rgb(White)};48;2;{Rgb(Ink)}m\x1b[K");
        else if (Live) Console.ResetColor();
        Console.WriteLine();
    }
    static void Strip(string left, string right, int fg, int bg)
    {
        if (Defer(() => Strip(left, right, fg, bg))) return;
        if (left.Length + right.Length + 3 > Width) right = "";
        while (left.Length > Width - 4)
        {
            Start(); Paint("  " + left[..(Width - 4)] + "  ", fg, bg); End();
            left = left[(Width - 4)..];
        }
        Start();
        Paint(Fit("  " + left, Width - right.Length - 2) + right + "  ", fg, bg);
        End();
    }
    public static void Line(string text = "", ConsoleColor color = ConsoleColor.Gray)
    {
        if (Defer(() => Line(text, color))) return;
        int fg = color switch
        {
            ConsoleColor.Red => Coral,
            ConsoleColor.Green or ConsoleColor.Cyan => Mint,
            ConsoleColor.Yellow => Gold,
            ConsoleColor.White => White,
            _ => Mist
        };
        int limit = Width - 3;
        do
        {
            int take = Math.Min(limit, text.Length);
            Start(); Paint("  " + text[..take], fg, Ink); End();
            text = text[take..];
        } while (text.Length > 0);
    }
    public static void Rule() => Strip("", "", Mist, Tile);
    static void Panorama()
    {
        // Dağ mənzərəsi üçün hər xananın fon rəngi hesablanır.
        int[] sky = [0x3F5180, 0x805C88, 0xCE7784, 0xF5987A, 0xFFBB82, 0xFFD198, 0xFFD198];
        for (int y = 0; y < sky.Length; y++)
        {
            Start();
            int last = -1, run = 0;
            for (int x = 0; x < Width; x++)
            {
                double u = x * 80.0 / Width;
                int c = sky[y];
                if (Math.Pow((u - 55) / 5.6, 2) + Math.Pow((y - 3.4) / 2.5, 2) <= 1) c = 0xFFE6A2;
                double peak = Math.Min(0.65 + Math.Abs(u - 23) * .19, 1.7 + Math.Abs(u - 37) * .20);
                if (y >= peak) c = peak < 1.7 && y <= 2 ? 0xFFE1C9 : u < 23 ? 0x815479 : 0x604D76;
                if (y >= Math.Min(1.7 + Math.Abs(u - 73) * .19, 2.7 + Math.Abs(u - 10) * .21)) c = 0x384967;
                if (y >= Math.Min(2.8 + u * .095, 3.2 + (80 - u) * .085)) c = 0x1C354F;
                if (y == 6) c = Ink;
                if (c != last && run > 0) { Paint(new string(' ', run), White, last); run = 0; }
                last = c; run++;
            }
            Paint(new string(' ', run), White, last); End();
        }
    }
    public static void Page(string title, bool hero = false)
    {
        if (Live && !rendering) { drawing.Clear(); scroll = 0; drawing.Add(() => Page(title, hero)); return; }
        if (Height >= 24) Line();
        Strip("S Ə F Ə R    /    AZ", DateTime.Today.ToString("dd.MM.yyyy"), Mint, Tile);
        if (hero && Rich && Width >= 48 && Height >= 25) Panorama();
        if (Profile != "") Strip(Fit(Profile, Width - 4).TrimEnd(), "", Mist, Ink);
        if (Height >= 23) Line();
        Line(title, ConsoleColor.White);
        if (Height >= 23) Line();
    }
    static void Option(int i, string label, bool selected, bool roomy)
    {
        bool warning = label is "Turu sil" or "Həmişəlik sil" or "Ləğv et";
        int accent = warning ? Coral : Mint;
        int bg = selected ? accent : Tile;
        int fg = selected ? Ink : warning ? Coral : White;
        string hint = selected && Width >= label.Length + 20 ? "[Enter]  " : "";
        if (roomy) Strip("", "", fg, bg);
        Start();
        Paint($" {(selected ? ">" : " ")} {i:00}  ", selected ? Ink : accent, bg);
        Paint(Fit(label, Width - 7 - hint.Length), fg, bg);
        if (hint != "") Paint(hint, Ink, bg);
        End();
        if (roomy) Strip("", "", fg, bg);
    }

    static void Detail(string label, string value, int color)
    {
        if (Defer(() => Detail(label, value, color))) return;
        if (Width < label.Length + value.Length + 6)
        {
            Line(label);
            Strip(value, "", color, Ink);
            return;
        }
        Start();
        Paint("  " + label, Mist, Ink);
        Paint(value.PadLeft(Width - label.Length - 4), color, Ink);
        End();
    }

    public static void Capacity(int filled, long free)
    {
        if (Defer(() => Capacity(filled, free))) return;
        if (Width < 48 || !Live) { Line($"{free} boş yer", ConsoleColor.Green); return; }
        Start(); Paint("  ", White, Ink);
        Paint(new string(' ', filled), Ink, Gold);
        Paint(new string(' ', 20 - filled), Ink, Tile);
        Paint($"   {free} boş yer", Mint, Ink); End();
    }
}

