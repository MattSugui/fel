using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using static System.Buffers.Binary.BinaryPrimitives;

namespace Fonder.MurasakiUsagi.LilianBunnie;

/// <summary>
/// Aliases for the multiple <see cref="BinaryPrimitives"/> methods that have outrageously
/// long names.
/// </summary>
internal static class Inline
{
    /// <inheritdoc cref="ReadUInt16LittleEndian(ReadOnlySpan{byte})"/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public static ushort RH(ReadOnlySpan<byte> s) => ReadUInt16LittleEndian(s);
    /// <inheritdoc cref="ReadUInt32LittleEndian(ReadOnlySpan{byte})"/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public static uint RW(ReadOnlySpan<byte> s) => ReadUInt32LittleEndian(s);
    /// <inheritdoc cref="ReadUInt64LittleEndian(ReadOnlySpan{byte})"/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public static ulong RD(ReadOnlySpan<byte> s) => ReadUInt64LittleEndian(s);
    /// <inheritdoc cref="ReadUInt128LittleEndian(ReadOnlySpan{byte})"/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public static UInt128 RQ(ReadOnlySpan<byte> s) => ReadUInt128LittleEndian(s);
    /// <inheritdoc cref="ReadHalfLittleEndian(ReadOnlySpan{byte})"/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public static Half RHF(ReadOnlySpan<byte> s) => ReadHalfLittleEndian(s);
    /// <inheritdoc cref="ReadSingleLittleEndian(ReadOnlySpan{byte})"/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float RSF(ReadOnlySpan<byte> s) => ReadSingleLittleEndian(s);
    /// <inheritdoc cref="ReadDoubleLittleEndian(ReadOnlySpan{byte})"/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public static double RDF(ReadOnlySpan<byte> s) => ReadDoubleLittleEndian(s);

    /// <inheritdoc cref="WriteUInt16LittleEndian(Span{byte}, ushort)"/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public static void WH(Span<byte> d, ushort v) => WriteUInt16LittleEndian(d, v);
    /// <inheritdoc cref="WriteUInt32LittleEndian(Span{byte}, uint)"/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public static void WW(Span<byte> d, uint v) => WriteUInt32LittleEndian(d, v);
    /// <inheritdoc cref="WriteUInt64LittleEndian(Span{byte}, ulong)"/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public static void WD(Span<byte> d, ulong v) => WriteUInt64LittleEndian(d, v);
    /// <inheritdoc cref="WriteUInt128LittleEndian(Span{byte}, UInt128)"/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public static void WQ(Span<byte> d, UInt128 v) => WriteUInt128LittleEndian(d, v);
    /// <inheritdoc cref="WriteHalfLittleEndian(Span{byte}, Half)"/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public static void WHF(Span<byte> d, Half v) => WriteHalfLittleEndian(d, v);
    /// <inheritdoc cref="WriteSingleLittleEndian(Span{byte}, float)"/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public static void WSF(Span<byte> d, float v) => WriteSingleLittleEndian(d, v);
    /// <inheritdoc cref="WriteDoubleLittleEndian(Span{byte}, double)"/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public static void WDF(Span<byte> d, double v) => WriteDoubleLittleEndian(d, v);

    /// <summary>
    /// Writes a <see cref="decimal"/> into a span of bytes, as little endian.
    /// </summary>
    /// <param name="d"></param>
    /// <param name="v"></param>
    public static void WMF(Span<byte> d, decimal v)
    {
        Span<int> bits = stackalloc int[4];
        decimal.GetBits(v, bits);                 // lo, mid, hi, flags
        for (int i = 0; i < 4; i++)
            WriteInt32LittleEndian(d[(i * 4)..], bits[i]);
    }

    /// <summary>
    /// Reads a <see cref="decimal"/> from the beginning of a read-only span of bytes, as little endian.
    /// </summary>
    /// <param name="s"></param>
    /// <returns>The little endian value.</returns>
    public static decimal RMF(ReadOnlySpan<byte> s)
    {
        Span<int> bits = stackalloc int[4];
        for (int i = 0; i < 4; i++)
            bits[i] = ReadInt32LittleEndian(s[(i * 4)..]);
        return new decimal(bits);                 // throws ArgumentException on an invalid layout
    }
}