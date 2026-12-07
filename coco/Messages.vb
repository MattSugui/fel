Imports Fonder.MurasakiUsagi.MarthaDotty

Friend Partial Class MarthaClient
    Shared Sub New()
        MessageEventArgs.Prefabs = New List(Of MessageEventArgs) From
        {
            new MessageEventArgs(code:= 0, message:= "We're chill.", type:= MessageType.Info),
            new MessageEventArgs(code:= 1, message:= "Undefined internal error. Get a programmer!", type:= MessageType.Error),
            new MessageEventArgs(code:= 2, message:= "Unexpected token '{0}'.", type:= MessageType.Error),
            new MessageEventArgs(code:= 3, message:= "Ternary expression incomplete; where's '{0}'?", type:= MessageType.Error),
            new MessageEventArgs(code:= 4, message:= "Unclosed group expression.", type:= MessageType.Error),
            new MessageEventArgs(code:= 5, message:= "Unterminated string.", type:= MessageType.Error),
            new MessageEventArgs(code:= 6, message:= "Unclosed character literal.", type:= MessageType.Error),
            new MessageEventArgs(code:= 7, message:= "What are you escaping?", type:= MessageType.Error),
            new MessageEventArgs(code:= 8, message:= "Invalid escape sequence '{0}'.", type:= MessageType.Error),
            new MessageEventArgs(code:= 9, message:= "File never ends, apparently?", type:= MessageType.Error),
            new MessageEventArgs(code:= 10, message:= "{0} requires {1} to be {2}, but has instead found {3}.", type:= MessageType.Error),
            new MessageEventArgs(code:= 11, message:= "'{0}' appeared as an invalid keyword, but has reached this far. This is not normal behaviour. Get a programmer!", type:= MessageType.Error),
            new MessageEventArgs(code:= 12, message:= "'{0}' is way too wide to be able to be turned into any of the integral types.", type:= MessageType.Error),
            new MessageEventArgs(code:= 13, message:= "'{0}' is way too precise to be able to be turned into any of the floating-point types.", type:= MessageType.Error),
            new MessageEventArgs(code:= 14, message:= "Possibly unterminated statement here?", type:= MessageType.Error),
            new MessageEventArgs(code:= 15, message:= "A header for a {0} was defined, but where's the body?", type:= MessageType.Error),
            new MessageEventArgs(code:= 16, message:= "{0} keyword should be here.", type:= MessageType.Error),
            new MessageEventArgs(code:= 17, message:= "Only assignment, invocation, increment and decrement can be used as a statement.", type:= MessageType.Error),
            new MessageEventArgs(code:= 18, message:= "Invalid integer literal type suffix '{0}'.", type:= MessageType.Error),
            new MessageEventArgs(code:= 19, message:= "Invalid floating-point literal suffix '{0}'.", type:= MessageType.Error),
            new MessageEventArgs(code:= 20, message:= "Out of memory. Close other programs and try again.", type:= MessageType.Error),
            new MessageEventArgs(code:= 21, message:= "This statement or expression is too deep or complex for the interpreter to continue. Split this.", type:= MessageType.Error),
            new MessageEventArgs(code:= 22, message:= "'{0}' is way too wide to be able to be turned into {1}.", type:= MessageType.Error),
            new MessageEventArgs(code:= 23, message:= "'{0}' is way too precise to be able to be turned into {1}.", type:= MessageType.Error),
            new MessageEventArgs(code:= 24, message:= "In this context, you cannot use the end keyword to end control structures. Use '{0}'.", type:= MessageType.Error),
            new MessageEventArgs(code:= 25, message:= "The numeral '{0}' is in octal, and shouldn't have the digits 8 or 9.", type:= MessageType.Error),
            new MessageEventArgs(code:= 26, message:= "The numeral '{0}' is in hexadecimal, but shouldn't have these letters.", type:= MessageType.Error),
            new MessageEventArgs(code:= 27, message:= "Invalid integer literal prefix '{0}'.", type:= MessageType.Error),
            new MessageEventArgs(code:= 28, message:= "'{0}': cannot represent a floating-point number in a different base.", type:= MessageType.Error),
            new MessageEventArgs(code:= 29, message:= "'{0}': string is longer than {1} bits ({2} bytes).", type:= MessageType.Error),
            new MessageEventArgs(code:= 30, message:= "'{0}': cannot handle sizes that are not perfect squares of 2.", type:= MessageType.Error),
            new MessageEventArgs(code:= 31, message:= "'{0}': string is longer than {1} nibbles ({2} bytes).", type:= MessageType.Error),
            new MessageEventArgs(code:= 32, message:= "'{0}': string is longer than {1} thingies ({2} bytes).", type:= MessageType.Error),
            new MessageEventArgs(code:= 33, message:= "A prefix condition has already been defined in this block. Merge this into the prefix, or merge that into here.", type:= MessageType.Error),
            new MessageEventArgs(code:= 34, message:= "A name for this variable was expected.", type:= MessageType.Error),
            new MessageEventArgs(code:= 35, message:= "A type for this variable was expected. Remove this errant token for an implicit declaration, and/or turn on implicit declaration.", type:= MessageType.Error),
            new MessageEventArgs(code:= 36, message:= "'{0}': this is not a variable where the value can be nothing at compiletime. An expression should be here.", type:= MessageType.Error),
            new MessageEventArgs(code:= 37, message:= "'{0}': this is not a variable where the type can be determined on runtime. Add a type.", type:= MessageType.Error),
            new MessageEventArgs(code:= 38, message:= "The domain of this operation requires that this value be nonzero. If this is intentional (e.g., to invoke LB0019), you can ignore this warning.", type:= MessageType.Warning),
            new MessageEventArgs(code:= 39, message:= "The domain of this operation requires that this value be nonzero. In this context, even intentional traps like these are not allowed. Change this into a runtime zero.", type:= MessageType.Error),
            new MessageEventArgs(code:= 40, message:= "'{0}' labels can only appear directly inside a switch block.", type:= MessageType.Error),
            new MessageEventArgs(code:= 41, message:= "'continue' can only be used inside a loop.", type:= MessageType.Error),
            new MessageEventArgs(code:= 42, message:= "'exit' has no enclosing block to escape from. To stop the whole programme, use 'end'.", type:= MessageType.Error),
            new MessageEventArgs(code:= 43, message:= "'otherwise' can only appear once, and no case may follow it.", type:= MessageType.Error),
            new MessageEventArgs(code:= 44, message:= "In this context, a counting loop must say whether it counts 'up' or 'down'.", type:= MessageType.Error),
            new MessageEventArgs(code:= 45, message:= "A negative step combined with '{0}' counts the opposite way. Drop the direction to avoid confusion.", type:= MessageType.Warning)
        }.ToArray
    End Sub

    ''' <summary>
    ''' Any warning that appears in this programme.
    ''' </summary>
    Public MustInherit Class InterpreterWarning
        ''' <summary>
        ''' Creates a new <see cref="InterpreterWarning"/>.
        ''' </summary>
        ''' <param name="code">The code of the error.</param>
        ''' <param name="ln">The line where the diabolical token came from.</param>
        ''' <param name="cl">The column on the line where the diabolical token came from.</param>
        ''' <param name="args">Parameter arguments.</param>
        Public Sub New(code As Integer, ln as Integer, cl as Integer, ParamArray args As String())
            MessageParams = args : Me.Code = code : Line = ln : Col = cl
        End Sub

        ''' <summary>
        ''' The code this thing returns.
        ''' </summary>
        ''' <returns>A code.</returns>
        Public ReadOnly Property Code As Integer

        ''' <summary>
        ''' The line where the diabolical token came from.
        ''' </summary>
        ''' <returns>The line number. If -1, there is no line number.</returns>
        Public ReadOnly Property Line As Integer

        ''' <summary>
        ''' The column on the line where the diabolical token came from.
        ''' </summary>
        ''' <returns>The column number. If -1, there is no column number.</returns>
        Public ReadOnly Property Col As Integer

        ''' <summary>
        ''' The message parameters associated with this warning.
        ''' </summary>
        ''' <returns>A <see cref="String"/> array consisting of this message's parameters.</returns>
        Public ReadOnly Property MessageParams As String()

        ''' <summary>
        ''' Invokes the message function.
        ''' </summary>
        ''' <returns>Lol don't worry about the <see cref="Task"/></returns>
        Public Function Invoke() As Task
            Return crier.BroadcastAsync(If(Line <> -1 OrElse Col <> -1,
                MessageEventArgs.Create_ByCodeArgsAndLoc(Code, Line, Col, MessageParams),
                MessageEventArgs.Create_ByCodeArgs(Code, MessageParams)))
        End Function
    End Class

    ''' <summary>
    ''' Any error that appears in this programme.
    ''' </summary>
    Public MustInherit Class InterpreterError : Inherits InvalidOperationException
        ''' <summary>
        ''' Creates a new <see cref="InterpreterError"/>.
        ''' </summary>
        ''' <param name="code">The code of the error.</param>
        ''' <param name="ln">The line where the erroneous token came from.</param>
        ''' <param name="cl">The column on the line where the erroneous token came from.</param>
        ''' <param name="args">Parameter arguments.</param>
        Public Sub New(code As Integer, ln as Integer, cl as Integer, ParamArray args As String())
            MyBase.New(message:=String.Format($"({ln}, {cl})" & MessageEventArgs.Prefabs(code).Message, args))
            MessageParams = args : Me.Code = code : Line = ln : Col = cl
        End Sub

        ''' <summary>
        ''' The code this thing returns.
        ''' </summary>
        ''' <returns>A code.</returns>
        Public ReadOnly Property Code As Integer

        ''' <summary>
        ''' The line where the erroneous token came from.
        ''' </summary>
        ''' <returns>The line number. If -1, there is no line number.</returns>
        Public ReadOnly Property Line As Integer

        ''' <summary>
        ''' The column on the line where the erroneous token came from.
        ''' </summary>
        ''' <returns>The column number. If -1, there is no column number.</returns>
        Public ReadOnly Property Col As Integer

        ''' <summary>
        ''' The message parameters associated with this error.
        ''' </summary>
        ''' <returns>A <see cref="String"/> array consisting of this message's parameters.</returns>
        Public ReadOnly Property MessageParams As String()

        ''' <summary>
        ''' Invokes the message function.
        ''' </summary>
        ''' <returns>Lol don't worry about the <see cref="Task"/></returns>
        Public Function Invoke() As Task
            Return crier.BroadcastAsync(If(Line <> -1 OrElse Col <> -1,
                MessageEventArgs.Create_ByCodeArgsAndLoc(Code, Line, Col, MessageParams),
                MessageEventArgs.Create_ByCodeArgs(Code, MessageParams)))
        End Function
    End Class

    ''' <summary>
    ''' &quot;Undefined internal error. Get a programmer!&quot; (error code YC0001).
    ''' </summary>
    Public NotInheritable Class GenericError : Inherits InterpreterError
        ''' <summary>
        ''' &quot;Undefined internal error. Get a programmer!&quot; (error code YC0001).
        ''' </summary>
        ''' <param name="ln">The line where the erroneous token came from.</param>
        ''' <param name="cl">The column on the line where the erroneous token came from.</param>
        ''' <param name="args">Parameter arguments.</param>
        Public Sub New(ln as Integer, cl as Integer, ParamArray args As String())
            MyBase.New(1, ln, cl, args)
        End Sub
    End Class

    ''' <summary>
    ''' &quot;Unexpected token '&lt;name&gt;'.&quot; (error code YC0002).
    ''' </summary>
    Public NotInheritable Class SyntaxError : Inherits InterpreterError
        ''' <summary>
        ''' &quot;Unexpected token '&lt;name&gt;'.&quot; (error code YC0002).
        ''' </summary>
        ''' <param name="ln">The line where the erroneous token came from.</param>
        ''' <param name="cl">The column on the line where the erroneous token came from.</param>
        ''' <param name="args">Parameter arguments.</param>
        Public Sub New(ln as Integer, cl as Integer, ParamArray args As String())
            MyBase.New(2, ln, cl, args)
        End Sub
    End Class

    ''' <summary>
    ''' &quot;Ternary expression incomplete; where's '&lt;name&gt;'?&quot; (error code YC0003).
    ''' </summary>
    Public NotInheritable Class IncompleteTernarySyntaxError : Inherits InterpreterError
        ''' <summary>
        ''' &quot;Ternary expression incomplete; where's '&lt;name&gt;'?&quot; (error code YC0003).
        ''' </summary>
        ''' <param name="ln">The line where the erroneous token came from.</param>
        ''' <param name="cl">The column on the line where the erroneous token came from.</param>
        ''' <param name="args">Parameter arguments.</param>
        Public Sub New(ln as Integer, cl as Integer, ParamArray args As String())
            MyBase.New(3, ln, cl, args)
        End Sub
    End Class

    ''' <summary>
    ''' &quot;Unclosed group expression.&quot; (error code YC0004).
    ''' </summary>
    Public NotInheritable Class IncompleteBracketSyntaxError : Inherits InterpreterError
        ''' <summary>
        ''' &quot;Unclosed group expression.&quot; (error code YC0004).
        ''' </summary>
        ''' <param name="ln">The line where the erroneous token came from.</param>
        ''' <param name="cl">The column on the line where the erroneous token came from.</param>
        ''' <param name="args">Parameter arguments.</param>
        Public Sub New(ln as Integer, cl as Integer, ParamArray args As String())
            MyBase.New(4, ln, cl, args)
        End Sub
    End Class

    ''' <summary>
    ''' &quot;Unterminated string.&quot; (error code YC0005).
    ''' </summary>
    Public NotInheritable Class UnterminatedStringSyntaxError : Inherits InterpreterError
        ''' <summary>
        ''' &quot;Unterminated string.&quot; (error code YC0005).
        ''' </summary>
        ''' <param name="ln">The line where the erroneous token came from.</param>
        ''' <param name="cl">The column on the line where the erroneous token came from.</param>
        ''' <param name="args">Parameter arguments.</param>
        Public Sub New(ln as Integer, cl as Integer, ParamArray args As String())
            MyBase.New(5, ln, cl, args)
        End Sub
    End Class

    ''' <summary>
    ''' &quot;Unclosed character literal.&quot; (error code YC0006).
    ''' </summary>
    Public NotInheritable Class UnterminatedCharSyntaxError : Inherits InterpreterError
        ''' <summary>
        ''' &quot;Unclosed character literal.&quot; (error code YC0006).
        ''' </summary>
        ''' <param name="ln">The line where the erroneous token came from.</param>
        ''' <param name="cl">The column on the line where the erroneous token came from.</param>
        ''' <param name="args">Parameter arguments.</param>
        Public Sub New(ln as Integer, cl as Integer, ParamArray args As String())
            MyBase.New(6, ln, cl, args)
        End Sub
    End Class

    ''' <summary>
    ''' &quot;What are you escaping?&quot; (error code YC0007).
    ''' </summary>
    Public NotInheritable Class WhatCharEscapeSyntaxError : Inherits InterpreterError
        ''' <summary>
        ''' &quot;What are you escaping?&quot; (error code YC0007).
        ''' </summary>
        ''' <param name="ln">The line where the erroneous token came from.</param>
        ''' <param name="cl">The column on the line where the erroneous token came from.</param>
        ''' <param name="args">Parameter arguments.</param>
        Public Sub New(ln as Integer, cl as Integer, ParamArray args As String())
            MyBase.New(7, ln, cl, args)
        End Sub
    End Class

    ''' <summary>
    ''' &quot;Invalid escape sequence '&lt;name&gt;'.&quot; (error code YC0008).
    ''' </summary>
    Public NotInheritable Class InvalidEscapeSyntaxError : Inherits InterpreterError
        ''' <summary>
        ''' &quot;Invalid escape sequence '&lt;name&gt;'.&quot; (error code YC0008).
        ''' </summary>
        ''' <param name="ln">The line where the erroneous token came from.</param>
        ''' <param name="cl">The column on the line where the erroneous token came from.</param>
        ''' <param name="args">Parameter arguments.</param>
        Public Sub New(ln as Integer, cl as Integer, ParamArray args As String())
            MyBase.New(8, ln, cl, args)
        End Sub
    End Class

    ''' <summary>
    ''' &quot;File never ends, apparently?&quot; (error code YC0009).
    ''' </summary>
    Public NotInheritable Class NotEOFSyntaxError : Inherits InterpreterError
        ''' <summary>
        ''' &quot;File never ends, apparently?&quot; (error code YC0009).
        ''' </summary>
        ''' <param name="ln">The line where the erroneous token came from.</param>
        ''' <param name="cl">The column on the line where the erroneous token came from.</param>
        ''' <param name="args">Parameter arguments.</param>
        Public Sub New(ln as Integer, cl as Integer, ParamArray args As String())
            MyBase.New(9, ln, cl, args)
        End Sub
    End Class

    ''' <summary>
    ''' &quot;&lt;name&gt; requires &lt;name&gt; to be &lt;name&gt;, but has instead found &lt;name&gt;.&quot; (error code YC0010).
    ''' </summary>
    Public NotInheritable Class InvalidOverarchingTypeError : Inherits InterpreterError
        ''' <summary>
        ''' &quot;&lt;name&gt; requires &lt;name&gt; to be &lt;name&gt;, but has instead found &lt;name&gt;.&quot; (error code YC0010).
        ''' </summary>
        ''' <param name="ln">The line where the erroneous token came from.</param>
        ''' <param name="cl">The column on the line where the erroneous token came from.</param>
        ''' <param name="args">Parameter arguments.</param>
        Public Sub New(ln as Integer, cl as Integer, ParamArray args As String())
            MyBase.New(10, ln, cl, args)
        End Sub
    End Class

    ''' <summary>
    ''' &quot;'&lt;name&gt;' appeared as an invalid keyword, but has reached this far. This is not normal behaviour. Get a programmer!&quot; (error code YC0011).
    ''' </summary>
    Public NotInheritable Class InvalidKeywordSyntaxError : Inherits InterpreterError
        ''' <summary>
        ''' &quot;'&lt;name&gt;' appeared as an invalid keyword, but has reached this far. This is not normal behaviour. Get a programmer!&quot; (error code YC0011).
        ''' </summary>
        ''' <param name="ln">The line where the erroneous token came from.</param>
        ''' <param name="cl">The column on the line where the erroneous token came from.</param>
        ''' <param name="args">Parameter arguments.</param>
        Public Sub New(ln as Integer, cl as Integer, ParamArray args As String())
            MyBase.New(11, ln, cl, args)
        End Sub
    End Class

    ''' <summary>
    ''' &quot;'&lt;name&gt;' is way too wide to be able to be turned into any of the integral types.&quot; (error code YC0012).
    ''' </summary>
    Public NotInheritable Class InvalidIntegerSyntaxError : Inherits InterpreterError
        ''' <summary>
        ''' &quot;'&lt;name&gt;' is way too wide to be able to be turned into any of the integral types.&quot; (error code YC0012).
        ''' </summary>
        ''' <param name="ln">The line where the erroneous token came from.</param>
        ''' <param name="cl">The column on the line where the erroneous token came from.</param>
        ''' <param name="args">Parameter arguments.</param>
        Public Sub New(ln as Integer, cl as Integer, ParamArray args As String())
            MyBase.New(12, ln, cl, args)
        End Sub
    End Class

    ''' <summary>
    ''' &quot;'&lt;name&gt;' is way too precise to be able to be turned into any of the floating-point types.&quot; (error code YC0013).
    ''' </summary>
    Public NotInheritable Class InvalidFloatSyntaxError : Inherits InterpreterError
        ''' <summary>
        ''' &quot;'&lt;name&gt;' is way too precise to be able to be turned into any of the floating-point types.&quot; (error code YC0013).
        ''' </summary>
        ''' <param name="ln">The line where the erroneous token came from.</param>
        ''' <param name="cl">The column on the line where the erroneous token came from.</param>
        ''' <param name="args">Parameter arguments.</param>
        Public Sub New(ln as Integer, cl as Integer, ParamArray args As String())
            MyBase.New(13, ln, cl, args)
        End Sub
    End Class

    ''' <summary>
    ''' &quot;Possibly unterminated statement here?&quot; (error code YC0014).
    ''' </summary>
    Public NotInheritable Class ExpectedSemicolonSyntaxError : Inherits InterpreterError
        ''' <summary>
        ''' &quot;Possibly unterminated statement here?&quot; (error code YC0014).
        ''' </summary>
        ''' <param name="ln">The line where the erroneous token came from.</param>
        ''' <param name="cl">The column on the line where the erroneous token came from.</param>
        ''' <param name="args">Parameter arguments.</param>
        Public Sub New(ln as Integer, cl as Integer, ParamArray args As String())
            MyBase.New(14, ln, cl, args)
        End Sub
    End Class

    ''' <summary>
    ''' &quot;A header for a &lt;name&gt; was defined, but where's the body?&quot; (error code YC0015).
    ''' </summary>
    Public NotInheritable Class ExpectedColonSyntaxError : Inherits InterpreterError
        ''' <summary>
        ''' &quot;A header for a &lt;name&gt; was defined, but where's the body?&quot; (error code YC0015).
        ''' </summary>
        ''' <param name="ln">The line where the erroneous token came from.</param>
        ''' <param name="cl">The column on the line where the erroneous token came from.</param>
        ''' <param name="args">Parameter arguments.</param>
        Public Sub New(ln as Integer, cl as Integer, ParamArray args As String())
            MyBase.New(15, ln, cl, args)
        End Sub
    End Class

    ''' <summary>
    ''' &quot;&lt;name&gt; keyword should be here.&quot; (error code YC0016).
    ''' </summary>
    Public NotInheritable Class ExpectedKeywordSyntaxError : Inherits InterpreterError
        ''' <summary>
        ''' &quot;&lt;name&gt; keyword should be here.&quot; (error code YC0016).
        ''' </summary>
        ''' <param name="ln">The line where the erroneous token came from.</param>
        ''' <param name="cl">The column on the line where the erroneous token came from.</param>
        ''' <param name="args">Parameter arguments.</param>
        Public Sub New(ln as Integer, cl as Integer, ParamArray args As String())
            MyBase.New(16, ln, cl, args)
        End Sub
    End Class

    ''' <summary>
    ''' &quot;Only assignment, invocation, increment and decrement can be used as a statement.&quot; (error code YC0017).
    ''' </summary>
    Public NotInheritable Class NotStatementSyntaxError : Inherits InterpreterError
        ''' <summary>
        ''' &quot;Only assignment, invocation, increment and decrement can be used as a statement.&quot; (error code YC0017).
        ''' </summary>
        ''' <param name="ln">The line where the erroneous token came from.</param>
        ''' <param name="cl">The column on the line where the erroneous token came from.</param>
        ''' <param name="args">Parameter arguments.</param>
        Public Sub New(ln as Integer, cl as Integer, ParamArray args As String())
            MyBase.New(17, ln, cl, args)
        End Sub
    End Class

    ''' <summary>
    ''' &quot;Invalid integer literal type suffix '&lt;name&gt;'.&quot; (error code YC0018).
    ''' </summary>
    Public NotInheritable Class InvalidIntSuffixSyntaxError : Inherits InterpreterError
        ''' <summary>
        ''' &quot;Invalid integer literal type suffix '&lt;name&gt;'.&quot; (error code YC0018).
        ''' </summary>
        ''' <param name="ln">The line where the erroneous token came from.</param>
        ''' <param name="cl">The column on the line where the erroneous token came from.</param>
        ''' <param name="args">Parameter arguments.</param>
        Public Sub New(ln as Integer, cl as Integer, ParamArray args As String())
            MyBase.New(18, ln, cl, args)
        End Sub
    End Class

    ''' <summary>
    ''' &quot;Invalid floating-point literal suffix '&lt;name&gt;'.&quot; (error code YC0019).
    ''' </summary>
    Public NotInheritable Class InvalidFloatSuffixSyntaxError : Inherits InterpreterError
        ''' <summary>
        ''' &quot;Invalid floating-point literal suffix '&lt;name&gt;'.&quot; (error code YC0019).
        ''' </summary>
        ''' <param name="ln">The line where the erroneous token came from.</param>
        ''' <param name="cl">The column on the line where the erroneous token came from.</param>
        ''' <param name="args">Parameter arguments.</param>
        Public Sub New(ln as Integer, cl as Integer, ParamArray args As String())
            MyBase.New(19, ln, cl, args)
        End Sub
    End Class

    ''' <summary>
    ''' &quot;Out of memory. Close other programs and try again.&quot; (error code YC0020).
    ''' </summary>
    Public NotInheritable Class MemoryExhaustionError : Inherits InterpreterError
        ''' <summary>
        ''' &quot;Out of memory. Close other programs and try again.&quot; (error code YC0020).
        ''' </summary>
        ''' <param name="ln">The line where the erroneous token came from.</param>
        ''' <param name="cl">The column on the line where the erroneous token came from.</param>
        ''' <param name="args">Parameter arguments.</param>
        Public Sub New(ln as Integer, cl as Integer, ParamArray args As String())
            MyBase.New(20, ln, cl, args)
        End Sub
    End Class

    ''' <summary>
    ''' &quot;This statement or expression is too deep or complex for the interpreter to continue. Split this.&quot; (error code YC0021).
    ''' </summary>
    Public NotInheritable Class StackOverflowError : Inherits InterpreterError
        ''' <summary>
        ''' &quot;This statement or expression is too deep or complex for the interpreter to continue. Split this.&quot; (error code YC0021).
        ''' </summary>
        ''' <param name="ln">The line where the erroneous token came from.</param>
        ''' <param name="cl">The column on the line where the erroneous token came from.</param>
        ''' <param name="args">Parameter arguments.</param>
        Public Sub New(ln as Integer, cl as Integer, ParamArray args As String())
            MyBase.New(21, ln, cl, args)
        End Sub
    End Class

    ''' <summary>
    ''' &quot;'&lt;name&gt;' is way too wide to be able to be turned into &lt;name&gt;.&quot; (error code YC0022).
    ''' </summary>
    Public NotInheritable Class InvalidSpecificIntegerSyntaxError : Inherits InterpreterError
        ''' <summary>
        ''' &quot;'&lt;name&gt;' is way too wide to be able to be turned into &lt;name&gt;.&quot; (error code YC0022).
        ''' </summary>
        ''' <param name="ln">The line where the erroneous token came from.</param>
        ''' <param name="cl">The column on the line where the erroneous token came from.</param>
        ''' <param name="args">Parameter arguments.</param>
        Public Sub New(ln as Integer, cl as Integer, ParamArray args As String())
            MyBase.New(22, ln, cl, args)
        End Sub
    End Class

    ''' <summary>
    ''' &quot;'&lt;name&gt;' is way too precise to be able to be turned into &lt;name&gt;.&quot; (error code YC0023).
    ''' </summary>
    Public NotInheritable Class InvalidSpecificFloatSyntaxError : Inherits InterpreterError
        ''' <summary>
        ''' &quot;'&lt;name&gt;' is way too precise to be able to be turned into &lt;name&gt;.&quot; (error code YC0023).
        ''' </summary>
        ''' <param name="ln">The line where the erroneous token came from.</param>
        ''' <param name="cl">The column on the line where the erroneous token came from.</param>
        ''' <param name="args">Parameter arguments.</param>
        Public Sub New(ln as Integer, cl as Integer, ParamArray args As String())
            MyBase.New(23, ln, cl, args)
        End Sub
    End Class

    ''' <summary>
    ''' &quot;In this context, you cannot use the end keyword to end control structures. Use '&lt;name&gt;'.&quot; (error code YC0024).
    ''' </summary>
    Public NotInheritable Class StrictNoEndSyntaxError : Inherits InterpreterError
        ''' <summary>
        ''' &quot;In this context, you cannot use the end keyword to end control structures. Use '&lt;name&gt;'.&quot; (error code YC0024).
        ''' </summary>
        ''' <param name="ln">The line where the erroneous token came from.</param>
        ''' <param name="cl">The column on the line where the erroneous token came from.</param>
        ''' <param name="args">Parameter arguments.</param>
        Public Sub New(ln as Integer, cl as Integer, ParamArray args As String())
            MyBase.New(24, ln, cl, args)
        End Sub
    End Class

    ''' <summary>
    ''' &quot;The numeral '&lt;name&gt;' is in octal, and shouldn't have the digits 8 or 9.&quot; (error code YC0025).
    ''' </summary>
    Public NotInheritable Class OctalSyntaxError : Inherits InterpreterError
        ''' <summary>
        ''' &quot;The numeral '&lt;name&gt;' is in octal, and shouldn't have the digits 8 or 9.&quot; (error code YC0025).
        ''' </summary>
        ''' <param name="ln">The line where the erroneous token came from.</param>
        ''' <param name="cl">The column on the line where the erroneous token came from.</param>
        ''' <param name="args">Parameter arguments.</param>
        Public Sub New(ln as Integer, cl as Integer, ParamArray args As String())
            MyBase.New(25, ln, cl, args)
        End Sub
    End Class

    ''' <summary>
    ''' &quot;The numeral '&lt;name&gt;' is in hexadecimal, but shouldn't have these letters.&quot; (error code YC0026).
    ''' </summary>
    Public NotInheritable Class HexadecimalSyntaxError : Inherits InterpreterError
        ''' <summary>
        ''' &quot;The numeral '&lt;name&gt;' is in hexadecimal, but shouldn't have these letters.&quot; (error code YC0026).
        ''' </summary>
        ''' <param name="ln">The line where the erroneous token came from.</param>
        ''' <param name="cl">The column on the line where the erroneous token came from.</param>
        ''' <param name="args">Parameter arguments.</param>
        Public Sub New(ln as Integer, cl as Integer, ParamArray args As String())
            MyBase.New(26, ln, cl, args)
        End Sub
    End Class

    ''' <summary>
    ''' &quot;Invalid integer literal prefix '&lt;name&gt;'.&quot; (error code YC0027).
    ''' </summary>
    Public NotInheritable Class InvalidIntPrefixSyntaxError : Inherits InterpreterError
        ''' <summary>
        ''' &quot;Invalid integer literal prefix '&lt;name&gt;'.&quot; (error code YC0027).
        ''' </summary>
        ''' <param name="ln">The line where the erroneous token came from.</param>
        ''' <param name="cl">The column on the line where the erroneous token came from.</param>
        ''' <param name="args">Parameter arguments.</param>
        Public Sub New(ln as Integer, cl as Integer, ParamArray args As String())
            MyBase.New(27, ln, cl, args)
        End Sub
    End Class

    ''' <summary>
    ''' &quot;'&lt;name&gt;': cannot represent a floating-point number in a different base.&quot; (error code YC0028).
    ''' </summary>
    Public NotInheritable Class WackyPrecisionSyntaxError : Inherits InterpreterError
        ''' <summary>
        ''' &quot;'&lt;name&gt;': cannot represent a floating-point number in a different base.&quot; (error code YC0028).
        ''' </summary>
        ''' <param name="ln">The line where the erroneous token came from.</param>
        ''' <param name="cl">The column on the line where the erroneous token came from.</param>
        ''' <param name="args">Parameter arguments.</param>
        Public Sub New(ln as Integer, cl as Integer, ParamArray args As String())
            MyBase.New(28, ln, cl, args)
        End Sub
    End Class

    ''' <summary>
    ''' &quot;'&lt;name&gt;': string is longer than &lt;name&gt; bits (&lt;name&gt; bytes).&quot; (error code YC0029).
    ''' </summary>
    Public NotInheritable Class LengthyBinarySyntaxError : Inherits InterpreterError
        ''' <summary>
        ''' &quot;'&lt;name&gt;': string is longer than &lt;name&gt; bits (&lt;name&gt; bytes).&quot; (error code YC0029).
        ''' </summary>
        ''' <param name="ln">The line where the erroneous token came from.</param>
        ''' <param name="cl">The column on the line where the erroneous token came from.</param>
        ''' <param name="args">Parameter arguments.</param>
        Public Sub New(ln as Integer, cl as Integer, ParamArray args As String())
            MyBase.New(29, ln, cl, args)
        End Sub
    End Class

    ''' <summary>
    ''' &quot;'&lt;name&gt;': cannot handle sizes that are not perfect squares of 2.&quot; (error code YC0030).
    ''' </summary>
    Public NotInheritable Class IrregularBinarySyntaxError : Inherits InterpreterError
        ''' <summary>
        ''' &quot;'&lt;name&gt;': cannot handle sizes that are not perfect squares of 2.&quot; (error code YC0030).
        ''' </summary>
        ''' <param name="ln">The line where the erroneous token came from.</param>
        ''' <param name="cl">The column on the line where the erroneous token came from.</param>
        ''' <param name="args">Parameter arguments.</param>
        Public Sub New(ln as Integer, cl as Integer, ParamArray args As String())
            MyBase.New(30, ln, cl, args)
        End Sub
    End Class

    ''' <summary>
    ''' &quot;'&lt;name&gt;': string is longer than &lt;name&gt; nibbles (&lt;name&gt; bytes).&quot; (error code YC0031).
    ''' </summary>
    Public NotInheritable Class LengthyHexadecimalSyntaxError : Inherits InterpreterError
        ''' <summary>
        ''' &quot;'&lt;name&gt;': string is longer than &lt;name&gt; nibbles (&lt;name&gt; bytes).&quot; (error code YC0031).
        ''' </summary>
        ''' <param name="ln">The line where the erroneous token came from.</param>
        ''' <param name="cl">The column on the line where the erroneous token came from.</param>
        ''' <param name="args">Parameter arguments.</param>
        Public Sub New(ln as Integer, cl as Integer, ParamArray args As String())
            MyBase.New(31, ln, cl, args)
        End Sub
    End Class

    ''' <summary>
    ''' &quot;'&lt;name&gt;': string is longer than &lt;name&gt; thingies (&lt;name&gt; bytes).&quot; (error code YC0032).
    ''' </summary>
    Public NotInheritable Class LengthyOctalSyntaxError : Inherits InterpreterError
        ''' <summary>
        ''' &quot;'&lt;name&gt;': string is longer than &lt;name&gt; thingies (&lt;name&gt; bytes).&quot; (error code YC0032).
        ''' </summary>
        ''' <param name="ln">The line where the erroneous token came from.</param>
        ''' <param name="cl">The column on the line where the erroneous token came from.</param>
        ''' <param name="args">Parameter arguments.</param>
        Public Sub New(ln as Integer, cl as Integer, ParamArray args As String())
            MyBase.New(32, ln, cl, args)
        End Sub
    End Class

    ''' <summary>
    ''' &quot;A prefix condition has already been defined in this block. Merge this into the prefix, or merge that into here.&quot; (error code YC0033).
    ''' </summary>
    Public NotInheritable Class ConditionAlreadyExistsError : Inherits InterpreterError
        ''' <summary>
        ''' &quot;A prefix condition has already been defined in this block. Merge this into the prefix, or merge that into here.&quot; (error code YC0033).
        ''' </summary>
        ''' <param name="ln">The line where the erroneous token came from.</param>
        ''' <param name="cl">The column on the line where the erroneous token came from.</param>
        ''' <param name="args">Parameter arguments.</param>
        Public Sub New(ln as Integer, cl as Integer, ParamArray args As String())
            MyBase.New(33, ln, cl, args)
        End Sub
    End Class

    ''' <summary>
    ''' &quot;A name for this variable was expected.&quot; (error code YC0034).
    ''' </summary>
    Public NotInheritable Class ExpectedIdentifierNameSyntaxError : Inherits InterpreterError
        ''' <summary>
        ''' &quot;A name for this variable was expected.&quot; (error code YC0034).
        ''' </summary>
        ''' <param name="ln">The line where the erroneous token came from.</param>
        ''' <param name="cl">The column on the line where the erroneous token came from.</param>
        ''' <param name="args">Parameter arguments.</param>
        Public Sub New(ln as Integer, cl as Integer, ParamArray args As String())
            MyBase.New(34, ln, cl, args)
        End Sub
    End Class

    ''' <summary>
    ''' &quot;A type for this variable was expected. Remove this errant token for an implicit declaration, and/or turn on implicit declaration.&quot; (error code YC0035).
    ''' </summary>
    Public NotInheritable Class ExpectedIdentifierTypeSyntaxError : Inherits InterpreterError
        ''' <summary>
        ''' &quot;A type for this variable was expected. Remove this errant token for an implicit declaration, and/or turn on implicit declaration.&quot; (error code YC0035).
        ''' </summary>
        ''' <param name="ln">The line where the erroneous token came from.</param>
        ''' <param name="cl">The column on the line where the erroneous token came from.</param>
        ''' <param name="args">Parameter arguments.</param>
        Public Sub New(ln as Integer, cl as Integer, ParamArray args As String())
            MyBase.New(35, ln, cl, args)
        End Sub
    End Class

    ''' <summary>
    ''' &quot;'&lt;name&gt;': this is not a variable where the value can be nothing at compiletime. An expression should be here.&quot; (error code YC0036).
    ''' </summary>
    Public NotInheritable Class ExpectedExpressionSyntaxError : Inherits InterpreterError
        ''' <summary>
        ''' &quot;'&lt;name&gt;': this is not a variable where the value can be nothing at compiletime. An expression should be here.&quot; (error code YC0036).
        ''' </summary>
        ''' <param name="ln">The line where the erroneous token came from.</param>
        ''' <param name="cl">The column on the line where the erroneous token came from.</param>
        ''' <param name="args">Parameter arguments.</param>
        Public Sub New(ln as Integer, cl as Integer, ParamArray args As String())
            MyBase.New(36, ln, cl, args)
        End Sub
    End Class

    ''' <summary>
    ''' &quot;'&lt;name&gt;': this is not a variable where the type can be determined on runtime. Add a type.&quot; (error code YC0037).
    ''' </summary>
    Public NotInheritable Class NotVariableSyntaxError : Inherits InterpreterError
        ''' <summary>
        ''' &quot;'&lt;name&gt;': this is not a variable where the type can be determined on runtime. Add a type.&quot; (error code YC0037).
        ''' </summary>
        ''' <param name="ln">The line where the erroneous token came from.</param>
        ''' <param name="cl">The column on the line where the erroneous token came from.</param>
        ''' <param name="args">Parameter arguments.</param>
        Public Sub New(ln as Integer, cl as Integer, ParamArray args As String())
            MyBase.New(37, ln, cl, args)
        End Sub
    End Class

    ''' <summary>
    ''' &quot;The domain of this operation requires that this value be nonzero. In this context, even intentional traps like these are not allowed. Change this into a runtime zero.&quot; (error code YC0039).
    ''' </summary>
    Public NotInheritable Class NonZeroError : Inherits InterpreterError
        ''' <summary>
        ''' &quot;The domain of this operation requires that this value be nonzero. In this context, even intentional traps like these are not allowed. Change this into a runtime zero.&quot; (error code YC0039).
        ''' </summary>
        ''' <param name="ln">The line where the erroneous token came from.</param>
        ''' <param name="cl">The column on the line where the erroneous token came from.</param>
        ''' <param name="args">Parameter arguments.</param>
        Public Sub New(ln as Integer, cl as Integer, ParamArray args As String())
            MyBase.New(39, ln, cl, args)
        End Sub
    End Class

    ''' <summary>
    ''' &quot;The domain of this operation requires that this value be nonzero. If this is intentional (e.g., to invoke LB0019), you can ignore this warning.&quot; (warning code YC0038).
    ''' </summary>
    Public NotInheritable Class NonZeroWarning : Inherits InterpreterWarning
        ''' <summary>
        ''' &quot;The domain of this operation requires that this value be nonzero. If this is intentional (e.g., to invoke LB0019), you can ignore this warning.&quot; (warning code YC0038).
        ''' </summary>
        ''' <param name="ln">The line where the diabolical token came from.</param>
        ''' <param name="cl">The column on the line where the diabolical token came from.</param>
        ''' <param name="args">Parameter arguments.</param>
        Public Sub New(ln as Integer, cl as Integer, ParamArray args As String())
            MyBase.New(38, ln, cl, args)
        End Sub
    End Class

    ''' <summary>
    ''' &quot;'{0}' labels can only appear directly inside a switch block.&quot; (error code YC0040).
    ''' </summary>
    Public NotInheritable Class CaseOutsideSwitchSyntaxError : Inherits InterpreterError
        ''' <summary>
        ''' &quot;'{0}' labels can only appear directly inside a switch block.&quot; (error code YC0040).
        ''' </summary>
        ''' <param name="ln">The line where the erroneous token came from.</param>
        ''' <param name="cl">The column on the line where the erroneous token came from.</param>
        ''' <param name="args">Parameter arguments.</param>
        Public Sub New(ln as Integer, cl as Integer, ParamArray args As String())
            MyBase.New(40, ln, cl, args)
        End Sub
    End Class

    ''' <summary>
    ''' &quot;'continue' can only be used inside a loop.&quot; (error code YC0041).
    ''' </summary>
    Public NotInheritable Class ContinueOutsideLoopSyntaxError : Inherits InterpreterError
        ''' <summary>
        ''' &quot;'continue' can only be used inside a loop.&quot; (error code YC0041).
        ''' </summary>
        ''' <param name="ln">The line where the erroneous token came from.</param>
        ''' <param name="cl">The column on the line where the erroneous token came from.</param>
        ''' <param name="args">Parameter arguments.</param>
        Public Sub New(ln as Integer, cl as Integer, ParamArray args As String())
            MyBase.New(41, ln, cl, args)
        End Sub
    End Class

    ''' <summary>
    ''' &quot;'exit' has no enclosing block to escape from. To stop the whole programme, use 'end'.&quot; (error code YC0042).
    ''' </summary>
    Public NotInheritable Class ExitOutsideBlockSyntaxError : Inherits InterpreterError
        ''' <summary>
        ''' &quot;'exit' has no enclosing block to escape from. To stop the whole programme, use 'end'.&quot; (error code YC0042).
        ''' </summary>
        ''' <param name="ln">The line where the erroneous token came from.</param>
        ''' <param name="cl">The column on the line where the erroneous token came from.</param>
        ''' <param name="args">Parameter arguments.</param>
        Public Sub New(ln as Integer, cl as Integer, ParamArray args As String())
            MyBase.New(42, ln, cl, args)
        End Sub
    End Class

    ''' <summary>
    ''' &quot;'otherwise' can only appear once, and no case may follow it.&quot; (error code YC0043).
    ''' </summary>
    Public NotInheritable Class MisplacedOtherwiseSyntaxError : Inherits InterpreterError
        ''' <summary>
        ''' &quot;'otherwise' can only appear once, and no case may follow it.&quot; (error code YC0043).
        ''' </summary>
        ''' <param name="ln">The line where the erroneous token came from.</param>
        ''' <param name="cl">The column on the line where the erroneous token came from.</param>
        ''' <param name="args">Parameter arguments.</param>
        Public Sub New(ln as Integer, cl as Integer, ParamArray args As String())
            MyBase.New(43, ln, cl, args)
        End Sub
    End Class

    ''' <summary>
    ''' &quot;In this context, a counting loop must say whether it counts 'up' or 'down'.&quot; (error code YC0044).
    ''' </summary>
    Public NotInheritable Class StrictNoDirectionSyntaxError : Inherits InterpreterError
        ''' <summary>
        ''' &quot;In this context, a counting loop must say whether it counts 'up' or 'down'.&quot; (error code YC0044).
        ''' </summary>
        ''' <param name="ln">The line where the erroneous token came from.</param>
        ''' <param name="cl">The column on the line where the erroneous token came from.</param>
        ''' <param name="args">Parameter arguments.</param>
        Public Sub New(ln as Integer, cl as Integer, ParamArray args As String())
            MyBase.New(44, ln, cl, args)
        End Sub
    End Class

    ''' <summary>
    ''' &quot;A negative step combined with '{0}' counts the opposite way. Drop the direction to avoid confusion.&quot; (warning code YC0045).
    ''' </summary>
    Public NotInheritable Class NegativeStepWarning : Inherits InterpreterWarning
        ''' <summary>
        ''' &quot;A negative step combined with '{0}' counts the opposite way. Drop the direction to avoid confusion.&quot; (warning code YC0045).
        ''' </summary>
        ''' <param name="ln">The line where the diabolical token came from.</param>
        ''' <param name="cl">The column on the line where the diabolical token came from.</param>
        ''' <param name="args">Parameter arguments.</param>
        Public Sub New(ln as Integer, cl as Integer, ParamArray args As String())
            MyBase.New(45, ln, cl, args)
        End Sub
    End Class
End Class
