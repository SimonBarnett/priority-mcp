using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace PriorityAgent;

/// <summary>Bind CONIN$/CONOUT$ so a tray-started exe still has an arrow chooser.</summary>
static class ConsoleHost
{
    const int STD_INPUT_HANDLE = -10;
    const int STD_OUTPUT_HANDLE = -11;
    const uint GENERIC_READ = 0x80000000;
    const uint GENERIC_WRITE = 0x40000000;
    static readonly IntPtr Invalid = new(-1);
    static bool _ready;

    public static bool HasInteractiveConsole()
    {
        if (_ready)
            return true;
        if (BothConsoleHandles())
        {
            _ready = true;
            return true;
        }
        if (BindConDevices())
        {
            _ready = true;
            return true;
        }
        AllocConsole();
        if (!BindConDevices())
            return false;
        _ready = true;
        return true;
    }

    static bool BothConsoleHandles() =>
        GetConsoleMode(GetStdHandle(STD_INPUT_HANDLE), out _)
        && GetConsoleMode(GetStdHandle(STD_OUTPUT_HANDLE), out _);

    static bool BindConDevices()
    {
        IntPtr hin = CreateFile("CONIN$", GENERIC_READ | GENERIC_WRITE, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
        IntPtr hout = CreateFile("CONOUT$", GENERIC_READ | GENERIC_WRITE, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
        if (hin == IntPtr.Zero || hout == IntPtr.Zero || hin == Invalid || hout == Invalid)
            return false;
        if (!GetConsoleMode(hin, out _))
            return false;
        SetStdHandle(STD_INPUT_HANDLE, hin);
        SetStdHandle(STD_OUTPUT_HANDLE, hout);
        try
        {
            Console.SetIn(new StreamReader(new FileStream(new SafeFileHandle(hin, false), FileAccess.Read)));
            var writer = new StreamWriter(new FileStream(new SafeFileHandle(hout, false), FileAccess.Write)) { AutoFlush = true };
            Console.SetOut(writer);
            Console.SetError(writer);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
        return true;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    static extern IntPtr GetStdHandle(int nStdHandle);

    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool SetStdHandle(int nStdHandle, IntPtr handle);

    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool GetConsoleMode(IntPtr handle, out uint mode);

    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool AllocConsole();

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern IntPtr CreateFile(string name, uint access, uint share, IntPtr security, uint disposition, uint flags, IntPtr template);
}

/// <summary>
/// FR #609: reusable console list picker (TTY arrows + highlight + Enter).
/// FR #821: Esc returns <see cref="PickDismiss.Back"/> (go back one question); first question callers quit.
/// Redirected stdin: numbered Ask / ReadLine (1-based); blank or out-of-range returns null.
/// Do not call from --mcp-catalog JSON-RPC paths (keep MCP stdout clean; S5).
/// Call sites: customer picker FR #610; project folder picker FR #611; CLI chooser remains a later FR.
/// </summary>
public interface IConsolePickIO
{
    bool IsInputRedirected { get; }
    void Write(string value);
    void WriteLine(string value);
    string? ReadLine();
    ConsoleKeyInfo ReadKey(bool intercept);
    bool TryBeginMenu(int lineCount, out int top, out int width);
    void SetCursorPosition(int left, int top);
    void WriteRow(string value, bool highlighted);
    /// <summary>FR #687: clear the console before a new interactive question (TTY only).</summary>
    void ClearScreen();
    /// <summary>Draw ESC - Back on the bottom screen row so it stays out of the question.</summary>
    void DrawScreenFooter(string text);
    /// <summary>How many choice rows fit. int.MaxValue means draw the whole list.</summary>
    int MenuBodyLimit() => int.MaxValue;
}

/// <summary>Default console adapter for live TTY / redirected stdin.</summary>
public sealed class SystemConsolePickIO : IConsolePickIO
{
    public bool IsInputRedirected => !ConsoleHost.HasInteractiveConsole();
    public void Write(string value) => Console.Write(value);
    public void WriteLine(string value) => Console.WriteLine(value);
    public string? ReadLine() => Console.ReadLine();
    public ConsoleKeyInfo ReadKey(bool intercept) => Console.ReadKey(intercept);

    public bool TryBeginMenu(int lineCount, out int top, out int width)
    {
        top = width = 0;
        // A real console uses the arrow selector. Output-redirected and "list taller than the
        // window" used to drop customer, task, and Retry/Cancel back to "Pick [1-n]".
        if (Console.IsInputRedirected ||
            (!OperatingSystem.IsWindows() &&
             string.IsNullOrEmpty(Environment.GetEnvironmentVariable("TERM"))) ||
            Environment.GetEnvironmentVariable("TERM") == "dumb")
            return false;
        try
        {
            width = Math.Max(Console.WindowWidth, 8);
            int wantH = lineCount + 2;
            if (wantH > Console.WindowHeight)
            {
                try
                {
                    int bufW = Math.Max(Console.BufferWidth, width);
                    int bufH = Math.Max(Console.BufferHeight, wantH);
                    Console.SetBufferSize(bufW, bufH);
                    int winH = Math.Min(wantH, Math.Max(1, Console.LargestWindowHeight));
                    int winW = Math.Min(Math.Max(width, Console.WindowWidth), Console.LargestWindowWidth);
                    Console.SetWindowSize(Math.Max(8, winW), Math.Max(1, winH));
                }
                catch (Exception ex) when (ex is IOException or ArgumentOutOfRangeException)
                {
                    // Keep the arrow chooser in the current window.
                }
            }
            if (lineCount >= Console.WindowHeight)
                return false;
            var position = Console.GetCursorPosition();
            Console.SetCursorPosition(position.Left, position.Top);
            // Reserve the entire block before drawing so navigation never scrolls at the bottom.
            for (int i = 0; i < lineCount; i++)
                Console.WriteLine();
            top = Console.CursorTop - lineCount;
            Console.SetCursorPosition(0, top);
            return true;
        }
        catch (Exception ex) when (ex is IOException or PlatformNotSupportedException or ArgumentOutOfRangeException)
        {
            return false;
        }
    }

    public void SetCursorPosition(int left, int top) => Console.SetCursorPosition(left, top);

    public void WriteRow(string value, bool highlighted)
    {
        if (!highlighted)
        {
            Console.Write(value);
            return;
        }
        var foreground = Console.ForegroundColor;
        var background = Console.BackgroundColor;
        try
        {
            Console.BackgroundColor = ConsoleColor.DarkCyan;
            Console.ForegroundColor = ConsoleColor.White;
            Console.Write(value);
        }
        finally
        {
            Console.ResetColor();
            if ((int)foreground >= 0)
                Console.ForegroundColor = foreground;
            if ((int)background >= 0)
                Console.BackgroundColor = background;
        }
    }

    public void ClearScreen()
    {
        // FR #687: never clear when stdin/stdout is redirected (pipes, tests, MCP).
        if (Console.IsInputRedirected || Console.IsOutputRedirected)
            return;
        try { Console.Clear(); }
        catch (Exception ex) when (ex is IOException or PlatformNotSupportedException or ArgumentOutOfRangeException)
        {
            // Headless / no buffer — leave prior output as-is.
        }
    }

    public int MenuBodyLimit()
    {
        try
        {
            int fit = Console.WindowHeight - 2;
            return fit < 1 ? int.MaxValue : fit;
        }
        catch (Exception ex) when (ex is IOException or PlatformNotSupportedException)
        {
            return int.MaxValue;
        }
    }

    public void DrawScreenFooter(string text)
    {
        if (Console.IsInputRedirected || Console.IsOutputRedirected)
            return;
        try
        {
            int width = Math.Max(1, Console.WindowWidth - 1);
            int y = Math.Max(0, Console.WindowHeight - 1);
            int left = Console.CursorLeft;
            int top = Console.CursorTop;
            string line = text.Length >= width ? text[..width] : text.PadRight(width);
            Console.SetCursorPosition(0, y);
            Console.Write(line);
            if (top < y)
                Console.SetCursorPosition(left, top);
        }
        catch (Exception ex) when (ex is IOException or PlatformNotSupportedException or ArgumentOutOfRangeException)
        {
        }
    }
}

public enum PickDismiss { None, Back }

/// <summary>Shared Escape handling for every launcher question.</summary>
public static class ConsoleQuestions
{
    public const string EscSentinel = "\u001b";
    public const string EscBackNote = "ESC - Back";

    public static bool IsBack(string? value) => value == EscSentinel;
}

public readonly record struct PickListResult(int? Index, PickDismiss Dismiss);

public static class ConsolePick
{
    /// <summary>
    /// Pick one item. Returns 0-based index, or null on back / cancel / invalid redirected input.
    /// TTY: Up/Down/Home/End moves highlight in place; Enter confirms; Esc goes back (FR #821).
    /// Without cursor positioning: prints numbered list and reads a 1-based index line.
    /// </summary>
    public static int? PickList(
        IReadOnlyList<string> items,
        string prompt,
        IConsolePickIO? io = null,
        int initialIndex = 0) =>
        PickListWithDismiss(items, prompt, io, initialIndex).Index;

    /// <summary>FR #821: Esc yields <see cref="PickDismiss.Back"/> instead of invalid cancel.</summary>
    public static PickListResult PickListWithDismiss(
        IReadOnlyList<string> items,
        string prompt,
        IConsolePickIO? io = null,
        int initialIndex = 0)
    {
        if (items is null || items.Count == 0)
            throw new ArgumentException("PickList requires at least one item.", nameof(items));

        // Live launch: highlight in this console. Tests pass a scripted console.
        if (io is null or SystemConsolePickIO)
        {
            PickListResult? live = TryPickInConsole(items, prompt, initialIndex);
            if (live is not null)
                return live.Value;
        }

        io ??= new SystemConsolePickIO();
        // FR #687: clear between questions on interactive TTY so prior answers do not scroll.
        if (!io.IsInputRedirected)
            io.ClearScreen();
        io.DrawScreenFooter(ConsoleQuestions.EscBackNote);
        int body = Math.Min(items.Count, Math.Max(1, io.MenuBodyLimit()));
        if (io.IsInputRedirected || !io.TryBeginMenu(body + 1, out int top, out int width))
            return PickRedirected(items, prompt, io);

        int index = Math.Clamp(initialIndex, 0, items.Count - 1);
        int windowStart = 0;
        if (body < items.Count)
            windowStart = Math.Clamp(index - body + 1, 0, items.Count - body);
        try
        {
            io.WriteRow(FitRow(prompt, width), false);
            if (body < items.Count)
                DrawWindow();
            else
            for (int i = 0; i < items.Count; i++)
                DrawRow(i, i == index);
            while (true)
            {
                ConsoleKeyInfo key = io.ReadKey(intercept: true);
                if (key.Key == ConsoleKey.Escape)
                    return new PickListResult(null, PickDismiss.Back);
                if (key.Key == ConsoleKey.Enter)
                    return new PickListResult(index, PickDismiss.None);
                int next = key.Key switch
                {
                    ConsoleKey.UpArrow => (index - 1 + items.Count) % items.Count,
                    ConsoleKey.DownArrow => (index + 1) % items.Count,
                    ConsoleKey.Home => 0,
                    ConsoleKey.End => items.Count - 1,
                    _ => index,
                };
                if (next != index)
                {
                    if (body < items.Count)
                    {
                        index = next;
                        int nextStart = windowStart;
                        if (index < windowStart)
                            nextStart = index;
                        else if (index >= windowStart + body)
                            nextStart = index - body + 1;
                        windowStart = nextStart;
                        DrawWindow();
                    }
                    else
                    {
                        DrawRow(index, false);
                        DrawRow(next, true);
                        index = next;
                    }
                }
            }
        }
        finally
        {
            io.SetCursorPosition(0, top + body + 1);
        }

        void DrawWindow()
        {
            for (int slot = 0; slot < body; slot++)
            {
                int row = windowStart + slot;
                io.SetCursorPosition(0, top + slot + 1);
                io.WriteRow(FitRow(FormatRow(row, items[row], row == index), width), row == index);
            }
        }

        void DrawRow(int row, bool highlighted)
        {
            io.SetCursorPosition(0, top + row + 1);
            io.WriteRow(FitRow(FormatRow(row, items[row], highlighted), width), highlighted);
        }
    }

    /// <summary>Up/Down moves the highlight. Enter selects. Esc goes back. Null if this is not a console.</summary>
    static PickListResult? TryPickInConsole(IReadOnlyList<string> items, string prompt, int initialIndex)
    {
        try
        {
            _ = Console.WindowWidth;
            int index = Math.Clamp(initialIndex, 0, items.Count - 1);
            bool cursor = Console.CursorVisible;
            try
            {
                Console.CursorVisible = false;
                while (true)
                {
                    Console.Clear();
                    Console.WriteLine(prompt);
                    for (int i = 0; i < items.Count; i++)
                    {
                        bool on = i == index;
                        var fg = Console.ForegroundColor;
                        var bg = Console.BackgroundColor;
                        if (on)
                        {
                            Console.BackgroundColor = ConsoleColor.DarkCyan;
                            Console.ForegroundColor = ConsoleColor.White;
                        }
                        Console.WriteLine((on ? "> " : "  ") + $"{i + 1,2}. {items[i]}");
                        Console.ForegroundColor = fg;
                        Console.BackgroundColor = bg;
                    }
                    Console.WriteLine();
                    Console.WriteLine(ConsoleQuestions.EscBackNote);
                    ConsoleKeyInfo key = Console.ReadKey(intercept: true);
                    if (key.Key == ConsoleKey.Escape)
                        return new PickListResult(null, PickDismiss.Back);
                    if (key.Key == ConsoleKey.Enter)
                        return new PickListResult(index, PickDismiss.None);
                    index = key.Key switch
                    {
                        ConsoleKey.UpArrow => (index - 1 + items.Count) % items.Count,
                        ConsoleKey.DownArrow => (index + 1) % items.Count,
                        ConsoleKey.Home => 0,
                        ConsoleKey.End => items.Count - 1,
                        _ => index,
                    };
                }
            }
            finally
            {
                Console.CursorVisible = cursor;
                Console.ResetColor();
            }
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or PlatformNotSupportedException)
        {
            return null;
        }
    }

    static PickListResult PickRedirected(IReadOnlyList<string> items, string prompt, IConsolePickIO io)
    {
        io.WriteLine(prompt);
        for (int i = 0; i < items.Count; i++)
            io.WriteLine($"  {i + 1,2}. {items[i]}");
        io.Write($"Pick [1-{items.Count}]: ");
        string raw = (io.ReadLine() ?? "").Trim();
        if (ConsoleQuestions.IsBack(raw))
            return new PickListResult(null, PickDismiss.Back);
        if (raw.Length == 0)
            return new PickListResult(null, PickDismiss.None);
        if (!int.TryParse(raw, out int oneBased))
            return new PickListResult(null, PickDismiss.None);
        if (oneBased < 1 || oneBased > items.Count)
            return new PickListResult(null, PickDismiss.None);
        return new PickListResult(oneBased - 1, PickDismiss.None);
    }

    static string FitRow(string value, int width)
    {
        var row = new StringBuilder();
        int columns = 0;
        foreach (var rune in value.EnumerateRunes())
        {
            // Conservatively budget two cells for non-ASCII and leave the last column unused.
            int cells = rune.IsAscii || Rune.IsControl(rune) ? 1 : 2;
            if (columns + cells >= width)
                break;
            row.Append(Rune.IsControl(rune) ? " " : rune.ToString());
            columns += cells;
        }
        return row.ToString();
    }

    internal static string FormatRow(int zeroBased, string label, bool highlighted) =>
        highlighted ? $"> {zeroBased + 1,2}. {label}" : $"  {zeroBased + 1,2}. {label}";
}
