Imports System.Runtime.CompilerServices
Imports System.Text.RegularExpressions

Public Module Extensions
    ''' <summary>
    ''' Returns the formalised name of something (e.g., AdditionBranch -&gt; Addition) including
    ''' an article.
    ''' </summary>
    ''' <param name="name">The name of a type.</param>
    ''' <param name="omission">The common denominator to eliminate (e.g., &quot;Branch&quot;).</param>
    ''' <param name="the">If true, make the article definite.</param>
    ''' <returns>The name of a type but without its suffix.</returns>
    <Extension()> Public Function FormaliseNameArt(name As String, Optional omission As String = Nothing, Optional the As Boolean = False) As String
        Dim ret As String
        If omission IsNot Nothing AndAlso name.Contains(omission) Then
            ret = Regex.Match(name, "([A-Za-z0-9]+)" & omission.ToSentence).Groups(1).Value
        Else
            ret = name
        End If

        ret = Regex.Replace(ret, "(?<=[a-z])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z])|(?<=[A-Z])(?=[A-Z]$)|(?<=[0-9])(?=[A-Za-z])", " ")

        Return If(the, "the ", "a" & If("AEIOU".Contains(ret(0)), "n ", " ")) & ret
    End Function

    ''' <summary>
    ''' Returns a copy of this string converted to sentence case (i.e., first letter in uppercase,
    ''' all other letters in lowercase).
    ''' </summary>
    ''' <param name="val">The string to be converted.</param>
    ''' <returns>A <see cref="String"/> in sentence case.</returns>
    <Extension()> Public Function ToSentence(val As String) As String
        Return val(0).ToString.ToUpperInvariant & val.Substring(1).ToLowerInvariant
    End Function

    ''' <summary>
    ''' Trims a value to a certain length, then adds ellipses. If the string is less than or equal
    ''' to the length given, it is returned unmodified.
    ''' </summary>
    ''' <param name="val">The object to be converted.</param>
    ''' <param name="length">The prospective length of the string.</param>
    ''' <returns>The trimmed string, with &quot;...&quot;</returns>
    <Extension()> Public Function CutOff(val As Object, Optional length As Integer = 16) As String
        Return If(val.Length > length, String.Concat(val.ToString().AsSpan(0, length), "..."), val)
    End Function
End Module
