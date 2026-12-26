using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// <c>tools/show.ps1</c>, on a small repository of the test's own: one decision of a SPEC, one section of a document,
/// chosen lines and the entries of a tracking file are printed with their file and line, and nothing else is.
/// </summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "assistant")]
public sealed class ShowScriptTests
{
    private static TempFolder Repository()
    {
        var repository = TrackingScriptRun.Repository("show-script", "show.ps1");
        repository.File("docs/axKit/SPEC.md", "# Spec\n\n- AX-7.2 The second window.\n  It goes on here.\n\n  And here.\n- AX-7.20 Another one.\n- AX-8.1 Names AX-7.2 in passing.\n");
        repository.File("docs/axFoo/SPEC.md", "- FR-2.10: **Held** in a long line that goes on.\n| TK-5a.1 | a table row |\n");
        repository.File("docs/notes.md", "# Notes\n\n## First\n\nOne.\n\n### Deeper\n\nTwo.\n\n## Second\n\nThree.\n");
        repository.File("docs/data.json", "{\n  \"list\": [\n    {\"id\": \"a\", \"what\": \"alpha\"},\n    {\n      \"id\": \"b\",\n      \"what\": \"beta\"\n    }\n  ]\n}\n");
        return repository;
    }

    [Fact]
    public void A_spec_id_gives_its_own_decision_and_not_the_one_that_only_names_it_or_starts_like_it()
    {
        using var repository = Repository();

        var result = TrackingScriptRun.Run(repository, "show.ps1", "-Spec", "AX-7.2");

        Assert.Equal(0, result.ExitCode);
        var lines = result.Printed.ReplaceLineEndings("\n").TrimEnd().Split('\n');
        Assert.Equal(
            ["docs/axKit/SPEC.md:3: - AX-7.2 The second window.", "docs/axKit/SPEC.md:4:   It goes on here.", "docs/axKit/SPEC.md:5: ", "docs/axKit/SPEC.md:6:   And here."],
            lines);

        Assert.Contains("docs/axFoo/SPEC.md:1: - FR-2.10: **Held** in a long line that goes on.", TrackingScriptRun.Run(repository, "show.ps1", "-Spec", "FR-2.10").Printed, StringComparison.Ordinal);
        Assert.Contains("docs/axFoo/SPEC.md:2: | TK-5a.1 | a table row |", TrackingScriptRun.Run(repository, "show.ps1", "-Spec", "TK-5a.1").Printed, StringComparison.Ordinal);
        var missing = TrackingScriptRun.Run(repository, "show.ps1", "-Spec", "AX-9.9");
        Assert.Equal(1, missing.ExitCode);
        Assert.Contains("show: no SPEC defines AX-9.9", missing.Printed, StringComparison.Ordinal);
    }

    [Fact]
    public void An_id_of_a_prefix_in_the_one_table_is_found_in_its_own_document_alone_a_markdown_bullet_or_a_json_entry()
    {
        using var repository = Repository();
        repository.File("docs/axKit/events.md", "# Events\n\n- EV-3.1 **Plain data.** The first.\n  More of it.\n- EV-3.10 Another.\n");
        repository.File("docs/axKit/security.json", "{\n  \"rules\": [\n    {\n      \"id\": \"SR-1\",\n      \"why\": \"One.\"\n    },\n    { \"id\": \"SR-10\", \"why\": \"Ten.\" }\n  ]\n}\n");
        repository.File("docs/axKit/SPEC.md", "- AX-7.2 The second window.\n- EV-9.9 In a SPEC, where an EV id is not looked for.\n");

        var bullet = TrackingScriptRun.Run(repository, "show.ps1", "-Spec", "EV-3.1");
        Assert.Equal(["docs/axKit/events.md:3: - EV-3.1 **Plain data.** The first.", "docs/axKit/events.md:4:   More of it."], bullet.Printed.ReplaceLineEndings("\n").TrimEnd().Split('\n'));

        var entry = TrackingScriptRun.Run(repository, "show.ps1", "-Spec", "SR-1");
        Assert.Equal(
            ["docs/axKit/security.json:3:     {", "docs/axKit/security.json:4:       \"id\": \"SR-1\",", "docs/axKit/security.json:5:       \"why\": \"One.\"", "docs/axKit/security.json:6:     },"],
            entry.Printed.ReplaceLineEndings("\n").TrimEnd().Split('\n'));
        Assert.Contains("SR-10", TrackingScriptRun.Run(repository, "show.ps1", "-Spec", "SR-10").Printed, StringComparison.Ordinal);

        Assert.Equal(1, TrackingScriptRun.Run(repository, "show.ps1", "-Spec", "EV-9.9").ExitCode);
        Assert.Equal(1, TrackingScriptRun.Run(repository, "show.ps1", "-Spec", "SR-2").ExitCode);
        Assert.Contains("EV\tdocs/axKit/events.md", TrackingScriptRun.Run(repository, "show.ps1", "-Prefixes").Printed, StringComparison.Ordinal);
    }

    [Fact]
    public void A_heading_gives_its_section_through_the_deeper_ones_and_chosen_lines_come_whole()
    {
        using var repository = Repository();

        var section = TrackingScriptRun.Run(repository, "show.ps1", "-Heading", "docs/notes.md", "first");
        var lines = section.Printed.ReplaceLineEndings("\n").TrimEnd().Split('\n');
        Assert.Equal("docs/notes.md:3: ## First", lines[0]);
        Assert.Equal("docs/notes.md:9: Two.", lines[^1]);

        var chosen = TrackingScriptRun.Run(repository, "show.ps1", "-Lines", "docs/notes.md", "1,11-13");
        Assert.Equal(
            ["docs/notes.md:1: # Notes", "docs/notes.md:11: ## Second", "docs/notes.md:12: ", "docs/notes.md:13: Three."],
            chosen.Printed.ReplaceLineEndings("\n").TrimEnd().Split('\n'));

        var outside = TrackingScriptRun.Run(repository, "show.ps1", "-Lines", "docs/notes.md", "99");
        Assert.Equal(1, outside.ExitCode);
        Assert.Contains("show: 99 is outside docs/notes.md, which has 13 lines.", outside.Printed, StringComparison.Ordinal);
    }

    [Fact]
    public void An_entry_is_the_line_that_holds_the_words_or_the_object_spread_over_lines_that_holds_them()
    {
        using var repository = Repository();

        var oneLine = TrackingScriptRun.Run(repository, "show.ps1", "-Entry", "docs/data.json", "alpha");
        Assert.Equal(["docs/data.json:3:     {\"id\": \"a\", \"what\": \"alpha\"},"], oneLine.Printed.ReplaceLineEndings("\n").TrimEnd().Split('\n'));

        var spread = TrackingScriptRun.Run(repository, "show.ps1", "-Entry", "docs/data.json", "beta");
        Assert.Equal(
            ["docs/data.json:4:     {", "docs/data.json:5:       \"id\": \"b\",", "docs/data.json:6:       \"what\": \"beta\"", "docs/data.json:7:     }"],
            spread.Printed.ReplaceLineEndings("\n").TrimEnd().Split('\n'));

        var none = TrackingScriptRun.Run(repository, "show.ps1", "-Entry", "docs/data.json", "gamma");
        Assert.Equal(1, none.ExitCode);
        Assert.Contains("show: no entry of docs/data.json holds 'gamma'.", none.Printed, StringComparison.Ordinal);
    }
}
