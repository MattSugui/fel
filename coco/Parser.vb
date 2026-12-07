Option Explicit On
Imports System.Data
Imports System.Text
Imports Fonder.MurasakiUsagi.YayoiCoco.MarthaClient
Imports Fonder.MurasakiUsagi.LilianBunnie.Extensions

Partial Public Module Interpreter
    ''' <summary>
    ''' Common contract between <see cref="IBranch"/> and <see cref="Leaf"/>. A <see cref="Branch"/>
    ''' is anything that sports more branches or leaves (usually operations) whereas <see cref="Leaf"/>s
    ''' are terminals.
    ''' </summary>
    Public Interface INode : End Interface

    ''' <summary>
    ''' The parser logic.
    ''' </summary>
    Partial Public Class Parser
        ''' <summary>
        ''' Initialises a new parser.
        ''' </summary>
        ''' <param name="l">The preexisting <see cref="Lexer"/> singleton.</param>
        Public Sub New(l As Lexer)
            lex = l : curr = lex.NextToken
        End Sub

        ''' <summary>
        ''' The lexer.
        ''' </summary>
        Private ReadOnly lex As Lexer

        ''' <summary>
        ''' The current token.
        ''' </summary>
        Private curr As Token

        ''' <summary>
        ''' A keyword token that caught the interpreter's eye, solely for use with <see cref="Parser.ExpectKeyword(KeywordTokenType, String)"/>.
        ''' </summary>
        Private errant As Token

        ''' <summary>
        ''' Advances to the next token.
        ''' </summary>
        Private Sub _adv()
            curr = lex.NextToken
        End Sub

#Region "Menial bases"
        ''' <summary>
        ''' Common contract between <see cref="UnaryBranch"/>, <see cref="BinaryBranch"/> and
        ''' <see cref="TernaryBranch"/>.
        ''' </summary>
        Public Interface IBranch
            ''' <summary>
            ''' The operator this branch represents.
            ''' </summary>
            ''' <returns>The <see cref="OperatorTokenType"/> that represents this branch's operator.</returns>
            ReadOnly Property Type As OperatorTokenType
        End Interface

        ''' <summary>
        ''' A branch with one child. Commonly used by unary operators.
        ''' </summary>
        Public MustInherit Class UnaryBranch : Implements INode, IBranch
            ''' <summary>
            ''' The left child. 
            ''' </summary>
            ''' <returns>The left child.</returns>
            Public ReadOnly Property Left As INode

            ''' <summary>
            ''' The operator this branch represents.
            ''' </summary>
            ''' <returns>The <see cref="OperatorTokenType"/> that represents this branch's operator.</returns>
            Public MustOverride ReadOnly Property Type As OperatorTokenType Implements IBranch.Type

            ''' <summary>
            ''' Initialises a new <see cref="BinaryBranch"/>.
            ''' </summary>
            ''' <param name="left">The left child.</param>
            Protected Sub New(left As INode)
                Me.Left = left
            End Sub
        End Class

        ''' <summary>
        ''' A branch with two children. This is the most common type of branch available.
        ''' </summary>
        Public MustInherit Class BinaryBranch : Inherits UnaryBranch
            ''' <summary>
            ''' The right child.
            ''' </summary>
            ''' <returns>The right child.</returns>
            Public ReadOnly Property Right As INode

            ''' <summary>
            ''' Initialises a new <see cref="BinaryBranch"/>.
            ''' </summary>
            ''' <param name="left">The left child.</param>
            ''' <param name="right">The right child.</param>
            Protected Sub New(left As INode, right As INode)
                MyBase.New(left)
                Me.Right = right
            End Sub
        End Class

        ''' <summary>
        ''' A branch with three children. Commonly found in ternary If.
        ''' </summary>
        Public MustInherit Class TernaryBranch : Inherits BinaryBranch
            ''' <summary>
            ''' The middle child.
            ''' </summary>
            ''' <remarks>
            ''' Albeit a bit unintuitive, the parser will put the condition of the ternary if here.
            ''' </remarks>
            ''' <returns>The left child.</returns>
            Public ReadOnly Property Middle As INode

            ''' <summary>
            ''' Initialises a new <see cref="BinaryBranch"/>.
            ''' </summary>
            ''' <param name="left">The left child.</param>
            ''' <param name="right">The right child.</param>
            ''' <param name="middle">The middle child.</param>
            Protected Sub New(left As INode, right As INode, middle As INode)
                MyBase.New(left, right)
                Me.Middle = middle
            End Sub
        End Class

        ''' <summary>
        ''' A branch whose target carries an argument list. Found as method invocations, indexers
        ''' and generic/template type defs.
        ''' </summary>
        Public MustInherit Class ArgumentedBranch : Inherits UnaryBranch
            ''' <summary>
            ''' The argument list within the branch.
            ''' </summary>
            ''' <returns>The argument list.</returns>
            Public ReadOnly Property Arguments As IReadOnlyList(Of INode)

            ''' <summary>
            ''' Initialises a new <see cref="ArgumentedBranch"/>.
            ''' </summary>
            ''' <param name="target">The left child.</param>
            ''' <param name="args">The argument list.</param>
            Protected Sub New(target As INode, args As IEnumerable(Of INode))
                MyBase.New(target)
                Arguments = args.ToList()
            End Sub
        End Class

        ''' <summary>
        ''' A branch made of a bracketed item list with no target: tuples, collections, the unit value.
        ''' </summary>
        ''' <remarks>
        ''' The name comes from the fact that an inflorescence is a bunch of flowers packed
        ''' together in a single unit from a node, unlike a solitary flower or fruit. Think
        ''' sunflowers (its &quot;petals&quot; are flowers of their own; therefore a sunflower
        ''' can be thought of as a &quot;collection&quot; of flowers).
        ''' </remarks>
        Public MustInherit Class Inflorescence : Implements INode, IBranch
            ''' <summary>
            ''' The bracketed items.
            ''' </summary>
            ''' <returns>The items, in source order.</returns>
            Public ReadOnly Property Items As IReadOnlyList(Of INode)

            ''' <summary>
            ''' The operator this branch represents.
            ''' </summary>
            ''' <returns>The <see cref="OperatorTokenType"/> that represents this branch's operator.</returns>
            Public MustOverride ReadOnly Property Type As OperatorTokenType Implements IBranch.Type

            ''' <summary>
            ''' Initialises a new <see cref="Inflorescence"/>.
            ''' </summary>
            ''' <param name="items">The bracketed items.</param>
            Protected Sub New(items As IEnumerable(Of INode))
                Me.Items = items.ToList()
            End Sub
        End Class
#End Region
#Region "Atomic parsing"
        ''' <summary>
        ''' Skips to just after the next ';', or stops (without consuming) at EOF or at a keyword that
        ''' closes the enclosing block.
        ''' </summary>
        Private Sub SynchroniseStatement()
            While curr.Type <> TokenType.EOF
                If curr.Type = TokenType.Semicolon Then
                    _advs()
                    Exit Sub
                End If
                If IsKeyword(
                    KeywordTokenType.B2,
                    KeywordTokenType.C3, KeywordTokenType.C4, KeywordTokenType.C5, KeywordTokenType.C7,
                    KeywordTokenType.L4, KeywordTokenType.L5, KeywordTokenType.L6,
                    KeywordTokenType.F4,
                    KeywordTokenType.S2, KeywordTokenType.S3, KeywordTokenType.S4,
                    KeywordTokenType.T2, KeywordTokenType.T3, KeywordTokenType.T4, KeywordTokenType.T5,
                    KeywordTokenType.R2, KeywordTokenType.R4, KeywordTokenType.R6) Then Exit Sub
                _advs()
            End While
        End Sub

        ''' <summary>
        ''' _adv, but a lexer error is recorded instead of escaping from inside a catch handler.
        ''' </summary>
        Private Sub _advs()
            Try
                _adv()
            Catch e As InterpreterError
                'If CompilationMode Then e.Invoke()
                Errors.Add(e)
            End Try
        End Sub

        ''' <summary>
        ''' Consumes a loop's closer. As with 'if', relaxed mode lets 'end' stand in for it;
        ''' strict mode reports it through the grammarian.
        ''' </summary>
        Private Sub ExpectCloser(kind As KeywordTokenType, text As String)
            If Not SelfDocumentingMode AndAlso IsKeyword(KeywordTokenType.B2) Then
                _adv()
            Else
                errant = curr ' lets the grammarian report 'end' as StrictNoEndSyntaxError
                ExpectKeyword(kind, text)
            End If
        End Sub

        ''' <summary>
        ''' Initiates a parse of the source code.
        ''' </summary>
        ''' <returns>A full tree consisting of the entire source code reckoned as leaves and branches.</returns>
        Public Function Parse() As INode
            Dim result As INode
            Try
                result = ParseProgram()
            Catch e As InterpreterError
                'If CompilationMode Then e.Invoke()
                Errors.Add(e)
                Synchronise()               ' to EOF for now; see below
                result = New ErrorLeaf(curr)
            Catch e As OutOfMemoryException
                Dim f As New MemoryExhaustionError(curr.Line, curr.Column, Array.Empty(Of String))
                'If CompilationMode Then f.Invoke()
                Errors.Add(f)
                result = New ErrorLeaf(New Token(TokenType.EOF, "(memory exhausted!!)", curr.Line, curr.Column))
            End Try
            Return result
        End Function
#End Region
#Region "Conveniences"
        ''' <summary>
        ''' Checks to see if the operator token at hand matches the one submitted through
        ''' <paramref name="symbol"/>.
        ''' </summary>
        ''' <param name="symbol">The symbol to check <see cref="curr"/> against.</param>
        ''' <returns><see langword="True"/> if successful; otherwise, <see langword="False"/>.</returns>
        Private Function IsOperator(symbol As String) As Boolean
            Return curr.Type = TokenType.OperatorWord AndAlso
                String.Equals(curr.Unbox.Value, symbol, StringComparison.OrdinalIgnoreCase) AndAlso
                Not suppressed.Contains(symbol)
        End Function

        ''' <summary>
        ''' Throws if <paramref name="node"/> is none of the allowed types.
        ''' </summary>
        Private Shared Sub RequireOperand(node As INode, operand As String, opTok As Token, ParamArray allowed As Type())
            For Each t As Type In allowed
                If t.IsInstanceOfType(node) Then Exit Sub
            Next

            Dim ops As String
            If operand.Equals("a") Then
                ops = "the left operand"
            ElseIf operand.Equals("b") Then
                ops = "the right operand"
            ElseIf operand.Equals("c") Then
                ops = "the middle operand"
            End If

            Dim expected As String = String.Join(" or ", allowed.Select(Function(t) t.Name.FormaliseNameArt(OMISSIONS, exceptions:=EXCEPTIONS, aliases:=ALIASES))).ToLower
            Throw New InvalidOverarchingTypeError(opTok.Line, opTok.Column, GetOperatorInfo(opTok.Unbox.Key).Name.ToSentence(), ops, expected, node.GetType().Name.FormaliseNameArt(omissions:=OMISSIONS, exceptions:=EXCEPTIONS, aliases:=ALIASES).ToLower)
        End Sub

        ''' <summary>
        ''' All the constraints or rules for an operand beyond simply checking for its type.
        ''' </summary>
        Public Enum OperandRule
            ''' <summary>Operand cannot be 0 (used in division)</summary>
            NonZero
        End Enum

        ''' <summary>
        ''' Checks whether this operand breaks any rules.
        ''' </summary>
        ''' <param name="node">The operand.</param>
        ''' <param name="rule">The rule.</param>
        ''' <returns><see langword="True"/> if it does; otherwise, <see langword="False"/>.</returns>
        Private Shared Function BreaksRule(node As INode, rule As OperandRule) As Boolean
            Select Case rule
                Case OperandRule.NonZero
                    Dim s As ScalarLeaf = TryCast(node, ScalarLeaf)
                    Return s IsNot Nothing AndAlso s.IsZero
                Case Else
                    Return False
            End Select
        End Function

        ''' <summary>
        ''' Inquires about an operand's existence.
        ''' </summary>
        ''' <param name="node">The operand.</param>
        ''' <param name="operand">Which operand it is: a | b.</param>
        ''' <param name="opTok">The operand as a token.</param>
        ''' <param name="rule">The rule.</param>
        ''' <param name="soft">If <see langword="True"/>, do not throw; otherwise, it will.
        ''' <see cref="SelfDocumentingMode"/> overrides this.</param>
        Private Shared Sub RequireValue(node As INode, operand As String, opTok As Token,
                                rule As OperandRule, soft As Boolean)
            If Not BreaksRule(node, rule) Then Exit Sub
            Dim who As String = If(operand = "a", "the left operand", If(operand = "b", "the right operand", "the middle operand"))
            Dim opName As String = GetOperatorInfo(opTok.Unbox.Key).Name.ToSentence()

            If soft AndAlso Not SelfDocumentingMode Then
                Warnings.Add(New NonZeroWarning(opTok.Line, opTok.Column, opName, who))
            Else
                Throw New NonZeroError(opTok.Line, opTok.Column, opName, who)
            End If
        End Sub

        ''' <summary>
        ''' Generates a visual tree structure representation of an <see cref="INode"/> for debugging.
        ''' </summary>
        ''' <param name="node">The node to kick off from.</param>
        ''' <param name="indent">Pre-existing indentation.</param>
        ''' <param name="isLast">If this is a leaf, terminate the branch(es) here.</param>
        Friend Shared Function PrintTree(node As INode, Optional indent As String = "", Optional isLast As Boolean = True) As String
            If node Is Nothing Then Return ""

            Dim sb As New StringBuilder()
            Dim marker As String = If(isLast, "└── ", "├── ")

            sb.Append(indent)
            sb.Append(marker)

            ' If it's a leaf node, print its formatted string representation
            If TypeOf node Is Leaf Then
                sb.AppendLine(node.ToString())
            Else
                ' Branch node: print class name
                sb.AppendLine(node.GetType().Name)

                ' Collect children based on exact branch type
                Dim children As New List(Of INode)()

                Select Case True
                    Case TypeOf node Is IParentNode
                        children.AddRange(DirectCast(node, IParentNode).Children)

                    Case TypeOf node Is ArgumentedBranch
                        Dim ab = DirectCast(node, ArgumentedBranch)
                        If ab.Left IsNot Nothing Then children.Add(ab.Left)
                        children.AddRange(ab.Arguments)

                    Case TypeOf node Is Inflorescence
                        children.AddRange(DirectCast(node, Inflorescence).Items)

                    Case TypeOf node Is TernaryBranch
                        Dim tb = DirectCast(node, TernaryBranch)
                        If tb.Left IsNot Nothing Then children.Add(tb.Left)
                        If tb.Middle IsNot Nothing Then children.Add(tb.Middle)
                        If tb.Right IsNot Nothing Then children.Add(tb.Right)

                    Case TypeOf node Is BinaryBranch
                        Dim bb = DirectCast(node, BinaryBranch)
                        If bb.Left IsNot Nothing Then children.Add(bb.Left)
                        If bb.Right IsNot Nothing Then children.Add(bb.Right)

                    Case TypeOf node Is UnaryBranch
                        Dim ub = DirectCast(node, UnaryBranch)
                        If ub.Left IsNot Nothing Then children.Add(ub.Left)
                End Select

                ' Recursively print all child nodes
                Dim childIndent As String = indent & If(isLast, "    ", "│   ")
                For i As Integer = 0 To children.Count - 1
                    Dim childIsLast As Boolean = (i = children.Count - 1)
                    sb.Append(PrintTree(children(i), childIndent, childIsLast))
                Next
            End If

            Return sb.ToString()
        End Function
#End Region
#Region "Statement nodes"
        ''' <summary>
        ''' A node that owns other nodes. Lets <see cref="PrintTree"/> walk statements without
        ''' knowing every concrete class.
        ''' </summary>
        Public Interface IParentNode : Inherits INode
            ''' <summary>
            ''' The child nodes, in source order.
            ''' </summary>
            ReadOnly Property Children As IEnumerable(Of INode)
        End Interface

        ''' <summary>
        ''' A whole source file: a sequence of statements.
        ''' </summary>
        Public NotInheritable Class ProgramBranch : Implements IParentNode
            ''' <summary>
            ''' The top-level statements, in source order.
            ''' </summary>
            Public ReadOnly Property Statements As IReadOnlyList(Of INode)

            ''' <summary>
            ''' Initialises a new <see cref="ProgramBranch"/>.
            ''' </summary>
            ''' <param name="statements">The top-level statements.</param>
            Public Sub New(statements As IEnumerable(Of INode))
                Me.Statements = statements.ToList()
            End Sub

            Private ReadOnly Property Children As IEnumerable(Of INode) Implements IParentNode.Children
                Get
                    Return Statements
                End Get
            End Property
        End Class

        ''' <summary>
        ''' A run of statements, e.g. the body of an <c>if</c>.
        ''' </summary>
        Public NotInheritable Class BlockBranch : Implements IParentNode
            ''' <summary>
            ''' The statements in the block, in source order.
            ''' </summary>
            Public ReadOnly Property Statements As IReadOnlyList(Of INode)

            ''' <summary>
            ''' Initialises a new <see cref="BlockBranch"/>.
            ''' </summary>
            ''' <param name="statements">The statements in the block.</param>
            Public Sub New(statements As IEnumerable(Of INode))
                Me.Statements = statements.ToList()
            End Sub

            Private ReadOnly Property Children As IEnumerable(Of INode) Implements IParentNode.Children
                Get
                    Return Statements
                End Get
            End Property
        End Class

        ''' <summary>
        ''' An expression used as a statement. (a;)
        ''' </summary>
        Public NotInheritable Class ExpressionStatementBranch : Implements IParentNode
            ''' <summary>
            ''' The expression being evaluated.
            ''' </summary>
            Public ReadOnly Property Expression As INode

            ''' <summary>
            ''' Initialises a new <see cref="ExpressionStatementBranch"/>.
            ''' </summary>
            ''' <param name="expression">The expression being evaluated.</param>
            Public Sub New(expression As INode)
                Me.Expression = expression
            End Sub

            Private ReadOnly Property Children As IEnumerable(Of INode) Implements IParentNode.Children
                Get
                    Return {Expression}
                End Get
            End Property
        End Class
#End Region
#Region "General statement parsing"
        ''' <summary>
        ''' Program = { Statement } EOF
        ''' </summary>
        Private Function ParseProgram() As INode
            Dim stmts As New List(Of INode)
            While curr.Type <> TokenType.EOF
                Dim s As INode = TryParseStatement()
                If s IsNot Nothing Then stmts.Add(s)
            End While
            Return New ProgramBranch(stmts)
        End Function

        ''' <summary>
        ''' Statement = ';' | Begin | If | Switch | Do | While | Until | For | Repeat | Try | Hire | Open | Lock
        ''' | Throw | Whenever | Goto | Continue | Exit | End | Pause | Label | Let | Def | Print | Expression ';'
        ''' </summary>
        ''' <param name="inline">
        ''' If true, this is the single statement of an inline 'then'/'else' body, so the ';' of an
        ''' expression statement may be left out when 'elseif', 'elseunless' or 'else' comes next.
        ''' </param>
        ''' <returns>The statement, or <see langword="Nothing"/> for an empty statement.</returns>
        Private Function ParseStatement(Optional inline As Boolean = False) As INode
            If curr.Type = TokenType.Semicolon Then
                _adv()
                Return Nothing
            End If

            ' these statements consume their own terminator, so there is nothing left to check afterwards
            ' (Exitable only keeps track of what 'exit' and 'continue' may escape from)
            If IsKeyword(KeywordTokenType.B1) Then Return Exitable(False, AddressOf ParseBegin)
            If IsKeyword(KeywordTokenType.C1, KeywordTokenType.C6) Then Return ParseIf()
            If IsKeyword(KeywordTokenType.S1) Then Return Exitable(False, AddressOf ParseSwitch)
            If IsKeyword(KeywordTokenType.L1) Then Return Exitable(True, AddressOf ParseDo)
            If IsKeyword(KeywordTokenType.L2) Then Return Exitable(True, Function() ParsePrefabPrefixLoop(False, KeywordTokenType.L5, "wend"))
            If IsKeyword(KeywordTokenType.L3) Then Return Exitable(True, Function() ParsePrefabPrefixLoop(True, KeywordTokenType.L6, "again"))
            If IsKeyword(KeywordTokenType.F1, KeywordTokenType.F2) Then Return Exitable(True, AddressOf ParseFor)
            If IsKeyword(KeywordTokenType.F3) Then Return Exitable(True, AddressOf ParseRepeat)
            If IsKeyword(KeywordTokenType.T1) Then Return Exitable(False, AddressOf ParseTry)
            If IsKeyword(KeywordTokenType.R1) Then Return Exitable(False, AddressOf ParseHire)
            If IsKeyword(KeywordTokenType.R3) Then Return Exitable(False, AddressOf ParseOpen)
            If IsKeyword(KeywordTokenType.R5) Then Return Exitable(False, AddressOf ParseLock)
            If IsKeyword(KeywordTokenType.J1) Then Return ParseThrow(inline)
            If IsKeyword(KeywordTokenType.J2) Then Return ParseWhenever(inline)
            If IsKeyword(KeywordTokenType.J3) Then Return ParseGoto(inline)
            If IsKeyword(KeywordTokenType.J4, KeywordTokenType.J5, KeywordTokenType.J6) Then Return ParseKeywordStatement(CType(curr.Unbox.Key, KeywordTokenType), inline)
            ' a closer that reaches here has no block around it, i.e. at the top level
            If IsKeyword(KeywordTokenType.B2) Then Return ParseKeywordStatement(KeywordTokenType.B2, inline)
            If IsKeyword(KeywordTokenType.S2, KeywordTokenType.S3) Then
                Throw New CaseOutsideSwitchSyntaxError(curr.Line, curr.Column, curr.Unbox.Value)
            End If
            If IsKeyword(KeywordTokenType.D1) Then Return ParseLet(inline)
            If IsKeyword(KeywordTokenType.D2) Then Return ParseDef(inline)
            If IsKeyword(KeywordTokenType.A1) Then Return ParsePrint(inline)

            Dim start As Token = curr
            Dim expr As INode = ParseExpression()

            ' a name followed by 'here' is a label, which no expression statement can be
            If TypeOf expr Is IdentifierLeaf AndAlso IsWord("here") Then
                _adv()
                ExpectStatementEnd(inline)
                Return New LabelBranch(DirectCast(expr, IdentifierLeaf))
            End If

            If Not IsStatementExpression(expr) Then Throw New NotStatementSyntaxError(start.Line, start.Column, Array.Empty(Of String))
            ExpectStatementEnd(inline)

            Return New ExpressionStatementBranch(expr)
        End Function

        ''' <summary>
        ''' Parses one statement; on an error, records it, skips to a safe point and returns an error node.
        ''' </summary>
        Private Function TryParseStatement() As INode
            Dim startLine As Integer = curr.Line, startCol As Integer = curr.Column
            Try
                Return ParseStatement()
            Catch e As InterpreterError
                'If CompilationMode Then e.Invoke()
                Errors.Add(e)
                Dim bad As New ErrorLeaf(curr)

                ' always make progress: if nothing was consumed, step over the offending token
                If curr.Type <> TokenType.EOF AndAlso curr.Line = startLine AndAlso curr.Column = startCol Then _advs()

                SynchroniseStatement()
                Return bad
            End Try
        End Function

        ''' <summary>
        ''' Inline = ';' | If | Expression ( ';' | &lt;next is 'elseif', 'elseunless' or 'else'&gt; )
        ''' </summary>
        ''' <remarks>
        ''' Wrapped in a <see cref="BlockBranch"/> so every body has the same shape (empty for a lone ';').
        ''' </remarks>
        Private Function ParseInlineBody() As BlockBranch
            Dim stmts As New List(Of INode)
            Dim s As INode = ParseStatement(inline:=True)
            If s IsNot Nothing Then stmts.Add(s)
            Return New BlockBranch(stmts)
        End Function

        ''' <summary>
        ''' Block = { Statement }, up to (not including) one of the stop keywords or end of file.
        ''' </summary>
        ''' <param name="stops">The keywords this block's construct ends it with. A terminator that
        ''' belongs to some other construct is not in here, so it reaches the expression parser and
        ''' is reported as an unexpected token.</param>
        Private Function ParseBlock(ParamArray stops As KeywordTokenType()) As BlockBranch
            _chkstk() : Dim stmts As New List(Of INode)
            Do Until curr.Type = TokenType.EOF OrElse stops.Any(Function(k) IsKeyword(k))
                Dim s As INode = TryParseStatement()
                If s IsNot Nothing Then stmts.Add(s)
            Loop
            Return New BlockBranch(stmts)
        End Function

        ''' <summary>
        ''' Checks whether the current token is the given regular keyword.
        ''' </summary>
        ''' <param name="kind">The keyword type to check against.</param>
        ''' <returns><see langword="True"/> if the keyword hits, otherwise, <see langword="False"/>.</returns>
        Private Function IsKeyword(kind As KeywordTokenType) As Boolean
            Return curr.Type = TokenType.Keyword AndAlso curr.Unbox.Key = kind
        End Function

        ''' <summary>
        ''' Checks whether the current token is any of these given keywords.
        ''' Used only in <see cref="SynchroniseStatement()"/>.
        ''' </summary>
        ''' <param name="kinds">The keyword types to check against.</param>
        ''' <returns><see langword="True"/> if the keyword hits any of the above, otherwise,
        ''' <see langword="False"/>.</returns>
        Private Function IsKeyword(ParamArray kinds As KeywordTokenType()) As Boolean
            Return kinds.Any(Function(kind) curr.Type = TokenType.Keyword AndAlso curr.Unbox.Key = kind)
        End Function

        ''' <summary>
        ''' Whether an expression may stand alone as a statement: only invocations, constructions,
        ''' increments, decrements and assignments (plain and compound) have an effect worth running for its own sake.
        ''' </summary>
        ''' <remarks>
        ''' A parenthesised grouping is transparent, so <c>(f(x));</c> still counts as an invocation.
        ''' </remarks>
        Private Shared Function IsStatementExpression(node As INode) As Boolean
            Dim branch As IBranch = TryCast(node, IBranch)
            If branch Is Nothing Then Return False

            Select Case branch.Type
                Case OperatorTokenType.Invocation,
                     OperatorTokenType.Instantiation,
                     OperatorTokenType.PostfixIncrement,
                     OperatorTokenType.PostfixDecrement,
                     OperatorTokenType.PrefixIncrement,
                     OperatorTokenType.PrefixDecrement,
                     OperatorTokenType.Assignment,
                     OperatorTokenType.AdditionAssignment,
                     OperatorTokenType.SubtractionAssignment,
                     OperatorTokenType.MultiplicationAssignment,
                     OperatorTokenType.DivisionAssignment,
                     OperatorTokenType.RemainderAssignment,
                     OperatorTokenType.ModuloAssignment,
                     OperatorTokenType.FormattingAssignment,
                     OperatorTokenType.LeftShiftAssignment,
                     OperatorTokenType.RightShiftAssignment,
                     OperatorTokenType.LogicalRightShiftAssignment,
                     OperatorTokenType.ConjunctionAssignment,
                     OperatorTokenType.InclusiveDisjunctionAssignment,
                     OperatorTokenType.ExclusiveDisjunctionAssignment,
                     OperatorTokenType.CoalescenceAssignment,
                     OperatorTokenType.ThrowingCoalescenceAssignment
                    Return True
                Case Else
                    Return False
            End Select
        End Function

        ''' <summary>
        ''' Throws the flag up for a semicolon.
        ''' </summary>
        Private Sub ExpectSemicolon()
            If curr.Type <> TokenType.Semicolon Then
                Throw New ExpectedSemicolonSyntaxError(curr.Line, curr.Column, Array.Empty(Of String))
            End If
            _adv()
        End Sub

        ''' <summary>
        ''' Throws the flag up for a colon.
        ''' </summary>
        Private Sub ExpectColon(fromWhat As KeywordTokenType)
            If Not IsOperator(":") Then
                Throw New ExpectedColonSyntaxError(curr.Line, curr.Column, GetKeywordSetName(fromWhat))
            End If
            _adv()
        End Sub

        ''' <summary>
        ''' Throws the flag up for a specific keyword.
        ''' </summary>
        Private Sub ExpectKeyword(kind As KeywordTokenType, text As String)
            If Not IsKeyword(kind) Then
                If Violates(0, errant) Then ' this seems to always be thrown beforehand everytime lol
                    Throw New StrictNoEndSyntaxError(curr.Line, curr.Column, text)
                Else ' you just suck ass bruh
                    Throw New ExpectedKeywordSyntaxError(curr.Line, curr.Column, text.FormaliseNameArt(the:=True).ToSentence)
                End If
            End If
            _adv()
        End Sub
#End Region
#Region "The grammarian"
        ''' <summary>
        ''' The list of grammar rules that would be enforced if <see cref="SelfDocumentingMode"/> was on.
        ''' </summary>
        Public Shared ReadOnly Property Rules As New List(Of Func(Of Object, Boolean)) From
        {
            Function(x) CType(x, Token).Unbox.Key <> KeywordTokenType.B2 REM End is used instead of proper terminator
        }

        ''' <summary>
        ''' Internal map for aliases of certain names
        ''' </summary>
        Friend Shared ReadOnly ALIASES As New Dictionary(Of String, String) From
        {
            {"Int8Leaf", "Byte"},
            {"Int16Leaf", "ShortInteger"},
            {"Int32Leaf", "Integer"},
            {"Int64Leaf", "LongInteger"},
            {"Int128Leaf", "QuadInteger"}
        }

        ''' <summary>
        ''' Internal array for omissions
        ''' </summary>
        Friend Shared ReadOnly OMISSIONS As String() = {"Node$", "Branch$", "Leaf$", "^I"}

        ''' <summary>
        ''' Internal array for exceptions
        ''' </summary>
        Friend Shared ReadOnly EXCEPTIONS As String() = {"Identifier", "Integer"}

        ''' <summary>
        ''' Checks if a rule from <see cref="Rules"/> violates a specific condition.
        ''' </summary>
        ''' <param name="index">The index of the rule.</param>
        ''' <param name="obj">The object passed hereto.</param>
        ''' <returns><see langword="True"/>if it does; otherwise, <see langword="False"/>.</returns>
        Public Shared Function Violates(index As Integer, obj As Object) As Boolean
            Return SelfDocumentingMode AndAlso Not Rules(index).Invoke(obj)
        End Function
#End Region
    End Class
End Module