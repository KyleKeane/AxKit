using AxChatCloud.Core;
using AxKit.Core;

namespace AxChatCloud.Tests;

/// <summary>
/// axChatCloud's settings and the trust of a folder for Claude Code over its stream (docs/axChatCloud/stream-mode.md SM-7.1):
/// the trust is an agreement in the bundle's consent file (<see cref="FolderTrust"/>, tested in AxKit.Tests), and an
/// older settings file's list trusts nothing.
/// </summary>
public sealed class TrustedFoldersOfOldSettingsTests
{
    /// <summary>
    /// An axChatCloud.json with an older list of trusted folders: the list trusts nothing, its other values are read as
    /// they stand (bundle AX-5.6), and the next change does not write the list back.
    /// </summary>
    [Fact]
    public void An_old_settings_files_trusted_folders_trust_nothing_and_are_never_written_again()
    {
        using var temp = new TempFolder("axchatcloud-trust");
        var consent = Path.Combine(temp.Path, "consent.json");
        var path = temp.File("axChatCloud.json", """{"trustedFolders": ["C:\\work", "C:\\elsewhere"], "claudePath": "C:\\tools\\claude.exe", "seal": "c2VhbCBvZiBhbiBlYXJsaWVyIHZlcnNpb24=", "speakToolCalls": true}""");
        var loaded = AppSettings.Load(path, out var error);
        Assert.Null(error);
        Assert.Equal(@"C:\tools\claude.exe", loaded.ClaudePath);
        Assert.True(loaded.SpeakToolCalls);
        Assert.False(FolderTrust.IsTrusted(consent, @"C:\work"));

        Assert.True(loaded.Change(path, settings => ((AppSettings)settings).SpeakToolCalls = false));
        var text = File.ReadAllText(path);
        Assert.DoesNotContain("trustedFolders", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("\"seal\"", text, StringComparison.Ordinal);
        Assert.Contains("claude.exe", text, StringComparison.Ordinal);
        Assert.False(File.Exists(consent));
    }
}
