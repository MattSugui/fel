using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Fonder.MurasakiUsagi.LilianBunnie;

/// <summary>
/// All extensions unique to this project.
/// </summary>
public static class Extensions
{

    /// <summary>
    /// Returns the power of two closest to this integer.
    /// </summary>
    /// <param name="orig">The original integer.</param>
    /// <returns>The closest power of two. If it is already a power of two, it returns itself.</returns>
    public static int NearestPowerOfTwo(this int orig)
    {
        orig--;
        orig |= orig >> 1; orig |= orig >> 2; orig |= orig >> 4; orig |= orig >> 8; orig |= orig >> 16;
        orig++;
        return orig;
    }

    /// <summary>
    /// Checks whether this pattern contains ^ or $ (i.e., the start or end token).
    /// </summary>
    /// <param name="str">The string to check.</param>
    /// <returns><see langword="true"/> if it starts with a caret, <see langword="false"/> if it
    /// ends in a dollar sign. Just the substring is the same as putting it at the end of the root
    /// string, i.e., the dollar sign.</returns>
    private static bool _pat(ref string str)
    {
        if (str.StartsWith('^')) { str = str[1..]; return true; }
        else if (str.EndsWith('$')) { str = str[..^1]; return false; }
        return false;
    }

    /// <summary>
    /// Returns the formalised name of something (e.g., AdditionBranch -&gt; Addition) including
    /// an article. Does not change anything to the input.
    /// </summary>
    /// <param name="name">The name of a type.</param>
    /// <param name="omission">The common denominator to eliminate (e.g., &quot;Branch&quot;).</param>
    /// <param name="the">If true, make the article definite.</param>
    /// <returns>The name of a type but without its suffix.</returns>
    public static string FormaliseNameArt(this string name, bool the = false)
    {
        string ret = name;

        ret = Regex.Replace(ret, "(?<=[a-z])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z])|(?<=[A-Z])(?=[A-Z]$)|(?<=[0-9])(?=[A-Za-z])", " ");

        return the ? "the " : "a" + ("AEIOU".Contains(ret[0]) ? "n " : " ") + ret;
    }

    /// <summary>
    /// Returns the formalised name of something (e.g., AdditionBranch -&gt; Addition) including
    /// an article. Allows multiple omissions. Checks whether the passed string is an exception,
    /// on which the function will leave it alone. Allows substitution of items.
    /// </summary>
    /// <param name="name">The name of a type.</param>
    /// <param name="omissions">The common denominators to eliminate (e.g., &quot;Branch&quot;).</param>
    /// <param name="aliases">The patterns to be substituted by their aliases.</param>
    /// <param name="exceptions">The patterns to leave unchanged.</param>
    /// <param name="the">If true, make the article definite.</param>
    /// <returns>The name of a type but without its suffix.</returns>
    public static string FormaliseNameArt(this string name, string[] omissions = null!, string[] exceptions = null!, Dictionary<string,string> aliases = null!, bool the = false)
    {
        string ret = name; bool first = true;
        foreach (KeyValuePair<string, string> kvp in aliases)
        {
            string find = kvp.Key, sub = kvp.Value;
            if (first)
            {
                if (name.Contains(find)) ret = name.Replace(find, sub);
                first = false;
            }
            else if (ret.Contains(find)) ret = ret.Replace(find, sub);
        }
        string ret2 = ret; first = true;
        foreach (string o in omissions)
        {
            string omission = o; bool pat = _pat(ref omission);
            if (omission is not null && (pat ? ret.StartsWith(omission) : ret.Contains(omission)) && !exceptions.Any(x => ret2.Equals(x, StringComparison.InvariantCultureIgnoreCase)))
            {
                ret2 = Regex.Match(first ? ret : ret2, pat ? (omission.ToSentence() + "([A-Za-z0-9]+)")
                : ("([A-Za-z0-9]+)" + omission.ToSentence())).Groups[1].Value;
                if (first) first = false;
            }
        }
        ret2 = Regex.Replace(ret2, "(?<=[a-z])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z])|(?<=[A-Z])(?=[A-Z]$)|(?<=[0-9])(?=[A-Za-z])", " ");

        return the ? "the " : "a" + ("AEIOU".Contains(ret2[0]) ? "n " : " ") + ret2;
    }

    /// <summary>
    /// Returns a copy of this string converted to sentence case (i.e., first letter in uppercase,
    /// all other letters in lowercase).
    /// </summary>
    /// <param name="val">The string to be converted.</param>
    /// <returns>A <see cref="string"/> in sentence case.</returns>
    public static string ToSentence(this string val) => val[0].ToString().ToUpperInvariant() + val[1..].ToLowerInvariant();

    /// <summary>
    /// Trims a value to a certain length, then adds ellipses. If the string is less than or equal
    /// to the length given, it is returned unmodified.
    /// </summary>
    /// <param name="val">The object to be converted.</param>
    /// <param name="length">The prospective length of the string.</param>
    /// <returns>The trimmed string, with &quot;...&quot;</returns>
    public static string CutOff(this object val, int length = 16) =>
        (val.ToString()?.Length ?? 0) > length?
        string.Concat(val.ToString().AsSpan(0, length), "..."):
        val.ToString() ?? string.Empty;

}