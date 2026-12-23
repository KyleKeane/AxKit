using System.Text.Json;
using System.Text.RegularExpressions;
using AxKit.Core;
using AxKit.Core.Events;

namespace AxKit.Tests;

/// <summary>
/// The framework's file against the sources (docs/axKit/framework.md FW-6.1, FW-7.1, FW-7.3): every app of the bundle
/// is in docs/axKit/components.json once, on the window type <c>Dispatch.Apps</c> gives it; an app's window is the
/// class the file names and derives from its type's class, so a window of an app's own on the bare window base fails
/// here, and so does a second window class the file does not name (AX-7.2: an app has one window); and what the file
/// names (kinds of event, families of keys) exists.
/// </summary>
[Trait("Holds", "modularity")]
[Trait("Holds", "one-window")]
public sealed class ComponentsTests
{
    /// <summary>
    /// An app's row. <see cref="SecondWindow"/> and <see cref="SecondType"/> are empty but for an app that has a
    /// second whole window of another bundle type, each a start of its own (axTemplate's launcher beside its
    /// browser, docs/axTemplate/SPEC.md TP-D8 and TP-8.1, the maintainer's answer): the file names it, so that a
    /// second window class is still never there by accident.
    /// </summary>
    private sealed record AppRow(string App, string Window, string Type, string SecondWindow, string SecondType);

    private static JsonDocument File() =>
        JsonDocument.Parse(System.IO.File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "docs", "axKit", "components.json")));

    private static List<AppRow> Apps(JsonDocument document) =>
        [.. document.RootElement.GetProperty("apps").EnumerateArray().Select(app => new AppRow(
            app.GetProperty("app").GetString()!, app.GetProperty("window").GetString()!,
            app.GetProperty("type").GetString()!,
            app.TryGetProperty("second window", out var second) ? second.GetString()! : string.Empty,
            app.TryGetProperty("second type", out var secondType) ? secondType.GetString()! : string.Empty))];

    /// <summary>
    /// The classes an app's window of a type may derive from: the type's class, and for a type whose window can stand
    /// over a program in a console the class that adds the program to it ("with a program": the conversation window's
    /// <c>ConsoleForm</c> over <c>ConversationForm</c>, FW-4.1).
    /// </summary>
    private static Dictionary<string, string[]> TypeClasses(JsonDocument document) =>
        document.RootElement.GetProperty("window types").EnumerateArray()
            .ToDictionary(type => type.GetProperty("id").GetString()!, type => type.TryGetProperty("with a program", out var program)
                ? new[] { type.GetProperty("class").GetString()!, program.GetString()! }
                : [type.GetProperty("class").GetString()!]);

    /// <summary>Every "class X : Base" of an app's project, by class name; the shared projects (AxKit, AxKit.Core, AxKit.Forms) are not apps.</summary>
    private static Dictionary<string, string> WindowClassesOf(string project)
    {
        var found = new Dictionary<string, string>(StringComparer.Ordinal);
        var folder = Path.Combine(SourceTexts.RepositoryRoot(), "src", project);
        foreach (var file in Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar, StringComparison.Ordinal)
                && !file.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar, StringComparison.Ordinal)))
        {
            foreach (Match match in Regex.Matches(System.IO.File.ReadAllText(file), @"class (\w+) : (AxKitForm|ConversationForm|ConsoleForm|TextEditorForm|ItemForm|HotkeyForm|Form)\b"))
            {
                found[match.Groups[1].Value] = match.Groups[2].Value;
            }
        }

        return found;
    }

    [Fact]
    public void Every_app_of_the_bundle_is_in_the_file_once()
    {
        using var document = File();
        var file = Apps(document).Select(app => app.App).ToList();
        Assert.Equal(file.Count, file.Distinct(StringComparer.Ordinal).Count());
        Assert.Equal(Dispatch.Apps.Select(app => app.Name).Order(StringComparer.Ordinal), file.Order(StringComparer.Ordinal));
    }

    /// <summary>
    /// The sound of a window opening says the window's type (docs/axKit/SPEC.md AX-7.11a), and a start plays it before
    /// the window is made, from <c>Dispatch.Apps</c>: each app's <see cref="App.Window"/> is the type the file gives it,
    /// and the types of the file are the values of <see cref="WindowType"/>, by their names in small letters.
    /// </summary>
    [Fact]
    public void An_apps_window_type_in_Dispatch_is_the_files()
    {
        using var document = File();
        Assert.Equal(
            TypeClasses(document).Keys.Order(StringComparer.Ordinal),
            Enum.GetNames<WindowType>().Select(name => name.ToLowerInvariant()).Order(StringComparer.Ordinal));
        foreach (var row in Apps(document))
        {
            var app = Dispatch.ByName(row.App)!;
            Assert.True(app.Window?.ToString().ToLowerInvariant() == row.Type,
                $"{row.App}: Dispatch.Apps gives its window the type {app.Window?.ToString() ?? "none"}, docs/axKit/components.json gives {row.Type}.");
        }
    }

    [Fact]
    public void An_apps_window_is_the_class_the_file_names_and_derives_from_its_types_class()
    {
        using var document = File();
        var types = TypeClasses(document);
        var problems = new List<string>();
        foreach (var row in Apps(document))
        {
            var project = Dispatch.Apps.First(app => app.Name == row.App).Project;
            var windows = WindowClassesOf(project);
            if (row.Window.Length == 0)
            {
                // An app with no window class of its own (the editors): it must have none.
                if (windows.Count > 0)
                {
                    problems.Add($"{row.App}: the file names no window, and {project} declares {string.Join(", ", windows.Keys)}.");
                }

                continue;
            }

            if (!windows.TryGetValue(row.Window, out var derivesFrom))
            {
                problems.Add($"{row.App}: {project} declares no window class {row.Window}.");
                continue;
            }

            if (!types.TryGetValue(row.Type, out var wanted))
            {
                problems.Add($"{row.App}: the file gives it the type '{row.Type}', which is no window type of the file.");
                continue;
            }

            if (!wanted.Contains(derivesFrom))
            {
                problems.Add($"{row.App}: {row.Window} derives from {derivesFrom}; the file says the type {row.Type}, {string.Join(" or ", wanted)}.");
            }

            // A second window the file names: a class of the app's, on its own type's class, never on the bare base.
            if (row.SecondWindow.Length > 0)
            {
                if (!windows.TryGetValue(row.SecondWindow, out var secondFrom))
                {
                    problems.Add($"{row.App}: {project} declares no window class {row.SecondWindow}, the file's second window.");
                }
                else if (!types.TryGetValue(row.SecondType, out var secondWanted) || !secondWanted.Contains(secondFrom))
                {
                    problems.Add($"{row.App}: the second window {row.SecondWindow} derives from {secondFrom}; the file says the type {row.SecondType}.");
                }
            }

            foreach (var other in windows.Where(window => window.Key != row.Window && window.Key != row.SecondWindow))
            {
                problems.Add($"{row.App}: a window class the file does not name, {other.Key} : {other.Value}; an app has one window (AX-7.2), or a second one of a bundle type that the file names.");
            }
        }

        Assert.True(problems.Count == 0, "docs/axKit/components.json and the sources differ: " + string.Join(" ", problems));
    }

    /// <summary>
    /// FW-7.1: no app has a window of its own, on the bare window base. Every app of the file, a new one too, is on a
    /// window type of the file (and so of <c>Dispatch.Apps</c>, above), and the class its window derives from is that
    /// type's (above): a window on <c>AxKitForm</c> alone is never one of them.
    /// </summary>
    [Fact]
    public void No_app_has_a_window_of_its_own()
    {
        using var document = File();
        var types = TypeClasses(document);
        var off = Apps(document).Where(app => !types.ContainsKey(app.Type)).Select(app => $"{app.App} ({(app.Type.Length == 0 ? "no type" : app.Type)})").ToList();
        Assert.True(off.Count == 0, "An app is on no window type of the file: " + string.Join(", ", off));
        Assert.DoesNotContain("AxKitForm", types.Values.SelectMany(classes => classes));
    }

    /// <summary>
    /// FW-7.4, AX-7.11: an entry is raised by the component the focus entered, never by a window. So the four kinds
    /// are named only where they are defined, in the components, and in the one place of the window base that
    /// plays them. An app's file that names one fails here: the app gets the sound by using the component.
    /// </summary>
    [Fact]
    public void Only_the_components_raise_an_entry()
    {
        string[] allowed =
        [
            "AxKit.Core/Events/EventKind.cs", "AxKit.Core/Events/EventPresenter.cs",
            "AxKit.Forms/AxKitList.cs", "AxKit.Forms/AxKitTextBox.cs", "AxKit.Forms/FormControls.cs", "AxKit.Forms/ControlArea.cs",
            "AxKit.Forms/AxKitForm.Theme.cs",
        ];
        var source = Path.Combine(SourceTexts.RepositoryRoot(), "src");
        var elsewhere = Directory.GetFiles(source, "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar, StringComparison.Ordinal)
                && !file.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            .Where(file => Regex.IsMatch(System.IO.File.ReadAllText(file), @"EventKind\.(Form|List|Field|Text)Entered\b"))
            .Select(file => Path.GetRelativePath(source, file).Replace('\\', '/'))
            .Where(file => !allowed.Contains(file))
            .ToList();
        Assert.True(elsewhere.Count == 0, "An entry event is named outside the components: " + string.Join(", ", elsewhere));
    }

    /// <summary>The controls of Windows Forms a window could be built of by hand; the components are made of them in <c>src/AxKit.Forms</c>, and there alone.</summary>
    private const string BareControls =
        "Control|UserControl|ContainerControl|ScrollableControl|TextBox|RichTextBox|MaskedTextBox|ListBox|CheckedListBox|ListView|TreeView|ComboBox|CheckBox|RadioButton|"
        + "Button|Label|LinkLabel|Panel|GroupBox|TableLayoutPanel|FlowLayoutPanel|SplitContainer|TabControl|NumericUpDown|DateTimePicker|MonthCalendar|TrackBar|ProgressBar|"
        + "PictureBox|DataGridView|PropertyGrid|WebBrowser";

    /// <summary>
    /// The places of a source text where a window is built by hand, each as its line: a control of Windows Forms
    /// constructed, a class derived from one, and a control put into a window (<c>Controls.Add</c>). Comment lines
    /// are passed over: the notes may name a control.
    /// </summary>
    internal static List<string> BuiltByHand(string text)
    {
        var found = new List<string>();
        foreach (var line in text.ReplaceLineEndings("\n").Split('\n').Select(line => line.Trim()).Where(line => !line.StartsWith("//", StringComparison.Ordinal)))
        {
            if (Regex.IsMatch(line, $@"\bnew\s+(?:System\.Windows\.Forms\.)?(?:{BareControls})\s*[({{]")
                || Regex.IsMatch(line, $@"\b(?:{BareControls})\??\s+\w+\s*=\s*new\s*[({{]")
                || Regex.IsMatch(line, $@"\b(?:class|record)\s+\w+(?:\([^)]*\))?\s*:\s*(?:[\w.<>]+\s*,\s*)*(?:System\.Windows\.Forms\.)?(?:{BareControls})\b")
                || Regex.IsMatch(line, @"\bControls\.(?:Add|AddRange|Insert)\("))
            {
                found.Add(line);
            }
        }

        return found;
    }

    /// <summary>
    /// FW-7.2, for every component and not for lists alone (the maintainer, 2026-12-19: a fixed set of components,
    /// held by code): no app builds a control of Windows Forms itself, derives a class from one or puts one into its
    /// window. An app's window is composed of the components of <c>src/AxKit.Forms</c>; what an app needs that no
    /// component gives is built into a component. A line here is a decision to take with the maintainer, not a line
    /// to add; the one that stands is to go with the component library (docs/axKit/plan.md).
    /// </summary>
    [Fact]
    public void No_app_builds_a_control_itself()
    {
        // What stood on 2026-12-19, when the check was written, is the member "built by hand" of components.json (each
        // entry with its reason; each goes with the component library), where tools/health.ps1 counts it.
        using var document = File();
        (string File, string Line)[] allowed =
        [.. document.RootElement.GetProperty("built by hand").EnumerateArray()
            .Select(entry => (entry.GetProperty("file").GetString()!, entry.GetProperty("line").GetString()!))];
        Assert.Empty(document.RootElement.GetProperty("built by hand").EnumerateArray()
            .Where(entry => string.IsNullOrWhiteSpace(entry.GetProperty("why").GetString()))
            .Select(entry => entry.GetProperty("file").GetString() + ": no reason given"));
        var source = Path.Combine(SourceTexts.RepositoryRoot(), "src");
        var seen = new List<(string File, string Line)>();
        foreach (var project in Directory.GetDirectories(source).Select(Path.GetFileName).OfType<string>()
            .Where(name => name != "AxKit" && !name.StartsWith("AxKit.", StringComparison.Ordinal) && !name.EndsWith(".Core", StringComparison.Ordinal)))
        {
            foreach (var file in Directory.GetFiles(Path.Combine(source, project), "*.cs", SearchOption.AllDirectories)
                .Where(file => !file.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar, StringComparison.Ordinal)
                    && !file.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar, StringComparison.Ordinal)))
            {
                var name = Path.GetRelativePath(source, file).Replace('\\', '/');
                seen.AddRange(BuiltByHand(System.IO.File.ReadAllText(file)).Select(line => (name, line)));
            }
        }

        var unheld = seen.Where(entry => !allowed.Contains(entry)).Select(entry => $"{entry.File}: {entry.Line}").ToList();
        Assert.True(unheld.Count == 0, "An app builds a control itself; use a component of src/AxKit.Forms, or build what is missing into one (docs/axKit/framework.md FW-7.2):\n" + string.Join("\n", unheld));
        Assert.Empty(allowed.Where(entry => !seen.Contains(entry)).Select(entry => $"{entry.File}: {entry.Line} (listed, and no longer there: take the line out)"));
    }

    /// <summary>The check above finds what it is for, and passes over what it is not: a fault planted in a text.</summary>
    [Theory]
    [InlineData("var box = new TextBox { Multiline = true };", true)]
    [InlineData("private readonly ListView _rows = new();", true)]
    [InlineData("ListView rows = new();", true)]
    [InlineData("Panel side = new() { Dock = DockStyle.Left };", true)]
    [InlineData("internal sealed class Meter : Control", true)]
    [InlineData("internal sealed class Pane(string name) : Disposable, System.Windows.Forms.UserControl", true)]
    [InlineData("Controls.Add(_mine);", true)]
    [InlineData("_area.Controls.AddRange(rows);", true)]
    [InlineData("// a TextBox would do: new TextBox()", false)]
    [InlineData("var list = new AxKitList { AccessibleName = name };", false)]
    [InlineData("var form = new FormControls(this);", false)]
    [InlineData("if (keys.HasFlag(Keys.Control))", false)]
    [InlineData("var label = entry.Label;", false)]
    [InlineData("internal sealed class FileForm : ItemForm", false)]
    public void A_control_built_by_hand_is_found_and_a_component_is_not(string line, bool found) =>
        Assert.Equal(found, BuiltByHand(line).Count == 1);

    /// <summary>
    /// Every component and every window type has a host: the app whose window scripts check the shared piece itself
    /// (<c>tools/components.ps1</c> prints it). The host is an app of <c>Dispatch.Apps</c> with window scripts under
    /// <c>tests/scripts</c>.
    /// </summary>
    [Fact]
    public void Every_component_and_window_type_names_a_host_that_has_window_scripts()
    {
        using var document = File();
        var scripts = Path.Combine(SourceTexts.RepositoryRoot(), "tests", "scripts");
        var problems = new List<string>();
        foreach (var kind in new[] { "components", "window types" })
        {
            foreach (var entry in document.RootElement.GetProperty(kind).EnumerateArray())
            {
                var id = entry.GetProperty("id").GetString();
                var host = entry.TryGetProperty("host", out var named) ? named.GetString() ?? string.Empty : string.Empty;
                if (host.Length == 0)
                {
                    problems.Add($"{kind} '{id}' names no host.");
                }
                else if (!Dispatch.Apps.Any(app => app.Name == host))
                {
                    problems.Add($"{kind} '{id}': the host '{host}' is no app of Dispatch.Apps.");
                }
                else if (!Directory.Exists(Path.Combine(scripts, host)) || Directory.GetFiles(Path.Combine(scripts, host)).Length == 0)
                {
                    problems.Add($"{kind} '{id}': the host '{host}' has no window scripts under tests/scripts/{host}.");
                }
            }
        }

        Assert.True(problems.Count == 0, "docs/axKit/components.json: " + string.Join(" ", problems));
    }

    [Fact]
    public void What_the_file_names_exists()
    {
        using var document = File();
        var root = SourceTexts.RepositoryRoot();
        using var keys = JsonDocument.Parse(System.IO.File.ReadAllText(Path.Combine(root, "docs", "axKit", "key-families.json")));
        var families = keys.RootElement.GetProperty("families").EnumerateArray().Select(family => family.GetProperty("id").GetString()).ToHashSet();
        foreach (var component in document.RootElement.GetProperty("components").EnumerateArray())
        {
            var id = component.GetProperty("id").GetString();
            var entries = component.GetProperty("entry events").EnumerateArray().Select(kind => kind.GetString()!).ToList();
            Assert.True(entries.Count > 0, $"The component '{id}' names no entry event (FW-3.8).");
            foreach (var entry in entries)
            {
                Assert.True(EventPresenter.Of(entry) is not null, $"The component '{id}' names the kind of event '{entry}', which EventKind does not have.");
                Assert.True(EventPresenter.SoundsOf(EventPresenter.Of(entry)!.Value).Count == 1, $"The component '{id}': its entry event '{entry}' has no one sound.");
            }
            foreach (var family in component.GetProperty("keys").EnumerateArray().Select(key => key.GetString()))
            {
                Assert.True(families.Contains(family), $"The component '{id}' names the family of keys '{family}', which docs/axKit/key-families.json does not have.");
            }
        }
    }
}
