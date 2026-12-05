Option Explicit On

Imports System.Text
Imports Fonder.MurasakiUsagi.YayoiCoco.MarthaClient

Partial Public Module Interpreter
    ''' <summary>
    ''' Lexical analysis logic.
    ''' </summary>
    Public Class Lexer
        ''' <summary>
        ''' Initialises a new lexer.
        ''' </summary>
        ''' <param name="source">The source to perform lexical analysis on.</param>
        Public Sub New(source As String)
            src = source
        End Sub

        ''' <summary>
        ''' The source file.
        ''' </summary>
        Private ReadOnly src As String
        ''' <summary>
        ''' The current index.
        ''' </summary>
        Private idx As Integer = 0
        ''' <summary>
        ''' The current line.
        ''' </summary>
        Private ln As Integer = 1
        ''' <summary>
        ''' The current column.
        ''' </summary>
        Private cl As Integer = 1

        ''' <summary>   
        ''' _advs to the next token.
        ''' </summary>
        ''' <returns>A <see cref="Token"/>.</returns>
        Public Function NextToken() As Token
            While idx < src.Length AndAlso Char.IsWhiteSpace(src(idx)) : _adv() : End While
            Dim sln As Integer = ln, scl As Integer = cl
            If idx >= src.Length Then Return New Token(TokenType.EOF, "", sln, scl)

            Dim c As Char = src(idx)

            REM strings
            If c = """"c Then   ' opening double quote
                _adv()       ' skip the opening quote
                Dim t As Boolean = True
                Dim sb As New StringBuilder()

                While idx < src.Length
                    Dim ch As Char = src(idx)

                    If ch = """"c Then
                        ' closing quote found
                        _adv() : t = False
                        Exit While
                    ElseIf ch = "\"c AndAlso idx + 1 < src.Length Then
                        ' handle escape sequence
                        _adv()
                        Dim esc As Char = src(idx)
                        Select Case esc
                            Case """"c : sb.Append(""""c)
                            Case "\"c : sb.Append("\"c)
                            Case "n"c : sb.Append(vbLf)
                            Case "t"c : sb.Append(vbTab)
                                ' add more escapes as needed
                            Case Else : sb.Append(esc)
                        End Select
                        _adv()
                    Else
                        sb.Append(ch)
                        _adv()
                    End If
                End While

                If t Then Throw New UnterminatedStringSyntaxError(sln, scl, Array.Empty(Of String))

                Return New Token(TokenType.StringLiteral, sb.ToString(), sln, scl)
            End If

            REM attribute access: a's length  ('s' with a closing quote is still a character)
            If c = "'"c AndAlso idx + 1 < src.Length AndAlso src(idx + 1) = "s"c AndAlso
                (idx + 2 >= src.Length OrElse src(idx + 2) <> "'"c) Then
                _adv() : _adv()
                Return New Token(TokenType.OperatorWord, $"{CInt(OperatorTokenType.AttributeAccess)}`'s", sln, scl)
            End If

            REM lambda arrow (not an operator, so not in the table)
            If c = "="c AndAlso idx + 1 < src.Length AndAlso src(idx + 1) = ">"c Then
                _adv() : _adv()
                Return New Token(TokenType.OperatorWord, "0`=>", sln, scl)
            End If

            REM characters
            If c = "'"c Then
                _adv()   ' skip opening quote

                If idx >= src.Length Then
                    Throw New UnterminatedCharSyntaxError(sln, scl, Array.Empty(Of String))
                End If

                Dim ch As Char = src(idx), value As Char

                If ch = "\"c Then
                    ' Escape sequence
                    _adv()
                    If idx >= src.Length Then
                        Throw New WhatCharEscapeSyntaxError(sln, scl, Array.Empty(Of String))
                    End If
                    Dim esc As Char = src(idx)
                    Select Case esc
                        Case "'"c : value = "'"c
                        Case "\"c : value = "\"c
                        Case "n"c : value = vbLf
                        Case "t"c : value = vbTab
                            ' add more escapes as needed
                        Case Else : Throw New InvalidEscapeSyntaxError(sln, scl, esc)
                    End Select
                    _adv()
                Else
                    ' Normal single character
                    value = ch : _adv()
                End If

                ' Expect closing quote
                If idx >= src.Length OrElse src(idx) <> "'"c Then
                    Throw New UnterminatedCharSyntaxError(sln, scl, Array.Empty(Of String))
                End If
                _adv()

                Return New Token(TokenType.CharacterLiteral, value.ToString(), sln, scl)
            End If

            REM brackets n shi
            Select Case c
                Case "("c
                    _adv()
                    Return New Token(TokenType.LeftParen, "(", sln, scl)
                Case ")"c
                    _adv()
                    Return New Token(TokenType.RightParen, ")", sln, scl)
                Case "["c
                    _adv()
                    Return New Token(TokenType.LeftBracket, "[", sln, scl)
                Case "]"c
                    If idx + 1 >= src.Length OrElse src(idx + 1) <> "#"c Then ' ']#' is matched below
                        _adv()
                        Return New Token(TokenType.RightBracket, "]", sln, scl)
                    End If
                Case "{"c
                    _adv()
                    Return New Token(TokenType.LeftBrace, "{", sln, scl)
                Case "}"c
                    _adv()
                    Return New Token(TokenType.RightBrace, "}", sln, scl)
                Case ","c
                    _adv()
                    Return New Token(TokenType.Comma, ",", sln, scl)
                Case ";"c
                    _adv()
                    Return New Token(TokenType.Semicolon, ";", sln, scl)
            End Select

            REM numbers
            If Char.IsDigit(c) Then
                Dim x As Integer = idx, d As Boolean = False, s As Integer = 0, z As Integer = 0,
                    t As Integer = 0

                While idx < src.Length
                    Dim ic As Char = src(idx)

                    If z = 1 Then
                        If Char.IsLetter(ic) Then
                            Select Case Char.ToLower(ic)
                                Case "x"c : t = 3 ' hex
                                Case "o"c : t = 2 ' octal
                                Case "b"c : t = 1 ' binary
                                Case Else : Throw New InvalidIntPrefixSyntaxError(sln, scl, ic)
                            End Select
                            _adv()
                        End If
                        z = 2
                    ElseIf Char.IsDigit(ic) Then
                        If c = "0"c AndAlso z <> 2 Then z = 1
                        If t = 2 AndAlso (ic = "8"c OrElse ic = "9"c) Then _
                            Throw New OctalSyntaxError(sln, scl, src.Substring(x, idx - x))
                        _adv()
                    ElseIf Char.IsLetter(ic) AndAlso t = 3 AndAlso s = 0 Then
                        Select Case Char.ToLower(ic)
                            Case "a"c, "b"c, "c"c, "d"c, "e"c, "f"c
                                _adv()
                            Case Else
                                Throw New HexadecimalSyntaxError(sln, scl, src.Substring(x, idx - x))
                        End Select
                    ElseIf ic = "."c AndAlso Not d AndAlso
                        Not (idx + 1 < src.Length AndAlso src(idx + 1) = "."c) Then ' '1..5' is a range
                        If t <> 0 Then Throw New WackyPrecisionSyntaxError(sln, scl, src.Substring(x, idx - x))
                        d = True : _adv()
                    ElseIf (ic = "#"c OrElse ic = "_"c) AndAlso s = 0 Then
                        s = 1
                        If ic = "#"c AndAlso Not d Then d = True
                        _adv()
                    ElseIf s = 1 Then : _adv() : s = 2
                    Else Exit While
                    End If
                End While

                Dim lex As String = src.Substring(x, idx - x)
                Return New Token(If(d, TokenType.FloatLiteral, TokenType.NumeralLiteral), lex, sln, scl)
            End If

            REM identifiers and keywords
            If Char.IsLetter(c) OrElse c = "_"c Then
                Dim x As Integer = idx
                While idx < src.Length AndAlso (Char.IsLetterOrDigit(src(idx)) OrElse src(idx) = "_"c) : _adv() : End While
                Dim lex As String = src.Substring(x, idx - x), out As Integer
                Select Case IsImportant(lex, out)
                    Case 1 : Return New Token(TokenType.Keyword, $"{out}`" & lex, sln, scl)
                    Case 2
                        Dim canon As String = Nothing
                        If Aliases.TryGetValue(lex, canon) Then lex = canon
                        Return New Token(TokenType.OperatorWord, $"{out}`" & lex, sln, scl)
                    Case Else : Return New Token(TokenType.Identifier, lex, sln, scl)
                End Select
            End If

            REM non-word operators (e.g. +, -, *, /, ==, <=, etc.)
            Dim matchedOp As String = Nothing

            ' Find the longest matching operator key at the current position
            For Each opKey In Operators.Keys.OrderByDescending(Function(k) k.Length)
                If idx + opKey.Length <= src.Length AndAlso src.Substring(idx, opKey.Length) = opKey Then
                    matchedOp = opKey
                    Exit For
                End If
            Next

            If matchedOp IsNot Nothing Then
                For i As Integer = 1 To matchedOp.Length
                    _adv()
                Next
                Dim out As Integer
                IsImportant(matchedOp, out)
                Dim canonOp As String = Nothing
                If Aliases.TryGetValue(matchedOp, canonOp) Then matchedOp = canonOp
                Return New Token(TokenType.OperatorWord, $"{out}`{matchedOp}", sln, scl)
                Return New Token(TokenType.OperatorWord, $"{out}`{matchedOp}", sln, scl)
            End If

            REM Fallback for unknown single characters
            Dim sx As String = c.ToString()
            _adv()
            If c = "="c Then Return New Token(TokenType.EqualsSign, "=", sln, scl)
            Return New Token(TokenType.Identifier, sx, sln, scl)
        End Function

        ''' <summary>
        ''' _advs the index by 1. If a newline is encountered, also resets the 
        ''' column number and _advs the line number.
        ''' </summary>
        Private Sub _adv()
            If src(idx) = vbLf Then : ln += 1 : cl = 1 : Else : cl += 1 : End If : idx += 1
        End Sub

        ''' <summary>
        ''' Checks if the given word is a keyword or operator ("important" words).
        ''' </summary>
        ''' <param name="word">A word.</param>
        ''' <param name="out">The enumeration index if found.</param>
        ''' <returns>
        ''' 1 if it is a keyword, 2 if it is an operator, otherwise, 0.
        ''' <paramref name="out"/> comes out with the integral value of the corresponding enum
        ''' (either <see cref="KeywordTokenType"/> or <see cref="OperatorTokenType"/>).
        ''' </returns>
        Private Shared Function IsImportant(word As String, ByRef out As Integer) As Integer
            If Keywords.TryGetValue(word, out) Then : Return 1
            ElseIf Operators.TryGetValue(word, out) Then : Return 2
            Else : Return 0 : End If
        End Function
    End Class
End Module