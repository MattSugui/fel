using SDL; 
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using static SDL.SDL3;

namespace Fonder.MurasakiUsagi.ChristineChrissy;

/// <summary>
/// The primary SDL host.
/// </summary>
public static unsafe class Host
{
    /// <summary>
    /// Backing field for <see cref="Ready"/>
    /// </summary>
    private static bool _ready;

    /// <summary>
    /// Set by the program thread when startup is done; the splash ends when this is true (and the
    /// minimum time has passed).
    /// </summary>
    public static bool Ready
    {
        get => Volatile.Read(ref _ready);
        set => Volatile.Write(ref _ready, value);
    }

    /// <summary>
    /// Backing field for <see cref="Done"/>
    /// </summary>
    private static bool _done;

    /// <summary>
    /// Set by the program thread when execution is done; the programme shell closes upon receiving
    /// this signal.
    /// </summary>
    public static bool Done
    {
        get => Volatile.Read(ref _done);
        set => Volatile.Write(ref _done, value);
    }

    /// <summary>
    /// The width of the characters in pixels.
    /// </summary>
    private const int CW = 8;

    /// <summary>
    /// The height of the characters in pixels.
    /// </summary>
    private const int CH = 16;

    /// <summary>
    /// The time spent dedicated to flashing the splash screen.
    /// </summary>
    private const ulong SPLASHDURATION = 1500;

    /// <summary>
    /// The time dedicated to fading the splash screen in.
    /// </summary>
    private const ulong SPLASHFADE = 500;

    /// <summary>
    /// The width of the canvas in graphics mode.
    /// </summary>
    private const int GRAPHICSW = 800;

    /// <summary>
    /// The height of the canvas in graphics mode.
    /// </summary>
    private const int GRAPHICSH = 600;

    /// <summary>
    /// scroll wheel tings
    /// </summary>
    private static float wheelAcc;

    /// <summary>
    /// Time elapsed in ticks since the last key press.
    /// </summary>
    private static ulong lastInput;


    /// <summary>
    /// Terminal window things that run until closure thereof.
    /// </summary>
    /// <param name="title">The title of the window.</param>
    public static void Run(string title, int winW = 0, int winH = 0)
    {
        if (!SDL_Init(SDL_InitFlags.SDL_INIT_VIDEO))
            throw new InvalidOperationException("SDL_Init failed: " + SDL_GetError());

        var b = Terminal.Buf;
        int w = b.Cols * CW, h = b.Rows * CH;

        if (winW <= 0 || winH <= 0) { winW = w * 2; winH = h * 2; }

        SDL_Window* win = SDL_CreateWindow(title, winW, winH, 0);
        SDL_Renderer* ren = SDL_CreateRenderer(win, (string?)null);
        if (win == null || ren == null) throw new InvalidOperationException(SDL_GetError());

        SDL_SetRenderVSync(ren, 1);
        SDL_SetRenderLogicalPresentation(ren, w, h,
            SDL_RendererLogicalPresentation.SDL_LOGICAL_PRESENTATION_INTEGER_SCALE);

        SDL_Texture* font = LoadFont(ren);
        SDL_Texture* splash = LoadSplash(ren);
        ulong? splashStart = null;
        bool splashing = splash != null, ingfx = splashing;
        SDL_StartTextInput(win);
        ulong? fadeStart = null;     // set when the splash has been told to end

        if (ingfx) SDL_SetRenderLogicalPresentation(ren, GRAPHICSW, GRAPHICSH,
            SDL_RendererLogicalPresentation.SDL_LOGICAL_PRESENTATION_LETTERBOX);
        else _t(win, ren, w, h);

        bool running = true;
        while (running && !Done)
        {
            SDL_Event e;
            while (SDL_PollEvent(&e))
            {
                switch ((SDL_EventType)e.type)
                {
                    case SDL_EventType.SDL_EVENT_QUIT:
                        running = false; break;
                    case SDL_EventType.SDL_EVENT_KEY_DOWN when splashing:
                        if (!e.key.repeat && splashStart is ulong ss && SDL_GetTicks() - ss > 300)
                            fadeStart ??= SDL_GetTicks();
                        break;
                    case SDL_EventType.SDL_EVENT_TEXT_INPUT when splashing:
                        break;                           // don't type into the prompt behind the splash
                    case SDL_EventType.SDL_EVENT_TEXT_INPUT:
                        Terminal.OnText(Marshal.PtrToStringUTF8((IntPtr)e.text.text) ?? "");
                        lastInput = SDL_GetTicks();
                        break;
                    case SDL_EventType.SDL_EVENT_KEY_DOWN:
                        HandleKey(e.key); break;
                    case SDL_EventType.SDL_EVENT_MOUSE_WHEEL:
                        wheelAcc += e.wheel.y * 3;                // 3 lines per notch; positive y = scroll up
                        int steps = (int)wheelAcc;
                        if (steps != 0) { Terminal.Scroll(steps); wheelAcc -= steps; }
                        break;
                }
            }

            if(splashing)
            {
                ulong now = SDL_GetTicks();
                splashStart ??= now;
                ulong t = now - splashStart.Value;

                // timer/ready path: begin the fade once both conditions hold
                if (fadeStart is null && t >= SPLASHFADE + SPLASHDURATION && Ready)
                    fadeStart = now;

                // fade-in factor, 0..1
                double a = Math.Min(1.0, (double)t / SPLASHFADE);

                // fade-out factor, 1..0
                if (fadeStart is ulong fs)
                {
                    double o = 1.0 - (double)(now - fs) / SPLASHFADE;
                    if (o <= 0) splashing = false;
                    else a = Math.Min(a, o);      // min() so a skip during the fade-in doesn't jump brighter
                }

                if (splashing)
                {
                    DrawSplash(ren, splash, (byte)(255 * a), GRAPHICSW, GRAPHICSH);
                    continue;
                }
            }

            if (ingfx && !splashing)
            {
                _t(win, ren, w, h);
                ingfx = false;
            }

            Draw(ren, font);
        }

        Terminal.Close();                       // unblocks a pending ReadLine
        SDL_DestroyTexture(font);
        SDL_DestroyRenderer(ren);
        SDL_DestroyWindow(win);
        SDL_Quit();
    }

    /// <summary>
    /// Enters into text mode.
    /// </summary>
    /// <param name="win">The window.</param>
    /// <param name="ren">The renderer.</param>
    /// <param name="w">The width in columns.</param>
    /// <param name="h">The height in rows.</param>
    /// <param name="rewin">If <see langword="true"/>, will also resize the window.</param>
    private static void _t(SDL_Window* win, SDL_Renderer* ren, int w, int h, bool rewin = false)
    {
        if (rewin)
        {
            // optional: make the window itself change size too, like a real mode switch
            SDL_SetWindowSize(win, w * 2, h * 2);     // 1280x800 = exact 2x of 640x400
            SDL_SetWindowPosition(win, (int)SDL_WINDOWPOS_CENTERED, (int)SDL_WINDOWPOS_CENTERED);
        }

        SDL_SetRenderLogicalPresentation(ren, w, h,
            SDL_RendererLogicalPresentation.SDL_LOGICAL_PRESENTATION_INTEGER_SCALE);
    }

    /// <summary>
    /// Loads the font into the terminal.
    /// </summary>
    /// <param name="ren">The renderer.</param>
    /// <returns>A <see cref="SDL_Texture"/> that represents this font.</returns>
    /// <exception cref="FileNotFoundException"></exception>
    private static SDL_Texture* LoadFont(SDL_Renderer* ren)
    {
        // 128x256 BMP: 16x16 grid of 8x16 glyphs, white on black, in CP437 order
        SDL_Surface* surf = SDL_LoadBMP(Path.Combine(AppContext.BaseDirectory, "font.bmp"));
        if (surf == null) throw new FileNotFoundException("font.bmp: " + SDL_GetError());

        SDL_SetSurfaceColorKey(surf, true, SDL_MapSurfaceRGB(surf, 0, 0, 0));  // black = transparent
        SDL_Texture* tex = SDL_CreateTextureFromSurface(ren, surf);
        SDL_DestroySurface(surf);
        SDL_SetTextureScaleMode(tex, SDL_ScaleMode.SDL_SCALEMODE_NEAREST);
        return tex;
    }

    /// <summary>
    /// Loads in the splash image.
    /// </summary>
    /// <param name="ren">The renderer.</param>
    /// <returns>The splash image.</returns>
    private static SDL_Texture* LoadSplash(SDL_Renderer* ren)
    {
        // any BMP works; 640x400 (80*8 x 25*16) fills the logical canvas exactly
        SDL_Surface* surf = SDL_LoadBMP(Path.Combine(AppContext.BaseDirectory, "splash.bmp"));
        if (surf == null) return null;          // no splash file = skip it
        SDL_Texture* tex = SDL_CreateTextureFromSurface(ren, surf);
        SDL_DestroySurface(surf);
        SDL_SetTextureBlendMode(tex, SDL_BlendMode.SDL_BLENDMODE_BLEND);
        SDL_SetTextureScaleMode(tex, SDL_ScaleMode.SDL_SCALEMODE_NEAREST);
        return tex;
    }

    /// <summary>
    /// Draws the splash image on the screen.
    /// </summary>
    /// <param name="ren">The renderer.</param>
    /// <param name="splash">The splash image.</param>
    /// <param name="alpha">The transparency of the splash screen.</param>
    /// <param name="w">Width of the splash.</param>
    /// <param name="h">Height of the splash.</param>
    private static void DrawSplash(SDL_Renderer* ren, SDL_Texture* splash, byte alpha, int w, int h)
    {
        SDL_SetRenderDrawColor(ren, 0, 0, 0, 255);
        SDL_RenderClear(ren);

        SDL_SetTextureAlphaMod(splash, alpha);

        float tw, th; SDL_GetTextureSize(splash, &tw, &th);
        SDL_FRect dst = new() { x = (w - tw) / 2, y = (h - th) / 2, w = tw, h = th };
        SDL_RenderTexture(ren, splash, null, &dst);
        SDL_RenderPresent(ren);
    }

    /// <summary>
    /// Handles keybinds.
    /// </summary>
    /// <param name="k">A keybind.</param>
    private static void HandleKey(SDL_KeyboardEvent k)
    {
        bool ctrl = (k.mod & SDL_Keymod.SDL_KMOD_CTRL) != 0;
        switch (k.key)
        {   
            case SDL_Keycode.SDLK_RETURN:
            case SDL_Keycode.SDLK_KP_ENTER: Terminal.OnKey(TerminalKey.Enter);  break;
            case SDL_Keycode.SDLK_BACKSPACE: Terminal.OnKey(TerminalKey.Backspace); break;
            case SDL_Keycode.SDLK_DELETE: Terminal.OnKey(TerminalKey.Delete); break;
            case SDL_Keycode.SDLK_LEFT: Terminal.OnKey(TerminalKey.Left); break;
            case SDL_Keycode.SDLK_RIGHT: Terminal.OnKey(TerminalKey.Right); break;
            case SDL_Keycode.SDLK_HOME: Terminal.OnKey(TerminalKey.Home); break;
            case SDL_Keycode.SDLK_END: Terminal.OnKey(TerminalKey.End); break;
            case SDL_Keycode.SDLK_UP: Terminal.OnKey(TerminalKey.Up); break;
            case SDL_Keycode.SDLK_DOWN: Terminal.OnKey(TerminalKey.Down); break;
            case SDL_Keycode.SDLK_V when ctrl: Terminal.OnText(SDL_GetClipboardText() ?? ""); break;
            case SDL_Keycode.SDLK_PAGEUP: Terminal.OnKey(TerminalKey.PageUp); break;
            case SDL_Keycode.SDLK_PAGEDOWN: Terminal.OnKey(TerminalKey.PageDown); break;
        }
        lastInput = SDL_GetTicks();
    }

    private static void Draw(SDL_Renderer* ren, SDL_Texture* font)
    {
        var b = Terminal.Buf;
        SDL_SetRenderDrawColor(ren, 0, 0, 0, 255);
        SDL_RenderClear(ren);

        lock (b.Gate)
        {
            for (int y = 0; y < b.Rows; y++)
                for (int x = 0; x < b.Cols; x++)
                {
                    Cell c = b.CellAt(x, y);
                    SDL_FRect dst = new() { x = x * CW, y = y * CH, w = CW, h = CH };

                    if (c.B != 0)
                    {
                        var bg = Palette.Rgb[c.B];
                        SDL_SetRenderDrawColor(ren, bg.R, bg.G, bg.B, 255);
                        SDL_RenderFillRect(ren, &dst);
                    }
                    if (c.Ch > ' ')
                    {
                        int i = Cp437.Index(c.Ch);
                        SDL_FRect src = new() { x = (i & 15) * CW, y = (i >> 4) * CH, w = CW, h = CH };
                        var fg = Palette.Rgb[c.F];
                        SDL_SetTextureColorMod(font, fg.R, fg.G, fg.B);
                        SDL_RenderTexture(ren, font, &src, &dst);
                    }
                }

            if (b.ViewOffset == 0)
            {
                bool on = SDL_GetTicks() - lastInput < 500 || (SDL_GetTicks() / 500) % 2 == 0;
                if (b.CursorVisible && Terminal.Reading && on)         // blinking underline cursor, live view only
                {
                    Cell c = b.CellAt(b.X, b.Y);
                    var fg = Palette.Rgb[(int)b.Foreground];
                    SDL_FRect cur = new() { x = b.X * CW, y = b.Y * CH, w = CW, h = CH };

                    SDL_SetRenderDrawColor(ren, fg.R, fg.G, fg.B, 255);
                    SDL_RenderFillRect(ren, &cur);

                    if (c.Ch > ' ')
                    {
                        int i = Cp437.Index(c.Ch);
                        SDL_FRect src = new() { x = (i & 15) * CW, y = (i >> 4) * CH, w = CW, h = CH };
                        var bg = Palette.Rgb[c.B];                       // glyph takes the background colour
                        SDL_SetTextureColorMod(font, bg.R, bg.G, bg.B);
                        SDL_RenderTexture(ren, font, &src, &cur);
                    }
                }
            }
            else
            {
                // scrollbar: thumb size = visible fraction of everything; top of the track = oldest line
                float total = b.HistCount + b.Rows;
                float barH = Math.Max(8f, CH * b.Rows / total);
                float top = (CH - barH) * (1f - (float)b.ViewOffset / b.HistCount);
                SDL_FRect bar = new() { x = b.Cols * CW - 3, y = top, w = 3, h = barH };
                SDL_SetRenderDrawColor(ren, 170, 170, 170, 255);
                SDL_RenderFillRect(ren, &bar);
            }
        }
        SDL_RenderPresent(ren);
    }
}

/// <summary>
/// The primary console host.
/// </summary>
public static class ConHost
{
    /// <summary>
    /// Runs a new instance of the console.
    /// </summary>
    /// <param name="program">The entry point of the program.</param>
    /// <param name="args">The program arguments.</param>
    /// <param name="title">The title that appears on the caption bar.</param>
    /// <returns>The status code of whatever program is injected here.</returns>
    public static int Run(Func<string[], int> program, string[] args, string title = "Lilian", int width = 0, int height = 0)
    {
        int code = 0;
        var worker = new Thread(() =>
        {
            try { code = program(args); Host.Done = true; }
            catch (Exception e) { _kebugchk(e); code = 1; }
        }, 16 * 1024 * 1024)
        { IsBackground = true, Name = "Lilian main" };

        worker.Start();
        Host.Run(title, width, height);
        return code;
    }

    /// <summary>
    /// Displays a blue screen of death that displays the exception details.
    /// </summary>
    /// <param name="e">The exception.</param>
    private static void _kebugchk(Exception e)
    {
        Terminal.ForegroundColor = ConsoleColor.White;
        Terminal.BackgroundColor = ConsoleColor.DarkBlue;
        Terminal.Clear();
        Terminal.Write($"""

A problem has been detected and Fonder Citrus has been shut down to prevent
damage to your computer.

{string.Join("_",string._fna(e.GetType().Name).Split(" ")[1..^1]).ToUpper()}

*** Technical information:
{e.StackTrace}

""");
        
    }

    /// <summary>
    /// them fuckin brand spankin new syntaxes
    /// </summary>
    /// <param name=""></param>
    extension(string)
    {
        /// <summary>
        /// The same as LilianBunnie's FormaliseNameArt, but localised within this project.
        /// </summary>
        /// <param name="name">The name of a type.</param>
        /// <param name="omission">The common denominator to eliminate (e.g., &quot;Branch&quot;).</param>
        /// <param name="the">If true, make the article definite.</param>
        /// <returns>The name of a type but without its suffix.</returns>
        static string _fna(string name, string omission = null!, bool the = false)
        {
            string ret;
            if (omission is not null && name.Contains(omission))
                ret = Regex.Match(name, "([A-Za-z0-9]+)" + ToSentence(omission)).Groups[1].Value;
            else ret = name;


            ret = Regex.Replace(ret, "(?<=[a-z])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z])|(?<=[A-Z])(?=[A-Z]$)|(?<=[0-9])(?=[A-Za-z])", " ");

            return the ? "the " : "a" + ("AEIOU".Contains(ret[0]) ? "n " : " ") + ret;

            static string ToSentence(string val) => val[0].ToString().ToUpperInvariant() + val[1..].ToLowerInvariant();
        }
    }
}

