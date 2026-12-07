Option Explicit On : Option Compare Text
Imports System.Runtime.CompilerServices
Imports Fonder.MurasakiUsagi.YayoiCoco.MarthaClient
Imports Fonder.MurasakiUsagi.LilianBunnie.Extensions

''' <summary>
''' Interpreter logic.
''' </summary>
Partial Public Module Interpreter
    ''' <summary>
    ''' A token.
    ''' </summary>
    Partial Public Structure Token : Implements ILeaf
        ''' <summary>
        ''' Initialises a new token.
        ''' </summary>
        ''' <param name="TokenType">The type of Leaf.</param>
        ''' <param name="value">The literal value of the Leaf.</param>
        ''' <param name="line">The line where the Leaf appeared.</param>
        ''' <param name="column">The column where the Leaf appeared.</param>
        Public Sub New(TokenType As TokenType, value As String, line As Integer, column As Integer)
            Type = TokenType : Me.Value = value : Me.Line = line : Me.Column = column
        End Sub

        ''' <summary>
        ''' The type of token.
        ''' </summary>
        Public Property Type As TokenType
        Public Property Value As String Implements ILeaf.Value
        Public Property Line As Integer Implements ILeaf.Line
        Public Property Column As Integer Implements ILeaf.Column

        Public ReadOnly Property Position As String Implements ILeaf.Position
            Get
                Return $"{Line},{Column}"
            End Get
        End Property

        ''' <summary>
        ''' Internal delegate function for all the TryMakes in existence!!
        ''' </summary>
        ''' <param name="input">The input <see cref="Token"/>.</param>
        ''' <param name="result">The outcome.</param>
        ''' <returns><see langword="True"/> if successful, otherwise, <see langword="False"/>.</returns>
        Private Delegate Function TryMakes(input As Token, ByRef result As ScalarLeaf) As Boolean

        ''' <summary>
        ''' Encapsulates the token into a full leaf.
        ''' </summary>
        ''' <param name="Leaf">The original token.</param>
        ''' <returns>A new <see cref="Leaf"/> containing the same information.</returns>
        Public Shared Widening Operator CType(Leaf As Token) As Leaf
            Dim pipe As TryMakes(), sizePipe As Integer()
            Select Case Leaf.Type
                Case TokenType.Keyword
                    Dim i As Integer = Leaf.Unbox.Key
                    If i < -99 Then ' literal keyword
                        Dim nl As New Token(Leaf.Type, Leaf.Unbox.Value, Leaf.Line, Leaf.Column)
                        If i = KeywordTokenType.Nothing Then Return New NothingLeaf(nl)
                        If i = KeywordTokenType.Void Then Return New VoidLeaf(nl)
                        pipe =
                        {
                            AddressOf BooleanLeaf.TryMake,
                            AddressOf KleeneanLeaf.TryMake
                        }
                        Dim k As ScalarLeaf = Nothing

                        For Each stepFn In pipe
                            If stepFn(nl, k) Then : Exit For : Else : k = Nothing : End If
                        Next

                        If IsNothing(k) Then Throw New InvalidKeywordSyntaxError(Leaf.Line, Leaf.Column, Leaf.Value)
                        Return k
                    Else
                        Return New KeywordLeaf(Leaf)
                    End If
                Case TokenType.OperatorWord : Return New OperatorLeaf(Leaf)
                Case TokenType.Identifier : Return New IdentifierLeaf(Leaf)
                Case TokenType.FloatLiteral
                    Dim a As ScalarLeaf = Nothing, prosp As String() = If(Leaf.Value.Contains("#"c), Leaf.Value.Split("#"c), {Leaf.Value})

                    Dim spec As Boolean = prosp.Length > 1, typ As String = Nothing : If spec Then
                        Select Case prosp(1)
                            Case "H" : pipe = {AddressOf HalfLeaf.TryMake}
                            Case "F" : pipe = {AddressOf SingleLeaf.TryMake}
                            Case "D" : pipe = {AddressOf DoubleLeaf.TryMake}
                            Case "M" : pipe = {AddressOf DecimalLeaf.TryMake}
                            Case Else : Throw New InvalidFloatSuffixSyntaxError(Leaf.Line, Leaf.Column, prosp(1))
                        End Select
                    Else
                        pipe =
                            {
                                AddressOf DoubleLeaf.TryMake,
                                AddressOf DecimalLeaf.TryMake
                            }
                    End If
                    For Each stepFn In pipe
                        If stepFn(New Token(TokenType.FloatLiteral, prosp(0), Leaf.Line, Leaf.Column), a) Then
                            Select Case True
                                Case TypeOf a Is HalfLeaf
                                    Dim ha As HalfLeaf = DirectCast(a, HalfLeaf)
                                    If Not Half.IsInfinity(ha.Value) Then : Exit For
                                    Else : a = Nothing : Continue For : End If
                                Case TypeOf a Is SingleLeaf
                                    Dim ha As SingleLeaf = DirectCast(a, SingleLeaf)
                                    If Not Single.IsInfinity(ha.Value) Then : Exit For
                                    Else : a = Nothing : Continue For : End If
                                Case TypeOf a Is DoubleLeaf
                                    Dim ha As DoubleLeaf = DirectCast(a, DoubleLeaf)
                                    If Not Double.IsInfinity(ha.Value) Then : Exit For
                                    Else : a = Nothing : Continue For : End If
                            End Select
                        Else
                            typ = a.Name.FormaliseNameArt(the:=False)
                            a = Nothing
                        End If
                    Next

                    If IsNothing(a) Then
                        If spec Then : Throw New InvalidSpecificFloatSyntaxError(Leaf.Line, Leaf.Column, Leaf.Value.CutOff, typ)
                        Else Throw New InvalidFloatSyntaxError(Leaf.Line, Leaf.Column, Leaf.Value.CutOff) : End If
                    End If
                    Return a
                Case TokenType.NumeralLiteral
                    Dim a As ScalarLeaf = Nothing, prosp As String() = If(Leaf.Value.Contains("_"c), Leaf.Value.Split("_"c), {Leaf.Value}),
                        size As Integer = 4
                    Dim spec As Boolean = prosp.Length > 1, typ As String = Nothing : If spec Then
                        Select Case prosp(1)
                            Case "B" : sizePipe = {1, 1} : pipe = {AddressOf SignedInt8Leaf.TryMake, AddressOf Int8Leaf.TryMake}
                            Case "H" : sizePipe = {2, 2} : pipe = {AddressOf SignedInt16Leaf.TryMake, AddressOf Int16Leaf.TryMake}
                            Case "W" : sizePipe = {4, 4} : pipe = {AddressOf SignedInt32Leaf.TryMake, AddressOf Int32Leaf.TryMake}
                            Case "D" : sizePipe = {8, 8} : pipe = {AddressOf SignedInt64Leaf.TryMake, AddressOf Int64Leaf.TryMake}
                            Case "Q" : sizePipe = {16, 16} : pipe = {AddressOf SignedInt128Leaf.TryMake, AddressOf Int128Leaf.TryMake}
                            Case Else : Throw New InvalidIntSuffixSyntaxError(Leaf.Line, Leaf.Column, prosp(1))
                        End Select
                    Else
                        pipe =
                           {
                               AddressOf SignedInt32Leaf.TryMake,
                               AddressOf Int32Leaf.TryMake,
                               AddressOf SignedInt64Leaf.TryMake,
                               AddressOf Int64Leaf.TryMake,
                               AddressOf SignedInt128Leaf.TryMake,
                               AddressOf Int128Leaf.TryMake
                           }
                        sizePipe =
                           {
                               4,
                               4,
                               8,
                               8,
                               16,
                               16
                           }
                    End If


                    Dim dingdingy As Boolean = prosp(0).StartsWith(0) AndAlso prosp(0).Length >= 2 AndAlso Char.IsLetter(prosp(0)(1))

                    For w As Integer = 0 To pipe.Length
                        Dim t As New Token(TokenType.NumeralLiteral, prosp(0), Leaf.Line, Leaf.Column)

                        If dingdingy Then
                            Select Case Char.ToLower(prosp(0)(1))
                                Case "x"c : t = _cnv_hex(t, sizePipe(w))
                                Case "o"c : t = _cnv_oct(t, sizePipe(w))
                                Case "b"c : t = _cnv_bin(t, sizePipe(w))
                            End Select
                        End If

                        If pipe(w)(t, a) Then : Exit For
                        Else : typ = a.Name.FormaliseNameArt(the:=False) : a = Nothing : End If
                    Next

                    If IsNothing(a) Then
                        If spec Then : Throw New InvalidSpecificIntegerSyntaxError(Leaf.Line, Leaf.Column, Leaf.Value.CutOff, typ)
                        Else Throw New InvalidIntegerSyntaxError(Leaf.Line, Leaf.Column, Leaf.Value.CutOff) : End If
                    End If

                    Return a
                Case TokenType.LeftParen : Return New LeftParenLeaf(Leaf)
                Case TokenType.RightParen : Return New RightParenLeaf(Leaf)
                Case TokenType.LeftBracket : Return New LeftBracketLeaf(Leaf)
                Case TokenType.RightBracket : Return New RightBracketLeaf(Leaf)
                Case TokenType.LeftBrace : Return New LeftBraceLeaf(Leaf)
                Case TokenType.RightBrace : Return New RightBraceLeaf(Leaf)
                Case TokenType.CharacterLiteral : Return New CharLeaf(Leaf)
                Case TokenType.StringLiteral : Return New StringLeaf(Leaf)
                Case TokenType.EOF : Return New EndLeaf(Leaf)
            End Select
            Return Nothing
        End Operator

        ''' <summary>
        ''' Returns the string representation of this leaf.
        ''' </summary>
        ''' <returns>A string representation in the syntax <c>[&quot;&lt;<see cref="Value"/>&gt;&quot;, presumably &lt;<see cref="Type"/>&gt; @ &lt;(&lt;<see cref="Line"/>&gt;,&lt;<see cref="Column"/>&gt;)&gt;]</c></returns>
        Public Overrides Function ToString() As String
            Return $"[""{Value}"", presumably {[Enum].GetName(Type)} @ ({Position})]"
        End Function

        ''' <summary>
        ''' Checks if this is in a key-value pair syntax (N`w).
        ''' </summary>
        ''' <returns>If there is no such key-value structure here, <see langword="False"/>;
        ''' otherwise, <see langword="True"/>.</returns>
        Public Function IsKeyValuePair()
            Return Value.Contains("`"c)
        End Function

        ''' <summary>
        ''' Grabs the key present in this keyword if it is present (such as in operators and keywords).
        ''' </summary>
        ''' <returns>The key-value pattern. (N in N`w). If there is no such key-value structure here, <see langword="Nothing"/>.</returns>
        Public Function Unbox() As (Key As Integer, Value As String)
            Return If(IsKeyValuePair(), (Integer.Parse(Value.Split("`"c)(0)), Value.Split("`"c)(1)), Nothing)
        End Function
    End Structure

    ''' <summary>
    ''' The type of token.
    ''' </summary>
    Public Enum TokenType
        ''' <summary>
        ''' Identifiers. (::= [A-Za-z]+[0-9A-Za-z]*)
        ''' </summary>
        Identifier = 0

        ''' <summary>
        ''' A numeral. (::= [0-9]+)
        ''' </summary>
        NumeralLiteral = 1

        ''' <summary>
        ''' A numeral that has a fractional part. (::= [0-9]+\.[0-9]+)
        ''' </summary>
        FloatLiteral = 2

        ''' <summary>
        ''' String literals. (::= "[^"]*")
        ''' </summary>
        StringLiteral = 3

        ''' <summary>
        ''' Keywords in general. (::= if|then|else|while|do|end|...)
        ''' </summary>
        Keyword = 4

        ''' <summary>
        ''' Keywords that take in operands on either side to return a new value, similar to function calls. (::= '+'|'-'|'*'|'/'|not|...)
        ''' </summary>
        OperatorWord = 5

        ''' <summary>
        ''' Character literals. (::= '[^']')
        ''' </summary>
        CharacterLiteral = 6

        ''' <summary>
        ''' (
        ''' </summary>
        LeftParen = 11
        ''' <summary>
        ''' )
        ''' </summary>
        RightParen = 12
        ''' <summary>
        ''' [
        ''' </summary>
        LeftBracket = 13
        ''' <summary>
        ''' ]
        ''' </summary>
        RightBracket = 14
        ''' <summary>
        ''' {
        ''' </summary>
        LeftBrace = 15
        ''' <summary>
        ''' }
        ''' </summary>
        RightBrace = 16
        ''' <summary>
        ''' ,
        ''' </summary>
        Comma = 20
        ''' <summary>
        ''' ;
        ''' </summary>
        Semicolon = 21
        ''' <summary>
        ''' :
        ''' </summary>
        Colon = 22

        ''' <summary>
        ''' = (declaration initialiser only; not an operator)
        ''' </summary>
        EqualsSign = 23

        ''' <summary>
        ''' End of file.
        ''' </summary>
        EOF = -1
    End Enum

    ''' <summary>
    ''' The incumbent list of keyword families.
    ''' </summary>
    Friend ReadOnly KeywordFamilies As New Dictionary(Of Integer, String) From
    {
        {0, "block"},
        {1, "condition"},
        {2, "while loop"},
        {3, "for loop"},
        {4, "declaration"},
        {5, "action"},
        {6, "switch"},
        {7, "try"},
        {8, "resource scope"},
        {9, "jump"}
    }

    ''' <summary>
    ''' Gets the keyword family name of a <see cref="KeywordTokenType"/>.
    ''' </summary>
    ''' <remarks>
    ''' This is done by flooring <paramref name="kw"/> to its tens then getting it from
    ''' <see cref="KeywordFamilies"/>.
    ''' </remarks>
    ''' <param name="kw">The keyword.</param>
    ''' <returns>The name of the keyword family <paramref name="kw"/> belongs to.</returns>
    Friend Function GetKeywordSetName(kw As KeywordTokenType) As String
        Return KeywordFamilies((Math.Floor(kw / 10) * 10) \ 10)
    End Function


    ''' <summary>
    ''' Returns the baked-in <see cref="TokenType"/>s from a character.
    ''' </summary>
    ''' <remarks>
    ''' All custom or composite brackets meanwhile appear as operators within <see cref="OperatorTokenType"/>,
    ''' so lookups for those are preferrably done with <see cref="GetOperatorInfo(OperatorTokenType)"/>
    ''' instead.
    ''' </remarks>
    ''' <param name="c">The character to check against.</param>
    ''' <returns>The corresponding <see cref="TokenType"/> if found; otherwise, -1.</returns>
    Private Function GetCoreBracket(c As Char) As TokenType
        Select Case c
            Case "("c : Return TokenType.LeftParen
            Case ")"c : Return TokenType.RightParen
            Case "["c : Return TokenType.LeftBracket
            Case "]"c : Return TokenType.RightBracket
            Case "{"c : Return TokenType.LeftBrace
            Case "}"c : Return TokenType.RightBrace
            Case Else : Return True
        End Select
    End Function

    ''' <summary>
    ''' The backend information associated with an operator.
    ''' </summary>
    Public Structure OperatorInfo
        ''' <summary>
        ''' The <see cref="OperatorTokenType"/> this operator is associated with.
        ''' </summary>
        ''' <returns>The <see cref="OperatorTokenType"/> this operator is associated with.</returns>
        Public ReadOnly Property Type As OperatorTokenType

        ''' <summary>
        ''' The symbol or phrase this operator is associated with.
        ''' </summary>
        ''' <returns>The symbol or phrase this operator is associated with. Usage is not
        ''' restricted to mere symbols and can also extend to operator words and phrases.</returns>
        Public ReadOnly Property Symbol As String

        ''' <summary>
        ''' The formal name of this operator.
        ''' </summary>
        ''' <returns>The formal name of this operator.</returns>
        Public ReadOnly Property Name As String

        ''' <summary>
        ''' The arity of this operator.
        ''' </summary>
        ''' <returns>The arity of this operator. Defaults to 2.</returns>
        Public ReadOnly Property Arity As Integer

        ''' <summary>
        ''' Initialises a new <see cref="OperatorInfo"/>.
        ''' </summary>
        ''' <param name="type">The <see cref="OperatorTokenType"/> this operator is associated with.</param>
        ''' <param name="symbol">The symbol or phrase this operator is associated with.</param>
        ''' <param name="name">The formal name of this operator.</param>
        ''' <param name="ar">The arity of this operator. Defaults to 2.</param>
        Public Sub New(type As OperatorTokenType, symbol As String, name As String, Optional ar As Integer = 2)
            Me.Type = type : Me.Symbol = symbol : Me.Name = name : Arity = ar
        End Sub

        ''' <summary>
        ''' Returns the string representation of this operator info.
        ''' </summary>
        ''' <returns>The string representation of this operator info.</returns>
        Public Overrides Function ToString() As String
            Return $"'{Symbol}' ({Name})"
        End Function
    End Structure

    ''' <summary>
    ''' The list of incumbent <see cref="InterpreterError"/>s.
    ''' </summary>
    ''' <returns></returns>
    Friend ReadOnly Property Errors As New List(Of InterpreterError)

    ''' <summary>
    ''' The list of incumbent <see cref="InterpreterWarning"/>s.
    ''' </summary>
    ''' <returns></returns>
    Friend ReadOnly Property Warnings As New List(Of InterpreterWarning)

    Partial Public Class Parser
        ''' <summary>
        ''' A placeholder left in the tree where parsing failed.
        ''' </summary>
        Public NotInheritable Class ErrorLeaf : Inherits Leaf
            Public Sub New(old As Token)
                MyBase.New(old)
            End Sub
            Public Overrides Function ToString() As String
                Return $"[ERROR @ ({Position})]"
            End Function
        End Class

        ''' <summary>
        ''' Simulates <em>On Error Resume Next</em> behaviour in a friendly 21st-century manner
        ''' by advancing even after encountering an error in the previous one. Ideally, it advances
        ''' out of a branch and into the parent.
        ''' </summary>
        ''' <param name="stops">Where the backtracker stops.</param>
        Private Sub Synchronise(ParamArray stops As TokenType())
            While curr.Type <> TokenType.EOF AndAlso Not stops.Contains(curr.Type)
                _adv()
            End While
        End Sub

        ''' <summary>
        ''' Throws if the stack is getting too deep.
        ''' </summary>
        Private Sub _chkstk()
            If Not RuntimeHelpers.TryEnsureSufficientExecutionStack() Then _
                Throw New StackOverflowError(curr.Line, curr.Column, Array.Empty(Of String))
        End Sub
    End Class
End Module