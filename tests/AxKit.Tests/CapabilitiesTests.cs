using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AxAutomate.Core;
using AxKit.Core;
using AxKit.Core.Mcp;

namespace AxKit.Tests;

/// <summary>
/// The table of capabilities, docs/axKit/capabilities.json: a proposal of how every capability of axKit will be sorted
/// under the five permissions of a window when the gate is built (docs/axKit/plan.md, the framework's layer a). It
/// changes nothing an app does, and this class holds no behaviour: it holds the record whole, so that a command, a
/// tool, a kind of step, a setting or a rule of the security record added elsewhere cannot stay out of it unseen. The
/// file against the command inventory (docs/axKit/window-commands.json): every row sorted exactly once, by an
/// exception written by hand or by the first rule that fits, or named under undecided; no rule, exception or undecided
/// entry naming a command the inventory lacks, and no word of a condition the inventory lacks; no rule that sorts
/// nothing; every permission, reach, kind of asking and extremely dangerous operation of its closed list; each kind of
/// call that asks each time with a rule; Admin's closed list of commands; and, for every rule and exception that
/// gives Read, Control or Automate, the kept list of the names it sorts, app by app, so that a new command of any mark
/// and a name a second app gains fail here until somebody has looked at them. The file against the security record
/// (docs/axKit/security.json): every rule under the tools' door named once, kept unless a decision of the maintainer's
/// replaces it in whole or in part (saying then what still holds), none dropped without his word; the class never
/// following kept rules. The pages of a sensitive app: nothing under Admin there is said to be a workflow's; and a line
/// or a group of settings that stands for a sensitive app among others says the same for that app by name, beside the
/// ordinary words. The file against the code: every setting of every settings class in src
/// (found by reading the sources, as <see cref="SettingsOf"/> says; the entries marked gathered by hand are the
/// settings kept elsewhere), every kind of step the engine knows (<see cref="ScriptLines.Known"/>), every tool
/// <see cref="McpTools.All"/> declares, and the apps of <see cref="Dispatch.Apps"/> with the sensitive ones and the
/// access layers marked. The sorting itself is tools/capabilities.ps1's, which writes the pages; this class repeats its
/// rule (first match wins) and reads the pages, so that the two cannot drift apart without one of them failing. Every
/// check has a planted case.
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

        /// <summary>It gives Read, Control or Automate: the names it sorts are kept in the file, app by app.</summary>
        public bool KeepsNames { get; } = keepsNames;

        public int Count { get; set; }
    }

    /// <summary>Where a row was put: what sorted it, its permission (none under undecided), and the open questions that cover it.</summary>
    private sealed record Placed(string By, string Permission, bool ByHand, bool Undecided, List<string> Asks, List<string> Ids)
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

    /// <summary>The permissions a rule or an exception may not give without keeping the names it sorts, app by app.</summary>
    private static readonly string[] Low = ["Read", "Control", "Automate"];

    /// <summary>What the table may do with a rule of the security record: the meaning of each is this class's, not the file's.</summary>
    private static readonly string[] Statuses = ["kept", "replaced in part", "replaced", "dropped"];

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

    private static HashSet<string> Ids(JsonNode file, string member) => Items(file[member]).Select(item => Word(item, "id")).ToHashSet(StringComparer.Ordinal);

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
        var permissions = Ids(file, "permissions");
        var reaches = Ids(file, "reach");
        var askings = Ids(file, "asking");
        var dangers = Ids(file, "dangerous");
        var decisions = Ids(file, "decisions");
        var apps = rows.Select(row => row.App).Distinct(StringComparer.Ordinal).ToList();
        var settings = new Dictionary<string, JsonNode>(StringComparer.Ordinal);
        foreach (var setting in Items(file["settings"]))
        {
            settings.TryAdd(Word(setting, "id"), setting);
        }

        void Sorting(JsonNode entry, string where, bool needsPermission)
        {
            var permission = Word(entry, "permission");
            if (permission.Length == 0)
            {
                if (needsPermission)
                {
                    problems.Add($"{where} has no permission.");
                }
            }
            else if (!permissions.Contains(permission))
            {
                problems.Add($"{where} has the permission {permission}, which is none of the five.");
            }

            var marks = Words(entry, "dangerous");
            problems.AddRange(Words(entry, "reach").Where(one => !reaches.Contains(one)).Select(one => $"{where} has the reach {one}, which is not of the closed list."));
            problems.AddRange(Words(entry, "asks").Where(one => !askings.Contains(one)).Select(one => $"{where} asks by {one}, which is not of the closed list."));
            problems.AddRange(marks.Where(one => !dangers.Contains(one)).Select(one => $"{where} is marked {one}, which is none of the extremely dangerous operations."));
            problems.AddRange(Words(entry, "from").Where(one => !decisions.Contains(one)).Select(one => $"{where} follows {one}, which is no decision of the file."));
            problems.AddRange(Words(entry, "also").Where(one => !permissions.Contains(one) || one == permission).Select(one => $"{where} needs {one} as well, which is none of the four other permissions."));

            // The higher permissions: a list, each one of the five with the words that say when.
            if (entry["higher"] is { } higher && higher is not JsonArray)
            {
                problems.Add($"{where} has higher as one entry: it is a list.");
            }

            if (Items(entry["higher"]).Any(one => !permissions.Contains(Word(one, "permission")) || Word(one, "when").Length == 0))
            {
                problems.Add($"{where} has a higher permission that is none of the five, or does not say when.");
            }

            // The settings its rows change: the entry's permission is each one's, a setting of trust makes it a
            // lasting permission, and the candidates to move down hold no setting of trust.
            foreach (var one in Words(entry, "settings"))
            {
                if (!settings.TryGetValue(one, out var setting))
                {
                    problems.Add($"{where} names the setting {one}, which the member settings does not have.");
                    continue;
                }

                if (Word(setting, "change") != permission)
                {
                    problems.Add($"{where} gives {permission} and names the setting {one}, which is changed under {Word(setting, "change")}: one of the two is wrong.");
                }

                var trust = Word(setting, "trust").Length > 0;
                if (trust && !marks.Contains("lasting-permission"))
                {
                    problems.Add($"{where} names the setting {one}, which carries trust, and is not marked lasting-permission.");
                }

                if (trust && Flag(entry, "candidates"))
                {
                    problems.Add($"{where} holds the candidates to move down and names the setting {one}, which carries trust: its command belongs in a rule of trust.");
                }
            }

            if (Word(entry, "reason").Length == 0)
            {
                problems.Add($"{where} has no reason.");
            }
        }

        Placed Place(JsonNode entry, string by, List<string> ids) =>
            new(by, Word(entry, "permission"), Flag(entry, "byHand"), Undecided: false, Words(entry, "asks"), ids);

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

                    placed[index] = new Placed(id, string.Empty, ByHand: false, Undecided: true, [], []);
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
                Sorting(rule, id, needsPermission: true);
            }

            rules.Add(new Compiled(rule, sets, sameLabel, asRow, waits, keepsNames: !asRow && Low.Contains(Word(rule, "permission"))));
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

            Sorting(exception, where, needsPermission: true);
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
                placed[index] = new Placed(twin.Undecided ? twin.By : $"{rule.Id}, as {twin.By}", twin.Permission, twin.ByHand, twin.Undecided, twin.Asks, [rule.Id, .. twin.Ids]);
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
            Sorting(tool, $"The tool {Word(tool, "tool")}", needsPermission: Word(tool, "permissionFrom").Length == 0);
        }

        foreach (var step in Items(file["steps"]))
        {
            Sorting(step, $"The step {Word(step, "step")}", needsPermission: Word(step, "permissionFrom").Length == 0);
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

        foreach (var setting in Items(file["settings"]))
        {
            var id = Word(setting, "id");
            if (!permissions.Contains(Word(setting, "change")))
            {
                problems.Add($"The setting {id} has no permission of the five to change it.");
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

            if (Word(setting, "trust").Length > 0 && Word(setting, "moveDown").Length > 0)
            {
                problems.Add($"The setting {id} has the mark trust and a proposal to move down: one of the two.");
            }

            var downTo = Word(setting, "moveDownTo");
            if (downTo.Length > 0 && (Word(setting, "moveDown").Length == 0 || !permissions.Contains(downTo) || downTo == "Admin"))
            {
                problems.Add($"The setting {id} moves down to {downTo} with no reason, or to no permission below Admin.");
            }

            problems.AddRange(Word(setting, "of").Split(", ").Where(owner => owner != "every app" && owner != "the bundle" && !apps.Contains(owner))
                .Select(owner => $"The setting {id} is of {owner}, which is no app of the inventory, nor every app, nor the bundle."));
        }

        // Admin's closed list: one command for each of the other permissions, and the one that lifts the refusal of requests.
        var commands = Items(file["adminCommands"]?["commands"]).ToList();
        var others = permissions.Where(permission => permission != "Admin").ToList();
        var setBy = commands.Select(command => Word(command, "sets")).Where(word => word.Length > 0).ToList();
        if (commands.Count != others.Count + 1 || setBy.Count != others.Count || others.Any(permission => !setBy.Contains(permission)) || commands.Count(command => Word(command, "lifts").Length > 0) != 1)
        {
            problems.Add("Admin's commands are a closed list: one for each of the other permissions, and the one that lifts the refusal of requests from outside.");
        }

        foreach (var command in commands)
        {
            var marks = Words(command, "dangerous");
            if (marks.Count == 0)
            {
                problems.Add($"Admin's command '{Word(command, "name")}' is marked as none of the extremely dangerous operations of a workflow.");
            }

            problems.AddRange(marks.Where(one => !dangers.Contains(one)).Select(one => $"Admin's command '{Word(command, "name")}' is marked {one}, which is none of the extremely dangerous operations."));
        }

        var admin = Items(file["permissions"]).FirstOrDefault(permission => Word(permission, "id") == "Admin");
        if (Word(admin, "mark").Length == 0 || Word(admin, "markSensitive").Length == 0)
        {
            problems.Add("Admin has no mark, or none for a sensitive app.");
        }

        if (Word(admin, "section").Length == 0 || Word(admin, "sectionSensitive").Length == 0 || Word(admin, "workflowSensitive").Length == 0)
        {
            problems.Add("Admin does not say what heads its rows (section), what heads them in a sensitive app (sectionSensitive), or that no step of a workflow does them there (workflowSensitive).");
        }

        if (!Word(admin, "inSensitiveApps").Contains("{apps}", StringComparison.Ordinal))
        {
            problems.Add("Admin does not say how a line shared with a sensitive app names those apps (inSensitiveApps, with {apps}).");
        }

        if (Word(file["requests"], "about").Length == 0)
        {
            problems.Add("The switch of requests from outside is not described (the member requests).");
        }
        else
        {
            var ofHands = Items(file["requests"]?["byHisHandsOnly"]).ToList();
            if (ofHands.Count == 0)
            {
                problems.Add("The switch of requests from outside has no command of his hands only.");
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

        foreach (var danger in dangers)
        {
            if (!Items(file["steps"]).Any(step => Words(step, "dangerous").Contains(danger)))
            {
                problems.Add($"No kind of step is marked {danger}.");
            }
        }

        // Who made each decision: the maintainer, or the assistant's reading, which is his to refuse.
        var bys = Words(file, "bys");
        var byOf = Items(file["decisions"]).ToDictionary(decision => Word(decision, "id"), decision => Word(decision, "by"), StringComparer.Ordinal);
        problems.AddRange(byOf.Where(decision => !bys.Contains(decision.Value)).Select(decision => $"{decision.Key} does not say by whom it is: {string.Join(", or ", bys)}."));

        // A command with no row: by his hands only, and no alert names one.
        if (Word(file["noRow"], "says").Length == 0 || !Flag(file["noRow"], "byHand") || file["noRow"]?["alert"] is not JsonValue alert || !alert.TryGetValue<bool>(out var named) || named)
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
        var never = Items(file["never"]?["entries"]).ToList();
        if (Word(file["never"], "about").Length == 0 || never.Count == 0)
        {
            problems.Add("The class never is not described (the member never).");
        }

        var neverIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var one in never)
        {
            var id = Word(one, "id");
            if (!neverIds.Add(id))
            {
                problems.Add($"The id {id} stands twice.");
            }

            if (Word(one, "what").Length == 0)
            {
                problems.Add($"{id} does not say what is never reached.");
            }

            var from = Words(one, "from");
            if (from.Count == 0)
            {
                problems.Add($"{id} follows nothing: a never follows a rule of the security record or a decision.");
            }

            foreach (var source in from)
            {
                if (status.TryGetValue(source, out var kept))
                {
                    if (kept != "kept")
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

        // The kept lists: what each rule and each exception sorts into Read, Control or Automate, name by name and
        // app by app, whether it names its commands or not, so that a new command of any mark, and a name a second
        // app gains, fail here until somebody has looked at them.
        var sortedBy = rules.Where(rule => rule.KeepsNames).ToDictionary(rule => rule.Id, _ => new HashSet<(string App, string Name)>(), StringComparer.Ordinal);
        foreach (var exception in Items(file["exceptions"]).Where(exception => Low.Contains(Word(exception, "permission"))))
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
                problems.Add($"The member kept names {id}, which is no rule and no exception that sorts into Read, Control or Automate.");
                continue;
            }

            var held = new HashSet<(string App, string Name)>();
            foreach (var group in Items(entry["sorts"]))
            {
                var ofApps = Words(group, "apps") is { Count: > 0 } some ? some : apps;
                foreach (var name in Words(group, "names"))
                {
                    foreach (var app in ofApps)
                    {
                        held.Add((app, name));
                        if (!ofRule.Contains((app, name)))
                        {
                            problems.Add($"The member kept says {id} sorts {app}, {name}, and it does not: take the name out of the kept list.");
                        }
                    }
                }
            }

            problems.AddRange(ofRule.Where(row => !held.Contains(row)).OrderBy(row => row.Name, StringComparer.Ordinal).ThenBy(row => row.App, StringComparer.Ordinal)
                .Select(row => $"{id} sorts {row.App}, {row.Name}, which its kept list does not hold: a new command, or a name another app already had. Look at what it does, then name it in a rule or an exception, or add it to the member kept (tools\\capabilities.ps1 -Kept prints the lists)."));
        }

        problems.AddRange(sortedBy.Keys.Where(id => !keptRules.Contains(id)).Order(StringComparer.Ordinal).Select(id => $"{id} sorts into Read, Control or Automate, and the member kept has no list for it (tools\\capabilities.ps1 -Kept prints the lists)."));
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

    /// <summary>
    /// Every row whose line the pages do not hold as this class sorts it: under the heading of its permission (of his
    /// hands alone, or of the undecided), starting with the words an alert names it by, ending with what sorted it,
    /// and naming the open questions that cover it and no other. A row stands on its app's page, or on the page of
    /// what every app has alike.
    /// </summary>
    private static List<string> PageProblems(IReadOnlyList<Row> rows, Placed?[] placed, Func<string, string> pageOf)
    {
        var problems = new List<string>();
        var everyApp = PageLines(pageOf("every-app"));
        var pages = new Dictionary<string, List<(string Section, string Text)>>(StringComparer.Ordinal);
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

            var section = put.Undecided ? "Undecided" : put.ByHand ? "By his hands alone" : put.Permission;
            var start = put.ByHand ? $"- {row.Alert}. Under {put.Permission}. " : $"- {row.Alert}. ";
            var end = $" {put.By}.";
            var open = put.Open.Count > 0 ? $" Open question: {string.Join(", ", put.Open)}. " : null;
            bool Holds((string Section, string Text) line) =>
                line.Section == section
                && (put.Undecided
                    ? line.Text == $"- {row.Alert}. {put.By}."
                    : line.Text.StartsWith(start, StringComparison.Ordinal) && line.Text.EndsWith(end, StringComparison.Ordinal)
                      && (open is null ? !line.Text.Contains(" Open question: ", StringComparison.Ordinal) : line.Text.Contains(open, StringComparison.Ordinal)));
            if (!own.Any(Holds) && !everyApp.Any(Holds))
            {
                problems.Add($"The pages do not hold {row.App}, {row.Name} under {section}, sorted by {put.By}{(put.Open.Count > 0 ? " with the open question " + string.Join(", ", put.Open) : string.Empty)}: run tools\\capabilities.ps1, and if it still differs the script and this class sort differently.");
            }
        }

        return problems;
    }

    private static string PageText(string name) => File.ReadAllText(Path.Combine(Root, "docs", "axKit", "capabilities", name + ".md"));

    /// <summary>
    /// What the page of a sensitive app says wrongly of what is sorted under Admin: its form has no Admin row and no
    /// step of a workflow reaches it, so the page holds the sentence that heads Admin's rows in a sensitive app and not
    /// the one about the commands of Admin, and each row under Admin says that no step of a workflow does it either,
    /// never that it is an extremely dangerous operation of a workflow.
    /// </summary>
    private static List<string> SensitivePageProblems(string app, string text, JsonNode file)
    {
        var problems = new List<string>();
        var admin = Items(file["permissions"]).First(permission => Word(permission, "id") == "Admin");
        var workflow = Word(admin, "workflowSensitive");
        if (text.Contains(Word(admin, "section"), StringComparison.Ordinal))
        {
            problems.Add($"The page of {app} says that a program that uses Admin runs the commands of Admin, which a sensitive app's form does not have.");
        }

        if (!text.Contains(Word(admin, "sectionSensitive"), StringComparison.Ordinal))
        {
            problems.Add($"The page of {app} does not head Admin's rows with the sentence for a sensitive app.");
        }

        foreach (var (section, line) in PageLines(text))
        {
            var byHand = section == "By his hands alone";
            var underAdmin = section == "Admin" || (byHand && line.Contains(". Under Admin. ", StringComparison.Ordinal));
            if (!underAdmin)
            {
                continue;
            }

            // A row by his hands alone says once that no step of a workflow does it: in its own words, not twice.
            if (byHand && line.Contains(ByHandWords, StringComparison.Ordinal) && line.Contains(workflow, StringComparison.Ordinal))
            {
                problems.Add($"The page of {app} says twice of this row that no step of a workflow does it: {line}");
            }
            else if (!line.Contains(byHand ? ByHandWords : workflow, StringComparison.Ordinal) || line.Contains("In a workflow, extremely dangerous", StringComparison.Ordinal))
            {
                problems.Add($"The page of {app} does not say of this row that no step of a workflow does it either: {line}");
            }
        }

        return problems;
    }

    /// <summary>The words a row by his hands alone says after its reach, tools/capabilities.ps1's own.</summary>
    private const string ByHandWords = "By his hands alone: no program and no step of a workflow.";

    /// <summary>The sensitive apps of the file, in order, joined as the pages name them.</summary>
    private static List<string> SensitiveApps(JsonNode file) =>
        Items(file["apps"]).Where(app => Flag(app, "sensitive")).Select(app => Word(app, "app")).Order(StringComparer.Ordinal).ToList();

    /// <summary>
    /// What the page of the commands every app has says wrongly of what is sorted under Admin: its lines stand for the
    /// sensitive apps as well, so its head and the opening of Admin say, for those apps by name, that their form has no
    /// Admin row and no step of a workflow does any of these, and each row under Admin says the ordinary words and then,
    /// for those apps, their mark and that no step of a workflow does it either.
    /// </summary>
    private static List<string> SharedPageProblems(string where, string text, JsonNode file)
    {
        var problems = new List<string>();
        var admin = Items(file["permissions"]).First(permission => Word(permission, "id") == "Admin");
        var apps = string.Join(", ", SensitiveApps(file));
        var prefix = Word(admin, "inSensitiveApps").Replace("{apps}", apps, StringComparison.Ordinal);
        var opening = $"{prefix} {Word(admin, "sectionSensitive")}";
        var sensitiveRow = $"{prefix} {Word(admin, "markSensitive")} {Word(admin, "workflowSensitive")}";
        var lines = text.ReplaceLineEndings("\n").Split('\n');
        var firstHeading = Array.FindIndex(lines, line => line.StartsWith("## ", StringComparison.Ordinal));
        if (!lines.Take(firstHeading < 0 ? lines.Length : firstHeading).Any(line => line.Contains(opening, StringComparison.Ordinal)))
        {
            problems.Add($"{where} does not say at its head that in {apps} the form has no Admin row and no step of a workflow does what stands under Admin.");
        }

        var adminHeading = Array.FindIndex(lines, line => line.StartsWith("## Admin", StringComparison.Ordinal));
        var openingLine = adminHeading < 0 ? null : lines.Skip(adminHeading + 1).FirstOrDefault(line => line.Length > 0);
        if (openingLine is null || !openingLine.Contains(Word(admin, "section"), StringComparison.Ordinal) || !openingLine.Contains(opening, StringComparison.Ordinal))
        {
            problems.Add($"{where} does not open Admin with both sentences: what a program that uses Admin runs, and that in {apps} the form has no Admin row.");
        }

        foreach (var (section, line) in PageLines(text))
        {
            if (section == "Admin" && !line.Contains(sensitiveRow, StringComparison.Ordinal))
            {
                problems.Add($"{where} does not say of this row what holds in {apps}: {line}");
            }
        }

        return problems;
    }

    /// <summary>
    /// What the main page's settings say wrongly of a setting changed under Admin: in a group of sensitive apps alone
    /// a line says their mark and that no step of a workflow changes it, never that it is an extremely dangerous
    /// operation of a workflow; in a group that holds a sensitive app among others (of every app and of the bundle,
    /// changed through any window, every sensitive app) a line says the ordinary words and then, for those sensitive
    /// apps by name, their mark and that no step of a workflow changes it either.
    /// </summary>
    private static List<string> SettingsSensitiveProblems(string text, JsonNode file)
    {
        var problems = new List<string>();
        var admin = Items(file["permissions"]).First(permission => Word(permission, "id") == "Admin");
        var sensitive = SensitiveApps(file);
        var workflow = Word(admin, "workflowSensitive");
        var owner = string.Empty;
        foreach (var line in text.ReplaceLineEndings("\n").Split('\n'))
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

            if (owner.Length == 0 || !line.StartsWith("- ", StringComparison.Ordinal) || !line.Contains(" To change: Admin. ", StringComparison.Ordinal))
            {
                continue;
            }

            var owners = owner.Split(", ");
            var ofSensitive = owner is "every app" or "the bundle" ? sensitive : owners.Where(sensitive.Contains).Order(StringComparer.Ordinal).ToList();
            if (ofSensitive.Count == 0)
            {
                continue;
            }

            if (ofSensitive.Count == owners.Length && owner is not "every app" and not "the bundle")
            {
                if (!line.Contains(Word(admin, "markSensitive"), StringComparison.Ordinal) || !line.Contains(workflow, StringComparison.Ordinal) || line.Contains("In a workflow, extremely dangerous", StringComparison.Ordinal))
                {
                    problems.Add($"The settings of {owner} do not say of this line that no step of a workflow changes it: {line}");
                }

                continue;
            }

            var apps = string.Join(", ", ofSensitive);
            var sensitiveLine = $"{Word(admin, "inSensitiveApps").Replace("{apps}", apps, StringComparison.Ordinal)} {Word(admin, "markSensitive")} {workflow}";
            if (!line.Contains(sensitiveLine, StringComparison.Ordinal))
            {
                problems.Add($"The settings of {owner} do not say of this line what holds in {apps}: {line}");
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
        var last = rules.Single(rule => Word(rule, "id") == "CR-47");
        rules.Remove(last);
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

        // A permission, a reach, a kind of asking, a dangerous operation, a decision, a second permission and a
        // higher one outside their lists; no reason.
        file = ReadFile();
        var first = file["rules"]!.AsArray()[0]!;
        first["permission"] = "Root";
        first["reach"] = new JsonArray("the-moon");
        first["asks"] = new JsonArray("twice");
        first["dangerous"] = new JsonArray("very");
        first["from"] = new JsonArray("D999");
        first["also"] = new JsonArray("Root");
        first["higher"] = JsonNode.Parse("""[{ "permission": "Agency" }]""");
        first["reason"] = string.Empty;
        file["rules"]!.AsArray()[1]!["higher"] = JsonNode.Parse("""{ "permission": "Agency", "when": "planted" }""");
        found = Problems(file, rows);
        Assert.Contains("CR-1 has the permission Root, which is none of the five.", found);
        Assert.Contains("CR-1 has the reach the-moon, which is not of the closed list.", found);
        Assert.Contains("CR-1 asks by twice, which is not of the closed list.", found);
        Assert.Contains("CR-1 is marked very, which is none of the extremely dangerous operations.", found);
        Assert.Contains("CR-1 follows D999, which is no decision of the file.", found);
        Assert.Contains("CR-1 needs Root as well, which is none of the four other permissions.", found);
        Assert.Contains("CR-1 has a higher permission that is none of the five, or does not say when.", found);
        Assert.Contains($"{Word(file["rules"]![1], "id")} has higher as one entry: it is a list.", found);
        Assert.Contains("CR-1 has no reason.", found);

        // A rule put before another with the same when: the later one sorts nothing. A name and a mark no row has.
        file = ReadFile();
        rules = file["rules"]!.AsArray();
        var copy = JsonNode.Parse(rules.Single(rule => Word(rule, "id") == "CR-7")!.ToJsonString())!;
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
        var waiting = file["rules"]!.AsArray().Single(rule => Word(rule, "id") == "CR-83")!;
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
    public void A_new_command_or_a_name_a_second_app_gains_under_Read_Control_or_Automate_fails_until_it_is_kept()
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
        var named = rows.First(row => row.App == "axTask" && row.Name == "Context, Move to section");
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
        Assert.Contains("CR-53 sorts into Read, Control or Automate, and the member kept has no list for it (tools\\capabilities.ps1 -Kept prints the lists).", found);
        Assert.Contains("The member kept names CR-9, which is no rule and no exception that sorts into Read, Control or Automate.", found);
        Assert.Contains("The member kept names CR-43 twice.", found);
    }

    [Fact]
    public void A_tool_a_step_a_setting_and_a_command_of_Admin_out_of_form_are_found()
    {
        var rows = ReadInventory();
        var file = ReadFile();
        file["tools"]!.AsArray()[0]!.AsObject().Remove("permission");
        var step = file["steps"]!.AsArray()[0]!.AsObject();
        step.Remove("stated");
        file["steps"]!.AsArray()[1]!["statedWhen"] = "planted";
        var settings = file["settings"]!.AsArray();
        settings[0]!["read"] = "Control";
        settings[1]!["holds"] = "planted";
        settings[2]!["trust"] = "trust";
        settings[3]!["of"] = "axNothing";
        settings[4]!["change"] = "Root";
        settings[5]!["moveDownTo"] = "Admin";
        var commands = file["adminCommands"]!["commands"]!.AsArray();
        commands[0]!.AsObject().Remove("dangerous");
        commands.RemoveAt(commands.Count - 1);
        var adminEntry = file["permissions"]!.AsArray().Single(permission => Word(permission, "id") == "Admin")!.AsObject();
        adminEntry.Remove("markSensitive");
        adminEntry.Remove("workflowSensitive");
        adminEntry["inSensitiveApps"] = "In the sensitive apps:";
        file.AsObject().Remove("requests");
        file["decisions"]!.AsArray()[0]!["by"] = "somebody";
        foreach (var one in file["steps"]!.AsArray())
        {
            one!.AsObject().Remove("dangerous");
        }

        var found = Problems(file, rows);
        Assert.Contains($"The tool {Word(file["tools"]![0], "tool")} has no permission.", found);
        Assert.Contains($"The step {Word(step, "step")} does not say whether its effect can be stated from the file.", found);
        Assert.Contains($"The step {Word(file["steps"]![1], "step")} is stated from the file and says when as well: one of the two.", found);
        Assert.Contains($"The setting {Word(settings[0], "id")} is neither Read, not read nor undecided.", found);
        Assert.Contains($"The setting {Word(settings[1], "id")}: a setting that is not read says what it holds, and only such a one.", found);
        Assert.Contains($"The setting {Word(settings[2], "id")} has the mark trust and a proposal to move down: one of the two.", found);
        Assert.Contains($"The setting {Word(settings[3], "id")} is of axNothing, which is no app of the inventory, nor every app, nor the bundle.", found);
        Assert.Contains($"The setting {Word(settings[4], "id")} has no permission of the five to change it.", found);
        Assert.Contains($"The setting {Word(settings[5], "id")} moves down to Admin with no reason, or to no permission below Admin.", found);
        Assert.Contains("Admin's commands are a closed list: one for each of the other permissions, and the one that lifts the refusal of requests from outside.", found);
        Assert.Contains($"Admin's command '{Word(commands[0], "name")}' is marked as none of the extremely dangerous operations of a workflow.", found);
        Assert.Contains("Admin has no mark, or none for a sensitive app.", found);
        Assert.Contains("Admin does not say what heads its rows (section), what heads them in a sensitive app (sectionSensitive), or that no step of a workflow does them there (workflowSensitive).", found);
        Assert.Contains("Admin does not say how a line shared with a sensitive app names those apps (inSensitiveApps, with {apps}).", found);
        Assert.Contains("The switch of requests from outside is not described (the member requests).", found);
        Assert.Contains("No kind of step is marked lasting-permission.", found);
        Assert.Contains("D1 does not say by whom it is: the maintainer, or the assistant's reading.", found);
    }

    [Fact]
    public void The_command_of_a_setting_of_trust_is_never_among_the_candidates_to_move_down_and_is_marked_a_lasting_permission()
    {
        var rows = ReadInventory();
        var file = ReadFile();

        // The file as it stands: one rule holds the candidates, and none of its settings carries trust.
        var candidates = file["rules"]!.AsArray().Where(rule => Flag(rule, "candidates")).ToList();
        var only = Assert.Single(candidates)!;
        Assert.NotEmpty(Words(only, "settings"));
        var trusted = Items(file["settings"]).Where(setting => Word(setting, "trust").Length > 0).Select(setting => Word(setting, "id")).ToList();
        Assert.NotEmpty(trusted);
        Assert.DoesNotContain(Words(only, "settings"), trusted.Contains);

        // A setting of trust named among the candidates, a setting the file lacks, and a rule whose permission is
        // not its setting's.
        var id = Word(only, "id");
        only["settings"]!.AsArray().Add(trusted[0]);
        only["settings"]!.AsArray().Add("No.Setting");
        var send = file["rules"]!.AsArray().Single(rule => Word(rule, "id") == "CR-54")!;
        send["settings"]!.AsArray().Add("WindowSettings.FontSize");
        var found = Problems(file, rows);
        Assert.Contains($"{id} holds the candidates to move down and names the setting {trusted[0]}, which carries trust: its command belongs in a rule of trust.", found);
        Assert.Contains($"{id} names the setting {trusted[0]}, which carries trust, and is not marked lasting-permission.", found);
        Assert.Contains($"{id} names the setting No.Setting, which the member settings does not have.", found);
        Assert.Contains("CR-54 gives Agency and names the setting WindowSettings.FontSize, which is changed under Admin: one of the two is wrong.", found);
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
        Assert.True(Flag(file["noRow"], "byHand"));

        // A rule of the door that the member does not name, one named twice, one that is no rule of the door, one
        // replaced by nothing, one replaced by a reading of the assistant's, one dropped without his word.
        var gone = Word(named[2], "id");
        named.RemoveAt(2);
        named.Add(JsonNode.Parse(named[0]!.ToJsonString()));
        named.Add(JsonNode.Parse("""{ "id": "SR-9999", "status": "kept", "about": "planted" }"""));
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
    public void The_pages_put_every_command_where_this_class_sorts_it()
    {
        var rows = ReadInventory();
        var file = ReadFile();
        var outcome = Sort(file, rows);
        Assert.True(outcome.Problems.Count == 0, string.Join(Environment.NewLine, outcome.Problems));
        var problems = PageProblems(rows, outcome.Rows, PageText);
        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems.Take(40)));

        // A sorting that differs from the pages' is found: another permission, another rule, an open question
        // more, and a command put under his hands alone.
        var index = rows.FindIndex(row => row.App == "axCalc" && row.Name == "Actions, Variables");
        var put = outcome.Rows[index]!;
        Assert.Equal("Automate", put.Permission);
        string[] wanted =
        [
            $"The pages do not hold axCalc, Actions, Variables under Read, sorted by {put.By}: run tools\\capabilities.ps1, and if it still differs the script and this class sort differently.",
            "The pages do not hold axCalc, Actions, Variables under Automate, sorted by CR-43: run tools\\capabilities.ps1, and if it still differs the script and this class sort differently.",
            $"The pages do not hold axCalc, Actions, Variables under Automate, sorted by {put.By} with the open question U-1: run tools\\capabilities.ps1, and if it still differs the script and this class sort differently.",
            $"The pages do not hold axCalc, Actions, Variables under By his hands alone, sorted by {put.By}: run tools\\capabilities.ps1, and if it still differs the script and this class sort differently.",
        ];
        Assert.Empty(put.Open);
        var flagged = new Placed(put.By, put.Permission, put.ByHand, put.Undecided, put.Asks, put.Ids);
        flagged.Open.Add("U-1");
        Placed[] changed = [put with { Permission = "Read" }, put with { By = "CR-43" }, flagged, put with { ByHand = true }];
        for (var planted = 0; planted < changed.Length; planted++)
        {
            outcome.Rows[index] = changed[planted];
            List<string> one = [wanted[planted]];
            Assert.Equal(one, PageProblems(rows, outcome.Rows, PageText));
        }

        // The headings and the lines are read as the pages write them.
        var lines = PageLines("# A page\n\n## Read: what it lets a program do, 1 command\n\n- One, in the Actions menu. Reach: in-window. CR-1.\n\n## By his hands alone, 1 command\n\nWords.\n\n- Two, a key with no menu item. Under Agency. CR-2.\n\n## Undecided, 1 command\n\n- Three, in the Window menu. U-1.\n");
        List<(string Section, string Text)> expected =
        [
            ("Read", "- One, in the Actions menu. Reach: in-window. CR-1."),
            ("By his hands alone", "- Two, a key with no menu item. Under Agency. CR-2."),
            ("Undecided", "- Three, in the Window menu. U-1."),
        ];
        Assert.Equal(expected, lines);
    }

    [Fact]
    public void The_pages_of_a_sensitive_app_say_that_no_step_of_a_workflow_does_what_is_sorted_under_Admin()
    {
        var file = ReadFile();
        var sensitive = Items(file["apps"]).Where(app => Flag(app, "sensitive")).Select(app => Word(app, "app")).ToList();
        Assert.NotEmpty(sensitive);
        var problems = sensitive.SelectMany(app => SensitivePageProblems(app, PageText(app), file)).ToList();
        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
        var workflow = Word(Items(file["permissions"]).First(permission => Word(permission, "id") == "Admin"), "workflowSensitive");
        Assert.Contains(sensitive, app => PageText(app).Contains(workflow, StringComparison.Ordinal));

        // The sentence about the commands of Admin in place of the sensitive one, and a row marked as an extremely
        // dangerous operation of a workflow.
        var admin = Items(file["permissions"]).First(permission => Word(permission, "id") == "Admin");
        var page = PageText("axPass");
        var planted = page.Replace(Word(admin, "sectionSensitive"), Word(admin, "section"), StringComparison.Ordinal);
        List<string> both =
        [
            "The page of axPass says that a program that uses Admin runs the commands of Admin, which a sensitive app's form does not have.",
            "The page of axPass does not head Admin's rows with the sentence for a sensitive app.",
        ];
        Assert.Equal(both, SensitivePageProblems("axPass", planted, file));
        var at = page.IndexOf(workflow, StringComparison.Ordinal);
        Assert.True(at > 0, "The page of axPass has no row under Admin.");
        planted = page[..at] + "In a workflow, extremely dangerous: lasting-permission." + page[(at + workflow.Length)..];
        var one = Assert.Single(SensitivePageProblems("axPass", planted, file));
        Assert.StartsWith("The page of axPass does not say of this row that no step of a workflow does it either: - ", one, StringComparison.Ordinal);

        // A row by his hands alone under Admin that says it twice, in its own words and in the sensitive sentence.
        var handsLine = PageLines(page).First(line => line.Section == "By his hands alone" && line.Text.Contains(". Under Admin. ", StringComparison.Ordinal)).Text;
        Assert.Contains(ByHandWords, handsLine, StringComparison.Ordinal);
        planted = page.Replace(handsLine, handsLine.Replace(ByHandWords, ByHandWords + " " + workflow, StringComparison.Ordinal), StringComparison.Ordinal);
        one = Assert.Single(SensitivePageProblems("axPass", planted, file));
        Assert.StartsWith("The page of axPass says twice of this row that no step of a workflow does it: - ", one, StringComparison.Ordinal);
    }

    [Fact]
    public void A_line_shared_with_a_sensitive_app_says_what_holds_there_beside_the_ordinary_words()
    {
        var file = ReadFile();
        var admin = Items(file["permissions"]).First(permission => Word(permission, "id") == "Admin");
        var apps = string.Join(", ", SensitiveApps(file));
        var prefix = Word(admin, "inSensitiveApps").Replace("{apps}", apps, StringComparison.Ordinal);
        var everyApp = PageText("every-app");
        Assert.Empty(SharedPageProblems("every-app.md", everyApp, file));
        var main = File.ReadAllText(Path.Combine(Root, "docs", "axKit", "capabilities.md"));
        Assert.Empty(SettingsSensitiveProblems(main, file));

        // The ordinary words stay on the shared rows: the mark of Admin and the operations of a workflow.
        Assert.Contains(PageLines(everyApp), line => line.Section == "Admin" && line.Text.Contains(Word(admin, "mark"), StringComparison.Ordinal) && line.Text.Contains("In a workflow, extremely dangerous", StringComparison.Ordinal));

        // The head without its sentence for the sensitive apps; the opening of Admin without it; a row without it.
        var opening = $"{prefix} {Word(admin, "sectionSensitive")}";
        var head = everyApp.IndexOf(opening, StringComparison.Ordinal);
        Assert.True(head > 0 && head < everyApp.IndexOf("\n## ", StringComparison.Ordinal), "every-app.md does not say its sentence for the sensitive apps at its head.");
        var planted = everyApp[..head] + everyApp[(head + opening.Length)..];
        var one = Assert.Single(SharedPageProblems("every-app.md", planted, file));
        Assert.Equal($"every-app.md does not say at its head that in {apps} the form has no Admin row and no step of a workflow does what stands under Admin.", one);
        var section = everyApp.IndexOf(opening, everyApp.IndexOf("\n## Admin", StringComparison.Ordinal), StringComparison.Ordinal);
        planted = everyApp[..section] + everyApp[(section + opening.Length)..];
        one = Assert.Single(SharedPageProblems("every-app.md", planted, file));
        Assert.Equal($"every-app.md does not open Admin with both sentences: what a program that uses Admin runs, and that in {apps} the form has no Admin row.", one);
        var sensitiveRow = $" {prefix} {Word(admin, "markSensitive")} {Word(admin, "workflowSensitive")}";
        var row = everyApp.IndexOf(sensitiveRow, StringComparison.Ordinal);
        planted = everyApp[..row] + everyApp[(row + sensitiveRow.Length)..];
        one = Assert.Single(SharedPageProblems("every-app.md", planted, file));
        Assert.StartsWith($"every-app.md does not say of this row what holds in {apps}: - ", one, StringComparison.Ordinal);

        // In every group of settings that holds a sensitive app, its first line under Admin without what holds there.
        var groups = main.ReplaceLineEndings("\n").Split('\n').Where(line => line.StartsWith("### Settings of ", StringComparison.Ordinal)).ToList();
        var sensitive = SensitiveApps(file);
        var planteds = 0;
        foreach (var group in groups)
        {
            var owner = group["### Settings of ".Length..group.LastIndexOf(',')];
            var owners = owner.Split(", ");
            if (owner is not "every app" and not "the bundle" && !owners.Any(sensitive.Contains))
            {
                continue;
            }

            var start = main.IndexOf(group, StringComparison.Ordinal);
            var end = main.IndexOf("\n#", start + group.Length, StringComparison.Ordinal);
            var body = main[start..(end < 0 ? main.Length : end)];
            var line = body.ReplaceLineEndings("\n").Split('\n').FirstOrDefault(text => text.StartsWith("- ", StringComparison.Ordinal) && text.Contains(" To change: Admin. ", StringComparison.Ordinal));
            if (line is null)
            {
                continue;
            }

            var alone = owner is not "every app" and not "the bundle" && owners.All(sensitive.Contains);
            var ofSensitive = owner is "every app" or "the bundle" ? sensitive : owners.Where(sensitive.Contains).Order(StringComparer.Ordinal).ToList();
            var sentence = $" {Word(admin, "inSensitiveApps").Replace("{apps}", string.Join(", ", ofSensitive), StringComparison.Ordinal)} {Word(admin, "markSensitive")} {Word(admin, "workflowSensitive")}";
            var broken = alone
                ? line.Replace(Word(admin, "workflowSensitive"), "In a workflow, extremely dangerous: lasting-permission.", StringComparison.Ordinal)
                : line.Replace(sentence, string.Empty, StringComparison.Ordinal);
            Assert.NotEqual(line, broken);
            planted = main[..start] + body.Replace(line, broken, StringComparison.Ordinal) + main[(end < 0 ? main.Length : end)..];
            one = Assert.Single(SettingsSensitiveProblems(planted, file));
            Assert.StartsWith($"The settings of {owner} do not say of this line ", one, StringComparison.Ordinal);
            planteds++;
        }

        // Of every app, of the bundle, the two groups shared with a sensitive app, and the sensitive apps' own.
        Assert.True(planteds >= 4, $"Only {planteds} groups of settings hold a sensitive app.");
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
    public void The_apps_are_the_bundles_with_the_sensitive_ones_and_the_access_layers_marked()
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

            // How a window starts: an ordinary one allowing requests from outside, a sensitive app refusing; and a
            // sensitive app's form has no Admin row, so that no program lifts its refusal.
            if (Word(entry, "requestsAtStart") != (app.Sensitive ? "refuses" : "allows"))
            {
                problems.Add($"{app.Name}: requestsAtStart is not '{(app.Sensitive ? "refuses" : "allows")}'.");
            }

            if (Flag(entry, "adminRow") == app.Sensitive)
            {
                problems.Add($"{app.Name}: adminRow is not {!app.Sensitive}: a sensitive app's form has no Admin row, and every other window's has one.");
            }
        }

        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }
}
