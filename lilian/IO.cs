using Fonder.MurasakiUsagi.ChristineChrissy;
using static Fonder.MurasakiUsagi.ChristineChrissy.Constants;
using static Fonder.MurasakiUsagi.LilianBunnie.Machine;
using static Fonder.MurasakiUsagi.LilianBunnie.MarthaClient;

namespace Fonder.MurasakiUsagi.LilianBunnie;

public static partial class Program
{
    /// <summary>
    /// The <em>real</em> entry point of the program. We're coming in hot
    /// </summary>
    /// <param name="args">The program arguments.</param>
    /// <returns>
    /// 0 if the program ended without errors; the error code of the most common error code found
    /// in <see cref="PostOffice.LogBook"/> if otherwise.
    /// </returns>
    public static int Main(string[] args) =>
        ConHost.Run(a => MainAsync(a).GetAwaiter().GetResult(), args, "Fonder Lilian language environment", 800, 600);

    /// <summary>
    /// Reads a plaintext file (.fei file) and loads all of its instructions into memory.
    /// </summary>
    /// <remarks>
    /// fei = <b>F</b>onder <b>E</b>nvironment <b>I</b>L
    /// </remarks>
    /// <param name="me">The current <see cref="Machine"/> singleton.</param>
    /// <param name="path">The path to the file.</param>
    /// <exception cref="FileNotFoundError"></exception>
    public static void LoadPlaintext(Machine me, string path)
    {
        if (!File.Exists(path)) throw new FileNotFoundError(path);

        string[] file = File.ReadAllLines(path);
        int succ = 0, sloc = file.Count(__c);
        for (int i = 0; i < file.Length; i++)
        {
            if (!__c(file[i])) continue;
            try { me.WriteInstruction(file[i]); succ++; } // succ will be skipped
            catch (RuntimeError e) { me.Errors.Add(e); continue; }
        }

        if (me.Errors.Count > 0) foreach (RuntimeError e in me.Errors) e.Invoke().Wait();

        L($"{succ} of {sloc} loaded", fore: CYAN);

        static bool __c(string x) => !(string.IsNullOrEmpty(x) || x.Trim().StartsWith('#'));
    }

    /// <summary>
    /// Reads a line from the terminal. Upon entry, the caret backtracks then replaces the line
    /// with proper information. This is inspired by the machine code monitor program <c>MONITOR</c>
    /// on the Commodore VIC-20, 64 and 128.
    /// </summary>
    public static int ReadREPL()
    {
        __d();
        ForegroundColor = GREY; BackgroundColor = BLACK;
        string info = (Prompt($"{mach.InstructionPointer:X8}", required: true) as string)!.ToLower();
        int snapshot = mach.InstructionPointer; Instruction inst = Instruction.Empty;

        if (info.StartsWith('/'))
        {
            string[] args = info.Split(' ');
            string comm = args[0][1..];

            switch (comm)
            {
                case "exit": return -1;
                case "reb": return -2;
                case "mem": L(mach.DumpMemory(), fore: CYAN); break;
                case "goto" when int.TryParse(args[1], out int loc): mach.InstructionPointer = loc; break;
                case "reg": L(mach.DumpRegisters(), fore: CYAN); break;
                case "run": mach.InstructionPointer = 0; mach.Run(); __d(); break;
                case "stp": mach.TryStep(); __d(); break;
                case "lod": LoadPlaintext(mach, "test.fei"); __d(); break;
                case "hlp":
                    L(
                    "exit: exits this program\n" +
                    "reb: restarts this session.\n" +
                    "mem: dumps the memory.\n" +
                    "reg: dumps the register.\n" +
                    "run: runs the entire sequence of instructions.\n" +
                    "lod: loads test.fei.\n" +
                    "stp: steps once.\n" +
                    "hlp: prints this message.", BLUE); break;
            }

            return 0;
        }
        else if (string.IsNullOrWhiteSpace(info)) return 0;
        else
        {
            try { Instruction.Parse(mach, info, out byte[] result); }
            catch (RuntimeError e) { mach.Errors.Add(e); }
        }

        __c();
      
        int j = mach.Errors.Count;
        if (j > 0) L($"{mach.InstructionPointer:X8} ! Errors have occurred. See below for details.", fore: RED);
        else L($"");

        static void __c()
        {
            CursorTop -= CursorTop == 0 ? 0 : 1; CursorLeft = 0;
            Write(new string(' ', Buf.Cols - 1)); CursorLeft = 0;
        }

        static void __d()
        {
            var pending = mach.Errors.Select(e => e.Invoke()).ToArray();
            Task.WaitAll(pending);
            PostOffice.PostAll((msg, color) => msgService.Log(msg, fore: color));
            mach.Errors.Clear();
        }

        return 0;
    }
}