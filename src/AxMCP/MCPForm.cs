using System.ComponentModel;
using System.Text.Json;
using System.Text.Json.Nodes;
using AxKit.Core;
using AxKit.Forms;
using AxMCP.Core;

namespace AxMCP;

/// <summary>
/// axMCP's window (SPEC.md; the shape is docs/axKit/item-apps.md's), on the item apps' shared window <see cref="ItemForm"/>,
/// which holds the panes, the moves between levels, the shared keys and every field command. This class holds what is
/// axMCP's: the servers from Claude Code's files and the user's own list (MP-1), a server started as a child process
/// and spoken to through <see cref="McpClient"/> (MP-2), its tools, resources and prompts as levels (MP-3 to MP-5), a
/// tool's arguments as the detail pane's fields, the call and its result as a notice text. Every wait on a server is
/// awaited on the window's thread through the base's <c>Do</c> (AX-7.5).
/// </summary>
public sealed class MCPForm : ItemForm
{
    /// <summary>A server as started: its process and client, what it offers, and the arguments typed for its tools and prompts (MP-D6).</summary>
    private sealed class Running
    {
        public required StdioServer Server { get; init; }

        public ServerInfo? Info { get; set; }

        public List<ServerTool> Tools { get; } = [];

        public List<ServerResource> Resources { get; } = [];

        public List<ServerPrompt> Prompts { get; } = [];

        /// <summary>The detail pane's documents by row key, kept while the window lives.</summary>
        public Dictionary<string, ItemDocument> Arguments { get; } = new(StringComparer.Ordinal);

        /// <summary>The exit code once the process ended; null while it runs.</summary>
        public int? ExitCode { get; set; }

        public bool Starting { get; set; } = true;

        public bool IsRunning => ExitCode is null && !Starting;
    }

    private sealed record SectionTag(string Name, string Key);

    /// <summary>How many of a server's newest error lines its details show (MP-10).</summary>
    private const int ErrorLinesShown = 10;

    private static readonly object StartTag = new();

    private static readonly SectionTag ToolsSection = new("Tools", "tools");
    private static readonly SectionTag ResourcesSection = new("Resources", "resources");
    private static readonly SectionTag PromptsSection = new("Prompts", "prompts");

    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(60);

    private readonly MCPSettings _settings;
    private readonly string? _folder;
    private readonly MenuStrip _menu = new();
    private readonly ToolStripMenuItem _serverMenu = new("&Server");
    private readonly ToolStripMenuItem _itemMenu = new("&Item");
    private readonly ToolStripMenuItem _fieldMenu = new("Fiel&d");
    private readonly Dictionary<string, Running> _running = new(StringComparer.OrdinalIgnoreCase);
    private List<McpServer> _servers = [];

    /// <summary>The level: a server, or null at the top; inside a server, a section or null.</summary>
    private McpServer? _server;

    private SectionTag? _section;
    private JsonObject? _lastResult;
    private bool _calling;

    /// <summary>The one step Ctrl+Z takes back: the last change to Your servers, and what it was; its undo is false when the settings refused the change, and the step is kept then.</summary>
    private (Func<bool> Undo, string Said)? _undo;

    public MCPForm(string? folder, MCPSettings settings, string? settingsError)
        : base(AxMCPApp.Name, settings, MCPSettings.DefaultPath, settingsError)
    {
        _settings = settings;
        _folder = folder is null ? null : Path.GetFullPath(folder);

        // ---- menus and keys: one command list (docs/axKit/app-kit.md AK-2), each key from the tables (MP-6) ----
        // The shared keys (ItemKeys) are ItemForm's commands, registered after these by PlaceControls; the items here
        // for them only show them. Enter on a resource reads it, before Enter opens (ItemForm's, later on the list).
        AddKey(KeyKind.Acts, new Command("Read the resource", ItemKeys.Open, ReadSelectedResource) { When = () => InNavigator() && SelectedRow()?.Tag is ServerResource, Mark = CommandMark.Open, Text = TextTaken.Free });
        // Session, Actions and Context (AX-9.1, AX-9.11, B-19): the servers read again and Exit; what acts on Your
        // servers as a whole; what acts on the server, the item or the field the focus is on.
        var session = new ToolStripMenuItem("&Session");
        session.DropDownItems.Add(Item("&Refresh", () => Refresh(announce: true), ItemKeys.Refresh, CommandMark.Act));
        session.DropDownItems.Add(new ToolStripSeparator());
        session.DropDownItems.Add(CreateExitItem());

        var actions = new ToolStripMenuItem("");
        // Act, asked first for axKit Tools (mcp.md MC-7.0): the server its form adds is kept in the settings, and no
        // Ctrl+Z of a tool takes it back, since Undo is never for axKit Tools.
        actions.DropDownItems.Add(Item("&Add server...", NewItem, ItemKeys.New, CommandMark.Act));
        // Never for axKit Tools (mcp.md MC-7.0), as axTemplate's Undo: it changes Your servers, a kept setting, which the
        // settings door refuses in every run through axKit Tools. Act: the window has no redo.
        actions.DropDownItems.Add(CommandPalette.NeverForAxKitTools(Item("&Undo", Undo, ItemKeys.Undo, CommandMark.Act), WithheldReason.Setting));
        // The bundle's selection (AX-8.16, MP-1.5a): Space selects one of Your servers, and Delete then removes the selected.
        actions.DropDownItems.Add(new ToolStripSeparator());
        actions.DropDownItems.Add(Item("Select &all of your servers", SelectAllRows, SelectionKeys.SelectAll, CommandMark.Change));
        actions.DropDownItems.Add(Item("&Deselect all", SelectNoRows, SelectionKeys.SelectNone, CommandMark.Change));

        // The server you are on alone: unavailable in Context while servers are selected (AX-8.16), which Remove acts on.
        _serverMenu.DropDownItems.Add(CommandPalette.ForOneRow(Item("&Start, or open", OpenSelected, ItemKeys.Open, CommandMark.Act)));
        CommandPalette.ForOneRow(Add(_serverMenu, new Command("S&top", AxMCPKeys.StopServer, StopSelected) { When = NotRenaming, Mark = CommandMark.Act }));
        _serverMenu.DropDownItems.Add(CommandPalette.ForOneRow(Item("&Rename", RenameSelected, ItemKeys.Rename, CommandMark.Change)));
        _serverMenu.DropDownItems.Add(Item("Re&move", () => WithRow(DeleteRow), ItemKeys.Delete, CommandMark.Act));
        _serverMenu.DropDownItems.Add(new ToolStripSeparator());
        _serverMenu.DropDownItems.Add(Item("Se&lect or deselect", SelectRow, SelectionKeys.Select, CommandMark.Change));
        _serverMenu.DropDownItems.Add(Item("Select to &here", SelectToHere, SelectionKeys.SelectTo, CommandMark.Change));

        Add(_itemMenu, new Command("&Call, or fetch the prompt", BundleKeys.MainAction, CallSelected) { When = NotRenaming, Mark = CommandMark.Act, Payload = CallPayload });
        _itemMenu.DropDownItems.Add(Item("&Open its arguments", OpenSelected, ItemKeys.Open, CommandMark.Open));
        _itemMenu.DropDownItems.Add(Item("&Read in full", ReadAll, ItemKeys.ReadAll, CommandMark.Read));
        Add(_itemMenu, new Command("The last result as &JSON", AxMCPKeys.LastResult, OpenLastResult) { When = NotRenaming, Mark = CommandMark.Open });

        // Act, asked first for axKit Tools with the argument it sets (mcp.md MC-7.3a): the user's own Call sends what an
        // argument holds, and no Ctrl+Z takes an argument back.
        _fieldMenu.DropDownItems.Add(CommandPalette.TakingText(CommandPalette.Carrying(Item("&Change...", ChangeField, ItemKeys.Open, CommandMark.Act), ArgumentPayload), TextTaken.Free));
        _fieldMenu.DropDownItems.Add(Item("&Read in full", ReadAll, ItemKeys.ReadAll, CommandMark.Read));

        var options = new ToolStripMenuItem("&Options");
        options.DropDownItems.Add(CreateTextMenu());
        options.DropDownItems.Add(CreateGeneralMenu());
        options.DropDownItems.Add(CreateDeveloperMenu());

        var help = CreateHelpMenu(HelpText.UserGuide, "MCP &resources",
        [
            ("The &Model Context Protocol", "https://modelcontextprotocol.io/"),
            ("MCP servers in &Claude Code", "https://code.claude.com/docs/en/mcp"),
        ]);

        PlaceMenuBar(_menu, session, actions, new ToolStripMenuItem(), CreateContextMenu(_serverMenu, _itemMenu, _fieldMenu), options, help);
        PlaceControls(_menu);
        _servers = ReadServers();
        Fill(select: null);
    }

    // ---- what the window base asks for ----

    protected override string Shortcuts => HelpText.Shortcuts;

    protected override IEnumerable<string> DiagnosticsLines => [$"Servers: {_servers.Count}, running: {_running.Values.Count(running => running.IsRunning)}, level: {(_server is null ? "top" : _section?.Name ?? _server.Name)}"];

    /// <summary>The folder axMCP was started on, for Recently closed (AX-9.4); the app alone when none.</summary>
    protected override string? PathInHand => _folder ?? string.Empty;

    /// <summary>The folder is the start's alone: in a window a run through axKit Tools started, the user's own hands did not name it, and Recently closed does not.</summary>
    protected override bool PathInHandNotNamedByUser => _folder is not null && ToolDoor.StartedForTool;

    protected override IReadOnlyList<string> RestartArguments() => _folder is null ? [Dispatch.AxMCP] : [Dispatch.AxMCP, _folder];

    /// <summary>MP-2.3: closing the window stops every server.</summary>
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        foreach (var running in _running.Values)
        {
            running.Server.Dispose();
        }

        base.OnFormClosing(e);
    }

    /// <summary>Enter on the Description reads it whole; it is never changed.</summary>
    protected override bool ChangeSpecial(ItemRow row, int index, ItemField field)
    {
        if (field.Title != ArgumentFields.DescriptionField)
        {
            return false;
        }

        var text = FieldTypes.TextOf(field.Value);
        Announce(text.Length == 0 ? "No description" : text, true);
        return true;
    }

    // ---- the levels (MP-1 to MP-5) ----

    protected override (IReadOnlyList<ItemRow> Rows, string Name, Opened? Title, string Place) ReadLevel()
    {
        if (_server is null)
        {
            return ServersLevel();
        }

        var running = RunningOf(_server);
        if (_section is null)
        {
            var rows = new List<ItemRow>();
            if (running is null || running.ExitCode is not null)
            {
                // Only a stdio server is gone into: EntryRefused keeps every other kind on the servers (MP-1.4).
                var label = running is null ? "Not running: Enter starts it"
                    : $"Stopped (exit code {running.ExitCode}): Enter starts it again";
                rows.Add(new ItemRow(true, "start", label, label, StartTag));
            }
            else if (running.Starting)
            {
                rows.Add(new ItemRow(false, "starting", "Starting", $"Starting {_server.Name}"));
            }
            else
            {
                foreach (var (section, count, has) in new[]
                {
                    (ToolsSection, running.Tools.Count, running.Info!.HasTools),
                    (ResourcesSection, running.Resources.Count, running.Info.HasResources),
                    (PromptsSection, running.Prompts.Count, running.Info.HasPrompts),
                })
                {
                    if (has)
                    {
                        rows.Add(new ItemRow(true, section.Key, section.Name, $"{section.Name}, {count}", section));
                    }
                }

                if (rows.Count == 0)
                {
                    rows.Add(new ItemRow(false, "none", "Nothing offered", $"{_server.Name} offers no tools, resources or prompts"));
                }
            }

            return (rows, $"{_server.Name}, {StateOf(_server)}", new Opened(_server.Name, _folder), StateOf(_server));
        }

        IReadOnlyList<ItemRow> items = _section.Key switch
        {
            "tools" => (running?.Tools ?? []).Select(tool => new ItemRow(false, "tool:" + tool.Name, tool.Title, $"{tool.Title}, tool, {FirstSentence(tool.Description)}", tool)).ToList(),
            "resources" => (running?.Resources ?? []).Select(resource => new ItemRow(false, "resource:" + resource.Uri, resource.Name, $"{resource.Name}, {(resource.IsTemplate ? "resource template" : "resource")}, {resource.Uri}", resource)).ToList(),
            _ => (running?.Prompts ?? []).Select(prompt => new ItemRow(false, "prompt:" + prompt.Name, prompt.Title, $"{prompt.Title}, prompt, {FirstSentence(prompt.Description)}", prompt)).ToList(),
        };
        var noun = _section.Key switch { "tools" => "tool", "resources" => "resource", _ => "prompt" };
        return (items, $"{_section.Name}, {Count(items.Count, noun)}", new Opened($"{_section.Name} of {_server.Name}", _folder), StateOf(_server));
    }

    /// <summary>The top level in sections (MP-1.1): Claude Code's servers, then Your servers; a header row over each that has any.</summary>
    private (IReadOnlyList<ItemRow> Rows, string Name, Opened? Title, string Place) ServersLevel()
    {
        var rows = new List<ItemRow>();
        void Section(string name, IEnumerable<McpServer> servers)
        {
            var list = servers.ToList();
            if (list.Count == 0)
            {
                return;
            }

            rows.Add(new ItemRow(false, "section:" + name, name, $"{name}, section, {Count(list.Count, "server")}", null, IsSection: true));
            rows.AddRange(list.Select(server => new ItemRow(true, server.Key, server.Name, $"{server.Name}, {server.KindText}, {StateOf(server)}", server)));
        }

        Section("Claude Code", _servers.Where(server => !server.Own));
        Section(ServerSources.Own, _servers.Where(server => server.Own));
        if (rows.Count == 0)
        {
            rows.Add(new ItemRow(false, "none", "No servers", $"No servers: {BundleKeys.Text(ItemKeys.New)} adds one of your own; claude mcp add in a terminal adds one to Claude Code"));
        }

        return (rows, $"Servers, {Count(_servers.Count, "server")}", new Opened("Servers", _folder), _folder ?? string.Empty);
    }

    /// <summary>MP-1.4: a server that is not stdio is never started, and Right or Enter on it says why and stays on the servers.</summary>
    protected override string? EntryRefused(ItemRow row) => row.Tag is McpServer { Kind: not ServerKind.Stdio } server ? NotStarted(server) : null;

    private static string NotStarted(McpServer server) => $"{server.KindText} servers need a network connection of axKit's own, which this version does not make";

    protected override void EnterList(ItemRow row)
    {
        switch (row.Tag)
        {
            case McpServer server:
                _server = server;
                _section = null;
                EnsureStarted(server);
                break;
            case SectionTag section:
                _section = section;
                break;
            case var tag when ReferenceEquals(tag, StartTag):
                if (_server is not null)
                {
                    EnsureStarted(_server);
                }

                break;
        }
    }

    protected override string? LeaveList()
    {
        if (_section is { } section)
        {
            _section = null;
            return section.Key;
        }

        if (_server is { } server)
        {
            _server = null;
            return server.Key;
        }

        return null;
    }

    protected override ItemDetail DetailOf(ItemRow? row)
    {
        switch (row?.Tag)
        {
            case null when row is null:
                return new ItemDetail("Details, nothing selected", null, null, [new ItemDetailLine(Rows.Count == 0 ? $"No servers: {BundleKeys.Text(ItemKeys.New)} adds one" : "Nothing selected")]);
            case McpServer server:
                var lines = new List<ItemDetailLine>
                {
                    new("Source: " + server.Source),
                    new(server.Kind == ServerKind.Stdio ? "Command: " + server.CommandLine : "Address: " + (server.Url ?? "none")),
                    new("Folder: " + (server.Folder ?? _folder ?? "your profile folder")),
                    new(server.Env.Count == 0 ? "Environment: nothing of its own" : $"Environment: {Count(server.Env.Count, "variable")}, {string.Join(", ", server.Env.Keys.Order(StringComparer.OrdinalIgnoreCase))}"),
                    new("State: " + StateOf(server)),
                };
                if (RunningOf(server) is { Info: { } info })
                {
                    lines.Add(new ItemDetailLine($"Server: {info.Name} {info.Version}".TrimEnd()));
                }

                // MP-10: what the server wrote to its standard error since its last start, here and nowhere else
                // (the log holds each line's length alone): the count, then the newest lines.
                if (RunningOf(server) is { } started)
                {
                    var errors = started.Server.ErrorLines.Last(ErrorLinesShown);
                    lines.Add(new ItemDetailLine(ServerErrorLines.Summary(started.Server.ErrorLines.Count, errors.Count)));
                    lines.AddRange(errors.Select(line => new ItemDetailLine(DisplayText.Visible(line))));
                }

                return new ItemDetail("Details of " + server.Name, row.Key, null, lines);
            case SectionTag section:
                return new ItemDetail("Details of " + section.Name, row.Key, null, [new ItemDetailLine(row.Label), new ItemDetailLine(section.Key switch
                {
                    "tools" => $"What the server can do: Tab on a tool for its arguments, {BundleKeys.Text(BundleKeys.MainAction)} calls it",
                    "resources" => "What the server can show: Enter on a resource reads it",
                    _ => $"Texts the server composes: Tab on a prompt for its arguments, {BundleKeys.Text(BundleKeys.MainAction)} fetches it",
                })]);
            case ServerTool tool:
                return new ItemDetail("Arguments of " + tool.Title, row.Key, ArgumentsFor(row.Key, () => ArgumentFields.ForTool(tool)), [], tool);
            case ServerPrompt prompt:
                return new ItemDetail("Arguments of " + prompt.Title, row.Key, ArgumentsFor(row.Key, () => ArgumentFields.ForPrompt(prompt)), [], prompt);
            case ServerResource resource:
                var about = new List<ItemDetailLine>
                {
                    new("Name: " + resource.Name),
                    new((resource.IsTemplate ? "Address template: " : "Address: ") + resource.Uri),
                    new("Type: " + (resource.MimeType ?? "not given")),
                    new("Description: " + (resource.Description.Length == 0 ? "none" : resource.Description)),
                };
                if (resource.Size is { } size)
                {
                    about.Add(new ItemDetailLine("Size: " + FileSize.Text(size)));
                }

                about.Add(new ItemDetailLine(resource.IsTemplate ? "Enter asks for the address, then reads it" : "Enter reads it"));
                return new ItemDetail("Details of " + resource.Name, row.Key, null, about);
            default:
                return new ItemDetail("Details", row?.Key, null, [new ItemDetailLine(row?.Label ?? "Nothing selected")]);
        }
    }

    /// <summary>
    /// What Context, Change... would do, as the question for a run through axKit Tools says it (mcp.md MC-7.3a): the
    /// argument it sets and of which tool or prompt, nothing sent now; the text it is set to is the run's own, which the
    /// question gives whole. The argument's key is what the user's Yes compares, so that a Yes on another argument runs nothing.
    /// </summary>
    private AxKit.Core.Mcp.RunPayload ArgumentPayload()
    {
        if (!DetailPane.Focused || SelectedField() is not { } index || ShownDetail.Document is not { } document || ShownDetail.Key is not { } key)
        {
            return AxKit.Core.Mcp.RunPayload.Of("nothing: no argument is selected");
        }

        var title = document.Fields[index].Title;
        return title == ArgumentFields.DescriptionField
            ? AxKit.Core.Mcp.RunPayload.Of("nothing: it reads the description")
            : new AxKit.Core.Mcp.RunPayload($"nothing to the server now; it sets the argument {DisplayText.Visible(title)} of {DisplayText.Visible(SelectedRow()?.Name ?? key)}, which your next Call sends", $"{key}\n{title}");
    }

    /// <summary>A change to a tool's or a prompt's arguments: kept with the server (MP-D6), the pane filled again, the change said.</summary>
    protected override void SaveFields(ItemDetail detail, ItemDocument changed, string said, int selectField)
    {
        if (detail.Key is null || _server is null || RunningOf(_server) is not { } running)
        {
            Refuse("Nothing to change here");
            return;
        }

        running.Arguments[detail.Key] = changed;
        FillDetail();
        SelectField(selectField);
        Announce(said, true);
    }

    protected override void RenameItem(ItemRow row, string title) => Announce("Names here are the server's", true);

    protected override string? RenameRefused(ItemRow row) => row.Tag switch
    {
        McpServer { Own: true } => null,
        McpServer => "A server of Claude Code's is renamed with claude mcp remove and claude mcp add",
        _ => "Names here are the server's",
    };

    protected override string? RefusedName(ItemRow row, string name) => RefusedOwnName(name);

    /// <summary>
    /// Your servers into the settings file, a list made beside the window's own and set whole in the window's settings
    /// and the file's alike (a list both windows changed is this window's whole): after each change and each undo.
    /// Nothing of the window's own list is changed before: a refused change leaves the window as it was; false then.
    /// </summary>
    private bool KeepServers(List<OwnServer> servers) => SettingsChanged<MCPSettings>(settings => settings.Servers = [.. servers]);

    /// <summary>The window's list with one server in another's place (a rename and its undo): a new object, so that no server the window holds is changed before the settings are.</summary>
    private List<OwnServer> ServersWith(OwnServer old, OwnServer now) => [.. _settings.Servers.Select(own => ReferenceEquals(own, old) ? now : own)];

    protected override void RenameTo(ItemRow row, string name)
    {
        if (row.Tag is not McpServer { Own: true } server || OwnOf(server) is not { } own)
        {
            return;
        }

        var before = own.Name;
        var renamed = new OwnServer { Name = name.Trim(), CommandLine = own.CommandLine, Folder = own.Folder };
        if (!KeepServers(ServersWith(own, renamed)))
        {
            return;
        }

        ReadAndFill(ServerSources.Own + ": " + renamed.Name);
        Announce($"Renamed to {renamed.Name}", true);
        _undo = (() =>
        {
            if (!KeepServers(ServersWith(renamed, own)))
            {
                return false;
            }

            ReadAndFill(ServerSources.Own + ": " + before);
            return true;
        }, $"renamed {before} to {name.Trim()}");
    }

    // ---- the selection (bundle AX-8.16; SPEC.md MP-1.5a, FW-3.1) ----

    /// <summary>Space selects servers of your own at the top level: Delete then removes all the selected after one question.</summary>
    protected override bool HasSelection => true;

    /// <summary>One of Your servers can be selected, since those are what Delete removes; a server of Claude Code's, a heading and what a server offers cannot.</summary>
    protected override bool CanSelectRow(ItemRow row) => row.Tag is McpServer { Own: true };

    /// <summary>Why a server of Claude Code's is not selected, which the item window says (Space refused; a Shift key's move after the row); none on a heading or what a server offers, where the item window says its own "Nothing to select here".</summary>
    protected override string? NothingToSelect(ItemRow? row) => row?.Tag is McpServer { Own: false } ? ClaudeCodeServerNotSelected : null;

    /// <summary>The words of <see cref="NothingToSelect"/> on a server of Claude Code's (MP-1.5a).</summary>
    internal const string ClaudeCodeServerNotSelected = "A server of Claude Code's is not selected: Delete removes your own servers alone";

    protected override string RowNoun => "server";

    /// <summary>The level by the server gone into and its section: the status bar's second part is the project's folder at every level.</summary>
    protected override string LevelIdentity() => $"{_server?.Key}\n{_section}";

    /// <summary>
    /// Delete with several of Your servers selected (MP-1.5a): one question that names them, then each stopped when
    /// it runs and taken off the list; one sentence, "Removed 3 servers", and one Ctrl+Z puts all of them back
    /// where they stood. Nothing is uninstalled.
    /// </summary>
    private void RemoveServers(IReadOnlyList<McpServer> servers)
    {
        var names = string.Join(", ", servers.Select(server => server.Name));
        // Held by time all the same (Notice.ByUser, AX-6.4): its default takes the servers out of the settings.
        ShowNotice(Notice.Ask($"Remove {servers.Count} servers?", $"The servers leave axMCP's list; nothing is uninstalled.\n{names}", "&Remove", () =>
        {
            // Each with the place it stood at, the first of the list first, so that the way back restores the order.
            var removed = servers.Select(server => (Server: server, Own: OwnOf(server))).Where(pair => pair.Own is not null)
                .Select(pair => (pair.Server, Own: pair.Own!, At: _settings.Servers.IndexOf(pair.Own!))).OrderBy(pair => pair.At).ToList();
            if (!KeepServers([.. _settings.Servers.Where(own => !removed.Any(pair => ReferenceEquals(pair.Own, own)))]))
            {
                return;
            }

            foreach (var (server, _, _) in removed)
            {
                LetGo(server);
            }

            Selection.Clear();
            ReadAndFill(null);
            Announce($"Removed {Count(removed.Count, "server")}", true);
            _undo = (() =>
            {
                List<OwnServer> back = [.. _settings.Servers];
                foreach (var (_, own, at) in removed)
                {
                    back.Insert(Math.Clamp(at, 0, back.Count), own);
                }

                if (!KeepServers(back))
                {
                    return false;
                }

                ReadAndFill(removed.Count > 0 ? removed[0].Server.Key : null);
                return true;
            }, $"removed {Count(removed.Count, "server")}");
        }).ByUser());
    }

    /// <summary>
    /// Delete (MP-1.3, MP-1.5a): what it acts on is the item window's answer (<see cref="ItemForm.RowsInHand"/>,
    /// bundle AX-8.16): the selected servers whenever any is selected, one alone too and wherever the row you are
    /// on is; the row you are on when none is.
    /// </summary>
    protected override void DeleteRow(ItemRow row)
    {
        var rows = RowsInHand();
        if (rows.Count > 1)
        {
            RemoveServers([.. rows.Select(one => one.Tag).OfType<McpServer>().Where(server => server.Own)]);
            return;
        }

        switch (rows.Count == 0 ? null : rows[0].Tag)
        {
            case McpServer { Own: true } server when OwnOf(server) is { } own:
                // Held by time all the same (Notice.ByUser, AX-6.4): its default takes the server out of the settings.
                ShowNotice(Notice.Ask($"Remove {server.Name}?", "The server leaves axMCP's list; nothing is uninstalled.", "&Remove", () =>
                {
                    var at = _settings.Servers.IndexOf(own);
                    if (!KeepServers([.. _settings.Servers.Where(one => !ReferenceEquals(one, own))]))
                    {
                        return;
                    }

                    LetGo(server);
                    ReadAndFill(null);
                    Announce($"Removed {server.Name}", true);
                    _undo = (() =>
                    {
                        List<OwnServer> back = [.. _settings.Servers];
                        back.Insert(Math.Clamp(at, 0, back.Count), own);
                        if (!KeepServers(back))
                        {
                            return false;
                        }

                        ReadAndFill(server.Key);
                        return true;
                    }, $"removed {server.Name}");
                }).ByUser());
                break;
            case McpServer:
                Announce("Only Your servers are removed here; a server of Claude Code's goes with claude mcp remove", true);
                break;
            default:
                Refuse("Nothing to remove here");
                break;
        }
    }

    /// <summary>
    /// MP-1.3: a server of the user's own, asked in one form (bundle AX-8.10): the name, the command line, the folder,
    /// then Add and Cancel; what is missing or refused is said with the focus in its field.
    /// </summary>
    protected override void NewItem()
    {
        if (_server is not null)
        {
            Announce("Servers are added at the top level", true);
            return;
        }

        var form = new FormControls();
        var name = form.AddText("Type the name of the server");
        var command = form.AddText("Type the command line that starts it");
        var folder = form.AddText("Type the folder to start it in, or leave it empty", _folder ?? string.Empty);
        ShowForm("Add server",
            $"A server of your own: a name for the list, the command line that starts it, as a terminal would run it, and the folder to start it in; an empty folder means the folder axMCP was started on, or your profile folder. A token belongs in an environment variable, never on the command line, which axMCP keeps as typed in its settings file. Tab moves between the fields; Enter or {BundleKeys.Text(BundleKeys.MainAction)} adds the server.",
            form, "&Add",
            () =>
            {
                var own = new OwnServer { Name = name.Text.Trim(), CommandLine = command.Text.Trim(), Folder = folder.Text.Trim().Length == 0 ? null : folder.Text.Trim() };
                if (!KeepServers([.. _settings.Servers, own]))
                {
                    return;
                }

                ReadAndFill(ServerSources.Own + ": " + own.Name);
                Announce($"Added {own.Name}", true);
                _undo = (() =>
                {
                    if (!KeepServers([.. _settings.Servers.Where(one => !ReferenceEquals(one, own))]))
                    {
                        return false;
                    }

                    ReadAndFill(null);
                    return true;
                }, $"added {own.Name}");
            },
            () => RefusedOwnName(name.Text) is { } refused ? (name, refused)
                : CommandLines.Split(command.Text).Count == 0 ? (command, "Type the program and its arguments")
                : folder.Text.Trim().Length > 0 && !Directory.Exists(folder.Text.Trim()) ? (folder, "There is no folder " + folder.Text.Trim())
                : null, byUser: true);
    }

    protected override void NewList() => Announce($"Servers are added with {BundleKeys.Text(ItemKeys.New)} at the top level", true);

    protected override void Undo()
    {
        if (_undo is not { } step)
        {
            Refuse("Nothing to undo");
            return;
        }

        // The step is kept when the settings refused its change (they said why): it is still there for the next Undo.
        if (!step.Undo())
        {
            return;
        }

        _undo = null;
        Announce("Undone: " + step.Said, true);
    }

    /// <summary>F5 (MP-6): the files read again; a running server's lists too.</summary>
    protected override void BeforeRefresh()
    {
        _servers = ReadServers();
        if (_server is { } server && RunningOf(server) is { IsRunning: true } running)
        {
            Do(() => ListAsync(server, running, announce: false));
        }
    }

    // ---- starting and stopping (MP-2) ----

    private void EnsureStarted(McpServer server)
    {
        if (RunningOf(server) is { ExitCode: null })
        {
            return;
        }

        // SPEC.md MP-2.1a: the agreement is for the whole of what would run, so the program and the folder
        // are found first; a definition that differs from the one agreed to is asked about again.
        // MP-2.1b: a command that is a path and not a full one is taken from the folder the server starts in.
        var folder = StdioServer.FolderOf(server.Folder ?? _folder);
        string program;
        try
        {
            program = StdioServer.Resolve(server.Command, Environment.GetEnvironmentVariable("PATH"), folder);
        }
        catch (FileNotFoundException ex)
        {
            ShowError($"Could not start {server.Name}", ex.Message);
            return;
        }

        var target = ServerConsent.For(server, program, folder);
        if (HasConsent(target, $"Before axMCP starts {server.Name}", "&Connect", () => StartServer(server), () => Refuse($"Not connected to {server.Name}")))
        {
            StartServer(server);
        }
    }

    private void StartServer(McpServer server)
    {
        // Started again: the last run is let go for good first, with what it had started (MP-2.3).
        LetGo(server);
        // The end comes on a thread of the pool, or on this one within the start itself (a server that ended at once):
        // posted either way, so that it is handled once this start is done. One told by a start that failed is dropped.
        Running? started = null;
        Running running;
        try
        {
            running = new Running
            {
                Server = StdioServer.Start(server, server.Folder ?? _folder, Log.Info, (code, stopping) =>
                {
                    if (!IsDisposed && IsHandleCreated)
                    {
                        BeginInvoke(() =>
                        {
                            if (started is not null)
                            {
                                OnExited(server, started, code, stopping);
                            }
                        });
                    }
                }),
            };
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or IOException or UnauthorizedAccessException)
        {
            ShowError($"Could not start {server.Name}", ex.Message);
            return;
        }

        started = running;
        _running[server.Key] = running;
        FillLevel();
        Do(() => ListAsync(server, running, announce: true));
    }

    /// <summary>The handshake and the three lists (MP-2.1), then the level filled and, at a start, said.</summary>
    private async Task ListAsync(McpServer server, Running running, bool announce)
    {
        using var limit = new CancellationTokenSource(Wait);
        try
        {
            var client = running.Server.Client;
            running.Info ??= await client.InitializeAsync(BundleInfo.Version, limit.Token);
            var tools = running.Info.HasTools ? await client.ListToolsAsync(limit.Token) : [];
            var resources = running.Info.HasResources ? await client.ListResourcesAsync(limit.Token) : [];
            var prompts = running.Info.HasPrompts ? await client.ListPromptsAsync(limit.Token) : [];
            running.Tools.Clear();
            running.Tools.AddRange(tools);
            running.Resources.Clear();
            running.Resources.AddRange(resources);
            running.Prompts.Clear();
            running.Prompts.AddRange(prompts);
        }
        catch (Exception ex) when (ex is McpError or OperationCanceledException)
        {
            running.Server.Stop();
            running.ExitCode ??= -1;
            running.Starting = false;
            FillLevel();
            ShowError($"Could not start {server.Name}", ex is OperationCanceledException ? $"No answer from {server.Name} in 60 s" : ex.Message);
            return;
        }

        running.Starting = false;
        FillLevel();
        if (announce)
        {
            Announce($"{server.Name}, running, Tools {running.Tools.Count}, Resources {running.Resources.Count}, Prompts {running.Prompts.Count}", true);
        }
    }

    private void OnExited(McpServer server, Running running, int code, bool stopping)
    {
        running.ExitCode = code;
        running.Starting = false;
        FillLevel();
        if (!stopping)
        {
            Announce($"{server.Name} stopped (exit code {code})", true);
        }
    }

    /// <summary>Ctrl+Shift+S: the server of the level, or the one selected at the top (MP-2.3).</summary>
    private void StopSelected()
    {
        var server = _server ?? SelectedRow()?.Tag as McpServer;
        if (server is null)
        {
            Refuse("Select a server first");
            return;
        }

        if (!StopIfRunning(server))
        {
            Announce($"{server.Name} is not running", true);
            return;
        }

        FillLevel();
        Announce($"Stopped {server.Name}", true);
    }

    /// <summary>
    /// A server's run let go for good (MP-2.3): stopped when it runs, and whatever it started ended with its job, when
    /// the server is removed or started again. Ctrl+Shift+S alone stops and keeps the row, and what a server that
    /// ended by itself started stays until then.
    /// </summary>
    private void LetGo(McpServer server)
    {
        if (_running.Remove(server.Key, out var running))
        {
            running.Server.Dispose();
        }
    }

    private bool StopIfRunning(McpServer server)
    {
        if (RunningOf(server) is not { ExitCode: null } running)
        {
            return false;
        }

        running.Server.Stop();
        running.ExitCode ??= 0;
        running.Starting = false;
        return true;
    }

    // ---- calls (MP-3 to MP-5) ----

    /// <summary>Ctrl+Enter: the tool or prompt selected, with the arguments in the pane.</summary>
    private void CallSelected()
    {
        if (_server is null)
        {
            Refuse("Select a tool first: Right into a server, then into Tools");
            return;
        }

        if (RunningOf(_server) is not { IsRunning: true } running)
        {
            Announce($"{_server.Name} is not running: Enter starts it", true);
            return;
        }

        var row = SelectedRow();
        switch (row?.Tag)
        {
            case ServerTool tool:
                CallTool(running, row.Key, tool);
                break;
            case ServerPrompt prompt:
                GetPrompt(running, row.Key, prompt);
                break;
            default:
                Refuse("Select a tool or a prompt first");
                break;
        }
    }

    /// <summary>
    /// What Call sends, for the question a run through axKit Tools asks (docs/axKit/mcp.md MC-7.3a): the selected tool or prompt
    /// with every argument as the JSON that goes, from the same document <see cref="CallTool"/> reads; the reason in
    /// words when the arguments are not JSON or a required one is missing (nothing is sent then).
    /// </summary>
    private AxKit.Core.Mcp.RunPayload CallPayload()
    {
        var row = SelectedRow();
        try
        {
            return row?.Tag switch
            {
                ServerTool tool => AxKit.Core.Mcp.McpRun.SentCall("tool", tool.Name, ArgumentFields.ToArguments(ArgumentsFor(row.Key, () => ArgumentFields.ForTool(tool))).ToJsonString()),
                ServerPrompt prompt => AxKit.Core.Mcp.McpRun.SentCall("prompt", prompt.Name, ArgumentFields.ToPromptArguments(ArgumentsFor(row.Key, () => ArgumentFields.ForPrompt(prompt))).ToJsonString()),
                _ => AxKit.Core.Mcp.RunPayload.Of("nothing: no tool or prompt is selected"),
            };
        }
        catch (JsonException ex)
        {
            return AxKit.Core.Mcp.RunPayload.Of("nothing: the arguments are not JSON, " + ex.Message);
        }
    }

    private void CallTool(Running running, string key, ServerTool tool)
    {
        var document = ArgumentsFor(key, () => ArgumentFields.ForTool(tool));
        if (ArgumentFields.MissingRequired(document) is { } missing)
        {
            Announce($"{missing} is required", true);
            return;
        }

        JsonObject arguments;
        try
        {
            arguments = ArgumentFields.ToArguments(document);
        }
        catch (JsonException ex)
        {
            Announce("Not JSON: " + ex.Message, true);
            return;
        }

        Request($"Calling {tool.Title}", limit => running.Server.Client.CallToolAsync(tool.Name, arguments, limit), tool.Title, result =>
        {
            _lastResult = result;
            ShowNotice(Notice.Plain("Result of " + tool.Title, ResultText.OfCall(result)));
        });
    }

    private void GetPrompt(Running running, string key, ServerPrompt prompt)
    {
        var document = ArgumentsFor(key, () => ArgumentFields.ForPrompt(prompt));
        if (ArgumentFields.MissingRequired(document) is { } missing)
        {
            Announce($"{missing} is required", true);
            return;
        }

        Request($"Fetching {prompt.Title}", limit => running.Server.Client.GetPromptAsync(prompt.Name, ArgumentFields.ToPromptArguments(document), limit), prompt.Title, result =>
        {
            _lastResult = result;
            ShowNotice(Notice.Plain(prompt.Title, ResultText.OfPrompt(result)));
        });
    }

    /// <summary>Enter on a resource (MP-4.2): read, or the address asked for a template first.</summary>
    private void ReadSelectedResource()
    {
        if (SelectedRow()?.Tag is not ServerResource resource || _server is null || RunningOf(_server) is not { IsRunning: true } running)
        {
            Announce(_server is null || RunningOf(_server) is { IsRunning: true } ? "Select a resource first" : $"{_server.Name} is not running: Enter starts it", true);
            return;
        }

        if (resource.IsTemplate)
        {
            AskText("Read a resource", "The address, with the template's variables filled in.", "Address:", "Address", resource.Uri, "&Read", uri => ReadResource(running, resource.Name, uri.Trim()), byUser: true);
            return;
        }

        ReadResource(running, resource.Name, resource.Uri);
    }

    private void ReadResource(Running running, string name, string uri)
    {
        Request($"Reading {name}", limit => running.Server.Client.ReadResourceAsync(uri, limit), name, result =>
        {
            _lastResult = result;
            ShowNotice(Notice.Plain(name, ResultText.OfResource(result)));
        });
    }

    /// <summary>
    /// One request to the server on the window's thread (AX-7.5): <paramref name="starting"/> said, the answer
    /// shown, an error said as a notice, the wait given up after 60 s (MP-2.4). One at a time, and that is decided
    /// here for every kind of request: decided by each kind, Enter on a resource during a tool's call would start a
    /// second request, whose time limit would take the first one's away, the first then waiting without an end and
    /// whichever ended first letting a third begin. Each request has a time limit of its own, let go when it ends.
    /// </summary>
    private void Request(string starting, Func<CancellationToken, Task<JsonObject>> request, string what, Action<JsonObject> shown)
    {
        if (_calling)
        {
            Announce("A call is running; it is given 60 seconds", true);
            return;
        }

        _calling = true;
        var server = _server?.Name ?? "the server";
        Announce(starting, true);
        Do(async () =>
        {
            using var limit = new CancellationTokenSource(Wait);
            try
            {
                shown(await request(limit.Token));
            }
            catch (McpError ex)
            {
                ShowError($"{what} failed", ex.Message);
            }
            catch (OperationCanceledException)
            {
                Announce($"No answer from {server} in 60 s", true);
            }
            finally
            {
                _calling = false;
            }
        });
    }

    /// <summary>Ctrl+J (MP-3.6): the last answer, whole, as a file axJSON opens.</summary>
    private void OpenLastResult()
    {
        if (_lastResult is null)
        {
            Refuse("No result yet");
            return;
        }

        var path = Path.Combine(Path.GetDirectoryName(AppPaths.LogsFolder)!, "axMCP", "last-result.json");
        try
        {
            // axKit's own file at a place it chose in its local folder (ToolDoor.WriteOwnFile).
            ToolDoor.WriteOwnFile(path);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!); // Data written, tools-last-result: the last result, opened in an editor.
            File.WriteAllText(path, _lastResult.ToJsonString(new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }).ReplaceLineEndings("\r\n") + "\r\n"); // Data written, tools-last-result: the last result, opened in an editor.
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Failed("Last result", "The result could not be written: " + ex.Message);
            return;
        }

        WindowMenu.Start(Dispatch.AxJSON, path);
    }

    // ---- helpers ----

    private Running? RunningOf(McpServer server) => _running.TryGetValue(server.Key, out var running) ? running : null;

    private OwnServer? OwnOf(McpServer server) => _settings.Servers.FirstOrDefault(own => string.Equals(own.Name, server.Name, StringComparison.OrdinalIgnoreCase));

    private List<McpServer> ReadServers() => [.. ServerSources.Read(_folder), .. _settings.OwnServers()];

    private void ReadAndFill(string? select)
    {
        _servers = ReadServers();
        Fill(select);
    }

    /// <summary>The level filled again with the selection kept, or the first row when the rows changed under it (a start that just finished).</summary>
    private void FillLevel()
    {
        var key = SelectedKey();
        Fill(key is "start" or "starting" ? null : key);
    }

    private ItemDocument ArgumentsFor(string key, Func<ItemDocument> make)
    {
        if (_server is null || RunningOf(_server) is not { } running)
        {
            return make();
        }

        if (!running.Arguments.TryGetValue(key, out var document))
        {
            document = make();
            running.Arguments[key] = document;
        }

        return document;
    }

    private string? RefusedOwnName(string typed)
    {
        var name = typed.Trim();
        if (name.Length == 0)
        {
            return "Type a name";
        }

        return _settings.Servers.Any(own => string.Equals(own.Name, name, StringComparison.OrdinalIgnoreCase)) ? $"There is a server named {name} already" : null;
    }

    private string StateOf(McpServer server) => RunningOf(server) switch
    {
        null => server.Kind == ServerKind.Stdio ? "stopped" : "not started by this version",
        { Starting: true, ExitCode: null } => "starting",
        { ExitCode: { } code } => $"stopped (exit code {code})",
        _ => "running",
    };

    /// <summary>The first sentence of a description, for a row (MP-3.1); the whole text when it has none.</summary>
    private static string FirstSentence(string description)
    {
        var text = description.ReplaceLineEndings(" ").Trim();
        if (text.Length == 0)
        {
            return "no description";
        }

        var end = text.IndexOf(". ", StringComparison.Ordinal);
        return end > 0 ? text[..(end + 1)] : text.Length > 160 ? text[..160].TrimEnd() + "…" : text;
    }
}
