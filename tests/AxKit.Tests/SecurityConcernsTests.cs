using System.Text.Json;
using System.Text.RegularExpressions;

namespace AxKit.Tests;

/// <summary>
/// The security concerns (docs/axKit/security-concerns.json, written into docs/axKit/security-concerns.md by
/// tools/security-concerns.ps1): the level above the security record, by concern. This class holds the file to the
/// record and to the code: its two closed lists (the decisions and who could bring a concern about) as they stand
/// here, in their order; every id whole, SC-1, SC-2, ... in the file's order past the ids of concerns that went (its
/// member retired, each with its reason, none used again); every concern with its members, its decision and its who
/// of the lists, and its why, cost and remains of more than a few words; every rule a concern names a rule of
/// docs/axKit/security.json that has not been retired there, and every rule of that file under at least one concern,
/// so that the page is complete for what is built; a concern that is refused or said held by a rule; a concern that
/// is asked or asked-once with its confirmation, whose type and member are declared in src and whose words are a
/// section of a document that is there, and no other concern with one; a concern whose yes lasts (asked-once) with
/// how the yes is taken back, and no other with that; every decidedBy naming a date or a document; and every place
/// of where a document of the repository that holds the sections named, each whole (AX-11.5 is not found in
/// AX-11.5a). The sources are read through <see cref="WriteSites"/>, as every check
/// of the sources reads them; every check has a planted case.
/// </summary>
[Trait("Holds", "documents")]
public sealed class SecurityConcernsTests
{
    /// <summary>The closed list of decisions, in the order the page groups them by.</summary>
    private static readonly string[] Decisions = ["accepted", "said", "asked-once", "asked", "refused", "outside", "open"];

    /// <summary>The closed list of who could bring a concern about.</summary>
    private static readonly string[] Actors = ["ai-with-tools", "handed-workflow", "ai-with-shell", "program-as-him", "his-own-slip", "axkit-fault", "other-account-or-network", "stranger", "axkit-as-designed"];

    /// <summary>The decisions that raise a confirmation: these have one, and no other has.</summary>
    private static readonly string[] Asking = ["asked", "asked-once"];

    /// <summary>The decision whose yes lasts: such a concern says how the yes is taken back, and no other does.</summary>
    private const string YesLasts = "asked-once";

    /// <summary>What a decidedBy names: a date, or a document of the repository by its path.</summary>
    private static readonly Regex DateOrDocument = new(@"\b[0-9]{4}-[0-9]{2}-[0-9]{2}\b|[\w./-]*\w\.md\b", RegexOptions.CultureInvariant);

    /// <summary>The decisions that say axKit stops or says something: a rule of the record holds each such concern.</summary>
    private static readonly string[] HeldByARule = ["refused", "said"];

    /// <summary>The fewest words of a why: two sentences at least.</summary>
    private const int WhyAtLeast = 15;

    /// <summary>The fewest words of a cost and of a remains: more than a few.</summary>
    private const int WordsAtLeast = 4;

    /// <summary>The form of a concern's id.</summary>
    private static readonly Regex IdForm = new(@"^SC-[1-9][0-9]*$", RegexOptions.CultureInvariant);

    /// <summary>A type's declaration in a source.</summary>
    private static readonly Regex TypeDeclared = new(@"\b(?:class|record|struct)\s+(?<name>\w+)", RegexOptions.CultureInvariant);

    /// <summary>The modifiers a member's declaration starts with; the member's name follows what it gives back.</summary>
    private const string MemberStart = @"^\s*(?:(?:public|private|protected|internal|static|async|override|virtual|sealed|partial|new|readonly)\s+)+[\w<>\[\],.?()\s]*?\b";

    /// <summary>The place that raises a confirmation, and the section that gives its words; a member missing or not a text is null.</summary>
    private sealed record Confirmation(string? Type, string? Member, string? Words);

    /// <summary>A concern of the file, each member as it was read; a member that is missing or not of its kind is null.</summary>
    private sealed record Concern(string? Id, string? Text, IReadOnlyList<string>? Who, string? Decision, string? Why, string? DecidedBy, IReadOnlyList<string>? Rules, bool HasConfirmation, Confirmation? Confirmation, bool HasTakenBack, string? TakenBack, string? Cost, string? Remains, IReadOnlyList<string>? Where);

    /// <summary>An id of a concern that went, with the reason it went.</summary>
    private sealed record Retired(string? Id, string? Why);

    /// <summary>The file: the ids of its two lists in their order, its retired ids and its concerns.</summary>
    private sealed record ConcernsFile(IReadOnlyList<string> Decisions, IReadOnlyList<string> Actors, IReadOnlyList<Retired> Retired, IReadOnlyList<Concern> Concerns);

    private static string Root => SourceTexts.RepositoryRoot();

    private static string? Text(JsonElement entry, string name) =>
        entry.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static List<string>? List(JsonElement entry, string name) =>
        entry.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Array
            ? value.EnumerateArray().Select(each => each.ValueKind == JsonValueKind.String ? each.GetString() ?? string.Empty : string.Empty).ToList()
            : null;

    /// <summary>The ids of a list of the file whose entries each have an id (decisions, actors); none when the member is missing.</summary>
    private static List<string> Ids(JsonElement root, string name) =>
        root.TryGetProperty(name, out var list) && list.ValueKind == JsonValueKind.Array
            ? list.EnumerateArray().Select(each => each.ValueKind == JsonValueKind.Object ? Text(each, "id") ?? string.Empty : string.Empty).ToList()
            : [];

    private static ConcernsFile Parse(string text)
    {
        using var document = JsonDocument.Parse(text);
        var root = document.RootElement;
        var retired = root.TryGetProperty("retired", out var gone) && gone.ValueKind == JsonValueKind.Array
            ? gone.EnumerateArray().Select(each => new Retired(Text(each, "id"), Text(each, "why"))).ToList()
            : [];
        var concerns = new List<Concern>();
        foreach (var entry in root.GetProperty("concerns").EnumerateArray())
        {
            var has = entry.TryGetProperty("confirmation", out var confirmation) && confirmation.ValueKind != JsonValueKind.Null;
            concerns.Add(new Concern(
                Text(entry, "id"),
                Text(entry, "concern"),
                List(entry, "who"),
                Text(entry, "decision"),
                Text(entry, "why"),
                Text(entry, "decidedBy"),
                List(entry, "rules"),
                has,
                has && confirmation.ValueKind == JsonValueKind.Object ? new Confirmation(Text(confirmation, "type"), Text(confirmation, "member"), Text(confirmation, "words")) : null,
                entry.TryGetProperty("takenBack", out var takenBack) && takenBack.ValueKind != JsonValueKind.Null,
                Text(entry, "takenBack"),
                Text(entry, "cost"),
                Text(entry, "remains"),
                List(entry, "where")));
        }

        return new ConcernsFile(Ids(root, "decisions"), Ids(root, "actors"), retired, concerns);
    }

    private static ConcernsFile ReadFile() => Parse(File.ReadAllText(Path.Combine(Root, "docs", "axKit", "security-concerns.json")));

    /// <summary>The ids of docs/axKit/security.json: its rules in the file's order, and the ids it has retired.</summary>
    private static (List<string> Rules, HashSet<string> Retired) RecordIds()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(Root, "docs", "axKit", "security.json")));
        var rules = document.RootElement.GetProperty("rules").EnumerateArray().Select(rule => Text(rule, "id") ?? string.Empty).ToList();
        var retired = document.RootElement.TryGetProperty("retired", out var gone) && gone.ValueKind == JsonValueKind.Array
            ? gone.EnumerateArray().Select(each => Text(each, "id") ?? string.Empty).ToHashSet(StringComparer.Ordinal)
            : [];
        return (rules, retired);
    }

    /// <summary>
    /// Whether the sources declare a member in a type: a file that declares the type (a partial class is declared in
    /// each of its files) holds a declaration of the member, a method, a property or a field. Read off the code of
    /// each line, so that a name in a comment or a string declares nothing.
    /// </summary>
    private static Func<string, string, bool> MemberIndex(IEnumerable<(string File, string[] Lines)> sources)
    {
        var filesOfType = new Dictionary<string, List<string[]>>(StringComparer.Ordinal);
        foreach (var (_, lines) in sources)
        {
            var code = lines.Select(WriteSites.CodeOf).ToArray();
            foreach (var name in code.SelectMany(line => TypeDeclared.Matches(line).Select(match => match.Groups["name"].Value)).Distinct(StringComparer.Ordinal))
            {
                if (!filesOfType.TryGetValue(name, out var files))
                {
                    filesOfType[name] = files = [];
                }

                files.Add(code);
            }
        }

        return (type, member) =>
        {
            if (!filesOfType.TryGetValue(type, out var files) || !Regex.IsMatch(member, @"^\w+$", RegexOptions.CultureInvariant))
            {
                return false;
            }

            var declared = new Regex(MemberStart + Regex.Escape(member) + @"\s*(?:\(|<|=>|\{|=|;|$)", RegexOptions.CultureInvariant);
            return files.Any(file => file.Any(line => declared.IsMatch(line) && !TypeDeclared.IsMatch(line)));
        };
    }

    /// <summary>
    /// What is wrong with a place a concern names: "a document" or "a document, then its sections or headings with a
    /// comma and a space between them". The document is a file of the repository, and it holds each part whole: as
    /// written, with no letter or digit before it and none after it, nor a full stop and a digit, so that AX-11.5 is
    /// not found in AX-11.5a or AX-11.51, nor K-2 in K-2.1.
    /// </summary>
    private static List<string> PlaceProblems(string place, Func<string, string?> document)
    {
        var cut = place.IndexOf(' ', StringComparison.Ordinal);
        var path = cut < 0 ? place : place[..cut];
        var text = document(path);
        if (text is null)
        {
            return [$"'{path}', which is no file of the repository"];
        }

        return cut < 0
            ? []
            : [.. place[(cut + 1)..].Split(", ", StringSplitOptions.RemoveEmptyEntries).Where(part => !HoldsWhole(text, part)).Select(part => $"'{part}', which {path} does not hold")];
    }

    /// <summary>Whether a text holds a part whole (see <see cref="PlaceProblems"/>).</summary>
    private static bool HoldsWhole(string text, string part) =>
        Regex.IsMatch(text, @"(?<![A-Za-z0-9])" + Regex.Escape(part) + @"(?![A-Za-z0-9]|\.[0-9])", RegexOptions.CultureInvariant);

    private static int Words(string? text) => (text ?? string.Empty).Split([' ', '\n', '\r', '\t'], StringSplitOptions.RemoveEmptyEntries).Length;

    /// <summary>
    /// The problems of the file: a list that is not the closed one, a concern with a member missing or too short, an id
    /// twice, out of its form, retired or out of its place, a decision or a who outside its list, a rule that is not
    /// in the record, is retired there or is named twice, a refused or said concern held by no rule, a confirmation
    /// missing where one is raised, there where none is, or naming a member src does not declare, a place that is no
    /// document or lacks its section; a retired id out of its form, twice or without its reason; and every rule of the
    /// record that stands under no concern.
    /// </summary>
    private static List<string> FileProblems(ConcernsFile file, IReadOnlyList<string> ruleIds, IReadOnlySet<string> retiredRules, Func<string, string, bool> memberIsThere, Func<string, string?> document)
    {
        var problems = new List<string>();
        if (!file.Decisions.SequenceEqual(Decisions))
        {
            problems.Add($"decisions is [{string.Join(", ", file.Decisions)}], and the closed list, in the page's order, is [{string.Join(", ", Decisions)}]");
        }

        if (!file.Actors.SequenceEqual(Actors))
        {
            problems.Add($"actors is [{string.Join(", ", file.Actors)}], and the closed list is [{string.Join(", ", Actors)}]");
        }

        var retiredIds = file.Retired.Select(each => each.Id).OfType<string>().ToHashSet(StringComparer.Ordinal);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var number = 0;
        for (var i = 0; i < file.Concerns.Count; i++)
        {
            var concern = file.Concerns[i];
            do
            {
                number++;
            }
            while (retiredIds.Contains($"SC-{number}"));

            var name = string.IsNullOrWhiteSpace(concern.Id) ? $"concern {i + 1}" : concern.Id;
            foreach (var (member, value) in new[] { ("id", concern.Id), ("concern", concern.Text), ("decision", concern.Decision), ("why", concern.Why), ("decidedBy", concern.DecidedBy), ("cost", concern.Cost), ("remains", concern.Remains) })
            {
                if (string.IsNullOrWhiteSpace(value))
                {
                    problems.Add($"{name}: no {member}");
                }
            }

            foreach (var (member, list) in new[] { ("who", concern.Who), ("rules", concern.Rules), ("where", concern.Where) })
            {
                if (list is null)
                {
                    problems.Add($"{name}: no {member}");
                }
            }

            if (concern.Id is { } id && id.Trim().Length > 0)
            {
                if (!seen.Add(id))
                {
                    problems.Add($"{id}: a second concern of this id");
                }
                else if (!IdForm.IsMatch(id))
                {
                    problems.Add($"{id}: not of the form SC-<number>");
                }
                else if (retiredIds.Contains(id))
                {
                    problems.Add($"{id}: retired, and an id of a concern that went is never used again");
                }
                else if (id != $"SC-{number}")
                {
                    problems.Add($"{id}: the concern in place {i + 1} of the file, which is SC-{number}'s: ids go in order without a gap but the retired ones, and none is reused or renumbered");
                }
            }

            if (!string.IsNullOrWhiteSpace(concern.Decision) && !Decisions.Contains(concern.Decision))
            {
                problems.Add($"{name}: decision '{concern.Decision}', which is none of [{string.Join(", ", Decisions)}]");
            }

            if (concern.Who is { Count: 0 })
            {
                problems.Add($"{name}: who is empty: name who could bring it about");
            }

            foreach (var actor in (concern.Who ?? []).Distinct(StringComparer.Ordinal))
            {
                if (!Actors.Contains(actor))
                {
                    problems.Add($"{name}: who '{actor}', which is none of [{string.Join(", ", Actors)}]");
                }

                if (concern.Who!.Count(each => each == actor) > 1)
                {
                    problems.Add($"{name}: who '{actor}' twice");
                }
            }

            foreach (var (member, value, atLeast) in new[] { ("why", concern.Why, WhyAtLeast), ("cost", concern.Cost, WordsAtLeast), ("remains", concern.Remains, WordsAtLeast) })
            {
                if (!string.IsNullOrWhiteSpace(value) && Words(value) < atLeast)
                {
                    problems.Add($"{name}: its {member} is {Words(value)} word(s), and {atLeast} at least say something");
                }
            }

            if (!string.IsNullOrWhiteSpace(concern.DecidedBy) && !DateOrDocument.IsMatch(concern.DecidedBy))
            {
                problems.Add($"{name}: its decidedBy names no date and no document: say whose decision it was and when, or the document that states it");
            }

            foreach (var rule in (concern.Rules ?? []).Distinct(StringComparer.Ordinal))
            {
                if (retiredRules.Contains(rule))
                {
                    problems.Add($"{name}: rule '{rule}', which docs/axKit/security.json has retired");
                }
                else if (!ruleIds.Contains(rule))
                {
                    problems.Add($"{name}: rule '{rule}', which is no rule of docs/axKit/security.json");
                }

                if (concern.Rules!.Count(each => each == rule) > 1)
                {
                    problems.Add($"{name}: rule '{rule}' twice");
                }
            }

            if (concern.Rules is { Count: 0 } && HeldByARule.Contains(concern.Decision ?? string.Empty))
            {
                problems.Add($"{name}: decision '{concern.Decision}' and no rule: name the rule of docs/axKit/security.json that holds it, or the decision is another");
            }

            if (Asking.Contains(concern.Decision ?? string.Empty))
            {
                if (concern.Confirmation is not { } confirmation)
                {
                    problems.Add($"{name}: decision '{concern.Decision}' and no confirmation: name the type and the member that raise it and the section that gives its words");
                }
                else
                {
                    foreach (var (member, value) in new[] { ("type", confirmation.Type), ("member", confirmation.Member), ("words", confirmation.Words) })
                    {
                        if (string.IsNullOrWhiteSpace(value))
                        {
                            problems.Add($"{name}: its confirmation has no {member}");
                        }
                    }

                    if (!string.IsNullOrWhiteSpace(confirmation.Type) && !string.IsNullOrWhiteSpace(confirmation.Member) && !memberIsThere(confirmation.Type, confirmation.Member))
                    {
                        problems.Add($"{name}: its confirmation is raised by '{confirmation.Type}.{confirmation.Member}', and no file of src that declares {confirmation.Type} declares {confirmation.Member}: name the member that raises it now");
                    }

                    if (!string.IsNullOrWhiteSpace(confirmation.Words))
                    {
                        problems.AddRange(PlaceProblems(confirmation.Words, document).Select(problem => $"{name}: its confirmation's words are in {problem}"));
                    }
                }
            }
            else if (concern.HasConfirmation)
            {
                problems.Add($"{name}: decision '{concern.Decision}' and a confirmation: only a concern that is asked or asked-once raises one");
            }

            if (concern.Decision == YesLasts)
            {
                if (Words(concern.TakenBack) < WordsAtLeast)
                {
                    problems.Add($"{name}: decision '{YesLasts}' and no takenBack of {WordsAtLeast} words at least: say how the yes is taken back, by a command of a window or only by a file");
                }
            }
            else if (concern.HasTakenBack)
            {
                problems.Add($"{name}: decision '{concern.Decision}' and a takenBack: only a yes that lasts is taken back");
            }

            if (concern.Where is { Count: 0 })
            {
                problems.Add($"{name}: where is empty: name the document and the section that state it");
            }

            foreach (var place in concern.Where ?? [])
            {
                problems.AddRange(PlaceProblems(place, document).Select(problem => $"{name}: where names {problem}"));
            }
        }

        var retiredSeen = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < file.Retired.Count; i++)
        {
            var name = string.IsNullOrWhiteSpace(file.Retired[i].Id) ? $"retired {i + 1}" : file.Retired[i].Id!;
            if (string.IsNullOrWhiteSpace(file.Retired[i].Id) || !IdForm.IsMatch(file.Retired[i].Id!))
            {
                problems.Add($"{name}: retired, and not of the form SC-<number>");
            }
            else if (!retiredSeen.Add(file.Retired[i].Id!))
            {
                problems.Add($"{name}: retired twice");
            }

            if (string.IsNullOrWhiteSpace(file.Retired[i].Why))
            {
                problems.Add($"{name}: retired without its why: say why the concern went");
            }
        }

        var under = file.Concerns.SelectMany(concern => concern.Rules ?? []).ToHashSet(StringComparer.Ordinal);
        problems.AddRange(ruleIds.Where(rule => !under.Contains(rule)).Select(rule => $"{rule}: a rule of docs/axKit/security.json that stands under no concern: name it in the rules of the concern it protects against, or write the concern"));
        return problems;
    }

    [Fact]
    public void The_file_holds_its_lists_its_ids_its_rules_its_confirmations_and_every_rule_of_the_record()
    {
        var file = ReadFile();
        var (rules, retired) = RecordIds();
        var memberIsThere = MemberIndex(WriteSites.Sources(Root));

        var problems = FileProblems(
            file,
            rules,
            retired,
            memberIsThere,
            path => File.Exists(Path.Combine(Root, path)) ? File.ReadAllText(Path.Combine(Root, path)) : null);

        Assert.True(problems.Count == 0, "docs/axKit/security-concerns.json does not hold:\n" + string.Join("\n", problems));
        // The check looked at something: the record gave its rules, the file has a concern of every decision (an open
        // one may be none some day), and the sources gave their members.
        Assert.True(rules.Count > 100, "docs/axKit/security.json gave fewer rules than it has");
        Assert.Contains(file.Concerns, concern => concern.Id == "SC-1" && concern.Decision == "asked-once" && concern.Confirmation is { Type: "AxKitToolsSetup", Member: "AskRead" });
        Assert.All(Decisions.Where(decision => decision != "open"), decision => Assert.Contains(file.Concerns, concern => concern.Decision == decision));
        Assert.True(memberIsThere("AxKitForm", "HasConsent"));
        Assert.False(memberIsThere("AxKitForm", "NoSuchMemberOfTheWindow"));
    }

    [Fact]
    public void A_wrong_list_id_decision_who_rule_confirmation_or_place_a_thin_text_and_a_rule_under_no_concern_are_found()
    {
        const string text = """
            {
              "decisions": [ { "id": "accepted" }, { "id": "asked" } ],
              "actors": [ { "id": "ai-with-tools" }, { "id": "handed-workflow" }, { "id": "ai-with-shell" }, { "id": "program-as-him" }, { "id": "his-own-slip" }, { "id": "axkit-fault" }, { "id": "other-account-or-network" }, { "id": "stranger" }, { "id": "axkit-as-designed" } ],
              "retired": [ { "id": "SC-2", "why": "w" }, { "id": "SC-2", "why": "w" }, { "id": "SC-9", "why": "" }, { "id": "X-1", "why": "w" } ],
              "concerns": [
                { "id": "SC-1", "concern": "c", "who": [ "ai-with-tools" ], "decision": "asked", "why": "one two three four five six seven eight nine ten eleven twelve thirteen fourteen fifteen", "decidedBy": "the design, 2026-01-01", "rules": [ "SR-1" ], "confirmation": { "type": "Window", "member": "Ask", "words": "docs/known.md K-1" }, "cost": "one two three four", "remains": "one two three four", "where": [ "docs/known.md K-1, The model", "docs/known.md" ] },
                { "id": "SC-3", "concern": "c", "who": [ "ai-with-tools", "ai-with-tools", "nobody" ], "decision": "allowed", "why": "too short a why", "decidedBy": "the design, 2026-01-01", "rules": [ "SR-1", "SR-1", "SR-7", "SR-9" ], "confirmation": null, "cost": "none", "remains": "one two three four", "where": [ "docs/unknown.md K-1", "docs/known.md K-1, K-9, K-2, K-3", "known" ] },
                { "id": "SC-3", "who": [], "decision": "refused", "why": "one two three four five six seven eight nine ten eleven twelve thirteen fourteen fifteen", "decidedBy": "the design, 2026-01-01", "rules": [], "confirmation": { "type": "Window", "member": "Ask", "words": "docs/known.md K-1" }, "cost": "one two three four", "remains": "one two three four", "where": [] },
                { "id": "SC-2", "concern": "c", "who": [ "his-own-slip" ], "decision": "asked-once", "why": "one two three four five six seven eight nine ten eleven twelve thirteen fourteen fifteen", "decidedBy": "the design, 2026-01-01", "rules": [], "cost": "one two three four", "remains": "one two three four", "where": [ "docs/known.md" ] },
                { "id": "S-6", "concern": "c", "who": [ "his-own-slip" ], "decision": "asked", "why": "one two three four five six seven eight nine ten eleven twelve thirteen fourteen fifteen", "decidedBy": "the design, 2026-01-01", "rules": [], "confirmation": { "type": "Window", "member": "Gone", "words": "docs/known.md K-9" }, "takenBack": "by the consent file alone", "cost": "one two three four", "remains": "one two three four", "where": [ "docs/known.md" ] },
                { "id": "SC-8", "concern": "c", "decision": "said", "why": "one two three four five six seven eight nine ten eleven twelve thirteen fourteen fifteen", "decidedBy": "the design, 2026-01-01", "rules": [], "confirmation": { "type": "Window" }, "cost": "one two three four", "remains": "one two three four" },
                { "id": "SC-7", "concern": "c", "who": [ "his-own-slip" ], "decision": "asked", "why": "one two three four five six seven eight nine ten eleven twelve thirteen fourteen fifteen", "decidedBy": "someone, some day", "rules": [], "confirmation": { "type": "Window" }, "cost": "one two three four", "remains": "one two three four", "where": [ "docs/known.md" ] }
              ]
            }
            """;

        var problems = FileProblems(
            Parse(text),
            ["SR-1", "SR-2", "SR-3"],
            new HashSet<string>(["SR-7"], StringComparer.Ordinal),
            (type, member) => type == "Window" && member == "Ask",
            path => path == "docs/known.md" ? "K-1 and K-2a, K-3.1 and the heading The model" : null);

        const string decisions = "[accepted, said, asked-once, asked, refused, outside, open]";
        const string actors = "[ai-with-tools, handed-workflow, ai-with-shell, program-as-him, his-own-slip, axkit-fault, other-account-or-network, stranger, axkit-as-designed]";
        Assert.Equal(
            [
                $"decisions is [accepted, asked], and the closed list, in the page's order, is {decisions}",
                $"SC-3: decision 'allowed', which is none of {decisions}",
                "SC-3: who 'ai-with-tools' twice",
                $"SC-3: who 'nobody', which is none of {actors}",
                "SC-3: its why is 4 word(s), and 15 at least say something",
                "SC-3: its cost is 1 word(s), and 4 at least say something",
                "SC-3: rule 'SR-1' twice",
                "SC-3: rule 'SR-7', which docs/axKit/security.json has retired",
                "SC-3: rule 'SR-9', which is no rule of docs/axKit/security.json",
                "SC-3: where names 'docs/unknown.md', which is no file of the repository",
                "SC-3: where names 'K-9', which docs/known.md does not hold",
                "SC-3: where names 'K-2', which docs/known.md does not hold",
                "SC-3: where names 'K-3', which docs/known.md does not hold",
                "SC-3: where names 'known', which is no file of the repository",
                "SC-3: no concern",
                "SC-3: a second concern of this id",
                "SC-3: who is empty: name who could bring it about",
                "SC-3: decision 'refused' and no rule: name the rule of docs/axKit/security.json that holds it, or the decision is another",
                "SC-3: decision 'refused' and a confirmation: only a concern that is asked or asked-once raises one",
                "SC-3: where is empty: name the document and the section that state it",
                "SC-2: retired, and an id of a concern that went is never used again",
                "SC-2: decision 'asked-once' and no confirmation: name the type and the member that raise it and the section that gives its words",
                "SC-2: decision 'asked-once' and no takenBack of 4 words at least: say how the yes is taken back, by a command of a window or only by a file",
                "S-6: not of the form SC-<number>",
                "S-6: its confirmation is raised by 'Window.Gone', and no file of src that declares Window declares Gone: name the member that raises it now",
                "S-6: its confirmation's words are in 'K-9', which docs/known.md does not hold",
                "S-6: decision 'asked' and a takenBack: only a yes that lasts is taken back",
                "SC-8: no who",
                "SC-8: no where",
                "SC-8: the concern in place 6 of the file, which is SC-7's: ids go in order without a gap but the retired ones, and none is reused or renumbered",
                "SC-8: decision 'said' and no rule: name the rule of docs/axKit/security.json that holds it, or the decision is another",
                "SC-8: decision 'said' and a confirmation: only a concern that is asked or asked-once raises one",
                "SC-7: the concern in place 7 of the file, which is SC-8's: ids go in order without a gap but the retired ones, and none is reused or renumbered",
                "SC-7: its decidedBy names no date and no document: say whose decision it was and when, or the document that states it",
                "SC-7: its confirmation has no member",
                "SC-7: its confirmation has no words",
                "SC-2: retired twice",
                "SC-9: retired without its why: say why the concern went",
                "X-1: retired, and not of the form SC-<number>",
                "SR-2: a rule of docs/axKit/security.json that stands under no concern: name it in the rules of the concern it protects against, or write the concern",
                "SR-3: a rule of docs/axKit/security.json that stands under no concern: name it in the rules of the concern it protects against, or write the concern",
            ],
            problems);
    }

    [Fact]
    public void A_member_is_found_where_a_file_that_declares_its_type_declares_it_and_nowhere_else()
    {
        (string, string[])[] sources =
        [
            ("src/A/Window.cs",
            [
                "public partial class Window",
                "{",
                "    private void Ask(string what) => Show(what);",
                "    // private void Commented() is none",
                "    var said = \"private void Quoted()\";",
                "    Called(1);",
                "    internal bool Held { get; }",
                "    private static readonly int Count = 1;",
                "    private sealed record Row(string Name);",
                "}",
            ]),
            ("src/A/Window.More.cs", ["public partial class Window", "{", "    protected internal async Task<bool> AskLater<T>(T what)", "}"]),
            ("src/B/Other.cs", ["public static class Other", "{", "    public static void Elsewhere()", "}"]),
        ];

        var memberIsThere = MemberIndex(sources);

        Assert.True(memberIsThere("Window", "Ask"));
        Assert.True(memberIsThere("Window", "AskLater"));
        Assert.True(memberIsThere("Window", "Held"));
        Assert.True(memberIsThere("Window", "Count"));
        Assert.True(memberIsThere("Other", "Elsewhere"));
        Assert.False(memberIsThere("Window", "Elsewhere"));
        Assert.False(memberIsThere("Window", "Commented"));
        Assert.False(memberIsThere("Window", "Quoted"));
        Assert.False(memberIsThere("Window", "Called"));
        Assert.False(memberIsThere("Window", "Row"));
        Assert.False(memberIsThere("Window", "As"));
        Assert.False(memberIsThere("Missing", "Ask"));
        Assert.False(memberIsThere("Window", "Ask("));
    }
}
