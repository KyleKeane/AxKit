using System.Text.RegularExpressions;
using AxKit.Core;

namespace AxKit.Tests;

/// <summary>
/// Every app of the bundle (<see cref="Dispatch.Apps"/>) has its places in the repository (docs/axKit/SPEC.md 5.3 M1,
/// docs/axKit/adding-an-app.md): its folders, its three documents, its notes, its icon, its place in the issue forms,
/// the pages, the map and the spec, and its call in the program. Read off the files, so that a new app that is
/// missing somewhere fails here rather than at its release. The installer, the icon script and run.ps1 read
/// <see cref="Dispatch.Apps"/> itself (docs/axKit/app-kit.md AK-4.1), so they have no place to miss;
/// tools/new-app.ps1 writes the places it can.
/// </summary>
[Trait("Holds", "modularity")]
[Trait("Holds", "documents")]
public sealed class InventoryTests
{
    /// <summary>axDown's pure code and tests live in AxKit.Core and AxKit.Tests (docs/axDown/SPEC.md §6).</summary>
    private static readonly IReadOnlySet<string> WithoutOwnCore = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "axDown" };

    [Fact]
    public void Every_app_has_its_places()
    {
        var root = SourceTexts.RepositoryRoot();
        var missing = new List<string>();
        void Expect(string app, bool present, string place)
        {
            if (!present)
            {
                missing.Add($"{app}: {place}");
            }
        }

        var texts = new Dictionary<string, string>();
        string Text(string relative) => texts.TryGetValue(relative, out var text) ? text : texts[relative] = File.ReadAllText(Path.Combine(root, relative));

        foreach (var app in Dispatch.Apps)
        {
            // The code's places by the project name, the texts by the name as shown (Dispatch.App).
            var name = app.Project;
            var shown = app.Name;
            Expect(name, Directory.Exists(Path.Combine(root, "src", name)), "src folder");
            Expect(name, File.Exists(Path.Combine(root, "src", name, "CLAUDE.md")), "src notes (CLAUDE.md)");
            Expect(name, File.Exists(Path.Combine(root, "src", name, "HelpText.cs")), "HelpText.cs");
            Expect(name, File.Exists(Path.Combine(root, "src", name, $"{name}Keys.cs")), "the key table");
            if (!WithoutOwnCore.Contains(name))
            {
                Expect(name, Directory.Exists(Path.Combine(root, "src", $"{name}.Core")), "Core project");
                Expect(name, File.Exists(Path.Combine(root, "src", $"{name}.Core", "CLAUDE.md")), "Core notes (CLAUDE.md)");
                Expect(name, Directory.Exists(Path.Combine(root, "tests", $"{name}.Tests")), "test project");
            }

            // The documents' folder carries the app's spoken name (AX-5.1, 5.6.0): docs/axDown.
            foreach (var document in new[] { "SPEC.md", "user-guide.md", "nvda-test-plan.md" })
            {
                Expect(name, File.Exists(Path.Combine(root, "docs", shown, document)), $"docs/{shown}/{document}");
            }

            Expect(name, File.Exists(Path.Combine(root, "src", "AxKit", $"{name}.ico")), "icon in src/AxKit");
            Expect(name, Text("src/AxKit/Program.cs").Contains($"{name}App.Run", StringComparison.Ordinal), "Program.cs's call");
            Expect(name, Text("src/AxKit/AxKit.csproj").Contains(shown, StringComparison.Ordinal), "AxKit.csproj's description");
            Expect(name, Text("docs/axKit/apps.md").Contains($"### {shown}", StringComparison.Ordinal), "docs/axKit/apps.md, the generated list of the apps (run tools/apps-page.ps1)");
            Expect(name, Text("README.md").Contains($"**{app.Title}**", StringComparison.Ordinal), "README.md, by its title (AX-11.2)");
            Expect(name, Text("docs/axKit/README.md").Contains($"**{app.Title}**", StringComparison.Ordinal), "docs/axKit/README.md, by its title (AX-11.2)");
            Expect(name, SpecEntries(Text("docs/axKit/SPEC.md")).Contains(shown), "docs/axKit/SPEC.md section 3, its entry");
            Expect(name, Regex.IsMatch(SpecAppsSection(Text("docs/axKit/SPEC.md")), $"`AxKit\\.exe {Regex.Escape(app.Verb)}[ `]"), "docs/axKit/SPEC.md section 3, its verb in its entry");
            Expect(name, Text(".github/ISSUE_TEMPLATE/bug.yml").Contains($"- {shown}", StringComparison.Ordinal), "the bug form's choices");
            Expect(name, Text(".github/ISSUE_TEMPLATE/idea.yml").Contains($"- {shown}", StringComparison.Ordinal), "the idea form's choices");
            Expect(name, Text("CHANGELOG.md").Contains($"{shown}:", StringComparison.Ordinal), "a CHANGELOG.md bullet");
        }

        Assert.True(missing.Count == 0, "Missing: " + string.Join("; ", missing));
    }

    /// <summary>
    /// Section 3 of the bundle SPEC keeps no entry of an app that left the bundle: every entry is an app of
    /// <see cref="Dispatch.Apps"/>, and every verb an entry starts (<c>AxKit.exe &lt;verb&gt;</c>) is an app's or a
    /// former one's (<see cref="Dispatch.Former"/>, AX-1.1a). With <see cref="Every_app_has_its_places"/> the entries
    /// and the apps are held both ways. The SPEC's other places that listed every app (AX-1.1's verbs among them, which
    /// kept <c>git</c> after that app left, the audit of 2026-12-23) now point to docs/axKit/apps.md, and this does not
    /// read them.
    /// </summary>
    [Fact]
    public void The_SPEC_entries_name_only_apps_of_the_bundle()
    {
        var spec = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "docs", "axKit", "SPEC.md"));
        var names = Dispatch.Apps.Select(app => app.Name).ToHashSet(StringComparer.Ordinal);
        var strangers = SpecEntries(spec).Where(entry => !names.Contains(entry)).ToList();
        Assert.True(strangers.Count == 0, "docs/axKit/SPEC.md section 3 has an entry for an app Dispatch.Apps does not have: " + string.Join(", ", strangers));
        var verbs = Dispatch.Apps.Select(app => app.Verb).Concat(Dispatch.Former.Select(former => former.Verb)).ToHashSet(StringComparer.Ordinal);
        var unknown = Regex.Matches(SpecAppsSection(spec), @"`AxKit\.exe ([a-z]+)").Select(match => match.Groups[1].Value).Where(verb => !verbs.Contains(verb)).ToList();
        Assert.True(unknown.Count == 0, "docs/axKit/SPEC.md section 3 starts a verb neither Dispatch.Apps nor Dispatch.Former has: " + string.Join(", ", unknown));
    }

    /// <summary>Section 3 of the bundle SPEC, "The apps", from its heading to the next section's.</summary>
    private static string SpecAppsSection(string spec)
    {
        var start = spec.IndexOf("\n## 3. ", StringComparison.Ordinal);
        var end = start < 0 ? -1 : spec.IndexOf("\n## 4. ", start, StringComparison.Ordinal);
        Assert.True(start >= 0 && end > start, "docs/axKit/SPEC.md has no section 3 followed by a section 4.");
        return spec[start..end];
    }

    /// <summary>The names of section 3's entries, one bullet an app: "- **axDown**: ..." or "- **axMCP** (an access layer ...".</summary>
    private static IReadOnlySet<string> SpecEntries(string spec) =>
        Regex.Matches(SpecAppsSection(spec), @"(?m)^- \*\*(ax\w+)").Select(match => match.Groups[1].Value).ToHashSet(StringComparer.Ordinal);

    /// <summary>
    /// An app's Start menu entry has one name, <see cref="App.StartMenuName"/>, which axStart leaves out of its
    /// list beside the app's own row (docs/axStart/SPEC.md AS-2.1). The installer and the Store's manifest write the
    /// words themselves, from the title: when either changes them, this fails, and the property changes with it.
    /// </summary>
    [Fact]
    public void The_Start_menu_name_of_an_app_is_the_one_the_installer_and_the_Store_manifest_write()
    {
        var root = SourceTexts.RepositoryRoot();
        Assert.Contains("\"axKit $($app.Title).lnk\"", File.ReadAllText(Path.Combine(root, "install.ps1")), StringComparison.Ordinal);
        Assert.Contains("\"axKit $($app.title)\"", File.ReadAllText(Path.Combine(root, "tools", "make-manifest.ps1")), StringComparison.Ordinal);
        var file = Dispatch.Apps.Single(app => app.Verb == Dispatch.AxFile);
        Assert.Equal("axKit axFile", file.StartMenuName);
        var layer = Dispatch.Apps.First(app => app.IsAccessLayer);
        Assert.Equal($"axKit {layer.Title}", layer.StartMenuName);
    }
}
