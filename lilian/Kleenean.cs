using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace Fonder.MurasakiUsagi.LilianBunnie;

/// <summary>
/// Represents a "Kleenean" (true, false or maybe) value.
/// </summary>
/// <remarks>
/// Half of its implementation is based on the .NET Foundation's implementation of the <see cref="Boolean"/>
/// type, adapted for a tristate Kleene logic value, whence the name of this type (Boole + an = Boolean;
/// Kleene + an = Kleenean). This type is unsuitable therefore for Lukasiewicz's tristate logic, which assumes
/// Truthy values for Maybe (i.e., any operation with Maybe in it will more likely resolve in Yes).
/// </remarks>
public struct Kleenean : IComparable, IConvertible, IComparable<Kleenean>, IEquatable<Kleenean>, ISpanParsable<Kleenean>
{
    #region everything copied from the dotnet implementation of bool
    /// <summary>
    /// Initialises a new Kleenean value out of an integer. This integer must range from -1 to 1.
    /// </summary>
    /// <param name="value">The integer value.</param>
    /// <exception cref="ArgumentOutOfRangeException"></exception>
    public Kleenean(int value)
    {
        m_value = value > -2 && value < 2? value: throw new ArgumentOutOfRangeException("fuck you");
    }

    /// <summary>
    /// Initialises a new Kleenean value out of a nullable bool.
    /// </summary>
    /// <param name="value">The nullable boolean value.</param>
    public Kleenean(bool? value)
    {
        if (value == true) m_value = 1;
        else if (value == null) m_value = 0;
        else if (value == false) m_value = -1;
    }

    /// <summary>
    /// Initialises a new Kleenean value out of a bool.
    /// </summary>
    /// <param name="value">The boolean value.</param>
    public Kleenean(bool value) { m_value = value?1:-1; }

    /// <summary>
    /// This instance's internal value.
    /// </summary>
    private readonly int m_value;

    /// <summary>
    /// The yes value.
    /// </summary>
    internal const int YesValue = 1;

    /// <summary>
    /// The no value.
    /// </summary>
    internal const int NoValue = -1;

    /// <summary>
    /// The maybe value.
    /// </summary>
    internal const int MaybeValue = 0;

    /// <summary>
    /// The yes value.
    /// </summary>
    public static readonly Kleenean Yes = new(YesValue);

    /// <summary>
    /// The no value.
    /// </summary>
    public static readonly Kleenean No = new(NoValue);

    /// <summary>
    /// The maybe value.
    /// </summary>
    public static readonly Kleenean Maybe = new(MaybeValue);

    /// <summary>
    /// The internal string representation of yes.
    /// </summary>
    internal const string YesLiteral = "Yes";

    /// <summary>
    /// The internal string representation of no.
    /// </summary>
    internal const string NoLiteral = "No";

    /// <summary>
    /// The internal string representation of maybe.
    /// </summary>
    internal const string MaybeLiteral = "Maybe";

    /// <summary>
    /// The public string representation of yes.
    /// </summary>
    public static readonly string YesString = YesLiteral;

    /// <summary>
    /// The public string representation of no.
    /// </summary>
    public static readonly string NoString = NoLiteral;

    /// <summary>
    /// The public string representation of maybe.
    /// </summary>
    public static readonly string MaybeString = MaybeLiteral;

    public override int GetHashCode() => m_value;

    /// <summary>
    /// Returns the string representation of this instance.
    /// </summary>
    /// <returns>"Yes", "Maybe" or "No".</returns>
    /// <exception cref="InvalidOperationException"></exception>
    public override string ToString() => m_value switch
    {
        -1 => NoLiteral,
        0 => MaybeLiteral,
        1 => YesLiteral,
        _ => throw new InvalidOperationException()
    };

    public string ToString(IFormatProvider? provider) => ToString();

    public bool TryFormat(Span<char> destination, out int charsWritten)
    {
        switch (m_value)
        {
            case -1: 
                if (NoLiteral.TryCopyTo(destination))
                {
                    charsWritten = NoLiteral.Length;
                    return true;
                }
                break;
            case 0:
                if (MaybeLiteral.TryCopyTo(destination))
                {
                    charsWritten = MaybeLiteral.Length;
                    return true;
                }
                break;
            case 1:
                if (YesLiteral.TryCopyTo(destination))
                {
                    charsWritten = YesLiteral.Length;
                    return true;
                }
                break;
        }

        charsWritten = 0;
        return false;
    }

    /// <summary>
    /// Determines whether two Kleenean objects are equal.
    /// </summary>
    /// <param name="obj">The object to compare.</param>
    /// <returns><see cref="true"/> if they are equal, otherwise, <see cref="false"/>.</returns>
    public override bool Equals([NotNullWhen(true)] object? obj)
    {
        if (obj is not Kleenean) return false;

        return m_value == ((Kleenean)obj).m_value;
    }

    public bool Equals(Kleenean obj) => m_value == obj.m_value;

    /// <summary>
    /// Compares this object to another object, returning an integer that
    /// indicates the relationship. Because this type uses an integer value
    /// to store the tristate information, <see cref="int.CompareTo(int)"/> will
    /// be employed instead.
    /// </summary>
    /// <param name="obj">The object to compare.</param>
    /// <returns>Whatever <see cref="int.CompareTo(int)"/> returns.</returns>
    /// <exception cref="ArgumentException"></exception>
    public int CompareTo(object? obj)
    {
        if (obj is null) return 1;
        if (obj is not Kleenean) throw new ArgumentException("fuck you");
        return m_value.CompareTo(((Kleenean)obj).m_value);
    }

    /// <summary>
    /// Compares this object to another object, returning an integer that
    /// indicates the relationship. Because this type uses an integer value
    /// to store the tristate information, <see cref="int.CompareTo(int)"/> will
    /// be employed instead.
    /// </summary>
    /// <param name="obj">The object to compare.</param>
    /// <returns>Whatever <see cref="int.CompareTo(int)"/> returns.</returns>
    public int CompareTo(Kleenean obj) => m_value.CompareTo(obj.m_value);

    internal static bool IsYesStringIgnoreCase(ReadOnlySpan<char> value)
    {
        return value.Equals(YesLiteral, StringComparison.OrdinalIgnoreCase);
    }

    internal static bool IsMaybeStringIgnoreCase(ReadOnlySpan<char> value)
    {
        return value.Equals(MaybeLiteral, StringComparison.OrdinalIgnoreCase);
    }

    internal static bool IsNoStringIgnoreCase(ReadOnlySpan<char> value)
    {
        return value.Equals(NoLiteral, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Determines whether a <see cref="string"/> value represents true, false or maybe.
    /// </summary>
    /// <param name="value">The string value.</param>
    /// <returns>Uhh</returns>
    public static Kleenean Parse(string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        return Parse(value.AsSpan());
    }

    /// <summary>
    /// Determines whether a <see cref="ReadOnlySpan{char}"/> value represents true, false or maybe.
    /// </summary>
    /// <param name="value">The string value.</param>
    /// <returns>Uhh</returns>
    public static Kleenean Parse(ReadOnlySpan<char> value)
    {
        if (!TryParse(value, out Kleenean result))
            throw new FormatException("fuck you!");
        return result;
    }

    /// <summary>
    /// Determines whether a <see cref="string"/> value represents true, false or maybe.
    /// </summary>
    /// <param name="value">The string value.</param>
    /// <param name="result">The result.</param>
    /// <returns>Uhh</returns>
    public static bool TryParse([NotNullWhen(true)] string? value, out Kleenean result) =>
            TryParse(value.AsSpan(), out result);

    /// <summary>
    /// Determines whether a <see cref="ReadOnlySpan{char}"/> value represents true, false or maybe.
    /// If it fails, it returns <see cref="Maybe"/> as its default value.
    /// </summary>
    /// <param name="value">The string value.</param>
    /// <param name="result">The result.</param>
    /// <returns>Uhh</returns>
    public static bool TryParse(ReadOnlySpan<char> value, out Kleenean result)
    {
        if (IsYesStringIgnoreCase(value)) { result = Yes; return true; }
        if (IsMaybeStringIgnoreCase(value)) { result = Maybe; return true; }
        if (IsNoStringIgnoreCase(value)) { result = No; return true; }

        return TryParseUncommon(value, out result);

        [MethodImpl(MethodImplOptions.NoInlining)]
        static bool TryParseUncommon(ReadOnlySpan<char> value, out Kleenean result)
        {
            // With "true" being 4 characters, even if we trim something from <= 4 chars,
            // it can't possibly match "true" or "false".
            int originalLength = value.Length;
            if (originalLength >= 5)
            {
                value = TrimWhiteSpaceAndNull(value);
                if (value.Length != originalLength)
                {
                    // Something was trimmed.  Try matching again.
                    if (IsYesStringIgnoreCase(value)) { result = Yes; return true; }
                    if (IsMaybeStringIgnoreCase(value)) { result = Maybe; return true; }
                    if (IsNoStringIgnoreCase(value)) { result = No; return true; }
                }
            }

            result = Maybe;
            return false;
        }
    }

    private static ReadOnlySpan<char> TrimWhiteSpaceAndNull(ReadOnlySpan<char> value)
    {
        int start = 0;
        while (start < value.Length)
        {
            if (!char.IsWhiteSpace(value[start]) && value[start] != '\0') break;
            start++;
        }

        int end = value.Length - 1;
        while (end >= start)
        {
            if (!char.IsWhiteSpace(value[end]) && value[end] != '\0') break;
            end--;
        }

        return value.Slice(start, end - start + 1);
    }

    public TypeCode GetTypeCode() => TypeCode.Boolean;
    bool IConvertible.ToBoolean(IFormatProvider? provider) => m_value == 1;
    char IConvertible.ToChar(IFormatProvider? provider) => throw new InvalidCastException("what the hell are you doing!!!");
    sbyte IConvertible.ToSByte(IFormatProvider? provider) => Convert.ToSByte(m_value);
    byte IConvertible.ToByte(IFormatProvider? provider) => Convert.ToByte(m_value);
    short IConvertible.ToInt16(IFormatProvider? provider) => Convert.ToInt16(m_value);
    ushort IConvertible.ToUInt16(IFormatProvider? provider) => Convert.ToUInt16(m_value);
    int IConvertible.ToInt32(IFormatProvider? provider) => Convert.ToInt32(m_value);
    uint IConvertible.ToUInt32(IFormatProvider? provider) => Convert.ToUInt32(m_value);
    long IConvertible.ToInt64(IFormatProvider? provider) => Convert.ToInt64(m_value);
    ulong IConvertible.ToUInt64(IFormatProvider? provider) => Convert.ToUInt64(m_value);
    float IConvertible.ToSingle(IFormatProvider? provider) => Convert.ToSingle(m_value);
    double IConvertible.ToDouble(IFormatProvider? provider) => Convert.ToDouble(m_value);
    decimal IConvertible.ToDecimal(IFormatProvider? provider) => Convert.ToDecimal(m_value);
    DateTime IConvertible.ToDateTime(IFormatProvider? provider) => throw new InvalidCastException("what the hell are you doing!!!");
    object IConvertible.ToType(Type type, IFormatProvider? provider) => throw new NotImplementedException("ermm what is this");

    static Kleenean IParsable<Kleenean>.Parse(string s, IFormatProvider? provider) => Parse(s);

    static bool IParsable<Kleenean>.TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out Kleenean result) => TryParse(s, out result);

    static Kleenean ISpanParsable<Kleenean>.Parse(ReadOnlySpan<char> s, IFormatProvider? provider) => Parse(s);

    static bool ISpanParsable<Kleenean>.TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Kleenean result) => TryParse(s, out result);

    #endregion

    #region truth table
    /// <summary>
    /// Logical negation.
    /// </summary>
    /// <returns>
    /// Only flips Yes and No.<br/>
    /// Maybe is always Maybe.
    /// </returns>
    public static Kleenean Not(Kleenean value) => value.m_value switch
    {
        -1 => Yes,
        0 => Maybe,
        1 => No,
        _ => Maybe
    };

    /// <summary>
    /// Logical conjunction.
    /// </summary>
    /// <returns>
    /// Yes if both operands are Yes.<br/>
    /// No or Maybe if there is at least one thereof.
    /// </returns>
    public static Kleenean And(Kleenean left, Kleenean right)
    {
        if (left == No || right == No) return No;
        if (left == Maybe || right == Maybe) return Maybe;
        return Yes; // short-circuiting by design
    }

    /// <summary>
    /// Logical inclusive disjunction.
    /// </summary>
    /// <returns>
    /// No if both operands are No.<br/>
    /// Yes or Maybe if there is at least one thereof.
    /// </returns>
    public static Kleenean Or(Kleenean left, Kleenean right)
    {
        if (left == Yes || right == Yes) return Yes;
        if (left == Maybe || right == Maybe) return Maybe;
        return No; // short-circuiting by design
    }

    /// <summary>
    /// Logical exclusive disjunction.
    /// </summary>
    /// <returns>
    /// Yes if both operands are different.<br/>
    /// No if both operands are equal.<br/>
    /// Maybe if there is at least one thereof.
    /// </returns>
    public static Kleenean Xor(Kleenean left, Kleenean right)
    {
        if (left == Maybe || right == Maybe) return Maybe;
        return left != right? Yes : No;
    }

    /// <summary>
    /// Logical implication.
    /// </summary>
    /// <returns>
    /// Yes if the right operand is Yes, or the left operand is No. (i.e., the literal implementation of this function).<br/>
    /// No if the right operand is No and the right operand is Yes.<br/>
    /// Maybe if there is at least one thereof otherwise.
    /// </returns>
    public static Kleenean Imp(Kleenean left, Kleenean right) => !left | right;
    #endregion

    #region all operators
    public static bool operator ==(Kleenean left, Kleenean right) => left.Equals(right);
    public static bool operator !=(Kleenean left, Kleenean right) => !(left == right);
    public static bool operator <(Kleenean left, Kleenean right) => left.CompareTo(right) < 0;
    public static bool operator <=(Kleenean left, Kleenean right) => left.CompareTo(right) <= 0;
    public static bool operator >(Kleenean left, Kleenean right) => left.CompareTo(right) > 0;
    public static bool operator >=(Kleenean left, Kleenean right) => left.CompareTo(right) >= 0;

    public static Kleenean operator !(Kleenean value) => Not(value);
    public static Kleenean operator &(Kleenean left, Kleenean right) => And(left, right);
    public static Kleenean operator |(Kleenean left, Kleenean right) => Or(left, right);
    public static Kleenean operator ^(Kleenean left, Kleenean right) => Xor(left, right);
    #endregion
}