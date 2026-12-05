using System.Text;

namespace Fonder.MurasakiUsagi.ChristineChrissy;

/// <summary>
/// A cell in the terminal.
/// </summary>
public struct Cell
{
    /// <summary>
    /// The character on this cell.
    /// </summary>
    public char Ch { get; set; }

    /// <summary>
    /// The foreground colour of this cell.
    /// </summary>
    public byte F { get; set; }

    /// <summary>
    /// The background colour of this cell.
    /// </summary>
    public byte B { get; set; }
}

/// <summary>
/// The buffer for <see cref="Terminal"/>.
/// </summary>
public sealed class Buffer
{
    /// <summary>
    /// Instantiates a new <see cref="Buffer"/>.
    /// </summary>
    /// <param name="cols">The number of columns. The default is 80.</param>
    /// <param name="rows">The number of rows. The default is 25.</param>
    public Buffer(int cols = 80, int rows = 25)
    {
        Cols = cols; Rows = rows; Cells = new Cell[cols * rows];
        Clear();
    }

    /// <summary>How many scrolled-off lines are kept. 10,000 lines of 80 cells is about 3 MB.</summary>
    public const int MAX_HISTORY = 10000;

    /// <summary>
    /// The number of columns.
    /// </summary>
    public int Cols { get; }

    /// <summary>
    /// The number of lines or rows.
    /// </summary>
    public int Rows { get; }

    /// <summary>
    /// All of the cells in this buffer.
    /// </summary>
    public Cell[] Cells { get; }

    /// <summary>
    /// The current X position of the cursor.
    /// </summary>
    private int x;

    /// <summary>
    /// The current Y position of the cursor.
    /// </summary>
    private int y;

    /// <summary>
    /// The current X position of the cursor.
    /// </summary>
    public int X { get => x; set => x = Math.Clamp(value, 0, Cols - 1); }

    /// <summary>
    /// The current Y position of the cursor.
    /// </summary>
    public int Y { get => y; set => y = Math.Clamp(value, 0, Rows - 1); }

    /// <summary>
    /// The foreground colour.
    /// </summary>
    public ConsoleColor Foreground { get; set; } = ConsoleColor.Gray;

    /// <summary>
    /// The background colour.
    /// </summary>
    public ConsoleColor Background { get; set; } = ConsoleColor.Black;

    /// <summary>
    /// Whether the caret is visible or not.
    /// </summary>
    public bool CursorVisible { get; set; } = true;

    /// <summary>
    /// A locking mechanism to prevent synchronisation yummy.
    /// </summary>
    public object Gate { get; } = new();

    /// <summary>
    /// The number of lines the buffer has scrolled.
    /// </summary>
    public int Scrolls { get; set; }

    /// <summary>
    /// The history.
    /// </summary>
    private readonly Cell[]?[] hist = new Cell[]?[MAX_HISTORY];

    /// <summary>
    /// The index of the oldest line.
    /// </summary>
    private int histHead;

    /// <summary>
    /// Number of lines currently in the history.
    /// </summary>
    public int HistCount { get; private set; }

    /// <summary>
    /// How many lines back the screen is. 0 = showing the live screen.
    /// </summary>
    public int ViewOffset { get; private set; }

    /// <summary>
    /// The empty cell.
    /// </summary>
    /// <returns>The empty cell.</returns>
    private Cell Blank() => new() { Ch = ' ', F = (byte)Foreground, B = (byte)Background };

    /// <summary>
    /// Clears the buffer by filling it up with blank spaces.
    /// </summary>
    public void Clear()
    {
        lock (Gate)
        {
            Array.Fill(Cells, Blank());
            x = y = histHead = HistCount = ViewOffset = 0;
        }
    }

    /// <summary>
    /// Writes a string to the buffer.
    /// </summary>
    /// <param name="s">The string to write.</param>
    public void Write(string s)
    {
        lock (Gate) foreach (char c in s) _p(c);
    }

    /// <summary>
    /// The cell to display at (x, y) given the current view, reading from the history
    /// when scrolled back. Call while holding <see cref="Gate"/>.
    /// </summary>
    public Cell CellAt(int x, int y)
    {
        int line = HistCount - ViewOffset + y;      // 0..HistCount-1 = history, then the live screen
        return line < HistCount
            ? hist[(histHead + line) % MAX_HISTORY]![x]
            : Cells[(line - HistCount) * Cols + x];
    }

    /// <summary>
    /// Moves the view back in time (positive) or forward (negative), clamped to the history.
    /// </summary>
    public void ScrollView(int lines)
    {
        lock (Gate) ViewOffset = Math.Clamp(ViewOffset + lines, 0, HistCount);
    }

    /// <summary>
    /// Snaps the view back to the live screen.
    /// </summary>
    public void ScrollToBottom()
    {
        lock (Gate) ViewOffset = 0;
    }

    /// <summary>
    /// Puts a character on a cell.
    /// </summary>
    /// <param name="c">The character to write.</param>
    private void _p(char c)
    {
        switch (c)
        {
            case '\n': X = 0; _nl(); break;
            case '\r': X = 0; break;
            case '\b': if (X > 0) X--; break;
            default:
                Cells[Y * Cols + X] = new Cell { Ch = c, F = (byte)Foreground, B = (byte)Background };
                if (++X == Cols) { X = 0; _nl(); }
                break;
        }
    }

    /// <summary>
    /// Moves the caret to the next line.
    /// </summary>
    private void _nl()
    {
        if (++Y < Rows) return; Y = Rows - 1; Scrolls++; _ph();
        Array.Copy(Cells, Cols, Cells, 0, Cells.Length - Cols);          // scroll up
        Array.Fill(Cells, new Cell { Ch = ' ', F = (byte)Foreground, B = (byte)Background },
                   Cells.Length - Cols, Cols);
    }

    /// <summary>
    /// Copies the top screen row into the ring, reusing the oldest row's array once the ring is full.
    /// </summary>
    private void _ph()
    {
        Cell[] row;
        if (HistCount < MAX_HISTORY)
        {
            row = hist[(histHead + HistCount) % MAX_HISTORY] ??= new Cell[Cols];
            HistCount++;
        }
        else
        {
            row = hist[histHead]!;
            histHead = (histHead + 1) % MAX_HISTORY;      // the oldest slot becomes the newest
        }
        Array.Copy(Cells, 0, row, 0, Cols);

        // if the user is reading old output, keep their place instead of dragging them along
        if (ViewOffset > 0) ViewOffset = Math.Min(ViewOffset + 1, HistCount);
    }
}

/// <summary>
/// The internal code page representation.
/// </summary>
internal static class Cp437
{
    /// <summary>
    /// The actual code map.
    /// </summary>
    private static readonly Dictionary<char, byte> map = Build();

    /// <summary>
    /// Makes a new map.
    /// </summary>
    /// <returns>A <see cref="Dictionary{char, byte}"/> that represents the codemap.</returns>
    private static Dictionary<char, byte> Build()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var enc = Encoding.GetEncoding(437);
        var d = new Dictionary<char, byte>();
        for (int i = 255; i >= 0; i--) d[enc.GetString([(byte)i])[0]] = (byte)i;
        return d;
    }

    /// <summary>
    /// Grabs a character from the codemap.
    /// </summary>
    /// <param name="c">The character to seek.</param>
    /// <returns>The index of the byte in the codemap.</returns>
    public static int Index(char c) => map.TryGetValue(c, out var i) ? i : (byte)'?';
}
