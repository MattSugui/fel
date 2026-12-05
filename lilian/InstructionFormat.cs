using System.Diagnostics;
using System.Globalization;
using System.Linq.Expressions;
using System.Numerics;
using static Fonder.MurasakiUsagi.LilianBunnie.MarthaClient;

namespace Fonder.MurasakiUsagi.LilianBunnie;

public partial class Machine
{
    public partial struct Instruction
    {
        /// <summary>
        /// The "empty" <see cref="Instruction"/>, which is just a no-op (but not exactly 0).
        /// </summary>
        public static readonly Instruction Empty = new(Operation.NOP, 0, 0, 0, 0, 0, 0, 0);

        /// <summary>
        /// You all have heard of <see cref="object.ToString"/>, now get ready for
        /// string.ToObject()!!!!
        /// </summary>
        /// <param name="opc">The original opcode.</param>
        public static explicit operator Instruction(string opc) => Parse(null!, opc, out _);

        /// <summary>
        /// lol
        /// </summary>
        /// <param name="orig"></param>
        public static implicit operator string(Instruction orig) => orig.ToString()!;

        /// <summary>
        /// Returns the mnemonic form of this Instruction.
        /// </summary>
        /// <returns>A mnemonic code in the form of <c>XXXNL</c>.</returns>
        public override string ToString()
        {
            string me = null!; Mode? mqi = _mq; TypeLength? lqi = _lq;
            _ = _mnem(ref me, ref _opc, ref mqi, ref lqi, false);

            return me;
        }

        /// <summary>
        /// Helper function to turn a line of assembly-language code into an <see cref="Instruction"/>.
        /// </summary>
        /// <param name="input"></param>
        /// <param name="result"></param>
        /// <param name="me">The current <see cref="Machine"/> singleton.</param>
        /// <returns></returns>
        /// <exception cref="InvalidMnemonicError"></exception>
        /// <exception cref="InvalidMnemonicModeError"></exception>
        /// <exception cref="GenericError"></exception>
        /// <exception cref="InvalidIntegerSyntaxError"></exception>
        internal static Instruction Parse(Machine me, string input, out byte[] result)
        {
            /* IL format: XXXNL [val1 [val2]] (no commas lol)
             *
             * ========== inference of modes (N): ==========
             * S <- no arg (e.g., just "ADDA" will infer adding from stack into acc.
             * I <- just the arg (e.g., "ADDA DEAD" infers adding 0xDEAD to acc.
             * M <- arg surrounded by [] (e.g., "ADDA [DEAD]" infers adding to acc. the contents of location 0xDEAD)
             * D <- arg preceded by @ (e.g., "ADDA @string" infers adding to acc. the pointer of @string)
             * A <- # (e.g., "ADDA #" infers adding to acc. the acc.)
             * X <- X; Y <- Y (e.g., "ADDA X" infers adding to acc. "X")
             *
             * ========== type lengths (L): ==========
             * _ = void (0) <- the longest of the two operands, or the length of the operand; defaults to word
             * B = byte (1)
             * H = short (2)
             * W = int (4)
             * D = long (8)
             * Q = int128 (16)
             */ 

            // worried about immediate strings? fuck you, tf is an immediate string

            string[] args = input.Split(' ');
            string mnem = args[0],
                a = args.Length >= 2 ? args[1] : null!,
                b = args.Length == 3 ? args[2] : null!;


            Operation op = default; Mode? mq = null, ma = __chk(a), mb = __chk(b);
            TypeLength? lq = null, la = null, lb = null;

            if (mnem.Length < 3 || mnem.Length > 5) throw new InvalidMnemonicError(mnem);

            switch (_mnem(ref mnem, ref op, ref mq, ref lq, true)) // mmm, side effects
            {
                case 1: throw new InvalidMnemonicError(mnem);
                case 2: throw new InvalidMnemonicModeError(mnem);
                case 3: throw new InvalidMnemonicLengthError(mnem);
                case 0: if (!lq.HasValue) lq = TypeLength.Word; break;
                default: throw new GenericError();
            }

            result = [];
            if (!string.IsNullOrEmpty(a))
            {
                bool ismem = __mem(a, out string mam);
                la = _trymake(me, ismem?mam:a, out byte[] ab, ismem);
                if (!la.HasValue) throw new InvalidIntegerSyntaxError(args[1]);
                result = [.. result, .. ab];
            }
            if (!string.IsNullOrEmpty(b))
            {
                bool ismem = __mem(b, out string mbm);
                lb = _trymake(me, ismem?mbm:b, out byte[] bb, ismem);
                if (!lb.HasValue) throw new InvalidIntegerSyntaxError(args[2]);
                result = [.. result, .. bb];
            }

            TypeLength baseLen = lq ?? (TypeLength)byte.Max((byte)(la ?? 0), (byte)(lb ?? 0));
            la ??= baseLen; lb ??= baseLen; lq = baseLen;

            if (_WIDEN.Contains(op) && (byte)lq <= (byte)TypeLength.QuadWord)
                lq = (byte)lq < (byte)TypeLength.QuadWord
                    ? (TypeLength)((byte)lq + 1)
                    : throw new PotentialIntegerOverflowError();
            else if (_NARROW.Contains(op) && (byte)lq <= (byte)TypeLength.QuadWord)
                lq = (byte)lq > 0 ? (TypeLength)((byte)lq - 1) : TypeLength.Byte; // no error here; result just becomes 0 lol

            return new(op, mq??0, ma??0, mb??0, (TypeLength)lq, la??0, lb??0, 0);

            static Mode __chk(string input)
            {
                if (string.IsNullOrEmpty(input)) return Mode.Stack; // stack!

                if (input.Equals("#")) return Mode.Accumulator; // accumulator!
                if (input.Equals("X")) return Mode.X; // X!
                if (input.Equals("Y")) return Mode.Y; // Y!

                if (input.StartsWith('[') && input.EndsWith(']')) return Mode.Memory; // memory location!
                return Mode.Immediate; // immediate value!
            }

            static bool __mem(string input, out string inner)
            {
                bool yes = input.StartsWith('[') && input.EndsWith(']');
                inner = input;
                if (yes)
                {
                    inner = input[1..^1];
                    return true;
                }
                return false;
            }
        }

        /// <summary>
        /// The operations that would require the result to be much wider.
        /// </summary>
        internal static readonly Operation[] _WIDEN = [Operation.MUL];

        /// <summary>
        /// The operations that would require the result to be much narrower.
        /// </summary>
        internal static readonly Operation[] _NARROW = [Operation.DIV];

        /// <summary>
        /// The operations that do not require a mode parameter (e.g., the S in <c>ADDSM</c>).
        /// As for the type parameter, it is automatically assumed to be of type <see cref="uint"/>.
        /// </summary>
        internal static readonly Operation[] _UNTYPED = [Operation.NOP, Operation.HLT];

        /// <summary>
        /// The operations that use the mode parameter to indicate the addressing mode of the
        /// operand next to it instead of the destination.
        /// </summary>`
        internal static readonly Operation[] _IN = [Operation.PSH];

        /// <summary>
        /// Bidirectional helper function to retrieve a mnemonic.
        /// </summary>
        /// <remarks>
        /// By design, members of <see cref="Operation"/> and <see cref="Mode"/> have names that
        /// are already in the correct form for ease of checking. That means most of the onus is
        /// on the <see cref="string"/> -> <see cref="Operation"/> + <see cref="Mode"/> pipeline,
        /// because the opposite is literally just ToString(). Additionally, so that this method
        /// doesn't get swamped, all validation efforts are done elsewhere; this function is to
        /// just validate mnemonic syntax and nothing else.
        /// </remarks>
        /// <param name="name">The mnemonic itself.</param>
        /// <param name="op">The operation corresponding to the mnemonic.</param>
        /// <param name="resmode">The result's mode corresponding to the mnemonic.</param>
        /// <param name="len">The result's length corresponding to the mnemonic.</param>
        /// <param name="dir">
        /// If <see langword="true"/>, <paramref name="name"/> is the input.
        /// If <see langword="false"/>, <paramref name="op"/> is the input.
        /// </param>
        /// <returns>0 if the lookup is successful; otherwise, 1 for invalid mnemonic, 2 for invalid
        /// mode, 3 for invalid type length and 4 for all of the above.</returns>
        private static int _mnem(ref string name, ref Operation op, ref Mode? resmode, ref TypeLength? len, bool dir)
        {
            Type me = typeof(Operation), you = typeof(Mode), them = typeof(TypeLength);
            if (dir)
            {
                // name is in, operation is out
                if (name is null) return 4;

                string x = name.ToUpper(), a = x[0..3],
                    b = x.Length == 4? x[3].ToString():null!,
                    c = x.Length == 5? x[4].ToString():null!;
                if (Enum.TryParse(me, a, true, out object? wumpy))
                {
                    op = (Operation)wumpy;

                    if (string.IsNullOrEmpty(b))
                    {
                        if (!_UNTYPED.Contains(op)) throw new CannotBeUntypedOpcodeError(op.ToString());
                        resmode = null; return 0;
                    }

                    Mode? m = Enum.GetValues<Mode>().Cast<Mode?>()
                        .FirstOrDefault(x => x.HasValue && char.ToUpperInvariant(x.ToString()![0]) == char.ToUpperInvariant(b[0]));

                    if (m.HasValue)
                    {
                        resmode = m.Value;

                        if (string.IsNullOrEmpty(c)) { len = null; return 0; }

                        switch (c[0])
                        {
                            case 'B': len = TypeLength.Byte; break;
                            case 'H': len = TypeLength.HalfWord; break;
                            case 'W': len = TypeLength.Word; break;
                            case 'D': len = TypeLength.DoubleWord; break;
                            case 'Q': len = TypeLength.QuadWord; break;
                            case 'S': len = TypeLength.SHalfPrecision; break;
                            case 'P': len = TypeLength.PSinglePrecision; break;
                            case 'R': len = TypeLength.RDoublePrecision; break;
                            case 'M': len = TypeLength.MDecimal; break;
                            default: return 3;
                        }
                        return 0;
                    }
                    else return 2;
                }
                else return 1;
            }
            else
            {
                name = (Enum.GetName(me, op) +
                    Enum.GetName(you, resmode.Value)?[0] ?? "" +
                    Enum.GetName(them, len.Value)?[0] ?? "").ToUpper(); return 0;
            }
        }

#if DEBUG
        /// <summary>
        /// Intentionally passes an incorrect octal number to test its exception throwing.
        /// </summary>
        internal static void DEBUG__testverif() => _trymake(null!, "0o8", out _, false);
#endif

        /// <summary>
        /// Helper function for validating a number literal against a net.
        /// </summary>
        /// <param name="me">The current <see cref="Machine"/> singleton.</param>
        /// <param name="input">The string input.</param>
        /// <param name="output">The byte array output.</param>
        /// <param name="ismem">Simplify the checking into just the <see cref="uint"/> if this
        /// is supposed to be a memory space.</param>
        /// <returns>The length of the operand if successful; otherwise, -1.</returns>
        /// <exception cref="InvalidIntSuffixSyntaxError"></exception>
        private static TypeLength? _trymake(Machine me, string input, out byte[] output, bool ismem = false)
        {
            /* Integer prefixes
             * 0x = Hex
             * 0d = Decimal (but you can also just directly write the number)
             * 0o = Octal (fuck that 0-only prefix convention lol)
             * 0b = Binary
             * 
             * Integer suffixes (capital means unsigned)
             * _B _b = 8 bits
             * _H _h = 16 bits
             * _W _w = 32 bits
             * _D _d = 64 bits
             * _Q _q = 128 bits
             */

            NumberStyles style = 0;
            if (input[0] == '0' && char.IsLetter(input[1]))
            {
                style = input[1] switch
                {
                    'X' or 'x' => NumberStyles.HexNumber,
                    'D' or 'd' or 'O' or 'o' => NumberStyles.Integer,
                    'B' or 'b' => NumberStyles.BinaryNumber,
                    _ => throw new InvalidIntPrefixSyntaxError(input[0] + input[1].ToString()),
                };

                if ((input[1] == 'O' || input[1] == 'o') && input.ToCharArray().Any(x=>x=='8'||x=='9'))
                    throw new OctalSyntaxError(input[2..]);
            }

            if (ismem)
            {
                if (__bruh<uint>(input, out output))
                    if (me is null || BitConverter.ToUInt32(output.AsSpan()) < me.Memory.Length)
                        return TypeLength.Word;
                    else throw new WowMemoryLocationError(input);
                else throw new InvalidMemoryLocationError(input);
            }

            string[] prosp =
                input.Contains('_')? input[^2] == '_' ?
                input.Split('_') : throw new InvalidIntSuffixSyntaxError("(nothing)") : [input];
            bool spec = prosp.Length > 1;
            if (spec)
            {
                switch (prosp[1][0])
                {
                    case 'B': if (__bruh<byte>(input, out output)) return TypeLength.Byte; return null;
                    case 'b': if (__bruh<sbyte>(input, out output)) return TypeLength.Byte; return null;
                    case 'H': if (__bruh<ushort>(input, out output)) return TypeLength.HalfWord; return null;
                    case 'h': if (__bruh<short>(input, out output)) return TypeLength.HalfWord; return null;
                    case 'W': if (__bruh<uint>(input, out output)) return TypeLength.Word; return null;
                    case 'w': if (__bruh<int>(input, out output)) return TypeLength.Word; return null;
                    case 'D': if (__bruh<ulong>(input, out output)) return TypeLength.DoubleWord; return null;
                    case 'd': if (__bruh<long>(input, out output)) return TypeLength.DoubleWord; return null;
                    case 'Q': if (__bruh<UInt128>(input, out output)) return TypeLength.QuadWord; return null;
                    case 'q': if (__bruh<Int128>(input, out output)) return TypeLength.QuadWord; return null;
                    default: throw new InvalidIntSuffixSyntaxError(prosp[1]);
                }
            }
            else
            {
                if (__bruh<int>(input, out output)) return TypeLength.Word;
                if (__bruh<uint>(input, out output)) return TypeLength.Word;
                if (__bruh<long>(input, out output)) return TypeLength.DoubleWord;
                if (__bruh<ulong>(input, out output)) return TypeLength.DoubleWord;
                if (__bruh<Int128>(input, out output)) return TypeLength.QuadWord;
                if (__bruh<UInt128>(input, out output)) return TypeLength.QuadWord;
                return null;
            }

            bool __bruh<T>(string input, out byte[] ting)
                where T: struct, IParsable<T>, IBinaryInteger<T>
            { 
                bool yes = T.TryParse(input, style, null, out T tingy);
                ting = new byte[tingy.GetByteCount()]; tingy.WriteLittleEndian(ting);
                return yes;
            }
        }
    }
}