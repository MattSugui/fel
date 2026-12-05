Option Explicit On : Option Compare Text
Imports Fonder.MurasakiUsagi.YayoiCoco.MarthaClient

Partial Public Module Interpreter
    ''' <summary>
    ''' The type of keyword token.
    ''' </summary>
    ''' <remarks>
    ''' All regular keyword types are &gt; 0, whereas literal keywords (like &quot;true&quot; or
    ''' &quot;false&quot;) are &lt; -99. For those &lt; -99, the actual keyword is already their
    ''' name. However, for those &gt; 0, they have a fixed format of <c>XN</c>.
    ''' </remarks>
    Public Enum KeywordTokenType
        REM B: begin: ... end;
        ''' <summary>begin</summary>
        B1 = 1
        ''' <summary>end</summary>
        B2 = 2

        REM C: if x then: ... else-if x then: ... else: ... resume;
        REM C: unless x then: ... or-unless x then: ... else: ... resume;
        ''' <summary>if</summary>
        C1 = 11
        ''' <summary>then</summary>
        C2 = 12
        ''' <summary>else-if</summary>
        C3 = 13
        ''' <summary>else</summary>
        C4 = 14
        ''' <summary>resume</summary>
        C5 = 15
        ''' <summary>unless</summary>
        'C6 = 16
        ''' <summary>or-unless</summary>
        'C7 = 17

        REM L: do while x: ... loop;
        REM L: do until x: ... loop;
        REM L: do: ... loop while x;
        REM L: do: ... loop until x;
        REM L: do: ... loop;
        REM L: while x: ... wend;
        REM L: until x: ... again;
        ''' <summary>do</summary>
        L1 = 21
        ''' <summary>while</summary>
        L2 = 22
        ''' <summary>until</summary>
        L3 = 23
        ''' <summary>loop</summary>
        L4 = 24
        ''' <summary>wend</summary>
        L5 = 25
        ''' <summary>again</summary>
        L6 = 26

        REM F: for x:=a; x > x; x+1: ... next;
        REM F: foreach x in b: ... next;
        REM F: repeat from x to x: ... next;
        ''' <summary>for</summary>
        F1 = 31
        ''' <summary>foreach</summary>
        F2 = 32
        ''' <summary>repeat</summary>
        F3 = 33
        ''' <summary>next</summary>
        F4 = 34

        REM D: let a : b = c;
        REM D: let a : b;
        REM D: let a := b;
        REM D: let a;
        REM D: def a : b = c;
        ''' <summary>let</summary>
        D1 = 41
        ''' <summary>def</summary>
        D2 = 42

        REM A: print a;
        ''' <summary>print</summary>
        A1 = 51

        REM Subtracting the value by 100 will give literals that appear as keywords.

        ''' <summary>True</summary>
        [True] = -101
        ''' <summary>False</summary>
        [False] = -102
        ''' <summary>Yes</summary>
        Yes = -103
        ''' <summary>No</summary>
        No = -104
        ''' <summary>Maybe</summary>
        Maybe = -105
        ''' <summary>nothing</summary>
        [Nothing] = -106
        ''' <summary>void (forgiven null)</summary>
        Void = -107
    End Enum

    ''' <summary>
    ''' The incumbent list of keywords.
    ''' </summary>
    Friend ReadOnly Keywords As New Dictionary(Of String, KeywordTokenType)(StringComparer.OrdinalIgnoreCase) From
    {
        {"begin", KeywordTokenType.B1},
        {"end", KeywordTokenType.B2},
        {"if", KeywordTokenType.C1},
        {"then", KeywordTokenType.C2},
        {"elif", KeywordTokenType.C3},
        {"else", KeywordTokenType.C4},
        {"resume", KeywordTokenType.C5},
        {"do", KeywordTokenType.L1},
        {"while", KeywordTokenType.L2},
        {"until", KeywordTokenType.L3},
        {"loop", KeywordTokenType.L4},
        {"wend", KeywordTokenType.L5},
        {"again", KeywordTokenType.L6},
        {"let", KeywordTokenType.D1},
        {"def", KeywordTokenType.D2},
        {"print", KeywordTokenType.A1},
        {"true", KeywordTokenType.True},
        {"false", KeywordTokenType.False},
        {"yes", KeywordTokenType.Yes},
        {"no", KeywordTokenType.No},
        {"maybe", KeywordTokenType.Maybe},
        {"nothing", KeywordTokenType.Nothing},
        {"void", KeywordTokenType.Void}
    }

    Partial Public Class Parser
#Region "Statement branch types"
        ''' <summary>
        ''' A print statement. (print x;)
        ''' </summary>
        Public NotInheritable Class PrintBranch : Implements IParentNode
            ''' <summary>
            ''' The value.
            ''' </summary>
            Public ReadOnly Property Value As INode

            ''' <summary>
            ''' Initialises a new <see cref="PrintBranch"/>.
            ''' </summary>
            ''' <param name="initialiser">The expression, if any.</param>
            Public Sub New(initialiser As INode)
                Value = initialiser
            End Sub

            Private ReadOnly Property Children As IEnumerable(Of INode) Implements IParentNode.Children
                Get
                    Return New List(Of INode) From {Value}
                End Get
            End Property
        End Class


        ''' <summary>
        ''' A variable declaration. (let x := a; / let x : T = a;)
        ''' </summary>
        Public NotInheritable Class VariableDeclarationBranch : Implements IParentNode
            ''' <summary>
            ''' The name being declared.
            ''' </summary>
            Public ReadOnly Property Identifier As IdentifierLeaf

            ''' <summary>
            ''' The stated type, or <see langword="Nothing"/> if the type is inferred.
            ''' </summary>
            Public ReadOnly Property TypeName As IdentifierLeaf

            ''' <summary>
            ''' The initial value.
            ''' </summary>
            Public ReadOnly Property Initialiser As INode

            ''' <summary>
            ''' Whether the type is inferred from <see cref="Initialiser"/>.
            ''' </summary>
            Public ReadOnly Property HasType As Boolean
                Get
                    Return TypeName IsNot Nothing
                End Get
            End Property

            ''' <summary>
            ''' Whether the declaration contains a default value.
            ''' </summary>
            Public ReadOnly Property HasInitialiser As Boolean
                Get
                    Return Initialiser IsNot Nothing
                End Get
            End Property

            ''' <summary>
            ''' Initialises a new <see cref="VariableDeclarationBranch"/>.
            ''' </summary>
            ''' <param name="identifier">The name of the variable.</param>
            ''' <param name="typeName">The name of the type.</param>
            ''' <param name="initialiser">The expression, if any.</param>
            Public Sub New(identifier As IdentifierLeaf, typeName As IdentifierLeaf, initialiser As INode)
                Me.Identifier = identifier
                Me.TypeName = typeName
                Me.Initialiser = initialiser
            End Sub

            Private ReadOnly Property Children As IEnumerable(Of INode) Implements IParentNode.Children
                Get
                    Dim kids As New List(Of INode) From {Identifier}
                    If TypeName IsNot Nothing Then kids.Add(TypeName)
                    If Initialiser IsNot Nothing Then kids.Add(Initialiser)
                    Return kids
                End Get
            End Property
        End Class

        ''' <summary>
        ''' A constant declaration. (def x : T = a;)
        ''' </summary>
        Public NotInheritable Class ConstDeclarationBranch : Implements IParentNode
            ''' <summary>
            ''' The name being declared.
            ''' </summary>
            Public ReadOnly Property Identifier As IdentifierLeaf

            ''' <summary>
            ''' The stated type. This cannot be <see langword="Nothing"/>.
            ''' </summary>
            Public ReadOnly Property TypeName As IdentifierLeaf

            ''' <summary>
            ''' The initial value.
            ''' </summary>
            Public ReadOnly Property Initialiser As INode

            ''' <summary>
            ''' Initialises a new <see cref="ConstDeclarationBranch"/>.
            ''' </summary>
            ''' <param name="identifier">The name of the variable.</param>
            ''' <param name="typeName">The name of the type.</param>
            ''' <param name="initialiser">The expression, if any.</param>
            Public Sub New(identifier As IdentifierLeaf, typeName As IdentifierLeaf, initialiser As INode)
                Me.Identifier = identifier
                Me.TypeName = typeName
                Me.Initialiser = initialiser
            End Sub

            Private ReadOnly Property Children As IEnumerable(Of INode) Implements IParentNode.Children
                Get
                    Dim kids As New List(Of INode) From {
                        Identifier,
                        TypeName,
                        Initialiser
                    }
                    Return kids
                End Get
            End Property
        End Class


        ''' <summary>
        ''' An if statement. (if a [then]?: ... end;)
        ''' </summary>
        ''' <remarks>
        ''' <c>elif</c> is stored as a nested <see cref="IfStatementBranch"/> in
        ''' <see cref="Alternative"/>; <c>else</c> is stored as a <see cref="BlockBranch"/> there.
        ''' </remarks>
        Public NotInheritable Class IfStatementBranch : Implements IParentNode
            ''' <summary>
            ''' The condition.
            ''' </summary>
            Public ReadOnly Property Condition As INode

            ''' <summary>
            ''' The block that runs when the condition holds.
            ''' </summary>
            Public ReadOnly Property Body As BlockBranch

            ''' <summary>
            ''' What runs otherwise: another <see cref="IfStatementBranch"/> (elif), a
            ''' <see cref="BlockBranch"/> (else), or <see langword="Nothing"/>.
            ''' </summary>
            Public ReadOnly Property Alternative As INode

            ''' <summary>
            ''' Initialises a new <see cref="IfStatementBranch"/>.
            ''' </summary>
            ''' <param name="condition">The condition.</param>
            ''' <param name="body">The block that runs when the condition holds.</param>
            ''' <param name="alternative">The elif/else part, if any.</param>
            Public Sub New(condition As INode, body As BlockBranch, alternative As INode)
                Me.Condition = condition
                Me.Body = body
                Me.Alternative = alternative
            End Sub

            Private ReadOnly Property Children As IEnumerable(Of INode) Implements IParentNode.Children
                Get
                    Dim kids As New List(Of INode) From {Condition, Body}
                    If Alternative IsNot Nothing Then kids.Add(Alternative)
                    Return kids
                End Get
            End Property
        End Class

        ''' <summary>
        ''' A while loop. (do (while|until) x?: ...; loop (while|until) x;)
        ''' </summary>
        Public NotInheritable Class ConditionalLoopBranch : Implements IParentNode
            ''' <summary>
            ''' The condition the loop runs against. If there is no condition, this loop is
            ''' unconditional and will run forever.
            ''' </summary>
            Public ReadOnly Property Condition As INode

            ''' <summary>
            ''' The block that runs as long as the condition holds.
            ''' </summary>
            Public ReadOnly Property Body As BlockBranch

            ''' <summary>
            ''' If <see langword="True"/>, this is an <c>until</c> loop where the loop runs
            ''' as long as <see cref="Condition"/> is false.
            ''' </summary>
            Public ReadOnly Property Negative As Boolean

            ''' <summary>
            ''' If <see langword="True"/>, this is a <c>do while</c> loop where the loop runs
            ''' at least once before checking as <see cref="Condition"/> even if it was false
            ''' to begin with.
            ''' </summary>
            Public ReadOnly Property Postfix As Boolean

            ''' <summary>
            ''' Initialises a new <see cref="ConditionalLoopBranch"/>.
            ''' </summary>
            ''' <param name="condition">The condition.</param>
            ''' <param name="body">The block that runs as long as the condition holds.</param>
            Public Sub New(condition As INode, body As BlockBranch, isUntil As Boolean, testsAfterBody As Boolean)
                Me.Condition = condition : Me.Body = body
                Negative = isUntil : Postfix = testsAfterBody
            End Sub

            Private ReadOnly Property Children As IEnumerable(Of INode) Implements IParentNode.Children
                Get
                    Dim kids As New List(Of INode)
                    If Postfix Then kids.Add(Body)       ' source order
                    If Condition IsNot Nothing Then kids.Add(Condition)
                    If Not Postfix Then kids.Add(Body)
                    Return kids
                End Get
            End Property
        End Class
#End Region

        ''' <summary>
        ''' Print = 'print' ( Identifier | Expression ) ';'
        ''' </summary>
        ''' <param name="inline">
        ''' If true, this is the single statement of an inline 'then'/'else' body, so the ';'
        ''' may be left out when 'elif' or 'else' comes next.
        ''' </param>
        Private Function ParsePrint(Optional inline As Boolean = False) As INode
            _chkstk() : _adv() ' 'def'

            Dim val As INode = ParseExpression()

            If Not (inline AndAlso (IsKeyword(KeywordTokenType.C3) OrElse IsKeyword(KeywordTokenType.C4))) Then ExpectSemicolon()
            Return New PrintBranch(val)
        End Function


        ''' <summary>
        ''' Let = 'let' Identifier [ ( ':=' | ':' [ Identifier ] '=' ) Expression ] ';'
        ''' </summary>
        ''' <param name="inline">
        ''' If true, this is the single statement of an inline 'then'/'else' body, so the ';'
        ''' may be left out when 'elif' or 'else' comes next.
        ''' </param>
        Private Function ParseLet(Optional inline As Boolean = False) As INode
            _chkstk() : _adv() ' 'let'

            If curr.Type <> TokenType.Identifier Then
                errant = curr
                Throw New ExpectedIdentifierNameSyntaxError(curr.Line, curr.Column, Array.Empty(Of String))
            End If
            Dim name As New IdentifierLeaf(curr) : _adv()

            Dim typ As IdentifierLeaf = Nothing, init As INode = Nothing
            If IsOperator(":=") Then
                _adv()                                  ' implicit type, initialiser required
                init = ParseExpression()
            ElseIf IsOperator(":") Then
                _adv()
                If curr.Type = TokenType.Identifier Then
                    typ = New IdentifierLeaf(curr) : _adv()
                ElseIf curr.Type <> TokenType.EqualsSign Then
                    Throw New ExpectedIdentifierTypeSyntaxError(curr.Line, curr.Column, Array.Empty(Of String))
                End If

                If curr.Type = TokenType.EqualsSign Then
                    _adv()
                    init = ParseExpression()
                End If                                  ' else: typed, no initialiser
            End If                                      ' else: bare "let x;"

            If Not (inline AndAlso (IsKeyword(KeywordTokenType.C3) OrElse IsKeyword(KeywordTokenType.C4))) Then ExpectSemicolon()
            Return New VariableDeclarationBranch(name, typ, init)
        End Function

        ''' <summary>
        ''' Def = 'def' Identifier ':' Identifier '=' Expression ';'
        ''' </summary>
        ''' <param name="inline">
        ''' If true, this is the single statement of an inline 'then'/'else' body, so the ';'
        ''' may be left out when 'elif' or 'else' comes next.
        ''' </param>
        Private Function ParseDef(Optional inline As Boolean = False) As INode
            _chkstk() : _adv() ' 'def'

            If curr.Type <> TokenType.Identifier Then
                errant = curr
                Throw New ExpectedIdentifierNameSyntaxError(curr.Line, curr.Column, Array.Empty(Of String))
            End If
            Dim name As New IdentifierLeaf(curr) : _adv()

            Dim typ As IdentifierLeaf = Nothing, init As INode = Nothing
            If IsOperator(":=") Then
                Throw New NotVariableSyntaxError(curr.Line, curr.Column, name.Value)
            ElseIf IsOperator(":") Then
                _adv()
                If curr.Type = TokenType.Identifier Then
                    typ = New IdentifierLeaf(curr) : _adv()
                Else
                    Throw New NotVariableSyntaxError(curr.Line, curr.Column, name.Value)
                End If

                If curr.Type = TokenType.EqualsSign Then
                    _adv()
                    init = ParseExpression()
                Else
                    Throw New ExpectedExpressionSyntaxError(curr.Line, curr.Column, name.Value)
                End If
            End If

            If Not (inline AndAlso (IsKeyword(KeywordTokenType.C3) OrElse IsKeyword(KeywordTokenType.C4))) Then ExpectSemicolon()
            Return New ConstDeclarationBranch(name, typ, init)
        End Function

        ''' <summary>
        ''' If = 'if' Expression Body { 'elif' Expression Body } [ 'else' Body ] [ 'resume' ';' ]
        ''' </summary>
        Private Function ParseIf() As INode
            Dim hasBlock As Boolean = False
            Dim result As IfStatementBranch = ParseIfChain(hasBlock)

            ' the terminator is only needed when some branch is a block; an all-inline chain has
            ' already ended with the ';' of its last statement
            If hasBlock Then
                ExpectCloser(KeywordTokenType.C5, "resume")
                ExpectSemicolon()
            End If
            Return result
        End Function

        ''' <summary>
        ''' Parses 'if'/'elif' Expression ':' Block and whatever follows it, but not the 'end' ';'
        ''' (only the outermost <see cref="ParseIf"/> consumes that, so a whole chain shares one).
        ''' </summary>
        ''' <param name="hasBlock">Set to true if any branch of the chain is in block form.</param>
        Private Function ParseIfChain(ByRef hasBlock As Boolean) As IfStatementBranch
            _chkstk() : _adv() ' 'if' or 'elif'
            Dim cond As INode = ParseExpression()

            Dim body As BlockBranch
            If IsOperator(":") Then
                _adv()
                hasBlock = True
                body = ParseBlock(KeywordTokenType.C3, KeywordTokenType.C4, KeywordTokenType.C5, KeywordTokenType.B2)
            ElseIf IsKeyword(KeywordTokenType.C2) Then
                _adv()
                If IsOperator(":") Then ' 'then:' is just another way to open a block
                    _adv()
                    hasBlock = True
                    body = ParseBlock(KeywordTokenType.C3, KeywordTokenType.C4, KeywordTokenType.C5, KeywordTokenType.B2)
                Else
                    body = ParseInlineBody()
                End If
            Else
                Throw New ExpectedColonSyntaxError(curr.Line, curr.Column, GetKeywordSetName(KeywordTokenType.C1))
            End If

            Dim alternative As INode = Nothing
            If IsKeyword(KeywordTokenType.C3) Then
                alternative = ParseIfChain(hasBlock)
            ElseIf IsKeyword(KeywordTokenType.C4) Then
                _adv()
                If IsOperator(":") Then
                    _adv()
                    hasBlock = True
                    alternative = ParseBlock(KeywordTokenType.C3, KeywordTokenType.C4, KeywordTokenType.C5, KeywordTokenType.B2)
                Else
                    alternative = ParseInlineBody()
                End If
            End If

            Return New IfStatementBranch(cond, body, alternative)
        End Function

        ''' <summary>
        ''' While = 'while' Expression ':' { Statement } 'wend' ';'<br/>
        ''' Until = 'until' Expression ':' { Statement } 'again' ';'
        ''' </summary>
        Private Function ParsePrefabPrefixLoop(isUntil As Boolean, closer As KeywordTokenType, closerText As String) As INode
            _chkstk() : _adv() ' 'while' or 'until'
            Dim cond As INode = ParseExpression()
            ExpectColon(If(isUntil, KeywordTokenType.L3, KeywordTokenType.L2))
            Dim body As BlockBranch = ParseBlock(closer, KeywordTokenType.B2)
            ExpectCloser(closer, closerText)
            ExpectSemicolon()
            Return New ConditionalLoopBranch(cond, body, isUntil, False)
        End Function

        ''' <summary>
        ''' Do = 'do' [ ('while'|'until') Expression ] ':' { Statement } 'loop' [ ('while'|'until') Expression ] ';'
        ''' </summary>
        Private Function ParseDo() As INode
            _chkstk() : _adv() ' 'do'
            Dim cond As INode = Nothing, isUntil As Boolean = False, after As Boolean = False

            If IsKeyword(KeywordTokenType.L2) OrElse IsKeyword(KeywordTokenType.L3) Then
                isUntil = IsKeyword(KeywordTokenType.L3)
                _adv()
                cond = ParseExpression()
            End If
            ExpectColon(KeywordTokenType.L1)
            Dim body As BlockBranch = ParseBlock(KeywordTokenType.L4, KeywordTokenType.B2)
            ExpectCloser(KeywordTokenType.L4, "loop")

            If IsKeyword(KeywordTokenType.L2) OrElse IsKeyword(KeywordTokenType.L3) Then
                ' a loop can test before or after, not both
                If cond IsNot Nothing Then Throw New ConditionAlreadyExistsError(curr.Line, curr.Column, Array.Empty(Of String))
                isUntil = IsKeyword(KeywordTokenType.L3) : after = True
                _adv()
                cond = ParseExpression()
            End If
            ExpectSemicolon()
            Return New ConditionalLoopBranch(cond, body, isUntil, after)
        End Function

        ''' <summary>
        ''' BeginBlock = 'begin' { Statement } 'end'
        ''' </summary>
        Private Function ParseBegin() As BlockBranch
            _chkstk() : _adv()
            ExpectColon(KeywordTokenType.B1)
            Dim body As BlockBranch = ParseBlock(KeywordTokenType.B2)
            ExpectKeyword(KeywordTokenType.B2, "end")
            Return body
        End Function
    End Class
End Module