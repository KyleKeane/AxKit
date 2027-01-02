using System.Text.Json;
using System.Text.RegularExpressions;

namespace AxKit.Tests;

/// <summary>
/// The security record (docs/axKit/road-to-6.1.md stage 2 point 3): docs/axKit/security.json names each security rule
/// built today with its reason, its cost, whether it may be turned back and what holds it, and every place in src that
/// holds one carries a comment on the line above, <c>// Security rule SR-n: &lt;the rule's first words&gt;.</c> A holder's class
/// name that two test classes carry (<c>TestIndex.Shared</c>) is refused. This
/// class holds the file to the code both ways: every entry whole, its ids SR-1, SR-2, ... in order past the ids of rules
/// that went (its member retired, each with its reason, none used again), its rule one of
/// docs/axKit/rules.json, its holders there (a test class with a test in it, a test method that is a test and not
/// skipped, a window script under tests/scripts, a row of the guard), its heldNote where its holders run outside a
/// plain test.ps1, its places the files that carry its comments; every entry with a comment in src or a file in its
/// member where; every comment naming an entry, in the entry's own first words. A removed comment fails with the rule's
/// sentence and its reason, so that whoever took the guarded line out reads what it was for. And no comment in src or
/// tests, and no document under docs or src nor SECURITY.md, PRIVACY.md or README.md, names an audit that was deleted
/// (the security audit of 2026-10-24 and its later reviews, whose ids were an S, a dash and a number). The sources are
/// read through <see cref="WriteSites"/>, as every check of the sources reads them; every check has a planted case.
/// </summary>
[Trait("Holds", "tools-door")]
[Trait("Holds", "trust")]
[Trait("Holds", "secrets")]
public sealed class SecurityRecordTests
{
    /// <summary>The entries whose empty heldBy is allowed, each with the reason; nothing else may hold nothing.</summary>
    private static readonly IReadOnlyDictionary<string, string> NoTestYet = new Dictionary<string, string>(StringComparer.Ordinal)
    {
    };

    /// <summary>The heldNote of a rule whose holders are window scripts alone.</summary>
    private const string WindowScriptAlone = "a window script alone, which does not run on GitHub";

    /// <summary>The heldNote of a rule whose tests are all in the slow set (a class marked Speed, Slow; a row of the guard, which the slow GuardTests holds).</summary>
    private const string SlowSetAlone = "in the slow set: runs on GitHub and with test.ps1 -All";

    /// <summary>
    /// The documents that keep an old audit id as written, each with the reason: a record of what was decided on a day,
    /// which is never rewritten. CHANGELOG.md is not among the documents read at all.
    /// </summary>
    private static readonly IReadOnlyDictionary<string, string> DatedRecords = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["docs/axKit/road-to-6.md"] = "the record of the decisions of the road to 6.0, each with its date, kept as written",
    };

    /// <summary>A comment that names a rule of the record: its id and the words after it.</summary>
    private static readonly Regex Marker = new(@"^//\s*Security rule (?<id>[^:\s]+):\s*(?<words>.*)$", RegexOptions.CultureInvariant);

    /// <summary>An id of the deleted audits: an S, a dash and a number, standing alone (a Windows SID, S-1-16-4096, is none).</summary>
    private static readonly Regex OldId = new(@"(?<![\w-])S-\d+(?![\w-])", RegexOptions.CultureInvariant);

    /// <summary>A rule of the record named anywhere in a comment: SR, a dash and a number, standing alone.</summary>
    private static readonly Regex RuleName = new(@"(?<![\w-])SR-\d+(?![\w-])", RegexOptions.CultureInvariant);

    /// <summary>A test class's declaration in a test source.</summary>
    private static readonly Regex TestClass = new(@"\bclass\s+(?<name>\w+)", RegexOptions.CultureInvariant);

    /// <summary>A method's declaration in a test source: what it gives back, its name and its parenthesis.</summary>
    private static readonly Regex TestMethod = new(@"^\s*(public|private|internal)\s+(static\s+)?(async\s+)?(void|Task)\s+(?<name>\w+)\s*\(", RegexOptions.CultureInvariant);

    /// <summary>The attribute that makes a method a test: [Fact], [Theory], or one of the tests' own made from them ([GitFact]).</summary>
    private static readonly Regex TestAttribute = new(@"^\[\w*(Fact|Theory)\b", RegexOptions.CultureInvariant);

    /// <summary>The form of an id.</summary>
    private static readonly Regex IdForm = new(@"^SR-[1-9][0-9]*$", RegexOptions.CultureInvariant);

    /// <summary>A row of the assistant's guard, by its id.</summary>
    private static readonly Regex GuardRow = new(@"^G[0-9]+$", RegexOptions.CultureInvariant);

    /// <summary>
    /// An entry of the file, each member as it was read; a member that is missing or not of its kind is null, but
    /// checkSees, which is an empty text when it is there and no text; Unknown, the members of the entry that are none of
    /// <see cref="Members"/>.
    /// </summary>
    private sealed record Entry(string? Id, string? Under, string? Rule, string? Why, string? Cost, string? TurnBack, IReadOnlyList<string>? HeldBy, IReadOnlyList<string> Where, string? HeldNote = null, IReadOnlyList<string>? Places = null, string? CheckSees = null, IReadOnlyList<string>? Unknown = null);

    /// <summary>
    /// The members an entry may have. decisions names the rows of spec/decisions.json the rule comes from, which tools/chain.ps1 holds. checkSees, optional, says that the check of the rule sees only some shapes of
    /// what it guards, which shapes it sees and which it cannot (the reading of the security rules as data, 2026-12-22:
    /// SR-20 and SR-71), so that the limit is written beside the rule and not in a reader's memory.
    /// </summary>
    private static readonly string[] Members = ["id", "under", "decisions", "rule", "why", "cost", "turnBack", "heldBy", "heldNote", "where", "places", "checkSees"];

    /// <summary>A comment that names a rule: its file, its line from 1, the id it names and the words after the id.</summary>
    private sealed record Comment(string File, int Line, string Id, string Words);

    /// <summary>What the test sources hold: every name a holder may be (a class with a test in it, a test method not skipped), the classes of the slow set, and Shared, the class names that two test projects, or two files of one project that are not a partial class, carry: heldBy may not name one.</summary>
    private sealed record TestIndex(HashSet<string> Holders, HashSet<string> Slow, HashSet<string> Shared);

    private static string Root => SourceTexts.RepositoryRoot();

    /// <summary>An id of a rule that went, in the file's member retired, with the reason it went; a member missing or not a text is null.</summary>
    private sealed record Retired(string? Id, string? Why);

    private static List<Entry> ReadEntries() => ParseEntries(File.ReadAllText(Path.Combine(Root, "docs", "axKit", "security.json")));

    private static List<Retired> ReadRetired() => ParseRetired(File.ReadAllText(Path.Combine(Root, "docs", "axKit", "security.json")));

    /// <summary>The member retired of the file: each id that is kept out of use, with its reason; none when the member is missing.</summary>
    private static List<Retired> ParseRetired(string text)
    {
        using var document = JsonDocument.Parse(text);
        return document.RootElement.TryGetProperty("retired", out var retired) && retired.ValueKind == JsonValueKind.Array
            ? retired.EnumerateArray().Select(each => new Retired(Text(each, "id"), Text(each, "why"))).ToList()
            : [];
    }

    private static List<Entry> ParseEntries(string text)
    {
        using var document = JsonDocument.Parse(text);
        var entries = new List<Entry>();
        foreach (var entry in document.RootElement.GetProperty("rules").EnumerateArray())
        {
            entries.Add(new Entry(
                Text(entry, "id"),
                Text(entry, "under"),
                Text(entry, "rule"),
                Text(entry, "why"),
                Text(entry, "cost"),
                Text(entry, "turnBack"),
                List(entry, "heldBy"),
                List(entry, "where") ?? [],
                Text(entry, "heldNote"),
                List(entry, "places"),
                entry.TryGetProperty("checkSees", out var sees) ? (sees.ValueKind == JsonValueKind.String ? sees.GetString() ?? string.Empty : string.Empty) : null,
                entry.EnumerateObject().Select(member => member.Name).Where(name => !Members.Contains(name, StringComparer.Ordinal)).ToList()));
        }

        return entries;
    }

    private static string? Text(JsonElement entry, string name) =>
        entry.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static List<string>? List(JsonElement entry, string name) =>
        entry.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Array
            ? value.EnumerateArray().Select(each => each.ValueKind == JsonValueKind.String ? each.GetString() ?? string.Empty : string.Empty).ToList()
            : null;

    /// <summary>The ids of the rules of docs/axKit/rules.json.</summary>
    private static HashSet<string> RuleIds()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(Root, "docs", "axKit", "rules.json")));
        return document.RootElement.GetProperty("rules").EnumerateArray().Select(rule => rule.GetProperty("id").GetString() ?? string.Empty).ToHashSet(StringComparer.Ordinal);
    }

    /// <summary>
    /// The test sources read as text: each method with [Fact] or [Theory] among the attributes right above it, and no
    /// Skip in them, as "Class.Method" under the nearest class declared above it in its file, and that class itself (a
    /// partial class in several files is the same name in each); and the classes marked Speed, Slow.
    /// </summary>
    private static TestIndex IndexTests(IEnumerable<(string File, string[] Lines)> sources)
    {
        var holders = new HashSet<string>(StringComparer.Ordinal);
        var slow = new HashSet<string>(StringComparer.Ordinal);
        var partial = new HashSet<string>(StringComparer.Ordinal);
        var filesOf = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        var projectsOf = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        foreach (var (file, lines) in sources)
        {
            var project = ProjectOf(file);
            // The methods are named after the outermost class: a class nested in it (a stand-in, a record of data) is a
            // name of its own and leaves the methods after it to the outer class.
            string? current = null;
            var currentIndent = int.MaxValue;
            var attributes = new List<string>();
            foreach (var line in lines)
            {
                var code = WriteSites.CodeOf(line).Trim();
                if (code.Length == 0)
                {
                    continue;
                }

                if (code.StartsWith('['))
                {
                    attributes.Add(line.Trim());
                    continue;
                }

                if (TestClass.Match(code) is { Success: true } declared)
                {
                    var indent = line.Length - line.TrimStart().Length;
                    if (indent <= currentIndent)
                    {
                        current = declared.Groups["name"].Value;
                        currentIndent = indent;
                        if (Regex.IsMatch(code, @"\bpartial\b"))
                        {
                            partial.Add(project + "|" + current);
                        }

                        if (attributes.Any(attribute => attribute.Replace(" ", string.Empty, StringComparison.Ordinal).Contains("[Trait(\"Speed\",\"Slow\")]", StringComparison.Ordinal)))
                        {
                            slow.Add(current);
                        }
                    }
                }
                else if (current is not null && TestMethod.Match(code) is { Success: true } method)
                {
                    var tests = attributes.Where(attribute => TestAttribute.IsMatch(attribute)).ToList();
                    if (tests.Count > 0 && !tests.Any(attribute => attribute.Contains("Skip", StringComparison.Ordinal)))
                    {
                        holders.Add(current + "." + method.Groups["name"].Value);
                        holders.Add(current);
                        if (!filesOf.TryGetValue(current, out var files))
                        {
                            filesOf[current] = files = new HashSet<string>(StringComparer.Ordinal);
                        }

                        files.Add(file);
                        if (!projectsOf.TryGetValue(current, out var projects))
                        {
                            projectsOf[current] = projects = new HashSet<string>(StringComparer.Ordinal);
                        }

                        projects.Add(project);
                    }
                }

                attributes.Clear();
            }
        }

        // A name that two test projects carry, or that two files of one project carry unless the class is partial there
        // (a partial class is one class in several files), is no holder: deleting either class would leave the bare name there.
        var shared = filesOf
            .Where(pair => projectsOf[pair.Key].Count > 1
                || (pair.Value.Count > 1 && !partial.Contains(projectsOf[pair.Key].Single() + "|" + pair.Key)))
            .Select(pair => pair.Key)
            .ToHashSet(StringComparer.Ordinal);
        return new TestIndex(holders, slow, shared);
    }

    /// <summary>The test project a source file is in: the part of its path after the folder tests.</summary>
    private static string ProjectOf(string file)
    {
        var parts = file.Replace('\\', '/').Split('/');
        var at = Array.IndexOf(parts, "tests");
        return at >= 0 && at + 1 < parts.Length ? parts[at + 1] : file;
    }

    /// <summary>Whether a holder of heldBy is there: a window script under tests/scripts, a row of the guard, or a test's name.</summary>
    private static bool HolderIsThere(string holder, TestIndex tests, Func<string, bool> fileExists, Func<string, bool> guardHas) =>
        holder.Contains('/') ? holder.StartsWith("tests/scripts/", StringComparison.Ordinal) && fileExists(holder)
        : GuardRow.IsMatch(holder) ? guardHas(holder)
        : tests.Holders.Contains(holder);

    /// <summary>The heldNote a list of holders calls for: none when a test of the quick set is among them.</summary>
    private static string? NoteDue(IReadOnlyList<string> heldBy, TestIndex tests)
    {
        if (heldBy.Count == 0)
        {
            return null;
        }

        var notScripts = heldBy.Where(holder => !holder.Contains('/')).ToList();
        if (notScripts.Count == 0)
        {
            return WindowScriptAlone;
        }

        return notScripts.All(holder => GuardRow.IsMatch(holder) || tests.Slow.Contains(holder.Split('.')[0])) ? SlowSetAlone : null;
    }

    /// <summary>
    /// The problems of the file itself: an entry with a member missing or empty, an id twice, out of its form, retired
    /// or out of its place in the sequence (which counts past the retired ids), an under that is no rule of
    /// docs/axKit/rules.json, a holder or a file of where that is not there, a holder whose class name is in
    /// <see cref="TestIndex.Shared"/> (two test classes carry it), a heldNote that is not the one its holders
    /// call for, an empty heldBy outside <see cref="NoTestYet"/>; a retired id out of its form, twice or without its reason.
    /// </summary>
    private static List<string> FileProblems(IReadOnlyList<Entry> entries, IReadOnlyList<Retired> retired, IReadOnlySet<string> ruleIds, TestIndex tests, Func<string, bool> fileExists, Func<string, bool> guardHas)
    {
        var problems = new List<string>();
        var retiredIds = retired.Select(each => each.Id).OfType<string>().ToHashSet(StringComparer.Ordinal);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var number = 0;
        for (var i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];
            do
            {
                number++;
            }
            while (retiredIds.Contains($"SR-{number}"));

            var name = string.IsNullOrWhiteSpace(entry.Id) ? $"entry {i + 1}" : entry.Id;
            foreach (var (member, value) in new[] { ("id", entry.Id), ("under", entry.Under), ("rule", entry.Rule), ("why", entry.Why), ("cost", entry.Cost), ("turnBack", entry.TurnBack) })
            {
                if (string.IsNullOrWhiteSpace(value))
                {
                    problems.Add($"{name}: no {member}");
                }
            }

            if (entry.HeldBy is null)
            {
                problems.Add($"{name}: no heldBy");
            }

            if (entry.Places is null)
            {
                problems.Add($"{name}: no places");
            }

            if (entry.Id is { } id && id.Trim().Length > 0)
            {
                if (!seen.Add(id))
                {
                    problems.Add($"{id}: a second entry of this id");
                }
                else if (!IdForm.IsMatch(id))
                {
                    problems.Add($"{id}: not of the form SR-<number>");
                }
                else if (retiredIds.Contains(id))
                {
                    problems.Add($"{id}: retired, and an id of a rule that went is never used again");
                }
                else if (id != $"SR-{number}")
                {
                    problems.Add($"{id}: the entry in place {i + 1} of the file, which is SR-{number}'s: ids go in order without a gap but the retired ones, and none is reused or renumbered");
                }
            }

            if (entry.Under is { } under && under.Trim().Length > 0 && !ruleIds.Contains(under))
            {
                problems.Add($"{name}: under '{under}', which is no rule of docs/axKit/rules.json");
            }

            foreach (var holder in entry.HeldBy ?? [])
            {
                if (!HolderIsThere(holder, tests, fileExists, guardHas))
                {
                    problems.Add($"{name}: heldBy '{holder}', which is no test class with a test in it, no test method with [Fact] or [Theory] and no Skip, no window script under tests/scripts and no row of the guard");
                }
                else if (!holder.Contains('/') && !GuardRow.IsMatch(holder) && tests.Shared.Contains(holder.Split('.')[0]))
                {
                    problems.Add($"{name}: heldBy '{holder}', and two test classes carry that name: name the class of the rule alone, and give the other another name");
                }
            }

            var due = NoteDue(entry.HeldBy ?? [], tests);
            if (entry.HeldNote != due)
            {
                problems.Add(due is null
                    ? $"{name}: heldNote '{entry.HeldNote}', and a test of the quick set holds it: take the note out"
                    : $"{name}: its holders run only outside a plain test.ps1: its heldNote is \"{due}\"");
            }

            foreach (var file in entry.Where)
            {
                if (!file.Contains('/') || !fileExists(file))
                {
                    problems.Add($"{name}: where '{file}', which is no file of the repository");
                }
            }

            if (entry.CheckSees is { } sees && sees.Trim().Length == 0)
            {
                problems.Add($"{name}: checkSees is empty or not a text: say which shapes its holders see and which they cannot, or take the member out");
            }
            else if (entry.CheckSees is not null && entry.HeldBy is { Count: 0 })
            {
                problems.Add($"{name}: checkSees, and heldBy is empty: the member says what a check sees, so name the check first");
            }

            foreach (var member in entry.Unknown ?? [])
            {
                problems.Add($"{name}: a member '{member}', which an entry does not have: the members are {string.Join(", ", Members)}");
            }

            if (entry.HeldBy is { Count: 0 } && !NoTestYet.ContainsKey(name))
            {
                problems.Add($"{name}: heldBy is empty: name what fails when the rule is broken, or, with no test yet, add the id to NoTestYet in SecurityRecordTests with the date it was reported");
            }
        }

        var retiredSeen = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < retired.Count; i++)
        {
            var name = string.IsNullOrWhiteSpace(retired[i].Id) ? $"retired {i + 1}" : retired[i].Id!;
            if (string.IsNullOrWhiteSpace(retired[i].Id) || !IdForm.IsMatch(retired[i].Id!))
            {
                problems.Add($"{name}: retired, and not of the form SR-<number>");
            }
            else if (!retiredSeen.Add(retired[i].Id!))
            {
                problems.Add($"{name}: retired twice");
            }

            if (string.IsNullOrWhiteSpace(retired[i].Why))
            {
                problems.Add($"{name}: retired without its why: say why the rule went and where it is written");
            }
        }

        problems.AddRange(NoTestYet.Keys.Where(id => !entries.Any(entry => entry.Id == id && entry.HeldBy is { Count: 0 })).Select(id => $"{id}: in NoTestYet of SecurityRecordTests, and the file has no entry of it with an empty heldBy: take it out of the list"));
        return problems;
    }

    /// <summary>Every comment of the sources that names a rule of the record; one in a string or a doc comment is none.</summary>
    private static List<Comment> Comments(IEnumerable<(string File, string[] Lines)> sources)
    {
        var comments = new List<Comment>();
        foreach (var (file, lines) in sources)
        {
            for (var i = 0; i < lines.Length; i++)
            {
                var comment = WriteSites.CommentOf(lines[i]);
                if (comment.StartsWith("///", StringComparison.Ordinal) || Marker.Match(comment) is not { Success: true } marker)
                {
                    continue;
                }

                comments.Add(new Comment(file, i + 1, marker.Groups["id"].Value, marker.Groups["words"].Value.Trim()));
            }
        }

        return comments;
    }

    /// <summary>The places of each rule as the comments give them: the files in ordinal order, "file (n)" where a file holds n of its comments, n more than one.</summary>
    private static Dictionary<string, List<string>> PlacesOf(IReadOnlyList<Comment> comments) =>
        comments.GroupBy(comment => comment.Id, StringComparer.Ordinal).ToDictionary(
            rule => rule.Key,
            rule => rule.GroupBy(comment => comment.File, StringComparer.Ordinal)
                .OrderBy(file => file.Key, StringComparer.Ordinal)
                .Select(file => file.Count() > 1 ? $"{file.Key} ({file.Count()})" : file.Key)
                .ToList(),
            StringComparer.Ordinal);

    /// <summary>
    /// Whether a comment's words are the rule's own first words: the sentence from its start, ended where a word of the
    /// sentence ends, five words at least or the whole sentence, and a full stop after them.
    /// </summary>
    private static bool WordsAreTheRules(string words, string rule)
    {
        if (!words.EndsWith('.'))
        {
            return false;
        }

        var body = words[..^1];
        if (body.Length == 0 || !rule.StartsWith(body, StringComparison.Ordinal))
        {
            return false;
        }

        if (rule.TrimEnd('.') == body)
        {
            return true;
        }

        var next = rule.Length > body.Length ? rule[body.Length] : ' ';
        return next is ' ' or ',' or ';' or ':' or '.' && body.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length >= 5;
    }

    /// <summary>
    /// The problems of the comments against the file: a comment naming no entry, a comment whose words are not the
    /// rule's first words, places that are not where the comments are, and an entry without a comment and without where,
    /// told with the rule's sentence and its reason.
    /// </summary>
    private static List<string> CommentProblems(IReadOnlyList<Entry> entries, IReadOnlyList<Comment> comments)
    {
        var problems = new List<string>();
        var byId = entries.Where(entry => entry.Id is not null).GroupBy(entry => entry.Id!, StringComparer.Ordinal).ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);
        foreach (var comment in comments)
        {
            if (!byId.TryGetValue(comment.Id, out var entry))
            {
                problems.Add($"{comment.File}:{comment.Line}: names {comment.Id}, which docs/axKit/security.json does not have");
                continue;
            }

            if (!WordsAreTheRules(comment.Words, entry.Rule ?? string.Empty))
            {
                problems.Add($"{comment.File}:{comment.Line}: the words after {comment.Id} are not its rule's first words (five at least, to the end of a word, or the whole sentence), ended by a full stop: \"{entry.Rule}\"");
            }
        }

        var places = PlacesOf(comments);
        foreach (var entry in entries.Where(entry => entry.Id is not null && entry.Places is not null))
        {
            var found = places.GetValueOrDefault(entry.Id!) ?? [];
            if (!entry.Places!.SequenceEqual(entry.Places!.Order(StringComparer.Ordinal)))
            {
                problems.Add($"{entry.Id}: places is not in ordinal order");
            }

            problems.AddRange(entry.Places!.Where(place => !found.Contains(place)).Select(place => $"{entry.Id}: places names '{place}', and the comments of the rule are not there in that number: they are in [{string.Join(", ", found)}]"));
            problems.AddRange(found.Where(place => !entry.Places!.Contains(place)).Select(place => $"{entry.Id}: '{place}' carries its comments, and places does not name it"));
        }

        var commented = comments.Select(comment => comment.Id).ToHashSet(StringComparer.Ordinal);
        foreach (var entry in entries.Where(entry => entry.Id is not null && !commented.Contains(entry.Id) && entry.Where.Count == 0))
        {
            problems.Add($"{entry.Id} has no '// Security rule {entry.Id}:' comment in src, and the record names no file in its where. Its rule: {entry.Rule} Why it is there: {entry.Why} Put the comment back on the line above the place that holds it, or, if the rule was meant to go, take it out of docs/axKit/security.json with the maintainer's word (its turnBack: {entry.TurnBack}).");
        }

        return problems;
    }

    /// <summary>Every comment of the sources, doc comments among them, that names an id of the deleted audits, as "file:line: the comment".</summary>
    private static List<string> OldIds(IEnumerable<(string File, string[] Lines)> sources)
    {
        var found = new List<string>();
        foreach (var (file, lines) in sources)
        {
            for (var i = 0; i < lines.Length; i++)
            {
                var comment = WriteSites.CommentOf(lines[i]);
                if (OldId.IsMatch(comment))
                {
                    found.Add($"{file}:{i + 1}: {comment.Trim()}");
                }
            }
        }

        return found;
    }

    /// <summary>The documents the old ids are looked for in: every .md under docs and src, and the root's SECURITY.md, PRIVACY.md and README.md, as paths from the root with their lines.</summary>
    private static IEnumerable<(string File, string[] Lines)> Documents(string root)
    {
        var files = new[] { "docs", "src" }
            .SelectMany(folder => Directory.GetFiles(Path.Combine(root, folder), "*.md", SearchOption.AllDirectories))
            .Concat(new[] { "SECURITY.md", "PRIVACY.md", "README.md" }.Select(name => Path.Combine(root, name)));
        foreach (var path in files.Order(StringComparer.Ordinal))
        {
            var relative = Path.GetRelativePath(root, path).Replace(Path.DirectorySeparatorChar, '/');
            if (relative.Contains("/bin/", StringComparison.Ordinal) || relative.Contains("/obj/", StringComparison.Ordinal))
            {
                continue;
            }

            yield return (relative, File.ReadAllLines(path));
        }
    }

    /// <summary>Every line of the documents, but those of <see cref="DatedRecords"/>, that names an id of the deleted audits, as "file:line: the line".</summary>
    private static List<string> OldIdsInDocuments(IEnumerable<(string File, string[] Lines)> documents)
    {
        var found = new List<string>();
        foreach (var (file, lines) in documents.Where(document => !DatedRecords.ContainsKey(document.File)))
        {
            for (var i = 0; i < lines.Length; i++)
            {
                if (OldId.IsMatch(lines[i]))
                {
                    found.Add($"{file}:{i + 1}: {lines[i].Trim()}");
                }
            }
        }

        return found;
    }

    /// <summary>Every comment of the sources, doc comments among them, that names a rule the file does not have (a security rule's id after the rule went), as "file:line: the comment".</summary>
    private static List<string> UnknownNames(IEnumerable<(string File, string[] Lines)> sources, IReadOnlySet<string> ids)
    {
        var found = new List<string>();
        foreach (var (file, lines) in sources)
        {
            for (var i = 0; i < lines.Length; i++)
            {
                var comment = WriteSites.CommentOf(lines[i]);
                if (RuleName.Matches(comment).Any(name => !ids.Contains(name.Value)))
                {
                    found.Add($"{file}:{i + 1}: {comment.Trim()}");
                }
            }
        }

        return found;
    }

    [Fact]
    public void The_file_holds_every_member_its_ids_in_order_its_rules_and_its_holders()
    {
        var entries = ReadEntries();

        var problems = FileProblems(
            entries,
            ReadRetired(),
            RuleIds(),
            IndexTests(WriteSites.Sources(Root, "tests")),
            file => File.Exists(Path.Combine(Root, file)),
            row => File.ReadAllText(Path.Combine(Root, "tools", "hooks", "claude-guard.json")).Contains($"\"{row}\"", StringComparison.Ordinal));

        Assert.True(problems.Count == 0, "docs/axKit/security.json does not hold:\n" + string.Join("\n", problems));
        Assert.Contains(entries, entry => entry.Id == "SR-1" && entry.Under == "tools-door");
    }

    [Fact]
    public void A_missing_member_a_wrong_id_an_unknown_rule_a_holder_not_there_a_wrong_note_and_an_empty_holder_list_are_found()
    {
        const string text = """
            {
              "rules": [
                { "id": "SR-1", "under": "trust", "rule": "r", "why": "w", "cost": "c", "turnBack": "t", "heldBy": [ "KnownTests", "KnownTests.Known_method", "KnownTests.Own_fact", "KnownTests.After_a_nested_class", "tests/scripts/known.txt", "G4" ], "places": [] },
                { "id": "SR-2", "under": "nothing", "rule": "", "why": "w", "turnBack": "t", "heldBy": [ "UnknownTests", "KnownTests.Unknown_method", "KnownTests.Not_a_test", "KnownTests.Skipped", "EmptyTests", "tests/scripts/unknown.txt", "tools/known.ps1", "G99" ], "where": [ "tools/unknown.ps1" ], "places": [] },
                { "id": "SR-2", "under": "trust", "rule": "r", "why": "w", "cost": "c", "turnBack": "t", "heldBy": [ "KnownTests" ], "places": [] },
                { "id": "SR-5", "under": "trust", "rule": "r", "why": "w", "cost": "c", "turnBack": "t", "heldBy": [], "places": [] },
                { "id": "S-5", "under": "trust", "rule": "r", "why": "w", "cost": "c", "turnBack": "t" },
                { "id": "SR-6", "under": "trust", "rule": "r", "why": "w", "cost": "c", "turnBack": "t", "heldBy": [ "tests/scripts/known.txt" ], "places": [] },
                { "id": "SR-7", "under": "trust", "rule": "r", "why": "w", "cost": "c", "turnBack": "t", "heldBy": [ "SlowTests.Slow_method", "G4" ], "heldNote": "in the slow set: runs on GitHub and with test.ps1 -All", "places": [] },
                { "id": "SR-8", "under": "trust", "rule": "r", "why": "w", "cost": "c", "turnBack": "t", "heldBy": [ "KnownTests", "SlowTests" ], "heldNote": "in the slow set: runs on GitHub and with test.ps1 -All", "places": [] }
              ]
            }
            """;
        string[] tests =
        [
            "public sealed class KnownTests",
            "{",
            "    [Fact]",
            "    public void Known_method()",
            "    // public void Unknown_method() in a comment is none",
            "    public void Not_a_test()",
            "    [GitFact]",
            "    public void Own_fact()",
            "    [Fact(Skip = \"later\")]",
            "    public void Skipped()",
            "    private sealed class Stand",
            "    {",
            "    }",
            "    [Theory]",
            "    [InlineData(1)]",
            "    public async Task After_a_nested_class(int n)",
            "}",
            "public sealed class EmptyTests",
            "{",
            "    public void Helper()",
            "}",
            "[Trait(\"Speed\", \"Slow\")]",
            "public sealed class SlowTests",
            "{",
            "    [Fact]",
            "    public void Slow_method()",
            "}",
        ];

        var problems = FileProblems(
            ParseEntries(text),
            ParseRetired(text),
            new HashSet<string>(["trust"], StringComparer.Ordinal),
            IndexTests([("tests/Planted.cs", tests)]),
            file => file is "tests/scripts/known.txt" or "tools/known.ps1",
            row => row == "G4");

        const string notThere = "which is no test class with a test in it, no test method with [Fact] or [Theory] and no Skip, no window script under tests/scripts and no row of the guard";
        Assert.Equal(
            [
                "SR-2: no rule",
                "SR-2: no cost",
                "SR-2: under 'nothing', which is no rule of docs/axKit/rules.json",
                $"SR-2: heldBy 'UnknownTests', {notThere}",
                $"SR-2: heldBy 'KnownTests.Unknown_method', {notThere}",
                $"SR-2: heldBy 'KnownTests.Not_a_test', {notThere}",
                $"SR-2: heldBy 'KnownTests.Skipped', {notThere}",
                $"SR-2: heldBy 'EmptyTests', {notThere}",
                $"SR-2: heldBy 'tests/scripts/unknown.txt', {notThere}",
                $"SR-2: heldBy 'tools/known.ps1', {notThere}",
                $"SR-2: heldBy 'G99', {notThere}",
                "SR-2: where 'tools/unknown.ps1', which is no file of the repository",
                "SR-2: a second entry of this id",
                "SR-5: the entry in place 4 of the file, which is SR-4's: ids go in order without a gap but the retired ones, and none is reused or renumbered",
                "SR-5: heldBy is empty: name what fails when the rule is broken, or, with no test yet, add the id to NoTestYet in SecurityRecordTests with the date it was reported",
                "S-5: no heldBy",
                "S-5: no places",
                "S-5: not of the form SR-<number>",
                "SR-6: its holders run only outside a plain test.ps1: its heldNote is \"a window script alone, which does not run on GitHub\"",
                "SR-8: heldNote 'in the slow set: runs on GitHub and with test.ps1 -All', and a test of the quick set holds it: take the note out",
            ],
            problems.Where(problem => !problem.Contains("in NoTestYet", StringComparison.Ordinal)));
    }

    [Fact]
    public void A_check_limit_that_is_empty_not_a_text_or_without_a_holder_and_a_member_an_entry_does_not_have_are_found()
    {
        const string text = """
            {
              "rules": [
                { "id": "SR-1", "under": "trust", "rule": "r", "why": "w", "cost": "c", "turnBack": "t", "heldBy": [ "KnownTests" ], "places": [], "checkSees": "Sees one shape; another is not seen." },
                { "id": "SR-2", "under": "trust", "rule": "r", "why": "w", "cost": "c", "turnBack": "t", "heldBy": [ "KnownTests" ], "places": [], "checkSees": " " },
                { "id": "SR-3", "under": "trust", "rule": "r", "why": "w", "cost": "c", "turnBack": "t", "heldBy": [ "KnownTests" ], "places": [], "checkSees": [ "a list" ] },
                { "id": "SR-4", "under": "trust", "rule": "r", "why": "w", "cost": "c", "turnBack": "t", "heldBy": [], "places": [], "checkSees": "Sees one shape." },
                { "id": "SR-5", "under": "trust", "rule": "r", "why": "w", "cost": "c", "turnBack": "t", "heldBy": [ "KnownTests" ], "places": [], "checksees": "misspelled" }
              ]
            }
            """;
        string[] tests = ["public sealed class KnownTests", "{", "    [Fact]", "    public void Known_method()", "}"];

        var problems = FileProblems(
            ParseEntries(text),
            ParseRetired(text),
            new HashSet<string>(["trust"], StringComparer.Ordinal),
            IndexTests([("tests/Planted.cs", tests)]),
            _ => false,
            _ => false);

        Assert.Equal(
            [
                "SR-2: checkSees is empty or not a text: say which shapes its holders see and which they cannot, or take the member out",
                "SR-3: checkSees is empty or not a text: say which shapes its holders see and which they cannot, or take the member out",
                "SR-4: checkSees, and heldBy is empty: the member says what a check sees, so name the check first",
                "SR-4: heldBy is empty: name what fails when the rule is broken, or, with no test yet, add the id to NoTestYet in SecurityRecordTests with the date it was reported",
                $"SR-5: a member 'checksees', which an entry does not have: the members are {string.Join(", ", Members)}",
            ],
            problems.Where(problem => !problem.Contains("in NoTestYet", StringComparison.Ordinal)));
    }

    [Fact]
    public void The_two_rules_whose_checks_see_some_shapes_say_so()
    {
        var entries = ReadEntries();
        foreach (var id in new[] { "SR-20", "SR-71" })
        {
            Assert.False(string.IsNullOrWhiteSpace(entries.Single(entry => entry.Id == id).CheckSees), id + ": its check sees only some shapes, and checkSees does not say which");
        }
    }

    [Fact]
    public void The_ids_count_past_the_retired_ones_and_a_retired_id_used_again_twice_without_its_why_or_out_of_form_is_found()
    {
        const string text = """
            {
              "retired": [
                { "id": "SR-2", "why": "w" },
                { "id": "SR-2", "why": "w" },
                { "id": "SR-5", "why": "" },
                { "id": "X-1", "why": "w" }
              ],
              "rules": [
                { "id": "SR-1", "under": "trust", "rule": "r", "why": "w", "cost": "c", "turnBack": "t", "heldBy": [ "KnownTests" ], "places": [] },
                { "id": "SR-3", "under": "trust", "rule": "r", "why": "w", "cost": "c", "turnBack": "t", "heldBy": [ "KnownTests" ], "places": [] },
                { "id": "SR-2", "under": "trust", "rule": "r", "why": "w", "cost": "c", "turnBack": "t", "heldBy": [ "KnownTests" ], "places": [] },
                { "id": "SR-6", "under": "trust", "rule": "r", "why": "w", "cost": "c", "turnBack": "t", "heldBy": [ "KnownTests" ], "places": [] }
              ]
            }
            """;
        string[] tests = ["public sealed class KnownTests", "{", "    [Fact]", "    public void Known_method()", "}"];

        var problems = FileProblems(
            ParseEntries(text),
            ParseRetired(text),
            new HashSet<string>(["trust"], StringComparer.Ordinal),
            IndexTests([("tests/Planted.cs", tests)]),
            _ => false,
            _ => false);

        Assert.Equal(
            [
                "SR-2: retired, and an id of a rule that went is never used again",
                "SR-2: retired twice",
                "SR-5: retired without its why: say why the rule went and where it is written",
                "X-1: retired, and not of the form SR-<number>",
            ],
            problems.Where(problem => !problem.Contains("in NoTestYet", StringComparison.Ordinal)));
    }

    [Fact]
    public void A_holder_whose_class_name_two_files_of_tests_carry_is_found_and_a_partial_class_is_not()
    {
        const string text = """
            {
              "rules": [
                { "id": "SR-1", "under": "trust", "rule": "r", "why": "w", "cost": "c", "turnBack": "t", "heldBy": [ "TwiceTests", "TwiceTests.Known_method", "PartialTests", "AcrossTests" ], "places": [] }
              ]
            }
            """;
        string[] one = ["public sealed class TwiceTests", "{", "    [Fact]", "    public void Known_method()", "}", "public sealed partial class PartialTests", "{", "    [Fact]", "    public void Part_a()", "}", "public sealed partial class AcrossTests", "{", "    [Fact]", "    public void Across_a()", "}"];
        string[] other = ["public sealed class TwiceTests", "{", "    [Fact]", "    public void Other_method()", "}", "public sealed partial class PartialTests", "{", "    [Fact]", "    public void Part_b()", "}"];
        string[] third = ["public sealed class AcrossTests", "{", "    [Fact]", "    public void Across_b()", "}"];

        var problems = FileProblems(
            ParseEntries(text),
            ParseRetired(text),
            new HashSet<string>(["trust"], StringComparer.Ordinal),
            IndexTests([("tests/ProjA/One.cs", one), ("tests/ProjA/Other.cs", other), ("tests/ProjB/Third.cs", third)]),
            _ => false,
            _ => false);

        Assert.Equal(
            [
                "SR-1: heldBy 'TwiceTests', and two test classes carry that name: name the class of the rule alone, and give the other another name",
                "SR-1: heldBy 'TwiceTests.Known_method', and two test classes carry that name: name the class of the rule alone, and give the other another name",
                "SR-1: heldBy 'AcrossTests', and two test classes carry that name: name the class of the rule alone, and give the other another name",
            ],
            problems.Where(problem => !problem.Contains("in NoTestYet", StringComparison.Ordinal)));
    }

    [Fact]
    public void Every_rule_has_its_comment_in_src_and_every_comment_names_a_rule_in_its_words()
    {
        var entries = ReadEntries();
        var comments = Comments(WriteSites.Sources(Root));

        var problems = CommentProblems(entries, comments);

        Assert.True(problems.Count == 0, "The security record and the comments in src do not agree:\n" + string.Join("\n", problems));
        Assert.Contains(comments, comment => comment.Id == "SR-1");
    }

    [Fact]
    public void A_missing_comment_says_the_rule_and_why_and_a_comment_of_no_rule_of_other_words_or_of_other_places_is_found()
    {
        IReadOnlyList<Entry> entries =
        [
            new("SR-1", "trust", "A door is closed until the user opens it, and stays so.", "A program would read the window.", "c", "never", ["KnownTests"], [], null, ["src/AxKit.Core/Planted.cs (4)"]),
            new("SR-2", "trust", "No file is written in a run.", "A write changes what runs later.", "c", "the maintainer's", ["KnownTests"], [], null, []),
            new("SR-3", "trust", "Held by a script alone.", "w", "c", "t", ["KnownTests"], ["tools/outside-check.ps1"], null, []),
            new("SR-4", "trust", "Short.", "w", "c", "t", ["KnownTests"], [], null, ["src/B.cs", "src/A.cs", "src/AxKit.Core/Planted.cs"]),
        ];
        (string, string[]) planted = ("src/AxKit.Core/Planted.cs",
        [
            "    // Security rule SR-1: A door is closed until the user opens it.",
            "    // Security rule SR-1: A door is closed",
            "    // Security rule SR-1: A window is closed.",
            "    // Security rule SR-9: Not in the file.",
            "    var said = \"// Security rule SR-2: No file is written.\";",
            "    /// <summary>// Security rule SR-2: No file is written.</summary>",
            "    return Check(); // Security rule SR-1: A door is closed until.",
            "    // Security rule SR-1: A door is closed.",
            "    // Security rule SR-1: A door is closed until the us.",
            "    // Security rule SR-4: Short.",
        ]);

        var comments = Comments([planted]);
        var problems = CommentProblems(entries, comments);

        Assert.Equal(8, comments.Count);
        const string notWords = "are not its rule's first words (five at least, to the end of a word, or the whole sentence), ended by a full stop: \"A door is closed until the user opens it, and stays so.\"";
        Assert.Equal(
            [
                $"src/AxKit.Core/Planted.cs:2: the words after SR-1 {notWords}",
                $"src/AxKit.Core/Planted.cs:3: the words after SR-1 {notWords}",
                "src/AxKit.Core/Planted.cs:4: names SR-9, which docs/axKit/security.json does not have",
                $"src/AxKit.Core/Planted.cs:8: the words after SR-1 {notWords}",
                $"src/AxKit.Core/Planted.cs:9: the words after SR-1 {notWords}",
                "SR-1: places names 'src/AxKit.Core/Planted.cs (4)', and the comments of the rule are not there in that number: they are in [src/AxKit.Core/Planted.cs (6)]",
                "SR-1: 'src/AxKit.Core/Planted.cs (6)' carries its comments, and places does not name it",
                "SR-4: places is not in ordinal order",
                "SR-4: places names 'src/B.cs', and the comments of the rule are not there in that number: they are in [src/AxKit.Core/Planted.cs]",
                "SR-4: places names 'src/A.cs', and the comments of the rule are not there in that number: they are in [src/AxKit.Core/Planted.cs]",
                "SR-2 has no '// Security rule SR-2:' comment in src, and the record names no file in its where. Its rule: No file is written in a run. Why it is there: A write changes what runs later. Put the comment back on the line above the place that holds it, or, if the rule was meant to go, take it out of docs/axKit/security.json with the maintainer's word (its turnBack: the maintainer's).",
            ],
            problems);
    }

    [Fact]
    public void No_comment_in_src_or_tests_names_a_deleted_audit()
    {
        var found = OldIds(WriteSites.Sources(Root).Concat(WriteSites.Sources(Root, "tests")));

        Assert.True(found.Count == 0, "A comment names an id of an audit that was deleted (its document is gone; the record is docs/axKit/security.json): give the place its '// Security rule SR-n:' comment where it holds a rule of the record, else take the id out and keep the explanation:\n" + string.Join("\n", found));
    }

    [Fact]
    public void An_old_audit_id_is_found_in_a_comment_and_a_doc_comment_and_nowhere_else()
    {
        string[] lines =
        [
            "        // " + "S" + "-3: cmd.exe would read the name's & as a command.",
            "    /// The run's secret (security audit " + "S" + "-11), handed to its windows alone.",
            "        var x = 1; // clamped (" + "S" + "-41).",
            "        Assert.True(ConvertStringSidToSidW(\"" + "S" + "-1-16-4096\", out var sid));",
            "        // The SID " + "S" + "-1-16-4096 is Low integrity.",
            "        // Security rule SR-3: No file is written.",
            "        // AS-1 and S-x are none.",
            "        var said = \"" + "S" + "-12\";",
        ];

        var found = OldIds([("src/Planted.cs", lines)]);

        Assert.Equal(["src/Planted.cs:1", "src/Planted.cs:2", "src/Planted.cs:3"], found.Select(each => each[..each.IndexOf(": ", StringComparison.Ordinal)]));
    }

    [Fact]
    public void No_document_names_a_deleted_audit()
    {
        var found = OldIdsInDocuments(Documents(Root));

        Assert.True(found.Count == 0, "A document names an id of an audit that was deleted (the record is docs/axKit/security.json): write the rule's SR id where a rule of the record is meant, else take the id out and keep the sentence true; a dated record kept as written goes into DatedRecords of SecurityRecordTests with its reason:\n" + string.Join("\n", found));
    }

    [Fact]
    public void An_old_audit_id_is_found_in_a_document_and_not_in_a_dated_record()
    {
        (string, string[])[] documents =
        [
            ("docs/axKit/planted.md", ["The door (" + "S" + "-11) is closed.", "The SID " + "S" + "-1-16-4096 is none, nor SR-11 nor AS-1."]),
            ("docs/axKit/road-to-6.md", ["Decided: " + "S" + "-5 holds."]),
        ];

        var found = OldIdsInDocuments(documents);

        Assert.Equal(["docs/axKit/planted.md:1"], found.Select(each => each[..each.IndexOf(": ", StringComparison.Ordinal)]));
    }

    [Fact]
    public void Every_rule_a_comment_in_src_or_tests_names_is_in_the_file()
    {
        var ids = ReadEntries().Select(entry => entry.Id).OfType<string>().ToHashSet(StringComparer.Ordinal);

        var found = UnknownNames(WriteSites.Sources(Root).Concat(WriteSites.Sources(Root, "tests")), ids);

        Assert.True(found.Count == 0, "A comment names a rule docs/axKit/security.json does not have: name the rule that holds there, or take the name out:\n" + string.Join("\n", found));
    }

    [Fact]
    public void The_page_says_every_point_of_the_threat_model()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(Root, "docs", "axKit", "security.json")));
        var page = File.ReadAllLines(Path.Combine(Root, "docs", "axKit", "security.md"));
        var points = document.RootElement.GetProperty("threatModel").EnumerateArray().Select(point => $"- {Text(point, "id")}: {Text(point, "says")} Decisions: ").ToList();

        Assert.Equal(["TM-1", "TM-2", "TM-3", "TM-4", "TM-5", "TM-6"], document.RootElement.GetProperty("threatModel").EnumerateArray().Select(point => Text(point, "id")));
        Assert.All(points, point => Assert.Single(page, line => line.StartsWith(point, StringComparison.Ordinal)));
    }

    [Fact]
    public void A_comment_naming_a_rule_the_file_lacks_is_found_and_a_string_is_not()
    {
        string[] lines =
        [
            "    /// The run's secret (security rule SR-2), handed to its windows alone.",
            "        // SR-9: cmd.exe by its full path.",
            "        var x = 1; // see SR-1 and SR-12.",
            "        // SR-1: known.",
            "        var said = \"SR-9\";",
            "        // XSR-9 and SR-9-1 are none.",
        ];

        var found = UnknownNames([("src/Planted.cs", lines)], new HashSet<string>(["SR-1", "SR-2"], StringComparer.Ordinal));

        Assert.Equal(["src/Planted.cs:2", "src/Planted.cs:3"], found.Select(each => each[..each.IndexOf(": ", StringComparison.Ordinal)]));
    }
}
