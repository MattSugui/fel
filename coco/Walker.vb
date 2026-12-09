Option Explicit On
Option Strict On
Imports System.Numerics
Imports System.Runtime.CompilerServices
Imports Microsoft.FSharp.Collections
Imports Microsoft.FSharp.Core
Imports IR = Fonder.MurasakiUsagi.MarthaDotty.Representation
Imports Kleenean = Fonder.MurasakiUsagi.LilianBunnie.Kleenean

Partial Public Module Interpreter
    ''' <summary>
    ''' Something the walker could not lower.
    ''' </summary>
    Public NotInheritable Class WalkerDiagnostic
        ''' <summary>The source line, or 0 if unknown.</summary>
        Public ReadOnly Property Line As Integer
        ''' <summary>The source column, or 0 if unknown.</summary>
        Public ReadOnly Property Column As Integer
        ''' <summary>What went wrong.</summary>
        Public ReadOnly Property Message As String

        Public Sub New(line As Integer, column As Integer, message As String)
            Me.Line = line : Me.Column = column : Me.Message = message
        End Sub

        Public Overrides Function ToString() As String
            Return $"({Line},{Column}) {Message}"
        End Function
    End Class

    ''' <summary>
    ''' The walker logic.
    ''' </summary>
    ''' <remarks>
    ''' The walker is a part of the parser where it traverses an abstract syntax tree to generate
    ''' either IL (for LilianBunnie for instance) or another language. In this case, it generates
    ''' a between-stage between actual Lilian IL (or FEI) and the language itself, meant for later
    ''' consumption by other interpreters such as Lilian or transpilers like Sasha (FEL-C#).
    ''' <para>
    ''' It resolves names, assigns types, inserts <c>Convert</c> nodes for implicit widenings and
    ''' rewrites sugar. Failures become <c>ErrorExpr</c>/<c>ErrorStmt</c> and are listed in
    ''' <see cref="Diagnostics"/>, so one walk reports as many problems as possible.
    ''' </para>
    ''' <para>
    ''' Top-level symbols survive between calls to <see cref="Walk"/>, so one instance can serve
    ''' a whole REPL session.
    ''' </para>
    ''' </remarks>
    Public Class Walker
#Region "State"
        ''' <summary>Innermost scope last. The first one is the top level.</summary>
        Private ReadOnly scopes As New List(Of Dictionary(Of String, IR.Symbol))
        ''' <summary>Every symbol made so far.</summary>
        Private ReadOnly symbols As New List(Of IR.Symbol)
        ''' <summary>Ids of symbols introduced by 'def'.</summary>
        Private ReadOnly constants As New HashSet(Of Integer)
        ''' <summary>Ids of host functions. Their symbol's type is the return type.</summary>
        Private ReadOnly functions As New HashSet(Of Integer)
        Private nextId As Integer = 1
        Private ReadOnly found As New List(Of WalkerDiagnostic)

        ''' <summary>The subject types of the switches being walked, innermost last.</summary>
        Private ReadOnly switches As New List(Of IR.Ty)
        ''' <summary>How many catch clauses the statement being walked is inside of.</summary>
        Private catchDepth As Integer
        ''' <summary>The ids of the 'lock in' blocks being walked, outermost first.</summary>
        Private ReadOnly lockChain As New List(Of Integer)
        Private nextLock As Integer = 1
        ''' <summary>Every label so far, with the locks it is inside of.</summary>
        Private ReadOnly labels As New Dictionary(Of String, Integer())(StringComparer.OrdinalIgnoreCase)
        ''' <summary>The gotos to a label, which is checked once the whole program is known.</summary>
        Private ReadOnly jumps As New List(Of PendingJump)

        Private NotInheritable Class PendingJump
            Public ReadOnly Name As String
            Public ReadOnly Pos As IR.Pos
            Public ReadOnly Chain As Integer()

            Public Sub New(name As String, pos As IR.Pos, chain As Integer())
                Me.Name = name : Me.Pos = pos : Me.Chain = chain
            End Sub
        End Class

        ''' <summary>
        ''' What the last <see cref="Walk"/> could not lower.
        ''' </summary>
        Public ReadOnly Property Diagnostics As IReadOnlyList(Of WalkerDiagnostic)
            Get
                Return found
            End Get
        End Property

        Public Sub New()
            PushScope()
        End Sub

        ''' <summary>
        ''' Makes a function provided by the host callable. The language cannot declare functions
        ''' yet, so this is the only way an <c>Invoke</c> gets a result type. Argument types are
        ''' not checked.
        ''' </summary>
        Public Function DeclareFunction(name As String, returnType As IR.Ty) As IR.Symbol
            Dim sym As IR.Symbol = NewSymbol(name, returnType)
            scopes(0)(name) = sym
            functions.Add(sym.Id)
            Return sym
        End Function
#End Region
#Region "Entry point"
        ''' <summary>
        ''' Lowers a parsed tree into the intermediate representation.
        ''' </summary>
        ''' <param name="tree">The result of <see cref="Parser.Parse"/>.</param>
        Public Function Walk(tree As INode) As IR.Program
            found.Clear()
            While scopes.Count > 1 : PopScope() : End While
            switches.Clear() : catchDepth = 0
            lockChain.Clear() : labels.Clear() : jumps.Clear()

            Dim body As New List(Of IR.Stmt)
            Dim root As Parser.ProgramBranch = TryCast(tree, Parser.ProgramBranch)
            If root IsNot Nothing Then
                For Each s As INode In root.Statements
                    body.Add(Statement(s))
                Next
            ElseIf tree IsNot Nothing Then
                body.Add(Statement(tree))
            End If
            CheckJumps()

            Return New IR.Program(ListModule.OfSeq(Of IR.Stmt)(body), ListModule.OfSeq(Of IR.Symbol)(symbols))
        End Function
#End Region
#Region "Scopes and diagnostics"
        Private Sub PushScope()
            scopes.Add(New Dictionary(Of String, IR.Symbol)(StringComparer.OrdinalIgnoreCase))
        End Sub

        Private Sub PopScope()
            scopes.RemoveAt(scopes.Count - 1)
        End Sub

        Private Function NewSymbol(name As String, type As IR.Ty) As IR.Symbol
            Dim sym As New IR.Symbol(nextId, name, type)
            nextId += 1
            symbols.Add(sym)
            Return sym
        End Function

        Private Function Lookup(name As String) As IR.Symbol
            For i As Integer = scopes.Count - 1 To 0 Step -1
                Dim sym As IR.Symbol = Nothing
                If scopes(i).TryGetValue(name, sym) Then Return sym
            Next
            Return Nothing
        End Function

        Private Sub Report(pos As IR.Pos, message As String)
            found.Add(New WalkerDiagnostic(pos.Line, pos.Column, message))
        End Sub

        Private Function Fail(pos As IR.Pos, message As String) As IR.Expr
            Report(pos, message)
            Return Broken(pos)
        End Function

        Private Shared Function Broken(pos As IR.Pos) As IR.Expr
            Return Make(IR.ExprKind.ErrorExpr, IR.Ty.TError, pos)
        End Function
#End Region
#Region "Positions"
        ''' <summary>
        ''' Only leaves carry positions, so a branch borrows that of its first child. A prefix
        ''' operator therefore reports where its operand is.
        ''' </summary>
        Private Shared Function PositionOf(node As INode) As IR.Pos
            Do While node IsNot Nothing
                If TypeOf node Is Leaf Then
                    Dim l As ILeaf = DirectCast(node, ILeaf)
                    Return New IR.Pos(l.Line, l.Column)
                ElseIf TypeOf node Is Parser.TernaryBranch Then
                    node = DirectCast(node, Parser.TernaryBranch).Middle
                ElseIf TypeOf node Is Parser.BinaryBranch Then
                    Dim b = DirectCast(node, Parser.BinaryBranch)
                    node = If(b.Left, b.Right)
                ElseIf TypeOf node Is Parser.UnaryBranch Then
                    node = DirectCast(node, Parser.UnaryBranch).Left
                ElseIf TypeOf node Is Parser.Inflorescence Then
                    node = DirectCast(node, Parser.Inflorescence).Items.FirstOrDefault()
                ElseIf TypeOf node Is Parser.IPositioned Then
                    Dim at As Parser.IPositioned = DirectCast(node, Parser.IPositioned)
                    Return New IR.Pos(at.Line, at.Column)
                ElseIf TypeOf node Is Parser.IParentNode Then
                    node = DirectCast(node, Parser.IParentNode).Children.FirstOrDefault()
                Else
                    Exit Do
                End If
            Loop
            Return New IR.Pos(0, 0)
        End Function
#End Region
#Region "Statements"
        Private Function Statement(node As INode) As IR.Stmt
            Dim pos As IR.Pos = PositionOf(node)

            If Not RuntimeHelpers.TryEnsureSufficientExecutionStack() Then
                Report(pos, "This is nested too deeply to lower.")
                Return MakeStmt(IR.StmtKind.ErrorStmt, pos)
            End If

            Select Case True
                Case TypeOf node Is Parser.ExpressionStatementBranch
                    Dim e As IR.Expr = Discarded(DirectCast(node, Parser.ExpressionStatementBranch).Expression)
                    Return MakeStmt(IR.StmtKind.NewExprStmt(e), pos)

                Case TypeOf node Is Parser.VariableDeclarationBranch
                    Dim v = DirectCast(node, Parser.VariableDeclarationBranch)
                    Return Declaration(v.Identifier, v.TypeName, v.Initialiser, False, pos)

                Case TypeOf node Is Parser.ConstDeclarationBranch
                    Dim c = DirectCast(node, Parser.ConstDeclarationBranch)
                    Return Declaration(c.Identifier, c.TypeName, c.Initialiser, True, pos)

                Case TypeOf node Is Parser.IfStatementBranch
                    Return Conditionally(DirectCast(node, Parser.IfStatementBranch))

                Case TypeOf node Is Parser.ConditionalLoopBranch
                    Return Looping(DirectCast(node, Parser.ConditionalLoopBranch))

                Case TypeOf node Is Parser.BlockBranch
                    Return MakeStmt(IR.StmtKind.NewBlockStmt(Block(DirectCast(node, Parser.BlockBranch))), pos)

                Case TypeOf node Is Parser.SwitchStatementBranch
                    Return Switching(DirectCast(node, Parser.SwitchStatementBranch))
                Case TypeOf node Is Parser.ForToBranch
                    Return Counting(DirectCast(node, Parser.ForToBranch))
                Case TypeOf node Is Parser.ForEachBranch
                    Return Visiting(DirectCast(node, Parser.ForEachBranch))
                Case TypeOf node Is Parser.RepeatBranch
                    Return Repeating(DirectCast(node, Parser.RepeatBranch))
                Case TypeOf node Is Parser.TryStatementBranch
                    Return Trying(DirectCast(node, Parser.TryStatementBranch))
                Case TypeOf node Is Parser.HireBranch
                    Return Hiring(DirectCast(node, Parser.HireBranch))
                Case TypeOf node Is Parser.OpenBranch
                    Return Opening(DirectCast(node, Parser.OpenBranch))
                Case TypeOf node Is Parser.LockBranch
                    Return Locking(DirectCast(node, Parser.LockBranch))
                Case TypeOf node Is Parser.ThrowBranch
                    Return Throwing(DirectCast(node, Parser.ThrowBranch))
                Case TypeOf node Is Parser.WheneverBranch
                    Return Whenever(DirectCast(node, Parser.WheneverBranch))
                Case TypeOf node Is Parser.LabelBranch
                    Return Labelling(DirectCast(node, Parser.LabelBranch))
                Case TypeOf node Is Parser.GotoBranch
                    Return Jumping(DirectCast(node, Parser.GotoBranch))
                Case TypeOf node Is Parser.ExitBranch
                    Return MakeStmt(IR.StmtKind.Break, pos)
                Case TypeOf node Is Parser.ContinueBranch
                    Return MakeStmt(IR.StmtKind.Continue, pos)
                Case TypeOf node Is Parser.PauseBranch
                    Return MakeStmt(IR.StmtKind.Pause, pos)
                Case TypeOf node Is Parser.EndBranch
                    Return MakeStmt(IR.StmtKind.Halt, pos)

                Case TypeOf node Is Parser.PrintBranch
                    Expression(DirectCast(node, Parser.PrintBranch).Value) ' still check the operand
                    Report(pos, "'print' has no counterpart in the representation yet.")

                Case TypeOf node Is Parser.ErrorLeaf
                    ' the parser has already reported this one

                Case Else
                    Report(pos, $"Cannot lower {node.GetType().Name} as a statement.")
            End Select

            Return MakeStmt(IR.StmtKind.ErrorStmt, pos)
        End Function

        ''' <summary>
        ''' Lowers a block in its own scope.
        ''' </summary>
        Private Function Block(node As Parser.BlockBranch) As FSharpList(Of IR.Stmt)
            PushScope()
            Dim stmts As New List(Of IR.Stmt)
            For Each s As INode In node.Statements
                stmts.Add(Statement(s))
            Next
            PopScope()
            Return ListModule.OfSeq(Of IR.Stmt)(stmts)
        End Function

        ''' <summary>
        ''' 'let' and 'def'. The initialiser is lowered before the name enters scope.
        ''' </summary>
        Private Function Declaration(identifier As IdentifierLeaf, typeName As IdentifierLeaf,
                                     initialiser As INode, isConstant As Boolean, pos As IR.Pos) As IR.Stmt
            Dim type As IR.Ty = Nothing
            If typeName IsNot Nothing Then
                type = TypeNamed(typeName.Value)
                If type Is Nothing Then
                    Report(PositionOf(typeName), $"Unknown type '{typeName.Value}'.")
                    type = IR.Ty.TError
                End If
            End If

            Dim init As IR.Expr = Nothing
            If initialiser IsNot Nothing Then
                init = Expression(initialiser)
                If type Is Nothing Then
                    type = init.Type
                Else
                    init = Coerce(init, type)
                End If
            ElseIf isConstant Then
                Report(pos, $"Constant '{identifier.Value}' needs a value.")
            End If

            If type Is Nothing Then
                Report(pos, $"'{identifier.Value}' needs a type or an initial value.")
                type = IR.Ty.TError
            End If

            If scopes(scopes.Count - 1).ContainsKey(identifier.Value) Then
                Report(PositionOf(identifier), $"'{identifier.Value}' is already declared in this block.")
                Return MakeStmt(IR.StmtKind.ErrorStmt, pos)
            End If

            Dim sym As IR.Symbol = NewSymbol(identifier.Value, type)
            scopes(scopes.Count - 1)(identifier.Value) = sym
            If isConstant Then constants.Add(sym.Id)

            Dim value As FSharpOption(Of IR.Expr) = Nothing
            If init IsNot Nothing Then value = FSharpOption(Of IR.Expr).Some(init)
            Return MakeStmt(IR.StmtKind.NewDeclare(sym, value), pos)
        End Function

        Private Function Conditionally(node As Parser.IfStatementBranch) As IR.Stmt
            Dim pos As IR.Pos = PositionOf(node.Condition)
            Dim cond As IR.Expr = Condition(node.Condition)
            If node.Negative Then cond = Negated(cond) ' 'unless x' is 'if not x'
            Dim whenTrue As FSharpList(Of IR.Stmt) = Block(node.Body)
            Dim whenFalse As FSharpOption(Of FSharpList(Of IR.Stmt)) = Nothing

            If TypeOf node.Alternative Is Parser.BlockBranch Then
                whenFalse = FSharpOption(Of FSharpList(Of IR.Stmt)).Some(Block(DirectCast(node.Alternative, Parser.BlockBranch)))
            ElseIf node.Alternative IsNot Nothing Then ' elseif/elseunless: a nested If inside the else block
                Dim nested As IR.Stmt() = {Statement(node.Alternative)}
                whenFalse = FSharpOption(Of FSharpList(Of IR.Stmt)).Some(ListModule.OfSeq(Of IR.Stmt)(nested))
            End If

            Return MakeStmt(IR.StmtKind.NewIf(cond, whenTrue, whenFalse), pos)
        End Function

        Private Function Looping(node As Parser.ConditionalLoopBranch) As IR.Stmt
            If node.Condition Is Nothing Then
                Dim forever = Block(node.Body)
                Return MakeStmt(IR.StmtKind.NewLoop(forever), PositionOf(node))
            End If

            Dim pos As IR.Pos = PositionOf(node.Condition)
            Dim body As FSharpList(Of IR.Stmt) = Nothing
            If node.Postfix Then body = Block(node.Body) ' source order, for diagnostics

            Dim cond As IR.Expr = Condition(node.Condition)
            If node.Negative Then cond = Negated(cond) ' 'until x' is 'while not x'

            If node.Postfix Then Return MakeStmt(IR.StmtKind.NewDoWhile(body, cond), pos)
            Return MakeStmt(IR.StmtKind.NewWhile(cond, Block(node.Body)), pos)
        End Function

        Private Function Condition(node As INode) As IR.Expr
            Dim e As IR.Expr = Expression(node)
            If e.Type.IsTError OrElse IR.TyModule.isBooleanLike(e.Type) Then Return e
            Return Fail(e.Pos, $"A condition must be bool or kleenean, not {IR.TyModule.name(e.Type)}.")
        End Function

        Private Shared Function Negated(e As IR.Expr) As IR.Expr
            ' keeps kleenean conditions kleenean, so 'not maybe' is left to the backend
            Return Make(IR.ExprKind.NewUnary(IR.UnaryOp.LogicalNot, e), e.Type, e.Pos)
        End Function
#End Region
#Region "Constructs"
        Private Shared Function Opt(Of T)(value As T) As FSharpOption(Of T)
            Return FSharpOption(Of T).Some(value)
        End Function

        ''' <summary>
        ''' Reports a problem with a whole statement and gives back its placeholder.
        ''' </summary>
        Private Function Spoiled(pos As IR.Pos, message As String) As IR.Stmt
            Report(pos, message)
            Return MakeStmt(IR.StmtKind.ErrorStmt, pos)
        End Function

        ''' <summary>
        ''' Whether two values of this type can be told equal, as a switch needs.
        ''' </summary>
        Private Shared Function Comparable(type As IR.Ty) As Boolean
            Return IR.TyModule.isNumeric(type) OrElse IR.TyModule.isBooleanLike(type) OrElse type.IsTChar OrElse type.IsTString
        End Function

        ''' <summary>
        ''' switch x: case a: ... case b when c: ... otherwise: ... merge;
        ''' </summary>
        Private Function Switching(node As Parser.SwitchStatementBranch) As IR.Stmt
            Dim pos As IR.Pos = PositionOf(node)
            Dim subject As IR.Expr = Expression(node.Subject)
            If Not subject.Type.IsTError AndAlso Not Comparable(subject.Type) Then
                Report(subject.Pos, $"Cannot switch on {IR.TyModule.name(subject.Type)}.")
                subject = Broken(subject.Pos)
            End If

            switches.Add(subject.Type) ' for 'goto case'
            Dim arms As New List(Of IR.SwitchCase)
            For Each c As Parser.CaseBranch In node.Cases
                Dim value As FSharpOption(Of IR.Expr) = Nothing
                Dim guard As FSharpOption(Of IR.Expr) = Nothing
                ' a case value is converted to the subject's type, so it has to fit there
                If c.Value IsNot Nothing Then value = Opt(Coerce(Expression(c.Value), subject.Type))
                If c.Guard IsNot Nothing Then guard = Opt(Condition(c.Guard))
                arms.Add(New IR.SwitchCase(value, guard, Block(c.Body)))
            Next

            Dim fallback As FSharpOption(Of FSharpList(Of IR.Stmt)) = Nothing
            If node.Otherwise IsNot Nothing Then fallback = Opt(Block(node.Otherwise))
            switches.RemoveAt(switches.Count - 1)

            Return MakeStmt(IR.StmtKind.NewSwitch(subject, ListModule.OfSeq(Of IR.SwitchCase)(arms), fallback), pos)
        End Function

        ''' <summary>
        ''' for x := a [step s] [up|down] to b: ... next;
        ''' </summary>
        Private Function Counting(node As Parser.ForToBranch) As IR.Stmt
            PushScope() ' the counter belongs to the loop if the loop makes it up
            Dim result As IR.Stmt = CountingIn(node)
            PopScope()
            Return result
        End Function

        Private Function CountingIn(node As Parser.ForToBranch) As IR.Stmt
            Dim pos As IR.Pos = PositionOf(node.Counter)
            Dim counter As IR.Symbol = Nothing
            Dim start As IR.Expr = Nothing
            Dim fresh As Boolean = False

            Dim assign As Parser.IBranch = TryCast(node.Counter, Parser.IBranch)
            If assign IsNot Nothing AndAlso assign.Type = OperatorTokenType.Assignment Then
                Dim target As IdentifierLeaf = TryCast(DirectCast(node.Counter, Parser.BinaryBranch).Left, IdentifierLeaf)
                If target Is Nothing Then Return Spoiled(pos, "The counter of a for loop must be a name.")

                start = Expression(DirectCast(node.Counter, Parser.BinaryBranch).Right) ' before the name enters scope
                counter = Lookup(target.Value)
                If counter Is Nothing Then
                    counter = NewSymbol(target.Value, start.Type)
                    scopes(scopes.Count - 1)(target.Value) = counter
                    fresh = True
                Else
                    start = Coerce(start, counter.Type)
                End If
            Else
                Dim named As IdentifierLeaf = TryCast(node.Counter, IdentifierLeaf)
                If named Is Nothing Then Return Spoiled(pos, "The counter of a for loop must be a name or an assignment to one.")
                counter = Lookup(named.Value)
                If counter Is Nothing Then Return Spoiled(pos, $"'{named.Value}' is not declared.")
            End If

            If functions.Contains(counter.Id) Then Return Spoiled(pos, $"Function '{counter.Name}' can only be called.")
            If constants.Contains(counter.Id) Then Return Spoiled(pos, $"'{counter.Name}' is a constant.")
            If Not counter.Type.IsTError AndAlso Not IR.TyModule.isNumeric(counter.Type) Then
                Return Spoiled(pos, $"A for loop counts with a number, not {IR.TyModule.name(counter.Type)}.")
            End If

            Dim limit As IR.Expr = Coerce(Expression(node.Limit), counter.Type)

            Dim interval As IR.Expr = Nothing
            Dim negative As Boolean = False
            If node.Interval IsNot Nothing Then
                interval = Coerce(Expression(node.Interval), counter.Type)
                negative = FoldNegative(interval)
            End If

            ' a negative step counts the opposite way, whichever way was written (and none means up)
            Dim descending As Boolean = (node.Direction = Parser.ForDirection.Down) Xor negative

            Dim body As FSharpList(Of IR.Stmt) = Block(node.Body)
            Dim startOption As FSharpOption(Of IR.Expr) = Nothing
            If start IsNot Nothing Then startOption = Opt(start)
            Dim stepOption As FSharpOption(Of IR.Expr) = Nothing
            If interval IsNot Nothing Then stepOption = Opt(interval)

            Dim loopStmt As IR.Stmt = MakeStmt(IR.StmtKind.NewFor(counter, startOption, limit, stepOption, descending, body), pos)
            If Not fresh Then Return loopStmt

            Dim both As IR.Stmt() = {MakeStmt(IR.StmtKind.NewDeclare(counter, Nothing), pos), loopStmt}
            Return MakeStmt(IR.StmtKind.NewBlockStmt(ListModule.OfSeq(Of IR.Stmt)(both)), pos)
        End Function

        ''' <summary>
        ''' If a constant step is negative, flips it to positive and says so. A step of zero is an error.
        ''' </summary>
        Private Function FoldNegative(ByRef e As IR.Expr) As Boolean
            If Not e.Kind.IsConst Then Return False

            Dim c As IR.ConstValue = DirectCast(e.Kind, IR.ExprKind.Const).Item
            Dim flipped As IR.ConstValue
            If c.IsCInt Then
                Dim n As BigInteger = DirectCast(c, IR.ConstValue.CInt).Item
                If n.IsZero Then
                    Report(e.Pos, "A step of zero never finishes.")
                    Return False
                End If
                If n.Sign > 0 Then Return False
                Dim positive As BigInteger = BigInteger.Negate(n)
                If e.Type.IsTInt AndAlso Not Fits(positive, e.Type) Then
                    Report(e.Pos, "This step is out of range once its sign is dropped.")
                    Return False
                End If
                flipped = IR.ConstValue.NewCInt(positive)
            ElseIf c.IsCFloat Then
                Dim f As Double = DirectCast(c, IR.ConstValue.CFloat).Item
                If f = 0.0R Then
                    Report(e.Pos, "A step of zero never finishes.")
                    Return False
                End If
                If f > 0.0R Then Return False
                flipped = IR.ConstValue.NewCFloat(-f)
            ElseIf c.IsCDecimal Then
                Dim d As Decimal = DirectCast(c, IR.ConstValue.CDecimal).Item
                If d = Decimal.Zero Then
                    Report(e.Pos, "A step of zero never finishes.")
                    Return False
                End If
                If d > Decimal.Zero Then Return False
                flipped = IR.ConstValue.NewCDecimal(Decimal.Negate(d))
            Else
                Return False
            End If

            e = Make(IR.ExprKind.NewConst(flipped), e.Type, e.Pos)
            Return True
        End Function

        ''' <summary>
        ''' The type a for each variable ends up with: the one it was declared as, which the elements
        ''' have to convert to, or else the type of the elements.
        ''' </summary>
        Private Function LoopType(typeName As IdentifierLeaf, element As IR.Ty) As IR.Ty
            If typeName Is Nothing Then Return element

            Dim declared As IR.Ty = TypeNamed(typeName.Value)
            If declared Is Nothing Then
                Report(PositionOf(typeName), $"Unknown type '{typeName.Value}'.")
                Return IR.Ty.TError
            End If
            If Not element.IsTError AndAlso Not element.Equals(declared) AndAlso Not Widens(element, declared) Then
                Report(PositionOf(typeName),
                       $"Cannot implicitly convert {IR.TyModule.name(element)} to {IR.TyModule.name(declared)}.")
            End If
            Return declared
        End Function

        ''' <summary>
        ''' for each x [: T] in c: ... next; / for each k [: T] of v [: T] in m: ... next;
        ''' </summary>
        Private Function Visiting(node As Parser.ForEachBranch) As IR.Stmt
            Dim pos As IR.Pos = PositionOf(node.Identifier)
            Dim source As IR.Expr = Expression(node.Source)
            If node.HasSecond Then Return VisitingEntries(node, source, pos)

            Dim element As IR.Ty = IR.Ty.TError
            If source.Type.IsTCollection Then
                element = DirectCast(source.Type, IR.Ty.TCollection).Item
            ElseIf source.Type.IsTString Then
                element = IR.Ty.TChar
            ElseIf source.Type.IsTMap Then ' a map yields its entries
                Dim map As IR.Ty.TMap = DirectCast(source.Type, IR.Ty.TMap)
                element = IR.Ty.NewTPair(map.key, map.value)
            ElseIf Not source.Type.IsTError Then
                Report(source.Pos, $"{IR.TyModule.name(source.Type)} cannot be looped over.")
            End If

            Dim itemType As IR.Ty = LoopType(node.TypeName, element)

            PushScope()
            Dim item As IR.Symbol = NewSymbol(node.Identifier.Value, itemType)
            scopes(scopes.Count - 1)(node.Identifier.Value) = item
            Dim body As FSharpList(Of IR.Stmt) = Block(node.Body)
            PopScope()

            Return MakeStmt(IR.StmtKind.NewForEach(item, source, body), pos)
        End Function

        ''' <summary>
        ''' The 'of' form: the name before 'of' is the key and the one after it the value.
        ''' </summary>
        Private Function VisitingEntries(node As Parser.ForEachBranch, source As IR.Expr, pos As IR.Pos) As IR.Stmt
            Dim keyType As IR.Ty = IR.Ty.TError
            Dim valueType As IR.Ty = IR.Ty.TError
            If source.Type.IsTMap Then
                Dim map As IR.Ty.TMap = DirectCast(source.Type, IR.Ty.TMap)
                keyType = map.key
                valueType = map.value
            ElseIf Not source.Type.IsTError Then
                Report(source.Pos, $"'for each ... of ...' needs a map, not {IR.TyModule.name(source.Type)}.")
            End If

            Dim keyDeclared As IR.Ty = LoopType(node.TypeName, keyType)
            Dim valueDeclared As IR.Ty = LoopType(node.SecondTypeName, valueType)

            If String.Equals(node.Identifier.Value, node.SecondIdentifier.Value, StringComparison.OrdinalIgnoreCase) Then
                Report(PositionOf(node.SecondIdentifier), $"'{node.SecondIdentifier.Value}' names both the key and the value.")
            End If

            PushScope()
            Dim key As IR.Symbol = NewSymbol(node.Identifier.Value, keyDeclared)
            scopes(scopes.Count - 1)(node.Identifier.Value) = key
            Dim value As IR.Symbol = NewSymbol(node.SecondIdentifier.Value, valueDeclared)
            scopes(scopes.Count - 1)(node.SecondIdentifier.Value) = value
            Dim body As FSharpList(Of IR.Stmt) = Block(node.Body) ' walked either way, to report what is in it
            PopScope()

            If Not source.Type.IsTMap Then Return MakeStmt(IR.StmtKind.ErrorStmt, pos)
            Return MakeStmt(IR.StmtKind.NewForEachEntry(key, value, source, body), pos)
        End Function

        ''' <summary>
        ''' repeat from a to b: ... next; is a for loop over a counter nobody can name.
        ''' </summary>
        Private Function Repeating(node As Parser.RepeatBranch) As IR.Stmt
            Dim pos As IR.Pos = PositionOf(node.Start)
            Dim first As IR.Expr = Expression(node.Start)
            Dim last As IR.Expr = Expression(node.Finish)

            Dim kind As IR.Ty = IR.Ty.TError
            If Not (first.Type.IsTError OrElse last.Type.IsTError) Then
                Dim common As IR.Ty = CommonType(first, last)
                If common Is Nothing OrElse Not common.IsTInt Then
                    Report(pos, "'repeat' counts between two integers.")
                Else
                    kind = common
                    first = Coerce(first, common)
                    last = Coerce(last, common)
                End If
            End If

            Dim body As FSharpList(Of IR.Stmt) = Block(node.Body)
            If kind.IsTError Then Return MakeStmt(IR.StmtKind.ErrorStmt, pos)

            Dim counter As IR.Symbol = NewSymbol("<repeat>", kind) ' not in any scope, so the body cannot touch it
            Dim loopStmt As IR.Stmt = MakeStmt(IR.StmtKind.NewFor(counter, Opt(first), last, Nothing, False, body), pos)
            Dim both As IR.Stmt() = {MakeStmt(IR.StmtKind.NewDeclare(counter, Nothing), pos), loopStmt}
            Return MakeStmt(IR.StmtKind.NewBlockStmt(ListModule.OfSeq(Of IR.Stmt)(both)), pos)
        End Function

        ''' <summary>
        ''' try: ... catch|on x [as c]: ... finally: ... breathe;
        ''' </summary>
        Private Function Trying(node As Parser.TryStatementBranch) As IR.Stmt
            Dim pos As IR.Pos = PositionOf(node)
            Dim body As FSharpList(Of IR.Stmt) = Block(node.Body)

            Dim handlers As New List(Of IR.CatchClause)
            For Each c As Parser.CatchBranch In node.Catches
                Dim kind As IR.ErrorKind = ErrorKindOf(c.Target)

                PushScope()
                Dim context As New List(Of IR.Symbol)
                If Not c.DropsContext Then ' 'on' drops these; 'catch' keeps them
                    For Each name As String In {"message", "trace"}
                        Dim sym As IR.Symbol = NewSymbol(name, IR.Ty.TString)
                        scopes(scopes.Count - 1)(name) = sym
                        constants.Add(sym.Id)
                        context.Add(sym)
                    Next
                End If

                Dim filter As FSharpOption(Of IR.Expr) = Nothing
                If c.Filter IsNot Nothing Then filter = Opt(Condition(c.Filter))

                catchDepth += 1
                Dim handler As FSharpList(Of IR.Stmt) = Block(c.Body)
                catchDepth -= 1
                PopScope()

                If kind IsNot Nothing Then
                    handlers.Add(New IR.CatchClause(kind, ListModule.OfSeq(Of IR.Symbol)(context), filter, handler))
                End If
            Next

            Dim cleanup As FSharpOption(Of FSharpList(Of IR.Stmt)) = Nothing
            If node.Cleanup IsNot Nothing Then cleanup = Opt(Block(node.Cleanup))

            Return MakeStmt(IR.StmtKind.NewTry(body, ListModule.OfSeq(Of IR.CatchClause)(handlers), cleanup), pos)
        End Function

        ''' <summary>
        ''' A possibly dotted name, or Nothing if the node is anything else.
        ''' </summary>
        Private Shared Function DottedName(node As INode) As String
            Dim id As IdentifierLeaf = TryCast(node, IdentifierLeaf)
            If id IsNot Nothing Then Return id.Value

            Dim branch As Parser.IBranch = TryCast(node, Parser.IBranch)
            If branch IsNot Nothing AndAlso branch.Type = OperatorTokenType.MemberAccess Then
                Dim b As Parser.BinaryBranch = DirectCast(node, Parser.BinaryBranch)
                Dim left As String = DottedName(b.Left)
                Dim right As String = DottedName(b.Right)
                If left IsNot Nothing AndAlso right IsNot Nothing Then Return left & "." & right
            End If
            Return Nothing
        End Function

        ''' <summary>
        ''' What a catch or whenever names: an exception type or a runtime error number. Nothing
        ''' (after a report) if it is neither.
        ''' </summary>
        Private Function ErrorKindOf(node As INode) As IR.ErrorKind
            Dim name As String = DottedName(node)
            If name IsNot Nothing Then Return IR.ErrorKind.NewExceptionNamed(name)

            Dim e As IR.Expr = Expression(node)
            If e.Type.IsTError Then Return Nothing

            Dim n As BigInteger = Nothing
            If TryIntegerConstant(e, n) AndAlso n.Sign >= 0 AndAlso n <= New BigInteger(Integer.MaxValue) Then
                Return IR.ErrorKind.NewRuntimeErrorNumber(CType(n, Integer))
            End If
            Report(e.Pos, "An exception type or a runtime error number was expected.")
            Return Nothing
        End Function

        ''' <summary>
        ''' hire x : T = a: ... release;
        ''' </summary>
        Private Function Hiring(node As Parser.HireBranch) As IR.Stmt
            Dim pos As IR.Pos = PositionOf(node.Identifier)
            Dim init As IR.Expr = Expression(node.Initialiser) ' before the name enters scope

            ' only the host can make disposable objects, and the language has no declarations of them,
            ' so any name that is not a built-in type is taken as one
            Dim type As IR.Ty = TypeNamed(node.TypeName.Value)
            If type Is Nothing Then
                type = IR.Ty.NewTNamed(node.TypeName.Value)
            Else
                Report(PositionOf(node.TypeName), $"'hire' needs a disposable object, not {IR.TyModule.name(type)}.")
                type = IR.Ty.TError
            End If
            init = Coerce(init, type)

            PushScope()
            Dim sym As IR.Symbol = NewSymbol(node.Identifier.Value, type)
            scopes(scopes.Count - 1)(node.Identifier.Value) = sym
            constants.Add(sym.Id) ' like a using variable, it cannot be pointed elsewhere
            Dim body As FSharpList(Of IR.Stmt) = Block(node.Body)
            PopScope()

            Return MakeStmt(IR.StmtKind.NewHire(sym, init, body), pos)
        End Function

        ''' <summary>
        ''' open "path" for reading|writing: ... close;
        ''' </summary>
        Private Function Opening(node As Parser.OpenBranch) As IR.Stmt
            Dim pos As IR.Pos = PositionOf(node.Path)
            Dim path As IR.Expr = Coerce(Expression(node.Path), IR.Ty.TString)
            Dim mode As IR.StreamMode = If(node.Mode = Parser.StreamMode.Reading, IR.StreamMode.Reading, IR.StreamMode.Writing)
            Return MakeStmt(IR.StmtKind.NewOpen(path, mode, Block(node.Body)), pos)
        End Function

        ''' <summary>
        ''' lock in x: ... relax;
        ''' </summary>
        Private Function Locking(node As Parser.LockBranch) As IR.Stmt
            Dim pos As IR.Pos = PositionOf(node.Target)
            Dim target As IR.Expr = Expression(node.Target)
            If Not target.Type.IsTError AndAlso Not (target.Type.IsTNamed OrElse target.Type.IsTCollection) Then
                Report(target.Pos, $"Cannot lock on {IR.TyModule.name(target.Type)}; it has to be an object.")
                target = Broken(target.Pos)
            End If

            lockChain.Add(nextLock) ' for 'goto', which may not leave a lock
            nextLock += 1
            Dim body As FSharpList(Of IR.Stmt) = Block(node.Body)
            lockChain.RemoveAt(lockChain.Count - 1)

            Return MakeStmt(IR.StmtKind.NewLock(target, body), pos)
        End Function

        ''' <summary>
        ''' throw [x] [message] [with values];
        ''' </summary>
        Private Function Throwing(node As Parser.ThrowBranch) As IR.Stmt
            Dim pos As IR.Pos = PositionOf(node)
            Dim target As IR.ThrowTarget

            If node.Target Is Nothing Then
                If node.Message IsNot Nothing Then Return Spoiled(pos, "A message needs an exception to go with.")
                If catchDepth = 0 Then Return Spoiled(pos, "There is no exception to throw again outside of a catch.")
                target = IR.ThrowTarget.Rethrow
            Else
                Dim typed As Parser.IBranch = TryCast(node.Target, Parser.IBranch)
                If typed IsNot Nothing AndAlso typed.Type = OperatorTokenType.TypeOfOperator Then
                    ' 'throw some X': a new exception of type X
                    Dim name As String = DottedName(DirectCast(node.Target, Parser.UnaryBranch).Left)
                    If name Is Nothing Then Return Spoiled(pos, "'some' needs the name of an exception type.")
                    target = IR.ThrowTarget.NewRaise(IR.ErrorKind.NewExceptionNamed(name))
                Else
                    Dim e As IR.Expr = Expression(node.Target)
                    If e.Type.IsTError Then Return MakeStmt(IR.StmtKind.ErrorStmt, pos)

                    Dim n As BigInteger = Nothing
                    If TryIntegerConstant(e, n) Then
                        If n.Sign < 0 OrElse n > New BigInteger(Integer.MaxValue) Then
                            Return Spoiled(e.Pos, "This is not a runtime error number.")
                        End If
                        target = IR.ThrowTarget.NewRaise(IR.ErrorKind.NewRuntimeErrorNumber(CType(n, Integer)))
                    ElseIf e.Type.IsTNamed Then
                        target = IR.ThrowTarget.NewRaiseValue(e)
                    Else
                        Return Spoiled(e.Pos, "'throw' needs an exception object, 'some' and an exception type, or a runtime error number.")
                    End If
                End If
            End If

            Dim message As FSharpOption(Of IR.Expr) = Nothing
            If node.Message IsNot Nothing Then message = Opt(Coerce(Expression(node.Message), IR.Ty.TString))

            Dim values As FSharpOption(Of IR.Expr) = Nothing
            If node.Values IsNot Nothing Then
                Dim v As IR.Expr = Expression(node.Values)
                If Not v.Type.IsTError AndAlso Not v.Type.IsTCollection Then
                    Report(v.Pos, "'with' needs a collection.")
                Else
                    values = Opt(v)
                End If
            End If

            Return MakeStmt(IR.StmtKind.NewThrow(target, message, values), pos)
        End Function

        ''' <summary>
        ''' whenever x bubble|exit|resume;
        ''' </summary>
        Private Function Whenever(node As Parser.WheneverBranch) As IR.Stmt
            Dim pos As IR.Pos = PositionOf(node.Target)
            Dim kind As IR.ErrorKind = ErrorKindOf(node.Target)
            If kind Is Nothing Then Return MakeStmt(IR.StmtKind.ErrorStmt, pos)

            Dim action As IR.WheneverAction
            Select Case node.Action
                Case Parser.WheneverAction.Bubble : action = IR.WheneverAction.Bubble
                Case Parser.WheneverAction.ExitMethod : action = IR.WheneverAction.ExitMethod
                Case Else : action = IR.WheneverAction.ResumeNext
            End Select
            Return MakeStmt(IR.StmtKind.NewWhenever(kind, action), pos)
        End Function

        ''' <summary>
        ''' name here;
        ''' </summary>
        Private Function Labelling(node As Parser.LabelBranch) As IR.Stmt
            Dim name As String = node.Identifier.Value
            Dim pos As IR.Pos = PositionOf(node.Identifier)
            If labels.ContainsKey(name) Then Return Spoiled(pos, $"The label '{name}' is already defined.")

            labels(name) = lockChain.ToArray()
            Return MakeStmt(IR.StmtKind.NewLabel(name), pos)
        End Function

        ''' <summary>
        ''' goto name; / goto case x; / goto otherwise;
        ''' </summary>
        Private Function Jumping(node As Parser.GotoBranch) As IR.Stmt
            Dim pos As IR.Pos = PositionOf(node)

            Select Case node.Kind
                Case Parser.GotoKind.Label
                    Dim name As String = DirectCast(node.Target, IdentifierLeaf).Value
                    jumps.Add(New PendingJump(name, pos, lockChain.ToArray())) ' the label may come later
                    Return MakeStmt(IR.StmtKind.NewGoto(IR.GotoTarget.NewToLabel(name)), pos)

                Case Parser.GotoKind.[Case]
                    If switches.Count = 0 Then Return Spoiled(pos, "'goto case' can only be used inside a switch.")
                    Dim value As IR.Expr = Coerce(Expression(node.Target), switches(switches.Count - 1))
                    Return MakeStmt(IR.StmtKind.NewGoto(IR.GotoTarget.NewToCase(value)), pos)

                Case Else
                    If switches.Count = 0 Then Return Spoiled(pos, "'goto otherwise' can only be used inside a switch.")
                    Return MakeStmt(IR.StmtKind.NewGoto(IR.GotoTarget.ToOtherwise), pos)
            End Select
        End Function

        ''' <summary>
        ''' Once the whole program has been walked, every goto can be matched against its label.
        ''' </summary>
        Private Sub CheckJumps()
            For Each j As PendingJump In jumps
                Dim chain As Integer() = Nothing
                If Not labels.TryGetValue(j.Name, chain) Then
                    Report(j.Pos, $"There is no label '{j.Name}'.")
                ElseIf Not StartsWith(chain, j.Chain) Then
                    Report(j.Pos, "A goto cannot jump out of a 'lock in'.")
                End If
            Next
        End Sub

        ''' <summary>
        ''' Whether the locks around a goto are all still around its label.
        ''' </summary>
        Private Shared Function StartsWith(whole As Integer(), prefix As Integer()) As Boolean
            If prefix.Length > whole.Length Then Return False
            For i As Integer = 0 To prefix.Length - 1
                If whole(i) <> prefix(i) Then Return False
            Next
            Return True
        End Function
#End Region
#Region "Expressions"
        ''' <summary>
        ''' An expression whose value is thrown away, where x++ and ++x mean the same thing.
        ''' </summary>
        Private Function Discarded(node As INode) As IR.Expr
            Dim branch As Parser.IBranch = TryCast(node, Parser.IBranch)
            If branch IsNot Nothing Then
                Select Case branch.Type
                    Case OperatorTokenType.PostfixIncrement
                        Return StepBy(DirectCast(node, Parser.UnaryBranch).Left, IR.BinaryOp.Add)
                    Case OperatorTokenType.PostfixDecrement
                        Return StepBy(DirectCast(node, Parser.UnaryBranch).Left, IR.BinaryOp.Sub)
                End Select
            End If
            Return Expression(node)
        End Function

        Private Function Expression(node As INode) As IR.Expr
            Dim pos As IR.Pos = PositionOf(node)

            ' left-associative chains are parsed in a loop but walked recursively
            If Not RuntimeHelpers.TryEnsureSufficientExecutionStack() Then _
                Return Fail(pos, "This expression is too deep to lower. Split it.")

            If TypeOf node Is Leaf Then Return Terminal(DirectCast(node, Leaf), pos)

            Dim branch As Parser.IBranch = TryCast(node, Parser.IBranch)
            If branch Is Nothing Then Return Fail(pos, $"{node.GetType().Name} cannot be lowered yet.")

            Select Case branch.Type
                ' ------------------------------------------------ unary
                Case OperatorTokenType.Identity
                    Return Arithmetic1(IR.UnaryOp.Identity, node, pos)
                Case OperatorTokenType.Negation
                    Return Arithmetic1(IR.UnaryOp.Negate, node, pos)
                Case OperatorTokenType.Complement
                    Return Arithmetic1(IR.UnaryOp.Complement, node, pos)
                Case OperatorTokenType.LogicalNegation
                    Dim x As IR.Expr = Condition(DirectCast(node, Parser.UnaryBranch).Left)
                    If x.Type.IsTError Then Return x
                    Return Negated(x)
                Case OperatorTokenType.NullForgiveness
                    ' only a compile-time hint; the representation has no nulls
                    Return Expression(DirectCast(node, Parser.UnaryBranch).Left)
                Case OperatorTokenType.PrefixIncrement
                    Return StepBy(DirectCast(node, Parser.UnaryBranch).Left, IR.BinaryOp.Add)
                Case OperatorTokenType.PrefixDecrement
                    Return StepBy(DirectCast(node, Parser.UnaryBranch).Left, IR.BinaryOp.Sub)
                Case OperatorTokenType.PostfixIncrement
                    Return PostStep(DirectCast(node, Parser.UnaryBranch).Left, IR.BinaryOp.Add, IR.BinaryOp.Sub)
                Case OperatorTokenType.PostfixDecrement
                    Return PostStep(DirectCast(node, Parser.UnaryBranch).Left, IR.BinaryOp.Sub, IR.BinaryOp.Add)
                Case OperatorTokenType.SizeOf
                    Return SizeOfName(DirectCast(node, Parser.UnaryBranch).Left, pos)
                Case OperatorTokenType.NameOfOperator
                    Dim id = TryCast(DirectCast(node, Parser.UnaryBranch).Left, IdentifierLeaf)
                    If id Is Nothing Then Return Fail(pos, "'nameof' needs a name.")
                    Return Constant(IR.ConstValue.NewCString(id.Value), IR.Ty.TString, pos)

                ' ------------------------------------------------ arithmetic
                Case OperatorTokenType.Multiplication
                    Return Binary(IR.BinaryOp.Mul, node)
                Case OperatorTokenType.Division
                    Return Binary(IR.BinaryOp.Div, node)
                Case OperatorTokenType.Remainder
                    Return Binary(IR.BinaryOp.Mod, node)
                Case OperatorTokenType.Addition
                    Return Binary(IR.BinaryOp.Add, node)
                Case OperatorTokenType.Subtraction
                    Return Binary(IR.BinaryOp.Sub, node)

                ' ------------------------------------------------ shifts and bits
                Case OperatorTokenType.LeftShift
                    Return Binary(IR.BinaryOp.Shl, node)
                Case OperatorTokenType.RightShift
                    Return Binary(IR.BinaryOp.Shr, node)
                Case OperatorTokenType.LogicalRightShift
                    Dim b = DirectCast(node, Parser.BinaryBranch)
                    Return LogicalShift(Expression(b.Left), Expression(b.Right), pos)
                Case OperatorTokenType.Conjunction
                    Return Binary(IR.BinaryOp.BitAnd, node)
                Case OperatorTokenType.InclusiveDisjunction
                    Return Binary(IR.BinaryOp.BitOr, node)
                Case OperatorTokenType.ExclusiveDisjunction
                    Return Binary(IR.BinaryOp.BitXor, node)

                ' ------------------------------------------------ comparisons
                Case OperatorTokenType.ExclusiveSuperiority
                    Return Binary(IR.BinaryOp.Gt, node)
                Case OperatorTokenType.InclusiveSuperiority
                    Return Binary(IR.BinaryOp.Ge, node)
                Case OperatorTokenType.ExclusiveInferiority
                    Return Binary(IR.BinaryOp.Lt, node)
                Case OperatorTokenType.InclusiveInferiority
                    Return Binary(IR.BinaryOp.Le, node)
                Case OperatorTokenType.Equality
                    Return Binary(IR.BinaryOp.Eq, node)
                Case OperatorTokenType.Inequality
                    Return Binary(IR.BinaryOp.Ne, node)

                ' ------------------------------------------------ logic
                Case OperatorTokenType.LogicalConjunction
                    Return ShortCircuit(IR.LogicalOp.AndAlso, node, False, False)
                Case OperatorTokenType.LogicalDisjunction
                    Return ShortCircuit(IR.LogicalOp.OrElse, node, False, False)
                Case OperatorTokenType.Implication ' a implies b = (not a) or b
                    Return ShortCircuit(IR.LogicalOp.OrElse, node, True, False)
                Case OperatorTokenType.Abjunction  ' a outside b = a and (not b)
                    Return ShortCircuit(IR.LogicalOp.AndAlso, node, False, True)
                Case OperatorTokenType.Conditional
                    Return Choose(DirectCast(node, Parser.TernaryBranch))

                ' ------------------------------------------------ assignment
                Case OperatorTokenType.Assignment
                    Return Assignment(node, Nothing)
                Case OperatorTokenType.AdditionAssignment
                    Return Assignment(node, IR.BinaryOp.Add)
                Case OperatorTokenType.SubtractionAssignment
                    Return Assignment(node, IR.BinaryOp.Sub)
                Case OperatorTokenType.MultiplicationAssignment
                    Return Assignment(node, IR.BinaryOp.Mul)
                Case OperatorTokenType.DivisionAssignment
                    Return Assignment(node, IR.BinaryOp.Div)
                Case OperatorTokenType.RemainderAssignment
                    Return Assignment(node, IR.BinaryOp.Mod)
                Case OperatorTokenType.LeftShiftAssignment
                    Return Assignment(node, IR.BinaryOp.Shl)
                Case OperatorTokenType.RightShiftAssignment
                    Return Assignment(node, IR.BinaryOp.Shr)
                Case OperatorTokenType.ConjunctionAssignment
                    Return Assignment(node, IR.BinaryOp.BitAnd)
                Case OperatorTokenType.InclusiveDisjunctionAssignment
                    Return Assignment(node, IR.BinaryOp.BitOr)
                Case OperatorTokenType.ExclusiveDisjunctionAssignment
                    Return Assignment(node, IR.BinaryOp.BitXor)
                Case OperatorTokenType.LogicalRightShiftAssignment
                    Return LogicalShiftAssignment(DirectCast(node, Parser.BinaryBranch), pos)

                ' ------------------------------------------------ brackets
                Case OperatorTokenType.Invocation
                    Return Invocation(DirectCast(node, Parser.ArgumentedBranch), pos)
                Case OperatorTokenType.Indexer
                    Return Indexing(DirectCast(node, Parser.ArgumentedBranch), pos)
                Case OperatorTokenType.TaggedIndex
                    Return TaggedIndexing(DirectCast(node, Parser.ArgumentedBranch), pos)
                Case OperatorTokenType.Unit
                    Return Constant(IR.ConstValue.CUnit, IR.Ty.TUnit, pos)
                Case OperatorTokenType.Tuple
                    Dim items = Expressions(DirectCast(node, Parser.Inflorescence).Items)
                    Dim types = ListModule.OfSeq(Of IR.Ty)(items.Select(Function(i) i.Type))
                    Return Make(IR.ExprKind.NewTuple(ListModule.OfSeq(Of IR.Expr)(items)), IR.Ty.NewTTuple(types), pos)
                Case OperatorTokenType.Collection, OperatorTokenType.Array
                    ' the representation does not tell [..] and {..} apart
                    Return Gather(DirectCast(node, Parser.Inflorescence), pos)
                Case OperatorTokenType.Mapping
                    Return Pairing(DirectCast(node, Parser.Inflorescence), pos)

                Case Else
                    Return Fail(pos, $"Operator {branch.Type.ToString()} has no counterpart in the representation yet.")
            End Select
        End Function

        Private Function Expressions(nodes As IEnumerable(Of INode)) As List(Of IR.Expr)
            Dim result As New List(Of IR.Expr)
            For Each n As INode In nodes
                result.Add(Expression(n))
            Next
            Return result
        End Function
#End Region
#Region "Leaves"
        Private Function Terminal(leaf As Leaf, pos As IR.Pos) As IR.Expr
            Select Case True
                Case TypeOf leaf Is IdentifierLeaf
                    Dim name As String = DirectCast(leaf, IdentifierLeaf).Value
                    Dim sym As IR.Symbol = Lookup(name)
                    If sym Is Nothing Then Return Fail(pos, $"'{name}' is not declared.")
                    If functions.Contains(sym.Id) Then Return Fail(pos, $"Function '{name}' can only be called.")
                    Return Make(IR.ExprKind.NewLocal(sym), sym.Type, pos)

                Case TypeOf leaf Is StringLeaf
                    Return Constant(IR.ConstValue.NewCString(DirectCast(leaf, ILeaf).Value), IR.Ty.TString, pos)
                Case TypeOf leaf Is BooleanLeaf
                    Return Constant(IR.ConstValue.NewCBool(DirectCast(leaf, NumeralLeaf(Of Boolean)).Value), IR.Ty.TBool, pos)
                Case TypeOf leaf Is KleeneanLeaf
                    Dim k As Kleenean = DirectCast(leaf, NumeralLeaf(Of Kleenean)).Value
                    Dim tri As IR.Tri = If(k.Equals(Kleenean.Yes), IR.Tri.Yes,
                                           If(k.Equals(Kleenean.No), IR.Tri.No, IR.Tri.Maybe))
                    Return Constant(IR.ConstValue.NewCKleenean(tri), IR.Ty.TKleenean, pos)
                Case TypeOf leaf Is CharLeaf
                    Return Constant(IR.ConstValue.NewCChar(DirectCast(leaf, NumeralLeaf(Of Char)).Value), IR.Ty.TChar, pos)

                ' integers: read through NumeralLeaf(Of T), as Int128Leaf shadows Value
                Case TypeOf leaf Is SignedInt8Leaf
                    Return Whole(DirectCast(leaf, NumeralLeaf(Of SByte)).Value.ToString(), 1, True, pos)
                Case TypeOf leaf Is Int8Leaf
                    Return Whole(DirectCast(leaf, NumeralLeaf(Of Byte)).Value.ToString(), 1, False, pos)
                Case TypeOf leaf Is SignedInt16Leaf
                    Return Whole(DirectCast(leaf, NumeralLeaf(Of Short)).Value.ToString(), 2, True, pos)
                Case TypeOf leaf Is Int16Leaf
                    Return Whole(DirectCast(leaf, NumeralLeaf(Of UShort)).Value.ToString(), 2, False, pos)
                Case TypeOf leaf Is SignedInt32Leaf
                    Return Whole(DirectCast(leaf, NumeralLeaf(Of Integer)).Value.ToString(), 4, True, pos)
                Case TypeOf leaf Is Int32Leaf
                    Return Whole(DirectCast(leaf, NumeralLeaf(Of UInteger)).Value.ToString(), 4, False, pos)
                Case TypeOf leaf Is SignedInt64Leaf
                    Return Whole(DirectCast(leaf, NumeralLeaf(Of Long)).Value.ToString(), 8, True, pos)
                Case TypeOf leaf Is Int64Leaf
                    Return Whole(DirectCast(leaf, NumeralLeaf(Of ULong)).Value.ToString(), 8, False, pos)
                Case TypeOf leaf Is SignedInt128Leaf
                    Return Whole(DirectCast(leaf, NumeralLeaf(Of Int128)).Value.ToString(), 16, True, pos)
                Case TypeOf leaf Is Int128Leaf
                    Return Whole(DirectCast(leaf, NumeralLeaf(Of UInt128)).Value.ToString(), 16, False, pos)

                Case TypeOf leaf Is HalfLeaf
                    Dim h As Half = DirectCast(leaf, NumeralLeaf(Of Half)).Value
                    Return Constant(IR.ConstValue.NewCFloat(CType(h, Double)), IR.Ty.THalf, pos)
                Case TypeOf leaf Is SingleLeaf
                    Dim f As Single = DirectCast(leaf, NumeralLeaf(Of Single)).Value
                    Return Constant(IR.ConstValue.NewCFloat(CDbl(f)), IR.Ty.TSingle, pos)
                Case TypeOf leaf Is DoubleLeaf
                    Return Constant(IR.ConstValue.NewCFloat(DirectCast(leaf, NumeralLeaf(Of Double)).Value), IR.Ty.TDouble, pos)
                Case TypeOf leaf Is DecimalLeaf
                    Return Constant(IR.ConstValue.NewCDecimal(DirectCast(leaf, NumeralLeaf(Of Decimal)).Value), IR.Ty.TDecimal, pos)

                Case TypeOf leaf Is Parser.ErrorLeaf
                    Return Broken(pos) ' already reported by the parser
                Case TypeOf leaf Is NothingLeaf, TypeOf leaf Is VoidLeaf
                    Return Fail(pos, "'nothing' and 'void' have no counterpart in the representation yet.")
                Case Else
                    Return Fail(pos, $"Unexpected {leaf.GetType().Name}.")
            End Select
        End Function

        Private Shared Function Whole(text As String, bytes As Integer, signed As Boolean, pos As IR.Pos) As IR.Expr
            Return Constant(IR.ConstValue.NewCInt(BigInteger.Parse(text)), IR.Ty.NewTInt(bytes, signed), pos)
        End Function
#End Region
#Region "Operators"
        Private Function Arithmetic1(op As IR.UnaryOp, node As INode, pos As IR.Pos) As IR.Expr
            Dim x As IR.Expr = Expression(DirectCast(node, Parser.UnaryBranch).Left)
            If x.Type.IsTError Then Return x

            If op.IsComplement Then
                If Not IR.TyModule.isInteger(x.Type) Then Return Fail(pos, "'~' needs an integer.")
            ElseIf Not IR.TyModule.isNumeric(x.Type) Then
                Return Fail(pos, $"A number was expected, not {IR.TyModule.name(x.Type)}.")
            ElseIf op.IsNegate Then
                ' fold negative integer literals, so 'let x : sbyte = -5;' works
                Dim n As BigInteger = Nothing
                If TryIntegerConstant(x, n) Then
                    Dim flipped As BigInteger = BigInteger.Negate(n)
                    Dim own = DirectCast(x.Type, IR.Ty.TInt)
                    If own.signed AndAlso Fits(flipped, own) Then _
                        Return Constant(IR.ConstValue.NewCInt(flipped), x.Type, pos)
                    For Each width As Integer In {4, 8, 16}
                        Dim t As IR.Ty = IR.Ty.NewTInt(width, True)
                        If width >= own.bytes AndAlso Fits(flipped, t) Then _
                            Return Constant(IR.ConstValue.NewCInt(flipped), t, pos)
                    Next
                    Return Fail(pos, "This negative number does not fit in any integer type.")
                End If
                If x.Type.IsTInt AndAlso Not DirectCast(x.Type, IR.Ty.TInt).signed Then _
                    Return Fail(pos, "Cannot negate an unsigned integer.")
            End If

            Return Make(IR.ExprKind.NewUnary(op, x), x.Type, pos)
        End Function

        Private Function Binary(op As IR.BinaryOp, node As INode) As IR.Expr
            Dim b = DirectCast(node, Parser.BinaryBranch)
            Return Combine(op, Expression(b.Left), Expression(b.Right), PositionOf(node))
        End Function

        ''' <summary>
        ''' Types a <c>Binary</c> node: both operands end up with the same type.
        ''' </summary>
        Private Function Combine(op As IR.BinaryOp, l As IR.Expr, r As IR.Expr, pos As IR.Pos) As IR.Expr
            If l.Type.IsTError OrElse r.Type.IsTError Then Return Broken(pos)

            If op.IsShl OrElse op.IsShr Then
                If Not (l.Type.IsTInt AndAlso r.Type.IsTInt) Then Return Fail(pos, "Shifts need integers.")
                If Not r.Type.Equals(l.Type) Then r = Make(IR.ExprKind.NewConvert(r), l.Type, r.Pos)
                Return Make(IR.ExprKind.NewBinary(op, l, r), l.Type, pos)
            End If

            Dim common As IR.Ty = CommonType(l, r)
            If common Is Nothing Then Return Fail(pos,
                $"No common type for {IR.TyModule.name(l.Type)} and {IR.TyModule.name(r.Type)}.")
            l = Coerce(l, common) : r = Coerce(r, common)

            Dim result As IR.Ty = common
            Dim valid As Boolean
            If op.IsEq OrElse op.IsNe Then
                valid = IR.TyModule.isNumeric(common) OrElse IR.TyModule.isBooleanLike(common) _
                    OrElse common.IsTChar OrElse common.IsTString
                result = IR.Ty.TBool
            ElseIf op.IsLt OrElse op.IsLe OrElse op.IsGt OrElse op.IsGe Then
                valid = IR.TyModule.isNumeric(common) OrElse common.IsTChar
                result = IR.Ty.TBool
            ElseIf op.IsBitAnd OrElse op.IsBitOr OrElse op.IsBitXor Then
                valid = IR.TyModule.isInteger(common) OrElse IR.TyModule.isBooleanLike(common)
            Else
                valid = IR.TyModule.isNumeric(common)
            End If

            If Not valid Then Return Fail(pos,
                $"'{IR.Printer.binarySymbol(op)}' does not work on {IR.TyModule.name(common)}.")
            Return Make(IR.ExprKind.NewBinary(op, l, r), result, pos)
        End Function

        ''' <summary>
        ''' '>>>': shift as unsigned, then convert back.
        ''' </summary>
        Private Function LogicalShift(l As IR.Expr, r As IR.Expr, pos As IR.Pos) As IR.Expr
            If l.Type.IsTError OrElse r.Type.IsTError Then Return Broken(pos)
            If Not (l.Type.IsTInt AndAlso r.Type.IsTInt) Then Return Fail(pos, "Shifts need integers.")

            Dim own = DirectCast(l.Type, IR.Ty.TInt)
            If Not own.signed Then Return Combine(IR.BinaryOp.Shr, l, r, pos)

            Dim unsigned As IR.Ty = IR.Ty.NewTInt(own.bytes, False)
            Dim shifted As IR.Expr = Combine(IR.BinaryOp.Shr, Make(IR.ExprKind.NewConvert(l), unsigned, l.Pos), r, pos)
            Return Make(IR.ExprKind.NewConvert(shifted), l.Type, pos)
        End Function

        Private Function ShortCircuit(op As IR.LogicalOp, node As INode,
                                      negateLeft As Boolean, negateRight As Boolean) As IR.Expr
            Dim b = DirectCast(node, Parser.BinaryBranch)
            Dim pos As IR.Pos = PositionOf(node)
            Dim l As IR.Expr = Condition(b.Left)
            Dim r As IR.Expr = Condition(b.Right)
            If l.Type.IsTError OrElse r.Type.IsTError Then Return Broken(pos)

            Dim result As IR.Ty = If(l.Type.IsTKleenean OrElse r.Type.IsTKleenean, IR.Ty.TKleenean, IR.Ty.TBool)
            l = Coerce(l, result) : r = Coerce(r, result)
            If negateLeft Then l = Negated(l)
            If negateRight Then r = Negated(r)
            Return Make(IR.ExprKind.NewLogical(op, l, r), result, pos)
        End Function

        ''' <summary>
        ''' c ? a : b. The parser keeps the condition in the middle child.
        ''' </summary>
        Private Function Choose(node As Parser.TernaryBranch) As IR.Expr
            Dim cond As IR.Expr = Condition(node.Middle)
            Dim a As IR.Expr = Expression(node.Left)
            Dim b As IR.Expr = Expression(node.Right)
            If cond.Type.IsTError OrElse a.Type.IsTError OrElse b.Type.IsTError Then Return Broken(cond.Pos)

            Dim common As IR.Ty = CommonType(a, b)
            If common Is Nothing Then Return Fail(a.Pos,
                $"The two results differ: {IR.TyModule.name(a.Type)} and {IR.TyModule.name(b.Type)}.")
            Return Make(IR.ExprKind.NewConditional(cond, Coerce(a, common), Coerce(b, common)), common, cond.Pos)
        End Function
#End Region
#Region "Assignment"
        ''' <summary>
        ''' Lowers an lvalue and checks that it may be written to.
        ''' </summary>
        Private Function Target(node As INode) As IR.Expr
            Dim e As IR.Expr = Expression(node)
            If e.Type.IsTError Then Return e

            If Not (e.Kind.IsLocal OrElse e.Kind.IsIndex OrElse e.Kind.IsTaggedIndex) Then _
                Return Fail(e.Pos, "This cannot be assigned to.")

            Dim root As IR.Expr = e
            Do
                If root.Kind.IsIndex Then
                    root = DirectCast(root.Kind, IR.ExprKind.Index).target
                ElseIf root.Kind.IsTaggedIndex Then
                    root = DirectCast(root.Kind, IR.ExprKind.TaggedIndex).target
                Else
                    Exit Do
                End If
            Loop

            If root.Kind.IsLocal Then
                Dim sym As IR.Symbol = DirectCast(root.Kind, IR.ExprKind.Local).Item
                If constants.Contains(sym.Id) Then Return Fail(e.Pos, $"'{sym.Name}' is a constant.")
            End If
            If e.Kind.IsIndex AndAlso root.Type.IsTString Then Return Fail(e.Pos, "Strings cannot be changed in place.")
            Return e
        End Function

        ''' <param name="op">The compound operator, or Nothing for ':='.</param>
        Private Function Assignment(node As INode, op As IR.BinaryOp) As IR.Expr
            Dim b = DirectCast(node, Parser.BinaryBranch)
            Return Store(Target(b.Left), op, Expression(b.Right), PositionOf(node))
        End Function

        Private Function Store(dest As IR.Expr, op As IR.BinaryOp, value As IR.Expr, pos As IR.Pos) As IR.Expr
            If dest.Type.IsTError OrElse value.Type.IsTError Then Return Broken(pos)

            Dim compound As FSharpOption(Of IR.BinaryOp) = Nothing
            If op Is Nothing Then
                value = Coerce(value, dest.Type)
            Else
                compound = FSharpOption(Of IR.BinaryOp).Some(op)
                If op.IsShl OrElse op.IsShr Then
                    If Not (dest.Type.IsTInt AndAlso value.Type.IsTInt) Then Return Fail(pos, "Shifts need integers.")
                    If Not value.Type.Equals(dest.Type) Then value = Make(IR.ExprKind.NewConvert(value), dest.Type, value.Pos)
                Else
                    Dim bitwise As Boolean = op.IsBitAnd OrElse op.IsBitOr OrElse op.IsBitXor
                    Dim valid As Boolean = If(bitwise,
                        IR.TyModule.isInteger(dest.Type) OrElse IR.TyModule.isBooleanLike(dest.Type),
                        IR.TyModule.isNumeric(dest.Type))
                    If Not valid Then Return Fail(pos,
                        $"'{IR.Printer.binarySymbol(op)}=' does not work on {IR.TyModule.name(dest.Type)}.")
                    value = Coerce(value, dest.Type)
                End If
            End If

            If value.Type.IsTError Then Return Broken(pos)
            Return Make(IR.ExprKind.NewAssign(dest, compound, value), dest.Type, pos)
        End Function

        Private Function LogicalShiftAssignment(node As Parser.BinaryBranch, pos As IR.Pos) As IR.Expr
            Dim dest As IR.Expr = Target(node.Left)
            If dest.Type.IsTError Then Return dest
            ' the target is read and written, which is only safe to duplicate for a plain variable
            If Not dest.Kind.IsLocal Then Return Fail(pos, "'>>>=' only works on a variable.")

            Dim shifted As IR.Expr = LogicalShift(dest, Expression(node.Right), pos)
            Return Store(dest, Nothing, shifted, pos)
        End Function

        ''' <summary>
        ''' ++x and --x become x += 1 and x -= 1.
        ''' </summary>
        Private Function StepBy(operand As INode, op As IR.BinaryOp) As IR.Expr
            Dim dest As IR.Expr = Target(operand)
            If dest.Type.IsTError Then Return dest
            If Not IR.TyModule.isNumeric(dest.Type) Then Return Fail(dest.Pos, "Only numbers can be stepped.")
            Return Store(dest, op, One(dest.Type, dest.Pos), dest.Pos)
        End Function

        ''' <summary>
        ''' x++ where the old value is used: (x += 1) - 1. Integers only, as undoing the step is
        ''' not exact for floating-point numbers.
        ''' </summary>
        Private Function PostStep(operand As INode, op As IR.BinaryOp, undo As IR.BinaryOp) As IR.Expr
            Dim stepped As IR.Expr = StepBy(operand, op)
            If stepped.Type.IsTError Then Return stepped
            If Not IR.TyModule.isInteger(stepped.Type) Then _
                Return Fail(stepped.Pos, "The old value of a non-integer x++ or x-- cannot be used yet.")
            Return Make(IR.ExprKind.NewBinary(undo, stepped, One(stepped.Type, stepped.Pos)), stepped.Type, stepped.Pos)
        End Function

        Private Shared Function One(type As IR.Ty, pos As IR.Pos) As IR.Expr
            If type.IsTInt Then Return Constant(IR.ConstValue.NewCInt(BigInteger.One), type, pos)
            If type.IsTDecimal Then Return Constant(IR.ConstValue.NewCDecimal(Decimal.One), type, pos)
            Return Constant(IR.ConstValue.NewCFloat(1.0R), type, pos)
        End Function
#End Region
#Region "Calls, indexing and collections"
        Private Function Invocation(node As Parser.ArgumentedBranch, pos As IR.Pos) As IR.Expr
            Dim args As List(Of IR.Expr) = Expressions(node.Arguments)
            Dim name = TryCast(node.Left, IdentifierLeaf)
            If name Is Nothing Then Return Fail(pos, "Only functions can be called by name for now.")

            Dim sym As IR.Symbol = Lookup(name.Value)
            If sym Is Nothing OrElse Not functions.Contains(sym.Id) Then _
                Return Fail(pos, $"'{name.Value}' is not a known function.")

            Dim callee As IR.Expr = Make(IR.ExprKind.NewLocal(sym), sym.Type, pos)
            Return Make(IR.ExprKind.NewInvoke(callee, ListModule.OfSeq(Of IR.Expr)(args)), sym.Type, pos)
        End Function

        Private Function Indexing(node As Parser.ArgumentedBranch, pos As IR.Pos) As IR.Expr
            Dim subject As IR.Expr = Expression(node.Left)
            Dim args As List(Of IR.Expr) = Expressions(node.Arguments)
            If subject.Type.IsTError OrElse args.Any(Function(a) a.Type.IsTError) Then Return Broken(pos)
            If args.Count <> 1 Then Return Fail(pos, "Exactly one index is supported.")
            If Not args(0).Type.IsTInt Then Return Fail(args(0).Pos, "An index must be an integer.")

            Dim element As IR.Ty = Nothing
            If subject.Type.IsTCollection Then
                element = DirectCast(subject.Type, IR.Ty.TCollection).Item
            ElseIf subject.Type.IsTString Then
                element = IR.Ty.TChar
            ElseIf subject.Type.IsTTuple Then
                Dim parts = DirectCast(subject.Type, IR.Ty.TTuple).Item.ToArray()
                Dim n As BigInteger = Nothing
                If Not TryIntegerConstant(args(0), n) OrElse n.Sign < 0 OrElse n >= New BigInteger(parts.Length) Then _
                    Return Fail(args(0).Pos, "A tuple needs a constant index that is in range.")
                element = parts(CType(n, Integer))
            Else
                Return Fail(pos, $"{IR.TyModule.name(subject.Type)} cannot be indexed.")
            End If

            Return Make(IR.ExprKind.NewIndex(subject, ListModule.OfSeq(Of IR.Expr)(args)), element, pos)
        End Function

        Private Function TaggedIndexing(node As Parser.ArgumentedBranch, pos As IR.Pos) As IR.Expr
            Dim subject As IR.Expr = Expression(node.Left)
            Dim tag As IR.Expr = Expression(node.Arguments(0))
            If subject.Type.IsTError OrElse tag.Type.IsTError Then Return Broken(pos)

            If subject.Type.IsTMap Then ' the tag is a key, and the result is what is stored under it
                Dim map As IR.Ty.TMap = DirectCast(subject.Type, IR.Ty.TMap)
                Dim key As IR.Expr = Coerce(tag, map.key)
                If key.Type.IsTError Then Return Broken(pos)
                Return Make(IR.ExprKind.NewTaggedIndex(subject, key), map.value, pos)
            End If

            If Not subject.Type.IsTCollection Then Return Fail(pos, "'#[ ]#' needs a map or a collection.")

            Dim element As IR.Ty = DirectCast(subject.Type, IR.Ty.TCollection).Item
            Return Make(IR.ExprKind.NewTaggedIndex(subject, tag), element, pos)
        End Function

        ''' <summary>
        ''' #[a, b]# on its own is a pair.
        ''' </summary>
        Private Function Pairing(node As Parser.Inflorescence, pos As IR.Pos) As IR.Expr
            Dim parts As List(Of IR.Expr) = Expressions(node.Items)
            If parts.Any(Function(p) p.Type.IsTError) Then Return Broken(pos)
            Return Make(IR.ExprKind.NewPair(parts(0), parts(1)), IR.Ty.NewTPair(parts(0).Type, parts(1).Type), pos)
        End Function

        ''' <summary>
        ''' The type every item can be widened to, or Nothing if there is none.
        ''' </summary>
        Private Function WidestType(items As List(Of IR.Expr)) As IR.Ty
            Dim widest As IR.Expr = items(0)
            For Each item As IR.Expr In items.Skip(1)
                Dim common As IR.Ty = CommonType(widest, item)
                If common Is Nothing Then Return Nothing
                If Not common.Equals(widest.Type) Then widest = Coerce(widest, common)
            Next
            Return widest.Type
        End Function

        ''' <summary>
        ''' [#[k, v]#, ...]: a list of pairs is a map.
        ''' </summary>
        Private Function Mapped(node As Parser.Inflorescence, pos As IR.Pos) As IR.Expr
            Dim keys As New List(Of IR.Expr)
            Dim values As New List(Of IR.Expr)
            For Each item As INode In node.Items
                Dim parts As List(Of IR.Expr) = Expressions(DirectCast(item, Parser.Inflorescence).Items)
                keys.Add(parts(0))
                values.Add(parts(1))
            Next
            If keys.Concat(values).Any(Function(e) e.Type.IsTError) Then Return Broken(pos)

            Dim keyType As IR.Ty = WidestType(keys)
            If keyType Is Nothing Then Return Fail(keys(0).Pos, "Map keys must share a type.")
            If Not Comparable(keyType) Then Return Fail(keys(0).Pos, $"{IR.TyModule.name(keyType)} cannot be a map key.")
            Dim valueType As IR.Ty = WidestType(values)
            If valueType Is Nothing Then Return Fail(values(0).Pos, "Map values must share a type.")

            Dim entries As New List(Of Tuple(Of IR.Expr, IR.Expr))
            For i As Integer = 0 To keys.Count - 1
                entries.Add(Tuple.Create(Coerce(keys(i), keyType), Coerce(values(i), valueType)))
            Next
            Return Make(IR.ExprKind.NewMapLiteral(ListModule.OfSeq(Of Tuple(Of IR.Expr, IR.Expr))(entries)),
                        IR.Ty.NewTMap(keyType, valueType), pos)
        End Function

        Private Function Gather(node As Parser.Inflorescence, pos As IR.Pos) As IR.Expr
            If node.Items.Any(Function(i) TypeOf i Is Parser.MappingBranch) Then
                If node.Items.All(Function(i) TypeOf i Is Parser.MappingBranch) Then Return Mapped(node, pos)
                Return Fail(pos, "A collection holds either pairs (making a map) or other values, not both.")
            End If

            Dim items As List(Of IR.Expr) = Expressions(node.Items)
            If items.Any(Function(i) i.Type.IsTError) Then Return Broken(pos)
            If items.Count = 0 Then Return Fail(pos, "The element type of an empty collection is unknown.")

            ' widen to the widest element
            Dim widest As IR.Expr = items(0)
            For Each item As IR.Expr In items.Skip(1)
                Dim common As IR.Ty = CommonType(widest, item)
                If common Is Nothing Then Return Fail(item.Pos, "Collection elements must share a type.")
                If Not common.Equals(widest.Type) Then widest = Coerce(widest, common)
            Next

            Dim element As IR.Ty = widest.Type
            Dim converted As New List(Of IR.Expr)
            For Each item As IR.Expr In items
                converted.Add(Coerce(item, element))
            Next
            Return Make(IR.ExprKind.NewCollection(ListModule.OfSeq(Of IR.Expr)(converted)),
                        IR.Ty.NewTCollection(element), pos)
        End Function

        Private Function SizeOfName(operand As INode, pos As IR.Pos) As IR.Expr
            Dim id = TryCast(operand, IdentifierLeaf)
            If id Is Nothing Then Return Fail(pos, "'sizeof' needs a variable or type name.")

            Dim sym As IR.Symbol = Lookup(id.Value)
            Dim type As IR.Ty = If(sym IsNot Nothing, sym.Type, TypeNamed(id.Value))
            If type Is Nothing Then Return Fail(pos, $"'{id.Value}' is not a variable or type.")

            Dim size As FSharpOption(Of Integer) = IR.TyModule.byteSize(type)
            If size Is Nothing Then Return Fail(pos, $"{IR.TyModule.name(type)} has no fixed size.")
            Return Whole(size.Value.ToString(), 4, True, pos)
        End Function
#End Region
#Region "Types and conversions"
        ''' <summary>
        ''' The type names accepted after ':' in a declaration.
        ''' </summary>
        Private Shared Function TypeNamed(name As String) As IR.Ty
            Select Case name.ToLowerInvariant()
                Case "bool", "boolean" : Return IR.Ty.TBool
                Case "kleenean" : Return IR.Ty.TKleenean
                Case "sbyte", "i8" : Return IR.Ty.NewTInt(1, True)
                Case "byte", "u8" : Return IR.Ty.NewTInt(1, False)
                Case "short", "i16" : Return IR.Ty.NewTInt(2, True)
                Case "ushort", "u16" : Return IR.Ty.NewTInt(2, False)
                Case "integer", "int", "i32" : Return IR.Ty.NewTInt(4, True)
                Case "uinteger", "uint", "u32" : Return IR.Ty.NewTInt(4, False)
                Case "long", "i64" : Return IR.Ty.NewTInt(8, True)
                Case "ulong", "u64" : Return IR.Ty.NewTInt(8, False)
                Case "quad", "i128" : Return IR.Ty.NewTInt(16, True)
                Case "uquad", "u128" : Return IR.Ty.NewTInt(16, False)
                Case "half" : Return IR.Ty.THalf
                Case "single" : Return IR.Ty.TSingle
                Case "double" : Return IR.Ty.TDouble
                Case "decimal" : Return IR.Ty.TDecimal
                Case "char", "character" : Return IR.Ty.TChar
                Case "string" : Return IR.Ty.TString
                Case "unit" : Return IR.Ty.TUnit
                Case Else : Return Nothing
            End Select
        End Function

        Private Shared Function TryIntegerConstant(e As IR.Expr, ByRef value As BigInteger) As Boolean
            If Not (e.Kind.IsConst AndAlso e.Type.IsTInt) Then Return False
            Dim c As IR.ConstValue = DirectCast(e.Kind, IR.ExprKind.Const).Item
            If Not c.IsCInt Then Return False
            value = DirectCast(c, IR.ConstValue.CInt).Item
            Return True
        End Function

        Private Shared Function Fits(value As BigInteger, type As IR.Ty) As Boolean
            Dim t = DirectCast(type, IR.Ty.TInt)
            Dim span As BigInteger = BigInteger.Pow(New BigInteger(2), t.bytes * 8)
            Dim low As BigInteger = If(t.signed, BigInteger.Negate(BigInteger.Divide(span, New BigInteger(2))), BigInteger.Zero)
            Return value >= low AndAlso value < low + span
        End Function

        ''' <summary>
        ''' Whether <paramref name="source"/> converts to <paramref name="dest"/> implicitly.
        ''' </summary>
        Private Shared Function Widens(source As IR.Ty, dest As IR.Ty) As Boolean
            If source.IsTBool Then Return dest.IsTKleenean

            If source.IsTInt Then
                Dim s = DirectCast(source, IR.Ty.TInt)
                If dest.IsTInt Then
                    Dim d = DirectCast(dest, IR.Ty.TInt)
                    If s.signed = d.signed Then Return d.bytes > s.bytes
                    Return d.signed AndAlso d.bytes > s.bytes
                End If
                If dest.IsTHalf Then Return s.bytes = 1
                Return dest.IsTSingle OrElse dest.IsTDouble OrElse dest.IsTDecimal
            End If

            If source.IsTHalf Then Return dest.IsTSingle OrElse dest.IsTDouble
            If source.IsTSingle Then Return dest.IsTDouble
            Return False
        End Function

        ''' <summary>
        ''' Whether <paramref name="e"/> can become <paramref name="dest"/> implicitly.
        ''' </summary>
        Private Shared Function Converts(e As IR.Expr, dest As IR.Ty) As Boolean
            Dim n As BigInteger = Nothing
            If dest.IsTInt AndAlso TryIntegerConstant(e, n) Then Return Fits(n, dest)
            Return e.Type.Equals(dest) OrElse Widens(e.Type, dest)
        End Function

        Private Function Coerce(e As IR.Expr, dest As IR.Ty) As IR.Expr
            If e.Type.IsTError OrElse dest.IsTError OrElse e.Type.Equals(dest) Then Return e
            If Not Converts(e, dest) Then Return Fail(e.Pos,
                $"Cannot implicitly convert {IR.TyModule.name(e.Type)} to {IR.TyModule.name(dest)}.")

            ' an integer literal that fits is simply retyped
            If dest.IsTInt AndAlso e.Kind.IsConst AndAlso e.Type.IsTInt Then Return Make(e.Kind, dest, e.Pos)
            Return Make(IR.ExprKind.NewConvert(e), dest, e.Pos)
        End Function

        ''' <summary>
        ''' The type two operands meet at, or Nothing if there is none.
        ''' </summary>
        Private Shared Function CommonType(a As IR.Expr, b As IR.Expr) As IR.Ty
            If a.Type.Equals(b.Type) Then Return a.Type

            ' a literal adapts to the other side before the other side adapts to it
            If b.Kind.IsConst AndAlso Converts(b, a.Type) Then Return a.Type
            If a.Kind.IsConst AndAlso Converts(a, b.Type) Then Return b.Type
            If Converts(b, a.Type) Then Return a.Type
            If Converts(a, b.Type) Then Return b.Type

            ' signed with unsigned: the next signed width that holds both
            If a.Type.IsTInt AndAlso b.Type.IsTInt Then
                Dim x = DirectCast(a.Type, IR.Ty.TInt)
                Dim y = DirectCast(b.Type, IR.Ty.TInt)
                Dim unsignedBytes As Integer = If(x.signed, y.bytes, x.bytes)
                If unsignedBytes < 16 Then Return IR.Ty.NewTInt(unsignedBytes * 2, True)
            End If
            Return Nothing
        End Function
#End Region
#Region "Builders"
        Private Shared Function Make(kind As IR.ExprKind, type As IR.Ty, pos As IR.Pos) As IR.Expr
            Return New IR.Expr(kind, type, pos)
        End Function

        Private Shared Function Constant(value As IR.ConstValue, type As IR.Ty, pos As IR.Pos) As IR.Expr
            Return Make(IR.ExprKind.NewConst(value), type, pos)
        End Function

        Private Shared Function MakeStmt(kind As IR.StmtKind, pos As IR.Pos) As IR.Stmt
            Return New IR.Stmt(kind, pos)
        End Function
#End Region
    End Class
End Module
