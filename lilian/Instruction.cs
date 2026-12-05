using static Fonder.MurasakiUsagi.LilianBunnie.Machine.Instruction;
using static Fonder.MurasakiUsagi.LilianBunnie.MarthaClient;

namespace Fonder.MurasakiUsagi.LilianBunnie;

public partial class Machine
{
    /*
    /// <summary>
    /// The instruction type.
    /// </summary>
    public delegate void Opcode<T,U,V>(
        TypeHierarchy.ILType<T> Result,
        TypeHierarchy.ILType<U> OperandA,
        TypeHierarchy.ILType<V> OperandB);
    */

    /// <summary>
    /// The full 32-bit instruction.
    /// </summary>
    /// <remarks>
    /// For most of this code, the three operands are the following: Q, A, and B. Q is the hidden
    /// result operand used for accumulative operations like ADDA (i.e., add to accumulator),
    /// whereas B is the explicit destination operand for operations like ADDM (i.e., add to a
    /// memory location).
    /// </remarks>
    public partial struct Instruction
    {
        /// <summary>
        /// Creates a new <see cref="Instruction"/>.
        /// </summary>
        /// <param name="opc">The actual instruction. (Bits 0 to 7)</param>
        /// <param name="f">The flags. (Bits 29, 30 and 31)</param>
        /// <param name="la">The length of the left operand. (Bits 21, 22, 23 and 24)</param>
        /// <param name="lb">The length of the right operand. (Bits 25, 26, 27 and 28)</param>
        /// <param name="lq">The length of the result. (Bits 17, 18, 19 and 20)</param>
        /// <param name="ma">The mode for the left operand. (Bits 11, 12 and 13)</param>
        /// <param name="mb">The mode for the right operand. (Bits 14, 15 and 16)</param>
        /// <param name="mq">The mode for the result. (Bits 8, 9 and 10)</param>
        public Instruction(Operation opc,
            Mode mq, Mode ma, Mode mb,
            TypeLength lq, TypeLength la, TypeLength lb,
            byte f)
        {
            _opc = opc;
            (_mq, _ma, _mb) = (mq, ma, mb);
            (_lq, _la, _lb) = (lq, la, lb);
            Flags = f;
        }


        private Operation _opc;
        private Mode _mq, _ma, _mb;
        private TypeLength _lq, _la, _lb;

        /// <summary>
        /// The actual instruction. (Bits 0 to 7)
        /// </summary>
        public readonly Operation Opcode { get => _opc; }

        /// <summary>
        /// The mode for the result. (Bits 8, 9 and 10)
        /// </summary>
        public readonly Mode ModeQ { get => _mq; }
        /// <summary>
        /// The mode for the left operand. (Bits 11, 12 and 13)
        /// </summary>
        public readonly Mode ModeA { get => _ma; }
        /// <summary>
        /// The mode for the right operand. (Bits 14, 15 and 16)
        /// </summary>
        public readonly Mode ModeB { get => _mb; }

        /// <summary>
        /// The length of the result. (Bits 17, 18, 19 and 20)
        /// </summary>
        public readonly TypeLength LengthQ { get => _lq; }
        /// <summary>
        /// The length of the left operand. (Bits 21, 22, 23 and 24)
        /// </summary>
        public readonly TypeLength LengthA { get => _la; }
        /// <summary>
        /// The length of the right operand. (Bits 25, 26, 27 and 28)
        /// </summary>
        public readonly TypeLength LengthB { get => _lb; }

        /// <summary>
        /// The flags. (Bits 29, 30 and 31)
        /// </summary>
        public byte Flags { get; }

        /// <summary>
        /// Decodes a monolithic <see cref="uint"/> into a <see cref="Instruction"/>.
        /// </summary>
        /// <param name="word">The <see cref="uint"/>.</param>
        /// <returns>A <see cref="Instruction"/> with the fields separated into bytes.</returns>
        public static Instruction Decode(uint word) => new(
            opc: (Operation)(word & 0xFF),
            mq: (Mode)((word >> 8) & 0x7),
            ma: (Mode)((word >> 11) & 0x7),
            mb: (Mode)((word >> 14) & 0x7),
            lq: (TypeLength)((word >> 17) & 0xF),
            la: (TypeLength)((word >> 21) & 0xF),
            lb: (TypeLength)((word >> 25) & 0xF),
            f: (byte)((word >> 29) & 0x7));

        /// <summary>
        /// Encodes this <see cref="Instruction"/> into a monolithic <see cref="uint"/>.
        /// </summary>
        /// <returns>A <see cref="uint"/>.</returns>
        public uint Encode() =>
          (uint)Opcode
        | ((uint)ModeQ << 8) | ((uint)ModeA << 11) | ((uint)ModeB << 14)
        | ((uint)LengthQ << 17) | ((uint)LengthA << 21) | ((uint)LengthB << 25)
        | ((uint)(Flags & 0x7) << 29);

        public static implicit operator Instruction(uint word) => Decode(word);
        public static explicit operator uint(Instruction op) => op.Encode();

        /// <summary>
        /// The exact instruction type.
        /// </summary>
        public enum Operation : byte
        {
            /// <summary><c>PSH(A|D|I|M|S|X|Y) [A]</c></summary>
            /// <remarks>
            /// Push A to the stack. This operation's mode parameter changes the source of the
            /// operand, not this instruction's destination. If the operand mode is S, it simply
            /// copies the topmost element. If the operand mode is D, it copies the address of
            /// that string.<br/>
            /// (4 to 20 bytes)
            /// </remarks>
            PSH = 0b_0_0000,

            /// <summary><c>POP(A|I|M|S|X|Y)</c></summary>
            /// <remarks>
            /// Pop from the stack into this location. If the operand mode is S, it simply
            /// deletes the topmost element.<br/>(4 bytes)
            /// </remarks>
            POP = 0b_0_0001,

            /// <summary><c>NOP</c></summary>
            /// <remarks>
            /// Do nothing.<br/>(4 bytes)
            /// </remarks>
            NOP = 0b_0_0010,

            /// <summary><c>STO(A|D|I|M|S|X|Y) A [B]</c></summary>
            /// <remarks>
            /// Store A into this location. B is required for D and M. STOS is effectively
            /// the same as PSH?.
            /// <br/>(5 to 36 bytes)
            /// </remarks>
            STO = 0b_0_0011,

            /// <summary><c>ADD(A|M|S|X|Y) A [B]</c></summary>
            /// <remarks>
            /// Q += A, or A += B. B is required if M.<br/>(5 to 36 bytes)
            /// </remarks>
            ADD = 0b_0_0100,

            /// <summary><c>SUB(A|M|S|X|Y) A [B]</c></summary>
            /// <remarks>
            /// Q -= A, or A -= B. B is required if M.<br/>(5 to 36 bytes)
            /// </remarks>
            SUB = 0b_0_0101,

            /// <summary><c>MUL(A|M|S|X|Y) A [B]</c></summary>
            /// <remarks>
            /// Q *= A, or A *= B. Always invariably has a larger destination magnitude.
            /// B is required if M.<br/>(5 to 36 bytes)
            /// </remarks>
            MUL = 0b_0_0110,

            /// <summary><c>DIV(A|M|S|X|Y) A [B]</c></summary>
            /// <remarks>
            /// Q /= A, or A /= B. Always invariably has a smaller destination magnitude.
            /// B is required if M.<br/>(5 to 36 bytes)
            /// </remarks>
            DIV = 0b_0_0111,

            /// <summary><c>HLT</c></summary>
            /// <remarks>
            /// Halts execution.<br/>(4 bytes)
            /// </remarks>
            HLT = 0b_1_1111
        }

        /// <summary>
        /// Addressing mode for an operand in this operation.
        /// </summary>
        public enum Mode : byte
        {
            /// <summary>The accumulator.</summary>
            Accumulator = 0b_000,
            /// <summary>The stack.</summary>
            Stack = 0b_001,
            /// <summary>The X register.</summary>
            X = 0b_010,
            /// <summary>The Y register.</summary>
            Y = 0b_011,
            /// <summary>A location in memory, presented right next to this instruction.</summary>
            Memory = 0b_100,
            /// <summary>The operand right next to this instruction.</summary>
            Immediate = 0b_101,
            /// <summary>A location in memory. Used for getting string pointers;
            /// functionally the same as <see cref="Memory"/>.</summary>
            Data = Memory
        }

        /// <summary>
        /// The length of an operand in this operation.
        /// </summary>
        public enum TypeLength : byte
        {
            /// <summary><see cref="byte"/>, <see cref="sbyte"/>, <see cref="bool"/> and <see cref="Kleenean"/>.</summary>
            Byte = 0b_0000,
            /// <summary><see cref="ushort"/>, <see cref="short"/> and <see cref="char"/>.</summary>
            HalfWord = 0b_0001,
            /// <summary><see cref="uint"/> and <see cref="int"/>.</summary>
            Word = 0b_0010,
            /// <summary><see cref="ulong"/> and <see cref="long"/>.</summary>
            DoubleWord = 0b_0011,
            /// <summary><see cref="UInt128"/> and <see cref="Int128"/>.</summary>
            QuadWord = 0b_0100,
            /// <summary><see cref="Half"/>.</summary>
            SHalfPrecision = 0b_0101,
            /// <summary><see cref="float"/>.</summary>
            PSinglePrecision = 0b_0110,
            /// <summary><see cref="double"/>.</summary>
            RDoublePrecision = 0b_0111,
            /// <summary><see cref="decimal"/>.</summary>
            MDecimal = 0b_1000,
        }

        /// <summary>
        /// Operand lengths associated with <see cref="TypeLength"/>.
        /// </summary>
        private static readonly int[] _lens = [1, 2, 4, 8, 16, 2, 4, 8, 16];

        /// <summary>
        /// Gets the length associated with <see cref="TypeLength"/>.
        /// </summary>
        /// <param name="l"><see cref="TypeLength"/>.</param>
        /// <returns>A member of <see cref="_lens"/> corresponding to <see cref="TypeLength"/>.</returns>
        /// <exception cref="OperandLengthError"></exception>
        internal static int _getlen(TypeLength l)
        {
            int i = (int)l; if (i >= _lens.Length) throw new OperandLengthError(i.ToString());
            return _lens[i];
        }

        /// <summary>
        /// Gets the size of the operand following this instruction.
        /// </summary>
        /// <param name="m">
        /// The mode of the instruction. The only modes that matter are <see cref="Mode.Immediate"/>
        /// and <see cref="Mode.Memory"/>.
        /// </param>
        /// <param name="l">The length of this operand.</param>
        /// <returns></returns>
        internal static int _next(Mode m, TypeLength l) => m switch
        {
            Mode.Immediate => _getlen(l),
            Mode.Memory => 4,
            _ => 0
        };

        /// <summary>
        /// Gets the total width of this instruction.
        /// </summary>
        public int Size => 4 + _next(ModeQ, LengthQ) + _next(ModeA, LengthA) + _next(ModeB, LengthB);
    }


    /// <summary>
    /// The table of instructions.
    /// </summary>
    public static partial class Instructions
    {
        /* instruction format
         * 0 1 2 3 4 5 6 7 8 9 A B C D E F 0 1 2 3 4 5 6 7 8 9 A B C D E F
         * A A A A A A A A M M M M M M M M M L L L L L L L L L L L L f f f
         * A - instruction
         * M - mode
         * L - operand length
         * f - reserved flags
         * 
         * AAAAAAAAMMMMMMMMMLLLLLLLLLLLLfff
         * AAAA AAAA MMMM MMMM MLLL LLLL LLLL Lfff
         * byte    1         2         3         4
         * 
         * byte 1: AAAA AAAA    Opcode
         *      2: MMM          ModeQ
         *      3: MMM          ModeA
         *      4: MMM          ModeB
         *      5: LLLL         LengthQ
         *      6: LLLL         LengthA
         *      7: LLLL         LengthB
         *      8: fff          Flags
         */
    }

    /// <summary>
    /// Pushes something onto the stack.
    /// </summary>
    /// <param name="bytes">The byte array itself.</param>
    public void Push(ReadOnlySpan<byte> bytes)
    {
        int sp = StackPointer - bytes.Length;
        if (sp < StackSegment) throw new StackOverflowError();
        bytes.CopyTo(Memory.AsSpan(sp, bytes.Length));
        StackPointer = sp;
    }

    /// <summary>
    /// Pops something from the stack.
    /// </summary>
    /// <param name="buf">The number of bytes to pop.</param>
    public Span<byte> Pop(int buf)
    {
        int sp = StackPointer + buf;
        if (buf < 0 || buf > Memory.Length - StackPointer) throw new InvalidBufferSizeError(buf.ToString());
        var ret = Memory.AsSpan(StackPointer, buf);
        StackPointer = sp; return ret;
    }

    /// <summary>
    /// Writes an instruction at the incumbent <see cref="InstructionPointer"/>.
    /// </summary>
    /// <param name="word">The instruction to write. If of type <see cref="uint"/>, the implicit
    /// casting operator defined in <see cref="Instructions.Instruction"/> automatically converts it into
    /// one...which then just turns it back into <see cref="uint"/>.</param>
    public void WriteInstruction(Instruction word, byte[] args)
    {
        int ip = InstructionPointer + 4 + args.Length;
        if (ip >= DataSegment) throw new CodeOverflowError();
        byte[] conv = [.. BitConverter.GetBytes((uint)word), .. args];
        conv.CopyTo(Memory.AsSpan(InstructionPointer, conv.Length));
        InstructionPointer = ip;
    }

    /// <summary>
    /// Writes an instruction at the incumbent <see cref="InstructionPointer"/>. This overload
    /// takes in a full assembly-language (or IL) instruction.
    /// </summary>
    /// <param name="inst">The instruction to write.</param>
    public void WriteInstruction(string inst)
    {
        string ln = inst.Trim(); // comments start with #
        if (ln.Length > 0 && !ln.StartsWith('#')) WriteInstruction(Parse(this, ln, out byte[] res), res);
    }
}