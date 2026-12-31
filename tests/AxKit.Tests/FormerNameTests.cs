using System.Text.Json;
using System.Text.RegularExpressions;
using AxKit.Core;

namespace AxKit.Tests;

/// <summary>
/// A name an app had before (docs/axKit/SPEC.md AX-1.1a: the program answers to an app's present name alone) stands
/// only where it is still meant: a record of what happened, a lasting name that the users' files hold, a quotation, or
/// the rename's own notes. The names are the list's in <c>tests/AxKit.Tests/former-name-allowed.json</c> (the program
/// keeps no table of them: a fresh start, the maintainer's word of 2026-12-30), each with the app it now is, which must
/// be an app of <see cref="Dispatch.Apps"/>, and each matched as a whole word (axClip is no part of axClipboard), in
/// any case unless its entry says <c>matchCase</c> (axAutomate, whose capitalised spelling AxAutomate is the
/// window-check runner's own name, tools/AxAutomate). Every text file git tracks is read
/// (<see cref="StackTests.TrackedFiles"/>), and a line that holds such a name fails unless its file or folder is in
/// the list's places with its reason. An entry with a number holds exactly that many such lines, so that drift in an
/// allowed place shows too; a record has no number; an entry with no such line left is taken out. The most specific
/// entry holds a file. The next rename adds its old name to the list and is held by this same test.
/// </summary>
[Trait("Holds", "documents")]
public sealed class FormerNameTests
{
    /// <summary>An allowed place: a file or a folder (forward slashes, from the repository's root), why, and how many lines, when it says.</summary>
    private sealed record AllowedPlace(string Path, string Reason, int? Lines);

    /// <summary>A name an app had before, the app's name now, and the whole-word pattern it is found by.</summary>
    private sealed record FormerName(string Name, string Now, Regex Pattern);

    /// <summary>The allowed list is read by people: past this many entries the remaining mentions are not done.</summary>
    private const int MostPlaces = 40;

    private static string ListFile => Path.Combine(SourceTexts.RepositoryRoot(), "tests", "AxKit.Tests", "former-name-allowed.json");

    private static List<AllowedPlace> Places()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(ListFile));
        return [.. document.RootElement.GetProperty("places").EnumerateArray().Select(place => new AllowedPlace(
            place.GetProperty("path").GetString()!,
            place.GetProperty("reason").GetString()!,
            place.TryGetProperty("lines", out var lines) ? lines.GetInt32() : null))];
    }

    private static List<FormerName> Names()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(ListFile));
        return [.. document.RootElement.GetProperty("names").EnumerateArray().Select(entry =>
        {
            var name = entry.GetProperty("name").GetString()!;
            var matchCase = entry.TryGetProperty("matchCase", out var exact) && exact.GetBoolean();
            var options = matchCase ? RegexOptions.None : RegexOptions.IgnoreCase;
            return new FormerName(name, entry.GetProperty("now").GetString()!, new Regex($@"(?<![A-Za-z0-9]){Regex.Escape(name)}(?![A-Za-z0-9])", options));
        })];
    }

    [Fact]
    public void Every_former_name_is_no_apps_name_and_names_the_app_it_now_is()
    {
        var names = Names();
        Assert.NotEmpty(names);
        Assert.All(names, former =>
        {
            Assert.Null(Dispatch.ByName(former.Name));
            Assert.NotNull(Dispatch.ByName(former.Now));
        });
    }

    [Fact]
    public void A_former_name_of_an_app_stands_only_in_a_place_the_list_allows()
    {
        var root = SourceTexts.RepositoryRoot();
        var names = Names();
        var places = Places();
        var counts = places.ToDictionary(place => place.Path, _ => 0, StringComparer.Ordinal);
        var problems = new List<string>();
        foreach (var file in StackTests.TrackedFiles(root).Select(file => file.Replace('\\', '/')))
        {
            var path = Path.Combine(root, file.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(path) || IsBinary(path))
            {
                continue;
            }

            var place = PlaceOf(places, file);
            var lines = File.ReadAllLines(path);
            for (var i = 0; i < lines.Length; i++)
            {
                var former = names.FirstOrDefault(name => name.Pattern.IsMatch(lines[i]));
                if (former is null)
                {
                    continue;
                }

                if (place is null)
                {
                    problems.Add($"{file}:{i + 1} names {former.Name}: say {former.Now}, or add the place to former-name-allowed.json with its reason");
                }
                else
                {
                    counts[place.Path]++;
                }
            }
        }

        foreach (var place in places)
        {
            if (place.Reason.Trim().Length == 0)
            {
                problems.Add($"{place.Path}: an entry of former-name-allowed.json without its reason");
            }

            if (counts[place.Path] == 0)
            {
                problems.Add($"{place.Path}: no former name stands there any more; take its entry out of former-name-allowed.json");
            }
            else if (place.Lines is { } allowed && counts[place.Path] != allowed)
            {
                problems.Add($"{place.Path}: {counts[place.Path]} lines name a former name where former-name-allowed.json allows {allowed}: say the present name, or change the number there with its reason");
            }
        }

        if (places.Count > MostPlaces)
        {
            problems.Add($"former-name-allowed.json has {places.Count} entries, more than {MostPlaces}: the remaining mentions are not done");
        }

        Assert.True(problems.Count == 0, "A name an app had before (AX-1.1a):\n" + string.Join("\n", problems));
    }

    [Fact]
    public void The_list_names_each_place_once()
    {
        var paths = Places().Select(place => place.Path).ToList();
        Assert.Equal(paths.Distinct(StringComparer.OrdinalIgnoreCase).Count(), paths.Count);
        Assert.All(paths, path => Assert.False(path.EndsWith('/') || path.Contains('\\', StringComparison.Ordinal), path + ": write a place with forward slashes and no slash at its end"));
    }

    /// <summary>The most specific entry that holds the file: the file itself, else the deepest folder above it; null for none.</summary>
    private static AllowedPlace? PlaceOf(List<AllowedPlace> places, string file) =>
        places.Where(place => file == place.Path || file.StartsWith(place.Path + "/", StringComparison.Ordinal))
            .OrderByDescending(place => place.Path.Length)
            .FirstOrDefault();

    /// <summary>A file with a NUL byte is no text (git's own rule of thumb): an icon, a recording.</summary>
    private static bool IsBinary(string path) => File.ReadAllBytes(path).Contains((byte)0);
}
