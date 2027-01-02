using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Core.Read;

namespace Core;

/// <summary>
/// A place of the map that an app needs, or that all of them stand in, in the words of its row. It is there once
/// <paramref name="Proof"/> is: a file, or any file under a folder that ends in a slash.
/// </summary>
public sealed record AppPlace(string Path, string Holds, IReadOnlyList<string> MayRefer, string Proof, string Step);

/// <summary>
/// What is written from the rows of the apps: their rows in the map, and docs/axKit/suite.md, every app with what each table
/// says of it, and the steps that turn a planned app into one that is built.
/// </summary>
public static partial class Suite
{
    public const string Name = "suite.md";
    public const string Path = "docs/axKit/" + Name;

    private const string Program = "src/all-apps";
    private const string Tests = "tests/all-apps_tests";
    private const string Pages = "spec/all-apps_spec";
    private const string Guides = "docs/all-apps_docs";
    private const string CleanStart = "plan.md#Step 3, the clean start";

    private const string Top = """
        # Every app of axKit, built or planned

        Written by `tools/Core/core-graph.ps1` from the contract tables (`src/AxKit.Core/Contracts`) and from the walk in
        `tools/Core/break-ins.json`. Do not edit.

        An app is a row of `AppTable`. One of release 6 is in `AppTable.Rows`. A planned one is in `AppTable.Planned`: it is in
        no menu, no list, no Store entry and no start, and it has no project. Each app has a section here, with a line for each
        contract table that speaks of apps: its rows there, or none with the decision that says so, or not decided with the
        decision that leaves it open. Asked are the tables in which a row names an app or a window of one by its id, and those a
        planned app or `AppAnswerTable` names; a table that names an app only in words is not asked. "Nothing said" is a gap, which waits by name in `tools/Core/waiting.json`.

        What is not decided of a planned app is never filled in. Until the maintainer says otherwise it counts as protected.
        """;

    /// <summary>
    /// The places of one app. The names are the maintainer's of 2027-01-02: no two folders have one name, and a folder ends
    /// in the name of its top folder; in src the frontend is what the user hears and uses, and the backend all behind it.
    /// </summary>
    public static IReadOnlyList<AppPlace> PlacesOf(App app)
    {
        var name = "A" + app.Name[1..];
        var step = app.IsPlanned ? "plan.md#Later apps" : CleanStart;
        var (own, front, back) = ($"{Program}/{name}", $"{name}_frontend", $"{name}_backend");
        AppPlace Project(string folder, string called, string holds, string[] mayRefer) => new($"{folder}/{called}", holds, mayRefer, $"{folder}/{called}/{called}.csproj", step);
        return
        [
            new(own, $"The code of {app.Name}.", ["src/AxKit.Core", "src/AxKit.Forms", "spec"], own + "/", step),
            Project(own, front, $"What the user hears and uses of {app.Name}.", [$"{own}/{back}", "src/AxKit.Core", "src/AxKit.Forms", "spec"]),
            Project(own, back, $"Everything behind the frontend of {app.Name}.", ["src/AxKit.Core", "spec"]),
            Project(Tests, $"{name}_tests", $"The tests of {app.Name}.", [$"{own}/{front}", $"{own}/{back}", "src/AxKit.Core", "src/AxKit.Forms", "tests/Shared", "spec"]),
            PageOf(app),
            new($"{Guides}/{name}_docs", $"The guide of {app.Name}, which comes with the app.", [$"{Pages}/{name}_spec"], $"{Guides}/{name}_docs/{app.Name}.md", step),
        ];
    }

    /// <summary>The place of the page that says what an app is, the one file a planned app may have.</summary>
    public static AppPlace PageOf(App app)
    {
        var path = $"{Pages}/A{app.Name[1..]}_spec";
        return new(path, $"The page that says what {app.Name} is.", [], $"{path}/{app.Name}.md", app.IsPlanned ? "plan.md#Later apps" : CleanStart);
    }

    /// <summary>The map with the rows of the apps as AppTable gives them, every other line as it is.</summary>
    public static string MapOf(Texts texts)
    {
        var listed = texts.Of(Tree.List).Split('\n').ToHashSet(StringComparer.Ordinal);
        AppPlace[] shared =
        [
            new(Program, "The apps, one folder for each.", ["src/AxKit.Core", "src/AxKit.Forms", "spec"], Program + "/", CleanStart),
            new(Tests, "The tests of the apps, one folder for each.", ["src", "src/AxKit.Core", "src/AxKit.Forms", "tests/Shared", "spec"], Tests + "/", CleanStart),
            new(Pages, "The pages of the apps, one folder for each.", [], Pages + "/", CleanStart),
            new(Guides, "The guides of the apps, one folder for each.", ["spec"], Guides + "/", CleanStart),
        ];
        var places = shared.Concat(Apps.Of(texts).SelectMany(PlacesOf)).ToList();
        var rows = places.Select(place =>
        {
            var isThere = place.Proof.EndsWith('/') ? listed.Any(path => path.StartsWith(place.Proof, StringComparison.Ordinal)) : listed.Contains(place.Proof);
            return $"    {{ \"path\": {Quoted(place.Path)}, \"holds\": {Quoted(place.Holds)}, \"mayRefer\": [{string.Join(", ", place.MayRefer.Select(Quoted))}], \"writes\": \"by hand\", "
                + (isThere ? "\"state\": \"there\"" : $"\"state\": \"planned\", \"step\": {Quoted(place.Step)}") + ", \"decision\": \"D-924\" },";
        });
        var lines = texts.Of(Tables.Map).Split('\n').ToList();

        // A row somebody put there by hand is never taken out unseen.
        var written = places.Select(place => place.Path).ToHashSet(StringComparer.Ordinal);
        if (lines.Select(line => OfApps().Match(line)).FirstOrDefault(found => found.Success && !written.Contains(found.Groups[1].Value)) is { } strange)
        {
            throw new FormatException($"map.json has a row for {strange.Groups[1].Value}, among the rows of the apps, and no row of AppTable gives it: take it out, or put its app into the table");
        }

        var at = lines.FindIndex(OfApps().IsMatch);
        lines.RemoveAll(OfApps().IsMatch);
        at = at >= 0 ? at : lines.FindIndex(line => line.Contains("\"path\": \".claude\",", StringComparison.Ordinal));
        if (at < 0)
        {
            throw new FormatException("map.json has no line before which the rows of the apps can stand");
        }

        lines.InsertRange(at, rows);
        return string.Join('\n', lines);
    }

    /// <summary>The page, from the rows and the walk.</summary>
    public static string PageOf(Texts texts, Tables tables)
    {
        var page = new StringBuilder(Top.ReplaceLineEndings("\n")).Append('\n');
        var answers = Apps.Answers(texts).ToLookup(answer => answer.Of.Name);
        foreach (var app in Apps.Of(texts))
        {
            page.Append($"\n## {app.Name}\n\n");
            page.Append(app.IsPlanned ? $"Planned. {app.Is}\n\n" : "An app of release 6.\n\n");
            page.Append($"- Letter in the list of the apps: {char.ToUpperInvariant(app.Name[2])}.\n- Network: {app.Network}.\n");
            if (app.IsPlanned)
            {
                page.Append($"- Whether it is protected, the ending of its files, what it opens and its key from any program: not decided ({app.OpenBy}).\n");
            }

            page.Append($"- Its places: {string.Join(", ", PlacesOf(app).Select(place => $"`{place.Path}`"))}.\n");
            foreach (var answer in answers[app.Name])
            {
                page.Append($"- {answer.Table}Table: ").Append(answer.Says switch
                {
                    "rows" => (app.IsPlanned ? "planned, " : "") + string.Join(", ", answer.Rows),
                    "none" or "not decided" => $"{answer.Says} ({answer.Decision})",
                    "both" => "two answers at once",
                    _ => "nothing said",
                }).Append(".\n");
            }
        }

        foreach (var walk in tables.Walks)
        {
            page.Append($"\n## From planned to being built\n\n{walk.Says}\n\n");
            page.Append(string.Concat(walk.Steps.Select((step, number) => $"{number + 1}. {step.Says}\n")));
        }

        return page.ToString();
    }

    private static string Quoted(string words) => JsonSerializer.Serialize(words);

    [GeneratedRegex("""^\s*\{ "path": "((?:src|tests|spec|docs)/all-apps(?:_[a-z]+)?(?:/[^"]*)?)\x22""")]
    private static partial Regex OfApps();
}
