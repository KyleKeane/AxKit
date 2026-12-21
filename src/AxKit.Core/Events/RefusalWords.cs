namespace AxKit.Core.Events;

/// <summary>
/// The bundle's switch Say why a command is refused (<see cref="BundleSettings.SayWhyRefused"/>, docs/axKit/SPEC.md
/// AX-7.3c) as one window last read it: each window keeps one (<c>AxKit.Forms/AxKitForm</c>), and the door
/// (<c>AxKit.Forms/EventDoor</c>) asks the window's before it speaks the words of a refusal, so that no window's own
/// code asks the setting. Read again as the window is made and activated (<see cref="FollowSettings"/>, which reads the
/// file only when it changed), so that a switch turned in another window holds here from the next activation, as Keep a
/// log of events does. On until read otherwise: without the file, and with a file that does not read, the words are
/// said. Tested in <c>tests/AxKit.Tests/RefusalWordsTests</c>.
/// </summary>
public sealed class RefusalWords
{
    private readonly object _gate = new();
    private volatile bool _on = true;

    /// <summary>The time the bundle's file was last written when it was last read here; null before the first read.</summary>
    private DateTime? _stamp;

    /// <summary>Whether a refusal's words are spoken after its sound.</summary>
    public bool On
    {
        get => _on;
        set => _on = value;
    }

    /// <summary>Whether the words of an event of <paramref name="kind"/> are not spoken: a refusal's while the switch is off, nothing else.</summary>
    public bool Drops(EventKind kind) => kind == EventKind.Refused && !_on;

    /// <summary>
    /// Reads the switch from the bundle's settings at <paramref name="path"/> when the file changed since it was last read
    /// here. Read once, never waiting: this runs on the window's thread at each activation, so a file another program
    /// holds this moment is not waited for (the settings files' own read retries for a while); the switch stays as it
    /// was then, and the next activation reads it. The text is read by the settings' own reading
    /// (<see cref="SettingsFile.Parse{T}"/>, the one <see cref="BundleSettings.Read()"/> uses for the menu's check mark),
    /// so that the mark and what is heard never disagree: a value that does not read, and a file that is no JSON, give
    /// the default, on.
    /// </summary>
    public void FollowSettings(string path)
    {
        lock (_gate)
        {
            try
            {
                var stamp = File.Exists(path) ? File.GetLastWriteTimeUtc(path) : DateTime.MinValue;
                if (stamp == _stamp)
                {
                    return;
                }

                _on = stamp == DateTime.MinValue || SettingsFile.Parse<BundleSettings>(File.ReadAllText(path)).SayWhyRefused;
                _stamp = stamp;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // The file could not be read this time: the switch stays as it was, and the next activation reads it.
            }
        }
    }
}
