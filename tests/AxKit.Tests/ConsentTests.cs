using AxKit.Core;

namespace AxKit.Tests;

/// <summary>What the user agreed to (docs/axKit/SPEC.md AX-11.5, AX-11.8): recorded once per app and program, withdrawn, and asked again when the file is missing or damaged.</summary>
public sealed class ConsentTests
{
    private static string TempFile() => Path.Combine(Path.GetTempPath(), "axkit-tests", Guid.NewGuid().ToString("N"), "consent.json");

    [Fact]
    public void An_agreement_is_kept_per_app_and_program_and_can_be_withdrawn()
    {
        var file = TempFile();
        Assert.False(Consent.Given(file, "axTerminal", "PowerShell"));

        Consent.Record(file, "axTerminal", "PowerShell", "4.0.0", new DateTime(2026, 10, 29));
        Assert.True(Consent.Given(file, "axTerminal", "PowerShell"));
        Assert.True(Consent.Given(file, "AXTERMINAL", "powershell"));
        Assert.False(Consent.Given(file, "axTerminal", "Command Prompt"));

        // Agreeing again replaces the first record rather than adding a second.
        Consent.Record(file, "axTerminal", "PowerShell", "4.0.1", new DateTime(2026, 11, 2));
        var only = Assert.Single(Consent.Read(file));
        Assert.Equal("4.0.1", only.Version);

        Consent.Withdraw(file, "axTerminal", "PowerShell");
        Assert.False(Consent.Given(file, "axTerminal", "PowerShell"));
        Directory.Delete(Path.GetDirectoryName(file)!, recursive: true);
    }

    /// <summary>
    /// AX-11.5a (2026-12-02): a yes with a mark (a repository's identity, a file's hash) counts only with that mark;
    /// agreeing again replaces it whatever its mark; an agreement without one is not one with a mark; the mark is not
    /// written for an agreement without it; and a withdrawal answers whether the file took it.
    /// </summary>
    [Fact]
    public void An_agreement_with_a_mark_counts_for_that_mark_alone()
    {
        using var temp = new AxKit.TestShared.TempFolder("axkit-consent");
        var file = Path.Combine(temp.Path, "consent.json");
        Assert.True(Consent.Record(file, "axGIT", "Git in the repository C:\\repo", "6.0.0", new DateTime(2026, 12, 2), "NTFS 1 2"));
        Assert.True(Consent.Given(file, "axGIT", "Git in the repository C:\\repo", "NTFS 1 2"));
        Assert.False(Consent.Given(file, "axGIT", "Git in the repository C:\\repo", "ntfs 1 2"));
        Assert.False(Consent.Given(file, "axGIT", "Git in the repository C:\\repo"));

        Assert.True(Consent.Record(file, "axGIT", "Git in the repository C:\\repo", "6.0.0", new DateTime(2026, 12, 2), "NTFS 1 3"));
        Assert.Equal("NTFS 1 3", Assert.Single(Consent.Read(file)).Mark);
        Assert.True(Consent.Record(file, "axGIT", "Git", "6.0.0", new DateTime(2026, 12, 2)));
        Assert.False(Consent.Given(file, "axGIT", "Git", "NTFS 1 3"));
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(file), "\"mark\""));

        Assert.True(Consent.Withdraw(file, "axGIT", "Git in the repository C:\\repo"));
        Assert.False(Consent.Given(file, "axGIT", "Git in the repository C:\\repo", "NTFS 1 3"));
        File.SetAttributes(file, FileAttributes.ReadOnly);
        try
        {
            Assert.False(Consent.Withdraw(file, "axGIT", "Git"));
            Assert.True(Consent.Given(file, "axGIT", "Git"));
        }
        finally
        {
            File.SetAttributes(file, FileAttributes.Normal);
        }
    }

    /// <summary>The file's own bound (2026-12-02, in place of axTask's 500): the newest <see cref="Consent.MaxItems"/> agreements, the oldest going first.</summary>
    [Fact]
    public void The_file_keeps_its_newest_agreements_to_a_bound_the_oldest_going_first()
    {
        using var temp = new AxKit.TestShared.TempFolder("axkit-consent");
        var file = temp.File("consent.json", "{}");
        AxKit.TestShared.SettingsText.Change(file, whole =>
        {
            var items = new System.Text.Json.Nodes.JsonArray();
            for (var i = 0; i < Consent.MaxItems; i++)
            {
                items.Add(new System.Text.Json.Nodes.JsonObject { ["app"] = "axTask", ["target"] = "an action of a list, " + i, ["version"] = "1", ["when"] = "2026-12-02T00:00:00" });
            }

            whole["items"] = items;
        });
        Assert.True(Consent.Given(file, "axTask", "an action of a list, 0"));
        Assert.True(Consent.Record(file, "axTask", "the newest", "1", new DateTime(2026, 12, 2)));
        Assert.Equal(Consent.MaxItems, Consent.Read(file).Count);
        Assert.False(Consent.Given(file, "axTask", "an action of a list, 0"));
        Assert.True(Consent.Given(file, "axTask", "an action of a list, 1"));
        Assert.True(Consent.Given(file, "axTask", "the newest"));
    }

    [Fact]
    public void An_agreement_is_not_said_recorded_when_the_file_was_passed_over()
    {
        // Review, 2026-11-27: the write answered true whatever the save said, so "Consent recorded" was logged of a
        // file another program held at the load just before, which the save passes over (R-51).
        var file = TempFile();
        Assert.True(Consent.Record(file, "axGIT", "Git", "4.0.0", new DateTime(2026, 10, 31)));
        var before = File.ReadAllBytes(file);
        using (new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            Assert.False(Consent.Record(file, "axTerminal", "PowerShell", "4.0.0", new DateTime(2026, 11, 2)));
        }

        Assert.Equal(before, File.ReadAllBytes(file));
        Assert.True(Consent.Record(file, "axTerminal", "PowerShell", "4.0.0", new DateTime(2026, 11, 2)));
        Assert.True(Consent.Given(file, "axTerminal", "PowerShell"));
        Assert.True(Consent.Given(file, "axGIT", "Git"));
        Directory.Delete(Path.GetDirectoryName(file)!, recursive: true);
    }

    [Fact]
    public void A_damaged_file_means_nothing_was_agreed()
    {
        var file = TempFile();
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, "{ not json");
        Assert.False(Consent.Given(file, "axClaude", "Claude Code"));
        Assert.Empty(Consent.Read(file));
        Directory.Delete(Path.GetDirectoryName(file)!, recursive: true);
    }

    /// <summary>AX-11.5: a program installed from Install it now has its own target, so that agreeing there counts for the first connection; each says whose terms and where.</summary>
    [Fact]
    public void Every_program_install_has_its_consent_target()
    {
        foreach (var program in new[] { ProgramInstall.Git, ProgramInstall.KeePassXC, ProgramInstall.PowerShell7, ProgramInstall.ClaudeCode })
        {
            var target = ConsentTarget.For(program.Name);
            Assert.Equal(program.Name, target.Program);
            Assert.StartsWith("https://", target.TermsUrl);
            Assert.NotEmpty(target.Work);
        }

        Assert.Same(ConsentTarget.ClaudeCode, ConsentTarget.For("Claude Code"));
        // A program with no target is a mistake, never Windows' terms by default (review, 2026-11-02).
        Assert.Throws<ArgumentException>(() => ConsentTarget.For("Nothing"));
        Assert.Equal("github.com", ConsentTarget.Server("github.com").Program);
        Assert.Empty(ConsentTarget.Shell("Custom shell").TermsUrl);
    }

    [Fact]
    public void Each_agreement_reads_as_one_line()
    {
        Assert.Equal(
            "axClaude, Claude Code, 29 October 2026, axKit 4.0.0",
            Consent.Line(new ConsentRecord("axClaude", "Claude Code", "4.0.0", new DateTime(2026, 10, 29))));
        Assert.Equal(
            "Update to axKit 4.0.0, 29 October 2026",
            Consent.Line(new ConsentRecord(Consent.UpdateApp, "axKit 4.0.0", "3.7.6", new DateTime(2026, 10, 29))));
    }

    [Fact]
    public void Members_this_version_does_not_know_are_kept_in_the_consent_file_and_in_the_recently_closed_list()
    {
        // R-67 (AX-5.8): what a newer version wrote beside the list stays through this version's writes.
        using var temp = new AxKit.TestShared.TempFolder("axkit-consent");
        var consent = Path.Combine(temp.Path, "consent.json");
        Consent.Record(consent, "axGIT", "Git", "1", new DateTime(2026, 11, 16));
        AxKit.TestShared.SettingsText.Change(consent, whole => whole["aNewerMember"] = "kept");
        Consent.Record(consent, "axPass", "KeePassXC", "1", new DateTime(2026, 11, 16));
        Assert.Contains("\"aNewerMember\": \"kept\"", File.ReadAllText(consent));
        Assert.True(Consent.Given(consent, "axGIT", "Git"));
        Assert.True(Consent.Given(consent, "axPass", "KeePassXC"));

        // Bundle AX-5.6: the file is plain data. An agreement written into it counts, a seal an earlier version
        // wrote is passed over, and one taken out is asked again.
        AxKit.TestShared.SettingsText.Change(consent, whole =>
        {
            whole["seal"] = "c2VhbCBvZiBhbiBlYXJsaWVyIHZlcnNpb24=";
            whole["items"]!.AsArray().RemoveAt(0);
            whole["items"]!.AsArray().Add(new System.Text.Json.Nodes.JsonObject { ["app"] = "axTerminal", ["target"] = "cmd", ["version"] = "1", ["when"] = "2026-11-16T00:00:00" });
        });
        Assert.False(Consent.Given(consent, "axGIT", "Git"));
        Assert.True(Consent.Given(consent, "axPass", "KeePassXC"));
        Assert.True(Consent.Given(consent, "axTerminal", "cmd"));

        var closed = Path.Combine(temp.Path, "recently-closed.json");
        RecentlyClosed.Remember(closed, "axDown", @"C:\work\a.md");
        AxKit.TestShared.SettingsText.Change(closed, whole => whole["aNewerMember"] = 7);
        RecentlyClosed.Remember(closed, "axClaude", @"C:\work");
        Assert.Contains("\"aNewerMember\": 7", File.ReadAllText(closed));
        Assert.Equal(["axClaude", "axDown"], RecentlyClosed.Read(closed).Select(item => item.App));
    }
}
