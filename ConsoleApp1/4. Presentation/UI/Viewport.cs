namespace _4._Presentation.UI;

internal static partial class Desk
{
    // Pəncərə ölçüsü dəyişəndə yalnız ekranı yenidən çəkirik. SQL əməliyyatları təkrarlanmır.
    static readonly List<Action> drawing = [];
    static readonly List<List<(string text, int fg, int bg)>> rows = [];
    static bool rendering;
    static int columns = 80, Height = 30, focus = -1, scroll;
    static int Width
    {
        get
        {
            int extra = Math.Max(0, columns - 90) / 3;
            int maximum = Math.Min(120, 80 + extra);
            return Math.Clamp(columns - 4, 12, maximum);
        }
    }

    static int Margin => Live ? Math.Max(0, (columns - Width) / 2) : 0;

    static bool Defer(Action draw)
    {
        if (!Live || rendering) return false;
        drawing.Add(draw);
        if (drawing.Count > 300) drawing.RemoveRange(1, 100);
        return true;
    }
    static (int w, int h) Size() => (Console.WindowWidth, Console.WindowHeight);
    static void Layout(int w, int h, bool editing)
    {
        (columns, Height) = (w, h);
        rows.Clear();
        focus = -1;
        rendering = true;
        try
        {
            foreach (var draw in drawing) draw();
            if (editing) { Start(); Paint("  > ", Mint, Ink); }
        }
        finally { rendering = false; }
    }
    static (int first, int length, int top) View()
    {
        int space = Math.Max(1, Height - 1);
        int count = Math.Min(space, rows.Count);
        int first = focus < 0 ? rows.Count - count - scroll : focus - count / 2;
        first = Math.Clamp(first, 0, rows.Count - count);
        int top = focus < 0 ? Math.Min(3, (space - count) / 3) : (space - count) / 2;
        return (first, count, top);
    }
    static (int, int) previousSize;
    static int previousTop, previousBottom;
    // Uzun mətndə istifadəçinin son yazdığı hissə görünsün.
    static string VisibleInput(string input)
    {
        int limit = Width - 6;
        if (input.Length <= limit) return input;
        return "<" + input.Substring(input.Length - limit + 1);
    }

    static void DrawAnsi(string? input)
    {
        var (first, count, top) = View();
        var frame = new System.Text.StringBuilder("\x1b[?25l");
        string reset = $"\x1b[38;2;{Rgb(White)};48;2;{Rgb(Ink)}m";
        frame.Append(reset);
        if (previousSize != (columns, Height)) frame.Append("\x1b[2J");
        else
        {
            for (int y = previousTop; y < previousBottom; y++)
                if (y < top || y >= top + count) frame.Append($"\x1b[{y + 1};1H\x1b[2K");
        }
        previousSize = (columns, Height);
        previousTop = top; previousBottom = top + count;
        frame.Append($"\x1b[{Height};1H\x1b[2K");
        if (rows.Count > count && focus < 0 && Width >= 25)
            frame.Append($"\x1b[{Height};{Margin + 1}H").Append(Fit($"  PgUp/PgDn   {first + 1}-{first + count}/{rows.Count}", Width));
        for (int i = 0; i < count; i++)
        {
            frame.Append($"\x1b[{top + i + 1};1H");
            foreach (var part in rows[first + i])
                frame.Append($"\x1b[38;2;{Rgb(part.fg)};48;2;{Rgb(part.bg)}m").Append(part.text);
            frame.Append(reset).Append("\x1b[K");
            if (input != null && first + i == rows.Count - 1)
            {
                frame.Append(VisibleInput(input)).Append("\x1b[?25h");
            }
        }
        Console.Write(frame.ToString());
    }
    static void Redraw(string? input)
    {
        if (Rich && columns >= 16 && Height >= 5) { DrawAnsi(input); return; }
        previousSize = default;
        Console.CursorVisible = false;
        Console.BackgroundColor = ConsoleColor.Black;
        Console.Clear();
        if (columns < 16 || Height < 5)
        {
            Console.Write(Fit("Pəncərəni böyüdün", Math.Max(0, columns - 1)));
            return;
        }
        var (first, count, top) = View();
        for (int i = 0; i < count; i++)
        {
            Console.SetCursorPosition(Console.WindowLeft, Console.WindowTop + top + i);
            foreach (var part in rows[first + i]) Paint(part.text, part.fg, part.bg);
            if (input != null && first + i == rows.Count - 1)
            {
                Paint(VisibleInput(input), White, Ink);
                Console.CursorVisible = true;
            }
        }
        if (rows.Count > count && focus < 0 && Width >= 25)
        {
            int left = Console.CursorLeft, y = Console.CursorTop;
            Console.SetCursorPosition(Console.WindowLeft + Margin, Console.WindowTop + Height - 1);
            Paint(Fit($"  PgUp/PgDn   {first + 1}-{first + count}/{rows.Count}", Width), Mist, Tile);
            if (input != null) Console.SetCursorPosition(left, y);
        }
    }
    // Düyməni gözləyərkən pəncərənin ölçüsünü də izləyirik.
    static ConsoleKeyInfo WaitKey(string? input = null)
    {
        bool dirty = true;
        while (true)
        {
            try
            {
                var size = Size();
                if (dirty || size != (columns, Height))
                {
                    Layout(size.w, size.h, input != null);
                    Redraw(input);
                    dirty = false;
                }
                if (!Console.KeyAvailable) { Thread.Sleep(40); continue; }
                var key = Console.ReadKey(true);
                if (key.Key == ConsoleKey.Escape) return key;
                if (columns < 16 || Height < 5) continue;
                if (focus < 0 && key.Key is ConsoleKey.PageUp or ConsoleKey.PageDown)
                {
                    int step = Math.Max(1, Height - 3);
                    scroll = Math.Clamp(scroll + (key.Key == ConsoleKey.PageUp ? step : -step), 0, Math.Max(0, rows.Count - Height + 1));
                    dirty = true;
                    continue;
                }
                scroll = 0;
                return key;
            }
            catch (ArgumentOutOfRangeException) when (Size() != (columns, Height)) { dirty = true; }
            catch (IOException) when (Size() != (columns, Height)) { dirty = true; }
        }
    }
    static void MenuBody(string title, string zero, string[] items, bool hero, string info, int pos)
    {
        if (Height < 17 || Width < 38) Strip(Fit(title, Width - 4), "", Mint, Tile);
        else Page(title, hero);
        if (info != "") { Strip(info, "", Gold, Ink); Line(); }
        int space = Height - rows.Count - 4;
        bool roomy = space >= items.Length * 4;
        bool gap = space >= items.Length * 2;
        for (int i = 1; i <= items.Length; i++)
        {
            if (i == pos) focus = rows.Count + (roomy ? 1 : 0);
            Option(i, items[i - 1], pos == i, roomy);
            if (gap) Line();
        }
        Strip("0  " + zero, "Esc", Mist, Ink);
        if (Width >= 50 && Height >= 22)
            Strip("Oxlarla seç   /   Rəqəmlə aç", $"{pos:00} / {items.Length:00}", Mist, Tile);
        if (Width < items[pos - 1].Length + 7 && Height >= 17)
            Line(items[pos - 1], ConsoleColor.Yellow);
    }
}
