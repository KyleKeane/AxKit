using System.Text.Json;
using AxKit.Core;

namespace AxKit.Tests;

/// <summary>
/// A name an app had before (<see cref="Dispatch.Former"/>, docs/axKit/SPEC.md AX-1.1a) stands only where it is still
/// meant: a record of what happened, a lasting name that the users' files and habits hold, a quotation, or the
/// rename's own notes. Every text file git tracks is read (<see cref="StackTests.TrackedFiles"/>), and a line that holds
/// a former name in any case fails unless its file or folder is in <c>tests/AxKit.Tests/former-name-allowed.json</c>
/// with its reason. An entry with a number holds exactly that many such lines, so that drift in an allowed place shows
/// too; a record has no number; an entry with no such line left is taken out. The most specific entry holds a file.
/// The names are read from the table, so that the next rename is held by this same test (the rename of 2026-12-05,
/// step 5).
/// </summary>
public sealed class FormerNameTests
{
    /// <summary>An allowed place: a file or a folder (forward slashes, from the repository's root), why, and how many lines, when it says.</summary>
    private sealed record AllowedPlace(string Path, string Reason, int? Lines);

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

    [Fact]
    public void A_former_name_of_an_app_stands_only_in_a_place_the_list_allows()
    {
        var root = SourceTexts.RepositoryRoot();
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
                var former = Dispatch.Former.FirstOrDefault(name => lines[i].Contains(name.Name, StringComparison.OrdinalIgnoreCase));
                if (former is null)
                {
                    continue;
                }

                if (place is null)
                {
                    problems.Add($"{file}:{i + 1} names {former.Name}: say {Dispatch.Of(former.Now).Name}, or add the place to former-name-allowed.json with its reason");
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

        Assert.True(problems.Count == 0, "A name an app had before (Dispatch.Former, AX-1.1a):\n" + string.Join("\n", problems));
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
