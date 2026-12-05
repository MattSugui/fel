global using Fonder.MurasakiUsagi.MarthaDotty;
global using System.Reflection;
global using static Fonder.MurasakiUsagi.ChristineChrissy.Terminal;
using Fonder.MurasakiUsagi.ChristineChrissy;

namespace Fonder.MurasakiUsagi.LilianBunnie;

/// <summary>
/// The main entry point for the Lilian program.
/// </summary>
public static partial class Program
{
    /// <summary>
    /// A representation of the Martha messaging service.
    /// </summary>
    private static readonly MarthaClient msgService = new();

    /// <summary>
    /// The town crier (i.e., the broadcaster of compiler messages).
    /// </summary>
    internal static CrierAsync crier = null!;

    /// <summary>
    /// Shared Machine instance used by the containing type.
    /// </summary>
    internal static Machine mach = null!;

    /// <summary>
    /// The main entry point for the Lilian program.
    /// </summary>
    /// <param name="args">The program arguments.</param>
    /// <returns>
    /// 0 if the program ended without errors; the error code of the most common error code found
    /// in <see cref="PostOffice.LogBook"/> if otherwise.
    /// </returns>
    public static async Task<int> MainAsync(string[] args)
    {
    start:
        Clear();

        if (Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion.Contains("releaseman"))
            ReleaseMode = true; // do everything at runtime lmao

        //_logo();
        L(verarr[0], fore: ConsoleColor.Red);
        L(verarr[1], fore: ConsoleColor.Green);
        L(verarr[2]+"\n", fore: ConsoleColor.Blue);

        crier = new(); crier.StartLoop();
        PostOffice postOffice = new((msg, color) => msgService.Log(msg, fore: color), compilationMode: CompilationMode, padding: false);
        crier.OnInformation += postOffice.PostInformation!;
        crier.OnWarning += postOffice.PostWarning!;
        crier.OnError += postOffice.PostError!;

        mach = new(64);

        /*int mag = -2;
        do
        {
            string mem = (Prompt(
                "Enter a size allocation in the syntax NL where N is the number and\nL is the magnitude.\n" +
                "Supported magnitudes: B for x1, K for x1024, M for x1048576 and G for x1073741824.\n" +
                "No magnitude = K by default. No input = 64K by default.",
                required: true, numeric: true) as string)!.ToLower();

            if (string.IsNullOrEmpty(mem)) { mach = new(64); break; }

            if (!int.TryParse(mem[..^2], out int sz)) continue;

            mag = char.IsDigit(mem[^1]) ? -1 : mem[^1] switch
            {
                'b' or 'B' => 0,
                'k' or 'K' => 1,
                'm' or 'M' => 2,
                'g' or 'G' => 3,
                _ => -2
            };

            mach = new(sz, mag == -1 ? 1 : mag);

        } while (mag == -2);*/

        Host.Ready = true;

        L($"{mach.Memory.Length} bytes free.", ConsoleColor.Green);
        L("Type \"/hlp\" for a list of commands.",ConsoleColor.Blue);

        while (true)
        {
            switch (ReadREPL())
            {
                case -1: goto end;
                case -2: goto start;
            }
        }

    end:
        if (CompilationMode) PostOffice.PostAll((msg, color) => msgService.Log(msg, fore: color));
        return 0;
    }

    #region Nutrition information
    /// <summary>
    /// Is flipped on if the release tag says "releaseman"; otherwise, treat this as a beta.
    /// </summary>
    /// <remarks>
    /// Release candidates are exempt from being called betas due to technicalities. That's why they're called
    /// <em>release</em> candidates.
    /// </remarks>
    internal static bool ReleaseMode { get; set; }

    /// <summary>
    /// The version string. Set once to prevent memory yummy
    /// </summary>
    internal static readonly string ver = $"{Properties.Resources.Title}\n" +
            "Version " + Assembly.GetExecutingAssembly().GetName().Version!.ToString() + (ReleaseMode ? "" : " (for testing purposes only)") + "\n" +
            Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyCopyrightAttribute>()!.Copyright;

    /// <summary>
    /// The same as <see cref="ver"/> but split by newlines.
    /// </summary>
    internal static readonly string[] verarr = ver.Split('\n');

    /// <summary>
    /// The logo that appears at the top of the prompt.
    /// </summary>
    [Obsolete] internal static readonly string logo = """                                        
  ___             _ 
 / __)           (_)
| |__ ____  ____  _ 
|  __)  _ \|    \| |
| |  | | | | | | | |
|_|  |_| |_|_|_|_|_|
                    
""";
    #endregion

    /// <summary>
    /// Indicates whether the program is in compilation mode. If <see langword="true"/>, the program
    /// will not prompt for input and will instead execute the code file(s) provided in the
    /// program arguments. This is the default whenever there <em>are</em> program arguments. If
    /// <see langword="false"/>, the program will instead run in REPL mode where code is sent in one
    /// at a time, with errors immediately appearing if any.
    /// </summary>
    public static bool CompilationMode { get; set; } = false;

    /// <summary>
    /// Puts something to the standard output.
    /// </summary>
    /// <param name="message">The message.</param>
    /// <param name="fore">The foreground color.</param>
    /// <param name="back">The background color.</param>
    public static void S(string message, ConsoleColor? fore = null, ConsoleColor? back = null)
        => msgService.Say(message, fore, back);

    /// <summary>
    /// Puts something to the standard output with a newline. Passing nothing to <paramref name="message"/>
    /// is in effect just skipping a line.
    /// </summary>
    /// <param name="message">The message.</param>
    /// <param name="fore">The foreground color.</param>
    /// <param name="back">The background color.</param>
    public static void L(string message = "", ConsoleColor? fore = null, ConsoleColor? back = null)
        => msgService.Log(message, fore, back);

    /// <summary>
    /// Puts "&gt;" to the standard output to prompt the user for an input. This can be
    /// optionally preceded by a message.
    /// </summary>
    /// <remarks>
    /// Prompt(required:<see langword="true"/>) without any message is functionally
    /// the same as sending nothing to the REPL and it just spitting out another prompt.
    /// </remarks>
    /// <param name="message">The message to display before the prompt.</param>
    /// <param name="required">Indicates whether the input is required. If <see langword="true"/>,
    /// the prompt will be repeated until the user gives an answer.</param>
    /// <param name="numeric">Indicates whether the input is numeric. If the input is invalid,
    /// it will be treated as if nothing was inputted. If valid, this function will return an <see cref="int"/>.
    /// Sending null as a response (such as when this prompt is not required) will give 0.</param>
    private static object? Prompt(string? message = null, bool required = false, bool numeric = false)
    {
        object answer;
        do
        {
            Write((message is not null ? message + " " : "") + "> ");
            string temp = ReadLine()!;
            if (numeric && int.TryParse(temp, out int anint)) answer = anint;
            else answer = temp;
        }
        while (required && answer is null);
        if (answer is null && numeric) answer = 0;

        return answer;
    }
}