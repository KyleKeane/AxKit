namespace KeyProbe;

/// <summary>
/// The key probe: what a window's text gets of a held key while NVDA runs (the messages with their lParam, the
/// keyboard's thread and async states, Raw Input), written to %TEMP%\axkit-work\key-probe-&lt;time&gt;.txt with a
/// summary at its end. Started by hand, it sends nothing: the user holds the keys its texts name. With --send it sends
/// the same keys itself once its window is in front, and closes. A tool of the repository, never shipped and never
/// started by axKit or by a test (docs/axKit/commands.md).
/// </summary>
public static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        var sending = args.Contains("--send", StringComparer.Ordinal);

        // The sampler's 5 ms and the sender's 33 ms need the timer at 1 ms; Windows' default is 15.6 ms.
        Native.timeBeginPeriod(1);
        try
        {
            ApplicationConfiguration.Initialize();
            using var file = new ProbeFile(sending);
            Application.Run(new ProbeForm(file, sending));
        }
        finally
        {
            Native.timeEndPeriod(1);
        }
    }
}
