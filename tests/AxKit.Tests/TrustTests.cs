using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AxKit.Core;
using AxKit.Core.Contracts;

namespace AxKit.Tests;

/// <summary>
/// The table of trust (docs/axKit/trust.json, written into docs/axKit/trust.md by tools/trust.ps1): the protected
/// apps with their states, the stored data (the database as the one unit, the member databases), the proved askers,
/// the secure channel, the acts kept for proved askers and the proposals
/// (the maintainer, 2026-12-25: the decisions written down and the list of protected apps kept clear). This class
/// holds the documents and the code to the table. The specification: SPEC AX-11.25 names the protected apps that are
/// built, those decided and not built, and the apps whose decision is pending ("none" for an empty list), in three
/// sentences, and each list is the table's, both ways. The plan: statement 75 names every app of the table's three lists. The table of
/// capabilities: an app of the bundle is marked protected there exactly when the table has it as a protected app,
/// and the item windows there are the table's ordinary apps with an inbox and its pending apps. The code: an app is a
/// sensitive app (<see cref="App.Sensitive"/>) exactly when the table marks it built or says that it left
/// the list and is still sensitive in code, and an app is of the bundle exactly when the table says so. The
/// decisions: every protected app, the stored data, every proved asker, part of the channel, act, the proposals and every app with an inbox
/// names at least one decision, and each is there: a statement of the plan's permissions, a section of the
/// specification, an id of the table of capabilities, or an answer or a design with its date and its words. What
/// is proposed and under analysis (the table's seventh list, which the maintainer may take back) is never written as
/// decided: its entries have the state of a proposal and name where they were said, and no decided entry has that
/// state or names a proposal as its decision. The contract of release 6: the protected apps are those AppTable calls
/// protected, both ways. Every check has its planted case.
/// </summary>
[Trait("Holds", "protected-and-proved")]
public sealed class TrustTests
{
    /// <summary>The state of an app the code treats as protected today.</summary>
    private const string Built = "built";

    /// <summary>The state of what is only proposed: on every entry of the table's list of what is proposed, and on no other entry.</summary>
    private const string Proposed = "proposed, under analysis";

    /// <summary>What a sentence of SPEC AX-11.25 says in place of names when its list is empty.</summary>
    private const string None = "none";

    /// <summary>The sentences of SPEC AX-11.25 that name its three lists, each ended by a full stop.</summary>
    private const string SpecBuilt = "The protected apps that are built: ";

    private const string SpecDecided = "The protected apps that are decided and not built: ";

    private const string SpecPending = "The decision of the maintainer that is pending: ";

    /// <summary>A date as a decision writes it.</summary>
    private static readonly Regex Date = new(@"^[0-9]{4}-[0-9]{2}-[0-9]{2}$", RegexOptions.CultureInvariant);

    /// <summary>The line a statement of the plan's permissions starts with: its number, a letter after it for a statement added later.</summary>
    private static readonly Regex StatementStart = new(@"^\s*(?<n>[0-9]+a?)\. ", RegexOptions.CultureInvariant | RegexOptions.Multiline);

    /// <summary>The line a section of the specification starts with.</summary>
    private static readonly Regex SectionStart = new(@"^- (?<id>[A-Z]+-[0-9]+(\.[0-9]+[a-z]?)?) \*\*", RegexOptions.CultureInvariant | RegexOptions.Multiline);

    /// <summary>An app as the code has it: its name and whether it is a sensitive app.</summary>
    private sealed record CodeApp(string Name, bool Sensitive);

    private static string Root => SourceTexts.RepositoryRoot();

    private static string Read(params string[] parts) => File.ReadAllText(Path.Combine([Root, .. parts])).ReplaceLineEndings("\n");

    private static string Table => Read("docs", "axKit", "trust.json");

    private static string Spec => Read("docs", "axKit", "SPEC.md");

    private static string Plan => Read("docs", "axKit", "plan.md");

    private static string Capabilities => Read("docs", "axKit", "capabilities.json");

    private static List<CodeApp> CodeApps => Dispatch.Apps.Select(app => new CodeApp(app.Name, app.Sensitive)).ToList();

    [Fact]
    public void The_specification_the_plan_and_the_table_of_capabilities_name_the_protected_apps_of_the_table()
    {
        var problems = DocumentProblems(Table, Spec, Plan, Capabilities);
        Assert.True(problems.Count == 0, "The documents and docs/axKit/trust.json disagree:" + Environment.NewLine + string.Join(Environment.NewLine, problems));
    }

    [Fact]
    public void An_app_marked_built_is_a_sensitive_app_in_code_and_no_other_app_is()
    {
        var problems = CodeProblems(Table, CodeApps);
        Assert.True(problems.Count == 0, "The code and docs/axKit/trust.json disagree:" + Environment.NewLine + string.Join(Environment.NewLine, problems));
    }

    /// <summary>The apps of the table under their names in release 6, where the contract has another (the join of 2026-12-31).</summary>
    private static readonly Dictionary<string, string> NameOf6 = new(StringComparer.Ordinal) { ["axPass"] = "axVault" };

    [Fact]
    public void The_protected_apps_are_those_of_the_contract_table_of_the_apps()
    {
        Assert.Empty(ContractProblems(Table, AppTable.Rows));

        // Each side changed alone.
        var gone = Changed(table => ProtectedApps(table).RemoveAt(IndexOf(ProtectedApps(table), "axClipboard")));
        Assert.Equal(["axClipboard is protected in AppTable, and docs/axKit/trust.json does not have it as a protected app."], ContractProblems(gone, AppTable.Rows));
        var opened = AppTable.Rows.Select(row => row.Id == AppId.Vault ? row with { Access = AppAccess.Ordinary } : row).ToList();
        Assert.Equal(["axVault is a protected app of docs/axKit/trust.json, and AppTable does not say so."], ContractProblems(Table, opened));
    }

    private static List<string> ContractProblems(string tableText, IReadOnlyList<AppRow> rows)
    {
        var trusted = ProtectedApps(JsonNode.Parse(tableText)!).Select(app => app!["app"]!.GetValue<string>()).Select(name => NameOf6.GetValueOrDefault(name, name)).ToHashSet(StringComparer.Ordinal);
        var contract = rows.Where(row => row.Access == AppAccess.Protected).Select(row => row.Name).ToHashSet(StringComparer.Ordinal);
        return
        [
            .. trusted.Except(contract).Order(StringComparer.Ordinal).Select(name => $"{name} is a protected app of docs/axKit/trust.json, and AppTable does not say so."),
            .. contract.Except(trusted).Order(StringComparer.Ordinal).Select(name => $"{name} is protected in AppTable, and docs/axKit/trust.json does not have it as a protected app."),
        ];
    }

    [Fact]
    public void Every_entry_names_a_decision_that_is_there()
    {
        var problems = DecisionProblems(Table, Spec, Plan, Capabilities);
        Assert.True(problems.Count == 0, "docs/axKit/trust.json names a decision that is not there, or none:" + Environment.NewLine + string.Join(Environment.NewLine, problems));
    }

    [Fact]
    public void A_table_that_disagrees_with_the_documents_is_refused()
    {
        // A protected app the specification does not name, in each of the two lists, and one it names that went.
        var added = Changed(table => ProtectedApps(table).Add(JsonNode.Parse("""{ "app": "axCalc", "inBundle": true, "state": "decided, not built", "holds": "Sums.", "decided": [ { "in": "plan", "at": "75" } ] }""")));
        Assert.Contains("axCalc is decided and not built in the table, and SPEC AX-11.25 does not name it so.", DocumentProblems(added, Spec, Plan, Capabilities));
        Assert.Contains("axCalc is a protected app of the table, and plan statement 75 does not name it.", DocumentProblems(added, Spec, Plan, Capabilities));
        Assert.Contains("axCalc: protected is False in docs/axKit/capabilities.json, and the table has it as a protected app.", DocumentProblems(added, Spec, Plan, Capabilities));

        var gone = Changed(table => ProtectedApps(table).RemoveAt(IndexOf(ProtectedApps(table), "axClipboard")));
        Assert.Contains("SPEC AX-11.25 names axClipboard as built, and the table does not.", DocumentProblems(gone, Spec, Plan, Capabilities));
        Assert.Contains("axClipboard: protected is True in docs/axKit/capabilities.json, and the table does not have it as a protected app.", DocumentProblems(gone, Spec, Plan, Capabilities));

        // A decided app said to be built: the specification's two lists both differ.
        var promoted = Changed(table => ProtectedApp(table, "axHelp")["state"] = Built);
        var found = DocumentProblems(promoted, Spec, Plan, Capabilities);
        Assert.Contains("axHelp is built in the table, and SPEC AX-11.25 does not name it so.", found);
        Assert.Contains("SPEC AX-11.25 names axHelp as decided and not built, and the table does not.", found);

        // An app whose decision is pending that the specification does not name so, where it says none.
        var waiting = Changed(table => table["protected"]!["pending"]!.AsArray().Add(JsonNode.Parse("""{ "app": "axCalc", "inBundle": true, "waitsFor": "His answer.", "decided": [ { "in": "plan", "at": "75" } ] }""")));
        found = DocumentProblems(waiting, Spec, Plan, Capabilities);
        Assert.Contains("axCalc is pending in the table, and SPEC AX-11.25 does not name it so.", found);
        Assert.Contains("axCalc is pending or not protected in the table, and plan statement 75 does not name it.", found);

        // An item window the table does not have as an app with an inbox, and an inbox app that is no item window.
        var closed = Changed(table => table["proposals"]!["inboxApps"]!.AsArray().RemoveAt(IndexOf(table["proposals"]!["inboxApps"]!.AsArray(), "axList")));
        Assert.Contains("axList is an item window in docs/axKit/capabilities.json, and the table has it neither as an ordinary app with an inbox nor as pending.", DocumentProblems(closed, Spec, Plan, Capabilities));

        var inbox = Changed(table => table["proposals"]!["inboxApps"]!.AsArray().Add(JsonNode.Parse("""{ "app": "axCalc", "state": "decided, not built", "says": "Sums.", "decided": [ { "in": "plan", "at": "74" } ] }""")));
        Assert.Contains("axCalc is an ordinary app with an inbox in the table, and no item window in docs/axKit/capabilities.json.", DocumentProblems(inbox, Spec, Plan, Capabilities));

        // A specification without its sentence.
        var silent = Regex.Replace(Spec, @"The\s+protected\s+apps\s+that\s+are\s+built:", "The protected apps:", RegexOptions.CultureInvariant);
        Assert.Contains($"SPEC AX-11.25 does not hold the sentence that starts \"{SpecBuilt.Trim()}\".", DocumentProblems(Table, silent, Plan, Capabilities));
    }

    [Fact]
    public void What_is_proposed_and_under_analysis_is_never_written_as_decided()
    {
        var problems = ProposedProblems(Table);
        Assert.True(problems.Count == 0, "docs/axKit/trust.json writes what is proposed as decided, or the reverse:" + Environment.NewLine + string.Join(Environment.NewLine, problems));

        // A proposal given the state of a decision, one that names a decision, and one that says nowhere it was said.
        var decided = Changed(table => Proposal(table, "PR-1")["state"] = "decided, not built");
        Assert.Contains("The proposal 'PR-1' has the state 'decided, not built': what is proposed and under analysis is never written as decided.", ProposedProblems(decided));

        var cited = Changed(table => Proposal(table, "PR-1")["decided"] = Decisions("""{ "in": "plan", "at": "75" }"""));
        Assert.Contains("The proposal 'PR-1' names a decision: what is proposed names where it was said, in the member said.", ProposedProblems(cited));

        var unsaid = Changed(table => Proposal(table, "PR-1")["said"] = new JsonArray());
        Assert.Contains("The proposal 'PR-1' does not name where it was said.", ProposedProblems(unsaid));

        // An entry of the decided lists given the state of a proposal: a protected app, an asker, the channel.
        var app = Changed(table => ProtectedApp(table, "axWorkflow")["state"] = Proposed);
        Assert.Contains("axWorkflow has the state 'proposed, under analysis': what is only proposed stands in the list of what is proposed, never among what is decided.", ProposedProblems(app));

        var asker = Changed(table => Asker(table, "inbox")["state"] = Proposed);
        Assert.Contains("The asker 'inbox' has the state 'proposed, under analysis': what is only proposed stands in the list of what is proposed, never among what is decided.", ProposedProblems(asker));

        var channel = Changed(table => table["channel"]!["state"] = Proposed);
        Assert.Contains("The secure channel has the state 'proposed, under analysis': what is only proposed stands in the list of what is proposed, never among what is decided.", ProposedProblems(channel));

        var data = Changed(table => table["databases"]!["state"] = Proposed);
        Assert.Contains("The stored data has the state 'proposed, under analysis': what is only proposed stands in the list of what is proposed, never among what is decided.", ProposedProblems(data));

        // An act that names a proposal as the decision it comes from.
        var rests = Changed(table => Act(table, "RA-10")["decided"] = Decisions("""{ "in": "proposed", "at": "PR-1" }"""));
        Assert.Contains("The act 'RA-10' names a decision of the kind 'proposed': the kinds are plan, spec, capabilities, answer and design.", DecisionProblems(rests, Spec, Plan, Capabilities));
    }

    [Fact]
    public void A_table_that_disagrees_with_the_code_is_refused()
    {
        var apps = CodeApps;

        // An app marked built that the code does not treat so, and one the code treats so that the table does not.
        var promoted = Changed(table => ProtectedApp(table, "axHelp")["state"] = Built);
        Assert.Contains("axHelp is marked built, and the code does not treat it as a sensitive app (Dispatch.App.Sensitive).", CodeProblems(promoted, apps));

        var demoted = Changed(table => ProtectedApp(table, "axPass")["state"] = "decided, not built");
        Assert.Contains("axPass is a sensitive app in code (Dispatch.App.Sensitive), and the table neither marks it built nor says that it left the list and is still sensitive in code.", CodeProblems(demoted, apps));

        // An app that left the list, said to be out of the code's list while it is still on it, and the reverse.
        var left = Changed(table => NotProtected(table, "axChatLocal")["stillSensitiveInCode"] = false);
        Assert.Contains("axChatLocal is a sensitive app in code (Dispatch.App.Sensitive), and the table neither marks it built nor says that it left the list and is still sensitive in code.", CodeProblems(left, apps));

        var still = Changed(table => NotProtected(table, "axList")["stillSensitiveInCode"] = true);
        Assert.Contains("axList is said to be still sensitive in code, and the code does not treat it as a sensitive app (Dispatch.App.Sensitive).", CodeProblems(still, apps));

        // The code changed and the table did not: an app the table says is not built, sensitive in code.
        var built = apps.Select(app => app.Name == "axHelp" ? app with { Sensitive = true } : app).ToList();
        Assert.Contains("axHelp is a sensitive app in code (Dispatch.App.Sensitive), and the table neither marks it built nor says that it left the list and is still sensitive in code.", CodeProblems(Table, built));

        // An app said to be of the bundle that is not, and the reverse.
        var early = Changed(table => ProtectedApp(table, "axInbox")["inBundle"] = true);
        Assert.Contains("axInbox is said to be an app of the bundle, and Dispatch.Apps does not have it.", CodeProblems(early, apps));

        var late = Changed(table => ProtectedApp(table, "axWorkflow")["inBundle"] = false);
        Assert.Contains("axWorkflow is said not to be an app of the bundle, and Dispatch.Apps has it.", CodeProblems(late, apps));
    }

    [Fact]
    public void An_entry_without_a_decision_that_is_there_is_refused()
    {
        // A proved asker and an act kept for one, each without its decisions.
        var asker = Changed(table => Asker(table, "inbox")["decided"] = new JsonArray());
        Assert.Contains("The asker 'inbox' names no decision.", DecisionProblems(asker, Spec, Plan, Capabilities));

        var act = Changed(table => Act(table, "RA-3").AsObject().Remove("decided"));
        Assert.Contains("The act 'RA-3' names no decision.", DecisionProblems(act, Spec, Plan, Capabilities));

        // The stored data, the database as the one unit, without its decisions.
        var data = Changed(table => table["databases"]!.AsObject().Remove("decided"));
        Assert.Contains("The stored data names no decision.", DecisionProblems(data, Spec, Plan, Capabilities));

        // A decision of each kind that is not there.
        var statement = Changed(table => Act(table, "RA-2")["decided"] = Decisions("""{ "in": "plan", "at": "450" }"""));
        Assert.Contains("The act 'RA-2' names plan statement 450, which docs/axKit/plan.md does not have under its permissions.", DecisionProblems(statement, Spec, Plan, Capabilities));

        var section = Changed(table => Asker(table, "proved-axhelp")["decided"] = Decisions("""{ "in": "spec", "at": "AX-11.99" }"""));
        Assert.Contains("The asker 'proved-axhelp' names SPEC AX-11.99, which docs/axKit/SPEC.md does not have.", DecisionProblems(section, Spec, Plan, Capabilities));

        var row = Changed(table => Act(table, "RA-2")["decided"] = Decisions("""{ "in": "capabilities", "at": "AE-99" }"""));
        Assert.Contains("The act 'RA-2' names AE-99, which docs/axKit/capabilities.json does not have.", DecisionProblems(row, Spec, Plan, Capabilities));

        var answer = Changed(table => Act(table, "RA-1")["decided"] = Decisions("""{ "in": "answer", "at": "2026-12-25", "question": "", "answer": "Yes." }"""));
        Assert.Contains("The act 'RA-1' names an answer without its date, its question or its words.", DecisionProblems(answer, Spec, Plan, Capabilities));

        var design = Changed(table => table["channel"]!["parts"]![0]!["decided"] = Decisions("""{ "in": "design", "at": "today", "what": "A design." }"""));
        Assert.Contains("The channel's part 'key' names a design without its date or its words.", DecisionProblems(design, Spec, Plan, Capabilities));

        var kind = Changed(table => ProtectedApp(table, "axPass")["decided"] = Decisions("""{ "in": "memory", "at": "75" }"""));
        Assert.Contains("axPass names a decision of the kind 'memory': the kinds are plan, spec, capabilities, answer and design.", DecisionProblems(kind, Spec, Plan, Capabilities));

        // An act for an asker that is not proved, and a proved asker with no act.
        var stranger = Changed(table => Act(table, "RA-6")["askers"] = new JsonArray("program"));
        Assert.Contains("The act 'RA-6' names the asker 'program', which is none of the proved askers.", DecisionProblems(stranger, Spec, Plan, Capabilities));

        var idle = Changed(table => Act(table, "RA-8")["askers"] = new JsonArray("proved-axhelp"));
        Assert.Contains("The asker 'inbox' has no act kept for it.", DecisionProblems(idle, Spec, Plan, Capabilities));
    }

    /// <summary>The table with one change made to it.</summary>
    private static string Changed(Action<JsonNode> change)
    {
        var table = JsonNode.Parse(Table)!;
        change(table);
        return table.ToJsonString();
    }

    private static JsonArray Decisions(string one) => [JsonNode.Parse(one)];

    private static JsonArray ProtectedApps(JsonNode table) => table["protected"]!["apps"]!.AsArray();

    private static int IndexOf(JsonArray list, string app) => list.Select((entry, index) => (entry, index)).First(each => Word(each.entry, "app") == app).index;

    private static JsonNode ProtectedApp(JsonNode table, string app) => ProtectedApps(table).First(entry => Word(entry, "app") == app)!;

    private static JsonNode NotProtected(JsonNode table, string app) => table["protected"]!["notProtected"]!.AsArray().First(entry => Word(entry, "app") == app)!;

    private static JsonNode Asker(JsonNode table, string id) => table["askers"]!["proved"]!.AsArray().First(entry => Word(entry, "id") == id)!;

    private static JsonNode Act(JsonNode table, string id) => table["acts"]!["reserved"]!.AsArray().First(entry => Word(entry, "id") == id)!;

    private static JsonNode Proposal(JsonNode table, string id) => table["proposed"]!["entries"]!.AsArray().First(entry => Word(entry, "id") == id)!;

    /// <summary>A text member of an entry; empty when it is missing or no text.</summary>
    private static string Word(JsonNode? entry, string name) =>
        entry is JsonObject && entry[name] is JsonValue value && value.TryGetValue<string>(out var text) ? text : string.Empty;

    /// <summary>A member of an entry that is true.</summary>
    private static bool Flag(JsonNode? entry, string name) =>
        entry is JsonObject && entry[name] is JsonValue value && value.TryGetValue<bool>(out var flag) && flag;

    /// <summary>The entries of a list of the table; none when the member is missing.</summary>
    private static List<JsonNode> Items(JsonNode? list) => list is JsonArray array ? array.Where(entry => entry is not null).Select(entry => entry!).ToList() : [];

    /// <summary>The text of SPEC AX-11.25, its line breaks and indents made single spaces; empty when the section is not there.</summary>
    private static string ProtectedSection(string spec)
    {
        var starts = SectionStart.Matches(spec);
        var start = starts.FirstOrDefault(match => match.Groups["id"].Value == "AX-11.25");
        if (start is null)
        {
            return string.Empty;
        }

        var next = starts.FirstOrDefault(match => match.Index > start.Index);
        var text = spec[start.Index..(next?.Index ?? spec.Length)];
        return Regex.Replace(text, @"\s+", " ", RegexOptions.CultureInvariant);
    }

    /// <summary>The names a sentence of the section lists after <paramref name="opening"/>, to its full stop; null when the sentence is not there.</summary>
    private static List<string>? Listed(string section, string opening)
    {
        var at = section.IndexOf(opening, StringComparison.Ordinal);
        if (at < 0)
        {
            return null;
        }

        var from = at + opening.Length;
        var end = section.IndexOf('.', from);
        var list = end < 0 ? section[from..] : section[from..end];
        var names = list.Replace(" and ", ", ", StringComparison.Ordinal).Split(", ", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        return names is [None] ? [] : names;
    }

    /// <summary>The plan's statements of the permissions: from that heading to the next of its level.</summary>
    private static string Permissions(string plan)
    {
        var start = plan.IndexOf("\n### The permissions", StringComparison.Ordinal);
        if (start < 0)
        {
            return string.Empty;
        }

        var end = plan.IndexOf("\n### ", start + 1, StringComparison.Ordinal);
        return end < 0 ? plan[start..] : plan[start..end];
    }

    /// <summary>One statement of the plan's permissions, to the start of the next; empty when it is not there.</summary>
    private static string Statement(string plan, string number)
    {
        var permissions = Permissions(plan);
        var starts = StatementStart.Matches(permissions);
        var start = starts.FirstOrDefault(match => match.Groups["n"].Value == number);
        if (start is null)
        {
            return string.Empty;
        }

        var next = starts.FirstOrDefault(match => match.Index > start.Index);
        return permissions[start.Index..(next?.Index ?? permissions.Length)];
    }

    /// <summary>
    /// Where the specification, the plan and the table of capabilities do not name the apps of the table as it has
    /// them: SPEC AX-11.25's three lists against the table's, both ways; plan statement 75 without an app of the
    /// table; the flag protected of an app in capabilities.json against the table's protected apps, both ways; and
    /// the item windows there against the table's ordinary apps with an inbox and its pending apps.
    /// </summary>
    private static List<string> DocumentProblems(string tableText, string spec, string plan, string capabilitiesText)
    {
        var problems = new List<string>();
        var table = JsonNode.Parse(tableText)!;
        var apps = Items(table["protected"]?["apps"]);
        var built = apps.Where(app => Word(app, "state") == Built).Select(app => Word(app, "app")).ToList();
        var decided = apps.Where(app => Word(app, "state") != Built).Select(app => Word(app, "app")).ToList();
        var pending = Items(table["protected"]?["pending"]).Select(app => Word(app, "app")).ToList();
        var notProtected = Items(table["protected"]?["notProtected"]).Select(app => Word(app, "app")).ToList();
        var inboxApps = Items(table["proposals"]?["inboxApps"]).Select(app => Word(app, "app")).ToList();

        var section = ProtectedSection(spec);
        (string Opening, string Kind, List<string> Names)[] lists =
        [
            (SpecBuilt, "built", built),
            (SpecDecided, "decided and not built", decided),
            (SpecPending, "pending", pending),
        ];
        foreach (var (opening, kind, names) in lists)
        {
            var listed = Listed(section, opening);
            if (listed is null)
            {
                problems.Add($"SPEC AX-11.25 does not hold the sentence that starts \"{opening.Trim()}\".");
                continue;
            }

            problems.AddRange(names.Where(name => !listed.Contains(name)).Select(name => $"{name} is {kind} in the table, and SPEC AX-11.25 does not name it so."));
            problems.AddRange(listed.Where(name => !names.Contains(name)).Select(name => $"SPEC AX-11.25 names {name} as {kind}, and the table does not."));
        }

        var statement = Regex.Replace(Statement(plan, "75"), @"\s+", " ", RegexOptions.CultureInvariant);
        problems.AddRange(built.Concat(decided).Where(name => !statement.Contains(name, StringComparison.Ordinal)).Select(name => $"{name} is a protected app of the table, and plan statement 75 does not name it."));
        problems.AddRange(pending.Concat(notProtected).Where(name => !statement.Contains(name, StringComparison.Ordinal)).Select(name => $"{name} is pending or not protected in the table, and plan statement 75 does not name it."));

        var capabilities = JsonNode.Parse(capabilitiesText)!;
        foreach (var entry in Items(capabilities["apps"]))
        {
            var name = Word(entry, "app");
            var inTable = built.Contains(name) || decided.Contains(name);
            if (Flag(entry, "protected") && !inTable)
            {
                problems.Add($"{name}: protected is True in docs/axKit/capabilities.json, and the table does not have it as a protected app.");
            }

            if (Flag(entry, "itemWindow") && !inboxApps.Contains(name) && !pending.Contains(name))
            {
                problems.Add($"{name} is an item window in docs/axKit/capabilities.json, and the table has it neither as an ordinary app with an inbox nor as pending.");
            }
        }

        var listedThere = Items(capabilities["apps"]).ToDictionary(entry => Word(entry, "app"), entry => entry, StringComparer.Ordinal);
        foreach (var app in apps.Where(app => Flag(app, "inBundle")))
        {
            var name = Word(app, "app");
            if (!listedThere.TryGetValue(name, out var entry) || !Flag(entry, "protected"))
            {
                problems.Add($"{name}: protected is False in docs/axKit/capabilities.json, and the table has it as a protected app.");
            }
        }

        problems.AddRange(inboxApps.Where(name => !listedThere.TryGetValue(name, out var entry) || !Flag(entry, "itemWindow")).Select(name => $"{name} is an ordinary app with an inbox in the table, and no item window in docs/axKit/capabilities.json."));
        return problems;
    }

    /// <summary>
    /// Where the code does not treat an app as the table says: an app marked built that is no sensitive app; a
    /// sensitive app the table neither marks built nor says is still sensitive in code after it left the list; an
    /// app said to be still sensitive in code that is not; and an app said to be, or not to be, of the bundle against
    /// <see cref="Dispatch.Apps"/>.
    /// </summary>
    private static List<string> CodeProblems(string tableText, IReadOnlyList<CodeApp> code)
    {
        var problems = new List<string>();
        var table = JsonNode.Parse(tableText)!;
        var apps = Items(table["protected"]?["apps"]);
        var built = apps.Where(app => Word(app, "state") == Built).Select(app => Word(app, "app")).ToList();
        var still = Items(table["protected"]?["notProtected"]).Where(app => Flag(app, "stillSensitiveInCode")).Select(app => Word(app, "app")).ToList();
        var sensitive = code.Where(app => app.Sensitive).Select(app => app.Name).ToList();

        problems.AddRange(built.Where(name => !sensitive.Contains(name)).Select(name => $"{name} is marked built, and the code does not treat it as a sensitive app (Dispatch.App.Sensitive)."));
        problems.AddRange(still.Where(name => !sensitive.Contains(name)).Select(name => $"{name} is said to be still sensitive in code, and the code does not treat it as a sensitive app (Dispatch.App.Sensitive)."));
        problems.AddRange(sensitive.Where(name => !built.Contains(name) && !still.Contains(name)).Select(name => $"{name} is a sensitive app in code (Dispatch.App.Sensitive), and the table neither marks it built nor says that it left the list and is still sensitive in code."));

        var all = apps.Concat(Items(table["protected"]?["pending"])).Concat(Items(table["protected"]?["notProtected"]));
        foreach (var app in all)
        {
            var name = Word(app, "app");
            var there = code.Any(one => one.Name == name);
            if (Flag(app, "inBundle") && !there)
            {
                problems.Add($"{name} is said to be an app of the bundle, and Dispatch.Apps does not have it.");
            }

            if (!Flag(app, "inBundle") && there)
            {
                problems.Add($"{name} is said not to be an app of the bundle, and Dispatch.Apps has it.");
            }
        }

        return problems;
    }

    /// <summary>
    /// Where the table writes what is proposed as decided, or the reverse: an entry of the list of what is proposed
    /// whose state is not <see cref="Proposed"/>, that names a decision, or that does not name where it was said; and
    /// a protected app, the stored data, a proved asker, the secure channel, the proposals to a protected app or an app with an inbox
    /// whose state is the state of a proposal. (An act has no state: it rests on a proposal only by naming one as its
    /// decision, which <see cref="DecisionProblems"/> refuses as a kind that is none of the five.)
    /// </summary>
    private static List<string> ProposedProblems(string tableText)
    {
        var problems = new List<string>();
        var table = JsonNode.Parse(tableText)!;
        foreach (var entry in Items(table["proposed"]?["entries"]))
        {
            var name = $"The proposal '{Word(entry, "id")}'";
            if (Word(entry, "state") != Proposed)
            {
                problems.Add($"{name} has the state '{Word(entry, "state")}': what is proposed and under analysis is never written as decided.");
            }

            if (entry["decided"] is not null)
            {
                problems.Add($"{name} names a decision: what is proposed names where it was said, in the member said.");
            }

            if (Items(entry["said"]).Count == 0)
            {
                problems.Add($"{name} does not name where it was said.");
            }
        }

        var decided = new List<(string Name, JsonNode? Entry)>();
        decided.AddRange(Items(table["protected"]?["apps"]).Select(app => (Word(app, "app"), (JsonNode?)app)));
        decided.Add(("The stored data", table["databases"]));
        decided.AddRange(Items(table["askers"]?["proved"]).Select(asker => ($"The asker '{Word(asker, "id")}'", (JsonNode?)asker)));
        decided.Add(("The secure channel", table["channel"]));
        decided.Add(("The proposals", table["proposals"]));
        decided.AddRange(Items(table["proposals"]?["inboxApps"]).Select(app => ($"The inbox app '{Word(app, "app")}'", (JsonNode?)app)));
        problems.AddRange(decided.Where(one => Word(one.Entry, "state") == Proposed).Select(one => $"{one.Name} has the state '{Proposed}': what is only proposed stands in the list of what is proposed, never among what is decided."));
        return problems;
    }

    /// <summary>
    /// Where an entry of the table names no decision, or one that is not there: a statement the plan's permissions do
    /// not have, a section the specification does not have, an id the table of capabilities does not have, an answer
    /// without its date, its question or its words, a design without its date or its words, or a kind that is none of
    /// the five. And where an act names an asker that is not proved, or a proved asker has no act.
    /// </summary>
    private static List<string> DecisionProblems(string tableText, string spec, string plan, string capabilitiesText)
    {
        var problems = new List<string>();
        var table = JsonNode.Parse(tableText)!;
        var permissions = Permissions(plan);
        var statements = StatementStart.Matches(permissions).Select(match => match.Groups["n"].Value).ToHashSet(StringComparer.Ordinal);
        var sections = SectionStart.Matches(spec).Select(match => match.Groups["id"].Value).ToHashSet(StringComparer.Ordinal);

        void Hold(string name, JsonNode? entry)
        {
            var decisions = Items(entry?["decided"]);
            if (decisions.Count == 0)
            {
                problems.Add($"{name} names no decision.");
                return;
            }

            foreach (var decision in decisions)
            {
                var at = Word(decision, "at");
                switch (Word(decision, "in"))
                {
                    case "plan":
                        if (!statements.Contains(at))
                        {
                            problems.Add($"{name} names plan statement {at}, which docs/axKit/plan.md does not have under its permissions.");
                        }

                        break;
                    case "spec":
                        if (!sections.Contains(at))
                        {
                            problems.Add($"{name} names SPEC {at}, which docs/axKit/SPEC.md does not have.");
                        }

                        break;
                    case "capabilities":
                        if (at.Length == 0 || !capabilitiesText.Contains($"\"id\": \"{at}\"", StringComparison.Ordinal))
                        {
                            problems.Add($"{name} names {at}, which docs/axKit/capabilities.json does not have.");
                        }

                        break;
                    case "answer":
                        if (!Date.IsMatch(at) || Word(decision, "question").Trim().Length == 0 || Word(decision, "answer").Trim().Length == 0)
                        {
                            problems.Add($"{name} names an answer without its date, its question or its words.");
                        }

                        break;
                    case "design":
                        if (!Date.IsMatch(at) || Word(decision, "what").Trim().Length == 0)
                        {
                            problems.Add($"{name} names a design without its date or its words.");
                        }

                        break;
                    default:
                        problems.Add($"{name} names a decision of the kind '{Word(decision, "in")}': the kinds are plan, spec, capabilities, answer and design.");
                        break;
                }
            }
        }

        Hold("The protected apps", table["protected"]);
        foreach (var list in new[] { "apps", "pending", "notProtected" })
        {
            foreach (var app in Items(table["protected"]?[list]))
            {
                Hold(Word(app, "app"), app);
            }
        }

        Hold("The stored data", table["databases"]);
        Hold("The proved askers", table["askers"]);
        var askers = Items(table["askers"]?["proved"]);
        foreach (var asker in askers)
        {
            Hold($"The asker '{Word(asker, "id")}'", asker);
        }

        foreach (var part in Items(table["channel"]?["parts"]))
        {
            Hold($"The channel's part '{Word(part, "id")}'", part);
        }

        var ids = askers.Select(asker => Word(asker, "id")).ToList();
        var busy = new HashSet<string>(StringComparer.Ordinal);
        foreach (var act in Items(table["acts"]?["reserved"]))
        {
            var name = $"The act '{Word(act, "id")}'";
            Hold(name, act);
            foreach (var asker in Items(act["askers"]).Select(asker => asker.GetValue<string>()))
            {
                if (!ids.Contains(asker))
                {
                    problems.Add($"{name} names the asker '{asker}', which is none of the proved askers.");
                }

                busy.Add(asker);
            }
        }

        problems.AddRange(ids.Where(id => !busy.Contains(id)).Select(id => $"The asker '{id}' has no act kept for it."));
        Hold("The proposals", table["proposals"]);
        foreach (var app in Items(table["proposals"]?["inboxApps"]))
        {
            Hold($"The inbox app '{Word(app, "app")}'", app);
        }

        return problems;
    }
}
