using System.Text.Json;
using AxKit.Core;

namespace AxClipboard.Core;

/// <summary>
/// Everything axClipboard remembers between runs (SPEC.md CP-6.1), in <c>%APPDATA%\AxKit\axClipboard.json</c> through the
/// bundle's <see cref="SettingsFile"/>: the font and the update check from <see cref="WindowSettings"/>, the hotkey,
/// Start with Windows and Say the first match while typing from <see cref="HotkeySettings"/>. Never the history, which
/// lives in memory only (CP-D2; the maintainer's decision of 2026-12-03, CP-D5): a file that still holds the kept history
/// of an earlier version loses it at the first start (<see cref="Load"/>).
/// </summary>
public sealed class ClipSettings : HotkeySettings
{
    /// <summary>Ctrl+Shift+Comma (CP-D1, bundle AX-8.11; the maintainer's move of 2026-11-24; Ctrl+Shift+Apostrophe, kept then for axWorkflow's launcher, is axHelp's screenshot since 2026-12-20).</summary>
    protected override Hotkey DefaultHotkey => new(Hotkey.Control | Hotkey.Shift, 0xBC);

    /// <summary>Windows+Alt+V, Ctrl+Shift+Semicolon and Ctrl+Shift+Apostrophe, defaults of earlier versions (CP-D1): a file that holds one is taken over to the new default.</summary>
    protected override IReadOnlyList<Hotkey> RetiredDefaults => [new(Hotkey.Windows | Hotkey.Alt, 'V'), new(Hotkey.Control | Hotkey.Shift, 0xBA), new(Hotkey.Control | Hotkey.Shift, 0xDE)];

    public static string DefaultPath => AppPaths.SettingsFile(Dispatch.Of(Dispatch.AxClipboard).Name);

    /// <summary>What the window says once, at its first showing, after <see cref="Load"/> removed a kept history (CP-3.4).</summary>
    public const string KeptHistoryRemovedText = "The kept clipboard history was removed: axClipboard now keeps its history only while it runs.";

    /// <summary>
    /// The members of the file through which an earlier version kept the history between runs: up to 5.10.0 Keep
    /// history between runs and the history encrypted for the account, and the plain <c>history</c> a development build
    /// of 2026-10-23 wrote (no release did). <see cref="Load"/> alone takes them out of the file (CP-3.4).
    /// </summary>
    public static readonly IReadOnlyList<string> RetiredMembers = ["keepHistory", "protectedHistory", "history"];

    /// <summary>The member that held the kept history itself (5.10.0): what the sentence of <see cref="KeptHistoryRemovedText"/> is about.</summary>
    private const string HistoryMember = "protectedHistory";

    /// <summary>
    /// This load removed a kept history (CP-3.4): the file's <c>protectedHistory</c> held one, or the copy beside the
    /// file named it, and after the load neither the file nor the copy holds one. Said once, as the window's start
    /// note (<see cref="KeptHistoryRemovedText"/>).
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool KeptHistoryRemoved { get; private set; }

    /// <summary>
    /// The file read and put in order, and the one remover of a kept history (CP-3.4). A file that still holds a
    /// retired member (an update from 5.10.0 or a development build) loses them through one
    /// <see cref="SettingsFile.Change{T}"/>; then, at every load that read the file, the copy beside it (<c>.bad</c>)
    /// is deleted when it names a retired member. A load that could not read the file writes and deletes nothing
    /// (bundle AX-5.3); a removal not written deletes nothing either, and a removal or a delete that failed is logged
    /// and comes again at the next start, since what it was about is still there to be found.
    /// </summary>
    public static ClipSettings Load(string path, out string? error)
    {
        var settings = SettingsFile.Load<ClipSettings>(path, out error);
        var held = HeldHistory(settings);
        var retired = settings.Sanitize();
        if (SettingsFile.NotRead(error))
        {
            return settings;
        }

        if (retired)
        {
            if (!SettingsFile.Change<ClipSettings>(path, changed => changed.Sanitize())) // Data written, app-settings: axClipboard's settings file, read and mended.
            {
                Log.Error("The kept clipboard history could not be removed from the settings file; the next start tries again");
                return settings;
            }

            Log.Info("The members of Keep history between runs were removed from the settings file");
        }

        var copy = RemoveCopyBeside(path);
        if (error is not null)
        {
            // The load's copy of a file read in part (AX-5.3), which held the history: SettingsFile.ReadObject's sentence
            // about it, written there in these words, would name a copy that is gone.
            foreach (var gone in copy.Deleted)
            {
                error = error.Replace($" A copy is kept as {gone}.", string.Empty, StringComparison.Ordinal);
            }
        }

        settings.KeptHistoryRemoved = (held || copy.NamedHistory) && !copy.HistoryLeft;
        return settings;
    }

    /// <summary>
    /// A change of a setting: the file read fresh, its values put in order and the change made. The retired members
    /// ride along as any member this version does not know: <see cref="Load"/> is the one remover, so a removal it
    /// could not write comes again at the next start, with its sentence.
    /// </summary>
    public override bool Change(string path, Action<WindowSettings> change) => SettingsFile.Change<ClipSettings>(path, change, sanitize: settings => settings.SanitizeHotkey()); // Data written, app-settings: axClipboard's settings file, no clipboard text.

    /// <summary>Whether the file held a kept history: its <c>protectedHistory</c> member a text with something in it.</summary>
    private static bool HeldHistory(ClipSettings settings) =>
        settings.OtherMembers?.FirstOrDefault(member => string.Equals(member.Key, HistoryMember, StringComparison.OrdinalIgnoreCase)) is { Value: { ValueKind: JsonValueKind.String } value }
        && !string.IsNullOrEmpty(value.GetString());

    /// <summary>The values put in order and the retired members taken out, on Load's read and its removal's fresh read; whether a retired member was there.</summary>
    private bool Sanitize()
    {
        SanitizeHotkey();
        var retired = RetiredMembers.Any(name => OtherMembers?.Keys.Any(key => string.Equals(key, name, StringComparison.OrdinalIgnoreCase)) == true);
        foreach (var name in RetiredMembers)
        {
            Retire(name);
        }

        return retired;
    }

    /// <summary>
    /// What became of the copies beside the file: whether one named the kept history (<c>protectedHistory</c>),
    /// whether one that may hold a kept history is still there (not deleted, or not read), and the copies deleted.
    /// </summary>
    private readonly record struct CopyBeside(bool NamedHistory, bool HistoryLeft, IReadOnlyList<string> Deleted);

    /// <summary>
    /// Every copy of the file beside it (<c>axClipboard.json.bad</c> and each second name <c>axClipboard.json.bad-…</c>,
    /// <see cref="SettingsFile.BadCopies"/>), each judged by what it holds whatever the file held (CP-3.4): deleted
    /// when its text names a retired member in quotes, a plain search, since the copy of a file that did not read may
    /// be no JSON; left otherwise. A copy that cannot be read or deleted is logged and found again at the next start.
    /// </summary>
    private static CopyBeside RemoveCopyBeside(string path)
    {
        IReadOnlyList<string> copies;
        try
        {
            copies = SettingsFile.BadCopies(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Error("The copies beside axClipboard's settings file could not be listed; the next start looks again", ex);
            return new CopyBeside(false, true, []);
        }

        var namedHistory = false;
        var historyLeft = false;
        var deleted = new List<string>();
        foreach (var bad in copies)
        {
            string text;
            try
            {
                text = File.ReadAllText(bad);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Log.Error("The copy beside axClipboard's settings file could not be read; the next start looks at it again", ex);
                historyLeft = true;
                continue;
            }

            if (!RetiredMembers.Any(name => text.Contains($"\"{name}\"", StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            var named = text.Contains($"\"{HistoryMember}\"", StringComparison.OrdinalIgnoreCase);
            namedHistory |= named;
            try
            {
                File.Delete(bad); // Data written, unreadable-settings-copy: the copy of an unreadable file removed.
                Log.Info("The copy beside axClipboard's settings file was deleted, since it held the kept clipboard history or its setting");
                deleted.Add(bad);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Log.Error("The copy beside axClipboard's settings file, which holds the kept clipboard history or its setting, could not be deleted; the next start tries again", ex);
                historyLeft |= named;
            }
        }

        return new CopyBeside(namedHistory, historyLeft, deleted);
    }
}
