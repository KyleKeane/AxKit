using System.Xml.Linq;

namespace AxKit.Tests;

/// <summary>
/// The project references point one way (docs/axKit/SPEC.md 5.1, M2): the shared projects (<c>AxKit.*</c>) reference
/// nothing of the apps, an app never references another app, and an app's <c>.Core</c> never references its window.
/// Only <c>axKit</c>, the executable, may reference everything. Read off the project files, so a wrong reference fails
/// here before it is felt.
/// </summary>
[Trait("Holds", "modularity")]
public sealed class LayoutTests
{
    [Fact]
    public void References_point_one_way()
    {
        var root = SourceTexts.RepositoryRoot();
        var problems = new List<string>();
        foreach (var file in Directory.GetFiles(Path.Combine(root, "src"), "*.csproj", SearchOption.AllDirectories))
        {
            var project = Path.GetFileNameWithoutExtension(file);
            if (project == "AxKit")
            {
                continue;
            }

            foreach (var element in XDocument.Load(file).Descendants("ProjectReference"))
            {
                var reference = Path.GetFileNameWithoutExtension((string?)element.Attribute("Include") ?? "");
                if (project.StartsWith("AxKit.", StringComparison.Ordinal))
                {
                    if (!reference.StartsWith("AxKit.", StringComparison.Ordinal))
                    {
                        problems.Add($"{project} references {reference}: a shared project references nothing of the apps.");
                    }
                }
                else if (!reference.StartsWith("AxKit.", StringComparison.Ordinal) && AppOf(reference) != AppOf(project))
                {
                    problems.Add($"{project} references {reference}: an app never references another app.");
                }
                else if (project.EndsWith(".Core", StringComparison.Ordinal) && reference == AppOf(project))
                {
                    problems.Add($"{project} references {reference}: a Core project never references its window.");
                }
                else if (project.EndsWith(".Core", StringComparison.Ordinal) && reference == "AxKit.Forms")
                {
                    problems.Add($"{project} references {reference}: a Core project needs no window and references AxKit.Core alone.");
                }
            }
        }

        Assert.Empty(problems);
    }

    /// <summary>
    /// Nothing in <c>src</c> references a project outside it: what AxKit.exe is built from stays in <c>src</c>, and the
    /// runner's own files under <c>tools</c> (<c>tools/AxAutomate/CLAUDE.md</c>) never come into the executable by a
    /// reference. The rule is proved on planted references first, so that it cannot pass by reading nothing.
    /// </summary>
    [Fact]
    public void No_project_of_src_references_one_outside_src()
    {
        var root = SourceTexts.RepositoryRoot();
        var src = Path.Combine(root, "src");
        Assert.True(OutsideSrc(Path.Combine(src, "AxDemo", "AxDemo.csproj"), @"..\..\tools\AxAutomate\AxAutomate.Runner.csproj", src));
        Assert.False(OutsideSrc(Path.Combine(src, "AxDemo", "AxDemo.csproj"), @"..\AxKit.Core\AxKit.Core.csproj", src));
        Assert.False(OutsideSrc(Path.Combine(src, "AxKit", "AxKit.csproj"), @"..\*\*.csproj", src));

        var problems = new List<string>();
        var read = 0;
        foreach (var file in Directory.GetFiles(src, "*.csproj", SearchOption.AllDirectories))
        {
            foreach (var element in XDocument.Load(file).Descendants("ProjectReference"))
            {
                read++;
                var include = (string?)element.Attribute("Include") ?? "";
                if (OutsideSrc(file, include, src))
                {
                    problems.Add($"{Path.GetFileNameWithoutExtension(file)} references {include}: a project of src references nothing outside src.");
                }
            }
        }

        Assert.True(read > 0, "No project reference was read under src.");
        Assert.Empty(problems);
    }

    /// <summary>Whether a reference written in a project file resolves to a place outside <paramref name="src"/>.</summary>
    private static bool OutsideSrc(string projectFile, string include, string src)
    {
        var target = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(projectFile)!, include.Replace('\\', Path.DirectorySeparatorChar)));
        return !target.StartsWith(Path.GetFullPath(src) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary><c>AxDown.Core</c> and <c>axDown</c> are both the app axDown.</summary>
    private static string AppOf(string project) =>
        project.EndsWith(".Core", StringComparison.Ordinal) ? project[..^".Core".Length] : project;

}
