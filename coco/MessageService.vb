Imports Fonder.MurasakiUsagi.ChristineChrissy.Terminal

''' <summary>
''' Accommodates <see cref="MarthaDotty"/>'s classes.
''' </summary>
Partial Friend Class MarthaClient
    '''<summary>
    '''Puts something to the standard output.
    '''</summary>
    '''<param name="message">The message.</param>
    '''<param name="fore">The foreground color.</param>
    '''<param name="back">The background color.</param>
    Public Sub Say(message As String, Optional fore As ConsoleColor? = Nothing, Optional back As ConsoleColor? = Nothing)
        SyncLock Buf.Gate
            Dim ofg As ConsoleColor = ForegroundColor, ob As ConsoleColor = BackgroundColor
            If (Not IsNothing(fore)) Then ForegroundColor = fore.Value
            If (Not IsNothing(back)) Then BackgroundColor = back.Value
            WriteAbove(message)
            ForegroundColor = ofg
            BackgroundColor = ob
        End SyncLock
    End Sub

    '''<summary>
    '''Puts something to the standard output with a newline.
    '''</summary>
    '''<param name="message">The message.</param>
    '''<param name="fore">The foreground color.</param>
    '''<param name="back">The background color.</param>
    Public Sub Log(message As String, Optional fore As ConsoleColor? = Nothing, Optional back As ConsoleColor? = Nothing)
        Say(message & vbCrLf, fore, back)
    End Sub
End Class