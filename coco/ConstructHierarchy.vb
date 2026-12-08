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

        REM C: if x then: ... elseif x then: ... else: ... resume;
        REM C: unless x then: ... elseunless x then: ... else: ... resume;
        REM C: (either opener can be followed by either of elseif/elseunless)
        ''' <summary>if</summary>
        C1 = 11
        ''' <summary>then</summary>
        C2 = 12
        ''' <summary>elseif</summary>
        C3 = 13
        ''' <summary>else</summary>
        C4 = 14
        ''' <summary>resume</summary>
        C5 = 15
        ''' <summary>unless</summary>
        C6 = 16
        ''' <summary>elseunless</summary>
        C7 = 17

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

        REM F: for x := a [step s] [up|down] to b: ... next;
        REM F: for each x [: T] in b: ... next;
        REM F: for each x [: T] of y [: T] in b: ... next;
        REM F: repeat from a to b: ... next;
        ''' <summary>for</summary>
        F1 = 31
        ''' <summary>foreach (one-word spelling of "for each")</summary>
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

        REM S: switch x: case a: ... case b when c: ... otherwise: ... merge;
        ''' <summary>switch</summary>
        S1 = 61
        ''' <summary>case</summary>
        S2 = 62
        ''' <summary>otherwise</summary>
        S3 = 63
        ''' <summary>merge</summary>
        S4 = 64

        REM T: try: ... catch|on x [as c]: ... finally: ... breathe;
        ''' <summary>try</summary>
        T1 = 71
        ''' <summary>catch</summary>
        T2 = 72
        ''' <summary>on</summary>
        T3 = 73
        ''' <summary>finally</summary>
        T4 = 74
        ''' <summary>breathe</summary>
        T5 = 75

        REM R: hire x : T = a: ... release;
        REM R: open a for reading|writing: ... close;
        REM R: lock in a: ... relax;
        ''' <summary>hire</summary>
        R1 = 81
        ''' <summary>release</summary>
        R2 = 82
        ''' <summary>open</summary>
        R3 = 83
        ''' <summary>close</summary>
        R4 = 84
        ''' <summary>lock</summary>
        R5 = 85
        ''' <summary>relax</summary>
        R6 = 86

        REM J: throw / whenever / goto / continue / exit / pause (and the label, x here;)
        ''' <summary>throw</summary>
        J1 = 91
        ''' <summary>whenever</summary>
        J2 = 92
        ''' <summary>goto</summary>
        J3 = 93
        ''' <summary>continue</summary>
        J4 = 94
        ''' <summary>exit</summary>
        J5 = 95
        ''' <summary>pause</summary>
        J6 = 96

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
        {"elseif", KeywordTokenType.C3},
        {"elif", KeywordTokenType.C3}, ' the old short spelling keeps working
        {"else", KeywordTokenType.C4},
        {"resume", KeywordTokenType.C5},
        {"unless", KeywordTokenType.C6},
        {"elseunless", KeywordTokenType.C7},
        {"do", KeywordTokenType.L1},
        {"while", KeywordTokenType.L2},
        {"until", KeywordTokenType.L3},
        {"loop", KeywordTokenType.L4},
        {"wend", KeywordTokenType.L5},
        {"again", KeywordTokenType.L6},
        {"for", KeywordTokenType.F1},
        {"foreach", KeywordTokenType.F2},
        {"repeat", KeywordTokenType.F3},
        {"next", KeywordTokenType.F4},
        {"let", KeywordTokenType.D1},
        {"def", KeywordTokenType.D2},
        {"print", KeywordTokenType.A1},
        {"switch", KeywordTokenType.S1},
        {"case", KeywordTokenType.S2},
        {"otherwise", KeywordTokenType.S3},
        {"merge", KeywordTokenType.S4},
        {"try", KeywordTokenType.T1},
        {"catch", KeywordTokenType.T2},
        {"on", KeywordTokenType.T3},
        {"finally", KeywordTokenType.T4},
        {"breathe", KeywordTokenType.T5},
        {"hire", KeywordTokenType.R1},
        {"release", KeywordTokenType.R2},
        {"open", KeywordTokenType.R3},
        {"close", KeywordTokenType.R4},
        {"lock", KeywordTokenType.R5},
        {"relax", KeywordTokenType.R6},
        {"throw", KeywordTokenType.J1},
        {"whenever", KeywordTokenType.J2},
        {"goto", KeywordTokenType.J3},
        {"continue", KeywordTokenType.J4},
        {"exit", KeywordTokenType.J5},
        {"pause", KeywordTokenType.J6},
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
        ''' An if or unless statement. (if a [then]?: ... resume; / unless a [then]?: ... resume;)
        ''' </summary>
        ''' <remarks>
        ''' <c>elseif</c> and <c>elseunless</c> are stored as a nested <see cref="IfStatementBranch"/>
        ''' in <see cref="Alternative"/>; <c>else</c> is stored as a <see cref="BlockBranch"/> there.
        ''' Every clause carries its own <see cref="Negative"/> flag, which is what lets the two
        ''' families mix freely in one chain.
        ''' </remarks>
        Public NotInheritable Class IfStatementBranch : Implements IParentNode
            ''' <summary>
            ''' The condition.
            ''' </summary>
            Public ReadOnly Property Condition As INode

            ''' <summary>
            ''' If <see langword="True"/>, this clause came from <c>unless</c> or <c>elseunless</c>
            ''' and its body runs when <see cref="Condition"/> is false.
            ''' </summary>
            Public ReadOnly Property Negative As Boolean

            ''' <summary>
            ''' The block that runs when the condition holds.
            ''' </summary>
            Public ReadOnly Property Body As BlockBranch

            ''' <summary>
            ''' What runs otherwise: another <see cref="IfStatementBranch"/> (elseif/elseunless), a
            ''' <see cref="BlockBranch"/> (else), or <see langword="Nothing"/>.
            ''' </summary>
            Public ReadOnly Property Alternative As INode

            ''' <summary>
            ''' Initialises a new <see cref="IfStatementBranch"/>.
            ''' </summary>
            ''' <param name="condition">The condition.</param>
            ''' <param name="body">The block that runs when the condition holds.</param>
            ''' <param name="alternative">The elseif/elseunless/else part, if any.</param>
            ''' <param name="negative">Whether the clause is an unless/elseunless.</param>
            Public Sub New(condition As INode, body As BlockBranch, alternative As INode, Optional negative As Boolean = False)
                Me.Condition = condition
                Me.Body = body
                Me.Alternative = alternative
                Me.Negative = negative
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

        ''' <summary>
        ''' One <c>case value [when guard]:</c> arm of a <see cref="SwitchStatementBranch"/>.
        ''' </summary>
        Public NotInheritable Class CaseBranch : Implements IParentNode
            ''' <summary>
            ''' The value matched against the switch subject, or <see langword="Nothing"/> for
            ''' <c>case when guard:</c>.
            ''' </summary>
            Public ReadOnly Property Value As INode

            ''' <summary>
            ''' The extra condition after <c>when</c>, or <see langword="Nothing"/>.
            ''' </summary>
            Public ReadOnly Property Guard As INode

            ''' <summary>
            ''' The statements that run when this arm is picked. Control does not fall through.
            ''' </summary>
            Public ReadOnly Property Body As BlockBranch

            ''' <summary>
            ''' Initialises a new <see cref="CaseBranch"/>.
            ''' </summary>
            ''' <param name="value">The value to match, if any.</param>
            ''' <param name="guard">The <c>when</c> condition, if any.</param>
            ''' <param name="body">The arm's statements.</param>
            Public Sub New(value As INode, guard As INode, body As BlockBranch)
                Me.Value = value : Me.Guard = guard : Me.Body = body
            End Sub

            Private ReadOnly Property Children As IEnumerable(Of INode) Implements IParentNode.Children
                Get
                    Dim kids As New List(Of INode)
                    If Value IsNot Nothing Then kids.Add(Value)
                    If Guard IsNot Nothing Then kids.Add(Guard)
                    kids.Add(Body)
                    Return kids
                End Get
            End Property
        End Class

        ''' <summary>
        ''' A switch statement. (switch x: case a: ... otherwise: ... merge;)
        ''' </summary>
        Public NotInheritable Class SwitchStatementBranch : Implements IParentNode
            ''' <summary>
            ''' The value being switched on.
            ''' </summary>
            Public ReadOnly Property Subject As INode

            ''' <summary>
            ''' The case arms, in source order.
            ''' </summary>
            Public ReadOnly Property Cases As IReadOnlyList(Of CaseBranch)

            ''' <summary>
            ''' The <c>otherwise</c> arm, or <see langword="Nothing"/>.
            ''' </summary>
            Public ReadOnly Property Otherwise As BlockBranch

            ''' <summary>
            ''' Initialises a new <see cref="SwitchStatementBranch"/>.
            ''' </summary>
            ''' <param name="subject">The value being switched on.</param>
            ''' <param name="cases">The case arms.</param>
            ''' <param name="otherwise">The default arm, if any.</param>
            Public Sub New(subject As INode, cases As IEnumerable(Of CaseBranch), otherwise As BlockBranch)
                Me.Subject = subject : Me.Cases = cases.ToList() : Me.Otherwise = otherwise
            End Sub

            Private ReadOnly Property Children As IEnumerable(Of INode) Implements IParentNode.Children
                Get
                    Dim kids As New List(Of INode) From {Subject}
                    kids.AddRange(Cases)
                    If Otherwise IsNot Nothing Then kids.Add(Otherwise)
                    Return kids
                End Get
            End Property
        End Class

        ''' <summary>
        ''' The direction descriptor of a counting for loop.
        ''' </summary>
        Public Enum ForDirection
            ''' <summary>No descriptor was written. (An error in strict grammar mode.)</summary>
            None
            ''' <summary>up to</summary>
            Up
            ''' <summary>down to</summary>
            Down
        End Enum

        ''' <summary>
        ''' A counting loop. (for x := a [step s] [up|down] to b: ... next;)
        ''' </summary>
        Public NotInheritable Class ForToBranch : Implements IParentNode
            ''' <summary>
            ''' The counter: either an assignment (<c>x := 1</c>) or just the name of an existing variable.
            ''' </summary>
            Public ReadOnly Property Counter As INode

            ''' <summary>
            ''' The interval after <c>step</c>, or <see langword="Nothing"/> for the default of 1.
            ''' </summary>
            Public ReadOnly Property Interval As INode

            ''' <summary>
            ''' The direction descriptor.
            ''' </summary>
            Public ReadOnly Property Direction As ForDirection

            ''' <summary>
            ''' The value counted to.
            ''' </summary>
            Public ReadOnly Property Limit As INode

            ''' <summary>
            ''' The loop body.
            ''' </summary>
            Public ReadOnly Property Body As BlockBranch

            ''' <summary>
            ''' Initialises a new <see cref="ForToBranch"/>.
            ''' </summary>
            ''' <param name="counter">The counter assignment or name.</param>
            ''' <param name="interval">The step, if any.</param>
            ''' <param name="direction">The direction descriptor.</param>
            ''' <param name="limit">The value counted to.</param>
            ''' <param name="body">The loop body.</param>
            Public Sub New(counter As INode, interval As INode, direction As ForDirection, limit As INode, body As BlockBranch)
                Me.Counter = counter : Me.Interval = interval : Me.Direction = direction
                Me.Limit = limit : Me.Body = body
            End Sub

            Private ReadOnly Property Children As IEnumerable(Of INode) Implements IParentNode.Children
                Get
                    Dim kids As New List(Of INode) From {Counter}
                    If Interval IsNot Nothing Then kids.Add(Interval)
                    kids.Add(Limit)
                    kids.Add(Body)
                    Return kids
                End Get
            End Property
        End Class

        ''' <summary>
        ''' A loop over a collection. (for each x [: T] [of y [: T]] in c: ... next;)
        ''' </summary>
        ''' <remarks>
        ''' The names are kept in source order: <see cref="Identifier"/> is the one before
        ''' <c>of</c> (the only one without it) and <see cref="SecondIdentifier"/> the one after.
        ''' </remarks>
        Public NotInheritable Class ForEachBranch : Implements IParentNode
            ''' <summary>
            ''' The first (or only) loop variable.
            ''' </summary>
            Public ReadOnly Property Identifier As IdentifierLeaf

            ''' <summary>
            ''' Its stated type, or <see langword="Nothing"/> if inferred.
            ''' </summary>
            Public ReadOnly Property TypeName As IdentifierLeaf

            ''' <summary>
            ''' The variable after <c>of</c>, or <see langword="Nothing"/>.
            ''' </summary>
            Public ReadOnly Property SecondIdentifier As IdentifierLeaf

            ''' <summary>
            ''' Its stated type, or <see langword="Nothing"/> if inferred.
            ''' </summary>
            Public ReadOnly Property SecondTypeName As IdentifierLeaf

            ''' <summary>
            ''' The collection iterated over.
            ''' </summary>
            Public ReadOnly Property Source As INode

            ''' <summary>
            ''' The loop body.
            ''' </summary>
            Public ReadOnly Property Body As BlockBranch

            ''' <summary>
            ''' Whether the <c>of</c> form was used.
            ''' </summary>
            Public ReadOnly Property HasSecond As Boolean
                Get
                    Return SecondIdentifier IsNot Nothing
                End Get
            End Property

            ''' <summary>
            ''' Initialises a new <see cref="ForEachBranch"/>.
            ''' </summary>
            Public Sub New(identifier As IdentifierLeaf, typeName As IdentifierLeaf,
                           secondIdentifier As IdentifierLeaf, secondTypeName As IdentifierLeaf,
                           source As INode, body As BlockBranch)
                Me.Identifier = identifier : Me.TypeName = typeName
                Me.SecondIdentifier = secondIdentifier : Me.SecondTypeName = secondTypeName
                Me.Source = source : Me.Body = body
            End Sub

            Private ReadOnly Property Children As IEnumerable(Of INode) Implements IParentNode.Children
                Get
                    Dim kids As New List(Of INode) From {Identifier}
                    If TypeName IsNot Nothing Then kids.Add(TypeName)
                    If SecondIdentifier IsNot Nothing Then kids.Add(SecondIdentifier)
                    If SecondTypeName IsNot Nothing Then kids.Add(SecondTypeName)
                    kids.Add(Source)
                    kids.Add(Body)
                    Return kids
                End Get
            End Property
        End Class

        ''' <summary>
        ''' A counterless loop. (repeat from a to b: ... next;)
        ''' </summary>
        Public NotInheritable Class RepeatBranch : Implements IParentNode
            ''' <summary>
            ''' Where the run starts.
            ''' </summary>
            Public ReadOnly Property Start As INode

            ''' <summary>
            ''' Where the run ends.
            ''' </summary>
            Public ReadOnly Property Finish As INode

            ''' <summary>
            ''' The loop body.
            ''' </summary>
            Public ReadOnly Property Body As BlockBranch

            ''' <summary>
            ''' Initialises a new <see cref="RepeatBranch"/>.
            ''' </summary>
            Public Sub New(start As INode, finish As INode, body As BlockBranch)
                Me.Start = start : Me.Finish = finish : Me.Body = body
            End Sub

            Private ReadOnly Property Children As IEnumerable(Of INode) Implements IParentNode.Children
                Get
                    Return New List(Of INode) From {Start, Finish, Body}
                End Get
            End Property
        End Class

        ''' <summary>
        ''' One <c>catch|on target [as condition]:</c> arm of a <see cref="TryStatementBranch"/>.
        ''' </summary>
        Public NotInheritable Class CatchBranch : Implements IParentNode
            ''' <summary>
            ''' The exception type or runtime error number being caught.
            ''' </summary>
            Public ReadOnly Property Target As INode

            ''' <summary>
            ''' The extra condition after <c>as</c>, or <see langword="Nothing"/>.
            ''' </summary>
            Public ReadOnly Property Filter As INode

            ''' <summary>
            ''' The statements that run when this arm catches something.
            ''' </summary>
            Public ReadOnly Property Body As BlockBranch

            ''' <summary>
            ''' <see langword="True"/> for <c>on</c>, which drops the first-class contextual items
            ''' (message, trace...) that <c>catch</c> provides.
            ''' </summary>
            Public ReadOnly Property DropsContext As Boolean

            ''' <summary>
            ''' Initialises a new <see cref="CatchBranch"/>.
            ''' </summary>
            Public Sub New(target As INode, filter As INode, body As BlockBranch, dropsContext As Boolean)
                Me.Target = target : Me.Filter = filter : Me.Body = body : Me.DropsContext = dropsContext
            End Sub

            Private ReadOnly Property Children As IEnumerable(Of INode) Implements IParentNode.Children
                Get
                    Dim kids As New List(Of INode) From {Target}
                    If Filter IsNot Nothing Then kids.Add(Filter)
                    kids.Add(Body)
                    Return kids
                End Get
            End Property
        End Class

        ''' <summary>
        ''' A try statement. (try: ... catch x: ... finally: ... breathe;)
        ''' </summary>
        Public NotInheritable Class TryStatementBranch : Implements IParentNode
            ''' <summary>
            ''' The guarded statements.
            ''' </summary>
            Public ReadOnly Property Body As BlockBranch

            ''' <summary>
            ''' The catch arms, in source order. Can be empty if there is a finally.
            ''' </summary>
            Public ReadOnly Property Catches As IReadOnlyList(Of CatchBranch)

            ''' <summary>
            ''' The finally block, or <see langword="Nothing"/>.
            ''' </summary>
            Public ReadOnly Property Cleanup As BlockBranch

            ''' <summary>
            ''' Initialises a new <see cref="TryStatementBranch"/>.
            ''' </summary>
            Public Sub New(body As BlockBranch, catches As IEnumerable(Of CatchBranch), cleanup As BlockBranch)
                Me.Body = body : Me.Catches = catches.ToList() : Me.Cleanup = cleanup
            End Sub

            Private ReadOnly Property Children As IEnumerable(Of INode) Implements IParentNode.Children
                Get
                    Dim kids As New List(Of INode) From {Body}
                    kids.AddRange(Catches)
                    If Cleanup IsNot Nothing Then kids.Add(Cleanup)
                    Return kids
                End Get
            End Property
        End Class

        ''' <summary>
        ''' A disposable scope. (hire x : T = a: ... release;)
        ''' </summary>
        Public NotInheritable Class HireBranch : Implements IParentNode
            ''' <summary>
            ''' The name of the hired object.
            ''' </summary>
            Public ReadOnly Property Identifier As IdentifierLeaf

            ''' <summary>
            ''' Its type.
            ''' </summary>
            Public ReadOnly Property TypeName As IdentifierLeaf

            ''' <summary>
            ''' The expression that creates it.
            ''' </summary>
            Public ReadOnly Property Initialiser As INode

            ''' <summary>
            ''' The statements it lives for.
            ''' </summary>
            Public ReadOnly Property Body As BlockBranch

            ''' <summary>
            ''' Initialises a new <see cref="HireBranch"/>.
            ''' </summary>
            Public Sub New(identifier As IdentifierLeaf, typeName As IdentifierLeaf, initialiser As INode, body As BlockBranch)
                Me.Identifier = identifier : Me.TypeName = typeName
                Me.Initialiser = initialiser : Me.Body = body
            End Sub

            Private ReadOnly Property Children As IEnumerable(Of INode) Implements IParentNode.Children
                Get
                    Return New List(Of INode) From {Identifier, TypeName, Initialiser, Body}
                End Get
            End Property
        End Class

        ''' <summary>
        ''' What an <c>open</c> statement opens its stream for.
        ''' </summary>
        Public Enum StreamMode
            ''' <summary>reading</summary>
            Reading
            ''' <summary>writing</summary>
            Writing
        End Enum

        ''' <summary>
        ''' A file stream scope. (open "path" for reading: ... close;)
        ''' </summary>
        Public NotInheritable Class OpenBranch : Implements IParentNode
            ''' <summary>
            ''' The path.
            ''' </summary>
            Public ReadOnly Property Path As INode

            ''' <summary>
            ''' Whether the stream reads or writes.
            ''' </summary>
            Public ReadOnly Property Mode As StreamMode

            ''' <summary>
            ''' The statements the stream is open for.
            ''' </summary>
            Public ReadOnly Property Body As BlockBranch

            ''' <summary>
            ''' Initialises a new <see cref="OpenBranch"/>.
            ''' </summary>
            Public Sub New(path As INode, mode As StreamMode, body As BlockBranch)
                Me.Path = path : Me.Mode = mode : Me.Body = body
            End Sub

            Private ReadOnly Property Children As IEnumerable(Of INode) Implements IParentNode.Children
                Get
                    Return New List(Of INode) From {Path, Body}
                End Get
            End Property
        End Class

        ''' <summary>
        ''' A mutex scope. (lock in x: ... relax;)
        ''' </summary>
        Public NotInheritable Class LockBranch : Implements IParentNode
            ''' <summary>
            ''' The object locked on.
            ''' </summary>
            Public ReadOnly Property Target As INode

            ''' <summary>
            ''' The statements that run under the lock.
            ''' </summary>
            Public ReadOnly Property Body As BlockBranch

            ''' <summary>
            ''' Initialises a new <see cref="LockBranch"/>.
            ''' </summary>
            Public Sub New(target As INode, body As BlockBranch)
                Me.Target = target : Me.Body = body
            End Sub

            Private ReadOnly Property Children As IEnumerable(Of INode) Implements IParentNode.Children
                Get
                    Return New List(Of INode) From {Target, Body}
                End Get
            End Property
        End Class

        ''' <summary>
        ''' A throw statement. (throw [name|integer] [string] [with collection];)
        ''' </summary>
        ''' <remarks>
        ''' With no <see cref="Target"/> at all, this rethrows the exception of the enclosing catch.
        ''' </remarks>
        Public NotInheritable Class ThrowBranch : Implements IParentNode, IPositioned
            ''' <summary>The source line of the <c>throw</c> keyword.</summary>
            Public ReadOnly Property Line As Integer Implements IPositioned.Line

            ''' <summary>The source column of the <c>throw</c> keyword.</summary>
            Public ReadOnly Property Column As Integer Implements IPositioned.Column

            ''' <summary>
            ''' The exception or runtime error number, or <see langword="Nothing"/>.
            ''' </summary>
            Public ReadOnly Property Target As INode

            ''' <summary>
            ''' The custom message, or <see langword="Nothing"/>.
            ''' </summary>
            Public ReadOnly Property Message As INode

            ''' <summary>
            ''' The collection after <c>with</c> that fills in the message, or <see langword="Nothing"/>.
            ''' </summary>
            Public ReadOnly Property Values As INode

            ''' <summary>
            ''' Initialises a new <see cref="ThrowBranch"/>.
            ''' </summary>
            Public Sub New(target As INode, message As INode, values As INode, line As Integer, column As Integer)
                Me.Target = target : Me.Message = message : Me.Values = values
                Me.Line = line : Me.Column = column
            End Sub

            Private ReadOnly Property Children As IEnumerable(Of INode) Implements IParentNode.Children
                Get
                    Dim kids As New List(Of INode)
                    If Target IsNot Nothing Then kids.Add(Target)
                    If Message IsNot Nothing Then kids.Add(Message)
                    If Values IsNot Nothing Then kids.Add(Values)
                    Return kids
                End Get
            End Property
        End Class

        ''' <summary>
        ''' A label. (name here;)
        ''' </summary>
        Public NotInheritable Class LabelBranch : Implements IParentNode
            ''' <summary>
            ''' The label's name.
            ''' </summary>
            Public ReadOnly Property Identifier As IdentifierLeaf

            ''' <summary>
            ''' Initialises a new <see cref="LabelBranch"/>.
            ''' </summary>
            Public Sub New(identifier As IdentifierLeaf)
                Me.Identifier = identifier
            End Sub

            Private ReadOnly Property Children As IEnumerable(Of INode) Implements IParentNode.Children
                Get
                    Return New List(Of INode) From {Identifier}
                End Get
            End Property
        End Class

        ''' <summary>
        ''' What a <c>whenever</c> statement does when the error happens.
        ''' </summary>
        Public Enum WheneverAction
            ''' <summary>bubble: throw it back up</summary>
            Bubble
            ''' <summary>exit: just close the function</summary>
            ExitMethod
            ''' <summary>resume: carry on with the next statement</summary>
            ResumeNext
        End Enum

        ''' <summary>
        ''' Visual Basic-style error handling. (whenever x (bubble|exit|resume);)
        ''' </summary>
        Public NotInheritable Class WheneverBranch : Implements IParentNode
            ''' <summary>
            ''' The exception type or runtime error number.
            ''' </summary>
            Public ReadOnly Property Target As INode

            ''' <summary>
            ''' What to do about it.
            ''' </summary>
            Public ReadOnly Property Action As WheneverAction

            ''' <summary>
            ''' Initialises a new <see cref="WheneverBranch"/>.
            ''' </summary>
            Public Sub New(target As INode, action As WheneverAction)
                Me.Target = target : Me.Action = action
            End Sub

            Private ReadOnly Property Children As IEnumerable(Of INode) Implements IParentNode.Children
                Get
                    Return New List(Of INode) From {Target}
                End Get
            End Property
        End Class

        ''' <summary>
        ''' Where a <c>goto</c> goes.
        ''' </summary>
        Public Enum GotoKind
            ''' <summary>goto name;</summary>
            Label
            ''' <summary>goto case value;</summary>
            [Case]
            ''' <summary>goto otherwise;</summary>
            Otherwise
        End Enum

        ''' <summary>
        ''' A jump. (goto name; / goto case value; / goto otherwise;)
        ''' </summary>
        Public NotInheritable Class GotoBranch : Implements IParentNode, IPositioned
            ''' <summary>The source line of the <c>goto</c> keyword.</summary>
            Public ReadOnly Property Line As Integer Implements IPositioned.Line

            ''' <summary>The source column of the <c>goto</c> keyword.</summary>
            Public ReadOnly Property Column As Integer Implements IPositioned.Column

            ''' <summary>
            ''' The kind of destination.
            ''' </summary>
            Public ReadOnly Property Kind As GotoKind

            ''' <summary>
            ''' The label name or the case value; <see langword="Nothing"/> for <c>otherwise</c>.
            ''' </summary>
            Public ReadOnly Property Target As INode

            ''' <summary>
            ''' Initialises a new <see cref="GotoBranch"/>.
            ''' </summary>
            Public Sub New(kind As GotoKind, target As INode, line As Integer, column As Integer)
                Me.Kind = kind : Me.Target = target
                Me.Line = line : Me.Column = column
            End Sub

            Private ReadOnly Property Children As IEnumerable(Of INode) Implements IParentNode.Children
                Get
                    Dim kids As New List(Of INode)
                    If Target IsNot Nothing Then kids.Add(Target)
                    Return kids
                End Get
            End Property
        End Class

        ''' <summary>
        ''' A branch that knows where it started, for statements that have no leaf to borrow a
        ''' position from.
        ''' </summary>
        Public Interface IPositioned
            ''' <summary>The source line.</summary>
            ReadOnly Property Line As Integer
            ''' <summary>The source column.</summary>
            ReadOnly Property Column As Integer
        End Interface

        ''' <summary>
        ''' A statement that is nothing but a keyword. (continue; / exit; / end; / pause;)
        ''' </summary>
        Public MustInherit Class KeywordStatementBranch : Implements IParentNode, IPositioned
            ''' <summary>The source line of the keyword.</summary>
            Public ReadOnly Property Line As Integer Implements IPositioned.Line

            ''' <summary>The source column of the keyword.</summary>
            Public ReadOnly Property Column As Integer Implements IPositioned.Column

            Protected Sub New(line As Integer, column As Integer)
                Me.Line = line : Me.Column = column
            End Sub

            Private ReadOnly Property Children As IEnumerable(Of INode) Implements IParentNode.Children
                Get
                    Return Array.Empty(Of INode)()
                End Get
            End Property
        End Class

        ''' <summary>continue;</summary>
        Public NotInheritable Class ContinueBranch
            Inherits KeywordStatementBranch

            Public Sub New(line As Integer, column As Integer)
                MyBase.New(line, column)
            End Sub
        End Class

        ''' <summary>exit;</summary>
        Public NotInheritable Class ExitBranch
            Inherits KeywordStatementBranch

            Public Sub New(line As Integer, column As Integer)
                MyBase.New(line, column)
            End Sub
        End Class

        ''' <summary>end; (stops execution altogether)</summary>
        Public NotInheritable Class EndBranch
            Inherits KeywordStatementBranch

            Public Sub New(line As Integer, column As Integer)
                MyBase.New(line, column)
            End Sub
        End Class

        ''' <summary>pause;</summary>
        Public NotInheritable Class PauseBranch
            Inherits KeywordStatementBranch

            Public Sub New(line As Integer, column As Integer)
                MyBase.New(line, column)
            End Sub
        End Class
#End Region

        ''' <summary>
        ''' Print = 'print' ( Identifier | Expression ) ';'
        ''' </summary>
        ''' <param name="inline">
        ''' If true, this is the single statement of an inline 'then'/'else' body, so the ';'
        ''' may be left out when 'elseif', 'elseunless' or 'else' comes next.
        ''' </param>
        Private Function ParsePrint(Optional inline As Boolean = False) As INode
            _chkstk() : _adv() ' 'def'

            Dim val As INode = ParseExpression()

            ExpectStatementEnd(inline)
            Return New PrintBranch(val)
        End Function


        ''' <summary>
        ''' Let = 'let' Identifier [ ( ':=' | ':' [ Identifier ] '=' ) Expression ] ';'
        ''' </summary>
        ''' <param name="inline">
        ''' If true, this is the single statement of an inline 'then'/'else' body, so the ';'
        ''' may be left out when 'elseif', 'elseunless' or 'else' comes next.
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

            ExpectStatementEnd(inline)
            Return New VariableDeclarationBranch(name, typ, init)
        End Function

        ''' <summary>
        ''' Def = 'def' Identifier ':' Identifier '=' Expression ';'
        ''' </summary>
        ''' <param name="inline">
        ''' If true, this is the single statement of an inline 'then'/'else' body, so the ';'
        ''' may be left out when 'elseif', 'elseunless' or 'else' comes next.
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

            ExpectStatementEnd(inline)
            Return New ConstDeclarationBranch(name, typ, init)
        End Function

        ''' <summary>
        ''' Whether the current token continues an if/unless chain: <c>elseif</c>, <c>elseunless</c>
        ''' or <c>else</c>.
        ''' </summary>
        Private Function AtChainContinuation() As Boolean
            Return IsKeyword(KeywordTokenType.C3, KeywordTokenType.C4, KeywordTokenType.C7)
        End Function

        ''' <summary>
        ''' Consumes the ';' of a simple statement. If this is the single statement of an inline
        ''' 'then'/'else' body, the ';' may be left out when the chain continues.
        ''' </summary>
        Private Sub ExpectStatementEnd(inline As Boolean)
            If Not (inline AndAlso AtChainContinuation()) Then ExpectSemicolon()
        End Sub

        ''' <summary>
        ''' How many enclosing constructs <c>exit</c> can leave, and how many of them are loops
        ''' (for <c>continue</c>).
        ''' </summary>
        Private exitDepth As Integer, loopDepth As Integer

        ''' <summary>
        ''' Parses a construct that <c>exit</c> can escape from (and, if <paramref name="isLoop"/>,
        ''' <c>continue</c> can restart).
        ''' </summary>
        Private Function Exitable(isLoop As Boolean, parse As Func(Of INode)) As INode
            exitDepth += 1
            If isLoop Then loopDepth += 1
            Try
                Return parse()
            Finally
                exitDepth -= 1
                If isLoop Then loopDepth -= 1
            End Try
        End Function

        ''' <summary>
        ''' If = ( 'if' | 'unless' ) Expression Body { ( 'elseif' | 'elseunless' ) Expression Body }
        ''' [ 'else' Body ] [ 'resume' ';' ]
        ''' </summary>
        ''' <remarks>
        ''' Both openers can be followed by both kinds of continuation, so
        ''' <c>unless a then x elseif b then y;</c> is one chain.
        ''' </remarks>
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
        ''' Parses 'if'/'unless'/'elseif'/'elseunless' Expression ':' Block and whatever follows it,
        ''' but not the 'resume' ';' (only the outermost <see cref="ParseIf"/> consumes that, so a
        ''' whole chain shares one).
        ''' </summary>
        ''' <param name="hasBlock">Set to true if any branch of the chain is in block form.</param>
        Private Function ParseIfChain(ByRef hasBlock As Boolean) As IfStatementBranch
            _chkstk()
            Dim negative As Boolean = IsKeyword(KeywordTokenType.C6, KeywordTokenType.C7)
            Dim family As KeywordTokenType = If(negative, KeywordTokenType.C6, KeywordTokenType.C1)
            _adv() ' 'if', 'unless', 'elseif' or 'elseunless'
            Dim cond As INode = ParseExpression()

            Dim body As BlockBranch
            If IsOperator(":") Then
                _adv()
                hasBlock = True
                body = ParseBlock(KeywordTokenType.C3, KeywordTokenType.C4, KeywordTokenType.C5, KeywordTokenType.C7, KeywordTokenType.B2)
            ElseIf IsKeyword(KeywordTokenType.C2) Then
                _adv()
                If IsOperator(":") Then ' 'then:' is just another way to open a block
                    _adv()
                    hasBlock = True
                    body = ParseBlock(KeywordTokenType.C3, KeywordTokenType.C4, KeywordTokenType.C5, KeywordTokenType.C7, KeywordTokenType.B2)
                Else
                    body = ParseInlineBody()
                End If
            Else
                Throw New ExpectedColonSyntaxError(curr.Line, curr.Column, GetKeywordSetName(family))
            End If

            Dim alternative As INode = Nothing
            If IsKeyword(KeywordTokenType.C3, KeywordTokenType.C7) Then
                alternative = ParseIfChain(hasBlock)
            ElseIf IsKeyword(KeywordTokenType.C4) Then
                _adv()
                If IsOperator(":") Then
                    _adv()
                    hasBlock = True
                    alternative = ParseBlock(KeywordTokenType.C3, KeywordTokenType.C4, KeywordTokenType.C5, KeywordTokenType.C7, KeywordTokenType.B2)
                Else
                    alternative = ParseInlineBody()
                End If
            End If

            Return New IfStatementBranch(cond, body, alternative, negative)
        End Function

        ''' <summary>
        ''' Switch = 'switch' Expression ':' { 'case' [ Expression ] [ 'when' Expression ] ':' { Statement } }
        ''' [ 'otherwise' ':' { Statement } ] 'merge' ';'
        ''' </summary>
        Private Function ParseSwitch() As INode
            _chkstk() : _adv() ' 'switch'
            Dim subject As INode = ParseExpression()
            ExpectColon(KeywordTokenType.S1)

            Dim cases As New List(Of CaseBranch)
            Dim fallback As BlockBranch = Nothing
            Do Until IsKeyword(KeywordTokenType.S4) OrElse IsKeyword(KeywordTokenType.B2) OrElse curr.Type = TokenType.EOF
                If IsKeyword(KeywordTokenType.S2) Then
                    ' nothing may follow 'otherwise'
                    If fallback IsNot Nothing Then Throw New MisplacedOtherwiseSyntaxError(curr.Line, curr.Column, Array.Empty(Of String))
                    _adv() ' 'case'
                    Dim value As INode = Nothing, guard As INode = Nothing
                    If Not IsWord("when") Then value = ParseExpression()
                    If IsWord("when") Then
                        _adv()
                        guard = ParseExpression()
                    End If
                    ExpectColon(KeywordTokenType.S2)
                    cases.Add(New CaseBranch(value, guard, ParseBlock(KeywordTokenType.S2, KeywordTokenType.S3, KeywordTokenType.S4, KeywordTokenType.B2)))
                ElseIf IsKeyword(KeywordTokenType.S3) Then
                    If fallback IsNot Nothing Then Throw New MisplacedOtherwiseSyntaxError(curr.Line, curr.Column, Array.Empty(Of String))
                    _adv() ' 'otherwise'
                    ExpectColon(KeywordTokenType.S3)
                    fallback = ParseBlock(KeywordTokenType.S2, KeywordTokenType.S3, KeywordTokenType.S4, KeywordTokenType.B2)
                Else
                    Throw New ExpectedKeywordSyntaxError(curr.Line, curr.Column, "case")
                End If
            Loop

            ExpectCloser(KeywordTokenType.S4, "merge")
            ExpectSemicolon()
            Return New SwitchStatementBranch(subject, cases, fallback)
        End Function

        ''' <summary>
        ''' Whether a step is written as a negative number.
        ''' </summary>
        Private Shared Function IsNegativeNumber(node As INode) As Boolean
            Return TypeOf node Is NegationBranch OrElse
                (TypeOf node Is Leaf AndAlso node.ToString().StartsWith("[-", StringComparison.Ordinal))
        End Function

        ''' <summary>
        ''' For = 'for' ( Assignment | Identifier ) [ 'step' Expression ] [ 'up' | 'down' ] 'to' Expression ':' { Statement } 'next' ';'<br/>
        ''' | ( 'for' 'each' | 'foreach' ) Name [ ':' Type ] [ 'of' Name [ ':' Type ] ] 'in' Expression ':' { Statement } 'next' ';'
        ''' </summary>
        Private Function ParseFor() As INode
            _chkstk()
            Dim oneWord As Boolean = IsKeyword(KeywordTokenType.F2)
            _adv() ' 'for' or 'foreach'
            If oneWord OrElse IsWord("each") Then
                If Not oneWord Then _adv() ' 'each'
                Return ParseForEach()
            End If

            ' the 'to' that ends the header is also the range operator, so it must not be swallowed
            Dim counter As INode = Without(AddressOf ParseExpression, "..")
            Dim interval As INode = Nothing
            If IsWord("step") Then
                _adv()
                interval = Without(AddressOf ParseExpression, "..")
            End If

            Dim direction As ForDirection = ForDirection.None
            If IsWord("up") Then
                direction = ForDirection.Up : _adv()
            ElseIf IsWord("down") Then
                direction = ForDirection.Down : _adv()
            End If

            If Not IsOperator("..") Then Throw New ExpectedKeywordSyntaxError(curr.Line, curr.Column, "to")
            Dim toToken As Token = curr
            If direction = ForDirection.None AndAlso SelfDocumentingMode Then
                Throw New StrictNoDirectionSyntaxError(toToken.Line, toToken.Column, Array.Empty(Of String))
            End If
            If direction <> ForDirection.None AndAlso interval IsNot Nothing AndAlso IsNegativeNumber(interval) Then
                Warnings.Add(New NegativeStepWarning(toToken.Line, toToken.Column, If(direction = ForDirection.Up, "up", "down")))
            End If
            _adv() ' 'to'

            Dim limit As INode = ParseExpression()
            ExpectColon(KeywordTokenType.F1)
            Dim body As BlockBranch = ParseBlock(KeywordTokenType.F4, KeywordTokenType.B2)
            ExpectCloser(KeywordTokenType.F4, "next")
            ExpectSemicolon()
            Return New ForToBranch(counter, interval, direction, limit, body)
        End Function

        ''' <summary>
        ''' Name [ ':' Type ], as found in the header of a for each.
        ''' </summary>
        Private Sub ParseLoopVariable(ByRef identifier As IdentifierLeaf, ByRef typeName As IdentifierLeaf)
            If curr.Type <> TokenType.Identifier Then
                errant = curr
                Throw New ExpectedIdentifierNameSyntaxError(curr.Line, curr.Column, Array.Empty(Of String))
            End If
            identifier = New IdentifierLeaf(curr) : _adv()

            typeName = Nothing
            If IsOperator(":") Then
                _adv()
                If curr.Type = TokenType.Identifier AndAlso Not IsWord("in") AndAlso Not IsWord("of") Then
                    typeName = New IdentifierLeaf(curr) : _adv()
                End If
            End If
        End Sub

        ''' <summary>
        ''' The rest of a for each, after 'for each'.
        ''' </summary>
        Private Function ParseForEach() As INode
            Dim first As IdentifierLeaf = Nothing, firstType As IdentifierLeaf = Nothing
            Dim second As IdentifierLeaf = Nothing, secondType As IdentifierLeaf = Nothing
            ParseLoopVariable(first, firstType)
            If IsWord("of") Then
                _adv()
                ParseLoopVariable(second, secondType)
            End If
            ExpectWord("in")

            Dim source As INode = ParseExpression()
            ExpectColon(KeywordTokenType.F1)
            Dim body As BlockBranch = ParseBlock(KeywordTokenType.F4, KeywordTokenType.B2)
            ExpectCloser(KeywordTokenType.F4, "next")
            ExpectSemicolon()
            Return New ForEachBranch(first, firstType, second, secondType, source, body)
        End Function

        ''' <summary>
        ''' Repeat = 'repeat' 'from' Expression 'to' Expression ':' { Statement } 'next' ';'
        ''' </summary>
        Private Function ParseRepeat() As INode
            _chkstk() : _adv() ' 'repeat'
            ExpectWord("from")
            Dim start As INode = Without(AddressOf ParseExpression, "..")
            If Not IsOperator("..") Then Throw New ExpectedKeywordSyntaxError(curr.Line, curr.Column, "to")
            _adv() ' 'to'

            Dim finish As INode = ParseExpression()
            ExpectColon(KeywordTokenType.F3)
            Dim body As BlockBranch = ParseBlock(KeywordTokenType.F4, KeywordTokenType.B2)
            ExpectCloser(KeywordTokenType.F4, "next")
            ExpectSemicolon()
            Return New RepeatBranch(start, finish, body)
        End Function

        ''' <summary>
        ''' A block inside a try: it ends at any arm or at the terminator.
        ''' </summary>
        Private Function ParseTryBlock() As BlockBranch
            Return ParseBlock(KeywordTokenType.T2, KeywordTokenType.T3, KeywordTokenType.T4, KeywordTokenType.T5, KeywordTokenType.B2)
        End Function

        ''' <summary>
        ''' Try = 'try' ':' { Statement } { ( 'catch' | 'on' ) Expression [ 'as' Expression ] ':' { Statement } }
        ''' [ 'finally' ':' { Statement } ] 'breathe' ';'
        ''' </summary>
        Private Function ParseTry() As INode
            _chkstk() : _adv() ' 'try'
            ExpectColon(KeywordTokenType.T1)
            Dim body As BlockBranch = ParseTryBlock()

            Dim catches As New List(Of CatchBranch)
            Do While IsKeyword(KeywordTokenType.T2, KeywordTokenType.T3)
                Dim dropsContext As Boolean = IsKeyword(KeywordTokenType.T3)
                _adv() ' 'catch' or 'on'
                Dim target As INode = ParseExpression()
                Dim filter As INode = Nothing
                If IsWord("as") Then
                    _adv()
                    filter = ParseExpression()
                End If
                ExpectColon(KeywordTokenType.T2)
                catches.Add(New CatchBranch(target, filter, ParseTryBlock(), dropsContext))
            Loop

            Dim cleanup As BlockBranch = Nothing
            If IsKeyword(KeywordTokenType.T4) Then
                _adv()
                ExpectColon(KeywordTokenType.T4)
                cleanup = ParseTryBlock()
            End If

            ' a try that neither catches nor cleans up does nothing
            If catches.Count = 0 AndAlso cleanup Is Nothing Then
                Throw New ExpectedKeywordSyntaxError(curr.Line, curr.Column, "catch, on or finally")
            End If

            ExpectCloser(KeywordTokenType.T5, "breathe")
            ExpectSemicolon()
            Return New TryStatementBranch(body, catches, cleanup)
        End Function

        ''' <summary>
        ''' Hire = 'hire' Identifier ':' Identifier '=' Expression ':' { Statement } 'release' ';'
        ''' </summary>
        Private Function ParseHire() As INode
            _chkstk() : _adv() ' 'hire'
            If curr.Type <> TokenType.Identifier Then
                errant = curr
                Throw New ExpectedIdentifierNameSyntaxError(curr.Line, curr.Column, Array.Empty(Of String))
            End If
            Dim name As New IdentifierLeaf(curr) : _adv()

            If Not IsOperator(":") Then Throw New ExpectedIdentifierTypeSyntaxError(curr.Line, curr.Column, Array.Empty(Of String))
            _adv()
            If curr.Type <> TokenType.Identifier Then
                Throw New ExpectedIdentifierTypeSyntaxError(curr.Line, curr.Column, Array.Empty(Of String))
            End If
            Dim typ As New IdentifierLeaf(curr) : _adv()

            If curr.Type <> TokenType.EqualsSign Then
                Throw New ExpectedExpressionSyntaxError(curr.Line, curr.Column, name.Value)
            End If
            _adv()
            Dim init As INode = ParseExpression()

            ExpectColon(KeywordTokenType.R1)
            Dim body As BlockBranch = ParseBlock(KeywordTokenType.R2, KeywordTokenType.B2)
            ExpectCloser(KeywordTokenType.R2, "release")
            ExpectSemicolon()
            Return New HireBranch(name, typ, init, body)
        End Function

        ''' <summary>
        ''' Open = 'open' Expression 'for' ( 'reading' | 'writing' ) ':' { Statement } 'close' ';'
        ''' </summary>
        Private Function ParseOpen() As INode
            _chkstk() : _adv() ' 'open'
            Dim path As INode = ParseExpression()

            If Not IsKeyword(KeywordTokenType.F1) Then Throw New ExpectedKeywordSyntaxError(curr.Line, curr.Column, "for")
            _adv() ' 'for'

            Dim mode As StreamMode
            If IsWord("reading") Then
                mode = StreamMode.Reading
            ElseIf IsWord("writing") Then
                mode = StreamMode.Writing
            Else
                Throw New ExpectedKeywordSyntaxError(curr.Line, curr.Column, "reading or writing")
            End If
            _adv()

            ExpectColon(KeywordTokenType.R3)
            Dim body As BlockBranch = ParseBlock(KeywordTokenType.R4, KeywordTokenType.B2)
            ExpectCloser(KeywordTokenType.R4, "close")
            ExpectSemicolon()
            Return New OpenBranch(path, mode, body)
        End Function

        ''' <summary>
        ''' Lock = 'lock' 'in' Expression ':' { Statement } 'relax' ';'
        ''' </summary>
        Private Function ParseLock() As INode
            _chkstk() : _adv() ' 'lock'
            ExpectWord("in")
            Dim target As INode = ParseExpression()

            ExpectColon(KeywordTokenType.R5)
            Dim body As BlockBranch = ParseBlock(KeywordTokenType.R6, KeywordTokenType.B2)
            ExpectCloser(KeywordTokenType.R6, "relax")
            ExpectSemicolon()
            Return New LockBranch(target, body)
        End Function

        ''' <summary>
        ''' Throw = 'throw' [ Expression ] [ String ] [ 'with' Expression ] ';'
        ''' </summary>
        Private Function ParseThrow(inline As Boolean) As INode
            _chkstk()
            Dim at As Token = curr
            _adv() ' 'throw'
            Dim target As INode = Nothing, message As INode = Nothing, values As INode = Nothing

            ' a bare 'throw;' rethrows, and a leading string is the message of a bare throw
            If curr.Type <> TokenType.Semicolon AndAlso curr.Type <> TokenType.StringLiteral AndAlso
               Not IsWord("with") AndAlso Not AtChainContinuation() Then
                target = ParseExpression()
            End If
            If curr.Type = TokenType.StringLiteral Then message = ParseExpression()
            If IsWord("with") Then
                _adv()
                values = ParseExpression()
            End If

            ExpectStatementEnd(inline)
            Return New ThrowBranch(target, message, values, at.Line, at.Column)
        End Function

        ''' <summary>
        ''' Whenever = 'whenever' Expression ( 'bubble' | 'exit' | 'resume' ) ';'
        ''' </summary>
        Private Function ParseWhenever(inline As Boolean) As INode
            _chkstk() : _adv() ' 'whenever'
            Dim target As INode = ParseExpression()

            Dim action As WheneverAction
            If IsWord("bubble") Then
                action = WheneverAction.Bubble
            ElseIf IsKeyword(KeywordTokenType.J5) Then
                action = WheneverAction.ExitMethod
            ElseIf IsKeyword(KeywordTokenType.C5) Then
                action = WheneverAction.ResumeNext
            Else
                Throw New ExpectedKeywordSyntaxError(curr.Line, curr.Column, "bubble, exit or resume")
            End If
            _adv()

            ExpectStatementEnd(inline)
            Return New WheneverBranch(target, action)
        End Function

        ''' <summary>
        ''' Goto = 'goto' ( Identifier | 'case' Expression | 'otherwise' ) ';'
        ''' </summary>
        Private Function ParseGoto(inline As Boolean) As INode
            _chkstk()
            Dim at As Token = curr
            _adv() ' 'goto'
            Dim kind As GotoKind, target As INode = Nothing

            If IsKeyword(KeywordTokenType.S2) Then
                _adv()
                kind = GotoKind.[Case]
                target = ParseExpression()
            ElseIf IsKeyword(KeywordTokenType.S3) Then
                _adv()
                kind = GotoKind.Otherwise
            ElseIf curr.Type = TokenType.Identifier Then
                kind = GotoKind.Label
                target = New IdentifierLeaf(curr) : _adv()
            Else
                errant = curr
                Throw New ExpectedIdentifierNameSyntaxError(curr.Line, curr.Column, Array.Empty(Of String))
            End If

            ExpectStatementEnd(inline)
            Return New GotoBranch(kind, target, at.Line, at.Column)
        End Function

        ''' <summary>
        ''' Continue / Exit / End / Pause = keyword ';'
        ''' </summary>
        Private Function ParseKeywordStatement(kind As KeywordTokenType, inline As Boolean) As INode
            Dim at As Token = curr
            If kind = KeywordTokenType.J4 AndAlso loopDepth = 0 Then
                Throw New ContinueOutsideLoopSyntaxError(at.Line, at.Column, Array.Empty(Of String))
            End If
            If kind = KeywordTokenType.J5 AndAlso exitDepth = 0 Then
                Throw New ExitOutsideBlockSyntaxError(at.Line, at.Column, Array.Empty(Of String))
            End If
            _adv()
            ExpectStatementEnd(inline)

            Select Case kind
                Case KeywordTokenType.J4 : Return New ContinueBranch(at.Line, at.Column)
                Case KeywordTokenType.J5 : Return New ExitBranch(at.Line, at.Column)
                Case KeywordTokenType.J6 : Return New PauseBranch(at.Line, at.Column)
                Case Else : Return New EndBranch(at.Line, at.Column)
            End Select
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