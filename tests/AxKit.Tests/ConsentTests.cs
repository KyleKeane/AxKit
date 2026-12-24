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
    /// AX-11.5a: a yes with a mark (an action's text, the files' hash, any words of the app's) counts only with that mark; agreeing again
    /// replaces it whatever its mark; an agreement without one is not one with a mark; the mark is not written for an
    /// agreement without it; and a withdrawal answers whether the file took it.
    /// </summary>
    [Fact]
    public void An_agreement_with_a_mark_counts_for_that_mark_alone()
    {
        using var temp = new AxKit.TestShared.TempFolder("axkit-consent");
        var file = Path.Combine(temp.Path, "consent.json");
        Assert.True(Consent.Record(file, Consent.ChatCloudApp, "Claude Code in the folder C:\\repo", "6.0.0", new DateTime(2026, 12, 2), "NTFS 1 2"));
        Assert.True(Consent.Given(file, Consent.ChatCloudApp, "Claude Code in the folder C:\\repo", "NTFS 1 2"));
        Assert.False(Consent.Given(file, Consent.ChatCloudApp, "Claude Code in the folder C:\\repo", "ntfs 1 2"));
        Assert.False(Consent.Given(file, Consent.ChatCloudApp, "Claude Code in the folder C:\\repo"));

        Assert.True(Consent.Record(file, Consent.ChatCloudApp, "Claude Code in the folder C:\\repo", "6.0.0", new DateTime(2026, 12, 2), "NTFS 1 3"));
        Assert.Equal("NTFS 1 3", Assert.Single(Consent.Read(file)).Mark);
        Assert.True(Consent.Record(file, Consent.ChatCloudApp, "Claude Code", "6.0.0", new DateTime(2026, 12, 2)));
        Assert.False(Consent.Given(file, Consent.ChatCloudApp, "Claude Code", "NTFS 1 3"));
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(file), "\"mark\""));

        Assert.True(Consent.Withdraw(file, Consent.ChatCloudApp, "Claude Code in the folder C:\\repo"));
        Assert.False(Consent.Given(file, Consent.ChatCloudApp, "Claude Code in the folder C:\\repo", "NTFS 1 3"));
        File.SetAttributes(file, FileAttributes.ReadOnly);
        try
        {
            Assert.False(Consent.Withdraw(file, Consent.ChatCloudApp, "Claude Code"));
            Assert.True(Consent.Given(file, Consent.ChatCloudApp, "Claude Code"));
        }
        finally
        {
            File.SetAttributes(file, FileAttributes.Normal);
        }
    }

    /// <summary>
    /// AX-11.5, AT-1.6b: a command line of the user's own is agreed to as that line, character for character: another
    /// letter case in an argument or an added space asks again; an agreement kept for it without the line's mark (as
    /// before the mark) asks once and is then kept with it; it is taken back whatever its mark; a built-in shell's
    /// agreement has no mark.
    /// </summary>
    [Fact]
    public void A_command_line_of_the_users_own_is_agreed_to_as_that_exact_line()
    {
        using var temp = new AxKit.TestShared.TempFolder("axkit-consent");
        var file = Path.Combine(temp.Path, "consent.json");
        var agreed = ConsentTarget.CommandLineShell("Dev cmd", "cmd.exe /k title Work");
        Assert.True(Consent.Record(file, "axTerminal", agreed.Program, "6.1.0", new DateTime(2026, 12, 22), agreed.Mark));

        bool GivenFor(string line)
        {
            var target = ConsentTarget.CommandLineShell("Dev cmd", line);
            return Consent.Given(file, "axTerminal", target.Program, target.Mark);
        }

        Assert.True(GivenFor("cmd.exe /k title Work"));
        Assert.False(GivenFor("cmd.exe /k title WORK"));
        Assert.False(GivenFor("CMD.EXE /k title Work"));
        Assert.False(GivenFor("cmd.exe /k  title Work"));
        Assert.False(GivenFor("cmd.exe /k title Work2"));

        // An agreement kept before the mark: asked once, then kept with the mark, one record.
        Assert.True(Consent.Record(file, "axTerminal", agreed.Program, "6.0.0", new DateTime(2026, 12, 20)));
        Assert.False(GivenFor("cmd.exe /k title Work"));
        Assert.True(Consent.Record(file, "axTerminal", agreed.Program, "6.1.0", new DateTime(2026, 12, 23), agreed.Mark));
        Assert.Equal(agreed.Mark, Assert.Single(Consent.Read(file)).Mark);
        Assert.True(GivenFor("cmd.exe /k title Work"));

        // Taken back whatever its mark, so that the next start asks.
        Assert.True(Consent.Withdraw(file, "axTerminal", agreed.Program));
        Assert.False(GivenFor("cmd.exe /k title Work"));
        Assert.Empty(Consent.Read(file));

        // The built-in shells' agreements are as before: no mark.
        Assert.Null(ConsentTarget.Shell("Windows PowerShell").Mark);
        Assert.Null(ConsentTarget.ClaudeCode.Mark);
    }

    /// <summary>
    /// The file's own bound: the newest <see cref="Consent.MaxItems"/> agreements with a mark, the oldest going first;
    /// an agreement without a mark (a first connection, an update's terms, the reports, a folder for Claude Code) is
    /// never pushed out, older than all of them though it is.
    /// </summary>
    [Fact]
    public void The_file_keeps_its_newest_marked_agreements_to_a_bound_and_every_unmarked_one()
    {
        using var temp = new AxKit.TestShared.TempFolder("axkit-consent");
        var file = temp.File("consent.json", "{}");
        string[] unmarked = ["Claude Code", "axKit 6.0.0", "GitHub, encrypted reports", "Claude Code in the folder C:\\work"];
        AxKit.TestShared.SettingsText.Change(file, whole =>
        {
            var items = new System.Text.Json.Nodes.JsonArray();
            foreach (var target in unmarked)
            {
                items.Add(new System.Text.Json.Nodes.JsonObject { ["app"] = Consent.ChatCloudApp, ["target"] = target, ["version"] = "1", ["when"] = "2026-12-01T00:00:00" });
            }

            for (var i = 0; i < Consent.MaxItems; i++)
            {
                items.Add(new System.Text.Json.Nodes.JsonObject { ["app"] = "axTask", ["target"] = "an action of a list, " + i, ["version"] = "1", ["when"] = "2026-12-02T00:00:00", ["mark"] = "M" + i });
            }

            whole["items"] = items;
        });
        Assert.True(Consent.Given(file, "axTask", "an action of a list, 0", "M0"));
        Assert.True(Consent.Record(file, "axTask", "the newest", "1", new DateTime(2026, 12, 2), "N"));
        Assert.Equal(Consent.MaxItems + unmarked.Length, Consent.Read(file).Count);
        Assert.False(Consent.Given(file, "axTask", "an action of a list, 0", "M0"));
        Assert.True(Consent.Given(file, "axTask", "an action of a list, 1", "M1"));
        Assert.True(Consent.Given(file, "axTask", "the newest", "N"));
        Assert.All(unmarked, target => Assert.True(Consent.Given(file, Consent.ChatCloudApp, target)));

        // One more without a mark pushes nothing out.
        Assert.True(Consent.Record(file, "axPass", "KeePassXC", "1", new DateTime(2026, 12, 2)));
        Assert.Equal(Consent.MaxItems + unmarked.Length + 1, Consent.Read(file).Count);
        Assert.True(Consent.Given(file, "axTask", "an action of a list, 1", "M1"));
    }

    /// <summary>
    /// One agreement that does not read (a date made a word) costs itself alone; the others count, and the next yes
    /// keeps them in the file.
    /// </summary>
    [Fact]
    public void An_agreement_that_does_not_read_costs_itself_alone()
    {
        using var temp = new AxKit.TestShared.TempFolder("axkit-consent");
        var file = temp.File("consent.json", "{}");
        AxKit.TestShared.SettingsText.Change(file, whole =>
        {
            var items = new System.Text.Json.Nodes.JsonArray();
            for (var i = 0; i < 50; i++)
            {
                items.Add(new System.Text.Json.Nodes.JsonObject { ["app"] = Consent.ChatCloudApp, ["target"] = "Claude Code in the folder C:\\w" + i, ["version"] = "1", ["when"] = i == 7 ? "a word" : "2026-12-02T00:00:00" });
            }

            items.Add(null);
            items.Add(new System.Text.Json.Nodes.JsonObject { ["version"] = "1" });
            whole["items"] = items;
        });
        Assert.Equal(49, Consent.Read(file).Count);
        Assert.False(Consent.Given(file, Consent.ChatCloudApp, "Claude Code in the folder C:\\w7"));
        Assert.True(Consent.Given(file, Consent.ChatCloudApp, "Claude Code in the folder C:\\w8"));

        Assert.True(Consent.Record(file, "axPass", "KeePassXC", "1", new DateTime(2026, 12, 2)));
        Assert.Equal(50, Consent.Read(file).Count);
        Assert.True(Consent.Given(file, Consent.ChatCloudApp, "Claude Code in the folder C:\\w49"));
        Assert.True(Consent.Given(file, "axPass", "KeePassXC"));
    }

    [Fact]
    public void An_agreement_is_not_said_recorded_when_the_file_was_passed_over()
    {
        // The write answers what the save said; otherwise "Consent recorded" would be logged of a file another program
        // held at the load just before, which the save passes over.
        var file = TempFile();
        Assert.True(Consent.Record(file, "axPass", "KeePassXC", "4.0.0", new DateTime(2026, 10, 31)));
        var before = File.ReadAllBytes(file);
        using (new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            Assert.False(Consent.Record(file, "axTerminal", "PowerShell", "4.0.0", new DateTime(2026, 11, 2)));
        }

        Assert.Equal(before, File.ReadAllBytes(file));
        Assert.True(Consent.Record(file, "axTerminal", "PowerShell", "4.0.0", new DateTime(2026, 11, 2)));
        Assert.True(Consent.Given(file, "axTerminal", "PowerShell"));
        Assert.True(Consent.Given(file, "axPass", "KeePassXC"));
        Directory.Delete(Path.GetDirectoryName(file)!, recursive: true);
    }

    [Fact]
    public void A_damaged_file_means_nothing_was_agreed()
    {
        var file = TempFile();
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, "{ not json");
        Assert.False(Consent.Given(file, Consent.ChatCloudApp, "Claude Code"));
        Assert.Empty(Consent.Read(file));
        Directory.Delete(Path.GetDirectoryName(file)!, recursive: true);
    }

    /// <summary>AX-5.3: an agreement that names a member twice is no agreement, whichever value would have read: nothing is agreed, not the first value and not the last.</summary>
    [Fact]
    public void A_file_whose_agreement_names_a_member_twice_means_nothing_was_agreed()
    {
        using var temp = new AxKit.TestShared.TempFolder("axkit-consent");
        var file = temp.File("consent.json", """{"items":[{"app":"axTerminal","app":"axPass","target":"PowerShell","version":"1","when":"2026-11-16T00:00:00"}]}""");
        Assert.False(Consent.Given(file, "axTerminal", "PowerShell"));
        Assert.False(Consent.Given(file, "axPass", "PowerShell"));
        Assert.Empty(Consent.Read(file));
    }

    /// <summary>AX-11.5: a program installed from Install it now has its own target, so that agreeing there counts for the first connection; each says whose terms and where.</summary>
    [Fact]
    public void Every_program_install_has_its_consent_target()
    {
        foreach (var program in new[] { ProgramInstall.Git, ProgramInstall.KeePassXC, ProgramInstall.PowerShell7, ProgramInstall.ClaudeCode, ProgramInstall.LlamaCpp })
        {
            var target = ConsentTarget.For(program.Name);
            Assert.Equal(program.Name, target.Program);
            Assert.StartsWith("https://", target.TermsUrl);
            Assert.NotEmpty(target.Work);
        }

        Assert.Same(ConsentTarget.ClaudeCode, ConsentTarget.For("Claude Code"));
        // A program with no target is a mistake, never Windows' terms by default.
        Assert.Throws<ArgumentException>(() => ConsentTarget.For("Nothing"));
        Assert.Empty(ConsentTarget.Shell("Custom shell").TermsUrl);
    }

    [Fact]
    public void A_line_says_the_words_given_for_its_mark_in_place_of_its_target_and_the_licence_asks_by_mark()
    {
        var record = new ConsentRecord("axTask", "an action of a list, 1a2b3c4d", "6.0.0", new DateTime(2026, 12, 22)) { Mark = "m1" };
        Assert.Equal("axTask, an action of a list, 1a2b3c4d, 22 December 2026, axKit 6.0.0", Consent.Line(record));
        Assert.Equal("axTask, the action Answer of the list Home, 22 December 2026, axKit 6.0.0", Consent.Line(record, "the action Answer of the list Home"));

        var other = record with { Target = "an action of a list, 99999999", Mark = "m2" };
        var text = BundleAbout.LicenceWithAgreements([record, other], mark => mark == "m1" ? "the action Answer of the list Home" : null);
        Assert.Contains("- axTask, the action Answer of the list Home, 22 December 2026", text, StringComparison.Ordinal);
        Assert.Contains("- axTask, an action of a list, 99999999, 22 December 2026", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Each_agreement_reads_as_one_line()
    {
        Assert.Equal(
            "axDown, Claude Code, 29 October 2026, axKit 4.0.0",
            Consent.Line(new ConsentRecord("axDown", "Claude Code", "4.0.0", new DateTime(2026, 10, 29))));
        Assert.Equal(
            "AI help, the files of Claude's working folder, 29 October 2026, axKit 4.0.0",
            Consent.Line(new ConsentRecord("AI help", "the files of Claude's working folder", "4.0.0", new DateTime(2026, 10, 29))));
        Assert.Equal(
            "Update to axKit 4.0.0, 29 October 2026",
            Consent.Line(new ConsentRecord(Consent.UpdateApp, "axKit 4.0.0", "3.7.6", new DateTime(2026, 10, 29))));
    }

    /// <summary>
    /// The rename of axClaude to axChatCloud (AX-11.5): Help, About, Licence says an agreement kept under the old name,
    /// "axClaude", under the app's present name, while the key in the file keeps its bytes. Only the app whose
    /// agreements are kept under that key is said so; an App no app keeps is said as stored.
    /// </summary>
    [Fact]
    public void An_agreement_kept_under_the_former_name_is_said_under_the_present_one()
    {
        var chatCloud = Dispatch.Of(Dispatch.AxChatCloud);
        Assert.Equal("axClaude", Consent.ChatCloudApp);
        Assert.Equal(Consent.ChatCloudApp, chatCloud.ConsentApp);
        Assert.Equal(
            $"{chatCloud.Name}, Claude Code in the folder C:\\work, 2 December 2026, axKit 6.0.0",
            Consent.Line(new ConsentRecord(Consent.ChatCloudApp, "Claude Code in the folder C:\\work", "6.0.0", new DateTime(2026, 12, 2))));
        Assert.StartsWith("axChatCloud, Claude Code, ", Consent.Line(new ConsentRecord("axClaude", "Claude Code", "4.0.0", new DateTime(2026, 10, 29))), StringComparison.Ordinal);
        Assert.StartsWith("Someone else, ", Consent.Line(new ConsentRecord("Someone else", "Claude Code", "4.0.0", new DateTime(2026, 10, 29))), StringComparison.Ordinal);
    }

    [Fact]
    public void Members_this_version_does_not_know_are_kept_in_the_consent_file_and_in_the_recently_closed_list()
    {
        // AX-5.8: what a newer version wrote beside the list stays through this version's writes.
        using var temp = new AxKit.TestShared.TempFolder("axkit-consent");
        var consent = Path.Combine(temp.Path, "consent.json");
        Consent.Record(consent, "axTerminal", "PowerShell", "1", new DateTime(2026, 11, 16));
        AxKit.TestShared.SettingsText.Change(consent, whole => whole["aNewerMember"] = "kept");
        Consent.Record(consent, "axPass", "KeePassXC", "1", new DateTime(2026, 11, 16));
        Assert.Contains("\"aNewerMember\": \"kept\"", File.ReadAllText(consent));
        Assert.True(Consent.Given(consent, "axTerminal", "PowerShell"));
        Assert.True(Consent.Given(consent, "axPass", "KeePassXC"));

        // Bundle AX-5.6: the file is plain data. An agreement written into it counts, a seal an earlier version
        // wrote is passed over, and one taken out is asked again.
        AxKit.TestShared.SettingsText.Change(consent, whole =>
        {
            whole["seal"] = "c2VhbCBvZiBhbiBlYXJsaWVyIHZlcnNpb24=";
            whole["items"]!.AsArray().RemoveAt(0);
            whole["items"]!.AsArray().Add(new System.Text.Json.Nodes.JsonObject { ["app"] = "axTerminal", ["target"] = "cmd", ["version"] = "1", ["when"] = "2026-11-16T00:00:00" });
        });
        Assert.False(Consent.Given(consent, "axTerminal", "PowerShell"));
        Assert.True(Consent.Given(consent, "axPass", "KeePassXC"));
        Assert.True(Consent.Given(consent, "axTerminal", "cmd"));

        var closed = Path.Combine(temp.Path, "recently-closed.json");
        RecentlyClosed.Remember(closed, "axDown", @"C:\work\a.md");
        AxKit.TestShared.SettingsText.Change(closed, whole => whole["aNewerMember"] = 7);
        RecentlyClosed.Remember(closed, "axChatCloud", @"C:\work");
        Assert.Contains("\"aNewerMember\": 7", File.ReadAllText(closed));
        Assert.Equal(["axChatCloud", "axDown"], RecentlyClosed.Read(closed).Select(item => item.App));
    }
}
