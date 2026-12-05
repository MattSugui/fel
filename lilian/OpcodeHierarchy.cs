using System.Numerics;
using System.Runtime.CompilerServices;
using static Fonder.MurasakiUsagi.LilianBunnie.Inline;
using static Fonder.MurasakiUsagi.LilianBunnie.Machine.Instruction;
using static Fonder.MurasakiUsagi.LilianBunnie.MarthaClient;

namespace Fonder.MurasakiUsagi.LilianBunnie;

public partial class Machine
{
    /// <inheritdoc cref="Operation.PSH"/>
    /// <param name="inst">The instruction.</param>
    /// <param name="a">The source.</param>
    public OverflowFlags Psh(Instruction inst, Span<byte> a)
    {
        Push(a); return OverflowFlags.None;
    }

    /// <inheritdoc cref="Operation.ADD"/>
    /// <param name="inst">The instruction.</param>
    /// <param name="q">The destination.</param>
    /// <param name="a">The source.</param>
    public static OverflowFlags Add(Instruction inst, Span<byte> q, Span<byte> a)
    {
        Span<byte> dest = q, lhs = dest; switch (inst.LengthQ)
        {
            case TypeLength.Byte: var o = __o(lhs[0], a[0], out byte b); dest[0] = b; return o;
            case TypeLength.HalfWord: o = __o(RH(lhs), RH(a), out ushort h); WH(dest, h); return o;
            case TypeLength.Word: o = __o(RW(lhs), RW(a), out uint w); WW(dest, w); return o;
            case TypeLength.DoubleWord: o = __o(RD(lhs), RD(a), out ulong d); WD(dest, d); return o;
            case TypeLength.QuadWord: o = __o(RQ(lhs), RQ(a), out UInt128 Q); WQ(dest, Q); return o;
            case TypeLength.SHalfPrecision: WHF(dest, RHF(lhs) + RHF(a)); return OverflowFlags.Float;
            case TypeLength.PSinglePrecision: WSF(dest, RSF(lhs) + RSF(a)); return OverflowFlags.Float;
            case TypeLength.RDoublePrecision: WDF(dest, RDF(lhs) + RDF(a)); return OverflowFlags.Float;
            case TypeLength.MDecimal: WMF(dest, RMF(lhs) + RMF(a)); return OverflowFlags.Float;
            default: throw new OperandLengthError((_getlen(inst.LengthQ)).ToString());
        }
        
        static OverflowFlags __o<T>(T l, T r, out T res) where T : IBinaryInteger<T>
        {
            res = l + r; int top = Unsafe.SizeOf<T>() * 8 - 1;
            var o = OverflowFlags.None; if (res < l) o |= OverflowFlags.Carry;
            if ((((l ^ res) & (r ^ res)) >> top & T.One) != T.Zero) o |= OverflowFlags.Signed;
            return o;
        }
    }

    /// <inheritdoc cref="Operation.SUB"/>
    /// <param name="inst">The instruction.</param>
    /// <param name="q">The destination.</param>
    /// <param name="a">The source.</param>
    public static OverflowFlags Sub(Instruction inst, Span<byte> q, Span<byte> a)
    {
        Span<byte> dest = q, lhs = dest; switch (inst.LengthQ)
        {
            case TypeLength.Byte: var o = __o(lhs[0], a[0], out byte b); dest[0] = b; return o;
            case TypeLength.HalfWord: o = __o(RH(lhs), RH(a), out ushort h); WH(dest, h); return o;
            case TypeLength.Word: o = __o(RW(lhs), RW(a), out uint w); WW(dest, w); return o;
            case TypeLength.DoubleWord: o = __o(RD(lhs), RD(a), out ulong d); WD(dest, d); return o;
            case TypeLength.QuadWord: o = __o(RQ(lhs), RQ(a), out UInt128 Q); WQ(dest, Q); return o;
            case TypeLength.SHalfPrecision: WHF(dest, RHF(lhs) - RHF(a)); return OverflowFlags.Float;
            case TypeLength.PSinglePrecision: WSF(dest, RSF(lhs) - RSF(a)); return OverflowFlags.Float;
            case TypeLength.RDoublePrecision: WDF(dest, RDF(lhs) - RDF(a)); return OverflowFlags.Float;
            case TypeLength.MDecimal: WMF(dest, RMF(lhs) - RMF(a)); return OverflowFlags.Float;
            default: throw new OperandLengthError((_getlen(inst.LengthQ)).ToString());
        }

        static OverflowFlags __o<T>(T l, T r, out T res) where T : IBinaryInteger<T>
        {
            res = l - r; int top = Unsafe.SizeOf<T>() * 8 - 1;
            var o = OverflowFlags.None; if (l < r) o |= OverflowFlags.Carry;
            if ((((l ^ r) & (l ^ res)) >> top & T.One) != T.Zero) o |= OverflowFlags.Signed;
            return o;
        }
    }

    /// <inheritdoc cref="Operation.MUL"/>
    /// <param name="inst">The instruction.</param>
    /// <param name="q">The destination.</param>
    /// <param name="a">The source.</param>
    public static OverflowFlags Mul(Instruction inst, Span<byte> q, Span<byte> a)
    {
        int la = _getlen(inst.LengthA), lq = _getlen(inst.LengthQ);
        switch (inst.LengthA)
        {
            case TypeLength.SHalfPrecision: WHF(q, RHF(q) * RHF(a)); return OverflowFlags.Float;
            case TypeLength.PSinglePrecision: WSF(q, RSF(q) * RSF(a)); return OverflowFlags.Float;
            case TypeLength.RDoublePrecision: WDF(q, RDF(q) * RDF(a)); return OverflowFlags.Float;
            case TypeLength.MDecimal: WMF(q, RMF(q) * RMF(a)); return OverflowFlags.Float;
            default:
                // n bytes * n bytes always fits in 2n bytes, so a widened MUL can never overflow
                _w(q, _r(q[..la]) * _r(a[..la]), lq);
                return OverflowFlags.None;
        }
    }

    /// <inheritdoc cref="Operation.DIV"/>
    /// <param name="inst">The instruction.</param>
    /// <param name="q">The destination.</param>
    /// <param name="a">The source.</param>
    public static OverflowFlags Div(Instruction inst, Span<byte> q, Span<byte> a)
    {
        int la = _getlen(inst.LengthA), lq = _getlen(inst.LengthQ);
        switch (inst.LengthA)
        {
            case TypeLength.SHalfPrecision: WHF(q, RHF(q) / RHF(a)); return OverflowFlags.Float;
            case TypeLength.PSinglePrecision: WSF(q, RSF(q) / RSF(a)); return OverflowFlags.Float;
            case TypeLength.RDoublePrecision: WDF(q, RDF(q) / RDF(a)); return OverflowFlags.Float;
            case TypeLength.MDecimal: WMF(q, RMF(q) / RMF(a)); return OverflowFlags.Float; // throws on /0
            default:
                UInt128 n = _r(q[..la]), d = _r(a[..la]);
                if (d == UInt128.Zero) throw new DivisionByZeroError();
                UInt128 quo = n / d;
                // the quotient was narrowed, so tell the program if it didn't fit
                bool lost = lq < 16 && (quo >> (lq * 8)) != UInt128.Zero;
                _w(q, quo, lq);
                return lost ? OverflowFlags.Carry : OverflowFlags.None;
        }
    }

    /// <summary>Zero-extends 1 to 16 little-endian bytes into a UInt128.</summary>
    static UInt128 _r(ReadOnlySpan<byte> s)
    {
        Span<byte> t = stackalloc byte[16]; s.CopyTo(t); return RQ(t);
    }

    /// <summary>Writes the low <paramref name="len"/> bytes of v and zeroes the rest of d.</summary>
    static void _w(Span<byte> d, UInt128 v, int len)
    {
        Span<byte> t = stackalloc byte[16]; WQ(t, v);
        d.Clear(); t[..len].CopyTo(d);
    }
}