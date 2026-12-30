using System.Reflection;
using AxKit.Core;
using AxKit.Forms;

namespace AxKit.Tests;

/// <summary>
/// A settings file is named after its app (docs/axKit/SPEC.md AX-5.1), and the name comes from the one table,
/// <see cref="Dispatch.Apps"/>: the <c>DefaultPath</c> of every settings class of an app's <c>.Core</c> project is
/// <see cref="AppPaths.SettingsFile"/> of that app's name, and each editor's row (<see cref="EditorApp"/>) names its
/// own app for the window, the settings file and the log. Every app is held by one or the other, so that none is
/// passed over. Since the consolidation of 2026-12-30 each class reads the name from the table by its verb's
/// constant: a line copied from another app's class with the constant left as it was would write that app's file.
/// </summary>
[Trait("Holds", "user-data")]
public sealed class SettingsPathTests
{
    /// <summary>The editors' rows, each with its project: their settings class is the shared <c>EditorSettings</c>, which has no path of its own.</summary>
    private static readonly (string Project, EditorApp Row)[] Editors =
    [
        ("AxDown", AxDown.AxDownApp.App),
        ("AxJSON", AxJSON.AxJSONApp.App),
        ("AxPreview", AxPreview.AxPreviewApp.App),
    ];

    /// <summary>Why a path is not the app's settings file, or null.</summary>
    private static string? Problem(App app, string holder, string path) =>
        string.Equals(path, AppPaths.SettingsFile(app.Name), StringComparison.Ordinal)
            ? null
            : $"{holder}: its settings file is {Path.GetFileName(path)}, not {app.Name}'s, {Path.GetFileName(AppPaths.SettingsFile(app.Name))}";

    /// <summary>
    /// The settings paths an app's code gives, each with the class or row that gives it: the public static
    /// <c>DefaultPath</c> of each class of its <c>.Core</c> project (an app without that project has none), and the
    /// file of its editor's row.
    /// </summary>
    private static List<(string Holder, string Path)> SettingsPaths(App app)
    {
        var found = new List<(string Holder, string Path)>();
        Assembly? core;
        try
        {
            core = Assembly.Load(new AssemblyName(app.Project + ".Core"));
        }
        catch (FileNotFoundException)
        {
            core = null;
        }

        foreach (var type in core?.GetExportedTypes() ?? [])
        {
            var property = type.GetProperty("DefaultPath", BindingFlags.Public | BindingFlags.Static);
            if (type.IsClass && property?.PropertyType == typeof(string))
            {
                found.Add((type.Name, (string)property.GetValue(null)!));
            }
        }

        foreach (var (project, row) in Editors.Where(editor => editor.Project == app.Project))
        {
            found.Add(($"{project}App.App", AppPaths.SettingsFile(row.SettingsName)));
        }

        return found;
    }

    [Fact]
    public void Every_apps_settings_file_is_named_after_its_own_row_of_the_apps()
    {
        var problems = new List<string>();
        var held = new List<string>();
        foreach (var app in Dispatch.Apps)
        {
            foreach (var (holder, path) in SettingsPaths(app))
            {
                held.Add(app.Name);
                if (Problem(app, holder, path) is { } problem)
                {
                    problems.Add(problem);
                }
            }
        }

        Assert.True(problems.Count == 0, string.Join("\n", problems));
        // None passed over: a new app has its settings class in its .Core project, or its row above.
        Assert.Equal(Dispatch.Apps.Select(app => app.Name), held.Distinct());

        // Planted: the app's own file, another app's, and its own name in other capitals.
        var calc = Dispatch.Of(Dispatch.AxCalc);
        Assert.Null(Problem(calc, "CalcSettings", AppPaths.SettingsFile(calc.Name)));
        Assert.NotNull(Problem(calc, "CalcSettings", AppPaths.SettingsFile(Dispatch.Of(Dispatch.AxClip).Name)));
        Assert.NotNull(Problem(calc, "CalcSettings", AppPaths.SettingsFile(calc.Name.ToUpperInvariant())));
    }

    /// <summary>An editor's row names its own app: the window's name, and the name of the settings file and the log.</summary>
    [Fact]
    public void Every_editors_row_names_its_own_app()
    {
        foreach (var (project, row) in Editors)
        {
            var app = Dispatch.Apps.Single(app => app.Project == project);
            Assert.Equal(app.Name, row.Name);
            Assert.Equal(app.Name, row.SettingsName);
            Assert.Equal(app.Verb, row.Verb);
        }
    }
}
