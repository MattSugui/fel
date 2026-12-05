using System.Buffers.Binary;
using System.Text;
using static Fonder.MurasakiUsagi.LilianBunnie.Machine.Instruction;
using static Fonder.MurasakiUsagi.LilianBunnie.MarthaClient;
using static Fonder.MurasakiUsagi.LilianBunnie.Inline;

namespace Fonder.MurasakiUsagi.LilianBunnie;

/// <summary>
/// The entire Lilian system body.
/// </summary>
public partial class Machine
{
    #region Properties
    /// <summary>
    /// The simulated memory map of this machine. For maximum larp, it has no physical divisions
    /// according to purpose, and both the stack and heap(s) are stored here. The maximum size
    /// of the memory is <see cref="int.MaxValue"/> because of the index limitations imposed by
    /// .NET, i.e., you can only use up to 2^31 - 1 or about 2.1 gigabytes of memory.
    /// </summary>
    public byte[] Memory { get; }

    /// <summary>
    /// The stack allocation for the current instance. By default, it is set around 3/4ths of the
    /// way to the top (e.g., for a 2K allocation, it would be set at location 0600 or 1536 in
    /// decimal).
    /// </summary>
    public int StackSegment { get; }

    /// <summary>
    /// The current stack pointer.
    /// </summary>
    public int StackPointer { get; set; }

    /// <summary>
    /// Where the executable code starts in memory. By default, it is set from the beginning.
    /// </summary>
    public int CodeSegment { get; }

    /// <summary>
    /// The current instruction pointer.
    /// </summary>
    public int InstructionPointer { get; set; }

    /// <summary>
    /// Where program data starts in memory. By default, it is set around 3/8ths of the way to the
    /// top (e.g., for a 2K allocation, it would be set at location 0300 or 0768 in decimal).
    /// </summary>
    public int DataSegment { get; }

    /// <summary>
    /// The accumulator.
    /// </summary>
    public byte[] Accumulator { get; set; }

    /// <summary>
    /// The X register.
    /// </summary>
    public byte[] X { get; set; }

    /// <summary>
    /// The Y register.
    /// </summary>
    public byte[] Y { get; set; }

    /// <summary>The C flag.</summary>
    /// <remarks>Signals an unsigned overflow.</remarks>
    public bool Carry { get; set; }

    /// <summary>The S flag.</summary>
    /// <remarks>
    /// Signals a signed overflow if the operand is treated as a signed number (e.g., for an sbyte,
    /// numbers greater than 127 are treated as negative; 128 is -128, 129 is -127, ..., 255 is -1).
    /// </remarks>
    public bool Sign { get; set; }

    /// <summary>The H flag.</summary>
    /// <remarks>Halts execution of the program.</remarks>
    public bool Halt { get; set; }

    /// <summary>
    /// Overflow statuses.
    /// </summary>
    [Flags] public enum OverflowFlags
    {
        /// <summary>No overflow had occurred.</summary>
        None = 0,
        /// <summary>Overflow has occurred and carry is available.</summary>
        Carry = 1,
        /// <summary>Overflow has occurred in a signed context. Carry is unavailable.</summary>
        Signed = 2,
        /// <summary>This is a float, and it can only turn into Infinity or NaN.</summary>
        Float = 4
    }
    #endregion
    #region ctor
    /// <summary>
    /// Default constructor. Summons nothing. I don't know why you'd call this.
    /// </summary>
    public Machine() { Memory = []; Accumulator = [];  X = []; Y = []; }

    /// <summary>
    /// Constructor with memory size. Automatically sets <see cref="CodeSegment"/> and
    /// <see cref="DataSegment"/>.
    /// </summary>
    /// <remarks>
    /// Non-binary sizes are rounded to the nearest power of 2 (e.g., size 6 is rounded to size 8
    /// and size 144 is rounded to size 192).
    /// </remarks>  
    /// <param name="size">The size of the memory.</param>
    /// <param name="magnitude"><paramref name="size"/> * 1024 * this number.</param>
    public Machine(int size, int magnitude = 1)
    {
        int nsz = unchecked(size.NearestPowerOfTwo() * (int)Math.Pow(1024, magnitude));
        if (nsz <= 0) nsz = Array.MaxLength; // if exceeding; snap back to biggest bird
        Memory = new byte[nsz];
        StackSegment = (DataSegment = (int)((long)nsz * 3 / 8)) + DataSegment;
        StackPointer = Memory.Length; InstructionPointer = 0;
        Accumulator = new byte[16]; X = new byte[16]; Y = new byte[16];
    }
    #endregion
    #region Machine language monitor
    /// <summary>
    /// Dumps memory as hex + ASCII, collapsing runs of identical rows.
    /// </summary>
    /// <param name="start">First address to dump.</param>
    /// <param name="length">Number of bytes to dump; -1 for everything from <paramref name="start"/> onward.</param>
    /// <param name="width">Bytes per row.</param>
    /// <returns>A complete report consisting of the memory map.</returns>
    internal string DumpMemory(int start = 0, int length = -1, int width = 16)
    {
        if (length < 0) length = Memory.Length - start;
        ReadOnlySpan<byte> mem = Memory.AsSpan(start, length);

        var sb = new StringBuilder();
        ReadOnlySpan<byte> prev = default;
        bool skipping = false;
        int runStart = 0;

        for (int off = 0; off < mem.Length; off += width)
        {
            var row = mem.Slice(off, Math.Min(width, mem.Length - off));

            // same as the previous row? swallow it
            if (off > 0 && row.SequenceEqual(prev))
            {
                if (!skipping) { skipping = true; runStart = off; }
                continue;
            }

            // a run just ended: report how much was skipped
            if (skipping)
            {
                sb.AppendLine($"  *  ({off - runStart} identical bytes skipped)");
                skipping = false;
            }

            AppendRow(sb, start + off, row, width);
            prev = row;
        }

        // run reached the end of the dump
        if (skipping)
            sb.AppendLine($"  *  ({mem.Length - runStart} identical bytes skipped)");

        sb.AppendLine($"{start + mem.Length:X8}");
        return sb.ToString();
    }

    /// <summary>
    /// Dumps the registers.
    /// </summary>
    /// <returns>The contents of the registers.</returns>
    internal string DumpRegisters()
    {
        var sb = new StringBuilder();

        AppendRow(sb, -1, Accumulator.AsSpan(), 16, null);
        AppendRow(sb, -1, X.AsSpan(), 16, true);
        AppendRow(sb, -1, Y.AsSpan(), 16, false);

        return sb.ToString();
    }

    /// <summary>
    /// Helper function for <see cref="DumpMemory(int, int, int)"/> and <see cref="DumpRegisters"/>.
    /// </summary>
    /// <param name="sb">The incumbent <see cref="StringBuilder"/>.</param>
    /// <param name="addr">The incumbent address.</param>
    /// <param name="row">The incumbent row.</param>
    /// <param name="width">The width of the row.</param>
    /// <param name="reg">The registers: <see langword="true"/> for X, <see langword="false"/> for Y and <see langword="null"/> for A.</param>
    private static void AppendRow(StringBuilder sb, int addr, ReadOnlySpan<byte> row, int width, bool? reg = false)
    {
        sb.Append($"{(addr==-1?reg==null?"Accum...":reg==true?"X reg...": "Y reg...":addr):X8}  ");

        for (int i = 0; i < width; i++)
        {
            if (i < row.Length) sb.Append($"{row[i]:X2} ");
            else sb.Append("   ");
            if (i == width / 2 - 1) sb.Append(' ');   // gap in the middle
        }

        sb.Append(" |");
        foreach (byte b in row)
            sb.Append(b is >= 0x20 and < 0x7F ? (char)b : '.');
        sb.AppendLine("|");
    }
    #endregion
    #region F-D-E loop
    /// <summary>
    /// The list of incumbent <see cref="RuntimeError"/>s.
    /// </summary>
    internal List<RuntimeError> Errors { get; } = [];

    /// <summary>
    /// A wrapper for continuous running. Automatically halts if the <see cref="InstructionPointer"/>
    /// reaches the <see cref="DataSegment"/>.
    /// </summary>
    public void Run()
    {
        while (!Halt) { TryStep(); if (InstructionPointer >= DataSegment) break; }
    }

    /// <summary>
    /// <see cref="Step"/> but with exception handling wrapped around it.
    /// </summary>
    public void TryStep() { try { Step(); } catch (RuntimeError e) { Errors.Add(e); } }

    /// <summary>
    /// Does a fetch-decode-execute step.
    /// </summary>
    public void Step()
    {
        uint raw = RW(Memory.AsSpan(InstructionPointer, 4));
        Instruction w = Decode(raw);

        int cursor = InstructionPointer + 4;
        Span<byte> q = default, a = default;
        TypeLength lq = w.Opcode == Operation.DIV && w.LengthA > w.LengthQ ? w.LengthA : w.LengthQ;
        if (w.ModeQ != Mode.Stack) q = Locate(w.ModeQ, lq, ref cursor);

        if (!_IN.Contains(w.Opcode))
        a = w.ModeA == Mode.Stack? Pop(_getlen(w.LengthA)) : Locate(w.ModeA, w.LengthA, ref cursor);

        // Q on the stack = the new top, after the pop
        if (w.ModeQ == Mode.Stack) q = Locate(Mode.Stack, lq, ref cursor);

        OverflowFlags f = 0; switch (w.Opcode)
        {
            case Operation.NOP: return;
            case Operation.PSH: f = Psh(w, q); break;
            case Operation.ADD: f = Add(w, q, a); break;
            case Operation.SUB: f = Sub(w, q, a); break;
            case Operation.MUL: f = Mul(w, q, a); break;
            case Operation.DIV: f = Div(w, q, a); break;
            case Operation.HLT: Halt = true; return;
        }
        if ((f & OverflowFlags.Carry) == OverflowFlags.Carry) Carry = true; else Carry = false;
        if ((f & OverflowFlags.Signed) == OverflowFlags.Signed) Sign = true; else Sign = false;
        InstructionPointer = cursor;
    }

    /// <summary>
    /// Grabs a location for an operand.
    /// </summary>
    /// <param name="m">The operand mode.</param>
    /// <param name="l">The length of this operand.</param>
    /// <param name="cursor">The pointer to manipulate.</param>
    /// <returns>The entire operand itself as represented in the place specified.</returns>
    /// <exception cref="InvalidOperationException"></exception>
    Span<byte> Locate(Mode m, TypeLength l, scoped ref int cursor)
    {
        int len = _getlen(l);
        switch (m)
        {
            case Mode.Accumulator: return Accumulator.AsSpan(0, len);
            case Mode.X: return X.AsSpan(0, len);
            case Mode.Y: return Y.AsSpan(0, len);
            case Mode.Stack:
                if (StackPointer + len > Memory.Length) throw new StackUnderflowError();
                return Memory.AsSpan(StackPointer, len);
            case Mode.Immediate:
                var s = Memory.AsSpan(cursor, len); cursor += len; return s;
            case Mode.Memory:
                int addr = BinaryPrimitives.ReadInt32LittleEndian(Memory.AsSpan(cursor, 4));
                if (addr < 0 || addr + len > Memory.Length)
                    throw new WowMemoryLocationError(addr.ToString("X8"));
                cursor += 4; return Memory.AsSpan(addr, len);
            default: throw new InvalidOperationException();
        }
    }
    #endregion
}