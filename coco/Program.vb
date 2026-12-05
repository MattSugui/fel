Option Explicit On : Option Compare Text

Imports System.IO
Imports System.Reflection
Imports System.Security.Cryptography
Imports Fonder.MurasakiUsagi.ChristineChrissy
Imports Fonder.MurasakiUsagi.ChristineChrissy.Terminal
Imports Fonder.MurasakiUsagi.MarthaDotty
Imports Fonder.MurasakiUsagi.YayoiCoco.MarthaClient

Partial Public Module Program

    ''' <summary>
    ''' A representation of the Martha messaging service.
    ''' </summary>
    Private ReadOnly msgService As New MarthaClient()

    ''' <summary>
    ''' The town crier (i.e., the broadcaster of compiler messages).
    ''' </summary>
    Friend ReadOnly crier As New CrierAsync()

    ''' <summary>
    ''' The main entry point for the Lilian program. (Asynchronous chain)
    ''' </summary>
    ''' <param name="args">The program arguments.</param>
    ''' <returns>
    ''' 0 if the program ended without errors; the error code of the most common error code found
    ''' in <see cref="PostOffice.LogBook"/> if otherwise.
    ''' </returns>
    Public Async Function MainAsync(args As String()) As Task(Of Integer)
        If Assembly.GetExecutingAssembly().GetCustomAttribute(Of AssemblyInformationalVersionAttribute)() _
            .InformationalVersion.Contains("releaseman") Then ReleaseMode = True ' do everything at runtime lmao

        L(verarr(0), fore:=ConsoleColor.Red)
        L(verarr(1), fore:=ConsoleColor.Green)
        L(verarr(2) & vbCrLf, fore:=ConsoleColor.Blue)

        Dim postOffice As PostOffice = Nothing, erry As InterpreterError = Nothing

        Host.Ready = True

        Dim z As String = Prompt("Parsing test. Would you like stricter grammar?")
        If z = "y" Then SelfDocumentingMode = True

        L(If(SelfDocumentingMode, "Strict grammar is turned on.", "Strict grammar is turned off."))

        Dim a As String = Prompt("Parsing test. Would you like to pass in a full file for full file parsing? [Y/?]")
        If a = "y" Then : CompilationMode = True : Else : GoTo REPL : End If
        InitialiseComponent(postOffice)
        'Await crier.BroadcastAsync(MessageEventArgs.Create(1))

        Dim s As String : Do : s = Prompt("Input file name here", True) : Loop Until File.Exists(s)
        Dim fff As String = File.ReadAllText(s)
        L(fff, fore:=ConsoleColor.Magenta)
        L(Parser.PrintTree(New Parser(New Lexer(fff)).Parse))

        For Each e In Errors : Await e.Invoke : Next
        PostOffice.PostAll(Sub(msg, color) msgService.Log(msg, fore:=color))

        Return 0

REPL:
        InitialiseComponent(postOffice)
        'Await crier.BroadcastAsync(MessageEventArgs.Create(0))

        Dim b As String = Prompt("Would you like to overflow the stack? [Y/?]")
        If b = "y" Then : Dim f As Integer = 1
            Do
                Dim n As Integer = f
                Dim src As String = "a := " & New String("-"c, n) & "x;"
                Call New Parser(New Lexer(src)).Parse() : f += 1
                L($"Attempt {f} {New String(".", f Mod 4)}") : CursorLeft = 0 : CursorTop -= 1
            Loop Until Errors.Count > 0
        End If

        Call FuckOff()

        L($"Hint:
Correct syntax in this version is a .= b [ . c ];
where a is an identifier, .= an assignment operator,
b and c the operands and . is an inner operator.
All C# operators are here.
{If(SelfDocumentingMode, "You are in SelfDocumentingMode. Do not end ifs with ends, just resumes.", "")}
Type ""/exit"" to exit", ConsoleColor.Green)

        While True
            Select Case ReadREPL()
                Case -1 : GoTo _end
            End Select
        End While
_end:
        'Await crier.BroadcastAsync(MessageEventArgs.Create(0))
        If CompilationMode = True Then PostOffice.PostAll(Sub(msg, color) msgService.Log(msg, fore:=color))
        Return 0
    End Function

#Region "Nutrition information"
    ''' <summary>
    ''' Stub to kick off the messaging system.
    ''' </summary>
    ''' <param name="po">An instance of <see cref="PostOffice"/>.</param>
    Private Sub InitialiseComponent(ByRef po As PostOffice)
        crier.StartLoop()
        po = New PostOffice(Sub(msg, color) msgService.Log(msg, fore:=color), compilationMode:=CompilationMode, padding:=False)
        AddHandler crier.OnInformation, AddressOf po.PostInformation
        AddHandler crier.OnWarning, AddressOf po.PostWarning
        AddHandler crier.OnError, AddressOf po.PostError
    End Sub
    ''' <summary>
    ''' Is flipped on if the release tag says "releaseman"; otherwise, treat this as a beta.
    ''' </summary>
    ''' <remarks>
    ''' Release candidates are exempt from being called betas due to technicalities. That's why they're called
    ''' <em>release</em> candidates.
    ''' </remarks>
    Friend Property ReleaseMode As Boolean

    ''' <summary>
    ''' If flipped on, all source files in this session have to be in strict grammar mode
    ''' (using <c>option grammar high</c>) which means no general block statements and a high
    ''' preference for wordy operations over C/ALGOL-style syntax (e.g., <c>let x be 0;</c>
    ''' instead of <em>just</em> <c>x := 0;</c>; however <c>a += b;</c> is still much preferred over
    ''' <c>add b to a;</c>).
    ''' </summary>
    ''' <remarks>
    ''' Other restrictions include explicitly indicating declaration style (<c>option declaration implicit</c>,
    ''' almost like VB's <see langword="Option"/> <see langword="Implicit"/> <see langword="On"/>),
    ''' the termination of the final statement, whether an end statement or any other statement, in a
    ''' full stop (like in ALGOL and Pascal) and COBOL/ALGOL/Ada-style frontloading of variable
    ''' declarations before using any of them in a control body instead of declaring them anywhere
    ''' in the body like in C.
    ''' </remarks>
    Friend Property SelfDocumentingMode As Boolean

    ''' <summary>
    ''' The version string. Set once to prevent memory yummy
    ''' </summary>
    Friend ReadOnly ver As String = $"{My.Resources.Title}" & vbCrLf &
            "Version " & Assembly.GetExecutingAssembly().GetName().Version.ToString() + If(ReleaseMode, "", " (for testing purposes only)") & vbCrLf &
            Assembly.GetExecutingAssembly().GetCustomAttribute(Of AssemblyCopyrightAttribute)().Copyright

    ''' <summary>
    ''' The same as <see cref="ver"/> but split by newlines.
    ''' </summary>
    Friend ReadOnly verarr As String() = ver.Split(vbLf)

    ''' <summary>
    ''' The logo that appears at the top of the prompt.
    ''' </summary>
    <Obsolete> Friend ReadOnly logo As String = "  ___             _ 
 / __)           (_)
| |__ ____  ____  _ 
|  __)  _ \|    \| |
| |  | | | | | | | |
|_|  |_| |_|_|_|_|_|             
"
#End Region

    ''' <summary>
    ''' Indicates whether the program is in compilation mode. If <see langword="true"/>, the program
    ''' will not prompt for input and will instead execute the code file(s) provided in the
    ''' program arguments. This is the default whenever there <em>are</em> program arguments. If
    ''' <see langword="false"/>, the program will instead run in REPL mode where code is sent in one
    ''' at a time, with errors immediately appearing if any.
    ''' </summary>
    Public Property CompilationMode As Boolean = False

    ''' <summary>
    ''' Stub to print every error stored in <see cref="Errors"/>.
    ''' </summary>
    Public Async Sub FuckOff()
        For Each e In Errors
            Await crier.BroadcastAsync(If(e.Line = -1 OrElse e.Col = -1,
            MessageEventArgs.Create_ByCodeArgs(e.Code, e.MessageParams),
            MessageEventArgs.Create_ByCodeArgsAndLoc(e.Code, e.Line, e.Col, e.MessageParams)))  ' same Create_ByCodeArgsAndLoc call you already use
        Next : Errors.Clear()
    End Sub

    ''' <summary>
    ''' Puts something to the standard output.
    ''' </summary>
    ''' <param name="message">The message.</param>
    ''' <param name="fore">The foreground color.</param>
    ''' <param name="back">The background color.</param>
    Public Sub S(message As String, Optional fore As ConsoleColor? = Nothing, Optional back As ConsoleColor? = Nothing)
        msgService.Say(message, fore, back)
    End Sub

    ''' <summary>
    ''' Puts something to the standard output with a newline. Passing nothing to <paramref name="message"/>
    ''' is in effect just skipping a line.
    ''' </summary>
    ''' <param name="message">The message.</param>
    ''' <param name="fore">The foreground color.</param>
    ''' <param name="back">The background color.</param>
    Public Sub L(message As String, Optional fore As ConsoleColor? = Nothing, Optional back As ConsoleColor? = Nothing)
        msgService.Log(message, fore, back)
    End Sub

    ''' <summary>
    ''' Puts "&gt;" to the standard output to prompt the user for an input. This can be
    ''' optionally preceded by a message.
    ''' </summary>
    ''' <remarks>
    ''' Prompt(required:<see langword="true"/>) without any message is functionally
    ''' the same as sending nothing to the REPL and it just spitting out another prompt.
    ''' </remarks>
    ''' <param name="message">The message to display before the prompt.</param>
    ''' <param name="required">Indicates whether the input is required. If <see langword="true"/>,
    ''' the prompt will be repeated until the user gives an answer.</param>
    Private Function Prompt(Optional message As String = Nothing, Optional required As Boolean = False) As String
        Dim answer As String
        Do
            Write(If(Not String.IsNullOrEmpty(message), message & " ", "") & "> ")
            answer = ReadLine()
        Loop While required AndAlso String.IsNullOrEmpty(answer)
        Return answer
    End Function
End Module
