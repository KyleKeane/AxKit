using System.Text.RegularExpressions;
using AxKit.Core;
using AxKit.Core.Events;

namespace AxKit.Tests;

/// <summary>
/// Every refusal says why (docs/axKit/SPEC.md AX-7.3c; the maintainer's rule of 2026-12-21, "refused sounds should have
/// optional spoken error messages that can be toggled on or off in settings since these are very important for
/// learning"): wherever the refused kind is raised, its words go with it through the door, but for a closed list of
/// places, each with why. And the one switch that turns the words off: Options, Say why a command is refused
/// (<see cref="BundleSettings.SayWhyRefused"/>, on by default), each window's own <see cref="RefusalWords"/>, asked at
/// the door alone, which leaves the words unspoken and never the sound.
/// </summary>
[Trait("Holds", "accessibility")]
public sealed partial class RefusalWordsTests
{
    /// <summary>
    /// The refused sound raised without the refused kind's words after it, by file and member: the closed list. Some
    /// have no words at all, where words would do harm; some say an instruction with the kind said, which the switch
    /// never leaves unspoken. A new one is added here with its reason, or, better, given its words (the window base's
    /// <c>Refuse</c>, or the door's <c>Say</c> with the refused kind on the line after the sound).
    /// </summary>
    private static readonly Dictionary<string, string> WithoutWords = new(StringComparer.Ordinal)
    {
        ["src/AxKit.Forms/OverlayPanel.cs: Run"] =
            "words always said: what a notice needs before it goes on, its required field left empty or its consent box not checked (AX-11.4); an instruction, not the why of a command, said as said so that the switch never leaves the user stuck without a word",
        ["src/AxKit.Forms/AnswerKeys.cs: HeldBack"] =
            "a press of an answering key the hold on a question took, or a held Enter let go there (AX-6.4): words would talk over NVDA's reading of the question that has just come",
        ["src/AxKit.Forms/AxKitForm.Modes.cs: RefuseInNavigationMode"] =
            "the repeat of a key held down in navigation mode: its press said why, and a held key would say it over and over",
        ["src/AxKit.Forms/AxKitTextBox.cs: HandleMessage"] =
            "a change sent to a text in navigation mode that is in no window of axKit's, where there is no window to say the words; in a window it is RefuseInNavigationMode's",
        ["src/AxTemplate/LauncherForm.cs: OnHotkey"] =
            "a second press of the search key while the first press's read of the program in front still runs (TP-4.9): the launcher comes up the moment that read ends and says itself, and words would talk over it",
    };

    /// <summary>The refused sound raised at the door.</summary>
    private const string RefusedSound = "EventDoor.Raise(EventKind.Refused);";

    /// <summary>A member's signature at the indent of a class's members: a method, a property or a constructor.</summary>
    [GeneratedRegex(@"^    (?:public|private|internal|protected)\b[^;=]*?\b(\w+)\s*[(<]")]
    private static partial Regex MemberSignature();

    /// <summary>A refusal said with no words.</summary>
    [GeneratedRegex(@"\bRefuse\(\s*(""""|string\.Empty)\s*\)")]
    private static partial Regex EmptyRefusal();

    private static IEnumerable<(string File, string[] Lines)> Sources()
    {
        var root = SourceTexts.RepositoryRoot();
        var separator = Path.DirectorySeparatorChar;
        foreach (var file in Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(root, file);
            if (!relative.Contains($"{separator}obj{separator}", StringComparison.Ordinal) && !relative.Contains($"{separator}bin{separator}", StringComparison.Ordinal))
            {
                yield return (relative.Replace(separator, '/'), File.ReadAllLines(file));
            }
        }
    }

    /// <summary>The name of the member that holds line <paramref name="at"/>: the nearest signature at or above it.</summary>
    private static string MemberAt(string[] lines, int at)
    {
        for (var i = at; i >= 0; i--)
        {
            if (MemberSignature().Match(lines[i]) is { Success: true } signature)
            {
                return signature.Groups[1].Value;
            }
        }

        return "(no member)";
    }

    /// <summary>Each raise of the refused sound that carries no words on the line after it, as "file: member".</summary>
    private static List<(string Place, string Line)> WordlessRaises(IEnumerable<(string File, string[] Lines)> sources)
    {
        var found = new List<(string, string)>();
        foreach (var (file, lines) in sources)
        {
            for (var i = 0; i < lines.Length; i++)
            {
                if (lines[i].Contains(RefusedSound.TrimEnd(';'), StringComparison.Ordinal) && !lines[i].TrimStart().StartsWith("//", StringComparison.Ordinal)
                    && (i + 1 >= lines.Length || !lines[i + 1].Contains("(EventKind.Refused,", StringComparison.Ordinal)))
                {
                    found.Add(($"{file}: {MemberAt(lines, i)}", $"{file}:{i + 1}"));
                }
            }
        }

        return found;
    }

    [Fact]
    public void Every_refusal_says_why_but_for_the_closed_list()
    {
        var sources = Sources().ToList();
        var raises = WordlessRaises(sources);
        var offenders = raises.Where(raise => !WithoutWords.ContainsKey(raise.Place)).Select(raise => $"{raise.Line} ({raise.Place})").ToList();
        foreach (var (file, lines) in sources)
        {
            for (var i = 0; i < lines.Length; i++)
            {
                if (EmptyRefusal().IsMatch(lines[i]))
                {
                    offenders.Add($"{file}:{i + 1}: a refusal with empty words");
                }
            }
        }

        Assert.True(offenders.Count == 0, "A refusal without its words (AX-7.3c: the refused sound and then why, through Refuse; or a place of the closed list of RefusalWordsTests, with its reason): " + string.Join("; ", offenders));

        // The list is closed both ways: a place that gives its words now leaves it.
        var stale = WithoutWords.Keys.Where(place => !raises.Any(raise => raise.Place == place)).ToList();
        Assert.True(stale.Count == 0, "A place of the list of refusals without words raises none any more; take it off the list: " + string.Join("; ", stale));
    }

    [Fact]
    public void The_check_finds_a_refusal_without_words_and_passes_one_with_them()
    {
        string[] wordless = ["    private void Nope()", "    {", "        " + RefusedSound, "    }"];
        Assert.Equal("x.cs: Nope", Assert.Single(WordlessRaises([("x.cs", wordless)])).Place);
        string[] said = ["    protected internal void Refuse(string said)", "    {", "        " + RefusedSound, "        Announce(EventKind.Refused, said, true);", "    }"];
        Assert.Empty(WordlessRaises([("x.cs", said)]));
        string[] onControl = ["    private void Check()", "    {", "            " + RefusedSound, "            EventDoor.SayOn(EventKind.Refused, Source, \"Check the box first\", true);", "    }"];
        Assert.Empty(WordlessRaises([("x.cs", onControl)]));
        string[] expression = ["    public static void HeldBack() => " + RefusedSound];
        Assert.Equal("x.cs: HeldBack", Assert.Single(WordlessRaises([("x.cs", expression)])).Place);
        Assert.Matches(EmptyRefusal(), "        Refuse(\"\");");
        Assert.Matches(EmptyRefusal(), "        Refuse(string.Empty);");
        Assert.DoesNotMatch(EmptyRefusal(), "        Refuse(NoRowSaid());");
    }

    // ---- the switch: Options, Say why a command is refused ----

    [Fact]
    public void The_words_are_on_by_default_in_the_bundles_settings()
    {
        Assert.True(new BundleSettings().SayWhyRefused);
        Assert.True(new RefusalWords().On);
        Assert.Equal("sayWhyRefused", BundleSettings.SayWhyRefusedMember);
    }

    [Fact]
    public void The_switch_follows_the_bundles_file_when_it_changed()
    {
        using var temp = new AxKit.TestShared.TempFolder("refusal-words");
        var folder = temp.Path;
        var path = Path.Combine(folder, "bundle.json");
        try
        {
            var words = new RefusalWords();

            // No file: on.
            words.FollowSettings(path);
            Assert.True(words.On);

            // Turned off in the file: off.
            File.WriteAllText(path, "{ \"checkForUpdates\": true, \"sayWhyRefused\": false }");
            File.SetLastWriteTimeUtc(path, new DateTime(2026, 12, 21, 10, 0, 0, DateTimeKind.Utc));
            words.FollowSettings(path);
            Assert.False(words.On);

            // The file not changed since: not read again, the switch as this process set it.
            words.On = true;
            words.FollowSettings(path);
            Assert.True(words.On);

            // A file without the member, and one that does not read: on.
            File.WriteAllText(path, "{ \"checkForUpdates\": true }");
            File.SetLastWriteTimeUtc(path, new DateTime(2026, 12, 21, 10, 1, 0, DateTimeKind.Utc));
            words.On = false;
            words.FollowSettings(path);
            Assert.True(words.On);
            File.WriteAllText(path, "not json");
            File.SetLastWriteTimeUtc(path, new DateTime(2026, 12, 21, 10, 2, 0, DateTimeKind.Utc));
            words.On = false;
            words.FollowSettings(path);
            Assert.True(words.On);

            // A change of the bundle's file writes the switch under its member (a file that does not read is never
            // written over, AX-5.3: from none here).
            File.Delete(path);
            Assert.True(BundleSettings.Change(path, () => [], settings => settings.SayWhyRefused = false));
            Assert.Contains($"\"{BundleSettings.SayWhyRefusedMember}\": false", File.ReadAllText(path), StringComparison.Ordinal);
            File.SetLastWriteTimeUtc(path, new DateTime(2026, 12, 21, 10, 3, 0, DateTimeKind.Utc));
            words.FollowSettings(path);
            Assert.False(words.On);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void The_file_is_read_once_by_the_settings_own_reading_and_only_a_false_turns_the_words_off()
    {
        // The same reading as the menu's check mark (BundleSettings.Read, through SettingsFile.Load): the two never disagree.
        using var temp = new AxKit.TestShared.TempFolder("refusal-reading");
        var folder = temp.Path;
        try
        {
            (string Text, bool On)[] cases =
            [
                ("{ \"sayWhyRefused\": false }", false),
                ("{ \"SayWhyRefused\": false, }", false),
                ("{ // a note\n \"sayWhyRefused\": false }", false),
                ("{ \"sayWhyRefused\": true }", true),
                ("{ \"sayWhyRefused\": \"no\" }", true),
                ("{ \"sayWhyRefused\": false, \"checkForUpdates\": \"no\" }", false),
                ("{ }", true),
                ("null", true),
                ("[ false ]", true),
                ("not json", true),
            ];
            var index = 0;
            foreach (var (text, on) in cases)
            {
                Assert.True(on == SettingsFile.Parse<BundleSettings>(text).SayWhyRefused, text);
                var path = Path.Combine(folder, $"bundle-{index++}.json");
                File.WriteAllText(path, text);
                Assert.True(on == SettingsFile.Load<BundleSettings>(path, out _).SayWhyRefused, "the load: " + text);
                var words = new RefusalWords();
                words.FollowSettings(path);
                Assert.True(on == words.On, "the window's switch: " + text);
            }
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }

        // Read once, never by the settings' own load, which retries for a while on a file another program holds: an
        // activation waits for nothing.
        var follow = SourceTexts.Member("src/AxKit.Core/Events/RefusalWords.cs", "public void FollowSettings(string path)");
        Assert.Contains("SettingsFile.Parse<BundleSettings>(File.ReadAllText(path)).SayWhyRefused", follow, StringComparison.Ordinal);
        Assert.DoesNotContain("SettingsFile.Load", follow, StringComparison.Ordinal);
        Assert.DoesNotContain("BundleSettings.Read", follow, StringComparison.Ordinal);
    }

    /// <summary>
    /// One place decides: the door leaves the words of a refusal unspoken while the window's switch is off, and nothing
    /// else, handing them to the record of what was said marked as not spoken; every way of words through the door asks
    /// it, and no window's own code asks the switch.
    /// </summary>
    [Fact]
    public void The_door_alone_leaves_a_refusals_words_unspoken_while_the_switch_is_off()
    {
        var off = new RefusalWords { On = false };
        Assert.True(off.Drops(EventKind.Refused));
        Assert.False(off.Drops(EventKind.Said));
        Assert.False(off.Drops(EventKind.Failed));
        Assert.False(new RefusalWords().Drops(EventKind.Refused));

        const string door = "src/AxKit.Forms/EventDoor.cs";
        Assert.Contains("if (window.DropsWords(kind))", SourceTexts.Member(door, "public static bool Say(EventKind kind, AxKitForm window, string words, bool interrupt)"), StringComparison.Ordinal);
        Assert.Contains("if (window.DropsWords(kind))", SourceTexts.Member(door, "public static void SayAhead(EventKind kind, AxKitForm window, string words)"), StringComparison.Ordinal);
        Assert.Contains("if (control.FindForm() is AxKitForm window && window.DropsWords(kind))", SourceTexts.Member(door, "public static bool SayOn(EventKind kind, Control control, string words, bool interrupt)"), StringComparison.Ordinal);
        Assert.Contains("Raised?.Invoke(NotSpokenMark + text, interrupt);", File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src/AxKit.Forms/Announcer.cs")), StringComparison.Ordinal);

        var askers = Sources().Where(source => source.File != door && source.File != "src/AxKit.Forms/AxKitForm.cs" && !source.File.StartsWith("src/AxKit.Core/", StringComparison.Ordinal)
            && source.Lines.Any(line => line.Contains("DropsWords(", StringComparison.Ordinal) || Regex.IsMatch(line, @"\bRefusalWords\b") || line.Contains("SayWhyRefused", StringComparison.Ordinal)))
            .Select(source => source.File).ToList();
        Assert.True(askers.Count == 0, "Only the door asks whether a refusal's words are spoken (and the window base keeps and sets the switch): " + string.Join("; ", askers));
    }
}
