using System.Text.RegularExpressions;

namespace AxKit.Tests;

/// <summary>
/// The notes beside the code name what is there: every class, member, private field and source file a
/// <c>src/*/CLAUDE.md</c> names in backticks exists in the sources, and a member named after its owner
/// (<c>ForegroundReturn.GiveBack</c>) is in that owner's files or its base's. A rename that leaves the notes behind fails
/// here, with the note and the name, instead of sending the next reader to something that is gone. Read off the sources,
/// as <see cref="ListTests"/> does: lint, and a good one, since the notes are what a reader with little context is given.
/// </summary>
[Trait("Holds", "documents")]
public sealed partial class NotesTests
{
    /// <summary>
    /// Names the notes mention that are not axKit's: WinForms, .NET and project properties named in a gotcha, and
    /// names of the past that a note gives as such. A name is added here only when the note is right to hold it.
    /// </summary>
    private static readonly HashSet<string> NotOurs = new(StringComparer.Ordinal)
    {
        // WinForms and .NET, named in gotchas.
        "CanSelect", "CreateControl", "ListView", "MenuAutoExpand", "SelectionMode", "MultiSimple", "ToolStripDropDown",
        "SelectPreviousToolStrip", "ToolStripDropDownItem", "OnDropDownClosed", "ToolStripManager", "ProcessMenuKey",
        "SynchronizationContext", "Current",
        // Properties of a project file.
        "ApplicationHighDpiMode", "InvariantGlobalization",
        // The runner's project, tools/AxAutomate/AxAutomate.Runner.csproj.
        "Runner",
        // The Window menu's class until 5.7.0, which notes name as a former name.
        "AxKitMenu",
        // This test, whose own file is not among the sources read (its list of names would vouch for every one).
        "NotesTests",
    };

    /// <summary>
    /// A member a note names after its owner that is not in the owner's files, each with its reason: a name of the past
    /// that the note gives as such, or a note outside the batch that brought the owner's check, listed until it is
    /// corrected. A name is added here only with its reason.
    /// </summary>
    private static readonly HashSet<string> NotInOwner = new(StringComparer.Ordinal)
    {
        // src/AxKit.Forms/notes/item.md: the second pane of lines that went on 2026-12-20, named as gone.
        "SecondPane.Log",
        // src/AxFile.Core/CLAUDE.md: the free name is ItemFiles.FreePath now; the note is axFile's, to be corrected there.
        "FileOperations.FreeName",
    };

    [Fact]
    public void Every_name_the_notes_give_in_backticks_exists_in_the_sources()
    {
        var root = SourceTexts.RepositoryRoot();
        var words = new HashSet<string>(StringComparer.Ordinal);
        var fileNames = new HashSet<string>(StringComparer.Ordinal);
        // Each file's own names, and the files that declare each type (a partial class has several) with its bases.
        var wordsOf = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        var filesOf = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        var basesOf = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (var folder in new[] { "src", "tools", "tests" })
        {
            foreach (var file in Directory.GetFiles(Path.Combine(root, folder), "*.cs", SearchOption.AllDirectories))
            {
                if (file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                    || file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                    || file.EndsWith("NotesTests.cs", StringComparison.Ordinal))
                {
                    continue;
                }

                var text = File.ReadAllText(file);
                fileNames.Add(Path.GetFileName(file));
                var own = new HashSet<string>(StringComparer.Ordinal);
                foreach (Match word in Identifier().Matches(text))
                {
                    words.Add(word.Value);
                    own.Add(word.Value);
                }

                wordsOf[file] = own;
                foreach (Match declared in Declared().Matches(text))
                {
                    AddTo(filesOf, declared.Groups[1].Value, file);
                    if (declared.Groups[2].Success)
                    {
                        AddTo(basesOf, declared.Groups[1].Value, declared.Groups[2].Value.Split('.')[^1]);
                    }
                }
            }
        }

        var gone = new List<string>();
        // The notes are each folder's CLAUDE.md and, where one was split by kind of window, the files of its notes folder.
        var files = Directory.GetFiles(Path.Combine(root, "src"), "CLAUDE.md", SearchOption.AllDirectories)
            .Concat(Directory.GetDirectories(Path.Combine(root, "src"), "notes", SearchOption.AllDirectories).SelectMany(folder => Directory.GetFiles(folder, "*.md")));
        foreach (var notes in files)
        {
            var relative = Path.GetRelativePath(root, notes);
            var text = File.ReadAllText(notes);
            foreach (Match named in NamedInBackticks().Matches(text))
            {
                var parts = named.Groups[1].Value.Split('.');
                foreach (var part in parts)
                {
                    if (!words.Contains(part) && !NotOurs.Contains(part))
                    {
                        gone.Add($"{relative}: {named.Groups[1].Value}");
                    }
                }

                // A member after its owner, a type of the sources, is in the owner's files or a base's.
                for (var i = 0; i < parts.Length - 1; i++)
                {
                    if (filesOf.ContainsKey(parts[i]) && !NotInOwner.Contains($"{parts[i]}.{parts[i + 1]}")
                        && !HasMember(parts[i], parts[i + 1], filesOf, basesOf, wordsOf, 0))
                    {
                        gone.Add($"{relative}: {named.Groups[1].Value} ({parts[i + 1]} is not in {parts[i]}'s files)");
                    }
                }
            }

            foreach (Match field in FieldInBackticks().Matches(text))
            {
                if (!words.Contains(field.Groups[1].Value))
                {
                    gone.Add($"{relative}: {field.Groups[1].Value}");
                }
            }

            foreach (Match source in FileInBackticks().Matches(text))
            {
                if (!fileNames.Contains(source.Groups[1].Value))
                {
                    gone.Add($"{relative}: {source.Groups[1].Value} (no source file of that name)");
                }
            }
        }

        Assert.True(gone.Count == 0, "The notes name what the sources no longer have (correct the note, or add a name that is not axKit's to NotesTests.NotOurs, or a member of the past to NotesTests.NotInOwner, with its reason): " + string.Join("; ", gone.Distinct()));
    }

    /// <summary>The three readings of a note's backticks, held to planted names: a private field, a source file, a member after its owner.</summary>
    [Fact]
    public void The_notes_are_read_for_fields_files_and_members_after_their_owner()
    {
        Assert.Equal("_front", FieldInBackticks().Match("kept in `_front` as it shows").Groups[1].Value);
        Assert.DoesNotMatch(FieldInBackticks(), "`_front.Remember()`");
        Assert.Equal("AxKitForm.Updates.cs", FileInBackticks().Match("with `AxKitForm.Updates.cs`,").Groups[1].Value);
        Assert.DoesNotMatch(FileInBackticks(), "`<Piece>Tests.cs`");
        Assert.Equal("ForegroundReturn.GiveBack", NamedInBackticks().Match("the rule (`ForegroundReturn.GiveBack`)").Groups[1].Value);

        var declared = Declared().Match("public sealed partial class StartForm : HotkeyForm");
        Assert.Equal("StartForm", declared.Groups[1].Value);
        Assert.Equal("HotkeyForm", declared.Groups[2].Value);
        var filesOf = new Dictionary<string, List<string>>(StringComparer.Ordinal) { ["StartForm"] = ["a"], ["HotkeyForm"] = ["b"] };
        var basesOf = new Dictionary<string, List<string>>(StringComparer.Ordinal) { ["StartForm"] = ["HotkeyForm"] };
        var wordsOf = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal) { ["a"] = ["Fill"], ["b"] = ["ShowMatches"] };
        Assert.True(HasMember("StartForm", "Fill", filesOf, basesOf, wordsOf, 0));
        Assert.True(HasMember("StartForm", "ShowMatches", filesOf, basesOf, wordsOf, 0));
        Assert.False(HasMember("HotkeyForm", "Fill", filesOf, basesOf, wordsOf, 0));
    }

    /// <summary>Whether <paramref name="member"/> is named in a file of <paramref name="owner"/> or of one of its bases, up to eight levels.</summary>
    private static bool HasMember(string owner, string member, Dictionary<string, List<string>> filesOf, Dictionary<string, List<string>> basesOf, Dictionary<string, HashSet<string>> wordsOf, int depth)
    {
        if (depth > 8 || !filesOf.TryGetValue(owner, out var ownerFiles))
        {
            return false;
        }

        if (ownerFiles.Any(file => wordsOf[file].Contains(member)))
        {
            return true;
        }

        return basesOf.TryGetValue(owner, out var bases) && bases.Any(name => HasMember(name, member, filesOf, basesOf, wordsOf, depth + 1));
    }

    private static void AddTo(Dictionary<string, List<string>> lists, string key, string value)
    {
        if (!lists.TryGetValue(key, out var list))
        {
            lists[key] = list = [];
        }

        list.Add(value);
    }

    /// <summary>The most a file of notes may hold, in bytes: what is loaded with every file of its folder stays readable in one go.</summary>
    private const int NotesAtMost = 32 * 1024;

    /// <summary>The most the root instructions may hold: they are loaded into every session.</summary>
    private const int RootAtMost = 20 * 1024;

    /// <summary>
    /// The notes stay small enough to hold: the root instructions, loaded into every
    /// session, and each folder's notes, loaded with every file read there. One that outgrows its limit is split by
    /// kind into a notes folder under an index, as <c>src/AxKit.Forms</c> is, or loses what a document already says.
    /// </summary>
    [Fact]
    public void The_notes_stay_small_enough_to_hold()
    {
        var root = SourceTexts.RepositoryRoot();
        var large = new List<string>();
        var rootLength = LengthWithoutReturns(Path.Combine(root, "CLAUDE.md"));
        if (rootLength > RootAtMost)
        {
            large.Add($"CLAUDE.md is {rootLength} bytes, at most {RootAtMost}: move what is not a rule or a gotcha to docs/axKit (commands.md, documents.md)");
        }

        var files = Directory.GetFiles(Path.Combine(root, "src"), "CLAUDE.md", SearchOption.AllDirectories)
            .Concat(Directory.GetDirectories(Path.Combine(root, "src"), "notes", SearchOption.AllDirectories).SelectMany(folder => Directory.GetFiles(folder, "*.md")));
        foreach (var file in files)
        {
            var length = LengthWithoutReturns(file);
            if (length > NotesAtMost)
            {
                large.Add($"{Path.GetRelativePath(root, file)} is {length} bytes, at most {NotesAtMost}: split it by kind into a notes folder under a short index, as src/AxKit.Forms is");
            }
        }

        Assert.True(large.Count == 0, string.Join("; ", large));
    }

    /// <summary>
    /// A file's length in bytes without its carriage returns, so that the limit reads the same on every checkout:
    /// GitHub's build checks the files out with CRLF line ends and this computer with LF, and the same notes were
    /// 51 bytes longer there (2026-11-28).
    /// </summary>
    private static long LengthWithoutReturns(string file)
    {
        var bytes = File.ReadAllBytes(file);
        return bytes.LongLength - bytes.LongCount(one => one == (byte)'\r');
    }

    [GeneratedRegex(@"[A-Za-z_][A-Za-z0-9_]*")]
    private static partial Regex Identifier();

    /// <summary>A name in backticks written as code names things: a capital, lower case, and a second capital further on (<c>TextDocument</c>, <c>Dispatch.Apps</c>, <c>RunCommand()</c>); a word alone (<c>Enter</c>) is not taken for one.</summary>
    [GeneratedRegex(@"`([A-Z][a-z0-9]+(?:[A-Z][A-Za-z0-9]*)+(?:\.[A-Z][A-Za-z0-9]+)*)(?:\(\))?`")]
    private static partial Regex NamedInBackticks();

    /// <summary>A private field in backticks, alone (<c>_keepTextHidden</c>); one with a member after it is not taken.</summary>
    [GeneratedRegex(@"`(_[a-z][A-Za-z0-9]*)`")]
    private static partial Regex FieldInBackticks();

    /// <summary>A source file's name in backticks, alone (<c>StartForm.cs</c>, <c>AxKitForm.Updates.cs</c>); a path or a placeholder is not taken.</summary>
    [GeneratedRegex(@"`([A-Z][A-Za-z0-9]*(?:\.[A-Z][A-Za-z0-9]*)*\.cs)`")]
    private static partial Regex FileInBackticks();

    /// <summary>A type declared in a source, its name and the first type after its colon (a class's base, or an interface).</summary>
    [GeneratedRegex(@"\b(?:class|struct|record|interface|enum)\s+([A-Z][A-Za-z0-9_]*)(?:<[^>]*>)?(?:\([^)]*\))?\s*(?::\s*([A-Z][A-Za-z0-9_.]*))?")]
    private static partial Regex Declared();
}
