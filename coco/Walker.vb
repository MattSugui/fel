Option Explicit On
Imports System.Data
Imports System.Text
Imports Fonder.MurasakiUsagi.YayoiCoco.MarthaClient
Imports Fonder.MurasakiUsagi.LilianBunnie.Extensions

Partial Public Module Interpreter
    ''' <summary>
    ''' The walker logic.
    ''' </summary>
    ''' <remarks>
    ''' The walker is a part of the parser where it traverses an abstract syntax tree to generate
    ''' either IL (for LilianBunnie for instance) or another language. In this case, it generates
    ''' a between-stage between actual Lilian IL (or FEI) and the language itself, meant for later
    ''' consumption by other interpreters such as Lilian or transpilers like Sasha (FEL-C#).
    ''' </remarks>
    Public Class Walker

    End Class
End Module