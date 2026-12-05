Option Explicit On : Option Compare Binary
Imports Fonder.MurasakiUsagi.YayoiCoco.MarthaClient
Imports System.Numerics

Partial Public Module Interpreter
    Partial Public Structure Token
        ''' <summary>
        ''' Converts a binary literal into its value and passes it back.
        ''' </summary>
        ''' <param name="t">The token.</param>
        ''' <param name="size">The size of the integer.</param>
        ''' <returns></returns>
        Private Shared Function _cnv_bin(t As Token, size As Integer) As Token
            Dim s As String = t.Value.Substring(2), n As BigInteger = 0, p As Integer = 1

            ' assumptions
            Select Case True
                Case size = 1 : If s.Length > 8 Then GoTo Fail
                Case size = 2 : If s.Length > 16 Then GoTo Fail
                Case size = 4 : If s.Length > 32 Then GoTo Fail
                Case size = 8 : If s.Length > 64 Then GoTo Fail
                Case size = 16 : If s.Length > 128 Then GoTo Fail
                Case Else
                    Throw New IrregularBinarySyntaxError(t.Line, t.Column, s)
            End Select
            GoTo Succ
Fail:       Throw New LengthyBinarySyntaxError(t.Line, t.Column, s, size * 4, size)
Succ:       For i = s.Length - 1 To 0 Step -1
                n += -(s(i) = "1"c) * p ' man i hate vb's -1 = true
                p *= 2
            Next

            Return New Token(t.Type, n.ToString(), t.Line, t.Column)
        End Function

        ''' <summary>
        ''' Converts a hexadecimal literal into its value and passes it back.
        ''' </summary>
        ''' <param name="t">The token.</param>
        ''' <param name="size">The size of the integer.</param>
        ''' <returns></returns>
        Private Shared Function _cnv_hex(t As Token, size As Integer) As Token
            Dim s As String = t.Value.Substring(2), n As BigInteger = 0, p As Integer = 1

            ' assumptions
            Select Case True
                Case size = 1 : If s.Length > 2 Then GoTo Fail
                Case size = 2 : If s.Length > 4 Then GoTo Fail
                Case size = 4 : If s.Length > 8 Then GoTo Fail
                Case size = 8 : If s.Length > 16 Then GoTo Fail
                Case size = 16 : If s.Length > 32 Then GoTo Fail
                Case Else
                    Throw New IrregularBinarySyntaxError(t.Line, t.Column, s)
            End Select
            GoTo Succ
Fail:       Throw New LengthyHexadecimalSyntaxError(t.Line, t.Column, s, size * 2, size)
Succ:       For i = s.Length - 1 To 0 Step -1
                Select Case s(i)
                    Case "0"c To "9"c : n += (AscW(s(i)) - AscW("0"c)) * p
                    Case "A"c To "F"c : n += (AscW(s(i)) - AscW("A"c) + 10) * p
                    Case "a"c To "f"c : n += (AscW(s(i)) - AscW("a"c) + 10) * p
                    Case Else : Throw New HexadecimalSyntaxError(t.Line, t.Column, s)
                End Select
                p *= 16
            Next

            Return New Token(t.Type, n.ToString(), t.Line, t.Column)
        End Function

        ''' <summary>
        ''' Converts an octal literal into its value and passes it back.
        ''' </summary>
        ''' <param name="t">The token.</param>
        ''' <param name="size">The size of the integer.</param>
        ''' <returns></returns>
        Private Shared Function _cnv_oct(t As Token, size As Integer) As Token
            Dim s As String = t.Value.Substring(2), n As BigInteger = 0, p As Integer = 1

            ' assumptions
            Select Case True
                Case size = 1 : If s.Length > 3 Then GoTo Fail
                Case size = 2 : If s.Length > 6 Then GoTo Fail
                Case size = 4 : If s.Length > 11 Then GoTo Fail
                Case size = 8 : If s.Length > 22 Then GoTo Fail
                Case size = 16 : If s.Length > 43 Then GoTo Fail
                Case Else
                    Throw New IrregularBinarySyntaxError(t.Line, t.Column, s)
            End Select

            GoTo Succ
Fail:       Throw New LengthyOctalSyntaxError(t.Line, t.Column, s, (size * 8) \ 3, size)
Succ:       For i = s.Length - 1 To 0 Step -1
                Select Case s(i)
                    Case "0"c To "7"c : n += (AscW(s(i)) - AscW("0"c)) * p
                    Case Else : Throw New OctalSyntaxError(t.Line, t.Column, s)
                End Select
                p *= 8
            Next

            Return New Token(t.Type, n.ToString(), t.Line, t.Column)
        End Function
    End Structure
End Module