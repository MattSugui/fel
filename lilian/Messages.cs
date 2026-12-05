namespace Fonder.MurasakiUsagi.LilianBunnie;

internal partial class MarthaClient
{
    /// <summary>
    /// The static constructor. Initialises <see cref="Prefabs"/> with the pre-defined messages.
    /// </summary>
    static MarthaClient()
    {
        MessageEventArgs.Prefabs =
        [
            new(code: 0000, message: "We're chill.", type: MessageType.Info),
            new(code: 0001, message: "Undefined internal error. Get a programmer!", type: MessageType.Error),
            new(code: 0002, message: "Invalid operand length '{0}'.", type: MessageType.Error),
            new(code: 0003, message: "Stack has overflowed.", type: MessageType.Error),
            new(code: 0004, message: "There are too few items on the stack to pop, or the items are too small.", type: MessageType.Error),
            new(code: 0005, message: "Any new instructions past this point exceed their designated space.", type: MessageType.Error),
            new(code: 0006, message: "'{0}' is not yet implemented. Come back later!", type: MessageType.Error),
            new(code: 0007, message: "The current session fell out of the world.", type: MessageType.Error),
            new(code: 0008, message: "'{0}' is an invalid mnemonic.", type: MessageType.Error),
            new(code: 0009, message: "'{0}' is an invalid addressing mode.", type: MessageType.Error),
            new(code: 0010, message: "Invalid integer literal type suffix '{0}'.", type: MessageType.Error),
            new(code: 0011, message: "'{0}' is way too wide to be able to be turned into any of the integral types.", type: MessageType.Error),
            new(code: 0012, message: "'{0}' is an invalid destination type length.", type: MessageType.Error),
            new(code: 0013, message: "This operation results in a 32-byte integer, which is too wide for this architecture! Narrow down one of the operands!", type: MessageType.Error),
            new(code: 0014, message: "'[{0}]' is an invalid memory address.", type: MessageType.Error),
            new(code: 0015, message: "'[{0}]' exceeds the current memory space and can make the session fall into the void.", type: MessageType.Error),
            new(code: 0016, message: "Invalid buffer size '{0}'.", type: MessageType.Error),
            new(code: 0017, message: "The {0} instruction must have an addressing mode.", type: MessageType.Error),
            new(code: 0018, message: "File or executable '{0}' does not exist.", type: MessageType.Error),
            new(code: 0019, message: "This division operation attempted to divide by zero. Next time, try jumping off the Sears Tower!", type: MessageType.Error),
            new(code: 0020, message: "Invalid integer literal type prefix '{0}'.", type: MessageType.Error),
            new(code: 0021, message: "The numeral '{0}' is in octal, and shouldn't have the digits 8 or 9.", type: MessageType.Error),
        ];
    }

    /// <summary>
    /// Any warning that appears in this programme.
    /// </summary>
    /// <remarks>
    /// Creates a new <see cref="RuntimeWarning"/>.
    /// </remarks>
    /// <param name="code">The code of the warning.</param>
    /// <param name="args">Parameter arguments.</param>
    public abstract class RuntimeWarning(int code, params string[] args)
    {
        /// <summary>
        /// The code this thing returns.
        /// </summary>
        /// <returns>A code.</returns>
        public int Code { get; } = code;

        /// <summary>
        /// The message parameters associated with this warning.
        /// </summary>
        /// <returns>A <see cref="string"/> array consisting of this message's parameters.</returns>
        public string[] MessageParams { get; } = args;

        /// <summary>
        /// The location where the diabolical operation came from.
        /// </summary>
        public int Location { get; }

        /// <summary>
        /// Invokes the message function.
        /// </summary>
        /// <returns>Lol don't worry about the <see cref="Task"/></returns>
        public Task Invoke() => Program.crier.BroadcastAsync(MessageEventArgs.Create_ByCodeArgs(Code, MessageParams));
    }

    /// <summary>
    /// Any error that appears in this programme.
    /// </summary>
    /// <remarks>
    /// Creates a new <see cref="RuntimeError"/>.
    /// </remarks>
    /// <param name="code">The code of the error.</param>
    /// <param name="args">Parameter arguments.</param>
    public abstract class RuntimeError(int code, params string[] args) : InvalidOperationException(message:string.Format(MessageEventArgs.Prefabs[code].Message, args))
    {
        /// <summary>
        /// The code this thing returns.
        /// </summary>
        /// <returns>A code.</returns>
        public int Code { get; } = code;

        /// <summary>
        /// The message parameters associated with this error.
        /// </summary>
        /// <returns>A <see cref="string"/> array consisting of this message's parameters.</returns>
        public string[] MessageParams { get; } = args;

        /// <summary>
        /// The location where the erroneous operation came from.
        /// </summary>
        public int Location { get; }

        /// <summary>
        /// Invokes the message function.
        /// </summary>
        /// <returns>Lol don't worry about the <see cref="Task"/></returns>
        public Task Invoke() => Program.crier.BroadcastAsync(MessageEventArgs.Create_ByCodeArgs(Code, MessageParams));
    }
    
    /// <summary>
    /// &quot;Undefined internal error. Get a programmer!&quot; (error code LB0001).
    /// </summary>
    /// <param name="args">Parameter arguments.</param>
    public sealed class GenericError(params string[] args): RuntimeError(1, args);

    /// <summary>
    /// &quot;Invalid operand length '&lt;name&gt;'.&quot; (error code LB0002).
    /// </summary>
    /// <param name="args">Parameter arguments.</param>
    public sealed class OperandLengthError(params string[] args): RuntimeError(2, args);

    /// <summary>
    /// &quot;Stack has overflowed.&quot; (error code LB0003).
    /// </summary>
    /// <param name="args">Parameter arguments.</param>
    public sealed class StackOverflowError(params string[] args): RuntimeError(3, args);

    /// <summary>
    /// &quot;There are too few items on the stack to pop, or the items are too small.&quot; (error code LB0004).
    /// </summary>
    /// <param name="args">Parameter arguments.</param>
    public sealed class StackUnderflowError(params string[] args): RuntimeError(4, args);

    /// <summary>
    /// &quot;Any new instructions past this point exceed their designated space.&quot; (error code LB0005).
    /// </summary>
    /// <param name="args">Parameter arguments.</param>
    public sealed class CodeOverflowError(params string[] args): RuntimeError(5, args);

    /// <summary>
    /// &quot;'&lt;name&gt;' is not yet implemented. Come back later!&quot; (error code LB0006).
    /// </summary>
    /// <param name="args">Parameter arguments.</param>
    public sealed class NotImplementedError(params string[] args): RuntimeError(6, args);

    /// <summary>
    /// &quot;The current session fell out of the world.&quot; (error code LB0007).
    /// </summary>
    /// <param name="args">Parameter arguments.</param>
    public sealed class VoidError(params string[] args): RuntimeError(7, args);

    /// <summary>
    /// &quot;'&lt;name&gt;' is an invalid mnemonic.&quot; (error code LB0008).
    /// </summary>
    /// <param name="args">Parameter arguments.</param>
    public sealed class InvalidMnemonicError(params string[] args): RuntimeError(8, args);

    /// <summary>
    /// &quot;'&lt;name&gt;' is an invalid addressing mode.&quot; (error code LB0009).
    /// </summary>
    /// <param name="args">Parameter arguments.</param>
    public sealed class InvalidMnemonicModeError(params string[] args): RuntimeError(9, args);

    /// <summary>
    /// &quot;Invalid integer literal type suffix '&lt;name&gt;'.&quot; (error code LB0010).
    /// </summary>
    /// <param name="args">Parameter arguments.</param>
    public sealed class InvalidIntSuffixSyntaxError(params string[] args): RuntimeError(10, args);

    /// <summary>
    /// &quot;'&lt;name&gt;' is way too wide to be able to be turned into any of the integral types.&quot; (error code LB0011).
    /// </summary>
    /// <param name="args">Parameter arguments.</param>
    public sealed class InvalidIntegerSyntaxError(params string[] args): RuntimeError(11, args);

    /// <summary>
    /// &quot;'&lt;name&gt;' is an invalid destination type length.&quot; (error code LB0012).
    /// </summary>
    /// <param name="args">Parameter arguments.</param>
    public sealed class InvalidMnemonicLengthError(params string[] args): RuntimeError(12, args);

    /// <summary>
    /// &quot;This operation results in a 32-byte integer, which is too wide for this architecture! Narrow down one of the operands!&quot; (error code LB0013).
    /// </summary>
    /// <param name="args">Parameter arguments.</param>
    public sealed class PotentialIntegerOverflowError(params string[] args): RuntimeError(13, args);

    /// <summary>
    /// &quot;'[&lt;name&gt;]' is an invalid memory address.&quot; (error code LB0014).
    /// </summary>
    /// <param name="args">Parameter arguments.</param>
    public sealed class InvalidMemoryLocationError(params string[] args): RuntimeError(14, args);

    /// <summary>
    /// &quot;'[&lt;name&gt;]' exceeds the current memory space and can make the session fall into the void.&quot; (error code LB0015).
    /// </summary>
    /// <param name="args">Parameter arguments.</param>
    public sealed class WowMemoryLocationError(params string[] args): RuntimeError(15, args);

    /// <summary>
    /// &quot;Invalid buffer size '&lt;name&gt;'.&quot; (error code LB0016).
    /// </summary>
    /// <param name="args">Parameter arguments.</param>
    public sealed class InvalidBufferSizeError(params string[] args): RuntimeError(16, args);

    /// <summary>
    /// &quot;The &lt;name&gt; instruction must have an addressing mode.&quot; (error code LB0017).
    /// </summary>
    /// <param name="args">Parameter arguments.</param>
    public sealed class CannotBeUntypedOpcodeError(params string[] args): RuntimeError(17, args);

    /// <summary>
    /// &quot;File or executable '&lt;name&gt;' does not exist.&quot; (error code LB0018).
    /// </summary>
    /// <param name="args">Parameter arguments.</param>
    public sealed class FileNotFoundError(params string[] args): RuntimeError(18, args);

    /// <summary>
    /// &quot;This division operation attempted to divide by zero. Next time, try jumping off the Sears Tower!&quot; (error code LB0019).
    /// </summary>
    /// <param name="args">Parameter arguments.</param>
    public sealed class DivisionByZeroError(params string[] args): RuntimeError(19, args);

    /// <summary>
    /// &quot;Invalid integer literal type prefix '&lt;name&gt;'.&quot; (error code LB0020).
    /// </summary>
    /// <param name="args">Parameter arguments.</param>
    public sealed class InvalidIntPrefixSyntaxError(params string[] args): RuntimeError(20, args);

    /// <summary>
    /// &quot;The numeral '&lt;name&gt;' is in octal, and shouldn't have the digits 8 or 9.&quot; (error code LB0021).
    /// </summary>
    /// <param name="args">Parameter arguments.</param>
    public sealed class OctalSyntaxError(params string[] args): RuntimeError(21, args);
}