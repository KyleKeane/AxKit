using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using AxKit.Core;

namespace AxAutomate.Core;

/// <summary>One entry of a closed list of <c>docs/axKit/api.json</c>: its id and its one sentence of meaning.</summary>
public sealed record ApiKind(string Id, string Meaning);

/// <summary>
/// A rule of the file that gives a row its result from a fact the code states (<c>givesFromCode</c>): <c>choice</c> for a row
/// that is a choice, <c>keyKind moves</c> or <c>keyKind reads</c> for a key with no menu item of that kind.
/// </summary>
public sealed record ApiCodeRule(string When, string Gives, string Meaning);

/// <summary>The result a command of a mark gives when no rule of the code and no exception says otherwise (<c>givesByMark</c>).</summary>
public sealed record ApiMarkRule(string Mark, string Gives, string Meaning);

/// <summary>
/// A door a command may be run through: its id, its words on the page, whether it is built, whether its caller is outside
/// the window (axKit Tools, the command line: the window's lock decides for it), its meaning and the closed list of the
/// reasons a row is not reached through it.
/// </summary>
public sealed record ApiDoor(string Id, string Words, bool Built, bool Outside, string Meaning, IReadOnlyList<string> Reasons);

/// <summary>A command whose result is not its default, by its whole line (<see cref="CommandNames.Line"/>), the apps it is judged for (sorted), what it gives and why.</summary>
public sealed record ApiException(string Command, IReadOnlyList<string> Apps, string Gives, string Reason);

/// <summary><c>docs/axKit/api.json</c> read: the closed lists, the rules that give each row its result, the doors and the exceptions.</summary>
public sealed record ApiFile(IReadOnlyList<ApiKind> Takes, IReadOnlyList<ApiKind> Gives, IReadOnlyList<ApiCodeRule> GivesFromCode,
    IReadOnlyList<ApiMarkRule> GivesByMark, IReadOnlyList<ApiDoor> Doors, IReadOnlyList<ApiKind> Reasons, IReadOnlyList<ApiException> Exceptions);

/// <summary>A door a command is not reached through, and the reason, an id of that door's list.</summary>
public sealed record DoorWithheld(string Door, string Reason);

/// <summary>
/// One command's contract (docs/axKit/app-kit.md AK-2.7): its app, label and menus as the inventory has them, what it
/// takes, what it gives back beside its words, its mark, the doors it is reached through (in the file's order) and each
/// door it is not with its reason.
/// </summary>
public sealed record ContractLine(string App, string Label, string Menu, string Takes, string Gives, string Mark,
    IReadOnlyList<string> Doors, IReadOnlyList<DoorWithheld> NotThrough)
{
    /// <summary>The command's whole line, "Go to line, Navigation" (<see cref="CommandNames.Line"/>), as an exception names it.</summary>
    public string Command => CommandNames.Line(new CommandName(Label, Menu));
}

/// <summary>
/// The API of axKit as a contract (docs/axKit/app-kit.md AK-2.7; docs/axKit/plan.md, phase 2, lock 1): every command of
/// the command inventory (<see cref="CommandInventory"/>, docs/axKit/window-commands.json) joined with
/// <c>docs/axKit/api.json</c> into one line (<see cref="Lines"/>): what it takes, what it gives back as data beside its
/// words, its mark, the doors it is reached through and the reason for each it is not. Pure. The facts are the code's
/// wherever the code states them (the text a command takes, whether it is a choice, the kind of a key alone, its mark,
/// why it is withheld from axKit Tools, all through the inventory); the file adds only the closed lists, the default
/// result of a mark and the exceptions to it. The lock is the window's under every door (AxKitForm.ClickFor,
/// CommandGate.Decide), never this contract's: nothing here decides a run. <see cref="Problems"/> is what
/// <c>tests/AxAutomate.Tests/ApiContractTests</c> fails on; <see cref="Page"/> is <c>docs/axKit/api.md</c>, which
/// <c>tools/api-page.ps1</c> writes.
/// </summary>
public static class ApiContract
{
    public const string Format = "axkit-api 1";

    /// <summary>The file of the closed lists, from the repository's top.</summary>
    public const string File = "docs/axKit/api.json";

    /// <summary>The page of the contract, from the repository's top.</summary>
    public const string PagePath = "docs/axKit/api.md";

    /// <summary>The doors, in their order: the user's three, then the outside callers'.</summary>
    public static readonly IReadOnlyList<string> DoorIds = ["menu", "key", "palette", "tools", "commandLine"];

    /// <summary>The input kind of a row that is a choice, beside those of <see cref="TextTaken"/>.</summary>
    public const string Choice = "choice";

    /// <summary>The takes ids the file must list, in its order: every <see cref="TextTaken"/> member's name with its first letter small, then <see cref="Choice"/>.</summary>
    public static IReadOnlyList<string> TakesIds => [.. Enum.GetNames<TextTaken>().Select(Small), Choice];

    /// <summary>The marks as the inventory writes them, in <see cref="CommandMark"/>'s order.</summary>
    public static IReadOnlyList<string> Marks => [.. Enum.GetNames<CommandMark>().Select(name => name.ToLowerInvariant())];

    /// <summary>The reasons a command is withheld from axKit Tools, as the inventory writes them (<see cref="CommandCatalogue.Id(WithheldReason)"/>).</summary>
    public static IReadOnlyList<string> WithheldIds => [.. Enum.GetValues<WithheldReason>().Select(CommandCatalogue.Id)];

    /// <summary>The kinds of a key with no menu item, as the inventory writes them.</summary>
    public static IReadOnlyList<string> KeyKinds => [.. Enum.GetValues<KeyKind>().Select(CommandCatalogue.Id)];

    /// <summary>The file read, through <see cref="JsonText"/>; a fault of its shape throws <see cref="FormatException"/>.</summary>
    public static ApiFile Read(string json)
    {
        JsonNode? root;
        try
        {
            root = JsonText.Parse(json);
        }
        catch (JsonException refused)
        {
            throw new FormatException($"{File} does not read: {JsonText.Why(json, refused)}");
        }

        if (root is not JsonObject file || Text(file["format"]) != Format)
        {
            throw new FormatException($"{File} is not of the format {Format}");
        }

        return new ApiFile(
            [.. Entries(file, "takes").Select(entry => new ApiKind(Text(entry["id"]), Text(entry["meaning"])))],
            [.. Entries(file, "gives").Select(entry => new ApiKind(Text(entry["id"]), Text(entry["meaning"])))],
            [.. Entries(file, "givesFromCode").Select(entry => new ApiCodeRule(Text(entry["when"]), Text(entry["gives"]), Text(entry["meaning"])))],
            [.. Entries(file, "givesByMark").Select(entry => new ApiMarkRule(Text(entry["mark"]), Text(entry["gives"]), Text(entry["meaning"])))],
            [.. Entries(file, "doors").Select(entry => new ApiDoor(Text(entry["id"]), Text(entry["words"]), Flag(entry["built"]), Flag(entry["outside"]),
                Text(entry["meaning"]), Texts(entry["reasons"])))],
            [.. Entries(file, "reasons").Select(entry => new ApiKind(Text(entry["id"]), Text(entry["meaning"])))],
            [.. Entries(file, "exceptions").Select(entry => new ApiException(Text(entry["command"]), Texts(entry["apps"]), Text(entry["gives"]), Text(entry["reason"])))]);
    }

    /// <summary>What a row takes: <see cref="Choice"/> for a choice, else its text's kind, "none" for no text.</summary>
    public static string TakesOf(ListedCommand row) => row.Choice ? Choice : row.Text.Length > 0 ? row.Text : Small(nameof(TextTaken.None));

    /// <summary>
    /// What a row gives when no exception names it: the first rule of the code that holds (a choice, a row that moves,
    /// a key alone that moves or reads), else its mark's; empty when neither the rules nor the marks of the file have it.
    /// </summary>
    public static string DefaultGives(ListedCommand row, ApiFile api)
    {
        foreach (var rule in api.GivesFromCode)
        {
            if (Holds(rule.When, row))
            {
                return rule.Gives;
            }
        }

        return api.GivesByMark.FirstOrDefault(rule => rule.Mark == row.Mark)?.Gives ?? string.Empty;
    }

    /// <summary>Why a row is not reached through a door, or null when it is (the rule of each door is the class summary's and AK-2.7's).</summary>
    public static string? NotReached(ApiDoor door, ListedCommand row)
    {
        if (door.Outside)
        {
            // The window's lock decides for every outside caller alike: a row withheld from axKit Tools is withheld from
            // each of them for the same reason (empty when the inventory gives none, which Problems names).
            if (!row.Ai)
            {
                return row.Withheld;
            }

            return door.Built ? null : NotBuilt;
        }

        return door.Id switch
        {
            "menu" or "palette" => row.KeyOnly ? CommandCatalogue.Id(WithheldReason.KeyAlone) : null,
            "key" => row.Key.Length == 0 && row.Also.Count == 0 && row.KeyText.Length == 0 ? NoKey : null,
            _ => null,
        };
    }

    /// <summary>The reason of a row with no key at all.</summary>
    public const string NoKey = "noKey";

    /// <summary>The reason of a door that is not built yet.</summary>
    public const string NotBuilt = "notBuilt";

    /// <summary>Every row of the inventory as its contract line, one line a row, in the inventory's order.</summary>
    public static IReadOnlyList<ContractLine> Lines(IReadOnlyList<InventoryApp> apps, ApiFile api)
    {
        var lines = new List<ContractLine>();
        foreach (var app in apps)
        {
            foreach (var row in app.Commands)
            {
                var doors = new List<string>();
                var not = new List<DoorWithheld>();
                foreach (var door in api.Doors)
                {
                    if (NotReached(door, row) is { } why)
                    {
                        not.Add(new DoorWithheld(door.Id, why));
                    }
                    else
                    {
                        doors.Add(door.Id);
                    }
                }

                var exception = ExceptionOf(api, app.App, row);
                lines.Add(new ContractLine(app.App, row.Label, row.Menu, TakesOf(row), exception?.Gives ?? DefaultGives(row, api), row.Mark, doors, not));
            }
        }

        return lines;
    }

    /// <summary>
    /// What is wrong with the file and the inventory together, one line each; empty when they agree. The file: an id
    /// twice or without its meaning in a list; the takes not <see cref="TakesIds"/>; the doors not <see cref="DoorIds"/>,
    /// or a door's reason in no list (its own reasons, or <see cref="WithheldIds"/>); an outside door without every
    /// <see cref="WithheldIds"/> reason; a reason of the file's own that no door names; a mark of <see cref="Marks"/>
    /// without its result or a result not in the gives; a rule of the code of an unknown kind. The rows: a mark, a text,
    /// a key's kind or a withheld reason outside its closed list; a choice that takes a text; a key alone or a choice
    /// that says it moves; a row withheld from a door
    /// with no reason of that door's list. The exceptions: one that names no row of an app it is judged for, that
    /// equals the default there, without its reason or apps, with its apps out of order, or twice for a row.
    /// </summary>
    public static IReadOnlyList<string> Problems(IReadOnlyList<InventoryApp> apps, ApiFile api)
    {
        var problems = new List<string>();
        var gives = api.Gives.Select(kind => kind.Id).ToList();
        foreach (var (name, list) in new[] { ("takes", api.Takes), ("gives", api.Gives), ("reasons", api.Reasons) })
        {
            Kinds(name, list, problems);
        }

        if (!api.Takes.Select(kind => kind.Id).SequenceEqual(TakesIds))
        {
            problems.Add($"{File}: the takes are {string.Join(", ", api.Takes.Select(kind => kind.Id))}; they are the members of TextTaken and choice, in that order: {string.Join(", ", TakesIds)}");
        }

        if (!api.Doors.Select(door => door.Id).SequenceEqual(DoorIds))
        {
            problems.Add($"{File}: the doors are {string.Join(", ", api.Doors.Select(door => door.Id))}; they are {string.Join(", ", DoorIds)}, in that order");
        }

        var ownReasons = api.Reasons.Select(kind => kind.Id).ToList();
        foreach (var door in api.Doors)
        {
            if (string.IsNullOrWhiteSpace(door.Meaning) || string.IsNullOrWhiteSpace(door.Words))
            {
                problems.Add($"{File}: the door {door.Id} has no meaning or no words");
            }

            foreach (var reason in door.Reasons.Where(reason => !ownReasons.Contains(reason) && !WithheldIds.Contains(reason)))
            {
                problems.Add($"{File}: the door {door.Id} names the reason {reason}, which is neither a reason of the file nor of WithheldReason");
            }

            if (door.Outside && WithheldIds.Except(door.Reasons).ToList() is { Count: > 0 } missing)
            {
                problems.Add($"{File}: the door {door.Id} is an outside caller's, under the window's lock, and lacks the reasons of WithheldReason {string.Join(", ", missing)}");
            }

            if (!door.Built && !door.Reasons.Contains(NotBuilt))
            {
                problems.Add($"{File}: the door {door.Id} is not built and does not name the reason {NotBuilt}");
            }
        }

        foreach (var reason in ownReasons.Where(reason => !api.Doors.Any(door => door.Reasons.Contains(reason))))
        {
            problems.Add($"{File}: the reason {reason} is named by no door");
        }

        foreach (var mark in Marks)
        {
            var rule = api.GivesByMark.Where(rule => rule.Mark == mark).ToList();
            if (rule.Count != 1 || !gives.Contains(rule[0].Gives) || string.IsNullOrWhiteSpace(rule[0].Meaning))
            {
                problems.Add($"{File}: the mark {mark} has not one result of the gives with its meaning in givesByMark");
            }
        }

        foreach (var rule in api.GivesByMark.Where(rule => !Marks.Contains(rule.Mark)))
        {
            problems.Add($"{File}: givesByMark names {rule.Mark}, which is no mark");
        }

        foreach (var rule in api.GivesFromCode)
        {
            if (!KnownWhen(rule.When) || !gives.Contains(rule.Gives) || string.IsNullOrWhiteSpace(rule.Meaning))
            {
                problems.Add($"{File}: the rule of the code \"{rule.When}\" is not one of choice, moves or keyKind with a kind, gives no result of the list, or has no meaning");
            }
        }

        foreach (var app in apps)
        {
            foreach (var row in app.Commands)
            {
                var named = $"{app.App}: {CommandNames.Line(new CommandName(row.Label, row.Menu))}";
                if (!Marks.Contains(row.Mark))
                {
                    problems.Add($"{named} is marked \"{row.Mark}\", which is none of {string.Join(", ", Marks)}");
                }

                if (row.Text.Length > 0 && !TakesIds.Contains(row.Text))
                {
                    problems.Add($"{named} takes the text \"{row.Text}\", which is none of the takes");
                }

                if (row.Choice && row.Text.Length > 0)
                {
                    problems.Add($"{named} is a choice and takes a text: one input kind a command");
                }

                if (row.Moves && (row.KeyOnly || row.Choice))
                {
                    problems.Add($"{named} moves and is {(row.KeyOnly ? "a key alone, whose kind says what it does" : "a choice, which gives a setting")}: moves is a menu row's");
                }

                if (row.KeyKind.Length > 0 && !KeyKinds.Contains(row.KeyKind))
                {
                    problems.Add($"{named} has the key's kind \"{row.KeyKind}\", which is none of {string.Join(", ", KeyKinds)}");
                }

                if (row.Withheld.Length > 0 && !WithheldIds.Contains(row.Withheld))
                {
                    problems.Add($"{named} is withheld for \"{row.Withheld}\", which is no WithheldReason");
                }

                foreach (var door in api.Doors)
                {
                    if (NotReached(door, row) is { } why && !door.Reasons.Contains(why))
                    {
                        problems.Add(why.Length == 0
                            ? $"{named} is not reached through {door.Id} and gives no reason: the inventory is older than the catalogue; write it anew"
                            : $"{named} is not reached through {door.Id} for \"{why}\", which is none of that door's reasons");
                    }
                }
            }
        }

        foreach (var exception in api.Exceptions)
        {
            var label = $"{File}: the exception {exception.Command}";
            if (string.IsNullOrWhiteSpace(exception.Reason))
            {
                problems.Add($"{label} has no reason");
            }

            if (!gives.Contains(exception.Gives))
            {
                problems.Add($"{label} gives \"{exception.Gives}\", which is none of the gives");
            }

            if (exception.Apps.Count == 0)
            {
                problems.Add($"{label} names no app");
            }
            else if (!exception.Apps.SequenceEqual(exception.Apps.Order(StringComparer.OrdinalIgnoreCase)))
            {
                problems.Add($"{label} has its apps out of order: {string.Join(", ", exception.Apps.Order(StringComparer.OrdinalIgnoreCase))}");
            }

            foreach (var app in exception.Apps)
            {
                var rows = CommandInventory.Of(apps, app).Where(row => SameText(CommandNames.Line(new CommandName(row.Label, row.Menu)), exception.Command)).ToList();
                if (rows.Count == 0)
                {
                    problems.Add($"{label} names no command of {app} (gone or renamed): take the app off it, or the exception away");
                }
                else if (rows.All(row => DefaultGives(row, api) == exception.Gives))
                {
                    problems.Add($"{label} gives {exception.Gives} in {app}, which is its default there: take the app off it");
                }

                if (api.Exceptions.Count(other => SameText(other.Command, exception.Command) && other.Apps.Any(one => Same(one, app))) > 1)
                {
                    problems.Add($"{label} is listed more than once for {app}");
                }
            }
        }

        return problems.Distinct().ToList();
    }

    /// <summary>
    /// The page <c>docs/axKit/api.md</c> (written by <c>tools/api-page.ps1</c>, read by speech): what it is, the closed
    /// lists with their meanings, the counts, then one heading an app and one line a command, in the lines' order, each
    /// line labelled ("takes", "gives", the mark, "through", "not through"); line feeds, ending with one.
    /// </summary>
    public static string Page(IReadOnlyList<ContractLine> lines, ApiFile api)
    {
        var text = new StringBuilder();
        void Line(string line = "") => text.Append(line).Append('\n');

        Line("# The API: every command as a contract");
        Line();
        Line("Written by tools\\api-page.ps1 from docs/axKit/window-commands.json, the command inventory the window runs write, and");
        Line("docs/axKit/api.json, the closed lists: never by hand (docs/axKit/app-kit.md AK-2.7). One heading an app and one line a");
        Line("command: its name, what it takes, what it gives back as data beside its words, its mark, the doors it is reached");
        Line("through, and each door it is not with the reason. A reason of axKit Tools and of the command line is a WithheldReason");
        Line("of the window's own lock, the same for every outside caller; tools\\withheld.ps1 says what each means.");
        Line();
        Line("## The closed lists");
        Line();
        Line("What a command takes:");
        Line();
        foreach (var kind in api.Takes)
        {
            Line($"- {kind.Id}: {kind.Meaning}");
        }

        Line();
        Line("What a command gives back beside its words:");
        Line();
        foreach (var kind in api.Gives)
        {
            Line($"- {kind.Id}: {kind.Meaning}");
        }

        Line();
        Line("What it gives when the code says (first that holds), else by its mark:");
        Line();
        foreach (var rule in api.GivesFromCode)
        {
            Line($"- {rule.When}: {rule.Gives}. {rule.Meaning}");
        }

        foreach (var rule in api.GivesByMark)
        {
            Line($"- marked {rule.Mark}: {rule.Gives}. {rule.Meaning}");
        }

        Line();
        Line("The doors:");
        Line();
        foreach (var door in api.Doors)
        {
            Line($"- {door.Id}, {door.Words}{(door.Built ? string.Empty : ", not built")}: {door.Meaning} Its reasons: {string.Join(", ", door.Reasons)}.");
        }

        Line();
        Line("The reasons of the file's own:");
        Line();
        foreach (var kind in api.Reasons)
        {
            Line($"- {kind.Id}: {kind.Meaning}");
        }

        Line();
        Line("The exceptions to the result of a mark:");
        Line();
        if (api.Exceptions.Count == 0)
        {
            Line("- none.");
        }

        foreach (var exception in api.Exceptions)
        {
            Line($"- {exception.Command}, in {string.Join(", ", exception.Apps)}: gives {exception.Gives}. {exception.Reason}");
        }

        var appNames = lines.Select(line => line.App).Distinct().ToList();
        Line();
        Line("## The counts");
        Line();
        Line($"- {lines.Count} commands in {appNames.Count} apps.");
        Line("- Takes: " + string.Join(", ", api.Takes.Select(kind => $"{kind.Id} {lines.Count(line => line.Takes == kind.Id)}")) + ".");
        Line("- Gives: " + string.Join(", ", api.Gives.Select(kind => $"{kind.Id} {lines.Count(line => line.Gives == kind.Id)}")) + ".");
        Line("- Through: " + string.Join(", ", api.Doors.Select(door => $"{door.Id} {lines.Count(line => line.Doors.Contains(door.Id))}")) + ".");
        Line($"- Exceptions: {api.Exceptions.Count}, over {api.Exceptions.Sum(exception => exception.Apps.Count)} apps' commands.");
        foreach (var app in appNames)
        {
            var ofApp = lines.Where(line => line.App == app).ToList();
            Line();
            Line($"## {app}, {ofApp.Count} commands");
            Line();
            foreach (var line in ofApp)
            {
                var not = line.NotThrough.Count == 0 ? string.Empty
                    : " Not through " + string.Join("; ", line.NotThrough.Select(door => $"{door.Door}: {door.Reason}")) + ".";
                var through = line.Doors.Count == 0 ? "none" : string.Join(", ", line.Doors);
                Line($"- {line.Command}. Takes {line.Takes}; gives {line.Gives}; {line.Mark}. Through {through}.{not}");
            }
        }

        return text.ToString();
    }

    /// <summary>The exception that names the row in its app, or null.</summary>
    private static ApiException? ExceptionOf(ApiFile api, string app, ListedCommand row)
    {
        var line = CommandNames.Line(new CommandName(row.Label, row.Menu));
        return api.Exceptions.FirstOrDefault(exception => SameText(exception.Command, line) && exception.Apps.Any(one => Same(one, app)));
    }

    /// <summary>The rule of the code that holds for a row the inventory says moves the caret or the row (<see cref="ListedCommand.Moves"/>).</summary>
    public const string Moves = "moves";

    /// <summary>Whether a rule of the code holds for a row: "choice", "moves", or "keyKind" and a kind.</summary>
    private static bool Holds(string when, ListedCommand row) =>
        when == Choice ? row.Choice
        : when == Moves ? row.Moves
        : when.StartsWith("keyKind ", StringComparison.Ordinal) && row.KeyOnly && row.KeyKind == when["keyKind ".Length..];

    private static bool KnownWhen(string when) =>
        when == Choice || when == Moves || (when.StartsWith("keyKind ", StringComparison.Ordinal) && KeyKinds.Contains(when["keyKind ".Length..]));

    /// <summary>A list's ids each once, each with its meaning.</summary>
    private static void Kinds(string name, IReadOnlyList<ApiKind> list, List<string> problems)
    {
        foreach (var kind in list)
        {
            if (string.IsNullOrWhiteSpace(kind.Id) || string.IsNullOrWhiteSpace(kind.Meaning))
            {
                problems.Add($"{File}: an entry of {name} has no id or no meaning");
            }

            if (list.Count(other => other.Id == kind.Id) > 1)
            {
                problems.Add($"{File}: {kind.Id} is in {name} more than once");
            }
        }
    }

    private static IEnumerable<JsonObject> Entries(JsonObject file, string name) =>
        file[name] is JsonArray list ? list.OfType<JsonObject>() : throw new FormatException($"{File} has no list {name}");

    private static string Text(JsonNode? node) =>
        node is JsonValue value && value.TryGetValue<string>(out var text) ? text : string.Empty;

    private static bool Flag(JsonNode? node) =>
        node is JsonValue value && value.TryGetValue<bool>(out var flag) && flag;

    private static IReadOnlyList<string> Texts(JsonNode? node) =>
        node is JsonArray list ? [.. list.Select(Text)] : [];

    private static string Small(string name) => char.ToLowerInvariant(name[0]) + name[1..];

    private static bool SameText(string one, string other) =>
        string.Equals(CommandNames.Plain(one), CommandNames.Plain(other), StringComparison.OrdinalIgnoreCase);

    private static bool Same(string one, string other) => string.Equals(one.Trim(), other.Trim(), StringComparison.OrdinalIgnoreCase);
}
