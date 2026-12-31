using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AxWorkflow.Core;
using AxKit.Core;
using AxKit.Core.Mcp;

namespace AxKit.Tests;

/// <summary>
/// The table of capabilities, docs/axKit/capabilities.json: a proposal of how every capability of axKit will be sorted
/// under the seven permissions of a window when the gate is built (docs/axKit/SPEC.md AX-11.16 to AX-11.29). It
/// changes nothing an app does, and this class holds no behaviour: it holds the record whole, so that a command, a
/// tool, a kind of step, a setting or a rule of the security record added elsewhere cannot stay out of it unseen. The
/// file against the command inventory (docs/axKit/window-commands.json): every row sorted exactly once, by an
/// exception written by hand or by the first rule that fits, or named under undecided; no rule, exception or undecided
/// entry naming a command the inventory lacks, and no word of a condition the inventory lacks; no rule that sorts
/// nothing; every sorting either a permission or an entry of the class never, and every permission, never,
/// confirmation, reach and kind of asking of its closed list; each kind of asking with a rule; the boxes, the roles
/// and their scopes adding up; the askers a closed list and each exception a proved asker's; and, for every rule and
/// exception that gives Read, Edit here or Move my focus, the kept list of the names it sorts, app by app, so that a
/// new command of any mark and a name a second app gains fail here until somebody has looked at them. The file
/// against the security record (docs/axKit/security.json): every rule under the tools' door named once, kept unless a
/// decision of the maintainer's replaces it in whole or in part (saying then what still holds), none dropped without
/// his word; the class never following kept rules. The pages: every command where this class sorts it, with the
/// askers who may ask it; on a protected app's page no line lets an asker but his hands; and a line or a group of
/// settings that stands for a protected app among others says what holds there by name. The file against the code:
/// every setting of every settings class in src (found by reading the sources, as <see cref="SettingsOf"/> says; the
/// entries marked gathered by hand are the settings kept elsewhere), every kind of step the engine knows
/// (<see cref="ScriptLines.Known"/>), every tool <see cref="McpTools.All"/> declares, and the apps of
/// <see cref="Dispatch.Apps"/> with the sensitive ones and the access layers marked, beside the protected apps and the
/// item windows of AX-11.25 and AX-11.24. The sorting itself is tools/capabilities.ps1's, which writes the pages; this
/// class repeats its rule (first match wins) and reads the pages, so that the two cannot drift apart without one of
/// them failing. Every check has a planted case.
/// </summary>
[Trait("Holds", "capabilities")]
public sealed class CapabilitiesTests
{
    /// <summary>A row of the inventory as a rule reads it: a missing field is "none".</summary>
    private sealed record Row(string App, string Menu, string Label, string Mark, string Withheld, string Text, string KeyKind, string Moves, bool KeyOnly)
    {
        /// <summary>The menus, a comma and the label; the label alone for a key with no menu item.</summary>
        public string Name => Menu.Length > 0 ? Menu + ", " + Label : Label;

        public string MenuTop => Menu.Split(", ")[0];

        /// <summary>The last word of the menus.</summary>
        public string MenuEnds => Menu.Split(", ")[^1].Split(' ')[^1];

        /// <summary>The words an alert names the command by, which start its line on a page.</summary>
        public string Alert => Menu.Length > 0 ? $"{Label}, in the {Menu} menu" : $"{Label}, a key with no menu item";

        /// <summary>The row's value for a field of a rule's when; null for a word that is no field.</summary>
        public string? Of(string field) => field switch
        {
            "app" => App,
            "menu" => Menu,
            "menuTop" => MenuTop,
            "menuEnds" => MenuEnds,
            "label" => Label,
            "name" => Name,
            "mark" => Mark,
            "withheld" => Withheld,
            "text" => Text,
            "keyKind" => KeyKind,
            "moves" => Moves,
            _ => null,
        };
    }

    /// <summary>A rule read once: its sets by field, whether it asks for a key of a menu row's label, whether it gives that row's sorting.</summary>
    private sealed class Compiled(JsonNode rule, Dictionary<string, HashSet<string>> sets, bool sameLabel, bool asRow, bool waits, bool keepsNames)
    {
        public JsonNode Rule { get; } = rule;

        public string Id { get; } = Word(rule, "id");

        public Dictionary<string, HashSet<string>> Sets { get; } = sets;

        public bool SameLabel { get; } = sameLabel;

        public bool AsRow { get; } = asRow;

        /// <summary>It waits for the inventory: its words need not stand there yet, and it may sort nothing.</summary>
        public bool Waits { get; } = waits;

        /// <summary>It gives Read, Edit here or Move my focus: the names it sorts are kept in the file, app by app.</summary>
        public bool KeepsNames { get; } = keepsNames;

        public int Count { get; set; }
    }

    /// <summary>
    /// Where a row was put: what sorted it, its permission or its entry of never (neither under undecided), the
    /// confirmation it meets, the second permissions it needs, and the open questions that cover it.
    /// </summary>
    private sealed record Placed(string By, string Permission, string Never, string Confirmation, bool Undecided, List<string> Asks, List<string> Also, List<string> Ids)
    {
        public List<string> Open { get; } = [];
    }

    /// <summary>What the file gives: everything in which it does not hold, and where each row of the inventory was put (null for a row nothing sorts).</summary>
    private sealed class Outcome(int rows)
    {
        public List<string> Problems { get; } = [];

        public Placed?[] Rows { get; } = new Placed?[rows];
    }

    /// <summary>The fields a rule's when may ask about.</summary>
    private static readonly string[] Fields = ["app", "menu", "menuTop", "menuEnds", "label", "name", "mark", "withheld", "text", "keyKind", "moves"];

    /// <summary>The permissions a rule or an exception may not give without keeping the names it sorts, app by app: those that act with no question once on.</summary>
    private static readonly string[] Kept = ["Read", "Edit here", "Move my focus"];

    /// <summary>The scopes a permission, a box or a role is set in.</summary>
    private static readonly string[] Scopes = ["axKit's default", "this app", "this session"];

    /// <summary>
    /// The protected apps of the bundle (SPEC AX-11.25, built or decided; docs/axKit/trust.json is the one list, which
    /// TrustTests holds this file's flags to) and the item windows of the ordinary apps, whose changes go to the
    /// standard inbox (AX-11.24). By the maintainer's answers of 2026-12-25: axWorkflow is protected and no item
    /// window; axTemplate is ordinary, and an item window, until it folds into axPass; axMCP left the item windows,
    /// since a server is a kept command line, whose change is a secure request.
    /// </summary>
    private static readonly string[] Protected = ["axClipboard", "axHelp", "axPass", "axWorkflow"];

    private static readonly string[] ItemWindows = ["axList", "axTemplate"];

    /// <summary>What the table may do with a rule of the security record: the meaning of each is this class's, not the file's.</summary>
    private static readonly string[] Statuses = ["kept", "replaced in part", "replaced", "dropped"];

    /// <summary>The words a line of a protected app says of its askers, tools/capabilities.ps1's own.</summary>
    private const string ProtectedWords = "his hands alone; a protected app answers no program (N-12)";

    /// <summary>A settings class's declaration: a class at the file's own indent whose name ends in Settings, never a static one.</summary>
    private static readonly Regex SettingsClass = new(@"^public (sealed |abstract )?class (?<name>\w+Settings)\b", RegexOptions.CultureInvariant);

    /// <summary>A kept member of such a class: a public property with get and set, at the class's indent.</summary>
    private static readonly Regex KeptMember = new(@"^    public (?!static )[^=(;]*?\b(?<name>\w+) \{ get; (set|init); \}", RegexOptions.CultureInvariant);

    private static string Root => SourceTexts.RepositoryRoot();

    private static JsonNode ReadFile() => JsonNode.Parse(File.ReadAllText(Path.Combine(Root, "docs", "axKit", "capabilities.json")))!;

    private static List<Row> ReadInventory()
    {
        var inventory = JsonNode.Parse(File.ReadAllText(Path.Combine(Root, "docs", "axKit", "window-commands.json")))!;
        var rows = new List<Row>();
        foreach (var app in Items(inventory["apps"]))
        {
            foreach (var row in Items(app["commands"]))
            {
                rows.Add(new Row(Word(app, "app"), Word(row, "menu"), Word(row, "label"), Word(row, "mark"), WordOrNone(row, "withheld"), WordOrNone(row, "text"), WordOrNone(row, "keyKind"), Flag(row, "moves") ? "true" : "none", Flag(row, "keyOnly")));
            }
        }

        return rows;
    }

    private static IEnumerable<JsonNode> Items(JsonNode? node) => node is JsonArray array ? array.Where(item => item is not null).Select(item => item!) : [];

    private static string Word(JsonNode? node, string member) => node?[member]?.ToString() ?? string.Empty;

    private static string WordOrNone(JsonNode? node, string member) => Word(node, member) is { Length: > 0 } word ? word : "none";

    private static bool Flag(JsonNode? node, string member) => node?[member] is JsonValue value && value.TryGetValue<bool>(out var flag) && flag;

    private static List<string> Words(JsonNode? node, string member) => Items(node?[member]).Select(item => item.ToString()).ToList();

    private static HashSet<string> Ids(JsonNode? node) => Items(node).Select(item => Word(item, "id")).ToHashSet(StringComparer.Ordinal);

    /// <summary>
    /// Everything in which the file does not hold to the inventory, to the security record and to its own closed
    /// lists, one sentence each, and where each row was put. The order of sorting is the script's: a row an undecided
    /// entry names is not sorted; then an exception; then the first rule that fits, a key with no menu item that a
    /// menu row of its app names taking that row's sorting.
    /// </summary>
    private static Outcome Sort(JsonNode file, IReadOnlyList<Row> rows)
    {
        var outcome = new Outcome(rows.Count);
        var problems = outcome.Problems;
        var placed = outcome.Rows;
        var permissionList = Items(file["permissions"]).ToList();
        var doors = permissionList.Where(permission => Flag(permission, "door")).ToList();
        var door = doors.Count == 1 ? Word(doors[0], "id") : string.Empty;
        var sorting = permissionList.Select(permission => Word(permission, "id")).Where(id => id != door).ToHashSet(StringComparer.Ordinal);
        var reaches = Ids(file["reach"]);
        var askings = Ids(file["asking"]);
        var decisions = Ids(file["decisions"]);
        var nevers = Ids(file["never"]?["entries"]);
        var confirmations = Ids(file["confirmations"]);
        var apps = rows.Select(row => row.App).Distinct(StringComparer.Ordinal).ToList();
        var settings = new Dictionary<string, JsonNode>(StringComparer.Ordinal);
        foreach (var setting in Items(file["settings"]))
        {
            settings.TryAdd(Word(setting, "id"), setting);
        }

        void Sorting(JsonNode entry, string where, bool needsSorting)
        {
            var permission = Word(entry, "permission");
            var never = Word(entry, "never");
            if (permission.Length > 0 && never.Length > 0)
            {
                problems.Add($"{where} has a permission and a never: one of the two.");
            }
            else if (permission.Length == 0 && never.Length == 0)
            {
                if (needsSorting)
                {
                    problems.Add($"{where} has neither a permission nor a never.");
                }
            }
            else if (permission.Length > 0 && !sorting.Contains(permission))
            {
                problems.Add($"{where} has the permission {permission}, which is none of the six that sort a command.");
            }
            else if (never.Length > 0 && !nevers.Contains(never))
            {
                problems.Add($"{where} has the never {never}, which is no entry of the class never.");
            }

            var confirmation = Word(entry, "confirmation");
            if (confirmation.Length > 0)
            {
                if (!confirmations.Contains(confirmation))
                {
                    problems.Add($"{where} meets {confirmation}, which is none of the four confirmations.");
                }

                if (permission.Length == 0)
                {
                    problems.Add($"{where} meets a confirmation and gives no permission: a never needs none.");
                }
            }

            problems.AddRange(Words(entry, "reach").Where(one => !reaches.Contains(one)).Select(one => $"{where} has the reach {one}, which is not of the closed list."));
            problems.AddRange(Words(entry, "asks").Where(one => !askings.Contains(one)).Select(one => $"{where} asks by {one}, which is not of the closed list."));
            problems.AddRange(Words(entry, "from").Where(one => !decisions.Contains(one)).Select(one => $"{where} follows {one}, which is no decision of the file."));
            problems.AddRange(Words(entry, "also").Where(one => !sorting.Contains(one) || one == permission).Select(one => $"{where} needs {one} as well, which is none of the five other permissions that sort a command."));

            // The higher: a list, each a permission, a confirmation or a never, with the words that say when.
            if (entry["higher"] is { } higher && higher is not JsonArray)
            {
                problems.Add($"{where} has higher as one entry: it is a list.");
            }

            foreach (var one in Items(entry["higher"]))
            {
                var kinds = new[] { "permission", "confirmation", "never" }.Where(kind => Word(one, kind).Length > 0).ToList();
                var valid = kinds.Count == 1 && Word(one, "when").Length > 0 && kinds[0] switch
                {
                    "permission" => sorting.Contains(Word(one, "permission")),
                    "confirmation" => confirmations.Contains(Word(one, "confirmation")),
                    _ => nevers.Contains(Word(one, "never")),
                };
                if (!valid)
                {
                    problems.Add($"{where} has a higher that is not one permission, one confirmation or one never of the closed lists, or does not say when.");
                }
            }

            // The settings its rows change: each one's change is the entry's permission, or its never the entry's never.
            foreach (var one in Words(entry, "settings"))
            {
                if (!settings.TryGetValue(one, out var setting))
                {
                    problems.Add($"{where} names the setting {one}, which the member settings does not have.");
                    continue;
                }

                var settingSays = Word(setting, "never").Length > 0 ? $"never {Word(setting, "never")}" : Word(setting, "change");
                var entrySays = never.Length > 0 ? $"never {never}" : permission;
                if (settingSays != entrySays)
                {
                    problems.Add($"{where} gives {entrySays} and names the setting {one}, which says {settingSays}: one of the two is wrong.");
                }
            }

            if (Word(entry, "reason").Length == 0)
            {
                problems.Add($"{where} has no reason.");
            }
        }

        Placed Place(JsonNode entry, string by, List<string> ids) =>
            new(by, Word(entry, "permission"), Word(entry, "never"), Word(entry, "confirmation"), Undecided: false, Words(entry, "asks"), Words(entry, "also"), ids);

        var wordsOf = Fields.ToDictionary(field => field, field => rows.Select(row => row.Of(field)!).ToHashSet(StringComparer.Ordinal), StringComparer.Ordinal);
        var menuRows = new Dictionary<(string App, string Label), int>();
        for (var index = 0; index < rows.Count; index++)
        {
            if (!rows[index].KeyOnly)
            {
                menuRows.TryAdd((rows[index].App, rows[index].Label), index);
            }
        }

        List<int> Named(JsonNode entry, string where)
        {
            var found = new List<int>();
            var ofApps = Words(entry, "apps");
            foreach (var name in Words(entry, "names"))
            {
                var ofName = Enumerable.Range(0, rows.Count).Where(index => rows[index].Name == name && (ofApps.Count == 0 || ofApps.Contains(rows[index].App))).ToList();
                if (ofName.Count == 0)
                {
                    problems.Add($"{where} names '{name}', which no row of the inventory has{(ofApps.Count > 0 ? " in " + string.Join(", ", ofApps) : string.Empty)}.");
                }
                else
                {
                    problems.AddRange(ofApps.Where(app => !ofName.Any(index => rows[index].App == app)).Select(app => $"{where} names '{name}' in {app}, which has no such row."));
                }

                found.AddRange(ofName);
            }

            return found;
        }

        foreach (var question in Items(file["undecided"]))
        {
            var id = Word(question, "id");
            if (Word(question, "question").Length == 0)
            {
                problems.Add($"{id} has no question.");
            }

            foreach (var group in Items(question["commands"]))
            {
                foreach (var index in Named(group, id))
                {
                    if (placed[index] is not null)
                    {
                        problems.Add($"{rows[index].App}, {rows[index].Name} stands under undecided twice.");
                        continue;
                    }

                    placed[index] = new Placed(id, string.Empty, string.Empty, string.Empty, Undecided: true, [], [], []);
                }
            }
        }

        var sorters = new HashSet<string>(StringComparer.Ordinal);
        var rules = new List<Compiled>();
        foreach (var rule in Items(file["rules"]))
        {
            var id = Word(rule, "id");
            if (!sorters.Add(id))
            {
                problems.Add($"The id {id} stands twice.");
            }

            var sets = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
            var sameLabel = false;
            var waits = Word(rule, "waits").Length > 0;
            foreach (var (field, value) in rule["when"]?.AsObject() ?? new JsonObject())
            {
                if (field == "labelOfAMenuRow")
                {
                    sameLabel = true;
                    continue;
                }

                if (!wordsOf.TryGetValue(field, out var known))
                {
                    problems.Add($"{id} asks about {field}, which is no field of a row.");
                    continue;
                }

                var words = Items(value).Select(item => item.ToString()).ToList();
                sets[field] = words.ToHashSet(StringComparer.Ordinal);
                if (!waits)
                {
                    problems.AddRange(words.Where(word => !known.Contains(word)).Select(word => $"{id} names '{word}', which no row of the inventory has as its {field}."));
                }
            }

            var asRow = Word(rule, "as").Length > 0;
            if (!asRow)
            {
                Sorting(rule, id, needsSorting: true);
            }

            rules.Add(new Compiled(rule, sets, sameLabel, asRow, waits, keepsNames: !asRow && Kept.Contains(Word(rule, "permission"))));
        }

        foreach (var exception in Items(file["exceptions"]))
        {
            var where = Word(exception, "id");
            if (!Regex.IsMatch(where, "^X-[0-9]+$"))
            {
                problems.Add($"An exception has the id '{where}', which is not X and a number.");
                where = "An exception";
            }
            else if (!sorters.Add(where))
            {
                problems.Add($"The id {where} stands twice.");
            }

            Sorting(exception, where, needsSorting: true);
            foreach (var index in Named(exception, where))
            {
                if (placed[index] is { } before)
                {
                    problems.Add($"{rows[index].App}, {rows[index].Name} is sorted by {where} and stands under {before.By} as well.");
                    continue;
                }

                placed[index] = Place(exception, where, [where]);
            }
        }

        Compiled? Fits(int index)
        {
            var row = rows[index];
            return rules.FirstOrDefault(rule =>
                rule.Sets.All(set => set.Value.Contains(row.Of(set.Key)!))
                && (!rule.SameLabel || (row.KeyOnly && menuRows.ContainsKey((row.App, row.Label)))));
        }

        void SortRow(int index)
        {
            if (placed[index] is not null || Fits(index) is not { } rule)
            {
                return;
            }

            rule.Count++;
            if (!rule.AsRow)
            {
                placed[index] = Place(rule.Rule, rule.Id, [rule.Id]);
                return;
            }

            var other = menuRows[(rows[index].App, rows[index].Label)];
            SortRow(other);
            if (placed[other] is { } twin)
            {
                // A row of its own, with its own list of open questions; under undecided it stands by the question.
                placed[index] = new Placed(twin.Undecided ? twin.By : $"{rule.Id}, as {twin.By}", twin.Permission, twin.Never, twin.Confirmation, twin.Undecided, twin.Asks, twin.Also, [rule.Id, .. twin.Ids]);
            }
        }

        for (var index = 0; index < rows.Count; index++)
        {
            SortRow(index);
        }

        for (var index = 0; index < rows.Count; index++)
        {
            if (placed[index] is null)
            {
                var row = rows[index];
                problems.Add($"No rule sorts {row.App}, {row.Name} (mark {row.Mark}, withheld {row.Withheld}, text {row.Text}, key kind {row.KeyKind}): name it in a rule, an exception or an undecided entry of docs/axKit/capabilities.json.");
            }
        }

        problems.AddRange(rules.Where(rule => rule.Count == 0 && !rule.Waits).Select(rule => $"{rule.Id} sorts no row: a rule before it takes every row it names, or the inventory has none."));
        foreach (var kind in askings)
        {
            if (!Items(file["rules"]).Any(rule => Words(rule, "asks").Contains(kind)))
            {
                problems.Add($"No rule asks each time by {kind}.");
            }
        }

        foreach (var tool in Items(file["tools"]))
        {
            Sorting(tool, $"The tool {Word(tool, "tool")}", needsSorting: Word(tool, "permissionFrom").Length == 0);
        }

        foreach (var step in Items(file["steps"]))
        {
            Sorting(step, $"The step {Word(step, "step")}", needsSorting: Word(step, "permissionFrom").Length == 0);
            if (step["stated"] is null)
            {
                problems.Add($"The step {Word(step, "step")} does not say whether its effect can be stated from the file.");
            }
            else if (Flag(step, "stated") && Word(step, "statedWhen").Length > 0)
            {
                problems.Add($"The step {Word(step, "step")} is stated from the file and says when as well: one of the two.");
            }
        }

        // What a question that is still open covers beside the rows it names: the rows of a rule or an exception,
        // the rows that ask each time by a kind, a tool, a kind of step, a setting.
        var tools = Items(file["tools"]).Select(tool => Word(tool, "tool")).ToHashSet(StringComparer.Ordinal);
        var steps = Items(file["steps"]).Select(step => Word(step, "step")).ToHashSet(StringComparer.Ordinal);
        var openSettings = new HashSet<string>(StringComparer.Ordinal);
        var questions = new HashSet<string>(StringComparer.Ordinal);
        foreach (var question in Items(file["undecided"]))
        {
            var id = Word(question, "id");
            if (!questions.Add(id))
            {
                problems.Add($"The id {id} stands twice.");
            }

            string[] members = ["commands", "rules", "asks", "tools", "steps", "settings"];
            if (members.Sum(member => Items(question[member]).Count()) == 0)
            {
                problems.Add($"{id} covers nothing: a question names the commands, the rules, the kinds of asking, the tools, the kinds of step or the settings it is about.");
            }

            problems.AddRange(Words(question, "rules").Where(one => !sorters.Contains(one)).Select(one => $"{id} names {one}, which is no rule and no exception."));
            problems.AddRange(Words(question, "asks").Where(one => !askings.Contains(one)).Select(one => $"{id} names the kind of asking {one}, which is not of the closed list."));
            problems.AddRange(Words(question, "tools").Where(one => !tools.Contains(one)).Select(one => $"{id} names the tool {one}, which the member tools does not have."));
            problems.AddRange(Words(question, "steps").Where(one => !steps.Contains(one)).Select(one => $"{id} names the kind of step {one}, which the member steps does not have."));
            foreach (var one in Words(question, "settings"))
            {
                if (!settings.ContainsKey(one))
                {
                    problems.Add($"{id} names the setting {one}, which the member settings does not have.");
                }
                else if (!openSettings.Add(one))
                {
                    problems.Add($"The setting {one} stands under two questions.");
                }
            }

            var ofRules = Words(question, "rules");
            var ofAsks = Words(question, "asks");
            foreach (var row in placed)
            {
                if (row is { Undecided: false } && (row.Ids.Any(ofRules.Contains) || row.Asks.Any(ofAsks.Contains)))
                {
                    row.Open.Add(id);
                }
            }
        }

        // The settings: each changed under a permission, or kept from every program by a never; a setting of trust
        // is never a program's; a confirmation only beside a permission.
        foreach (var setting in Items(file["settings"]))
        {
            var id = Word(setting, "id");
            var change = Word(setting, "change");
            var never = Word(setting, "never");
            if ((change.Length == 0) == (never.Length == 0))
            {
                problems.Add($"The setting {id} has both a permission to change it and a never, or neither.");
            }
            else if (change.Length > 0 && !sorting.Contains(change))
            {
                problems.Add($"The setting {id} is changed under {change}, which is none of the six permissions that sort.");
            }
            else if (never.Length > 0 && !nevers.Contains(never))
            {
                problems.Add($"The setting {id} names the never {never}, which is no entry of the class never.");
            }

            if (Word(setting, "trust").Length > 0 && never.Length == 0)
            {
                problems.Add($"The setting {id} has the mark trust and a program could change it: a setting of trust is never a program's.");
            }

            var confirmation = Word(setting, "confirmation");
            if (confirmation.Length > 0 && (!confirmations.Contains(confirmation) || change.Length == 0))
            {
                problems.Add($"The setting {id} meets {confirmation}, which is no confirmation, or it is no program's to change.");
            }

            var read = Word(setting, "read");
            if (read is not ("Read" or "not read" or "undecided"))
            {
                problems.Add($"The setting {id} is neither Read, not read nor undecided.");
            }

            if ((read == "not read") != (Word(setting, "holds").Length > 0))
            {
                problems.Add($"The setting {id}: a setting that is not read says what it holds, and only such a one.");
            }

            if ((read == "undecided") != openSettings.Contains(id))
            {
                problems.Add($"The setting {id}: a setting whose reading is undecided stands under a question of the member undecided, and only such a one.");
            }

            problems.AddRange(Word(setting, "of").Split(", ").Where(owner => owner != "every app" && owner != "the bundle" && !apps.Contains(owner))
                .Select(owner => $"The setting {id} is of {owner}, which is no app of the inventory, nor every app, nor the bundle."));
        }

        // The seven permissions: one door, which is first; each with its heard name, its sentence and its scopes;
        // each box ends kinds of asking, is placed at a role and has that role's scopes.
        var boxes = new Dictionary<string, (JsonNode Box, JsonNode Permission)>(StringComparer.Ordinal);
        if (doors.Count != 1 || permissionList.Count == 0 || Word(permissionList[0], "id") != door)
        {
            problems.Add("The permissions have one door, Ask, and it stands first.");
        }

        foreach (var permission in permissionList)
        {
            var id = Word(permission, "id");
            if (Word(permission, "heard").Length == 0 || Word(permission, "sentence").Length == 0)
            {
                problems.Add($"The permission {id} does not say what he hears or its sentence.");
            }

            var scopes = Words(permission, "scopes");
            if (scopes.Count == 0 || scopes.Any(scope => !Scopes.Contains(scope)))
            {
                problems.Add($"The permission {id} has scopes that are not of: {string.Join(", ", Scopes)}.");
            }

            foreach (var box in Items(permission["boxes"]))
            {
                var boxId = Word(box, "id");
                if (!boxes.TryAdd(boxId, (box, permission)))
                {
                    problems.Add($"The box {boxId} stands twice.");
                    continue;
                }

                problems.AddRange(Words(box, "ends").Where(one => !askings.Contains(one)).Select(one => $"The box {boxId} ends the asking by {one}, which is not of the closed list."));
                problems.AddRange(Words(box, "scopes").Where(one => !scopes.Contains(one)).Select(one => $"The box {boxId} is given {one}, where its permission is not."));
            }
        }

        // The roles: each adds permissions and boxes, each of them added once, the first role the door; a role's
        // scopes are where everything it holds may be set.
        var roleList = Items(file["roles"]).ToList();
        var added = new HashSet<string>(StringComparer.Ordinal);
        List<string>? held = null;
        var roleIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var role in roleList)
        {
            var id = Word(role, "id");
            if (!roleIds.Add(id))
            {
                problems.Add($"The role {id} stands twice.");
            }

            foreach (var one in Words(role, "adds"))
            {
                var ofPermission = permissionList.FirstOrDefault(permission => Word(permission, "id") == one);
                if (ofPermission is null && !boxes.ContainsKey(one))
                {
                    problems.Add($"The role {id} adds {one}, which is no permission and no box.");
                    continue;
                }

                if (!added.Add(one))
                {
                    problems.Add($"{one} is added by two roles.");
                }

                var ofOne = ofPermission is not null ? Words(ofPermission, "scopes") : Words(boxes[one].Box, "scopes");
                held = held is null ? ofOne : held.Where(ofOne.Contains).ToList();
            }

            var roleScopes = Words(role, "scopes");
            if (held is null || !roleScopes.SequenceEqual(Scopes.Where(held.Contains)))
            {
                problems.Add($"The role {id} is given in {string.Join(", ", roleScopes)}, not where everything it holds may be set.");
            }
        }

        problems.AddRange(permissionList.Select(permission => Word(permission, "id")).Concat(boxes.Keys).Where(one => !added.Contains(one)).Select(one => $"No role adds {one}."));
        if (roleList.Count == 0 || !Words(roleList[0], "adds").Contains(door))
        {
            problems.Add("The first role adds the door, Ask.");
        }

        foreach (var (boxId, (box, _)) in boxes)
        {
            var role = roleList.Where(one => Word(one, "id") == Word(box, "role")).ToList();
            if (role.Count != 1)
            {
                problems.Add($"The box {boxId} is placed at {Word(box, "role")}, which is no role.");
                continue;
            }

            if (!Words(role[0], "adds").Contains(boxId))
            {
                problems.Add($"The box {boxId} is placed at {Word(box, "role")}, which does not add it.");
            }

            if (!Words(box, "scopes").SequenceEqual(Words(role[0], "scopes")))
            {
                problems.Add($"The box {boxId} is given in {string.Join(", ", Words(box, "scopes"))}, not in the scopes of its role.");
            }
        }

        // The four confirmations: each met by a rule, a higher, a setting or an asker's exception.
        var exceptionRows = Items(file["askerExceptions"]?["rows"]).ToList();
        var sorted = Items(file["rules"]).Concat(Items(file["exceptions"])).Concat(Items(file["tools"])).Concat(Items(file["steps"])).ToList();
        foreach (var one in Items(file["confirmations"]))
        {
            var id = Word(one, "id");
            var met = sorted.Count(entry => Word(entry, "confirmation") == id || Items(entry["higher"]).Any(higher => Word(higher, "confirmation") == id))
                + Items(file["settings"]).Count(setting => Word(setting, "confirmation") == id)
                + exceptionRows.Count(row => Words(row, "covers").Contains(id));
            if (met == 0)
            {
                problems.Add($"Nothing meets the confirmation {id}.");
            }

            if (Word(one, "what").Length == 0)
            {
                problems.Add($"The confirmation {id} does not say what it is.");
            }
        }

        if (Items(file["confirmations"]).Count() != 4)
        {
            problems.Add("The confirmations are a closed list of four.");
        }

        if (!Items(file["grave"]?["list"]).Any())
        {
            problems.Add("The grave class is not described (the member grave).");
        }

        foreach (var one in Items(file["exclusions"]?["entries"]))
        {
            if (!boxes.ContainsKey(Word(one, "box")) || Word(one, "what").Length == 0)
            {
                problems.Add($"The exclusion {Word(one, "id")} names no box, or does not say what it keeps out.");
            }
        }

        // The askers: a closed list, two of them proved; an exception is a proved asker's, and covers an entry of
        // never, a confirmation or the inbox.
        var askers = Items(file["askers"]?["list"]).ToDictionary(asker => Word(asker, "id"), asker => Flag(asker, "proved"), StringComparer.Ordinal);
        if (askers.Count != 4 || askers.Count(asker => asker.Value) != 2)
        {
            problems.Add("The askers are a closed list of four: his hands, a program and the two proved askers.");
        }

        var exceptionIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var one in exceptionRows)
        {
            var id = Word(one, "id");
            if (!exceptionIds.Add(id))
            {
                problems.Add($"The id {id} stands twice.");
            }

            if (!askers.TryGetValue(Word(one, "asker"), out var isProved) || !isProved)
            {
                problems.Add($"{id} is an exception of {Word(one, "asker")}, which is no proved asker.");
            }

            problems.AddRange(Words(one, "covers").Where(cover => cover != "inbox" && !nevers.Contains(cover) && !confirmations.Contains(cover)).Select(cover => $"{id} covers {cover}, which is no entry of never, no confirmation and not the inbox."));
            if (Word(one, "says").Length == 0)
            {
                problems.Add($"{id} does not say what it allows.");
            }

            problems.AddRange(Words(one, "from").Where(source => !decisions.Contains(source)).Select(source => $"{id} follows {source}, which is no decision of the file."));
        }

        // The apps: each saying whether it is protected and whether it is an item window.
        foreach (var entry in Items(file["apps"]))
        {
            foreach (var member in new[] { "sensitive", "protected", "itemWindow", "overAProgram" })
            {
                if (entry[member] is not JsonValue value || !value.TryGetValue<bool>(out _))
                {
                    problems.Add($"{Word(entry, "app")} does not say {member}, true or false.");
                }
            }

            if (Flag(entry, "protected") && Flag(entry, "itemWindow"))
            {
                problems.Add($"{Word(entry, "app")} is protected and an item window: a protected app answers no program.");
            }
        }

        if (Word(file["ask"], "about").Length == 0)
        {
            problems.Add("Ask, the door, is not described (the member ask).");
        }
        else
        {
            if (Word(file["ask"], "atStart") != "off")
            {
                problems.Add("Ask does not start off where he has set nothing (atStart).");
            }

            var ofHands = Items(file["ask"]?["byHisHandsOnly"]).ToList();
            if (ofHands.Count == 0)
            {
                problems.Add("Ask has no command of his hands only.");
            }

            foreach (var command in ofHands)
            {
                if (Word(command, "status") is not ("decided, not built" or "built"))
                {
                    problems.Add($"'{Word(command, "name")}' is neither decided, not built nor built.");
                }

                // A key is named nowhere before the bundle's key table holds it.
                if (command["key"] is not null)
                {
                    problems.Add($"'{Word(command, "name")}' names a key: a key is read from the bundle's key table, never written here.");
                }
            }
        }

        // Who made each decision: the maintainer, or the assistant's reading, which is his to refuse.
        var bys = Words(file, "bys");
        var byOf = Items(file["decisions"]).ToDictionary(decision => Word(decision, "id"), decision => Word(decision, "by"), StringComparer.Ordinal);
        problems.AddRange(byOf.Where(decision => !bys.Contains(decision.Value)).Select(decision => $"{decision.Key} does not say by whom it is: {string.Join(", or ", bys)}."));

        // A command with no row: by his hands only, and no alert names one.
        if (Word(file["noRow"], "says").Length == 0 || file["noRow"]?["alert"] is not JsonValue alert || !alert.TryGetValue<bool>(out var named) || named)
        {
            problems.Add("The member noRow does not say that a command with no row is by his hands only and that no alert names one.");
        }
        else
        {
            problems.AddRange(Words(file["noRow"], "from").Where(one => !decisions.Contains(one)).Select(one => $"The member noRow follows {one}, which is no decision of the file."));
        }

        // The rules of the security record under the tools' door: each named once, kept unless a decision of the
        // maintainer's replaces it, and none dropped without his word.
        var security = file["securityRules"];
        var status = new Dictionary<string, string>(StringComparer.Ordinal);
        if (Word(security, "about").Length == 0)
        {
            problems.Add("The rules of the security record are not named (the member securityRules).");
        }
        else
        {
            var record = JsonNode.Parse(File.ReadAllText(Path.Combine([Root, .. Word(security, "record").Split('/')])))!;
            var under = Word(security, "under");
            var ofDoor = Items(record["rules"]).Where(rule => Word(rule, "under") == under).Select(rule => Word(rule, "id")).ToList();
            var statuses = Words(security, "statuses");
            if (!statuses.Order(StringComparer.Ordinal).SequenceEqual(Statuses.Order(StringComparer.Ordinal)))
            {
                problems.Add($"The statuses of the member securityRules are not {string.Join(", ", Statuses)}.");
            }

            foreach (var one in Items(security!["rules"]))
            {
                var id = Word(one, "id");
                if (!status.TryAdd(id, Word(one, "status")))
                {
                    problems.Add($"The member securityRules names {id} twice.");
                    continue;
                }

                if (!ofDoor.Contains(id))
                {
                    problems.Add($"The member securityRules names {id}, which is no rule of {Word(security, "record")} under {under}.");
                }

                if (!statuses.Contains(status[id]))
                {
                    problems.Add($"{id} is {status[id]}, which is neither kept, replaced in part, replaced nor dropped.");
                }

                if ((status[id] == "replaced in part") != (Word(one, "keeps").Length > 0))
                {
                    problems.Add($"{id}: a rule replaced in part says what of it still holds (keeps), and only such a one.");
                }

                if (Word(one, "about").Length == 0)
                {
                    problems.Add($"{id} does not say what it is about.");
                }

                var by = Words(one, "by");
                foreach (var decision in by)
                {
                    if (!byOf.TryGetValue(decision, out var who))
                    {
                        problems.Add($"{id} names {decision}, which is no decision of the file.");
                    }
                    else if (status[id] != "kept" && who != "the maintainer")
                    {
                        problems.Add($"{id} is {status[id]} by {decision}, which is not the maintainer's: only a decision of his replaces or drops a rule of the security record.");
                    }
                }

                if ((status[id] is "replaced" or "replaced in part") && by.Count == 0)
                {
                    problems.Add($"{id} is {status[id]} and does not say by which decision.");
                }

                if (status[id] == "dropped" && Word(one, "word").Length == 0)
                {
                    problems.Add($"{id} is dropped without the maintainer's word: nothing of the security record is dropped without it.");
                }
            }

            problems.AddRange(ofDoor.Where(id => !status.ContainsKey(id)).Select(id => $"{id} of {Word(security, "record")} stands under {under} and the member securityRules does not name it: say whether it is kept or replaced."));
        }

        // The class never: each entry follows a kept rule of the security record, or a decision.
        var neverEntries = Items(file["never"]?["entries"]).ToList();
        if (Word(file["never"], "about").Length == 0 || neverEntries.Count == 0)
        {
            problems.Add("The class never is not described (the member never).");
        }

        var neverIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var one in neverEntries)
        {
            var id = Word(one, "id");
            if (!neverIds.Add(id))
            {
                problems.Add($"The id {id} stands twice.");
            }

            if (Word(one, "what").Length == 0)
            {
                problems.Add($"{id} does not say what no program does.");
            }

            var from = Words(one, "from");
            if (from.Count == 0)
            {
                problems.Add($"{id} follows nothing: a never follows a rule of the security record or a decision.");
            }

            foreach (var source in from)
            {
                if (status.TryGetValue(source, out var keptStatus))
                {
                    if (keptStatus != "kept")
                    {
                        problems.Add($"{id} follows {source}, which is not kept.");
                    }
                }
                else if (!decisions.Contains(source))
                {
                    problems.Add($"{id} follows {source}, which is neither a rule the member securityRules names nor a decision.");
                }
            }
        }

        // The kept lists: what each rule and each exception sorts into Read, Edit here or Move my focus, name by name
        // and app by app, whether it names its commands or not, so that a new command of any mark, and a name a
        // second app gains, fail here until somebody has looked at them.
        var sortedBy = rules.Where(rule => rule.KeepsNames).ToDictionary(rule => rule.Id, _ => new HashSet<(string App, string Name)>(), StringComparer.Ordinal);
        foreach (var exception in Items(file["exceptions"]).Where(exception => Kept.Contains(Word(exception, "permission"))))
        {
            sortedBy.TryAdd(Word(exception, "id"), []);
        }

        for (var index = 0; index < rows.Count; index++)
        {
            if (placed[index] is { } row && sortedBy.TryGetValue(row.By, out var ofRule))
            {
                ofRule.Add((rows[index].App, rows[index].Name));
            }
        }

        var keptRules = new HashSet<string>(StringComparer.Ordinal);
        foreach (var entry in Items(file["kept"]))
        {
            var id = Word(entry, "rule");
            if (!keptRules.Add(id))
            {
                problems.Add($"The member kept names {id} twice.");
                continue;
            }

            if (!sortedBy.TryGetValue(id, out var ofRule))
            {
                problems.Add($"The member kept names {id}, which is no rule and no exception that sorts into Read, Edit here or Move my focus.");
                continue;
            }

            var heldNames = new HashSet<(string App, string Name)>();
            foreach (var group in Items(entry["sorts"]))
            {
                var ofApps = Words(group, "apps") is { Count: > 0 } some ? some : apps;
                foreach (var name in Words(group, "names"))
                {
                    foreach (var app in ofApps)
                    {
                        heldNames.Add((app, name));
                        if (!ofRule.Contains((app, name)))
                        {
                            problems.Add($"The member kept says {id} sorts {app}, {name}, and it does not: take the name out of the kept list.");
                        }
                    }
                }
            }

            problems.AddRange(ofRule.Where(row => !heldNames.Contains(row)).OrderBy(row => row.Name, StringComparer.Ordinal).ThenBy(row => row.App, StringComparer.Ordinal)
                .Select(row => $"{id} sorts {row.App}, {row.Name}, which its kept list does not hold: a new command, or a name another app already had. Look at what it does, then name it in a rule or an exception, or add it to the member kept (tools\\capabilities.ps1 -Kept prints the lists)."));
        }

        problems.AddRange(sortedBy.Keys.Where(id => !keptRules.Contains(id)).Order(StringComparer.Ordinal).Select(id => $"{id} sorts into Read, Edit here or Move my focus, and the member kept has no list for it (tools\\capabilities.ps1 -Kept prints the lists)."));
        return outcome;
    }

    private static List<string> Problems(JsonNode file, IReadOnlyList<Row> rows) => Sort(file, rows).Problems;

    /// <summary>The command lines of a page under docs/axKit/capabilities, each with the heading it stands under: the words before the heading's first colon or comma.</summary>
    private static List<(string Section, string Text)> PageLines(string text)
    {
        var lines = new List<(string Section, string Text)>();
        var section = string.Empty;
        foreach (var line in text.ReplaceLineEndings("\n").Split('\n'))
        {
            if (line.StartsWith("## ", StringComparison.Ordinal))
            {
                var end = line.IndexOfAny([':', ',']);
                section = end < 0 ? line[3..] : line[3..end];
            }
            else if (line.StartsWith("- ", StringComparison.Ordinal))
            {
                lines.Add((section, line));
            }
        }

        return lines;
    }

    /// <summary>The words of the askers' exceptions that cover an entry of never, a confirmation or the inbox.</summary>
    private static List<string> ExceptionWords(JsonNode file, string cover) =>
        Items(file["askerExceptions"]?["rows"]).Where(row => Words(row, "covers").Contains(cover)).Select(row => Word(row, "says")).ToList();

    /// <summary>
    /// Which askers may ask a sorted row, and under which permission or confirmation (AX-11.17), as a line of an
    /// app's own page says it: tools/capabilities.ps1's words, worked out here again from the row's sorting, its app
    /// and the askers' exceptions.
    /// </summary>
    private static string Askers(JsonNode file, Placed put, bool protectedApp, bool itemWindow)
    {
        if (protectedApp)
        {
            return $"Askers: {ProtectedWords}.";
        }

        if (put.Never.Length > 0)
        {
            var words = ExceptionWords(file, put.Never);
            return words.Count == 0 ? $"Askers: his hands alone ({put.Never})." : $"Askers: no program; {string.Join("; ", words)}.";
        }

        var text = $"Askers: a program, a proved axHelp and a locked workflow's run, under {put.Permission}";
        if (put.Also.Count > 0)
        {
            text += " and " + string.Join(" and ", put.Also);
        }

        if (put.Confirmation.Length > 0)
        {
            text += $", with the confirmation {put.Confirmation} as a grave alert";
            var words = ExceptionWords(file, put.Confirmation);
            if (words.Count > 0)
            {
                text += "; " + string.Join("; ", words);
            }
        }

        if (itemWindow && put.Permission == "Edit here")
        {
            text += $"; a program's change goes to the inbox, and {string.Join(" and ", ExceptionWords(file, "inbox"))}";
        }

        return text + ".";
    }

    /// <summary>
    /// Every row whose line the pages do not hold as this class sorts it: under the heading of its permission (of what
    /// no program does, or of the undecided), starting with the words an alert names it by, ending with what sorted
    /// it, saying which askers may ask it, and naming the open questions that cover it and no other. A row stands on
    /// its app's page, or on the page of what every app has alike, where its askers are said as for an ordinary app
    /// and what holds in a protected app or an item window follows.
    /// </summary>
    private static List<string> PageProblems(JsonNode file, IReadOnlyList<Row> rows, Placed?[] placed, Func<string, string> pageOf)
    {
        var problems = new List<string>();
        var everyApp = PageLines(pageOf("every-app"));
        var pages = new Dictionary<string, List<(string Section, string Text)>>(StringComparer.Ordinal);
        var protectedApps = Items(file["apps"]).Where(app => Flag(app, "protected")).Select(app => Word(app, "app")).ToHashSet(StringComparer.Ordinal);
        var itemApps = Items(file["apps"]).Where(app => Flag(app, "itemWindow")).Select(app => Word(app, "app")).ToHashSet(StringComparer.Ordinal);
        for (var index = 0; index < rows.Count; index++)
        {
            var row = rows[index];
            if (placed[index] is not { } put)
            {
                continue;
            }

            if (!pages.TryGetValue(row.App, out var own))
            {
                own = PageLines(pageOf(row.App));
                pages[row.App] = own;
            }

            var section = put.Undecided ? "Undecided" : put.Never.Length > 0 ? "What no program does" : put.Permission;
            var start = put.Never.Length > 0 ? $"- {row.Alert}. No program: {put.Never}. " : $"- {row.Alert}. ";
            var end = $" {put.By}.";
            var open = put.Open.Count > 0 ? $" Open question: {string.Join(", ", put.Open)}. " : null;
            var ownAskers = Askers(file, put, protectedApps.Contains(row.App), itemApps.Contains(row.App));
            var sharedAskers = Askers(file, put, protectedApp: false, itemWindow: false);
            bool Holds((string Section, string Text) line, string askers) =>
                line.Section == section
                && (put.Undecided
                    ? line.Text == $"- {row.Alert}. {put.By}."
                    : line.Text.StartsWith(start, StringComparison.Ordinal) && line.Text.EndsWith(end, StringComparison.Ordinal)
                      && line.Text.Contains(askers, StringComparison.Ordinal)
                      && (open is null ? !line.Text.Contains(" Open question: ", StringComparison.Ordinal) : line.Text.Contains(open, StringComparison.Ordinal)));
            if (!own.Any(line => Holds(line, ownAskers)) && !everyApp.Any(line => Holds(line, sharedAskers)))
            {
                problems.Add($"The pages do not hold {row.App}, {row.Name} under {section}, sorted by {put.By}{(put.Open.Count > 0 ? " with the open question " + string.Join(", ", put.Open) : string.Empty)}, with its askers: run tools\\capabilities.ps1, and if it still differs the script and this class sort differently.");
            }
        }

        return problems;
    }

    private static string PageText(string name) => File.ReadAllText(Path.Combine(Root, "docs", "axKit", "capabilities", name + ".md"));

    /// <summary>
    /// What the page of a protected app says wrongly of who may ask: its window answers no program, so every command
    /// line says that no asker but his hands reaches it, and none lets a program, a proved axHelp or a workflow ask.
    /// </summary>
    private static List<string> ProtectedPageProblems(string app, string text)
    {
        var problems = new List<string>();
        foreach (var (section, line) in PageLines(text))
        {
            if (section == "Undecided")
            {
                continue;
            }

            if (!line.Contains($"Askers: {ProtectedWords}.", StringComparison.Ordinal) || line.Contains("a proved axHelp and a locked workflow's run, under", StringComparison.Ordinal))
            {
                problems.Add($"The page of {app} lets an asker but his hands reach this command: {line}");
            }
        }

        return problems;
    }

    /// <summary>The protected apps of the file, in order, joined as the pages name them.</summary>
    private static string ProtectedNames(JsonNode file) =>
        string.Join(", ", Items(file["apps"]).Where(app => Flag(app, "protected")).Select(app => Word(app, "app")).Order(StringComparer.Ordinal));

    /// <summary>
    /// What a line that stands for a protected app among others says wrongly: on the page of the commands every app
    /// has, every line a program may ask says, for the protected apps by name, that no asker but his hands reaches it
    /// there; in the main page's settings, a line of a group that holds a protected app, which a program may ask to
    /// change, says the same for that app, or for all of a group of protected apps alone.
    /// </summary>
    private static List<string> SharedProblems(string everyApp, string main, JsonNode file)
    {
        var problems = new List<string>();
        var names = ProtectedNames(file);
        foreach (var (section, line) in PageLines(everyApp))
        {
            if (section is "Undecided" or "What no program does")
            {
                continue;
            }

            if (!line.Contains($" In {names}: {ProtectedWords}.", StringComparison.Ordinal))
            {
                problems.Add($"every-app.md does not say of this row what holds in {names}: {line}");
            }
        }

        var protectedApps = Items(file["apps"]).Where(app => Flag(app, "protected")).Select(app => Word(app, "app")).Order(StringComparer.Ordinal).ToList();
        var owner = string.Empty;
        foreach (var line in main.ReplaceLineEndings("\n").Split('\n'))
        {
            if (line.StartsWith("### Settings of ", StringComparison.Ordinal))
            {
                owner = line["### Settings of ".Length..line.LastIndexOf(',')];
                continue;
            }

            if (line.StartsWith("#", StringComparison.Ordinal))
            {
                owner = string.Empty;
                continue;
            }

            if (owner.Length == 0 || !line.StartsWith("- ", StringComparison.Ordinal) || !line.Contains(", asked each time. ", StringComparison.Ordinal))
            {
                continue;
            }

            var owners = owner.Split(", ");
            var ofProtected = owner is "every app" or "the bundle" ? protectedApps : owners.Where(protectedApps.Contains).Order(StringComparer.Ordinal).ToList();
            if (ofProtected.Count == 0)
            {
                continue;
            }

            var alone = owner is not "every app" and not "the bundle" && ofProtected.Count == owners.Length;
            var wanted = alone ? $"In a protected app: {ProtectedWords}." : $"In {string.Join(", ", ofProtected)}: {ProtectedWords}.";
            if (!line.Contains(wanted, StringComparison.Ordinal))
            {
                problems.Add($"The settings of {owner} do not say of this line what holds in a protected app: {line}");
            }
        }

        return problems;
    }

    /// <summary>What two lists of names do not share: a name of the code the file lacks, a name of the file the code lacks.</summary>
    private static List<string> Differences(string what, IEnumerable<string> inFile, IEnumerable<string> inCode, string member)
    {
        var file = inFile.ToList();
        var code = inCode.ToHashSet(StringComparer.Ordinal);
        var problems = code.Where(name => !file.Contains(name)).Order(StringComparer.Ordinal).Select(name => $"The {what} {name} stands in the code and not in \"{member}\" of docs/axKit/capabilities.json: sort it there.").ToList();
        problems.AddRange(file.Where(name => !code.Contains(name)).Select(name => $"\"{member}\" of docs/axKit/capabilities.json names the {what} {name}, which the code does not have."));
        problems.AddRange(file.GroupBy(name => name, StringComparer.Ordinal).Where(group => group.Count() > 1).Select(group => $"\"{member}\" of docs/axKit/capabilities.json names the {what} {group.Key} twice."));
        return problems;
    }

    /// <summary>
    /// The kept settings a source text declares, each as its class, a period and its member: every public property
    /// with get and set of a class whose name ends in Settings (never a static class, which keeps nothing), without
    /// the members the settings file does not hold (an attribute JsonIgnore right above) and without the member that
    /// keeps what a newer axKit wrote (JsonExtensionData). A class's text ends at the closing brace at its own indent.
    /// </summary>
    private static List<string> SettingsOf(string text)
    {
        var found = new List<string>();
        var lines = text.ReplaceLineEndings("\n").Split('\n');
        for (var start = 0; start < lines.Length; start++)
        {
            var declared = SettingsClass.Match(lines[start]);
            if (!declared.Success)
            {
                continue;
            }

            var end = Array.FindIndex(lines, start + 1, line => line == "}");
            for (var index = start + 1; index < (end < 0 ? lines.Length : end); index++)
            {
                var member = KeptMember.Match(lines[index]);
                if (!member.Success)
                {
                    continue;
                }

                var left = false;
                for (var above = index - 1; above > start && lines[above].TrimStart().StartsWith('['); above--)
                {
                    left |= lines[above].Contains("JsonIgnore", StringComparison.Ordinal) || lines[above].Contains("JsonExtensionData", StringComparison.Ordinal);
                }

                if (!left)
                {
                    found.Add(declared.Groups["name"].Value + "." + member.Groups["name"].Value);
                }
            }
        }

        return found;
    }

    private static List<string> SettingsOfSrc()
    {
        var found = new List<string>();
        var marker = Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar;
        var other = Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar;
        foreach (var path in Directory.GetFiles(Path.Combine(Root, "src"), "*.cs", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        {
            if (!path.Contains(marker, StringComparison.Ordinal) && !path.Contains(other, StringComparison.Ordinal))
            {
                found.AddRange(SettingsOf(File.ReadAllText(path)));
            }
        }

        return found;
    }

    private static JsonNode Rule(JsonNode file, string id) => file["rules"]!.AsArray().Single(rule => Word(rule, "id") == id)!;

    private static JsonArray SettingsList(JsonNode entry)
    {
        if (entry["settings"] is not JsonArray list)
        {
            list = [];
            entry["settings"] = list;
        }

        return list;
    }

    [Fact]
    public void Every_command_of_the_inventory_is_sorted_once_and_every_word_is_of_its_closed_list()
    {
        var rows = ReadInventory();
        Assert.NotEmpty(rows);
        var problems = Problems(ReadFile(), rows);
        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    [Fact]
    public void A_row_no_rule_sorts_a_name_no_row_has_a_row_sorted_twice_a_word_outside_a_closed_list_and_a_rule_that_sorts_nothing_are_found()
    {
        var rows = ReadInventory();

        // A rule taken out: the rows it sorted are named, each with its fields.
        var file = ReadFile();
        var rules = file["rules"]!.AsArray();
        rules.Remove(Rule(file, "CR-47"));
        Assert.Contains(Problems(file, rows), problem => problem.StartsWith("No rule sorts ", StringComparison.Ordinal) && problem.Contains("mark change", StringComparison.Ordinal));

        // A new row of the inventory marked act: no rule sorts an act by its mark alone.
        file = ReadFile();
        List<Row> grown = [.. rows, new Row("axCalc", "Actions", "A planted command", "act", "none", "none", "none", "none", false)];
        Assert.Contains("No rule sorts axCalc, Actions, A planted command (mark act, withheld none, text none, key kind none): name it in a rule, an exception or an undecided entry of docs/axKit/capabilities.json.", Problems(file, grown));

        // An exception that names a command the inventory lacks, one that names a row another exception has, and
        // one that names an app without the row.
        file = ReadFile();
        var exceptions = file["exceptions"]!.AsArray();
        exceptions.Add(JsonNode.Parse("""{ "id": "X-97", "names": ["Context, No such command"], "permission": "Read", "reach": ["in-window"], "asks": [], "reason": "planted", "from": ["D1"] }"""));
        exceptions.Add(JsonNode.Parse("""{ "id": "X-98", "names": ["Actions, Answer"], "apps": ["axCalc", "axFile"], "permission": "Read", "reach": ["in-window"], "asks": [], "reason": "planted", "from": ["D1"] }"""));
        exceptions.Add(JsonNode.Parse("""{ "id": "The ninth", "names": [], "permission": "Read", "reach": ["in-window"], "asks": [], "reason": "planted", "from": ["D1"] }"""));
        var found = Problems(file, rows);
        Assert.Contains("X-97 names 'Context, No such command', which no row of the inventory has.", found);
        Assert.Contains("X-98 names 'Actions, Answer' in axFile, which has no such row.", found);
        Assert.Contains(found, problem => problem.StartsWith("axCalc, Actions, Answer is sorted by X-98 and stands under X-", StringComparison.Ordinal));
        Assert.Contains("An exception has the id 'The ninth', which is not X and a number.", found);

        // A permission, a reach, a kind of asking, a decision, a second permission and a higher outside their
        // lists; no reason.
        file = ReadFile();
        var first = file["rules"]!.AsArray()[0]!;
        first["permission"] = "Root";
        first["reach"] = new JsonArray("the-moon");
        first["asks"] = new JsonArray("twice");
        first["from"] = new JsonArray("D999");
        first["also"] = new JsonArray("Root");
        first["higher"] = JsonNode.Parse("""[{ "permission": "Run commands" }]""");
        first["reason"] = string.Empty;
        file["rules"]!.AsArray()[1]!["higher"] = JsonNode.Parse("""{ "permission": "Run commands", "when": "planted" }""");
        found = Problems(file, rows);
        Assert.Contains("CR-1 has the permission Root, which is none of the six that sort a command.", found);
        Assert.Contains("CR-1 has the reach the-moon, which is not of the closed list.", found);
        Assert.Contains("CR-1 asks by twice, which is not of the closed list.", found);
        Assert.Contains("CR-1 follows D999, which is no decision of the file.", found);
        Assert.Contains("CR-1 needs Root as well, which is none of the five other permissions that sort a command.", found);
        Assert.Contains("CR-1 has a higher that is not one permission, one confirmation or one never of the closed lists, or does not say when.", found);
        Assert.Contains($"{Word(file["rules"]![1], "id")} has higher as one entry: it is a list.", found);
        Assert.Contains("CR-1 has no reason.", found);

        // A permission beside a never, neither of them, a never outside its class, a confirmation outside the four,
        // and a confirmation beside a never, which needs none.
        file = ReadFile();
        Rule(file, "CR-7")["never"] = "N-1";
        Rule(file, "CR-43").AsObject().Remove("permission");
        Rule(file, "CR-2")["never"] = "N-99";
        Rule(file, "CR-1")["confirmation"] = "C-9";
        Rule(file, "CR-4")["confirmation"] = "C-3";
        found = Problems(file, rows);
        Assert.Contains("CR-7 has a permission and a never: one of the two.", found);
        Assert.Contains("CR-43 has neither a permission nor a never.", found);
        Assert.Contains("CR-2 has the never N-99, which is no entry of the class never.", found);
        Assert.Contains("CR-1 meets C-9, which is none of the four confirmations.", found);
        Assert.Contains("CR-4 meets a confirmation and gives no permission: a never needs none.", found);

        // A rule put before another with the same when: the later one sorts nothing. A name and a mark no row has.
        file = ReadFile();
        rules = file["rules"]!.AsArray();
        var copy = JsonNode.Parse(Rule(file, "CR-7").ToJsonString())!;
        copy["id"] = "CR-0";
        rules.Insert(0, copy);
        copy["when"]!["label"] = new JsonArray("No such label");
        copy["when"]!["mark"] = new JsonArray("raed");
        found = Problems(file, rows);
        Assert.Contains("CR-0 names 'No such label', which no row of the inventory has as its label.", found);
        Assert.Contains("CR-0 names 'raed', which no row of the inventory has as its mark.", found);
        copy["when"]!.AsObject().Remove("label");
        copy["when"]!.AsObject().Remove("mark");
        Assert.Contains("CR-7 sorts no row: a rule before it takes every row it names, or the inventory has none.", Problems(file, rows));

        // A rule that waits for the inventory may name what no row has yet and sort nothing; without the word it may not.
        // The inventory holds moves on reads of the Navigation menu alone, which CR-40 takes first, so CR-83 sorts nothing.
        file = ReadFile();
        var waiting = Rule(file, "CR-83");
        Assert.DoesNotContain(Problems(file, rows), problem => problem.StartsWith("CR-83 ", StringComparison.Ordinal));
        waiting.AsObject().Remove("waits");
        found = Problems(file, rows);
        Assert.Contains("CR-83 sorts no row: a rule before it takes every row it names, or the inventory has none.", found);
        waiting["when"]!["moves"] = new JsonArray("planted");
        found = Problems(file, rows);
        Assert.Contains("CR-83 names 'planted', which no row of the inventory has as its moves.", found);

        // A kind of call that asks each time without a rule, a field of a when that no row has, an id twice.
        file = ReadFile();
        file["asking"]!.AsArray().Add(JsonNode.Parse("""{ "id": "planted-kind", "meaning": "planted" }"""));
        file["rules"]!.AsArray()[0]!["when"]!["colour"] = new JsonArray("red");
        file["rules"]!.AsArray()[1]!["id"] = "CR-1";
        found = Problems(file, rows);
        Assert.Contains("No rule asks each time by planted-kind.", found);
        Assert.Contains("CR-1 asks about colour, which is no field of a row.", found);
        Assert.Contains("The id CR-1 stands twice.", found);

        // An undecided entry that names a row twice, one that covers nothing, and one that names what the file lacks.
        file = ReadFile();
        var undecided = file["undecided"]!.AsArray();
        undecided.Add(JsonNode.Parse("""{ "id": "U-97", "question": "planted", "commands": [{ "names": ["Window, Close all windows"] }] }"""));
        undecided.Add(JsonNode.Parse("""{ "id": "U-98", "question": "planted" }"""));
        undecided.Add(JsonNode.Parse("""{ "id": "U-99", "question": "planted", "rules": ["CR-999"], "asks": ["twice"], "tools": ["axkit_none"], "steps": ["hop"], "settings": ["No.Setting", "WindowSettings.FontSize"] }"""));
        found = Problems(file, rows);
        Assert.Contains(found, problem => problem.EndsWith("Window, Close all windows stands under undecided twice.", StringComparison.Ordinal));
        Assert.Contains("U-98 covers nothing: a question names the commands, the rules, the kinds of asking, the tools, the kinds of step or the settings it is about.", found);
        Assert.Contains("U-99 names CR-999, which is no rule and no exception.", found);
        Assert.Contains("U-99 names the kind of asking twice, which is not of the closed list.", found);
        Assert.Contains("U-99 names the tool axkit_none, which the member tools does not have.", found);
        Assert.Contains("U-99 names the kind of step hop, which the member steps does not have.", found);
        Assert.Contains("U-99 names the setting No.Setting, which the member settings does not have.", found);
        Assert.Contains("The setting WindowSettings.FontSize: a setting whose reading is undecided stands under a question of the member undecided, and only such a one.", found);
    }

    [Fact]
    public void A_new_command_or_a_name_a_second_app_gains_under_Read_Edit_here_or_Move_my_focus_fails_until_it_is_kept()
    {
        var rows = ReadInventory();
        var file = ReadFile();
        List<Row> grown =
        [
            .. rows,
            new Row("axCalc", "Actions", "A planted reading", "read", "none", "none", "none", "none", false),
            new Row("axCalc", "Actions", "A planted change", "change", "none", "none", "none", "none", false),
            new Row("axCalc", "Actions", "A planted opening", "open", "none", "none", "none", "none", false),
            new Row("axCalc", string.Empty, "A planted key", "read", "keyAlone", "none", "moves", "none", true),
        ];
        var found = Problems(file, grown);
        Assert.Contains(found, problem => problem.StartsWith("CR-43 sorts axCalc, Actions, A planted reading, which its kept list does not hold", StringComparison.Ordinal));
        Assert.Contains(found, problem => problem.StartsWith("CR-47 sorts axCalc, Actions, A planted change, which its kept list does not hold", StringComparison.Ordinal));
        Assert.Contains(found, problem => problem.StartsWith("CR-53 sorts axCalc, Actions, A planted opening, which its kept list does not hold", StringComparison.Ordinal));
        Assert.Contains(found, problem => problem.StartsWith("CR-28 sorts axCalc, A planted key, which its kept list does not hold", StringComparison.Ordinal));
        Assert.Equal(4, found.Count);

        // A name a second app gains is new as well: the lists are by app, for a rule that names no command, for one
        // that names its commands, and for an exception.
        var other = rows.First(row => row.Name == "Session, Refresh programs");
        found = Problems(file, [.. rows, other with { App = "axCalc" }]);
        Assert.Contains(found, problem => problem.StartsWith("CR-43 sorts axCalc, Session, Refresh programs, which its kept list does not hold", StringComparison.Ordinal));
        var named = rows.First(row => row.App == "axList" && row.Name == "Context, Move to section");
        found = Problems(file, [.. rows, named with { App = "axJSON" }]);
        Assert.Contains(found, problem => problem.StartsWith("CR-87 sorts axJSON, Context, Move to section, which its kept list does not hold", StringComparison.Ordinal));
        var widened = ReadFile();
        widened["exceptions"]!.AsArray().Single(exception => Word(exception, "id") == "X-1")!.AsObject().Remove("apps");
        var answer = rows.First(row => row.App == "axCalc" && row.Name == "Actions, Answer");
        found = Problems(widened, [.. rows, answer with { App = "axFile" }]);
        Assert.Contains(found, problem => problem.StartsWith("X-1 sorts axFile, Actions, Answer, which its kept list does not hold", StringComparison.Ordinal));

        // A kept name the rule no longer sorts, a rule without its list, a list of a rule that keeps none, a list twice.
        var kept = file["kept"]!.AsArray();
        var ofReads = kept.Single(entry => Word(entry, "rule") == "CR-43")!;
        ofReads["sorts"]!.AsArray().Add(JsonNode.Parse("""{ "apps": ["axCalc"], "names": ["Actions, Answer"] }"""));
        kept.Remove(kept.Single(entry => Word(entry, "rule") == "CR-53"));
        kept.Add(JsonNode.Parse("""{ "rule": "CR-9", "sorts": [] }"""));
        kept.Add(JsonNode.Parse("""{ "rule": "CR-43", "sorts": [] }"""));
        found = Problems(file, rows);
        Assert.Contains("The member kept says CR-43 sorts axCalc, Actions, Answer, and it does not: take the name out of the kept list.", found);
        Assert.Contains("CR-53 sorts into Read, Edit here or Move my focus, and the member kept has no list for it (tools\\capabilities.ps1 -Kept prints the lists).", found);
        Assert.Contains("The member kept names CR-9, which is no rule and no exception that sorts into Read, Edit here or Move my focus.", found);
        Assert.Contains("The member kept names CR-43 twice.", found);
    }

    [Fact]
    public void A_tool_a_step_a_setting_a_decision_and_Ask_out_of_form_are_found()
    {
        var rows = ReadInventory();
        var file = ReadFile();
        file["tools"]!.AsArray()[0]!.AsObject().Remove("permission");
        var step = file["steps"]!.AsArray()[0]!.AsObject();
        step.Remove("stated");
        file["steps"]!.AsArray()[1]!["statedWhen"] = "planted";
        var settings = file["settings"]!.AsArray();
        settings[0]!["read"] = "Control";
        settings[0]!["confirmation"] = "C-9";
        settings[1]!["holds"] = "planted";
        settings[2]!["trust"] = "trust";
        settings[3]!["of"] = "axNothing";
        settings[4]!.AsObject().Remove("change");
        settings[4]!["never"] = "N-99";
        if (settings[5]!["never"] is null)
        {
            settings[5]!["never"] = "N-16";
        }
        else
        {
            settings[5]!["change"] = "Change settings";
        }

        settings[6]!.AsObject().Remove("never");
        settings[6]!["change"] = "Root";
        file["decisions"]!.AsArray()[0]!["by"] = "somebody";
        var found = Problems(file, rows);
        Assert.Contains($"The tool {Word(file["tools"]![0], "tool")} has neither a permission nor a never.", found);
        Assert.Contains($"The step {Word(step, "step")} does not say whether its effect can be stated from the file.", found);
        Assert.Contains($"The step {Word(file["steps"]![1], "step")} is stated from the file and says when as well: one of the two.", found);
        Assert.Contains($"The setting {Word(settings[0], "id")} is neither Read, not read nor undecided.", found);
        Assert.Contains($"The setting {Word(settings[0], "id")} meets C-9, which is no confirmation, or it is no program's to change.", found);
        Assert.Contains($"The setting {Word(settings[1], "id")}: a setting that is not read says what it holds, and only such a one.", found);
        Assert.Contains($"The setting {Word(settings[2], "id")} has the mark trust and a program could change it: a setting of trust is never a program's.", found);
        Assert.Contains($"The setting {Word(settings[3], "id")} is of axNothing, which is no app of the inventory, nor every app, nor the bundle.", found);
        Assert.Contains($"The setting {Word(settings[4], "id")} names the never N-99, which is no entry of the class never.", found);
        Assert.Contains($"The setting {Word(settings[5], "id")} has both a permission to change it and a never, or neither.", found);
        Assert.Contains($"The setting {Word(settings[6], "id")} is changed under Root, which is none of the six permissions that sort.", found);
        Assert.Contains("D1 does not say by whom it is: the maintainer, or the assistant's reading.", found);

        // Ask: it starts on, a command of his hands that names a key, one of no known status; then the member gone.
        file = ReadFile();
        var ask = file["ask"]!;
        ask["atStart"] = "on";
        var command = ask["byHisHandsOnly"]!.AsArray()[0]!;
        command["key"] = "F1";
        command["status"] = "planted";
        found = Problems(file, rows);
        Assert.Contains("Ask does not start off where he has set nothing (atStart).", found);
        Assert.Contains($"'{Word(command, "name")}' names a key: a key is read from the bundle's key table, never written here.", found);
        Assert.Contains($"'{Word(command, "name")}' is neither decided, not built nor built.", found);
        file.AsObject().Remove("ask");
        Assert.Contains("Ask, the door, is not described (the member ask).", Problems(file, rows));
    }

    [Fact]
    public void A_setting_a_rule_names_says_what_the_rule_gives_and_a_setting_of_trust_is_no_programs()
    {
        var rows = ReadInventory();
        var file = ReadFile();

        // The file as it stands: every setting of trust is kept from every program by a never.
        var trusted = Items(file["settings"]).Where(setting => Word(setting, "trust").Length > 0).ToList();
        Assert.NotEmpty(trusted);
        Assert.All(trusted, setting => Assert.NotEmpty(Word(setting, "never")));

        // A rule of a permission that names a setting changed under another, a rule of a never that names a setting a
        // program may ask to change, and a setting the file lacks.
        SettingsList(Rule(file, "CR-54")).Add("WindowSettings.FontSize");
        SettingsList(Rule(file, "CR-8")).Add("WindowSettings.FontFamily");
        SettingsList(Rule(file, "CR-8")).Add("No.Setting");
        var found = Problems(file, rows);
        Assert.Contains("CR-54 gives Run commands and names the setting WindowSettings.FontSize, which says Change settings: one of the two is wrong.", found);
        Assert.Contains($"CR-8 gives never {Word(Rule(file, "CR-8"), "never")} and names the setting WindowSettings.FontFamily, which says Change settings: one of the two is wrong.", found);
        Assert.Contains("CR-8 names the setting No.Setting, which the member settings does not have.", found);
    }

    [Fact]
    public void The_permissions_the_roles_the_boxes_the_confirmations_and_the_askers_add_up_and_a_fault_in_them_is_found()
    {
        var rows = ReadInventory();

        // The file as it stands: seven permissions with Ask first, seven roles, four confirmations, four askers.
        var file = ReadFile();
        Assert.Equal(7, Items(file["permissions"]).Count());
        Assert.Equal("Ask", Word(file["permissions"]![0], "id"));
        Assert.Equal(7, Items(file["roles"]).Count());
        Assert.Equal(4, Items(file["confirmations"]).Count());
        Assert.Equal(4, Items(file["askers"]?["list"]).Count());

        // The permissions and their boxes: no door, a permission without what he hears, a scope outside the three, a
        // box that ends what no rule asks by, one given where its permission is not, one placed at no role.
        var permissions = file["permissions"]!.AsArray();
        permissions[0]!["door"] = false;
        var read = permissions.Single(permission => Word(permission, "id") == "Read")!;
        read.AsObject().Remove("heard");
        permissions.Single(permission => Word(permission, "id") == "Edit here")!["scopes"]!.AsArray().Add("forever");
        JsonNode Box(string id) => permissions.SelectMany(permission => Items(permission!["boxes"])).Single(box => Word(box, "id") == id);
        Box("save-without-asking")["ends"]!.AsArray().Add("twice");
        Box("run-without-asking")["scopes"]!.AsArray().Add("this app");
        Box("copy-without-asking")["role"] = "Nobody";
        var found = Problems(file, rows);
        Assert.Contains("The permissions have one door, Ask, and it stands first.", found);
        Assert.Contains("The permission Read does not say what he hears or its sentence.", found);
        Assert.Contains("The permission Edit here has scopes that are not of: axKit's default, this app, this session.", found);
        Assert.Contains("The box save-without-asking ends the asking by twice, which is not of the closed list.", found);
        Assert.Contains("The box run-without-asking is given this app, where its permission is not.", found);
        Assert.Contains("The box copy-without-asking is placed at Nobody, which is no role.", found);

        // The roles: the first without the door, one adding what is no permission, one adding what another added,
        // one given where not everything it holds may be set.
        file = ReadFile();
        var roles = file["roles"]!.AsArray();
        roles[0]!["adds"] = new JsonArray();
        roles[2]!["adds"]!.AsArray().Add("Root");
        roles[3]!["adds"]!.AsArray().Add("Read");
        roles[4]!["scopes"] = new JsonArray("axKit's default", "this app", "this session");
        found = Problems(file, rows);
        Assert.Contains("The first role adds the door, Ask.", found);
        Assert.Contains("No role adds Ask.", found);
        Assert.Contains($"The role {Word(roles[2], "id")} adds Root, which is no permission and no box.", found);
        Assert.Contains("Read is added by two roles.", found);
        Assert.Contains($"The role {Word(roles[4], "id")} is given in axKit's default, this app, this session, not where everything it holds may be set.", found);

        // A fifth confirmation, which nothing meets; the grave class empty; an exclusion of no box; an exception of
        // an asker that is not proved, covering what is nothing, saying nothing, following no decision; an app both
        // protected and an item window, and one that does not say whether it is sensitive.
        file = ReadFile();
        file["confirmations"]!.AsArray().Add(JsonNode.Parse("""{ "id": "C-5", "what": "planted", "from": ["D1"] }"""));
        file["grave"]!["list"] = new JsonArray();
        file["exclusions"]!["entries"]!.AsArray().Add(JsonNode.Parse("""{ "id": "E-1", "box": "no-box", "what": "planted" }"""));
        file["askerExceptions"]!["rows"]!.AsArray().Add(JsonNode.Parse("""{ "id": "AE-9", "asker": "program", "covers": ["N-99"], "says": "", "from": ["D999"] }"""));
        var apps = file["apps"]!.AsArray();
        apps.Single(app => Word(app, "app") == "axList")!["protected"] = true;
        apps.Single(app => Word(app, "app") == "axCalc")!.AsObject().Remove("sensitive");
        found = Problems(file, rows);
        Assert.Contains("Nothing meets the confirmation C-5.", found);
        Assert.Contains("The confirmations are a closed list of four.", found);
        Assert.Contains("The grave class is not described (the member grave).", found);
        Assert.Contains("The exclusion E-1 names no box, or does not say what it keeps out.", found);
        Assert.Contains("AE-9 is an exception of program, which is no proved asker.", found);
        Assert.Contains("AE-9 covers N-99, which is no entry of never, no confirmation and not the inbox.", found);
        Assert.Contains("AE-9 does not say what it allows.", found);
        Assert.Contains("AE-9 follows D999, which is no decision of the file.", found);
        Assert.Contains("axList is protected and an item window: a protected app answers no program.", found);
        Assert.Contains("axCalc does not say sensitive, true or false.", found);

        // The askers: a third proved one.
        file = ReadFile();
        file["askers"]!["list"]!.AsArray().Single(asker => Word(asker, "id") == "program")!["proved"] = true;
        Assert.Contains("The askers are a closed list of four: his hands, a program and the two proved askers.", Problems(file, rows));
    }

    [Fact]
    public void Every_rule_of_the_security_record_under_the_tools_door_is_named_and_none_is_dropped_without_the_maintainers_word()
    {
        var rows = ReadInventory();
        var file = ReadFile();
        var security = file["securityRules"]!;
        var named = security["rules"]!.AsArray();

        // The file as it stands: every rule kept or replaced, none dropped, and the class never and the rule for a
        // command with no row in their places.
        Assert.True(named.Count > 40, $"Only {named.Count} rules of the security record are named.");
        Assert.DoesNotContain(named, rule => Word(rule, "status") == "dropped");
        Assert.NotEmpty(Items(file["never"]?["entries"]));
        Assert.NotEmpty(Word(file["noRow"], "says"));

        // A rule of the door that the member does not name, one named twice, one that is no rule of the door, one
        // replaced by nothing, one replaced by a reading of the assistant's, one dropped without his word.
        var gone = Word(named[2], "id");
        named.RemoveAt(2);
        named.Add(JsonNode.Parse(named[0]!.ToJsonString()));
        named.Add(JsonNode.Parse("""{ "id": "SR-9999", "status": "kept", "about": "planted" }"""));
        // Every reading has been answered, so one decision is turned into a reading for the plant.
        Items(file["decisions"]).First(decision => Word(decision, "by") == "the maintainer")!["by"] = "the assistant's reading";
        var readings = Items(file["decisions"]).First(decision => Word(decision, "by") != "the maintainer");
        var kept = named.Where(rule => Word(rule, "status") == "kept").Take(5).ToList();
        kept[0]!["status"] = "replaced";
        kept[0]!.AsObject().Remove("by");
        kept[1]!["status"] = "replaced";
        kept[1]!["by"] = new JsonArray(Word(readings, "id"));
        kept[2]!["status"] = "dropped";

        // One replaced in part that does not say what of it still holds, one kept that says so, and a status
        // outside the closed list.
        var maintainers = Items(file["decisions"]).First(decision => Word(decision, "by") == "the maintainer");
        kept[3]!["status"] = "replaced in part";
        kept[3]!["by"] = new JsonArray(Word(maintainers, "id"));
        kept[4]!["keeps"] = "planted";
        security["statuses"]!.AsArray().Add("set aside");

        // A never that follows a rule that is no longer kept, one that follows nothing, and no rule for a command with no row.
        var never = file["never"]!["entries"]!.AsArray();
        never.Add(JsonNode.Parse($$"""{ "id": "N-98", "what": "planted", "from": ["{{Word(kept[2], "id")}}"] }"""));
        never.Add(JsonNode.Parse("""{ "id": "N-99", "what": "planted", "from": [] }"""));
        file["noRow"]!["alert"] = true;
        var found = Problems(file, rows);
        Assert.Contains($"{gone} of docs/axKit/security.json stands under tools-door and the member securityRules does not name it: say whether it is kept or replaced.", found);
        Assert.Contains($"The member securityRules names {Word(named[0], "id")} twice.", found);
        Assert.Contains("The member securityRules names SR-9999, which is no rule of docs/axKit/security.json under tools-door.", found);
        Assert.Contains($"{Word(kept[0], "id")} is replaced and does not say by which decision.", found);
        Assert.Contains($"{Word(kept[1], "id")} is replaced by {Word(readings, "id")}, which is not the maintainer's: only a decision of his replaces or drops a rule of the security record.", found);
        Assert.Contains($"{Word(kept[2], "id")} is dropped without the maintainer's word: nothing of the security record is dropped without it.", found);
        Assert.Contains($"{Word(kept[3], "id")}: a rule replaced in part says what of it still holds (keeps), and only such a one.", found);
        Assert.Contains($"{Word(kept[4], "id")}: a rule replaced in part says what of it still holds (keeps), and only such a one.", found);
        Assert.Contains("The statuses of the member securityRules are not kept, replaced in part, replaced, dropped.", found);
        Assert.Contains($"N-98 follows {Word(kept[2], "id")}, which is not kept.", found);
        Assert.Contains("N-99 follows nothing: a never follows a rule of the security record or a decision.", found);
        Assert.Contains("The member noRow does not say that a command with no row is by his hands only and that no alert names one.", found);

        // The members taken away whole.
        file = ReadFile();
        file.AsObject().Remove("securityRules");
        file.AsObject().Remove("never");
        file.AsObject().Remove("noRow");
        found = Problems(file, rows);
        Assert.Contains("The rules of the security record are not named (the member securityRules).", found);
        Assert.Contains("The class never is not described (the member never).", found);
        Assert.Contains("The member noRow does not say that a command with no row is by his hands only and that no alert names one.", found);
    }

    [Fact]
    public void The_pages_put_every_command_where_this_class_sorts_it_with_its_askers()
    {
        var rows = ReadInventory();
        var file = ReadFile();
        var outcome = Sort(file, rows);
        Assert.True(outcome.Problems.Count == 0, string.Join(Environment.NewLine, outcome.Problems));
        var problems = PageProblems(file, rows, outcome.Rows, PageText);
        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems.Take(40)));

        // A sorting that differs from the pages' is found: another permission, another rule, an open question
        // more, and a command put under what no program does.
        var index = rows.FindIndex(row => row.App == "axCalc" && row.Name == "Actions, Variables");
        var put = outcome.Rows[index]!;
        Assert.Equal("Move my focus", put.Permission);
        Assert.Empty(put.Open);
        const string Tail = ", with its askers: run tools\\capabilities.ps1, and if it still differs the script and this class sort differently.";
        string[] wanted =
        [
            $"The pages do not hold axCalc, Actions, Variables under Read, sorted by {put.By}{Tail}",
            $"The pages do not hold axCalc, Actions, Variables under Move my focus, sorted by CR-43{Tail}",
            $"The pages do not hold axCalc, Actions, Variables under Move my focus, sorted by {put.By} with the open question U-1{Tail}",
            $"The pages do not hold axCalc, Actions, Variables under What no program does, sorted by {put.By}{Tail}",
        ];
        var flagged = new Placed(put.By, put.Permission, put.Never, put.Confirmation, put.Undecided, put.Asks, put.Also, put.Ids);
        flagged.Open.Add("U-1");
        Placed[] changed = [put with { Permission = "Read" }, put with { By = "CR-43" }, flagged, put with { Permission = string.Empty, Never = "N-18" }];
        for (var planted = 0; planted < changed.Length; planted++)
        {
            outcome.Rows[index] = changed[planted];
            List<string> one = [wanted[planted]];
            Assert.Equal(one, PageProblems(file, rows, outcome.Rows, PageText));
        }

        // A line that does not say who may ask it: the askers taken out of axCalc's page.
        outcome.Rows[index] = put;
        var askers = Askers(file, put, protectedApp: false, itemWindow: false);
        Assert.Contains(askers, PageText("axCalc"), StringComparison.Ordinal);
        string Narrowed(string name) => name == "axCalc" ? PageText(name).Replace(askers, "Askers: a program.", StringComparison.Ordinal) : PageText(name);
        Assert.Contains($"The pages do not hold axCalc, Actions, Variables under Move my focus, sorted by {put.By}{Tail}", PageProblems(file, rows, outcome.Rows, Narrowed));

        // The headings and the lines are read as the pages write them.
        var lines = PageLines("# A page\n\n## Read: what \"Programs may read\" lets a program do, 1 command\n\n- One, in the Actions menu. Reach: in-window. CR-1.\n\n## What no program does, 1 command\n\nWords.\n\n- Two, a key with no menu item. No program: N-18. CR-2.\n\n## Undecided, 1 command\n\n- Three, in the Window menu. U-1.\n");
        List<(string Section, string Text)> expected =
        [
            ("Read", "- One, in the Actions menu. Reach: in-window. CR-1."),
            ("What no program does", "- Two, a key with no menu item. No program: N-18. CR-2."),
            ("Undecided", "- Three, in the Window menu. U-1."),
        ];
        Assert.Equal(expected, lines);
    }

    [Fact]
    public void The_page_of_a_protected_app_lets_no_asker_but_his_hands_reach_a_command()
    {
        var file = ReadFile();
        var protectedApps = Items(file["apps"]).Where(app => Flag(app, "protected")).Select(app => Word(app, "app")).Order(StringComparer.Ordinal).ToList();
        Assert.Equal(Protected, protectedApps);
        var problems = protectedApps.SelectMany(app => ProtectedPageProblems(app, PageText(app))).ToList();
        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));

        // A line of axPass that lets a program ask.
        var page = PageText("axPass");
        var words = $"Askers: {ProtectedWords}.";
        var at = page.IndexOf(words, StringComparison.Ordinal);
        Assert.True(at > 0, "The page of axPass says of no command who may ask it.");
        var planted = page[..at] + "Askers: a program, a proved axHelp and a locked workflow's run, under Edit here." + page[(at + words.Length)..];
        var one = Assert.Single(ProtectedPageProblems("axPass", planted));
        Assert.StartsWith("The page of axPass lets an asker but his hands reach this command: - ", one, StringComparison.Ordinal);
    }

    [Fact]
    public void A_line_that_stands_for_a_protected_app_among_others_says_what_holds_there()
    {
        var file = ReadFile();
        var names = ProtectedNames(file);
        var everyApp = PageText("every-app");
        var main = File.ReadAllText(Path.Combine(Root, "docs", "axKit", "capabilities.md"));
        var problems = SharedProblems(everyApp, main, file);
        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));

        // A line of every-app.md a program may ask, without what holds in the protected apps.
        var sentence = $" In {names}: {ProtectedWords}.";
        var line = PageLines(everyApp).First(one => one.Section is not "Undecided" and not "What no program does").Text;
        Assert.Contains(sentence, line, StringComparison.Ordinal);
        var planted = everyApp.Replace(line, line.Replace(sentence, string.Empty, StringComparison.Ordinal), StringComparison.Ordinal);
        var found = Assert.Single(SharedProblems(planted, main, file));
        Assert.StartsWith($"every-app.md does not say of this row what holds in {names}: - ", found, StringComparison.Ordinal);

        // In every group of settings that holds a protected app, its first line a program may ask to change without
        // what holds there.
        var protectedApps = Protected.ToList();
        var groups = main.ReplaceLineEndings("\n").Split('\n').Where(text => text.StartsWith("### Settings of ", StringComparison.Ordinal)).ToList();
        var planteds = 0;
        foreach (var group in groups)
        {
            var owner = group["### Settings of ".Length..group.LastIndexOf(',')];
            var owners = owner.Split(", ");
            if (owner is not "every app" and not "the bundle" && !owners.Any(protectedApps.Contains))
            {
                continue;
            }

            var start = main.IndexOf(group, StringComparison.Ordinal);
            var end = main.IndexOf("\n#", start + group.Length, StringComparison.Ordinal);
            var body = main[start..(end < 0 ? main.Length : end)];
            var first = body.ReplaceLineEndings("\n").Split('\n').FirstOrDefault(text => text.StartsWith("- ", StringComparison.Ordinal) && text.Contains(", asked each time. ", StringComparison.Ordinal));
            if (first is null)
            {
                continue;
            }

            var alone = owner is not "every app" and not "the bundle" && owners.All(protectedApps.Contains);
            var ofProtected = owner is "every app" or "the bundle" ? protectedApps : owners.Where(protectedApps.Contains).Order(StringComparer.Ordinal).ToList();
            var said = alone ? $" In a protected app: {ProtectedWords}." : $" In {string.Join(", ", ofProtected)}: {ProtectedWords}.";
            var broken = first.Replace(said, string.Empty, StringComparison.Ordinal);
            Assert.NotEqual(first, broken);
            planted = main[..start] + body.Replace(first, broken, StringComparison.Ordinal) + main[(end < 0 ? main.Length : end)..];
            found = Assert.Single(SharedProblems(everyApp, planted, file));
            Assert.StartsWith($"The settings of {owner} do not say of this line ", found, StringComparison.Ordinal);
            planteds++;
        }

        // Of every app, of the bundle, and the groups that hold a protected app with a setting a program may ask to change.
        Assert.True(planteds >= 2, $"Only {planteds} groups of settings hold a protected app and a setting a program may ask to change.");
    }

    [Fact]
    public void Every_setting_of_every_settings_class_in_src_stands_in_settings()
    {
        var inCode = SettingsOfSrc();
        var file = ReadFile();
        var byReading = Items(file["settings"]).Where(setting => Word(setting, "gathered").Length == 0).Select(setting => Word(setting, "id"));
        var problems = Differences("setting", byReading, inCode, "settings");

        // An entry gathered by hand is a setting kept outside the settings classes: never a member of one of them.
        var classes = inCode.Select(name => name[..name.IndexOf('.')]).ToHashSet(StringComparer.Ordinal);
        var byHand = Items(file["settings"]).Where(setting => Word(setting, "gathered").Length > 0).Select(setting => Word(setting, "id")).ToList();
        problems.AddRange(byHand.Where(id => classes.Contains(id.Split('.')[0])).Select(id => $"The setting {id} is marked gathered by hand, and its class is a settings class the test reads: take the mark away."));
        problems.AddRange(byHand.GroupBy(id => id, StringComparer.Ordinal).Where(group => group.Count() > 1).Select(group => $"The setting {group.Key} stands twice."));
        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
        Assert.NotEmpty(byHand);
    }

    [Fact]
    public void The_settings_of_a_class_are_read_as_written_and_a_setting_missing_on_either_side_is_found()
    {
        const string source = """
            namespace Planted;

            public sealed class OwnServer
            {
                public string Name { get; set; } = string.Empty;
            }

            public sealed class PlantedSettings : WindowSettings
            {
                public const int Default = 3;

                /// <summary>Kept.</summary>
                public bool Kept { get; set; } = true;

                public Dictionary<string, int?> Counts { get; set; } = [];

                [JsonIgnore]
                public string NotKept { get; set; } = string.Empty;

                [System.Text.Json.Serialization.JsonExtensionData]
                public Dictionary<string, JsonElement>? OtherMembers { get; set; }

                public static string Folder { get; set; } = string.Empty;

                public string Worked => Kept ? "yes" : "no";

                public void Load()
                {
                    var local = new OwnServer { Name = "x" };
                }
            }

            public static class ToolSettings
            {
                public static string Path { get; set; } = string.Empty;
            }

            public abstract class BaseSettings
            {
                public string? Font { get; init; }
            }
            """;
        List<string> kept = ["PlantedSettings.Kept", "PlantedSettings.Counts", "BaseSettings.Font"];
        Assert.Equal(kept, SettingsOf(source));

        // The classes of src are found at all: the test above cannot pass on an empty list.
        var inCode = SettingsOfSrc();
        Assert.Contains("WindowSettings.FontSize", inCode);
        Assert.Contains("BundleSettings.QuestionWord", inCode);
        Assert.DoesNotContain("BundleSettings.OtherMembers", inCode);
        Assert.True(inCode.Count > 100, $"Only {inCode.Count} settings were found in src.");

        var found = Differences("setting", ["A.One", "A.Two", "A.Two"], ["A.One", "A.Three"], "settings");
        List<string> expected =
        [
            "The setting A.Three stands in the code and not in \"settings\" of docs/axKit/capabilities.json: sort it there.",
            "\"settings\" of docs/axKit/capabilities.json names the setting A.Two, which the code does not have.",
            "\"settings\" of docs/axKit/capabilities.json names the setting A.Two, which the code does not have.",
            "\"settings\" of docs/axKit/capabilities.json names the setting A.Two twice.",
        ];
        Assert.Equal(expected, found);
    }

    [Fact]
    public void Every_kind_of_step_the_engine_knows_stands_in_steps()
    {
        var problems = Differences("kind of step", Items(ReadFile()["steps"]).Select(step => Word(step, "step")), ScriptLines.Known, "steps");
        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    [Fact]
    public void Every_tool_of_axKit_Tools_stands_in_tools()
    {
        var problems = Differences("tool", Items(ReadFile()["tools"]).Select(tool => Word(tool, "tool")), McpTools.All.Select(tool => tool.Name), "tools");
        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    [Fact]
    public void The_apps_are_the_bundles_with_the_sensitive_ones_the_access_layers_the_protected_apps_and_the_item_windows_marked()
    {
        var file = ReadFile();
        var problems = Differences("app", Items(file["apps"]).Select(app => Word(app, "app")), Dispatch.Apps.Select(app => app.Name), "apps");
        problems.AddRange(Differences("app of the inventory", Items(file["apps"]).Select(app => Word(app, "app")), ReadInventory().Select(row => row.App).Distinct(StringComparer.Ordinal), "apps"));
        foreach (var entry in Items(file["apps"]))
        {
            var app = Dispatch.Apps.FirstOrDefault(one => one.Name == Word(entry, "app"));
            if (app is null)
            {
                continue;
            }

            if (Flag(entry, "sensitive") != app.Sensitive)
            {
                problems.Add($"{app.Name}: sensitive is not what Dispatch.Apps says ({app.Sensitive}).");
            }

            if (Flag(entry, "overAProgram") != app.RunsAProgram)
            {
                problems.Add($"{app.Name}: overAProgram is not what Dispatch.Apps says ({app.RunsAProgram}).");
            }

            // The protected apps of AX-11.25 and the item windows of AX-11.24, by name: a change of either list is
            // a decision of the maintainer's, made here as well.
            if (Flag(entry, "protected") != Protected.Contains(app.Name))
            {
                problems.Add($"{app.Name}: protected is not {Protected.Contains(app.Name)}: the protected apps are {string.Join(", ", Protected)} (SPEC AX-11.25).");
            }

            if (Flag(entry, "itemWindow") != ItemWindows.Contains(app.Name))
            {
                problems.Add($"{app.Name}: itemWindow is not {ItemWindows.Contains(app.Name)}: the item windows are {string.Join(", ", ItemWindows)} (SPEC AX-11.24).");
            }
        }

        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }
}
