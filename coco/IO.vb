Imports Fonder.MurasakiUsagi.ChristineChrissy
Imports Fonder.MurasakiUsagi.ChristineChrissy.Constants
Imports Fonder.MurasakiUsagi.ChristineChrissy.Terminal
Imports Fonder.MurasakiUsagi.MarthaDotty

Partial Public Module Program

    ''' <summary>
    ''' The main entry point for the Lilian program.
    ''' </summary>
    ''' <param name="args">The program arguments.</param>
    ''' <returns>
    ''' 0 if the program ended without errors; the error code of the most common error code found
    ''' in <see cref="PostOffice.LogBook"/> if otherwise.
    ''' </returns>
    Public Function Main(args As String()) As Integer
        Return ConHost.Run(Function(a) MainAsync(a).GetAwaiter().GetResult(), args, "Fonder Lilian Coco", 800, 600)
    End Function

    ''' <summary>
    ''' Reads a line from the terminal. Upon entry, the caret backtracks then replaces the line
    ''' with proper information. This Is inspired by the machine code monitor program <c>MONITOR</c>
    ''' on the Commodore VIC-20, 64 And 128.
    ''' </summary>
    Public Function ReadREPL() As Integer
        __d()

        ForegroundColor = GREY : BackgroundColor = BLACK
        Dim info As String = Prompt(required:=True), infy As String = info.ToLower()
        Dim lexer = Nothing
        If infy.StartsWith("/"c) Then
            Dim args As String() = infy.Split(" "c),
                comm As String = args(0).Substring(1)
            Select Case comm
                Case "exit" : Return -1
            End Select
        ElseIf String.IsNullOrWhiteSpace(info) Then : Return 0
        Else
            lexer = New Walker().Walk(New Parser(New Lexer(info)).Parse())
        End If

        __c()

        Dim j As Integer = Errors.Count
        If j > 0 Then : L($"! Errors have occurred. See below for details.", fore:=RED)
        Else
            j = Warnings.Count
            If j > 0 Then
                L($"! Warnings have occurred. See the warnings after the output for details.", fore:=YELLOW)
            End If
            If lexer IsNot Nothing Then
                L(Parser.PrintTree(lexer))
            Else : L("") : End If
        End If
        Return 0
    End Function

    Private Sub __c()
        CursorTop -= If(CursorTop = 0, 0, 1) : CursorLeft = 0
        Write(New String(" "c, Buf.Cols - 1)) : CursorLeft = 0
    End Sub

    Private Sub __d()
        Dim pendingE = Errors.Select(Function(e) e.Invoke()).ToArray()
        Task.WaitAll(pendingE)
        Dim pendingW = Warnings.Select(Function(e) e.Invoke()).ToArray()
        Task.WaitAll(pendingW)
        PostOffice.PostAll(Sub(msg, color) msgService.Log(msg, fore:=color))
        Errors.Clear()
    End Sub

End Module