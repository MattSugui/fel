namespace Fonder.MurasakiUsagi.MarthaDotty

open System
open System.Collections.Generic
open System.Collections.Concurrent
open System.Text
open System.Threading.Tasks
open System.Threading.Channels

/// The standard output delegation.
type LogDelegate = delegate of string * ConsoleColor -> unit

/// The severity of the message.
type MessageType =      
    /// Information. Can be ignored safely and appears as blue text.
    | Info
    /// Warning. Can be treated like errors and appears as yellow text.
    | Warning
    /// Error. Will halt program execution and appears as red text.
    | Error

/// <summary>
/// Message event arguments.
/// </summary>
type MessageEventArgs =
    {
        /// The message body.
        Message: string
        /// The code of the message.
        Code: int
        /// The severity of the message.
        Type: MessageType
    }
    with
    /// Allows the insertion of multiple object references into the message body.
    member this.PlugIn(args: string[]) =
        { this with Message = String.Format(this.Message, args |> Array.map box) }

    /// Allows the insertion of a location and multiple object references into the message body.
    member this.PlugInWithLoc(line: int, col: int, args: string[]) =
        { this with Message = $"({line}, {col}) " + String.Format(this.Message, args |> Array.map box) }

    /// <summary>
    /// Premade messages loaded in by the static constructor. These are the only
    /// <see cref="MessageEventArgs"/> instances that can have codes other than -1.
    /// </summary>
    static member val Prefabs : MessageEventArgs[] = [||] with get, set

    /// The empty message. This is the default value given by the factory, and has a code
    /// of -1.
    static member Nothing =
        { Message = ""; Code = -1; Type = Info }

    /// <summary>
    /// Message factory. Creates a custom message with code -1 and severity
    /// <see cref="MessageType.Info"/>.
    /// </summary>
    /// <param name="message">The message.</param>
    /// <param name="type">The severity of the message.</param>
    static member Create(message: string) =
        { Message = message; Code = -1; Type = Info }

    /// <summary>
    /// Message factory. Creates a custom message with code -1 and severity
    /// <see cref="MessageType.Info"/>.
    /// </summary>
    /// <param name="message">The message.</param>
    /// <param name="typ">The severity of the message.</param>
    static member Create(message: string, typ: MessageType) =
        { Message = message; Code = -1; Type = typ }

    /// <summary>
    /// Message factory. Creates a custom message with code -1, the given string as the
    /// message with severity <see cref="MessageType.Info"/>. This overload allows the
    /// insertion of multiple object references.
    /// </summary>
    /// <param name="message">The message.</param>
    /// <param name="typ">The severity of the message.</param>
    /// <param name="args">The items to be interpolated with the message.</param>
    static member Create(message: string, args: string[]) =
        { Message = String.Format(message, args); Code = -1; Type = Info }

    /// <summary>
    /// Message factory. Creates a custom message with code -1, the given string as the
    /// message with severity <see cref="MessageType.Info"/>. This overload allows the
    /// insertion of multiple object references.
    /// </summary>
    /// <param name="message">The message.</param>
    /// <param name="typ">The severity of the message.</param>
    /// <param name="args">The items to be interpolated with the message.</param>
    static member Create(message: string, typ: MessageType, args: string[]) =
        { Message = String.Format(message, args); Code = -1; Type = typ }

    /// <summary>
    /// Message factory. Takes in a code and looks it up. If code is not found, it only
    /// returns <see cref="Nothing"/>.
    /// </summary>
    /// <param name="code"></param>
    /// <returns>Either a premade <see cref="MessageEventArgs"/> or <see cref="Nothing"/>.</returns>
    static member Create(code: int) =
        MessageEventArgs.Prefabs
        |> Array.tryFind (fun m -> m.Code = code)
        |> Option.defaultValue MessageEventArgs.Nothing

    /// <summary>
    /// Message factory. Takes in a code and looks it up. If code is not found, it only
    /// returns <see cref="Nothing"/>. This overload allows the insertion of multiple
    /// object references.
    /// </summary>
    /// <param name="code">The message code.</param>
    /// <param name="args">The items to be interpolated with the message.</param>
    /// <returns>Either a premade <see cref="MessageEventArgs"/> or <see cref="Nothing"/>.</returns>
    static member Create_ByCodeArgs(code: int, args: string[]) =
        match MessageEventArgs.Prefabs |> Array.tryFind(fun m -> m.Code = code) with
        | Some thing -> thing.PlugIn(args)
        | None -> MessageEventArgs.Nothing

    /// <summary>
    /// Message factory. Takes in a code and looks it up. If code is not found, it only
    /// returns <see cref="Nothing"/>. This overload allows the insertion of multiple
    /// object references and the location of the error.
    /// </summary>
    /// <param name="code">The message code.</param>
    /// <param name="line">The line where the erroneous token came from.</param>
    /// <param name="col">The column on the line where the erroneous token came from.</param>
    /// <param name="args">The items to be interpolated with the message.</param>
    /// <returns>Either a premade <see cref="MessageEventArgs"/> or <see cref="Nothing"/>.</returns>
    static member Create_ByCodeArgsAndLoc(code: int, line: int, col: int, args: string[]) =
        match MessageEventArgs.Prefabs |> Array.tryFind(fun m -> m.Code = code) with
        | Some thing -> thing.PlugInWithLoc(line, col, args)
        | None -> MessageEventArgs.Nothing

/// The message broadcaster, or "crier". This should only appear as a singleton throughout the
/// Lilian programming language environment.
type Crier() =
    let infoEvent = new Event<EventHandler<MessageEventArgs>, MessageEventArgs>()
    let warningEvent = new Event<EventHandler<MessageEventArgs>, MessageEventArgs>()
    let errorEvent = new Event<EventHandler<MessageEventArgs>, MessageEventArgs>()

    /// Triggers when an information message is sent to the crier.
    [<CLIEvent>] member _.OnInformation = infoEvent.Publish
    /// Triggers when a warning message is sent to the crier.
    [<CLIEvent>] member _.OnWarning = warningEvent.Publish
    /// Triggers when an error message is sent to the crier.
    [<CLIEvent>] member _.OnError = errorEvent.Publish

    /// Broadcasts a message to the crier.
    member this.Broadcast(args: MessageEventArgs) =
        match args.Type with
        | Info -> infoEvent.Trigger(this, args)
        | Warning -> warningEvent.Trigger(this, args)
        | Error -> errorEvent.Trigger(this, args)

/// The message broadcaster, or "crier". This should only appear as a singleton throughout the
/// Lilian programming language environment. This is an asynchronous version.
type CrierAsync() =
    let channel = Channel.CreateUnbounded<MessageEventArgs>()
    let infoEvent = new Event<EventHandler<MessageEventArgs>, MessageEventArgs>()
    let warningEvent = new Event<EventHandler<MessageEventArgs>, MessageEventArgs>()
    let errorEvent = new Event<EventHandler<MessageEventArgs>, MessageEventArgs>()

    /// Triggers when an information message is sent to the crier.
    [<CLIEvent>] member _.OnInformation = infoEvent.Publish
    /// Triggers when a warning message is sent to the crier.
    [<CLIEvent>] member _.OnWarning = warningEvent.Publish
    /// Triggers when an error message is sent to the crier.
    [<CLIEvent>] member _.OnError = errorEvent.Publish

    /// Broadcasts a message to the crier.
    member this.Broadcast(args: MessageEventArgs) =
        channel.Writer.TryWrite(args) |> ignore

    member this.BroadcastAsync(args: MessageEventArgs): Task =
        Task.Run(fun () ->
            match args.Type with
                | Info    -> infoEvent.Trigger(this, args)
                | Warning -> warningEvent.Trigger(this, args)
                | Error   -> errorEvent.Trigger(this, args))

    /// Starts up the asynchronous channel.
    member this.StartLoop() =      
        let rec loop () = task {
            let! args = channel.Reader.ReadAsync()
            match args.Type with
            | Info    -> infoEvent.Trigger(this, args)
            | Warning -> warningEvent.Trigger(this, args)
            | Error   -> errorEvent.Trigger(this, args)
            return! loop ()
        }
        loop() |> ignore

/// The message logger, or "post office". This should only appear as a singleton throughout the
/// Lilian programming language environment.
type PostOffice(logFn: LogDelegate, compilationMode: bool, padding: bool) =

    /// Internal F#-side logbook.
    static let logBook = ConcurrentQueue<MessageEventArgs>()

    /// The incumbent list of messages. They are all spat out at the end of compile time, if set
    /// to compilation mode; otherwise, such as in REPL mode, the messages are immediately spat out.
    static member LogBook
        with get() = logBook.ToArray()

    /// Indicates whether an error has been found. If this is set to true,
    /// the program will halt execution of commands or the finished interpretation.
    static member val ErrorFound = false with get, set

    /// Posts informational messages in blue text.
    member _.PostInformation(sender: obj, e: MessageEventArgs) =
        if compilationMode then logBook.Enqueue(e)
        else logFn.Invoke(
            (if e.Code > -1 then sprintf "%s: [%04d] " (if padding then "        " else "") e.Code else "") + e.Message,
            ConsoleColor.Blue
        )

    /// Posts warning messages in yellow text.
    member _.PostWarning(sender: obj, e: MessageEventArgs) =
        if compilationMode then logBook.Enqueue(e)
        else logFn.Invoke(
            (if e.Code > -1 then sprintf "%s: [%04d] " (if padding then "        " else "") e.Code else "") + e.Message,
            ConsoleColor.Yellow
        )

    /// Posts error messages in red text.
    member _.PostError(sender: obj, e: MessageEventArgs) =
        if compilationMode then logBook.Enqueue(e)
        else logFn.Invoke(
            (if e.Code > -1 then sprintf "%s: [%04d] " (if padding then "        " else "") e.Code else "") + e.Message,
            ConsoleColor.Red
        )
        PostOffice.ErrorFound <- true

    /// Message waterfall.
    static member PostAll(logFn: LogDelegate) =
        let mutable e = Unchecked.defaultof<MessageEventArgs>
        while logBook.TryDequeue(&e) do
            let color =
                match e.Type with
                | Info -> ConsoleColor.Blue
                | Warning -> ConsoleColor.Yellow
                | Error -> ConsoleColor.Red
            logFn.Invoke(
                (if e.Code > -1 then sprintf "         : [%04d] " e.Code else "") + e.Message,
                color
            )
