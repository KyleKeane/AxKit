using System.Text.Json;
using System.Text.RegularExpressions;
using AxKit.Core;

namespace AxKit.Tests;

/// <summary>
/// docs/axKit/key-families.json against itself (the second look at K2, M2): a family's match is over the chord
/// vocabulary's spelling (<see cref="KeyChord.Text"/>: ctrl, shift, alt, then the key, "shift+alt+down"), and every key
/// its learn text names with a modifier is one its match takes, so that no key the text teaches is filed elsewhere on
/// docs/axKit/key-groups.md. Until 2026-12-01 Shift+Alt+Up and the other moves of axDown fell outside their family,
/// whose match was written "alt+shift+".
/// </summary>
public sealed partial class KeyFamiliesTests
{
    /// <summary>A key named with one modifier or more in a learn text: "Ctrl+Shift+Up", "Alt+Page Down", "Ctrl+1"; not a pair of modifiers alone ("Ctrl+Shift with a function key").</summary>
    [GeneratedRegex(@"\b(?:(?:Ctrl|Shift|Alt)\+)+(?!(?:Ctrl|Shift|Alt)\b)(?:Page Up|Page Down|[A-Za-z0-9]+)\b")]
    private static partial Regex NamedKey();

    /// <summary>
    /// The keys a learn text names to compare with, which are another family's: the family, the chord, and the family
    /// whose match must take it. Each is checked to be that family's, so that the list hides no key filed nowhere.
    /// </summary>
    private static readonly (string Family, string Chord, string Of)[] Comparisons =
    [
        ("ctrl-punct", "shift+f1", "shift-f-keys"),
        ("ctrl-punct", "shift+f10", "shift-f-keys"),
        ("ctrl-arrows", "ctrl+h", "ctrl-letter"),
        ("ctrl-arrows", "ctrl+shift+h", "ctrl-shift-letter"),
        ("ctrl-arrows", "ctrl+p", "ctrl-letter"),
    ];

    /// <summary>The chord of a key as a learn text names it, in the vocabulary's spelling; null when a part is no key's name.</summary>
    internal static string? Chord(string named)
    {
        var press = named.Replace("Page Up", "pageup", StringComparison.Ordinal).Replace("Page Down", "pagedown", StringComparison.Ordinal);
        return KeyChord.Parse(press) is null ? null : KeyChord.Normal(press);
    }

    [Fact]
    public void The_vocabulary_spells_a_move_shift_then_alt()
    {
        Assert.Equal("shift+alt+up", Chord("Alt+Shift+Up"));
        Assert.Equal("shift+alt+pagedown", Chord("Alt+Shift+Page Down"));
        Assert.Equal("shift+alt+enter", Chord("Alt+Shift+Enter"));
        Assert.Equal("ctrl+shift+down", Chord("Ctrl+Shift+Down"));
    }

    [Fact]
    public void Every_key_a_learn_text_names_is_of_its_familys_match()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "docs", "axKit", "key-families.json")));
        var matches = document.RootElement.GetProperty("families").EnumerateArray()
            .ToDictionary(family => family.GetProperty("id").GetString()!, family => new Regex(family.GetProperty("match").GetString()!));
        var wrong = new List<string>();
        foreach (var family in document.RootElement.GetProperty("families").EnumerateArray())
        {
            var id = family.GetProperty("id").GetString()!;
            foreach (Match named in NamedKey().Matches(family.GetProperty("learn").GetString()!))
            {
                var chord = Chord(named.Value);
                var compared = Comparisons.FirstOrDefault(entry => entry.Family == id && entry.Chord == chord);
                var takes = compared.Of is { } of ? matches[of] : matches[id];
                if (chord is null || !takes.IsMatch(chord))
                {
                    wrong.Add($"{id}: {named.Value} ({chord ?? "no key"})");
                }
            }
        }

        Assert.True(wrong.Count == 0, "A family's learn text names a key its match does not take: " + string.Join("; ", wrong));
    }

    [Fact]
    public void The_moves_of_axDown_are_of_the_alt_arrows_family()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "docs", "axKit", "key-families.json")));
        var family = document.RootElement.GetProperty("families").EnumerateArray().Single(entry => entry.GetProperty("id").GetString() == "alt-arrows");
        var match = new Regex(family.GetProperty("match").GetString()!);
        foreach (var chord in new[] { "shift+alt+up", "shift+alt+down", "shift+alt+pageup", "shift+alt+pagedown", "shift+alt+left", "shift+alt+right", "alt+up", "alt+pagedown" })
        {
            Assert.Matches(match, chord);
        }
    }
}
