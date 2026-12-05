Option Explicit On

Imports System.IO
Imports System.Numerics
Imports Fonder.MurasakiUsagi.LilianBunnie

Partial Public Module Interpreter
    ''' <summary>
    ''' Common contract between <see cref="Token"/> and <see cref="Leaf"/>.
    ''' All derivatives come from <see cref="Leaf"/>.
    ''' </summary>
    Interface ILeaf
        ''' <summary>
        ''' The literal value of the Leaf.
        ''' </summary>
        Property Value As String

        ''' <summary>
        ''' The line where this leaf appeared in.
        ''' </summary>
        Property Line As Integer

        ''' <summary>
        ''' The column where this leaf appeared at.
        ''' </summary>
        Property Column As Integer

        ''' <summary>
        ''' The position where this leaf appeared in.
        ''' </summary>
        ReadOnly Property Position As String
    End Interface

    ''' <summary>
    ''' Common contract between literal leaves, as opposed to <see cref="IdentifierLeaf"/>.
    ''' </summary>
    Interface IValueLeaf

    End Interface

    ''' <summary>
    ''' Common contract between comparison and logical branches, <see cref="BooleanLeaf"/>
    ''' and <see cref="KleeneanLeaf"/>.
    ''' </summary>
    Interface IBooleanNode

    End Interface

    ''' <summary>
    ''' A leaf.
    ''' </summary>
    Public MustInherit Class Leaf : Implements INode, ILeaf
        ''' <summary>
        ''' Initialises a new <see cref="Leaf"/> directly from a <see cref="Token"/>.
        ''' </summary>
        ''' <param name="old">The original token.</param>
        Public Sub New(old As Token)
            Value = old.Value
            Line = old.Line
            Column = old.Column
        End Sub

        Private Protected Property Value As String Implements ILeaf.Value
        Private Protected Property Line As Integer Implements ILeaf.Line
        Private Protected Property Column As Integer Implements ILeaf.Column

        Public ReadOnly Property Position As String Implements ILeaf.Position
            Get
                Return $"{Line},{Column}"
            End Get
        End Property

        ''' <summary>
        ''' Returns the string representation of this leaf.
        ''' </summary>
        ''' <returns>A string representation in the syntax <c>[&lt;<see cref="Value"/>&gt; @ &lt;(&lt;<see cref="Line"/>&gt;,&lt;<see cref="Column"/>&gt;)&gt;]</c></returns>
        Public Overrides Function ToString() As String
            Return $"[{Value} @ ({Position})]"
        End Function
    End Class

#Region "Bracket Leaves"
    ''' <summary>
    ''' (.
    ''' </summary>
    ''' <remarks>
    ''' Nothing happens to the string value, so this class is at least 99%
    ''' genetically similar to <see cref="Leaf"/>.
    ''' </remarks>
    Public NotInheritable Class LeftParenLeaf : Inherits Leaf
        ''' <summary>
        ''' Initialises a new <see cref="LeftParenLeaf"/> directly from a <see cref="Token"/>.
        ''' </summary>
        ''' <param name="old">The original token.</param>
        Public Sub New(old As Token)
            MyBase.New(old)
        End Sub

        ''' <summary>
        ''' Returns the string representation of this leaf.
        ''' </summary>
        ''' <returns>A string representation in the syntax <c>[Left parenthesis @ &lt;(&lt;<see cref="Line"/>&gt;,&lt;<see cref="Column"/>&gt;)&gt;]</c></returns>
        Public Overrides Function ToString() As String
            Return $"[Left parenthesis @ ({Position})]"
        End Function
    End Class

    ''' <summary>
    ''' ).
    ''' </summary>
    ''' <remarks>
    ''' Nothing happens to the string value, so this class is at least 99%
    ''' genetically similar to <see cref="Leaf"/>.
    ''' </remarks>
    Public NotInheritable Class RightParenLeaf : Inherits Leaf
        ''' <summary>
        ''' Initialises a new <see cref="RightParenLeaf"/> directly from a <see cref="Token"/>.
        ''' </summary>
        ''' <param name="old">The original token.</param>
        Public Sub New(old As Token)
            MyBase.New(old)
        End Sub

        ''' <summary>
        ''' Returns the string representation of this leaf.
        ''' </summary>
        ''' <returns>A string representation in the syntax <c>[Right parenthesis @ &lt;(&lt;<see cref="Line"/>&gt;,&lt;<see cref="Column"/>&gt;)&gt;]</c></returns>
        Public Overrides Function ToString() As String
            Return $"[Right parenthesis @ ({Position})]"
        End Function
    End Class

    ''' <summary>
    ''' [.
    ''' </summary>
    ''' <remarks>
    ''' Nothing happens to the string value, so this class is at least 99%
    ''' genetically similar to <see cref="Leaf"/>.
    ''' </remarks>
    Public NotInheritable Class LeftBracketLeaf : Inherits Leaf
        ''' <summary>
        ''' Initialises a new <see cref="LeftBracketLeaf"/> directly from a <see cref="Token"/>.
        ''' </summary>
        ''' <param name="old">The original token.</param>
        Public Sub New(old As Token)
            MyBase.New(old)
        End Sub

        ''' <summary>
        ''' Returns the string representation of this leaf.
        ''' </summary>
        ''' <returns>A string representation in the syntax <c>[Left bracket @ &lt;(&lt;<see cref="Line"/>&gt;,&lt;<see cref="Column"/>&gt;)&gt;]</c></returns>
        Public Overrides Function ToString() As String
            Return $"[Left bracket @ ({Position})]"
        End Function
    End Class

    ''' <summary>
    ''' ].
    ''' </summary>
    ''' <remarks>
    ''' Nothing happens to the string value, so this class is at least 99%
    ''' genetically similar to <see cref="Leaf"/>.
    ''' </remarks>
    Public NotInheritable Class RightBracketLeaf : Inherits Leaf
        ''' <summary>
        ''' Initialises a new <see cref="RightBracketLeaf"/> directly from a <see cref="Token"/>.
        ''' </summary>
        ''' <param name="old">The original token.</param>
        Public Sub New(old As Token)
            MyBase.New(old)
        End Sub

        ''' <summary>
        ''' Returns the string representation of this leaf.
        ''' </summary>
        ''' <returns>A string representation in the syntax <c>[Right bracket @ &lt;(&lt;<see cref="Line"/>&gt;,&lt;<see cref="Column"/>&gt;)&gt;]</c></returns>
        Public Overrides Function ToString() As String
            Return $"[Right bracket @ ({Position})]"
        End Function
    End Class

    ''' <summary>
    ''' {.
    ''' </summary>
    ''' <remarks>
    ''' Nothing happens to the string value, so this class is at least 99%
    ''' genetically similar to <see cref="Leaf"/>.
    ''' </remarks>
    Public NotInheritable Class LeftBraceLeaf : Inherits Leaf
        ''' <summary>
        ''' Initialises a new <see cref="LeftBracketLeaf"/> directly from a <see cref="Token"/>.
        ''' </summary>
        ''' <param name="old">The original token.</param>
        Public Sub New(old As Token)
            MyBase.New(old)
        End Sub

        ''' <summary>
        ''' Returns the string representation of this leaf.
        ''' </summary>
        ''' <returns>A string representation in the syntax <c>[Left brace @ &lt;(&lt;<see cref="Line"/>&gt;,&lt;<see cref="Column"/>&gt;)&gt;]</c></returns>
        Public Overrides Function ToString() As String
            Return $"[Left brace @ ({Position})]"
        End Function
    End Class

    ''' <summary>
    ''' }.
    ''' </summary>
    ''' <remarks>
    ''' Nothing happens to the string value, so this class is at least 99%
    ''' genetically similar to <see cref="Leaf"/>.
    ''' </remarks>
    Public NotInheritable Class RightBraceLeaf : Inherits Leaf
        ''' <summary>
        ''' Initialises a new <see cref="RightBracketLeaf"/> directly from a <see cref="Token"/>.
        ''' </summary>
        ''' <param name="old">The original token.</param>
        Public Sub New(old As Token)
            MyBase.New(old)
        End Sub

        ''' <summary>
        ''' Returns the string representation of this leaf.
        ''' </summary>
        ''' <returns>A string representation in the syntax <c>[Right brace @ &lt;(&lt;<see cref="Line"/>&gt;,&lt;<see cref="Column"/>&gt;)&gt;]</c></returns>
        Public Overrides Function ToString() As String
            Return $"[Right brace @ ({Position})]"
        End Function
    End Class
#End Region

    ''' <summary>
    ''' An end-of-file leaf.
    ''' </summary>
    ''' <remarks>
    ''' Nothing happens to the string value, so this class is at least 99%
    ''' genetically similar to <see cref="Leaf"/>.
    ''' </remarks>
    Public NotInheritable Class EndLeaf : Inherits Leaf
        ''' <summary>
        ''' Initialises a new <see cref="EndLeaf"/> directly from a <see cref="Token"/>.
        ''' </summary>
        ''' <param name="old">The original token.</param>
        Public Sub New(old As Token)
            MyBase.New(old)
        End Sub

        ''' <summary>
        ''' Returns the string representation of this leaf.
        ''' </summary>
        ''' <returns>A string representation in the syntax <c>[END OF FILE @ &lt;(&lt;<see cref="Line"/>&gt;,&lt;<see cref="Column"/>&gt;)&gt;]</c></returns>
        Public Overrides Function ToString() As String
            Return $"[END OF FILE @ ({Position})]"
        End Function
    End Class

    ''' <summary>
    ''' An identifier leaf.
    ''' </summary>
    Public NotInheritable Class IdentifierLeaf : Inherits Leaf
        ''' <summary>
        ''' Initialises a new <see cref="IdentifierLeaf"/> directly from a <see cref="Token"/>.
        ''' </summary>
        ''' <param name="old">The original token.</param>
        Public Sub New(old As Token)
            MyBase.New(old)
            Value = old.Value
        End Sub

        ''' <summary>
        ''' The symbol name (or identifier).
        ''' </summary>
        ''' <returns>The attached identifier.</returns>
        Public Shadows Property Value As String

        ''' <summary>
        ''' Returns the string representation of this leaf.
        ''' </summary>
        ''' <returns>A string representation in the syntax <c>[Identifier to <see cref="Value"/> @ &lt;(&lt;<see cref="Line"/>&gt;,&lt;<see cref="Column"/>&gt;)&gt;]</c></returns>
        Public Overrides Function ToString() As String
            Return $"[Identifier to {Value} @ ({Position})]"
        End Function
    End Class

    ''' <summary>
    ''' A string leaf.
    ''' </summary>
    ''' <remarks>
    ''' Nothing happens to the string value, so this class is at least 99%
    ''' genetically similar to <see cref="Leaf"/>.
    ''' </remarks>
    Public NotInheritable Class StringLeaf : Inherits Leaf : Implements IValueLeaf
        ''' <summary>
        ''' Initialises a new <see cref="StringLeaf"/> directly from a <see cref="Token"/>.
        ''' Nothing happens, so this class is at least 99% genetically similar to <see cref="Leaf"/>.
        ''' </summary>
        ''' <param name="old">The original token.</param>
        Public Sub New(old As Token)
            MyBase.New(old)
        End Sub

        ''' <summary>
        ''' Returns the string representation of this leaf.
        ''' </summary>
        ''' <returns>A string representation in the syntax <c>[&quot;<see cref="Value"/>&quot; @ &lt;(&lt;<see cref="Line"/>&gt;,&lt;<see cref="Column"/>&gt;)&gt;]</c></returns>
        Public Overrides Function ToString() As String
            Return $"[""{Value}"" @ ({Position})]"
        End Function
    End Class

    ''' <summary>
    ''' A keyword leaf.
    ''' </summary>
    Public NotInheritable Class KeywordLeaf : Inherits Leaf
        ''' <summary>
        ''' Initialises a new <see cref="KeywordLeaf"/> directly from a <see cref="Token"/>.
        ''' </summary>
        ''' <param name="old">The original token.</param>
        Public Sub New(old As Token)
            MyBase.New(old)
            Type = old.Unbox.Key
        End Sub

        ''' <summary>
        ''' The type of keyword this leaf is.
        ''' </summary>
        ''' <returns>
        ''' The keyword type. If this is 0, or the parse operation in <see cref="KeywordLeaf.New(Token)"/>
        ''' threw an <see cref="FormatException"/>, this could mean an invalid operation by the
        ''' interpreter had happened and must be reported forthwith as keywords are found immediately during
        ''' lexical analysis in <see cref="Lexer.NextLeaf()"/>. All regular keyword types are &gt; 0, whereas
        ''' literal keywords (like &quot;true&quot; or &quot;false&quot;) are &lt; -99.
        ''' </returns>
        Public Property Type As KeywordTokenType

        ''' <summary>
        ''' Returns the string representation of this leaf.
        ''' </summary>
        ''' <returns>A string representation in the syntax <c>[<see cref="Type"/> Keyword @ &lt;(&lt;<see cref="Line"/>&gt;,&lt;<see cref="Column"/>&gt;)&gt;]</c></returns>
        Public Overrides Function ToString() As String
            Return $"[{[Enum].GetName(Type)} Keyword @ ({Position})]"
        End Function
    End Class

    ''' <summary>
    ''' An operator keyword leaf.
    ''' </summary>
    Public NotInheritable Class OperatorLeaf : Inherits Leaf
        ''' <summary>
        ''' Initialises a new <see cref="KeywordLeaf"/> directly from a <see cref="Token"/>.
        ''' </summary>
        ''' <param name="old">The original token.</param>
        Public Sub New(old As Token)
            MyBase.New(old)
            Value = old.Unbox.Value
            Type = old.Unbox.Key
        End Sub

        ''' <summary>
        ''' The operator itself.
        ''' </summary>
        ''' <returns>The operator itself.</returns>
        Public Shadows Property Value As String

        ''' <summary>
        ''' The type of keyword this leaf is.
        ''' </summary>
        ''' <returns>
        ''' The keyword type. If this is 0, or the parse operation in <see cref="KeywordLeaf.New(Token)"/>
        ''' threw an <see cref="FormatException"/>, this could mean an invalid operation by the
        ''' interpreter had happened and must be reported forthwith as keywords are found immediately during
        ''' lexical analysis in <see cref="Lexer.NextLeaf()"/>.
        ''' </returns>
        Public Property Type As OperatorTokenType

        ''' <summary>
        ''' The precedence level for this operator.
        ''' </summary>
        ''' <returns>A level that ranges from 0 to 5, with 0 being the least significant.</returns>
        Public Property Level As Integer

        ''' <summary>
        ''' Returns the string representation of this leaf.
        ''' </summary>
        ''' <returns>A string representation in the syntax <c>[<see cref="Type"/> Operator @ &lt;(&lt;<see cref="Line"/>&gt;,&lt;<see cref="Column"/>&gt;)&gt;]</c></returns>
        Public Overrides Function ToString() As String
            Return $"[{[Enum].GetName(Type)} Operator @ ({Position})]"
        End Function
    End Class

    ''' <summary>
    ''' The null literal. (nothing)
    ''' </summary>
    Public NotInheritable Class NothingLeaf : Inherits Leaf : Implements IValueLeaf
        Public Sub New(old As Token)
            MyBase.New(old)
        End Sub

        Public Overrides Function ToString() As String
            Return $"[Nothing @ ({Position})]"
        End Function
    End Class

    ''' <summary>
    ''' The forgiven null literal. (void; <c>null!</c> in C#)
    ''' </summary>
    Public NotInheritable Class VoidLeaf : Inherits Leaf : Implements IValueLeaf
        Public Sub New(old As Token)
            MyBase.New(old)
        End Sub

        Public Overrides Function ToString() As String
            Return $"[Void @ ({Position})]"
        End Function
    End Class

#Region "Numeral Leaves"
    ''' <summary>
    ''' The generic TryParse delegation for <see cref="NumeralLeaf(Of T)"/>.
    ''' </summary>
    ''' <typeparam name="T"></typeparam>
    ''' <param name="s"></param>
    ''' <param name="result"></param>
    ''' <returns><see langword="True"/> if successful; otherwise, <see langword="False"/>.</returns>
    Public Delegate Function TryParseDelegate(Of T)(s As String, ByRef result As T) As Boolean

    ''' <summary>
    ''' A scalar leaf.
    ''' </summary>
    ''' <remarks>
    ''' In its simplest definition, scalar Leafs are any Leaf that requires validation in formatting,
    ''' which are usually just the integral and floating-point types, but in this context also includes
    ''' Boolean values like True, False and Kleenean value Maybe.
    ''' </remarks>
    ''' <typeparam name="T"></typeparam>
    Public MustInherit Class ScalarLeaf : Inherits Leaf : Implements IValueLeaf
        ''' <summary>
        ''' Initialises a new <see cref="ScalarLeaf"/> directly from a <see cref="Token"/>.
        ''' </summary>
        ''' <param name="old">The original token.</param>
        Protected Sub New(old As Token)
            MyBase.New(old)
        End Sub

        ''' <summary>
        ''' Whether the numeral is a valid number or not according to the type specified.
        ''' </summary>
        ''' <returns><see langword="True"/> if it succeeded, otherwise, <see langword="False"/>.</returns>
        Public Property Success As Boolean

        ''' <summary>
        ''' The formal name of this instance.
        ''' </summary>
        ''' <returns>The formal name of this instance.</returns>
        Public MustOverride ReadOnly Property Name As String

        ''' <summary>
        ''' Whether the value of this leaf resolves to constant 0.
        ''' </summary>
        ''' <returns><see langword="True"/> if = 0, otherwise, <see langword="False"/>.</returns>
        Public Overridable ReadOnly Property IsZero As Boolean
            Get
                Return False
            End Get
        End Property
    End Class

    ''' <summary>
    ''' A numerical leaf. (Generalisation)
    ''' </summary>
    ''' <remarks>
    ''' In its simplest definition, "numeral" Leafs are any Leaf that requires validation in formatting,
    ''' which are usually just the integral and floating-point types, but in this context also includes
    ''' Boolean values like True, False and Kleenean value Maybe.
    ''' </remarks>
    ''' <typeparam name="T"></typeparam>
    Public MustInherit Class NumeralLeaf(Of T As Structure) : Inherits ScalarLeaf
        ''' <summary>
        ''' Initialises a new <see cref="NumeralLeaf(Of T)"/> directly from a <see cref="Token"/>.
        ''' </summary>
        ''' <param name="old">The original token.</param>
        Protected Sub New(old As Token, parser As TryParseDelegate(Of T))
            MyBase.New(old) : Dim temp As T
            Success = parser(old.Value, temp)
            Value = temp
        End Sub

        ''' <summary>
        ''' The numeric value.
        ''' </summary>
        ''' <returns>The attached numeric value.</returns>
        Public Shadows Property Value As T

        ''' <summary>
        ''' The size of this object in bytes.
        ''' </summary>
        ''' <returns>The size of this object in bytes.</returns>
        Public MustOverride ReadOnly Property Size As Integer

        ''' <summary>
        ''' Returns the string representation of this leaf.
        ''' </summary>
        ''' <returns>A string representation in the syntax <c>[Boolean « <see cref="Value"/> » @ &lt;(&lt;<see cref="Line"/>&gt;,&lt;<see cref="Column"/>&gt;)&gt;]</c></returns>
        Public Overrides Function ToString() As String
            Return $"[{GetType(T).Name} « {Value} » @ ({Position})]"
        End Function

        Public Overrides ReadOnly Property IsZero As Boolean
            Get
                Return Success AndAlso EqualityComparer(Of T).Default.Equals(Value, Nothing)
            End Get
        End Property
    End Class

    ''' <summary>
    ''' A Boolean (True, False) leaf. 
    ''' </summary>
    Public NotInheritable Class BooleanLeaf : Inherits NumeralLeaf(Of Boolean) : Implements IBooleanNode
        ''' <summary>
        ''' Initialises a new <see cref="BooleanLeaf"/> directly from a <see cref="Token"/>.
        ''' </summary>
        ''' <param name="old">The original token.</param>
        Public Sub New(old As Token)
            MyBase.New(old, AddressOf Boolean.TryParse)
        End Sub

        ''' <summary>
        ''' Sees if a numeral can generate a new <see cref="BooleanLeaf"/>.
        ''' </summary>
        ''' <param name="input">The input <see cref="Token"/>.</param>
        ''' <param name="result">The outcome.</param>
        ''' <returns><see langword="True"/> if successful, otherwise, <see langword="False"/>.</returns>
        Public Shared Function TryMake(input As Token, ByRef result As BooleanLeaf) As Boolean
            result = New BooleanLeaf(input) : Return result.Success
        End Function

        Public Overrides ReadOnly Property Name As String
            Get
                Return "boolean"
            End Get
        End Property

        Public Overrides ReadOnly Property Size As Integer
            Get
                Return 1
            End Get
        End Property
    End Class

    ''' <summary>
    ''' A Kleenean (Yes, Maybe, No) leaf. 
    ''' </summary>
    Public NotInheritable Class KleeneanLeaf : Inherits NumeralLeaf(Of Kleenean) : Implements IBooleanNode
        ''' <summary>
        ''' Initialises a new <see cref="KleeneanLeaf"/> directly from a <see cref="Token"/>.
        ''' </summary>
        ''' <param name="old">The original token.</param>
        Public Sub New(old As Token)
            MyBase.New(old, AddressOf Kleenean.TryParse)
        End Sub

        ''' <summary>
        ''' Sees if a numeral can generate a new <see cref="KleeneanLeaf"/>.
        ''' </summary>
        ''' <param name="input">The input <see cref="Token"/>.</param>
        ''' <param name="result">The outcome.</param>
        ''' <returns><see langword="True"/> if successful, otherwise, <see langword="False"/>.</returns>
        Public Shared Function TryMake(input As Token, ByRef result As KleeneanLeaf) As Boolean
            result = New KleeneanLeaf(input) : Return result.Success
        End Function

        Public Overrides ReadOnly Property Name As String
            Get
                Return "kleenean"
            End Get
        End Property

        Public Overrides ReadOnly Property Size As Integer
            Get
                Return 1
            End Get
        End Property
    End Class

    ''' <summary>
    ''' An 8-bit unsigned integer (0 to 2^8-1) leaf.
    ''' </summary>
    Public NotInheritable Class Int8Leaf : Inherits NumeralLeaf(Of Byte)
        ''' <summary>
        ''' Initialises a new <see cref="Int8Leaf"/> directly from a <see cref="Token"/>.
        ''' </summary>
        ''' <param name="old">The original token.</param>
        Public Sub New(old As Token)
            MyBase.New(old, AddressOf Byte.TryParse)
        End Sub
        ''' <summary>
        ''' Sees if a numeral can generate a new <see cref="Int8Leaf"/>.
        ''' </summary>
        ''' <param name="input">The input <see cref="Token"/>.</param>
        ''' <param name="result">The outcome.</param>
        ''' <returns><see langword="True"/> if successful, otherwise, <see langword="False"/>.</returns>
        Public Shared Function TryMake(input As Token, ByRef result As Int8Leaf) As Boolean
            result = New Int8Leaf(input) : Return result.Success
        End Function
        Public Overrides ReadOnly Property Name As String
            Get
                Return "byte"
            End Get
        End Property

        Public Overrides ReadOnly Property Size As Integer
            Get
                Return 1
            End Get
        End Property
    End Class

    ''' <summary>
    ''' An 8-bit signed integer (-2^8 to 2^7-1) leaf.
    ''' </summary>
    Public NotInheritable Class SignedInt8Leaf : Inherits NumeralLeaf(Of SByte)
        ''' <summary>
        ''' Initialises a new <see cref="SignedInt8Leaf"/> directly from a <see cref="Token"/>.
        ''' </summary>
        ''' <param name="old">The original token.</param>
        Public Sub New(old As Token)
            MyBase.New(old, AddressOf SByte.TryParse)
        End Sub

        ''' <summary>
        ''' Sees if a numeral can generate a new <see cref="SignedInt8Leaf"/>.
        ''' </summary>
        ''' <param name="input">The input <see cref="Token"/>.</param>
        ''' <param name="result">The outcome.</param>
        ''' <returns><see langword="True"/> if successful, otherwise, <see langword="False"/>.</returns>
        Public Shared Function TryMake(input As Token, ByRef result As SignedInt8Leaf) As Boolean
            result = New SignedInt8Leaf(input) : Return result.Success
        End Function
        Public Overrides ReadOnly Property Name As String
            Get
                Return "signed byte"
            End Get
        End Property

        Public Overrides ReadOnly Property Size As Integer
            Get
                Return 1
            End Get
        End Property
    End Class

    ''' <summary>
    ''' A 16-bit unsigned integer (0 to 2^16-1) leaf.
    ''' </summary>
    Public NotInheritable Class Int16Leaf : Inherits NumeralLeaf(Of UShort)
        ''' <summary>
        ''' Initialises a new <see cref="Int16Leaf"/> directly from a <see cref="Token"/>.
        ''' </summary>
        ''' <param name="old">The original token.</param>
        Public Sub New(old As Token)
            MyBase.New(old, AddressOf UShort.TryParse)
        End Sub

        ''' <summary>
        ''' Sees if a numeral can generate a new <see cref="Int16Leaf"/>.
        ''' </summary>
        ''' <param name="input">The input <see cref="Token"/>.</param>
        ''' <param name="result">The outcome.</param>
        ''' <returns><see langword="True"/> if successful, otherwise, <see langword="False"/>.</returns>
        Public Shared Function TryMake(input As Token, ByRef result As Int16Leaf) As Boolean
            result = New Int16Leaf(input) : Return result.Success
        End Function
        Public Overrides ReadOnly Property Name As String
            Get
                Return "half word or short integer"
            End Get
        End Property

        Public Overrides ReadOnly Property Size As Integer
            Get
                Return 2
            End Get
        End Property
    End Class

    ''' <summary>
    ''' A 16-bit signed integer (-2^16 to 2^15-1) leaf.
    ''' </summary>
    Public NotInheritable Class SignedInt16Leaf : Inherits NumeralLeaf(Of Short)
        ''' <summary>
        ''' Initialises a new <see cref="SignedInt16Leaf"/> directly from a <see cref="Token"/>.
        ''' </summary>
        ''' <param name="old">The original token.</param>
        Public Sub New(old As Token)
            MyBase.New(old, AddressOf Short.TryParse)
        End Sub

        ''' <summary>
        ''' Sees if a numeral can generate a new <see cref="SignedInt16Leaf"/>.
        ''' </summary>
        ''' <param name="input">The input <see cref="Token"/>.</param>
        ''' <param name="result">The outcome.</param>
        ''' <returns><see langword="True"/> if successful, otherwise, <see langword="False"/>.</returns>
        Public Shared Function TryMake(input As Token, ByRef result As SignedInt16Leaf) As Boolean
            result = New SignedInt16Leaf(input) : Return result.Success
        End Function
        Public Overrides ReadOnly Property Name As String
            Get
                Return "signed half word or short integer"
            End Get
        End Property

        Public Overrides ReadOnly Property Size As Integer
            Get
                Return 2
            End Get
        End Property
    End Class

    ''' <summary>
    ''' A 16-bit Unicode character literal leaf.
    ''' </summary>
    Public NotInheritable Class CharLeaf : Inherits NumeralLeaf(Of Char)
        ''' <summary>
        ''' Initialises a new <see cref="CharLeaf"/> directly from a <see cref="Token"/>.
        ''' </summary>
        ''' <param name="old">The original token.</param>
        Public Sub New(old As Token)
            MyBase.New(old, AddressOf Char.TryParse)
        End Sub

        ''' <summary>
        ''' Sees if a numeral can generate a new <see cref="CharLeaf"/>.
        ''' </summary>
        ''' <param name="input">The input <see cref="Token"/>.</param>
        ''' <param name="result">The outcome.</param>
        ''' <returns><see langword="True"/> if successful, otherwise, <see langword="False"/>.</returns>
        Public Shared Function TryMake(input As Token, ByRef result As CharLeaf) As Boolean
            result = New CharLeaf(input) : Return result.Success
        End Function

        ''' <summary>
        ''' Returns the string representation of this leaf.
        ''' </summary>
        ''' <returns>A string representation in the syntax <c>['<see cref="Value"/>' @ &lt;(&lt;<see cref="Line"/>&gt;,&lt;<see cref="Column"/>&gt;)&gt;]</c></returns>
        Public Overrides Function ToString() As String
            Return $"['{Value}' @ ({Position})]"
        End Function

        Public Overrides ReadOnly Property Name As String
            Get
                Return "character"
            End Get
        End Property

        Public Overrides ReadOnly Property Size As Integer
            Get
                Return 2
            End Get
        End Property
    End Class

    ''' <summary>
    ''' A 32-bit unsigned integer (0 to 2^32-1) leaf.
    ''' </summary>
    Public NotInheritable Class Int32Leaf : Inherits NumeralLeaf(Of UInteger)
        ''' <summary>
        ''' Initialises a new <see cref="Int32Leaf"/> directly from a <see cref="Token"/>.
        ''' </summary>
        ''' <param name="old">The original token.</param>
        Public Sub New(old As Token)
            MyBase.New(old, AddressOf UInteger.TryParse)
        End Sub

        ''' <summary>
        ''' Sees if a numeral can generate a new <see cref="Int32Leaf"/>.
        ''' </summary>
        ''' <param name="input">The input <see cref="Token"/>.</param>
        ''' <param name="result">The outcome.</param>
        ''' <returns><see langword="True"/> if successful, otherwise, <see langword="False"/>.</returns>
        Public Shared Function TryMake(input As Token, ByRef result As Int32Leaf) As Boolean
            result = New Int32Leaf(input) : Return result.Success
        End Function

        Public Overrides ReadOnly Property Name As String
            Get
                Return "word or integer"
            End Get
        End Property

        Public Overrides ReadOnly Property Size As Integer
            Get
                Return 4
            End Get
        End Property
    End Class

    ''' <summary>
    ''' A 32-bit signed integer (-2^31 to 2^31-1) leaf.
    ''' </summary>
    Public NotInheritable Class SignedInt32Leaf : Inherits NumeralLeaf(Of Integer)
        ''' <summary>
        ''' Initialises a new <see cref="SignedInt32Leaf"/> directly from a <see cref="Token"/>.
        ''' </summary>
        ''' <param name="old">The original token.</param>
        Public Sub New(old As Token)
            MyBase.New(old, AddressOf Integer.TryParse)
        End Sub

        ''' <summary>
        ''' Sees if a numeral can generate a new <see cref="SignedInt32Leaf"/>.
        ''' </summary>
        ''' <param name="input">The input <see cref="Token"/>.</param>
        ''' <param name="result">The outcome.</param>
        ''' <returns><see langword="True"/> if successful, otherwise, <see langword="False"/>.</returns>
        Public Shared Function TryMake(input As Token, ByRef result As SignedInt32Leaf) As Boolean
            result = New SignedInt32Leaf(input) : Return result.Success
        End Function

        Public Overrides ReadOnly Property Name As String
            Get
                Return "signed word or integer"
            End Get
        End Property
        Public Overrides ReadOnly Property Size As Integer
            Get
                Return 4
            End Get
        End Property
    End Class

    ''' <summary>
    ''' A 64-bit unsigned integer (0 to 2^64-1) leaf.
    ''' </summary>
    Public NotInheritable Class Int64Leaf : Inherits NumeralLeaf(Of ULong)
        ''' <summary>
        ''' Initialises a new <see cref="Int64Leaf"/> directly from a <see cref="Token"/>.
        ''' </summary>
        ''' <param name="old">The original token.</param>
        Public Sub New(old As Token)
            MyBase.New(old, AddressOf ULong.TryParse)
        End Sub

        ''' <summary>
        ''' Sees if a numeral can generate a new <see cref="Int64Leaf"/>.
        ''' </summary>
        ''' <param name="input">The input <see cref="Token"/>.</param>
        ''' <param name="result">The outcome.</param>
        ''' <returns><see langword="True"/> if successful, otherwise, <see langword="False"/>.</returns>
        Public Shared Function TryMake(input As Token, ByRef result As Int64Leaf) As Boolean
            result = New Int64Leaf(input) : Return result.Success
        End Function

        Public Overrides ReadOnly Property Name As String
            Get
                Return "double word or long integer"
            End Get
        End Property

        Public Overrides ReadOnly Property Size As Integer
            Get
                Return 8
            End Get
        End Property
    End Class

    ''' <summary>
    ''' A 64-bit signed integer (-2^64 to 2^63-1) leaf.
    ''' </summary>
    Public NotInheritable Class SignedInt64Leaf : Inherits NumeralLeaf(Of Long)
        ''' <summary>
        ''' Initialises a new <see cref="SignedInt64Leaf"/> directly from a <see cref="Token"/>.
        ''' </summary>
        ''' <param name="old">The original token.</param>
        Public Sub New(old As Token)
            MyBase.New(old, AddressOf Long.TryParse)
        End Sub

        ''' <summary>
        ''' Sees if a numeral can generate a new <see cref="SignedInt64Leaf"/>.
        ''' </summary>
        ''' <param name="input">The input <see cref="Token"/>.</param>
        ''' <param name="result">The outcome.</param>
        ''' <returns><see langword="True"/> if successful, otherwise, <see langword="False"/>.</returns>
        Public Shared Function TryMake(input As Token, ByRef result As SignedInt64Leaf) As Boolean
            result = New SignedInt64Leaf(input) : Return result.Success
        End Function

        Public Overrides ReadOnly Property Name As String
            Get
                Return "signed double word or long integer"
            End Get
        End Property

        Public Overrides ReadOnly Property Size As Integer
            Get
                Return 8
            End Get
        End Property
    End Class

    ''' <summary>
    ''' A 128-bit unsigned integer (0 to 2^128-1) leaf.
    ''' </summary>
    Public NotInheritable Class Int128Leaf : Inherits NumeralLeaf(Of UInt128)
        ''' <summary>
        ''' Initialises a new <see cref="Int128Leaf"/> directly from a <see cref="Token"/>.
        ''' </summary>
        ''' <param name="old">The original token.</param>
        Public Sub New(old As Token)
            MyBase.New(old, AddressOf UInt128.TryParse)
        End Sub

        ''' <summary>
        ''' The integer value.
        ''' </summary>
        ''' <returns>The attached integer value.</returns>
        Public Shadows Property Value As UInt128

        ''' <summary>
        ''' Sees if a numeral can generate a new <see cref="Int128Leaf"/>.
        ''' </summary>
        ''' <param name="input">The input <see cref="Token"/>.</param>
        ''' <param name="result">The outcome.</param>
        ''' <returns><see langword="True"/> if successful, otherwise, <see langword="False"/>.</returns>
        Public Shared Function TryMake(input As Token, ByRef result As Int128Leaf) As Boolean
            result = New Int128Leaf(input) : Return result.Success
        End Function

        Public Overrides ReadOnly Property Name As String
            Get
                Return "quadruple word or long long integer"
            End Get
        End Property

        Public Overrides ReadOnly Property Size As Integer
            Get
                Return 16
            End Get
        End Property
    End Class

    ''' <summary>
    ''' A 128-bit signed integer (-2^128 to 2^127-1) leaf.
    ''' </summary>
    Public NotInheritable Class SignedInt128Leaf : Inherits NumeralLeaf(Of Int128)
        ''' <summary>
        ''' Initialises a new <see cref="SignedInt128Leaf"/> directly from a <see cref="Token"/>.
        ''' </summary>
        ''' <param name="old">The original token.</param>
        Public Sub New(old As Token)
            MyBase.New(old, AddressOf Int128.TryParse)
        End Sub

        ''' <summary>
        ''' Sees if a numeral can generate a new <see cref="SignedInt128Leaf"/>.
        ''' </summary>
        ''' <param name="input">The input <see cref="Token"/>.</param>
        ''' <param name="result">The outcome.</param>
        ''' <returns><see langword="True"/> if successful, otherwise, <see langword="False"/>.</returns>
        Public Shared Function TryMake(input As Token, ByRef result As SignedInt128Leaf) As Boolean
            result = New SignedInt128Leaf(input) : Return result.Success
        End Function

        Public Overrides ReadOnly Property Name As String
            Get
                Return "signed quadruple word or long long integer"
            End Get
        End Property

        Public Overrides ReadOnly Property Size As Integer
            Get
                Return 16
            End Get
        End Property
    End Class

    ''' <summary>
    ''' A 16-bit floating-point (5 bits exponent, 11 bits mantissa) leaf.
    ''' </summary>
    Public NotInheritable Class HalfLeaf : Inherits NumeralLeaf(Of Half)
        ''' <summary>
        ''' Initialises a new <see cref="HalfLeaf"/> directly from a <see cref="Token"/>.
        ''' </summary>
        ''' <param name="old">The original token.</param>
        Public Sub New(old As Token)
            MyBase.New(old, AddressOf Half.TryParse)
        End Sub

        ''' <summary>
        ''' Sees if a numeral can generate a new <see cref="HalfLeaf"/>.
        ''' </summary>
        ''' <param name="input">The input <see cref="Token"/>.</param>
        ''' <param name="result">The outcome.</param>
        ''' <returns><see langword="True"/> if successful, otherwise, <see langword="False"/>.</returns>
        Public Shared Function TryMake(input As Token, ByRef result As HalfLeaf) As Boolean
            result = New HalfLeaf(input) : Return result.Success
        End Function

        Public Overrides ReadOnly Property Name As String
            Get
                Return "half-precision floating-point number"
            End Get
        End Property

        Public Overrides ReadOnly Property Size As Integer
            Get
                Return 2
            End Get
        End Property
    End Class

    ''' <summary>
    ''' A 32-bit floating-point (8 bits exponent, 24 bits mantissa) leaf.
    ''' </summary>
    Public NotInheritable Class SingleLeaf : Inherits NumeralLeaf(Of Single)
        ''' <summary>
        ''' Initialises a new <see cref="SingleLeaf"/> directly from a <see cref="Token"/>.
        ''' </summary>
        ''' <param name="old">The original token.</param>
        Public Sub New(old As Token)
            MyBase.New(old, AddressOf Single.TryParse)
        End Sub

        ''' <summary>
        ''' Sees if a numeral can generate a new <see cref="SingleLeaf"/>.
        ''' </summary>
        ''' <param name="input">The input <see cref="Token"/>.</param>
        ''' <param name="result">The outcome.</param>
        ''' <returns><see langword="True"/> if successful, otherwise, <see langword="False"/>.</returns>
        Public Shared Function TryMake(input As Token, ByRef result As SingleLeaf) As Boolean
            result = New SingleLeaf(input) : Return result.Success
        End Function

        Public Overrides ReadOnly Property Name As String
            Get
                Return "single-precision floating-point number"
            End Get
        End Property

        Public Overrides ReadOnly Property Size As Integer
            Get
                Return 4
            End Get
        End Property
    End Class

    ''' <summary>
    ''' A 64-bit floating-point (11 bits exponent, 53 bits mantissa) leaf.
    ''' </summary>
    Public NotInheritable Class DoubleLeaf : Inherits NumeralLeaf(Of Double)
        ''' <summary>
        ''' Initialises a new <see cref="DoubleLeaf"/> directly from a <see cref="Token"/>.
        ''' </summary>
        ''' <param name="old">The original token.</param>
        Public Sub New(old As Token)
            MyBase.New(old, AddressOf Double.TryParse)
        End Sub

        ''' <summary>
        ''' Sees if a numeral can generate a new <see cref="DoubleLeaf"/>.
        ''' </summary>
        ''' <param name="input">The input <see cref="Token"/>.</param>
        ''' <param name="result">The outcome.</param>
        ''' <returns><see langword="True"/> if successful, otherwise, <see langword="False"/>.</returns>
        Public Shared Function TryMake(input As Token, ByRef result As DoubleLeaf) As Boolean
            result = New DoubleLeaf(input) : Return result.Success
        End Function

        Public Overrides ReadOnly Property Name As String
            Get
                Return "double-precision floating-point number"
            End Get
        End Property

        Public Overrides ReadOnly Property Size As Integer
            Get
                Return 8
            End Get
        End Property
    End Class

    ''' <summary>
    ''' A 128-bit Microsoft Decimal type (proprietary exponent format, 96 bit BCD mantissa) leaf.
    ''' </summary>
    Public NotInheritable Class DecimalLeaf : Inherits NumeralLeaf(Of Decimal)
        ''' <summary>
        ''' Initialises a new <see cref="DecimalLeaf"/> directly from a <see cref="Token"/>.
        ''' </summary>
        ''' <param name="old">The original token.</param>
        Public Sub New(old As Token)
            MyBase.New(old, AddressOf Decimal.TryParse)
        End Sub

        ''' <summary>
        ''' Sees if a numeral can generate a new <see cref="DecimalLeaf"/>.
        ''' </summary>
        ''' <param name="input">The input <see cref="Token"/>.</param>
        ''' <param name="result">The outcome.</param>
        ''' <returns><see langword="True"/> if successful, otherwise, <see langword="False"/>.</returns>
        Public Shared Function TryMake(input As Token, ByRef result As DecimalLeaf) As Boolean
            result = New DecimalLeaf(input) : Return result.Success
        End Function

        Public Overrides ReadOnly Property Name As String
            Get
                Return "Microsoft decimal number"
            End Get
        End Property

        Public Overrides ReadOnly Property Size As Integer
            Get
                Return 16
            End Get
        End Property
    End Class
#End Region
End Module