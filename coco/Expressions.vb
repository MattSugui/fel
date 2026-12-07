Option Explicit On
Imports Fonder.MurasakiUsagi.YayoiCoco.MarthaClient

' Hand-written parts of the expression grammar. Everything that fits the operator table lives in
' BranchHierarchy.s.txt; this file holds what does not: member names, queries, switch expressions
' and anonymous functions.

Partial Public Module Interpreter
    Partial Public Class Parser
#Region "Operator suppression"
        ''' <summary>
        ''' Operator spellings that <see cref="IsOperator"/> currently refuses, because they close or
        ''' separate the construct being parsed.
        ''' </summary>
        Private suppressed As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)

        ''' <summary>
        ''' Runs <paramref name="parse"/> with the given operators additionally suppressed.
        ''' </summary>
        Private Function Without(parse As Func(Of INode), ParamArray symbols As String()) As INode
            Dim saved As HashSet(Of String) = suppressed
            suppressed = New HashSet(Of String)(saved, StringComparer.OrdinalIgnoreCase)
            suppressed.UnionWith(symbols)
            Try
                Return parse()
            Finally
                suppressed = saved
            End Try
        End Function

        ''' <summary>
        ''' Allows every operator again, e.g. inside brackets.
        ''' </summary>
        Private Function LiftSuppression() As HashSet(Of String)
            Dim saved As HashSet(Of String) = suppressed
            suppressed = New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            Return saved
        End Function

        Private Sub RestoreSuppression(saved As HashSet(Of String))
            suppressed = saved
        End Sub
#End Region
#Region "Expression nodes"
        ''' <summary>
        ''' The name on the right of '.', '?.' or ''s' must be an identifier.
        ''' </summary>
        Private Function ParseMemberName() As IdentifierLeaf
            If curr.Type <> TokenType.Identifier Then
                errant = curr
                Throw New ExpectedIdentifierNameSyntaxError(curr.Line, curr.Column, Array.Empty(Of String))
            End If
            Dim name As New IdentifierLeaf(curr) : _adv()
            Return name
        End Function

        ''' <summary>
        ''' One clause of a query, e.g. <c>where</c> or <c>left join</c>.
        ''' </summary>
        Public NotInheritable Class QueryClauseBranch : Implements IParentNode
            ''' <summary>The clause, in lower case.</summary>
            Public ReadOnly Property Kind As String
            ''' <summary>The clause's parts, in source order.</summary>
            Public ReadOnly Property Parts As IReadOnlyList(Of INode)
            ''' <summary>A direction or aggregate function, if any.</summary>
            Public ReadOnly Property Modifier As String

            Public Sub New(kind As String, parts As IEnumerable(Of INode), Optional modifier As String = Nothing)
                Me.Kind = kind
                Me.Parts = parts.ToList()
                Me.Modifier = modifier
            End Sub

            Private ReadOnly Property Children As IEnumerable(Of INode) Implements IParentNode.Children
                Get
                    Return Parts
                End Get
            End Property
        End Class

        ''' <summary>
        ''' A selected name with its optional type.
        ''' </summary>
        Public NotInheritable Class TypedNameBranch : Implements IParentNode
            Public ReadOnly Property Name As IdentifierLeaf
            Public ReadOnly Property TypeName As IdentifierLeaf

            Public Sub New(name As IdentifierLeaf, typeName As IdentifierLeaf)
                Me.Name = name
                Me.TypeName = typeName
            End Sub

            Private ReadOnly Property Children As IEnumerable(Of INode) Implements IParentNode.Children
                Get
                    Return If(TypeName Is Nothing, New INode() {Name}, New INode() {Name, TypeName})
                End Get
            End Property
        End Class

        ''' <summary>
        ''' A query. (select x from arr where ...)
        ''' </summary>
        Public NotInheritable Class QueryBranch : Implements IParentNode
            Public ReadOnly Property Selection As IReadOnlyList(Of TypedNameBranch)
            Public ReadOnly Property Source As INode
            Public ReadOnly Property Clauses As IReadOnlyList(Of QueryClauseBranch)

            Public Sub New(selection As IEnumerable(Of TypedNameBranch), source As INode,
                           clauses As IEnumerable(Of QueryClauseBranch))
                Me.Selection = selection.ToList()
                Me.Source = source
                Me.Clauses = clauses.ToList()
            End Sub

            Private ReadOnly Property Children As IEnumerable(Of INode) Implements IParentNode.Children
                Get
                    Return Selection.Cast(Of INode)().Append(Source).Concat(Clauses)
                End Get
            End Property
        End Class

        ''' <summary>
        ''' One arm of a switch expression. <see cref="Pattern"/> is Nothing for 'otherwise'.
        ''' </summary>
        Public NotInheritable Class SwitchArmBranch : Implements IParentNode
            Public ReadOnly Property Pattern As INode
            Public ReadOnly Property Result As INode

            Public Sub New(pattern As INode, result As INode)
                Me.Pattern = pattern
                Me.Result = result
            End Sub

            Private ReadOnly Property Children As IEnumerable(Of INode) Implements IParentNode.Children
                Get
                    Return If(Pattern Is Nothing, New INode() {Result}, New INode() {Pattern, Result})
                End Get
            End Property
        End Class

        ''' <summary>
        ''' A switch expression.
        ''' </summary>
        Public NotInheritable Class SwitchExpressionBranch : Implements IParentNode
            Public ReadOnly Property Subject As INode
            Public ReadOnly Property Arms As IReadOnlyList(Of SwitchArmBranch)

            Public Sub New(subject As INode, arms As IEnumerable(Of SwitchArmBranch))
                Me.Subject = subject
                Me.Arms = arms.ToList()
            End Sub

            Private ReadOnly Property Children As IEnumerable(Of INode) Implements IParentNode.Children
                Get
                    Return (New INode() {Subject}).Concat(Arms)
                End Get
            End Property
        End Class

        ''' <summary>
        ''' An anonymous function.
        ''' </summary>
        Public NotInheritable Class LambdaBranch : Implements IParentNode
            Public ReadOnly Property Parameters As IReadOnlyList(Of TypedNameBranch)
            Public ReadOnly Property ReturnType As IdentifierLeaf
            ''' <summary>An expression ('=&gt;' form) or a <see cref="BlockBranch"/>.</summary>
            Public ReadOnly Property Body As INode

            Public Sub New(parameters As IEnumerable(Of TypedNameBranch), returnType As IdentifierLeaf, body As INode)
                Me.Parameters = parameters.ToList()
                Me.ReturnType = returnType
                Me.Body = body
            End Sub

            Private ReadOnly Property Children As IEnumerable(Of INode) Implements IParentNode.Children
                Get
                    Dim list As New List(Of INode)(Parameters)
                    If ReturnType IsNot Nothing Then list.Add(ReturnType)
                    list.Add(Body)
                    Return list
                End Get
            End Property
        End Class
#End Region
#Region "Special primary forms"
        ''' <summary>
        ''' Whether the current token is a literal or an identifier.
        ''' </summary>
        Private Function IsLeafToken() As Boolean
            Return curr.Type = TokenType.NumeralLiteral _
                OrElse curr.Type = TokenType.FloatLiteral _
                OrElse curr.Type = TokenType.StringLiteral _
                OrElse curr.Type = TokenType.CharacterLiteral _
                OrElse curr.Type = TokenType.Identifier _
                OrElse curr.Type = TokenType.Keyword AndAlso curr.Unbox.Key < -99
        End Function

        ''' <summary>
        ''' Contextual words: identifiers that mean something only inside these constructs.
        ''' </summary>
        Private Function IsWord(word As String) As Boolean
            ' Words such as 'on', 'switch' and 'otherwise' are also construct keywords now, but the
            ' expression grammar still spells them the same way, so keyword tokens match by their word too.
            If curr.Type = TokenType.Keyword Then
                Return String.Equals(curr.Unbox.Value, word, StringComparison.OrdinalIgnoreCase)
            End If
            Return curr.Type = TokenType.Identifier AndAlso
                String.Equals(curr.Value, word, StringComparison.OrdinalIgnoreCase)
        End Function

        Private Sub ExpectWord(word As String)
            If Not IsWord(word) Then Throw New ExpectedKeywordSyntaxError(curr.Line, curr.Column, word)
            _adv()
        End Sub

        Private Sub ExpectToken(kind As TokenType, text As String)
            If curr.Type <> kind Then Throw New SyntaxError(curr.Line, curr.Column, If(curr.IsKeyValuePair, curr.Unbox.Value, text))
            _adv()
        End Sub

        Private Sub ExpectSymbol(symbol As String)
            If Not IsOperator(symbol) Then Throw New ExpectedKeywordSyntaxError(curr.Line, curr.Column, symbol)
            _adv()
        End Sub

        ''' <summary>
        ''' Returns the parsed construct if the current word starts one; otherwise, Nothing.
        ''' 'select', 'switch' and 'lambda' are therefore reserved where an operand is expected.
        ''' </summary>
        Private Function TryParseSpecialPrimary() As INode
            If IsWord("select") Then Return ParseQuery()
            If IsWord("switch") Then Return ParseSwitchExpression()
            If IsWord("lambda") Then Return ParseLambda()
            Return Nothing
        End Function

        ''' <summary>
        ''' TypedName = Identifier [ ':' Identifier ]
        ''' </summary>
        Private Function ParseTypedName() As TypedNameBranch
            Dim name As IdentifierLeaf = ParseMemberName()
            Dim typ As IdentifierLeaf = Nothing
            If IsOperator(":") Then
                _adv()
                typ = ParseMemberName()
            End If
            Return New TypedNameBranch(name, typ)
        End Function

        ''' <summary>
        ''' TypedNames = '(' [ TypedName { ',' TypedName } ] ')'
        ''' </summary>
        Private Function ParseTypedNameList() As List(Of TypedNameBranch)
            Dim names As New List(Of TypedNameBranch)
            ExpectToken(TokenType.LeftParen, "(")
            If curr.Type <> TokenType.RightParen Then
                Do
                    names.Add(ParseTypedName())
                    If curr.Type <> TokenType.Comma Then Exit Do
                    _adv()
                Loop
            End If
            ExpectToken(TokenType.RightParen, ")")
            Return names
        End Function

        ''' <summary>
        ''' An operand inside a query: the set operators are left for the query's own clauses.
        ''' </summary>
        Private Function ParseQueryOperand() As INode
            Return Without(AddressOf ParseExpression, "|u|", "|n|", "|\|")
        End Function

        ''' <summary>
        ''' Query = 'select' ( TypedName | TypedNames ) 'from' Expression { Clause }
        ''' </summary>
        Private Function ParseQuery() As INode
            _chkstk() : _adv() ' 'select'

            Dim selection As New List(Of TypedNameBranch)
            If curr.Type = TokenType.LeftParen Then
                selection = ParseTypedNameList()
            Else
                selection.Add(New TypedNameBranch(ParseMemberName(), Nothing))
            End If

            ExpectWord("from")
            Dim source As INode = ParseQueryOperand()

            Dim clauses As New List(Of QueryClauseBranch)
            Do
                Dim clause As QueryClauseBranch = TryParseQueryClause()
                If clause Is Nothing Then Exit Do
                clauses.Add(clause)
            Loop
            Return New QueryBranch(selection, source, clauses)
        End Function

        Private Function TryParseQueryClause() As QueryClauseBranch
            If IsWord("where") Then
                _adv()
                Return New QueryClauseBranch("where", {ParseQueryOperand()})
            ElseIf IsWord("groupby") Then
                _adv()
                Return New QueryClauseBranch("groupby", {ParseQueryOperand()})
            ElseIf IsWord("orderby") Then
                _adv()
                Dim key As INode = ParseQueryOperand()
                Dim direction As String = "ascending"
                If IsWord("ascending") Then
                    _adv()
                ElseIf IsWord("descending") Then
                    _adv()
                    direction = "descending"
                End If
                Return New QueryClauseBranch("orderby", {key}, direction)
            ElseIf IsWord("join") Then
                Return ParseJoin("inner join")
            ElseIf IsWord("inner") OrElse IsWord("left") OrElse IsWord("right") OrElse IsWord("outer") Then
                Dim kind As String = curr.Value.ToLowerInvariant() & " join"
                _adv()
                If Not IsWord("join") Then Throw New ExpectedKeywordSyntaxError(curr.Line, curr.Column, "join")
                Return ParseJoin(kind)
            ElseIf IsOperator("|u|") Then
                _adv()
                Return New QueryClauseBranch("union", {ParseQueryOperand()})
            ElseIf IsOperator("|n|") Then
                _adv()
                Return New QueryClauseBranch("intersect", {ParseQueryOperand()})
            ElseIf IsOperator("|\|") Then
                _adv()
                Return New QueryClauseBranch("except", {ParseQueryOperand()})
            ElseIf IsOperator("distinct") Then
                _adv()
                Return New QueryClauseBranch("distinct", Array.Empty(Of INode)())
            ElseIf IsWord("skip") OrElse IsWord("take") Then
                Dim kind As String = curr.Value.ToLowerInvariant()
                _adv()
                If IsKeyword(KeywordTokenType.L2) Then ' 'while'
                    _adv()
                    kind &= " while"
                End If
                Return New QueryClauseBranch(kind, {ParseQueryOperand()})
            ElseIf IsWord("aggregate") Then
                _adv()
                Dim func As IdentifierLeaf = ParseMemberName()
                ExpectWord("on")
                Return New QueryClauseBranch("aggregate", {ParseMemberName()}, func.Value)
            End If
            Return Nothing
        End Function

        ''' <summary>
        ''' Join = 'join' Identifier 'from' Expression 'on' Expression
        ''' </summary>
        Private Function ParseJoin(kind As String) As QueryClauseBranch
            _adv() ' 'join'
            Dim name As IdentifierLeaf = ParseMemberName()
            ExpectWord("from")
            Dim source As INode = ParseQueryOperand()
            ExpectWord("on")
            Return New QueryClauseBranch(kind, {name, source, ParseQueryOperand()})
        End Function

        ''' <summary>
        ''' Switch = 'switch' Expression ':' { Expression 'gives' Expression ';' }
        ''' [ 'otherwise' 'gives' Expression ';' ] 'end'
        ''' </summary>
        Private Function ParseSwitchExpression() As INode
            _chkstk() : _adv() ' 'switch'
            Dim subject As INode = ParseExpression()
            ExpectSymbol(":")

            Dim arms As New List(Of SwitchArmBranch)
            Dim saved = LiftSuppression()
            Try
                Do Until IsKeyword(KeywordTokenType.B2) OrElse curr.Type = TokenType.EOF
                    Dim pattern As INode = Nothing
                    Dim isDefault As Boolean = IsWord("otherwise")
                    If isDefault Then
                        _adv()
                    Else
                        pattern = Without(AddressOf ParseExpression, "gives")
                    End If
                    ExpectSymbol("gives")
                    arms.Add(New SwitchArmBranch(pattern, ParseExpression()))
                    ExpectSemicolon()
                    If isDefault Then Exit Do ' 'otherwise' must be last
                Loop
            Finally
                RestoreSuppression(saved)
            End Try

            If Not IsKeyword(KeywordTokenType.B2) Then Throw New ExpectedKeywordSyntaxError(curr.Line, curr.Column, "end")
            _adv()
            Return New SwitchExpressionBranch(subject, arms)
        End Function

        ''' <summary>
        ''' Lambda = 'lambda' TypedNames [ ':' Identifier ] '=&gt;' Expression<br/>
        ''' | 'lambda' TypedNames [ ':' Identifier ] ':' { Statement | Expression ';' } 'end'
        ''' </summary>
        Private Function ParseLambda() As INode
            _chkstk() : _adv() ' 'lambda'
            Dim parameters As List(Of TypedNameBranch) = ParseTypedNameList()

            Dim returnType As IdentifierLeaf = Nothing, isBlock As Boolean = False
            If IsOperator(":") Then
                _adv()
                ' ':' Identifier followed by '=>' or ':' is a return type; a bare ':' opens the body.
                ' With one token of lookahead, an identifier here is always read as the type.
                If curr.Type = TokenType.Identifier Then
                    returnType = ParseMemberName()
                Else
                    isBlock = True
                End If
            End If

            If Not isBlock Then
                If IsOperator("=>") Then
                    _adv()
                    Return New LambdaBranch(parameters, returnType, ParseExpression())
                End If
                ExpectSymbol(":")
            End If

            Dim stmts As New List(Of INode)
            Dim saved = LiftSuppression()
            Try
                Do Until IsKeyword(KeywordTokenType.B2) OrElse curr.Type = TokenType.EOF
                    If curr.Type = TokenType.Keyword AndAlso curr.Unbox.Key > 0 Then
                        Dim s As INode = TryParseStatement()
                        If s IsNot Nothing Then stmts.Add(s)
                    Else
                        ' a bare expression such as 'x + 10;' is allowed here
                        stmts.Add(New ExpressionStatementBranch(ParseExpression()))
                        ExpectSemicolon()
                    End If
                Loop
            Finally
                RestoreSuppression(saved)
            End Try

            If Not IsKeyword(KeywordTokenType.B2) Then Throw New ExpectedKeywordSyntaxError(curr.Line, curr.Column, "end")
            _adv()
            Return New LambdaBranch(parameters, returnType, New BlockBranch(stmts))
        End Function
#End Region
    End Class
End Module
