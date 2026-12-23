using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// <c>tools/inventory.ps1</c>, on one small app of the test's own (<c>-Alone</c>: it reads the files and runs no other
/// tool): the counts of the app's rule 2 are read from its files, each control the app makes is named with its place,
/// its component, what the app adds and the reason of the built-by-hand list, and the controls are counted, on a
/// component and not (docs/axKit/inventory.md, rule 2 and question 47a). A window type the file does not define stops
/// the check.
/// </summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "shared-tool")]
public sealed class InventoryScriptTests
{
    private const string Components = """
        {
          "components": [
            { "id": "list", "title": "List", "class": "AxKitList", "file": "src/AxKit.Forms/Shared.cs" },
            { "id": "field", "title": "Field", "class": "AxKitTextBox", "file": "src/AxKit.Forms/Shared.cs" }
          ],
          "window types": [ { "id": "navigator", "title": "The navigator", "class": "ItemForm", "file": "src/AxKit.Forms/Shared.cs", "panes": ["list", "field"] } ],
          "apps": [ { "app": "axFoo", "window": "FooForm", "type": "navigator", "to be": "navigator", "note": "" } ],
          "built by hand": [ { "file": "AxFoo/FooForm.cs", "line": "private readonly Panel _surface = new();", "why": "The surface is drawn on." } ]
        }
        """;

    private const string Commands = """
        { "apps": [ { "app": "axFoo", "commands": [
          { "label": "Run", "menu": "Actions", "key": "ctrl+r", "mark": "act" },
          { "label": "Read", "menu": "Actions", "key": "", "mark": "read" } ] } ] }
        """;

    private const string Goals = """
        { "goals": [ { "script": "tests/scripts/axFoo/01-first.txt" }, { "script": "tests/scripts/axFoo/01-first.txt" }, { "script": "tests/scripts/axBar/01-other.txt" } ] }
        """;

    private const string Graph = """
        { "nodes": [ { "id": "outside", "app": "", "place": "" }, { "id": "axFoo.list|none", "app": "axFoo", "place": "axFoo.list" } ] }
        """;

    private const string Shared = """
        public class AxKitList : ListBox { }
        public class AxKitTextBox : TextBox { }
        """;

    private const string Form = """
        internal sealed class FooForm
        {
            private readonly Panel _surface = new();
            private readonly AxKitList _extra = new();
            // private readonly Label _noted = new();
            void Build() { Controls.Add(_surface); }
        }

        internal sealed class Mine : AxKitList { }
        """;

    private const string Settings = """
        public sealed class FooSettings
        {
            public bool One { get; set; }
            public string Two { get; set; } = "";
            public int Computed => 3;
        }
        """;

    private const string Tests = """
        public sealed class FooTests
        {
            [Fact] public void A() { }
            [Fact] public void B() { }
            [Theory] [InlineData(1)] [InlineData(2)] public void C(int n) { }
        }
        """;

    private static string[] Page(string components)
    {
        using var repository = TrackingScriptRun.Repository("inventory-script", "inventory.ps1", "ordinal.ps1");
        repository.File("docs/axKit/components.json", components);
        repository.File("docs/axKit/window-commands.json", Commands);
        repository.File("docs/axKit/goal-counts.json", Goals);
        repository.File("docs/axKit/workflow-graph.json", Graph);
        repository.File("src/AxKit.Forms/Shared.cs", Shared);
        repository.File("src/AxFoo/FooForm.cs", Form);
        repository.File("src/AxFoo.Core/FooSettings.cs", Settings);
        repository.File("tests/AxFoo.Tests/FooTests.cs", Tests);
        repository.File("tests/scripts/axFoo/01-first.txt", "# Goal: Run\nkeys down\n");
        repository.File("docs/axFoo/SPEC.md", "# Spec\n");

        var result = TrackingScriptRun.Run(repository, "inventory.ps1", "-App", "axFoo", "-Alone");
        Assert.True(result.ExitCode == 0, result.Printed + result.Error);
        return [.. result.Printed.ReplaceLineEndings("\n").Split('\n').Select(line => line.TrimEnd())];
    }

    [Fact]
    public void The_counts_are_read_from_the_files_of_the_app()
    {
        var page = Page(Components);
        Assert.Contains("- Scripts 1 (files of tests/scripts/axFoo), goals 2 (docs/axKit/goal-counts.json).", page);
        Assert.Contains("- Commands 2: read 1, open 0, change 0, act 1 (docs/axKit/window-commands.json).", page);
        Assert.Contains("- Keys: 1 commands with a key, 1 distinct keys (docs/axKit/window-commands.json).", page);
        Assert.Contains(page, line => line.StartsWith("- Tests 3 in 1 classes", StringComparison.Ordinal));
        Assert.Contains(page, line => line.StartsWith("- Settings 2 ", StringComparison.Ordinal));
        Assert.Contains("- Documents 1 (docs/axFoo): SPEC.md.", page);
    }

    [Fact]
    public void Each_control_the_app_makes_is_named_with_its_component_what_it_adds_and_the_reason_of_the_list()
    {
        var page = Page(Components);
        Assert.Contains(page, line => line.StartsWith("- list = AxKitList, on the component (navigator); places: list.", StringComparison.Ordinal));
        Assert.Contains(page, line => line.StartsWith("- field = AxKitTextBox, on the component (navigator); places: no place of that name.", StringComparison.Ordinal));
        Assert.Contains(page, line => line.StartsWith("- Panel x1 (first src/AxFoo/FooForm.cs:3): no component; the app adds: nothing of its own seen; in the built-by-hand list: The surface is drawn on", StringComparison.Ordinal));
        Assert.Contains(page, line => line.StartsWith("- AxKitList x1 (first src/AxFoo/FooForm.cs:4): component list; the app adds: nothing of its own seen.", StringComparison.Ordinal));
        Assert.Contains(page, line => line.StartsWith("- AxKitList x1 (first src/AxFoo/FooForm.cs:9): component list; the app adds: derives Mine.", StringComparison.Ordinal));
        Assert.Contains(page, line => line.StartsWith("- Controls.Add x1", StringComparison.Ordinal));
        Assert.DoesNotContain(page, line => line.StartsWith("- Label", StringComparison.Ordinal));
    }

    [Fact]
    public void The_controls_are_counted_on_a_component_and_not()
    {
        var page = Page(Components);
        Assert.Contains("47a, axFoo: 6 controls, 4 on a component, 2 not.", page);
    }

    [Fact]
    public void A_window_type_the_file_does_not_define_stops_the_check()
    {
        using var repository = TrackingScriptRun.Repository("inventory-script", "inventory.ps1", "ordinal.ps1");
        repository.File("docs/axKit/components.json", Components.Replace("\"type\": \"navigator\"", "\"type\": \"navigatr\"", StringComparison.Ordinal));
        repository.File("docs/axKit/window-commands.json", Commands);
        repository.File("docs/axKit/goal-counts.json", Goals);
        repository.File("docs/axKit/workflow-graph.json", Graph);
        repository.File("src/AxKit.Forms/Shared.cs", Shared);
        repository.File("src/AxFoo/FooForm.cs", Form);

        var result = TrackingScriptRun.Run(repository, "inventory.ps1", "-Check", "-Alone");
        Assert.Equal(1, result.ExitCode);
        Assert.Contains("axFoo: axFoo names the window type 'navigatr', which components.json does not define.", result.Printed, StringComparison.Ordinal);
    }
}
