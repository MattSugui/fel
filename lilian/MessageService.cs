namespace Fonder.MurasakiUsagi.LilianBunnie;

/// <summary>
/// Accommodates <see cref="MarthaDotty"/>'s classes.
/// </summary>
internal partial class MarthaClient
{
    /// <summary>
    /// Puts something to the standard output.
    /// </summary>
    /// <param name="message">The message.</param>
    /// <param name="fore">The foreground color.</param>
    /// <param name="back">The background color.</param>
    public void Say(string message, ConsoleColor? fore = null, ConsoleColor? back = null)
    {
        lock (Buf.Gate)
        {
            ConsoleColor of = ForegroundColor, ob = BackgroundColor;
            if (fore is not null) ForegroundColor = fore.Value;
            if (back is not null) BackgroundColor = back.Value;
            WriteAbove(message);
            ForegroundColor = of;
            BackgroundColor = ob;
        }
    }

    /// <summary>
    /// Puts something to the standard output with a newline.
    /// </summary>
    /// <param name="message">The message.</param>
    /// <param name="fore">The foreground color.</param>
    /// <param name="back">The background color.</param>
    public void Log(string message, ConsoleColor? fore = null, ConsoleColor? back = null)
        => Say(message + "\n", fore, back);
}