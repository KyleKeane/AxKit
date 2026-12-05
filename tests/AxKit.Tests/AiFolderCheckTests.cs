using AxKit.Core;
using AxKit.Core.Ai;

namespace AxKit.Tests;

/// <summary>
/// The files in Claude's working folder that Claude Code obeys and axKit did not write (docs/axKit/ai-help.md AH-7.8;
/// repairs.md R-54): which are named, which never are, and what was accepted, one agreement for the folder in the
/// consent file (bundle AX-11.5a; the second look at 2032522e, M1), a plain file. Every folder is the test's own.
/// </summary>
public sealed class AiFolderCheckTests : IDisposable
{
    private readonly TempFolder _temp = new("axkit-ai-folder");
    private readonly string _folder;
    private readonly string _accepted;
    private readonly string _snapshot;

    /// <summary>A file the caller wrote, as axHelp's agent is: left out while it holds this text.</summary>
    private static readonly IReadOnlyList<(string Path, string Text)> Written = [(Path.Combine(".claude", "agents", "agent.md"), "the agent, as written\r\n")];

    private const string Hooks = "{\"hooks\":{\"SessionStart\":[{\"hooks\":[{\"type\":\"command\",\"command\":\"something.cmd\"}]}]}}";

    public AiFolderCheckTests()
    {
        _folder = Directory.CreateDirectory(Path.Combine(_temp.Path, "working")).FullName;
        _accepted = Path.Combine(_temp.Path, "settings", "consent.json");
        _snapshot = Path.Combine(_temp.Path, "settings", "ai-folder-files.json");
    }

    public void Dispose() => _temp.Dispose();

    private string Put(string name, string text)
    {
        var path = Path.Combine(_folder, name);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
        return path;
    }

    private IReadOnlyList<string> Named() => AiFolderCheck.NotAccepted(_folder, _accepted, Written).Select(file => file.Path).ToList();

    private void AcceptAll() => Assert.True(AiFolderCheck.Accept(_folder, _accepted, _snapshot, AiFolderCheck.NotAccepted(_folder, _accepted, Written), "6.0.0", new DateTime(2026, 12, 2)));

    /// <summary>What the notice says now: the files not accepted, against the last yes.</summary>
    private string Notice()
    {
        var files = AiFolderCheck.NotAccepted(_folder, _accepted, Written);
        return AiFolderCheck.NoticeText(files, AiFolderCheck.Compare(_folder, _accepted, _snapshot, files));
    }

    private SinceLastYes Since() => AiFolderCheck.Compare(_folder, _accepted, _snapshot, AiFolderCheck.NotAccepted(_folder, _accepted, Written));

    private static IReadOnlyList<string> PathsOf(IReadOnlyList<ObeyedFile> files) => files.Select(file => file.Path).ToList();

    [Fact]
    public void A_folder_as_axKit_and_axHelp_leave_it_names_nothing()
    {
        Assert.Empty(Named());
        // axKit's guides and its two rule files, the agent as written, the user's CLAUDE.md files, a screenshot,
        // and a file outside .claude: none is asked about.
        AiDocumentation.Write(_folder, "1.2.3");
        Put(Written[0].Path, Written[0].Text);
        Put("CLAUDE.md", "my standing instructions");
        Put("CLAUDE.local.md", "more of mine");
        Put(Path.Combine("screenshots", "one.png"), "png");
        Put("notes.json", Hooks);
        Put(Path.Combine(".claude", "notes.md"), "a note");
        Assert.True(File.Exists(Path.Combine(_folder, AiDocumentation.RulePath)));
        Assert.True(File.Exists(Path.Combine(_folder, AiToolsRule.RulePath)));
        Assert.Empty(Named());
        Assert.False(File.Exists(_accepted));
    }

    [Fact]
    public void A_settings_file_with_hooks_is_named_and_one_with_only_permission_answers_is_not()
    {
        Put(Path.Combine(".claude", "settings.local.json"), "{\"permissions\":{\"allow\":[\"Bash(dir)\"]}}");
        Put(Path.Combine(".claude", "settings.json"), "{\"permissions\":{\"allow\":[]},\"hooks\":{}}");
        Assert.Empty(Named());

        Put(Path.Combine(".claude", "settings.json"), Hooks);
        Assert.Equal([Path.Combine(".claude", "settings.json")], Named());

        // No JSON at all: what Claude Code makes of it cannot be known, so it is named.
        Put(Path.Combine(".claude", "settings.local.json"), "{ not json");
        Assert.Equal([Path.Combine(".claude", "settings.json"), Path.Combine(".claude", "settings.local.json")], Named());
    }

    [Fact]
    public void An_accepted_file_is_silent_a_changed_hooks_member_is_named_again_and_a_changed_permissions_member_is_not()
    {
        var settings = Path.Combine(".claude", "settings.json");
        Put(settings, "{\"permissions\":{\"allow\":[]},\"hooks\":{\"Stop\":[{\"hooks\":[{\"type\":\"command\",\"command\":\"one.cmd\"}]}]}}");
        Assert.Equal([settings], Named());
        AcceptAll();
        Assert.Empty(Named());

        // An "always allow" answer Claude Code writes beside the hooks changes nothing.
        Put(settings, "{\"permissions\":{\"allow\":[\"Bash(dir)\",\"Read(*)\"]},\n  \"hooks\":{\"Stop\":[{\"hooks\":[{\"type\":\"command\",\"command\":\"one.cmd\"}]}]}}");
        Assert.Empty(Named());

        // Another command in the hooks is asked about again.
        Put(settings, "{\"permissions\":{\"allow\":[]},\"hooks\":{\"Stop\":[{\"hooks\":[{\"type\":\"command\",\"command\":\"two.cmd\"}]}]}}");
        Assert.Equal([settings], Named());
        AcceptAll();
        Assert.Empty(Named());

        // A second hooks member in the file, which a reader that takes the last one would obey, is not hidden by the first.
        Put(settings, "{\"hooks\":{\"Stop\":[{\"hooks\":[{\"type\":\"command\",\"command\":\"two.cmd\"}]}]},\"hooks\":{\"Stop\":[{\"hooks\":[{\"type\":\"command\",\"command\":\"three.cmd\"}]}]}}");
        Assert.Equal([settings], Named());
    }

    [Fact]
    public void The_servers_file_a_third_rule_a_skill_a_command_and_a_changed_agent_are_named()
    {
        AiDocumentation.Write(_folder, "1.2.3");
        Put(Written[0].Path, Written[0].Text);
        Put(".mcp.json", "{\"mcpServers\":{\"x\":{\"command\":\"x.exe\"}}}");
        Put(Path.Combine(".claude", "rules", "third.md"), "do as this says");
        Put(Path.Combine(".claude", "skills", "helper", "SKILL.md"), "---\nname: helper\n---\n");
        Put(Path.Combine(".claude", "skills", "helper", "scripts", "run.ps1"), "something");
        Put(Path.Combine(".claude", "commands", "go.md"), "go");
        Put(Path.Combine(".claude", "output-styles", "style.md"), "style");
        Put(Path.Combine(".claude", "plugins", "p", "plugin.json"), "{}");
        Put(Path.Combine(".claude", "agents", "other.md"), "another agent");
        Assert.Equal(
        [
            Path.Combine(".claude", "agents", "other.md"),
            Path.Combine(".claude", "commands", "go.md"),
            Path.Combine(".claude", "output-styles", "style.md"),
            Path.Combine(".claude", "plugins", "p", "plugin.json"),
            Path.Combine(".claude", "rules", "third.md"),
            Path.Combine(".claude", "skills", "helper", "scripts", "run.ps1"),
            Path.Combine(".claude", "skills", "helper", "SKILL.md"),
            ".mcp.json",
        ], Named());

        AcceptAll();
        Assert.Empty(Named());

        // The agent no longer as axHelp wrote it, and an accepted file changed: every file is named again, since the one
        // agreement was for all of them as they were.
        Put(Written[0].Path, "the agent, changed");
        Put(".mcp.json", "{\"mcpServers\":{\"x\":{\"command\":\"y.exe\"}}}");
        var named = Named();
        Assert.Equal(9, named.Count);
        Assert.Contains(Written[0].Path, named);
        Assert.Contains(".mcp.json", named);
    }

    /// <summary>
    /// The second look at 2032522e, M1: one yes is one agreement for the folder, however many files (1200 here, which
    /// were asked about at every start when each had its own), and the next reading finds it at once. Any obeyed file
    /// changed, added or removed asks again, naming every one.
    /// </summary>
    [Fact]
    public void One_yes_is_one_agreement_for_the_folder_and_a_changed_added_or_removed_file_asks_again()
    {
        Consent.Record(_accepted, Consent.ChatCloudApp, "Claude Code", "6.0.0", new DateTime(2026, 12, 1));
        for (var i = 0; i < 1200; i++)
        {
            Put(Path.Combine(".claude", "commands", $"c{i:D4}.md"), "command " + i);
        }

        Assert.Equal(1200, Named().Count);
        AcceptAll();
        Assert.Equal(2, Consent.Read(_accepted).Count);
        var kept = Consent.Read(_accepted).Single(item => item.App == AiFolderCheck.ConsentApp);
        Assert.Equal($"AI help, the files of Claude's working folder, {_folder}, 2 December 2026, axKit 6.0.0", Consent.Line(kept));
        Assert.Empty(Named());

        // Changed: all are named again; accepted again, the same one agreement is replaced.
        Put(Path.Combine(".claude", "commands", "c0007.md"), "command 7, changed");
        Assert.Equal(1200, Named().Count);
        AcceptAll();
        Assert.Equal(2, Consent.Read(_accepted).Count);
        Assert.Empty(Named());

        // Added.
        Put(Path.Combine(".claude", "commands", "new.md"), "a new command");
        Assert.Equal(1201, Named().Count);
        AcceptAll();
        Assert.Empty(Named());

        // Removed: the rest are named again.
        File.Delete(Path.Combine(_folder, ".claude", "commands", "new.md"));
        Assert.Equal(1200, Named().Count);
    }

    /// <summary>The per-file agreements 2032522e wrote (never released) are simply not found: their files are named once more, nothing carried over.</summary>
    [Fact]
    public void The_agreements_of_one_file_each_accept_nothing()
    {
        var path = Put(".mcp.json", "{\"mcpServers\":{\"x\":{\"command\":\"x.exe\"}}}");
        var hash = AiFolderCheck.Obeyed(_folder, Written).Single().Hash;
        Assert.True(Consent.Record(_accepted, AiFolderCheck.ConsentApp, "a file of Claude's working folder, " + path, "6.0.0", new DateTime(2026, 12, 2), hash));
        Assert.Equal([".mcp.json"], Named());
    }

    /// <summary>The mark is one hash over the paths and hashes in ordinal order: the order the files come in does not change it, a file's path or hash does.</summary>
    [Fact]
    public void The_mark_is_made_of_every_path_and_hash_in_ordinal_order()
    {
        ObeyedFile a = new(".mcp.json", "A"), b = new(@".claude\settings.json", "B");
        Assert.Equal(AiFolderCheck.Mark([a, b]), AiFolderCheck.Mark([b, a]));
        Assert.NotEqual(AiFolderCheck.Mark([a, b]), AiFolderCheck.Mark([a, b with { Hash = "C" }]));
        Assert.NotEqual(AiFolderCheck.Mark([a, b]), AiFolderCheck.Mark([a]));
        Assert.Equal(64, AiFolderCheck.Mark([a]).Length);
        // The closing look at 7ac85f6b, L4: the same content at another path is another mark.
        Assert.NotEqual(AiFolderCheck.Mark([a, b]), AiFolderCheck.Mark([a, b with { Path = @".claude\rules\settings.md" }]));
    }

    /// <summary>The closing look at 7ac85f6b, L4: a file renamed, its content the same, asks again.</summary>
    [Fact]
    public void A_renamed_file_asks_again()
    {
        var rule = Put(Path.Combine(".claude", "rules", "one.md"), "do as this says");
        AcceptAll();
        Assert.Empty(Named());
        File.Move(rule, Path.Combine(_folder, ".claude", "rules", "two.md"));
        Assert.Equal([Path.Combine(".claude", "rules", "two.md")], Named());
        var since = Since();
        Assert.Equal([Path.Combine(".claude", "rules", "two.md")], PathsOf(since.New));
        Assert.Equal([Path.Combine(".claude", "rules", "one.md")], PathsOf(since.Gone));
    }

    [Fact]
    public void The_accepted_files_are_for_one_folder_and_the_consent_file_is_plain_data()
    {
        var rule = Put(Path.Combine(".claude", "rules", "third.md"), "do as this says");
        AcceptAll();
        Assert.Empty(Named());
        var kept = Assert.Single(Consent.Read(_accepted));
        Assert.Equal($"AI help, the files of Claude's working folder, {_folder}, 2 December 2026, axKit 6.0.0", Consent.Line(kept));

        // Another working folder with the same file has accepted nothing.
        var other = Directory.CreateDirectory(Path.Combine(_temp.Path, "other", ".claude", "rules")).Parent!.Parent!.FullName;
        File.WriteAllText(Path.Combine(other, ".claude", "rules", "third.md"), "do as this says");
        Assert.Single(AiFolderCheck.NotAccepted(other, _accepted, Written));

        // The file changes and is named; the folder's new mark written into the consent file by hand counts (bundle
        // AX-5.6: the file is plain data), and it is named no more.
        File.WriteAllText(rule, "do as this other thing says");
        Assert.Single(Named());
        var changed = AiFolderCheck.Mark(AiFolderCheck.NotAccepted(_folder, _accepted, Written));
        var text = File.ReadAllText(_accepted);
        Assert.DoesNotContain(changed, text);
        Assert.NotNull(kept.Mark);
        File.WriteAllText(_accepted, text.Replace(kept.Mark, changed, StringComparison.Ordinal));
        Assert.Empty(Named());

        // Taken back, it is named again.
        Assert.True(Consent.Withdraw(_accepted, kept.App, kept.Target));
        Assert.Single(Named());
    }

    /// <summary>The list of before 2026-12-02, ai-folder-files.json beside the consent file, accepts nothing: its files are named once more.</summary>
    [Fact]
    public void The_old_list_of_accepted_files_accepts_nothing()
    {
        Put(".mcp.json", "{\"mcpServers\":{\"x\":{\"command\":\"x.exe\"}}}");
        var hash = AiFolderCheck.Obeyed(_folder, Written).Single().Hash;
        var old = Path.Combine(Path.GetDirectoryName(_accepted)!, "ai-folder-files.json");
        Directory.CreateDirectory(Path.GetDirectoryName(old)!);
        File.WriteAllText(old, $$"""{"folders": [{"folder": "{{_folder.Replace("\\", "\\\\", StringComparison.Ordinal)}}", "files": [{"path": ".mcp.json", "hash": "{{hash}}"}]}]}""");
        Assert.Equal([".mcp.json"], Named());
        // Without an agreement the file, now the snapshot's, is not believed either: the notice says no yes is kept.
        Assert.Equal(LastYes.NoneKept, Since().State);
    }

    private const string Tail = "Open the folder shows the folder in axFile. Start anyway starts the conversation and does not ask again until one of these files changes or goes, or a new one comes. Cancel starts nothing.";

    [Fact]
    public void The_notice_names_the_files_one_a_line_and_says_whose_they_may_be()
    {
        Assert.Equal("Claude's working folder holds files that can run commands", AiFolderCheck.NoticeTitle);
        var one = AiFolderCheck.NoticeText([new ObeyedFile(".mcp.json", "A")], SinceLastYes.NoneKept);
        Assert.Equal(
            "1 file in Claude's working folder can make Claude Code run commands by itself, and axKit did not write it. axKit keeps no yes of yours for this folder's files. It is:\n"
            + ".mcp.json\n"
            + "Claude Code would obey it from its start. It may be your own. "
            + Tail, one);

        // The two settings files and .mcp.json first, then the rest by path.
        var two = AiFolderCheck.NoticeText([new ObeyedFile(@".claude\commands\a.md", "C"), new ObeyedFile(".mcp.json", "A"), new ObeyedFile(@".claude\settings.local.json", "D"), new ObeyedFile(@".claude\settings.json", "B")], SinceLastYes.NotKnown);
        Assert.Equal(
            "4 files in Claude's working folder can make Claude Code run commands by themselves, and axKit did not write them. Since your last yes, at least one such file changed, came or went, and axKit cannot say which. They are:\n"
            + ".claude\\settings.json\n.claude\\settings.local.json\n.mcp.json\n.claude\\commands\\a.md\n"
            + "Claude Code would obey them from its start. They may be your own. "
            + Tail, two);

        var many = AiFolderCheck.NoticeText(Enumerable.Range(1, 23).Select(n => new ObeyedFile($"file{n:D2}.md", "A")).ToList(), SinceLastYes.NoneKept);
        Assert.Contains("file20.md\nand 3 more.\n", many, StringComparison.Ordinal);
        Assert.DoesNotContain("file21.md", many, StringComparison.Ordinal);
    }

    /// <summary>
    /// The closing look at 7ac85f6b, M1: with the snapshot of the last yes, the notice names what is new, changed and
    /// gone since, the settings files and .mcp.json first within each, and none of the files as accepted.
    /// </summary>
    [Fact]
    public void After_a_yes_the_notice_names_only_what_is_new_changed_and_gone()
    {
        for (var i = 0; i < 40; i++)
        {
            Put(Path.Combine(".claude", "plugins", "p", $"f{i:D2}.md"), "plugin file " + i);
        }

        Put(Path.Combine(".claude", "commands", "go.md"), "go");
        Assert.Equal(LastYes.NoneKept, Since().State);
        AcceptAll();
        Assert.Empty(Named());

        // A new .mcp.json, a new hook, a changed plugin file and one gone: 41 files named by the check, four by the notice.
        Put(".mcp.json", "{\"mcpServers\":{\"x\":{\"command\":\"x.exe\"}}}");
        Put(Path.Combine(".claude", "settings.json"), Hooks);
        Put(Path.Combine(".claude", "plugins", "p", "f07.md"), "plugin file 7, changed");
        File.Delete(Path.Combine(_folder, ".claude", "commands", "go.md"));
        Assert.Equal(42, Named().Count);
        var since = Since();
        Assert.Equal(LastYes.ChangesKnown, since.State);
        Assert.Equal([Path.Combine(".claude", "settings.json"), ".mcp.json"], PathsOf(since.New));
        Assert.Equal([Path.Combine(".claude", "plugins", "p", "f07.md")], PathsOf(since.Changed));
        Assert.Equal([Path.Combine(".claude", "commands", "go.md")], PathsOf(since.Gone));
        Assert.Equal(
            "42 files in Claude's working folder can make Claude Code run commands by themselves, and axKit did not write them. Since the last yes axKit kept:\n"
            + "New among them:\n.claude\\settings.json\n.mcp.json\n"
            + "Changed:\n.claude\\plugins\\p\\f07.md\n"
            + "No longer among them:\n.claude\\commands\\go.md\n"
            + "The other 39 are as you accepted them.\n"
            + "Claude Code would obey them from its start. They may be your own. "
            + Tail, Notice());

        // Accepted again: the snapshot follows the yes, and the next change is named alone.
        AcceptAll();
        Put(Path.Combine(".claude", "plugins", "p", "f00.md"), "plugin file 0, changed");
        Assert.Contains("Since the last yes axKit kept:\nChanged:\n.claude\\plugins\\p\\f00.md\nThe other 41 are as you accepted them.\n", Notice(), StringComparison.Ordinal);
    }

    /// <summary>M1: the cap of names counts what is cut, and an unchanged file is never named in place of a changed one.</summary>
    [Fact]
    public void The_cap_of_names_never_cuts_a_change_for_an_unchanged_file()
    {
        var files = Enumerable.Range(0, 55).Select(n => new ObeyedFile($"f{n:D2}.md", "A")).ToList();
        var changed = files.Take(25).ToList();
        var text = AiFolderCheck.NoticeText(files, new SinceLastYes(LastYes.ChangesKnown, [], changed, []));
        Assert.Contains("Changed:\nf00.md\n", text, StringComparison.Ordinal);
        Assert.Contains("f19.md\nand 5 more.\nThe other 30 are as you accepted them.\n", text, StringComparison.Ordinal);
        Assert.DoesNotContain("f20.md", text, StringComparison.Ordinal);
        Assert.DoesNotContain("f30.md", text, StringComparison.Ordinal);

        // Over the groups: what is left of the cap after the new ones goes to the changed ones, each group counting its cut.
        var both = AiFolderCheck.NoticeText(files, new SinceLastYes(LastYes.ChangesKnown, files.Take(18).ToList(), files.Skip(18).Take(5).ToList(), []));
        Assert.Contains("New among them:\nf00.md\n", both, StringComparison.Ordinal);
        Assert.Contains("f17.md\nChanged:\nf18.md\nf19.md\nand 3 more.\nThe other 32 are as you accepted them.\n", both, StringComparison.Ordinal);
    }

    private static List<ObeyedFile> Plugins(int count) => Enumerable.Range(0, count).Select(n => new ObeyedFile($@".claude\plugins\p\f{n:D2}.md", "A")).ToList();

    private static SinceLastYes Known(IReadOnlyList<ObeyedFile> added, IReadOnlyList<ObeyedFile> changed, IReadOnlyList<ObeyedFile> gone) =>
        new(LastYes.ChangesKnown, AiFolderCheck.InNoticeOrder(added), AiFolderCheck.InNoticeOrder(changed), AiFolderCheck.InNoticeOrder(gone));

    /// <summary>
    /// The closing look at c1bb8699, M1: the two settings files and .mcp.json are named in every group and in the list
    /// of all files whatever is left of the cap, which counts the other names alone; a group with no name shown says
    /// how many on its heading's line.
    /// </summary>
    [Fact]
    public void The_settings_files_and_the_servers_file_are_named_whatever_is_left_of_the_cap()
    {
        var added = Plugins(25);
        var rules = Enumerable.Range(0, 5).Select(n => new ObeyedFile($@".claude\rules\r{n}.md", "R")).ToList();
        var settings = new ObeyedFile(@".claude\settings.json", "B");

        // 25 new and a changed settings file: the settings file is named, not "and 1 more.".
        var first = AiFolderCheck.NoticeText([.. added, settings, .. rules], Known(added, [settings], []));
        Assert.Contains("Since the last yes axKit kept:\nNew among them:\n.claude\\plugins\\p\\f00.md\n", first, StringComparison.Ordinal);
        Assert.Contains("f19.md\nand 5 more.\nChanged:\n.claude\\settings.json\nThe other 5 are as you accepted them.\n", first, StringComparison.Ordinal);
        Assert.DoesNotContain("f20.md", first, StringComparison.Ordinal);

        // 25 new, 3 changed and a gone .mcp.json: no room is left for the changed ones, which are counted on their
        // heading's line; the gone .mcp.json is named.
        var second = AiFolderCheck.NoticeText([.. added, .. rules], Known(added, rules.Take(3).ToList(), [new ObeyedFile(".mcp.json", "M")]));
        Assert.Contains("f19.md\nand 5 more.\nChanged: 3 files, not named here.\nNo longer among them:\n.mcp.json\nThe other 2 are as you accepted them.\n", second, StringComparison.Ordinal);
        Assert.DoesNotContain("r0.md", second, StringComparison.Ordinal);

        // The group with no room, of one file.
        var third = AiFolderCheck.NoticeText([.. added.Take(20), rules[0]], Known(added.Take(20).ToList(), [rules[0]], []));
        Assert.Contains("f19.md\nChanged: 1 file, not named here.\nClaude Code would obey them", third, StringComparison.Ordinal);

        // A new settings file among 26 new ones comes first and takes none of the twenty.
        var local = new ObeyedFile(@".claude\settings.local.json", "L");
        var fourth = AiFolderCheck.NoticeText([.. added, local], Known([.. added, local], [], []));
        Assert.Contains("New among them:\n.claude\\settings.local.json\n.claude\\plugins\\p\\f00.md\n", fourth, StringComparison.Ordinal);
        Assert.Contains("f19.md\nand 5 more.\n", fourth, StringComparison.Ordinal);

        // The list of all files: the three first, then twenty others.
        var all = AiFolderCheck.NoticeText([.. added.Take(23), local, settings, new ObeyedFile(".mcp.json", "M")], SinceLastYes.NotKnown);
        Assert.Contains("They are:\n.claude\\settings.json\n.claude\\settings.local.json\n.mcp.json\n.claude\\plugins\\p\\f00.md\n", all, StringComparison.Ordinal);
        Assert.Contains("f19.md\nand 3 more.\n", all, StringComparison.Ordinal);
    }

    /// <summary>The closing look at c1bb8699, L6: the files as accepted are counted in the words of what changed, one or many.</summary>
    [Fact]
    public void The_files_as_accepted_are_counted_in_the_words_of_what_changed()
    {
        ObeyedFile a = new(@".claude\rules\a.md", "A"), b = new(@".claude\rules\b.md", "B"), c = new(@".claude\rules\c.md", "C");
        Assert.Contains("Changed:\n.claude\\rules\\a.md\nThe other file is as you accepted it.\nClaude Code", AiFolderCheck.NoticeText([a, b], Known([], [a], [])), StringComparison.Ordinal);
        Assert.Contains("New among them:\n.claude\\rules\\b.md\nNo longer among them:\n.claude\\rules\\c.md\nThe other file is as you accepted it.\n", AiFolderCheck.NoticeText([a, b], Known([b], [], [c])), StringComparison.Ordinal);
        // Only files no longer among them: the rest are the ones that remain.
        Assert.Contains("No longer among them:\n.claude\\rules\\c.md\nThe 2 that remain are as you accepted them.\nClaude Code", AiFolderCheck.NoticeText([a, b], Known([], [], [c])), StringComparison.Ordinal);
        Assert.Contains("No longer among them:\n.claude\\rules\\c.md\nThe one that remains is as you accepted it.\nClaude Code", AiFolderCheck.NoticeText([a], Known([], [], [c])), StringComparison.Ordinal);
    }

    /// <summary>The closing look at c1bb8699: an agreement newer than the snapshot (written again, its snapshot not) is not matched by it, and nothing is named as changed.</summary>
    [Fact]
    public void An_older_snapshot_beside_a_newer_agreement_names_nothing_as_changed()
    {
        var rule = Put(Path.Combine(".claude", "rules", "r.md"), "rule");
        AcceptAll();
        File.WriteAllText(rule, "another rule");
        Assert.True(Consent.Record(_accepted, AiFolderCheck.ConsentApp, AiFolderCheck.AcceptanceTarget(_folder), "6.0.0", new DateTime(2026, 12, 3), AiFolderCheck.Mark(AiFolderCheck.Obeyed(_folder, Written))));
        Assert.Empty(Named());
        Put(Path.Combine(".claude", "rules", "s.md"), "a second rule");
        Assert.Equal(LastYes.ChangesNotKnown, Since().State);
    }

    /// <summary>
    /// The closing looks at c1bb8699, L2, and a8331d23, M1: a snapshot file that is there and holds no JSON object is
    /// moved aside whole to .bad (an older .bad replaced) and the next yes is kept, so that a change after it is named
    /// again.
    /// </summary>
    [Theory]
    [InlineData("{ not json")]
    [InlineData("[]")]
    [InlineData("null")]
    public void A_damaged_snapshot_is_moved_aside_whole_and_the_next_yes_is_kept(string damaged)
    {
        var rule = Put(Path.Combine(".claude", "rules", "r.md"), "rule");
        Directory.CreateDirectory(Path.GetDirectoryName(_snapshot)!);
        File.WriteAllText(_snapshot, damaged);
        File.WriteAllText(_snapshot + ".bad", "an older copy");
        AcceptAll();
        Assert.Equal(damaged, File.ReadAllText(_snapshot + ".bad"));
        Assert.Contains("r.md", File.ReadAllText(_snapshot), StringComparison.Ordinal);
        File.WriteAllText(rule, "another rule");
        var since = Since();
        Assert.Equal(LastYes.ChangesKnown, since.State);
        Assert.Equal([Path.Combine(".claude", "rules", "r.md")], PathsOf(since.Changed));
    }

    /// <summary>The closing look at a8331d23, M1: a snapshot that reads is never moved, not even when its change fails (a read-only file).</summary>
    [Fact]
    public void A_snapshot_that_reads_is_never_moved()
    {
        Put(Path.Combine(".claude", "rules", "r.md"), "rule");
        AcceptAll();
        var before = File.ReadAllText(_snapshot);
        File.SetAttributes(_snapshot, FileAttributes.ReadOnly);
        try
        {
            Assert.False(AiFolderCheck.Remember(_folder, _snapshot, [new ObeyedFile("other.md", "X")]));
        }
        finally
        {
            File.SetAttributes(_snapshot, FileAttributes.Normal);
        }

        Assert.Equal(before, File.ReadAllText(_snapshot));
        Assert.False(File.Exists(_snapshot + ".bad"));
    }

    /// <summary>The closing look at a8331d23, M1: a damaged snapshot another program holds open is left as it was, and so is one whose .bad is a folder.</summary>
    [Fact]
    public void A_damaged_snapshot_that_cannot_be_opened_or_moved_is_left_as_it_was()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_snapshot)!);
        File.WriteAllText(_snapshot, "{ not json");
        ObeyedFile[] files = [new ObeyedFile("other.md", "X")];
        using (new FileStream(_snapshot, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            Assert.False(AiFolderCheck.Remember(_folder, _snapshot, files));
        }

        Assert.Equal("{ not json", File.ReadAllText(_snapshot));
        Assert.False(File.Exists(_snapshot + ".bad"));

        Directory.CreateDirectory(_snapshot + ".bad");
        Assert.False(AiFolderCheck.Remember(_folder, _snapshot, files));
        Assert.Equal("{ not json", File.ReadAllText(_snapshot));
        Assert.True(Directory.Exists(_snapshot + ".bad"));
    }

    /// <summary>
    /// M1: a snapshot missing, altered by hand or not readable does not match the agreement: every file is named, the
    /// settings files and .mcp.json first, with the sentence that something changed and axKit cannot say which; nothing
    /// is named as changed.
    /// </summary>
    [Fact]
    public void A_snapshot_that_does_not_match_the_agreement_names_nothing_as_changed()
    {
        Put(Path.Combine(".claude", "commands", "go.md"), "go");
        Put(Path.Combine(".claude", "rules", "r.md"), "rule");
        AcceptAll();
        Put(".mcp.json", "{\"mcpServers\":{\"x\":{\"command\":\"x.exe\"}}}");
        Assert.Equal(LastYes.ChangesKnown, Since().State);

        const string Unknown = "3 files in Claude's working folder can make Claude Code run commands by themselves, and axKit did not write them. Since your last yes, at least one such file changed, came or went, and axKit cannot say which. They are:\n.mcp.json\n.claude\\commands\\go.md\n.claude\\rules\\r.md\n";

        // Altered by hand: a hash changed, so its mark is not the agreement's.
        var text = File.ReadAllText(_snapshot);
        var hash = AiFolderCheck.Obeyed(_folder, Written).Single(file => file.Path.EndsWith("go.md", StringComparison.Ordinal)).Hash;
        File.WriteAllText(_snapshot, text.Replace(hash, new string('0', 64), StringComparison.Ordinal));
        var since = Since();
        Assert.Equal(LastYes.ChangesNotKnown, since.State);
        Assert.Empty(since.New);
        Assert.Empty(since.Changed);
        Assert.Empty(since.Gone);
        Assert.StartsWith(Unknown, Notice(), StringComparison.Ordinal);

        // Not readable.
        File.WriteAllText(_snapshot, "{ not json");
        Assert.Equal(LastYes.ChangesNotKnown, Since().State);
        Assert.StartsWith(Unknown, Notice(), StringComparison.Ordinal);

        // Missing (an install from before, or deleted).
        File.Delete(_snapshot);
        Assert.Equal(LastYes.ChangesNotKnown, Since().State);
        Assert.StartsWith(Unknown, Notice(), StringComparison.Ordinal);

        // The agreement taken back: no yes is kept, whatever the snapshot says.
        AcceptAll();
        Assert.True(Consent.Withdraw(_accepted, AiFolderCheck.ConsentApp, AiFolderCheck.AcceptanceTarget(_folder)));
        Assert.Equal(LastYes.NoneKept, Since().State);
        Assert.StartsWith("3 files in Claude's working folder can make Claude Code run commands by themselves, and axKit did not write them. axKit keeps no yes of yours for this folder's files. They are:\n.mcp.json\n", Notice(), StringComparison.Ordinal);
    }

    /// <summary>M1: the decision never reads the snapshot: accepted or not is the same with it deleted, altered or made to fit the files as they are now.</summary>
    [Fact]
    public void The_decision_never_reads_the_snapshot()
    {
        var rule = Put(Path.Combine(".claude", "rules", "r.md"), "rule");
        AcceptAll();
        Assert.Empty(Named());

        File.Delete(_snapshot);
        Assert.Empty(Named());
        File.WriteAllText(_snapshot, "{ not json");
        Assert.Empty(Named());
        File.Delete(_snapshot);
        Assert.True(AiFolderCheck.Remember(_folder, _snapshot, [new ObeyedFile("other.md", "X")]));
        Assert.Empty(Named());

        // Changed: named, and a snapshot written for the files as they are now accepts nothing.
        File.WriteAllText(rule, "another rule");
        File.Delete(_snapshot);
        Assert.True(AiFolderCheck.Remember(_folder, _snapshot, AiFolderCheck.Obeyed(_folder, Written)));
        Assert.Single(Named());
    }

    /// <summary>M1: a snapshot that cannot be written costs the yes nothing: the agreement is kept, and the next question names every file.</summary>
    [Fact]
    public void A_snapshot_not_written_costs_only_the_names()
    {
        Put(Path.Combine(".claude", "rules", "r.md"), "rule");
        Directory.CreateDirectory(_snapshot);
        AcceptAll();
        Assert.Empty(Named());
        Put(Path.Combine(".claude", "rules", "r.md"), "another rule");
        Assert.Equal(LastYes.ChangesNotKnown, Since().State);
    }
}
