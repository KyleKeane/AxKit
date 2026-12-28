using System.Diagnostics;
using System.Text.Json;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// <c>tools/trace.ps1</c>, run by Windows PowerShell on copies of the script and its helpers in a repository of the
/// test's own, with a stand-in priorities list beside it (never the real one): the open items of 6.1 to 6.5 printed by
/// stage with their spec ids and their Done when; with <c>-Check</c> one line for each fault, a test for each kind (a
/// missing field, one Order twice in a stage, a wait on a later stage, no spec id that show.ps1 finds, no Done when, a
/// decided sentence that no open item names) and the lines, no fault, of a wait on a done item and of a chain behind one; with <c>-Gate</c> an open item of the stage, the window passes and a
/// commit at a security rule without its second reader; with no list beside the clone a pass that says so.
/// </summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "items")]
public sealed class TraceScriptTests
{
    private const string Spec = "# The spec\n\n## 3. Layers\n\n- AX-1.1 The first decision.\n  Decided and not built: the rest of it.\n- AX-1.2 The second decision.\n\n## 4. Later\n\nDecided, not built: the fourth section's sentence.\n\n```\nDecided and not built, inside a fence.\n```\n";

    private static readonly string Priorities = Path.Combine("axkit-management", "priorities");

    private const string ListConfig = """
        { "format": "axkit-list 2", "item fields": [
          { "title": "Done", "type": "check", "value": false },
          { "title": "Release", "type": "choice", "value": "", "options": [ "6.1", "6.3", "7.0" ] },
          { "title": "Stage", "type": "choice", "value": "", "options": [ "1 first", "2 second" ] },
          { "title": "Order", "type": "number", "value": "" },
          { "title": "Next step", "type": "choice", "value": "", "options": [ "Build", "Waits" ] },
          { "title": "Waits on", "type": "link", "value": "" },
          { "title": "Component", "type": "choice", "value": "", "options": [ "app-logic", "development-tools" ] },
          { "title": "Where it is written", "type": "text", "value": "" },
          { "title": "Notes", "type": "longtext", "value": "" }
        ] }
        """;

    private static ProcessResult Run(string program, IEnumerable<string> arguments)
    {
        var start = new ProcessStartInfo(program);
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, $"{program} did not end");
        return result;
    }

    private static ProcessResult Git(string repository, params string[] arguments) =>
        Run("git", new[] { "-C", repository, "-c", "user.name=tester", "-c", "user.email=tester", "-c", "commit.gpgsign=false", "-c", "core.autocrlf=false" }.Concat(arguments));

    private static ProcessResult Trace(string repository, params string[] arguments) =>
        Run(SystemPrograms.PowerShell, new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(repository, "tools", "trace.ps1") }.Concat(arguments));

    private static string[] Lines(ProcessResult result) => result.Printed.ReplaceLineEndings("\n").TrimEnd().Split('\n');

    /// <summary>An item of the stand-in list, written over any item of that title.</summary>
    private static void Item(TempFolder parent, string title, string release = "6.1", string stage = "1 first", string order = "10", string next = "Build",
        string component = "app-logic", string where = "", string notes = "", string waitsOn = "", bool done = false)
    {
        var fields = new Dictionary<string, object>
        {
            ["schema"] = "list.json",
            ["Title"] = title,
            ["Done"] = done,
            ["Release"] = release,
            ["Stage"] = stage,
            ["Order"] = order.Length == 0 ? string.Empty : int.Parse(order, System.Globalization.CultureInfo.InvariantCulture),
            ["Next step"] = next,
            ["Waits on"] = waitsOn,
            ["Component"] = component,
            ["Where it is written"] = where,
            ["Notes"] = notes,
        };
        parent.File(Path.Combine(Priorities, title + ".json"), JsonSerializer.Serialize(fields) + "\n");
    }

    private static void Alpha(TempFolder parent, string order = "10", string component = "app-logic", string notes = "2026-12-25 10:00: Done when: alpha is heard. 2026-12-24: An older entry.", string waitsOn = "", bool done = false) =>
        Item(parent, "Alpha", order: order, component: component, where: "docs/axKit/SPEC.md AX-1.1", notes: notes, waitsOn: waitsOn, done: done);

    private static void Beta(TempFolder parent, string where = "AX-1.2; docs/axKit/SPEC.md section 4, the later one") =>
        Item(parent, "Beta", release: "6.3", stage: "2 second", order: "10", next: "Waits", where: where, notes: "Done when: beta is built.");

    private static void Gamma(TempFolder parent, string order = "20", string where = "tools/trace.ps1") =>
        Item(parent, "Gamma tools", release: "6.3", stage: "2 second", order: order, component: "development-tools", where: where, notes: "Done when: the check passes.");

    /// <summary>A repository "axkit" with the scripts and a spec, beside a list whose open items of 6 are whole.</summary>
    private static (TempFolder Parent, string Repository) Plant()
    {
        var parent = new TempFolder("trace-script");
        var repository = Path.Combine(parent.Path, "axkit");
        var root = SourceTexts.RepositoryRoot();
        foreach (var name in new[] { "trace.ps1", "items.ps1", "siblings.ps1", "ordinal.ps1", "show.ps1", "pages.ps1" })
        {
            parent.File(Path.Combine("axkit", "tools", name), File.ReadAllText(Path.Combine(root, "tools", name)));
        }

        parent.File(Path.Combine("axkit", "tools", "window-passes.ps1"), "Write-Output 'Window checks: every app current.'\nexit 0\n");
        parent.File(Path.Combine("axkit", "docs", "axKit", "SPEC.md"), Spec);

        // A generated page (tools/pages.ps1 -Written) is passed over, whatever it says.
        parent.File(Path.Combine("axkit", "docs", "axKit", "apps.md"), "# Apps\n\nDecided and not built, on a generated page.\n");
        parent.File(Path.Combine(Priorities, "list.json"), ListConfig);
        Alpha(parent);
        Beta(parent);
        Gamma(parent);
        Item(parent, "Delta later", release: "7.0", stage: "", order: "", next: "", component: "");
        Item(parent, "Epsilon done", stage: "", order: "", next: "", component: "", done: true);
        return (parent, repository);
    }

    [Fact]
    public void A_whole_list_is_printed_by_stage_with_spec_ids_and_done_when_and_passes_the_check()
    {
        var (parent, repository) = Plant();
        using (parent)
        {
            var printed = Trace(repository);
            Assert.True(printed.ExitCode == 0, printed.Printed + printed.Error);
            var text = printed.Printed.ReplaceLineEndings("\n");
            Assert.Contains("Stage 1 first (1 open)\n  10. Alpha [6.1]\n      Spec: AX-1.1\n      Done when: alpha is heard.\n", text, StringComparison.Ordinal);
            Assert.Contains("Stage 2 second (2 open)\n  10. Beta [6.3]\n", text, StringComparison.Ordinal);
            Assert.Contains("  20. Gamma tools [6.3]\n      Spec: (none named)\n      Done when: the check passes.\n", text, StringComparison.Ordinal);
            Assert.DoesNotContain("Delta later", text, StringComparison.Ordinal);
            Assert.DoesNotContain("Epsilon done", text, StringComparison.Ordinal);

            var check = Trace(repository, "-Check");
            Assert.True(check.ExitCode == 0, check.Printed + check.Error);
            Assert.Equal(["trace: the 3 open items of 6.1 to 6.5 are whole, and every decided sentence of the documents is named by an open item."], Lines(check));
        }
    }

    [Fact]
    public void An_item_that_lacks_a_field_of_the_plan_is_a_fault()
    {
        var (parent, repository) = Plant();
        using (parent)
        {
            Alpha(parent, order: "", component: "");

            var check = Trace(repository, "-Check");

            Assert.Equal(1, check.ExitCode);
            Assert.Equal(["Missing Order, Component: Alpha", "trace: 1 fault(s): 1 missing fields."], Lines(check));
        }
    }

    [Fact]
    public void One_order_held_twice_in_a_stage_is_a_fault()
    {
        var (parent, repository) = Plant();
        using (parent)
        {
            Gamma(parent, order: "10");

            var check = Trace(repository, "-Check");

            Assert.Equal(1, check.ExitCode);
            Assert.Equal(["Order 10 held by 2 items of stage 2 second: Beta; Gamma tools", "trace: 1 fault(s): 1 order twice."], Lines(check));
        }
    }

    [Fact]
    public void An_item_that_waits_on_an_open_item_of_a_later_stage_is_a_fault()
    {
        var (parent, repository) = Plant();
        using (parent)
        {
            Alpha(parent, waitsOn: "Beta.json");

            var check = Trace(repository, "-Check");

            Assert.Equal(1, check.ExitCode);
            Assert.Equal(["Waits on an open item of the later stage 2 second: Alpha", "trace: 1 fault(s): 1 waits on a later stage."], Lines(check));
        }
    }

    [Fact]
    public void A_wait_on_a_done_item_and_a_chain_behind_one_are_named_and_are_no_fault()
    {
        var (parent, repository) = Plant();
        using (parent)
        {
            // Gamma's wait is the counterexample: on an open item that waits on nothing.
            Alpha(parent, waitsOn: "Epsilon done.json");
            Item(parent, "Beta", release: "6.3", stage: "2 second", next: "Waits", where: "AX-1.2; docs/axKit/SPEC.md section 4", notes: "Done when: beta is built.", waitsOn: "Alpha.json");
            Item(parent, "Gamma tools", release: "6.3", stage: "2 second", order: "20", component: "development-tools", where: "tools/trace.ps1", notes: "Done when: the check passes.", waitsOn: "Delta later.json");

            var check = Trace(repository, "-Check");

            Assert.True(check.ExitCode == 0, check.Printed + check.Error);
            Assert.Equal(
                [
                    "Wait over, empty its Waits on: 'Alpha' waits on 'Epsilon done', which is done.",
                    "Chain left behind: 'Beta' waits on 'Alpha', which waits on a done item.",
                    "trace: the 3 open items of 6.1 to 6.5 are whole, and every decided sentence of the documents is named by an open item.",
                ],
                Lines(check));

            // An item of an untraced release is named too, and beside a fault the lines are not counted.
            Alpha(parent, notes: string.Empty, waitsOn: "Epsilon done.json");
            Item(parent, "Delta later", release: "7.0", stage: "", order: "", next: "", component: "", waitsOn: "Epsilon done.json");

            var faulted = Trace(repository, "-Check");

            Assert.Equal(1, faulted.ExitCode);
            Assert.Equal(
                [
                    "Wait over, empty its Waits on: 'Alpha' waits on 'Epsilon done', which is done.",
                    "Chain left behind: 'Beta' waits on 'Alpha', which waits on a done item.",
                    "Wait over, empty its Waits on: 'Delta later' waits on 'Epsilon done', which is done.",
                    "Chain left behind: 'Gamma tools' waits on 'Delta later', which waits on a done item.",
                    "No Done when: in its Notes: Alpha",
                    "trace: 1 fault(s): 1 no done when.",
                ],
                Lines(faulted));
        }
    }

    [Fact]
    public void Where_it_is_written_without_a_spec_id_that_show_finds_is_a_fault_and_for_the_tools_a_path_that_exists_does()
    {
        var (parent, repository) = Plant();
        using (parent)
        {
            // AX-9.9 is defined nowhere and AX-1.1x starts like AX-1.1 and is no id show.ps1 finds; the section still
            // names the sentence of section 4.
            Beta(parent, where: "AX-9.9, AX-1.1x; docs/axKit/SPEC.md section 4");
            Gamma(parent, where: "tools/no-such-tool.ps1");

            var check = Trace(repository, "-Check");

            Assert.Equal(1, check.ExitCode);
            Assert.Equal(
                [
                    "Where it is written has no spec id that tools\\show.ps1 -Spec finds (names AX-9.9, AX-1.1x): Beta",
                    "Where it is written has no spec id that tools\\show.ps1 -Spec finds and no path that exists (names no spec id): Gamma tools",
                    "trace: 2 fault(s): 2 no spec id.",
                ],
                Lines(check));
        }
    }

    [Fact]
    public void An_id_of_a_prefix_in_show_s_table_is_found_in_the_one_document_that_defines_it_a_markdown_bullet_or_a_json_entry()
    {
        var (parent, repository) = Plant();
        using (parent)
        {
            parent.File(Path.Combine("axkit", "docs", "axKit", "events.md"), "# Events\n\n- EV-1.1 **A kind.** Its words.\n");
            parent.File(Path.Combine("axkit", "docs", "axKit", "security.json"), "{\n  \"rules\": [\n    {\n      \"id\": \"SR-2\",\n      \"why\": \"Because.\"\n    }\n  ]\n}\n");
            Beta(parent, where: "EV-1.1; docs/axKit/SPEC.md section 4");
            Gamma(parent, where: "SR-2");

            var check = Trace(repository, "-Check");

            Assert.True(check.ExitCode == 0, check.Printed + check.Error);

            // An id of such a prefix defined in a SPEC.md only, or in its document under another id, is not found.
            parent.File(Path.Combine("axkit", "docs", "axKit", "SPEC.md"), Spec + "\n- EV-5.5 Defined in the wrong document.\n- SR-3 Likewise.\n");
            Beta(parent, where: "EV-5.5; docs/axKit/SPEC.md section 4");
            Gamma(parent, where: "SR-3");

            var wrong = Trace(repository, "-Check");

            Assert.Equal(1, wrong.ExitCode);
            Assert.Equal(
                [
                    "Where it is written has no spec id that tools\\show.ps1 -Spec finds (names EV-5.5): Beta",
                    "Where it is written has no spec id that tools\\show.ps1 -Spec finds and no path that exists (names SR-3): Gamma tools",
                    "trace: 2 fault(s): 2 no spec id.",
                ],
                Lines(wrong));
        }
    }

    [Fact]
    public void An_item_without_a_done_when_line_is_a_fault()
    {
        var (parent, repository) = Plant();
        using (parent)
        {
            Alpha(parent, notes: "2026-12-25: It is said what it is, and never when it is done. Done when:");

            var check = Trace(repository, "-Check");

            Assert.Equal(1, check.ExitCode);
            Assert.Equal(["No Done when: in its Notes: Alpha", "trace: 1 fault(s): 1 no done when."], Lines(check));
        }
    }

    [Fact]
    public void A_decided_sentence_under_a_spec_id_or_heading_no_open_item_names_is_a_fault()
    {
        var (parent, repository) = Plant();
        using (parent)
        {
            // AX-1.1's sentence is named by Alpha alone: done, it names nothing. A new section names nobody.
            Alpha(parent, done: true);
            parent.File(Path.Combine("axkit", "docs", "axKit", "SPEC.md"), Spec + "\n## 5. Other things\n\nOne line.\nDecided and not built: untied.\nDecided, not built: untied again.\n");

            var check = Trace(repository, "-Check");

            Assert.Equal(1, check.ExitCode);
            Assert.Equal(
                [
                    "Decided and not built, named by no open item's Where it is written: docs/axKit/SPEC.md:6, under AX-1.1",
                    "Decided and not built, named by no open item's Where it is written: docs/axKit/SPEC.md:20, under Other things",
                    "trace: 2 fault(s): 2 decided sentence tied to no item.",
                ],
                Lines(check));
        }
    }

    [Fact]
    public void With_no_list_beside_the_clone_it_says_so_and_passes()
    {
        var (parent, repository) = Plant();
        using (parent)
        {
            Directory.Delete(Path.Combine(parent.Path, "axkit-management"), recursive: true);

            foreach (var arguments in new[] { Array.Empty<string>(), ["-Check"], ["-Gate", "1"] })
            {
                var result = Trace(repository, arguments);
                Assert.True(result.ExitCode == 0, result.Printed + result.Error);
                Assert.Equal(["trace: no priorities list beside the clone (..\\axkit-management\\priorities): nothing to trace, passed over."], Lines(result));
            }
        }
    }

    [Fact]
    public void A_gate_names_an_open_item_of_the_stage_the_window_passes_and_a_commit_at_a_security_rule_without_its_second_reader()
    {
        var (parent, repository) = Plant();
        using (parent)
        {
            parent.File(Path.Combine("axkit", "tools", "window-passes.ps1"), "Write-Output \"axFoo's window changed after its last recorded pass.\"\nexit 1\n");
            Assert.Equal(0, Git(repository, "init", "-q", "-b", "main").ExitCode);
            Assert.Equal(0, Git(repository, "add", "-A").ExitCode);
            Assert.Equal(0, Git(repository, "commit", "-q", "-m", "The plant\n\nItem: none, the plant").ExitCode);
            void CommitFile(string name, string text, string message)
            {
                parent.File(Path.Combine("axkit", "src", name), text);
                Assert.Equal(0, Git(repository, "add", "-A").ExitCode);
                Assert.Equal(0, Git(repository, "commit", "-q", "-m", message).ExitCode);
            }

            CommitFile("One.cs", "// Security rule SR-1: the first.\nclass One { }\n", "Alpha's guard\n\nItem: Alpha");
            CommitFile("Two.cs", "// Security rule SR-2: the second.\nclass Two { }\n", "Alpha's second guard\n\nItem: Alpha\nSecond reader: none, a test");
            CommitFile("Three.cs", "class Three { }\n", "Alpha's plain change\n\nItem: Alpha");
            CommitFile("Four.cs", "// Security rule SR-4: of another stage.\nclass Four { }\n", "Beta's guard\n\nItem: Beta");
            var guard = Git(repository, "rev-parse", "--short=8", "HEAD~3").Printed.Trim();

            var gate = Trace(repository, "-Gate", "1");

            Assert.Equal(1, gate.ExitCode);
            Assert.Equal(
                [
                    "Open in stage 1 first: Alpha",
                    "Window passes (tools\\window-passes.ps1 -Check): axFoo's window changed after its last recorded pass.",
                    $"No line Second reader:, at a security rule or an outside call: {guard} Alpha's guard",
                    "trace: 3 fault(s): 1 open in the stage, 1 window passes, 1 no second reader.",
                ],
                Lines(gate));

            // Closed, the passes current, and the commit owed its reader is all that is left; a stage the list lacks is refused.
            Alpha(parent, done: true);
            parent.File(Path.Combine("axkit", "tools", "window-passes.ps1"), "Write-Output 'Window checks: every app current.'\nexit 0\n");
            var after = Trace(repository, "-Gate", "1 first");
            Assert.Equal(
                [$"No line Second reader:, at a security rule or an outside call: {guard} Alpha's guard", "trace: 1 fault(s): 1 no second reader."],
                Lines(after));

            var none = Trace(repository, "-Gate", "9");
            Assert.Equal(2, none.ExitCode);
            Assert.Contains("trace: '9' names no one stage of the list; the stages: 1 first; 2 second.", none.Printed, StringComparison.Ordinal);
        }
    }
}
