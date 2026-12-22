using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// The forms of a first start (docs/axKit/SPEC.md AX-11.15): on a fresh profile nothing is agreed, so every form is
/// asked and none goes on by itself; Add axKit to Claude Code's agreement is asked once for the bundle and counts in
/// every window; an agreement an earlier version kept keeps its meaning, no more and no less. Each case is read from a
/// consent file as the user's computer holds it.
/// </summary>
public sealed class FirstStartFormsTests
{
    /// <summary>An agreement of an earlier version, as the consent file holds it: the app, the program, an old version and date.</summary>
    private static string Item(string app, string target) =>
        $$"""{"app":"{{app}}","target":"{{target}}","version":"5.10.0","when":"2026-11-20T10:00:00"}""";

    private static string FileOf(TempFolder temp, params string[] items) =>
        temp.File("consent.json", $$"""{"items":[{{string.Join(",", items)}}]}""");

    [Fact]
    public void On_a_fresh_profile_nothing_is_agreed_so_every_form_asks()
    {
        using var temp = new TempFolder("axkit-first-start");
        var file = Path.Combine(temp.Path, "consent.json");
        Assert.False(File.Exists(file));

        // AX-11.15's list: each access layer's first connection, AI help, the reports, Add axKit to Claude Code, the folder's trust.
        Assert.False(Consent.Given(file, Consent.ChatCloudApp, ConsentTarget.ClaudeCode.Program));
        Assert.False(Consent.Given(file, "axTerminal", "Windows PowerShell"));
        Assert.False(Consent.Given(file, "axPass", ConsentTarget.KeePassXC.Program));
        Assert.False(Consent.Given(file, "AI help", ConsentTarget.AiHelp.Program));
        Assert.False(Consent.Given(file, Consent.BundleApp, ConsentTarget.GitHubReports.Program));
        Assert.False(Consent.AddToClaudeCodeAgreed(file, "axFile"));
        Assert.False(Consent.AddToClaudeCodeAgreed(file, Consent.ChatCloudApp));
        Assert.False(FolderTrust.IsTrusted(file, Path.Combine(temp.Path, "project")));

        // Asking writes nothing: the file is made only by a yes.
        Assert.False(File.Exists(file));
    }

    [Fact]
    public void Add_axKit_to_Claude_Codes_yes_is_asked_once_for_the_bundle_and_counts_in_every_window()
    {
        using var temp = new TempFolder("axkit-first-start");
        var file = Path.Combine(temp.Path, "consent.json");
        Assert.True(Consent.Record(file, Consent.BundleApp, ConsentTarget.ClaudeCode.Program, "6.1.0", new DateTime(2026, 12, 21)));

        foreach (var app in new[] { "axFile", "axDown", "axTask", Consent.ChatCloudApp })
        {
            Assert.True(Consent.AddToClaudeCodeAgreed(file, app), app);
        }

        // Taken for no more than it said: neither axChatCloud's own connection to Claude Code nor AI help's.
        Assert.False(Consent.Given(file, Consent.ChatCloudApp, ConsentTarget.ClaudeCode.Program));
        Assert.False(Consent.Given(file, "AI help", ConsentTarget.AiHelp.Program));
        Assert.False(Consent.Given(file, Consent.BundleApp, ConsentTarget.GitHubReports.Program));
    }

    [Fact]
    public void An_earlier_yes_kept_under_one_windows_app_counts_in_that_window_alone()
    {
        using var temp = new TempFolder("axkit-first-start");
        var file = FileOf(temp, Item("axFile", "Claude Code"));

        Assert.True(Consent.AddToClaudeCodeAgreed(file, "axFile"));
        Assert.False(Consent.AddToClaudeCodeAgreed(file, "axDown"));
        Assert.False(Consent.AddToClaudeCodeAgreed(file, Consent.ChatCloudApp));
        Assert.False(Consent.Given(file, Consent.BundleApp, ConsentTarget.ClaudeCode.Program));
    }

    [Fact]
    public void AxChatClouds_earlier_yes_still_counts_in_its_own_window_and_nowhere_else()
    {
        using var temp = new TempFolder("axkit-first-start");
        var file = FileOf(temp, Item(Consent.ChatCloudApp, "Claude Code"));

        // Its own connection, as it always did, and Add axKit to Claude Code in its window, as before (AX-11.5).
        Assert.True(Consent.Given(file, Consent.ChatCloudApp, ConsentTarget.ClaudeCode.Program));
        Assert.True(Consent.AddToClaudeCodeAgreed(file, Dispatch.Of(Dispatch.AxChatCloud).ConsentApp));
        Assert.False(Consent.AddToClaudeCodeAgreed(file, "axFile"));
        Assert.False(Consent.Given(file, "AI help", ConsentTarget.AiHelp.Program));
    }

    /// <summary>Only Add axKit to Claude Code has words of its own: every other target's reminder opens and checks with the access layer's words, as they stood.</summary>
    [Fact]
    public void Every_other_targets_reminder_keeps_the_access_layers_words()
    {
        var targets = typeof(ConsentTarget).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
            .Where(field => field.FieldType == typeof(ConsentTarget))
            .Select(field => (field.Name, Target: (ConsentTarget)field.GetValue(null)!))
            .ToList();
        Assert.Contains(targets, each => each.Name == nameof(ConsentTarget.AddToClaudeCode));
        targets.Add(("Shell", ConsentTarget.Shell("Windows PowerShell")));
        targets.Add(("CommandLineShell", ConsentTarget.CommandLineShell("My shell", @"C:\Tools\myshell.exe -l")));
        foreach (var (name, target) in targets.Where(each => each.Name != nameof(ConsentTarget.AddToClaudeCode)))
        {
            Assert.True(target.Opening is null && target.Box is null, name + " has words of its own");
            Assert.Equal(ConsentTarget.AccessLayerOpening("axTerminal", target.Name), target.OpeningFor("axTerminal"));
            Assert.Equal(ConsentTarget.AccessLayerBox("axTerminal", target.Name), target.BoxFor("axTerminal"));
        }
    }

    /// <summary>Add axKit to Claude Code's reminder (AX-11.15) says what it is: Claude Code another maker's program, one command of its own run, axKit Tools added to its servers for the account.</summary>
    [Fact]
    public void Add_axKit_to_Claude_Codes_reminder_has_its_own_two_sentences()
    {
        var add = ConsentTarget.AddToClaudeCode;
        Assert.Equal(ConsentTarget.ClaudeCode.Program, add.Program);
        Assert.Equal(add.Opening, add.OpeningFor(Consent.BundleApp));
        Assert.Equal(add.Box, add.BoxFor(Consent.BundleApp));
        Assert.Contains("another maker's program, not part of axKit", add.Opening, StringComparison.Ordinal);
        Assert.Contains("one command of Claude Code's own", add.Opening, StringComparison.Ordinal);
        Assert.Contains("axKit adds axKit Tools to Claude Code's list of servers for my account", add.Box, StringComparison.Ordinal);
        Assert.DoesNotContain("access layer", add.Opening + add.Box, StringComparison.Ordinal);
    }

    [Fact]
    public void A_shells_yes_is_for_that_shell_alone_and_the_reports_yes_for_the_reports_alone()
    {
        using var temp = new TempFolder("axkit-first-start");
        var file = FileOf(temp, Item("axTerminal", "Windows PowerShell"), Item(Consent.BundleApp, ConsentTarget.GitHubReports.Program));

        Assert.True(Consent.Given(file, "axTerminal", "Windows PowerShell"));
        Assert.False(Consent.Given(file, "axTerminal", "Command Prompt"));
        Assert.True(Consent.Given(file, Consent.BundleApp, ConsentTarget.GitHubReports.Program));
        Assert.False(Consent.AddToClaudeCodeAgreed(file, "axTerminal"));
    }
}
