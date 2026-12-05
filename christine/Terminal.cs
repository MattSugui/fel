using System.Collections.Concurrent;
using System.Text;

namespace Fonder.MurasakiUsagi.ChristineChrissy;

/// <summary>
/// Provides the backend to the terminal window things.
/// </summary>
public static class Terminal
{
    /// <summary>
    /// The buffer to the terminal.
    /// </summary>
    public static readonly Buffer Buf = new();

    /// <summary>
    /// All the lines taken from user input.
    /// </summary>
    private static readonly BlockingCollection<string> lines = [];

    /// <summary>
    /// The internal <see cref="StringBuilder"/> behind most of the text editing work.
    /// </summary>
    private static readonly StringBuilder edit = new();

    /// <summary>
    /// The incumbent history of all inputted lines.
    /// </summary>
    private static readonly List<string> history = new();

    /// <summary>
    /// Whether the console is awaiting user input.
    /// </summary>
    private static bool reading;

    /// <summary>
    /// The position of the caret within the input.
    /// </summary>
    private static int pos;

    /// <summary>
    /// The index on <see cref="history"/>.
    /// </summary>
    private static int histIdx;

    /// <summary>
    /// The starting X position of the caret.
    /// </summary>
    private static int startX;

    /// <summary>
    /// The starting Y position of the caret.
    /// </summary>
    private static int startY;

    /// <summary>
    /// The total deviation of <see cref="startY"/> whenever the buffer scrolls.
    /// </summary>
    private static int seenScrolls;

    /// <summary>
    /// The incumbent length of all characters on screen.
    /// </summary>
    private static int drawnLen;     // how much of the line is currently on screen

    /// <summary>
    /// The foreground colour the input line is drawn in, captured when reading starts.
    /// </summary>
    private static ConsoleColor inF = ConsoleColor.Gray;

    /// <summary>
    /// The background colour the input line is drawn in, captured when reading starts.
    /// </summary>
    private static ConsoleColor inB = ConsoleColor.Black;

    /// <summary>
    /// The foreground colour of the current cell in the terminal.
    /// </summary>
    public static ConsoleColor ForegroundColor { get => Buf.Foreground; set => Buf.Foreground = value; }

    /// <summary>
    /// The background colour of the current cell in the terminal.
    /// </summary>
    public static ConsoleColor BackgroundColor { get => Buf.Background; set => Buf.Background = value; }

    /// <summary>
    /// The X position of the cursor.
    /// </summary>
    public static int CursorLeft { get => Buf.X; set => Buf.X = value; }

    /// <summary>
    /// The Y position of the cursor.
    /// </summary>
    public static int CursorTop { get => Buf.Y; set => Buf.Y = value; }

    /// <summary>
    /// Whether the caret is visible or not.
    /// </summary>
    public static bool CursorVisible { get => Buf.CursorVisible; set => Buf.CursorVisible = value; }

    /// <summary>
    /// Whether the console is awaiting user input.
    /// </summary>
    internal static bool Reading { get { lock (Buf.Gate) return reading; } }

    /// <summary>
    /// Writes a string to the terminal.
    /// </summary>
    /// <param name="s">The string to write.</param>
    public static void Write(string s) => Buf.Write(s);

    /// <summary>
    /// Writes a string to the terminal plus a line terminator.
    /// </summary>
    /// <param name="s">The string to write.</param>
    public static void WriteLine(string s = "") => Buf.Write(s + "\n");

    /// <summary>
    /// Clears the screen.
    /// </summary>
    public static void Clear() => Buf.Clear();

    /// <summary>
    /// Scrolls the screen forwrard or backward.
    /// </summary>
    /// <param name="lines">The number of lines to scroll.</param>
    public static void Scroll(int lines) => Buf.ScrollView(lines);

    /// <summary>
    /// Writes text above the line being edited, then restores the prompt and input below it.
    /// </summary>
    public static void WriteAbove(string s)
    {
        lock (Buf.Gate)
        {
            if (!reading) { Buf.Write(s); return; }

            _s();
            // capture the prompt cells (character AND colours) that sit before the editable area
            var prompt = new Cell[startX];
            for (int i = 0; i < startX; i++) prompt[i] = Buf.Cells[startY * Buf.Cols + i];

            // blank out the prompt + whatever has been typed on that row
            int blank = Math.Min(startX + drawnLen, Buf.Cols - 1);
            Buf.X = 0; Buf.Y = startY;
            Buf.Write(new string(' ', blank));
            Buf.X = 0; Buf.Y = startY;

            // the message, in the caller's colours
            Buf.Write(s);
            if (!s.EndsWith('\n')) Buf.Write("\n");

            // everything below is the input line, so switch to ITS colours
            var msgFg = Buf.Foreground; var msgBg = Buf.Background;

            foreach (Cell c in prompt)
            {
                Buf.Foreground = (ConsoleColor)c.F;
                Buf.Background = (ConsoleColor)c.B;
                Buf.Write(c.Ch.ToString());
            }
            startX = Buf.X; startY = Buf.Y; seenScrolls = Buf.Scrolls;
            drawnLen = 0;

            Buf.Foreground = inF; Buf.Background = inB;
            _rd();

            // hand the caller's colours back so Say's own restore logic still works
            Buf.Foreground = msgFg; Buf.Background = msgBg;
        }
    }

    /// <summary>
    /// Reads a line from the user input.
    /// </summary>
    /// <returns>A string representing user input.</returns>
    public static string? ReadLine()
    {
        lock (Buf.Gate)
        {
            startX = Buf.X; startY = Buf.Y; seenScrolls = Buf.Scrolls;
            edit.Clear(); pos = 0; drawnLen = 0; histIdx = history.Count;
            inF = Buf.Foreground; inB = Buf.Background;
            reading = true;
        }
        try { return lines.Take(); }                       // not holding the lock while we wait
        catch (InvalidOperationException) { return null; } // Close() was called
    }

    /// <summary>
    /// Activates whenever text comes into the input.
    /// </summary>
    /// <param name="s">The text to render.</param>
    internal static void OnText(string s)
    {
        lock (Buf.Gate)
        {
            if (!reading) return;
            Buf.ScrollToBottom();
            foreach (char c in s)
            {
                if (c == '\n') { _si(); return; }       // rest of a multi-line paste is dropped
                if (char.IsControl(c)) continue;
                edit.Insert(pos++, c);
            }
            _rd();
        }
    }

    /// <summary>
    /// Activates whenever a keybind is invoked.
    /// </summary>
    /// <param name="key">A keybind.</param>
    internal static void OnKey(TerminalKey key)
    {
        lock (Buf.Gate)
        {
            if (key == TerminalKey.PageUp) { Buf.ScrollView(Buf.Rows - 1); return; }
            if (key == TerminalKey.PageDown) { Buf.ScrollView(-(Buf.Rows - 1)); return; }

            if (!reading) return;
            switch (key)
            {
                case TerminalKey.Enter: _si(); return;
                case TerminalKey.Backspace: if (pos > 0) edit.Remove(--pos, 1); break;
                case TerminalKey.Delete: if (pos < edit.Length) edit.Remove(pos, 1); break;
                case TerminalKey.Left: if (pos > 0) pos--; break;
                case TerminalKey.Right: if (pos < edit.Length) pos++; break;
                case TerminalKey.Home: pos = 0; break;
                case TerminalKey.End: pos = edit.Length; break;
                case TerminalKey.Up: if (histIdx > 0) _r(--histIdx); break;
                case TerminalKey.Down: if (histIdx < history.Count) _r(++histIdx); break;
            }
            _rd();
        }
    }

    /// <summary>
    /// Activates upon window closure.
    /// </summary>
    internal static void Close()
    {
        lock (Buf.Gate) reading = false;
        lines.CompleteAdding();
    }

    /// <summary>
    /// Summons a line from <see cref="history"/>.
    /// </summary>
    /// <param name="i">The index.</param>
    private static void _r(int i)
    {
        edit.Clear().Append(i < history.Count ? history[i] : "");
        pos = edit.Length;
    }

    /// <summary>
    /// Synchronises the caret with the screen scrolling.
    /// </summary>
    private static void _s()
    {
        startY = Math.Max(0, startY - (Buf.Scrolls - seenScrolls));
        seenScrolls = Buf.Scrolls;
    }

    /// <summary>
    /// Redraws the screen.
    /// </summary>
    private static void _rd()
    {
        _s(); Buf.X = startX; Buf.Y = startY;
        int pad = Math.Max(drawnLen - edit.Length, 0) + 1;   // blank out anything left over
        Buf.Write(edit.ToString() + new string(' ', pad));
        drawnLen = edit.Length; _s(); _pc(pos);
    }

    /// <summary>
    /// Puts the caret at the specified column.
    /// </summary>
    /// <param name="index">The column.</param>
    private static void _pc(int index)
    {
        int i = startX + index; Buf.X = i % Buf.Cols;
        Buf.Y = Math.Min(startY + i / Buf.Cols, Buf.Rows - 1);
    }

    /// <summary>
    /// Activates whenever the enter key is pressed, heralding submission of input.
    /// </summary>
    private static void _si()
    {
        string line = edit.ToString();
        if (line.Length > 0 && (history.Count == 0 || history[^1] != line)) history.Add(line);
        // jump to the end of the input before the newline
        _s(); _pc(edit.Length); Buf.Write("\n"); reading = false; lines.Add(line);
    }
}

/// <summary>
/// All the special terminal keybinds.
/// </summary>
public enum TerminalKey
{
    Enter,
    Backspace,
    Delete,
    Left, 
    Right,
    Home,
    End,
    Up,
    Down,
    PageUp,
    PageDown
}

/// <summary>
/// A shorthand for RGB colours.
/// </summary>
/// <param name="R">Red</param>
/// <param name="G">Green</param>
/// <param name="B">Blue</param>
internal readonly record struct RgbColor(byte R, byte G, byte B);

/// <summary>
/// The 16 console colours as VGA RGB values, indexed by ConsoleColor.
/// </summary>
internal static class Palette
{
    /// <summary>
    /// All the RGB colours.
    /// </summary>
    public static readonly RgbColor[] Rgb =
    {
        new(0,   0,   0),     // 0  Black
        new(0,   0,   170),   // 1  DarkBlue
        new(0,   170, 0),     // 2  DarkGreen
        new(0,   170, 170),   // 3  DarkCyan
        new(170, 0,   0),     // 4  DarkRed
        new(170, 0,   170),   // 5  DarkMagenta
        new(170, 85,  0),     // 6  DarkYellow (VGA brown)
        new(170, 170, 170),   // 7  Gray
        new(85,  85,  85),    // 8  DarkGray
        new(85,  85,  255),   // 9  Blue
        new(85,  255, 85),    // 10 Green
        new(85,  255, 255),   // 11 Cyan
        new(255, 85,  85),    // 12 Red
        new(255, 85,  255),   // 13 Magenta
        new(255, 255, 85),    // 14 Yellow
        new(255, 255, 255),   // 15 White
    };
}