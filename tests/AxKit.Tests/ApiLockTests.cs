using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// The lock under the API, read off the sources (docs/axKit/app-kit.md AK-2.7; docs/axKit/plan.md, phase 2, lock 1: "The
/// lock stays in the window, under the API, never in a wrapper"). Every door that runs a command in a window reaches it
/// through the window's one click (<c>AxKitForm.ClickFor</c>) or, for the user's own key and menu, through the window's
/// one run of a command (<c>AxKitForm.Run(Command)</c>); an outside caller reaches the click only past
/// <c>CommandGate.Window</c> and <c>CommandGate.Decide</c>, with the app's door read for it. What a later door (the
/// command line of phase 3) must not find is a second way in: each list below is closed, so a new caller of the click,
/// of the window's lines, of a tool's run, of the window's run of a key (<c>RunWindowKey</c>, <c>RunCommandKey</c>), of
/// the palette's run or of a command's own run fails here until it is judged; a guarded name is matched as a whole
/// word, so that one handed on as a method group is a caller too, and the planted callers are proved on a copy in memory.
///
/// Held elsewhere, not again here: that <c>ClickFor</c> is the one <c>PerformClick</c> of a menu item, that it asks first
/// whether a tool's run is under way, that a tool's run carries its runner and the palette refuses inside one
/// (<c>ToolsWithheldTests</c>); the gate's table and the order of its refusals (<c>CommandGateTests</c>); that every
/// call of axKit Tools is logged by the window before its answer (<c>McpTests.Every_call_is_logged_by_the_window_that_answers_it</c>);
/// that the app's door is closed by default (<c>McpTests</c>, a settings file that does not exist opens no app) and is asked
/// before every request (<c>WindowTitleTests</c>, <c>SensitiveDoorTests</c>); that a change is said where the user is
/// (<c>CommandPayloadTests</c>).
/// </summary>
[Trait("Holds", "tools-door")]
public sealed class ApiLockTests
{
    [Fact]
    public void The_window_s_one_click_has_three_callers_each_past_its_own_gate()
    {
        Assert.Equal(
            [
                "src/AxKit.Forms/AxKitForm.Commands.cs: ClickFor(CommandOrigin.Choose, entry.Item, entry.Name);",
                "src/AxKit.Forms/AxKitForm.Commands.cs: CommandPalette.Commands(MainMenuStrip, text => SayFor(origin, EventKind.Said, text), (item, name) => ClickFor(origin, item, name));",
                "src/AxKit.Forms/AxKitForm.Mcp.cs: InToolRun(client, state, () => ClickFor(CommandOrigin.ToolCaller, item, label, client, text));",
            ],
            Calls("ClickFor", "private void ClickFor("));

        // The channel's choose asks the gate's part of the window for its origin before it clicks.
        var choose = SourceTexts.Member("src/AxKit.Forms/AxKitForm.Commands.cs", "internal string? Choose(", bodyOnly: true);
        var gate = choose.IndexOf("CommandGate.Window(CommandOrigin.Choose,", StringComparison.Ordinal);
        Assert.True(gate >= 0 && gate < choose.IndexOf("ClickFor(CommandOrigin.Choose", StringComparison.Ordinal), "Choose asks CommandGate.Window before it clicks");
    }

    /// <summary>
    /// Every line of <c>src</c> that names <c>Choose(</c> as a name of its own, whatever the receiver is called: the
    /// window's <c>AxKitForm.Choose</c> clicks through <c>ClickFor</c> with the channel's origin, which no tool's run
    /// takes, so its one caller is the automation channel; a new line naming it fails here until it is judged.
    /// </summary>
    private static readonly string[] ChooseLines =
    [
        "src/AxAutomate.Core/FolderChoice.cs, public static (List<string> Playing, List<PassedOver> PassedOver): public static (List<string> Playing, List<PassedOver> PassedOver) Choose(IReadOnlyList<string> scripts, bool live)",
        "src/AxJSON/AxJSONApp.cs, private static Offered Shown((JsonOffer? Offer, string? Said): var edit = offer.Choose(chosen);",
        "src/AxKit.Forms/AutomationChannel.cs, private object Choose(string json): private object Choose(string json)",
        // The one caller of the window's choose: the automation channel, which exists in a run of the automated checks alone.
        "src/AxKit.Forms/AutomationChannel.cs, private object Choose(string json): return _form.Choose(label, menu) is { } refusal ? new { error = refusal } : new { ok = true };",
        "src/AxKit.Forms/AutomationChannel.cs, private string Execute(string line): \"choose\" => Choose(argument),",
        "src/AxKit.Forms/AxKitForm.Commands.cs, internal string? Choose(string label, string menus): internal string? Choose(string label, string menus)",
        "src/AxKit.Forms/AxKitForm.Mcp.cs, internal bool ShowDoorQuestion(string name, string details, IReadOnlyList<(string Answer, Action Act): (chosen, _) => Choose(chosen), () => Choose(cancelRow), typed: () => Announce(EventKind.QuestionReadAgain, name, true));",
        "src/AxKit.Forms/AxKitForm.Mcp.cs, internal bool ShowDoorQuestion(string name, string details, IReadOnlyList<(string Answer, Action Act): void Choose(int row)",
        "src/AxKit.Forms/AxKitForm.cs, private bool ShowFieldMenu(): InModalLoop(() => NativeMenu.Choose(this, strip.Items.OfType<ToolStripMenuItem>().ToList(), at));",
        "src/AxKit.Forms/FormRadioList.cs, protected override void OnKeyDown(KeyEventArgs e): Choose(SelectedIndex);",
        "src/AxKit.Forms/FormRadioList.cs, public void Choose(int index): public void Choose(int index)",
        "src/AxKit.Forms/NativeMenu.cs, public static bool Choose(IWin32Window owner, IReadOnlyList<ToolStripMenuItem> items, Point screenPoint): public static bool Choose(IWin32Window owner, IReadOnlyList<ToolStripMenuItem> items, Point screenPoint)",
        "src/AxKit.Forms/OverlayPanel.cs, private void Choose(OverlayChoice choice): private void Choose(OverlayChoice choice)",
        "src/AxKit.Forms/OverlayPanel.cs, public void Populate(Notice notice): button.Click += (_, _) => Choose(choice);",
    ];

    [Fact]
    public void The_window_s_choose_is_called_by_the_automation_channel_alone()
    {
        AssertLines(ChooseLines, Uses(Sources(), IsChoose));

        // A planted caller, on a copy in memory: the pipe of axKit Tools calling the window's choose past the gate.
        var planted = Planted("src/AxKit.Forms/McpChannel.cs", "_form.Choose(name, menu);");
        Assert.Contains("src/AxKit.Forms/McpChannel.cs, private string Run(string argument): _form.Choose(name, menu);", Uses(planted, IsChoose));
    }

    /// <summary>
    /// Every run of a delegate named <c>Run</c> in <c>src</c>, whatever the variable is called (<c>.Run()</c>,
    /// <c>.Run.Invoke(</c>, <c>.Run?.Invoke(</c>, and <c>.Run</c> handed on as a method group), by file and member:
    /// a command's <c>Run</c> and a palette line's <c>Run</c> are reached here alone, and a new line fails until it is judged.
    /// </summary>
    private static readonly string[] RunLines =
    [
        // Claude Code's stream host and the broker of axKit Tools start their own loops: no command of a window.
        "src/AxChatCloud.Core/Streaming/StreamHost.cs, public static StreamHost Start(StreamHostOptions options, Action<string> lineReceived, Action<int> exited): host.Run();",
        // The automation channel's run of a palette line, in a run of the automated checks alone.
        "src/AxKit.Forms/AutomationChannel.cs, private object Menu(string name): entry.Run();",
        // The palette's run of its line, as the user's own or inside a tool's run (ToolsWithheldTests).
        "src/AxKit.Forms/AxKitForm.Palette.cs, private void RunPaletteEntry(): AsUsersCommand(entry.Run);",
        "src/AxKit.Forms/AxKitForm.Palette.cs, private void RunPaletteEntry(): InToolRun(runner, state, entry.Run);",
        // A command's own run, which writes it into the recent actions.
        "src/AxKit.Forms/AxKitForm.cs, private void Run(Command command): command.Run();",
        "src/AxKit/Program.cs, private static void Start(string[] args): AxKit.Forms.McpBroker.Run();",
    ];

    [Fact]
    public void A_delegate_named_run_is_run_in_the_listed_members_alone()
    {
        AssertLines(RunLines, Uses(Sources(), IsRun));

        var planted = Planted("src/AxKit.Forms/McpChannel.cs", "found.Run();");
        Assert.Contains("src/AxKit.Forms/McpChannel.cs, private string Run(string argument): found.Run();", Uses(planted, IsRun));
        var invoked = Planted("src/AxKit.Forms/McpChannel.cs", "found.Run?.Invoke();");
        Assert.Contains("src/AxKit.Forms/McpChannel.cs, private string Run(string argument): found.Run?.Invoke();", Uses(invoked, IsRun));
        var stored = Planted("src/AxKit.Forms/McpChannel.cs", "Action go = found.Run;");
        Assert.Contains("src/AxKit.Forms/McpChannel.cs, private string Run(string argument): Action go = found.Run;", Uses(stored, IsRun));
    }

    [Fact]
    public void The_window_s_key_run_and_the_palette_s_run_have_their_listed_callers_alone()
    {
        // The window's run of a key of the whole window as the user's own: a key pressed in an open drop-down (the menu's
        // filter and the window's key handling, each posted once the menu has closed) and the window's key handling.
        Assert.Equal(
            [
                "src/AxKit.Forms/AxKitForm.cs: BeginInvoke(() => AsUsersCommand(() => RunWindowKey(keyData)));",
                "src/AxKit.Forms/AxKitForm.cs: BeginInvoke(() => AsUsersCommand(() => RunWindowKey(keyData)));",
                "src/AxKit.Forms/AxKitForm.cs: if (RunWindowKey(keyData))",
            ],
            Calls("RunWindowKey", "private bool RunWindowKey("));

        // A planted wrapper, on a copy in memory: a key run for a tool as the user's own, with no gate, door or log.
        var planted = Planted("src/AxKit.Forms/AxKitForm.cs", "internal void KeyForTool(Keys k) => RunWindowKey(k);", "private bool RunWindowKey(Keys keyData)", inside: false);
        Assert.Contains("src/AxKit.Forms/AxKitForm.cs: internal void KeyForTool(Keys k) => RunWindowKey(k);", Calls("RunWindowKey", "private bool RunWindowKey(", planted));

        // The palette's Run button, handed on as a method group: the palette's one run of its line.
        Assert.Equal(
            ["src/AxKit.Forms/AxKitForm.Palette.cs: new OverlayChoice(\"&Run\", RunPaletteEntry, IsDefault: true, StaysOpen: true),"],
            Calls("RunPaletteEntry", "private void RunPaletteEntry("));
    }

    /// <summary>The lines found equal the list, or a failure that names every line found, so that the list is judged whole.</summary>
    private static void AssertLines(string[] expected, List<string> found) =>
        Assert.True(expected.SequenceEqual(found), "The lines found, each to be judged:\n" + string.Join("\n", found.Select(line => $"        \"{line.Replace("\"", "\\\"", StringComparison.Ordinal)}\",")));

    /// <summary>A call of a method named Choose, or the window's Choose handed on by a variable as a method group.</summary>
    private static bool IsChoose(string line) =>
        Holds(line, "Choose(") || HandedOn(line, ".Choose)") || HandedOn(line, ".Choose,") || HandedOn(line, ".Choose;");

    /// <summary>
    /// A run of a delegate named Run: called on any receiver, or handed on as a method group by a variable (a receiver
    /// that starts in lower case or with an underscore; a type's name, a key table's <c>Keys.Run</c>, is not one), into
    /// a call, a list or a variable (<c>.Run)</c>, <c>.Run,</c>, <c>.Run;</c>).
    /// </summary>
    private static bool IsRun(string line) =>
        line.Contains(".Run()", StringComparison.Ordinal) || line.Contains(".Run.Invoke(", StringComparison.Ordinal)
        || line.Contains(".Run?.Invoke(", StringComparison.Ordinal) || HandedOn(line, ".Run)") || HandedOn(line, ".Run,")
        || HandedOn(line, ".Run;");

    private static bool HandedOn(string line, string use)
    {
        for (var at = line.IndexOf(use, StringComparison.Ordinal); at >= 0; at = line.IndexOf(use, at + 1, StringComparison.Ordinal))
        {
            var start = at;
            while (start > 0 && (char.IsLetterOrDigit(line[start - 1]) || line[start - 1] == '_'))
            {
                start--;
            }

            if (start < at && (char.IsLower(line[start]) || line[start] == '_'))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The sources of <c>src</c>, path and lines, the build's folders left out.</summary>
    private static List<(string Path, string[] Lines)> Sources()
    {
        var root = SourceTexts.RepositoryRoot();
        var sources = new List<(string, string[])>();
        foreach (var file in Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(root, file).Replace(Path.DirectorySeparatorChar, '/');
            if (!relative.Contains("/obj/", StringComparison.Ordinal) && !relative.Contains("/bin/", StringComparison.Ordinal))
            {
                sources.Add((relative, File.ReadAllLines(file)));
            }
        }

        return sources;
    }

    /// <summary>
    /// The sources with <paramref name="line"/> planted in <paramref name="path"/>, in memory alone: as the first line
    /// of the member declared by <paramref name="member"/> (McpChannel's run by default), or, not
    /// <paramref name="inside"/>, as a member of its own just before it.
    /// </summary>
    private static List<(string Path, string[] Lines)> Planted(string path, string line, string member = "private string Run(string argument)", bool inside = true)
    {
        var sources = Sources();
        var at = sources.FindIndex(source => source.Path == path);
        var lines = sources[at].Lines.ToList();
        var declared = lines.FindIndex(text => text.Trim() == member);
        Assert.True(declared >= 0, $"{member} in {path} is where the planted line goes");
        lines.Insert(inside ? declared + 2 : declared, (inside ? "        " : "    ") + line);
        sources[at] = (path, [.. lines]);
        return sources;
    }

    /// <summary>
    /// Every line of the sources <paramref name="isUse"/> takes, as "file, member: the line trimmed", sorted; comment
    /// lines left out. The member is the nearest declaration above it of a type's member (four or eight spaces in, with
    /// its modifier), cut after its first parenthesis closed, or "?" when there is none.
    /// </summary>
    private static List<string> Uses(List<(string Path, string[] Lines)> sources, Func<string, bool> isUse)
    {
        var found = new List<string>();
        foreach (var (path, lines) in sources)
        {
            var member = "?";
            foreach (var line in lines)
            {
                if (MemberOf(line) is { } declared)
                {
                    member = declared;
                }

                var trimmed = line.Trim();
                if (isUse(trimmed) && !trimmed.StartsWith("//", StringComparison.Ordinal))
                {
                    found.Add($"{path}, {member}: {trimmed}");
                }
            }
        }

        return [.. found.Order(StringComparer.Ordinal)];
    }

    private static readonly System.Text.RegularExpressions.Regex MemberLine = new(
        @"^ {4}(?: {4})?(?:public|private|protected|internal|static)\b[^=;]*\(", System.Text.RegularExpressions.RegexOptions.CultureInvariant);

    private static string? MemberOf(string line)
    {
        if (!MemberLine.IsMatch(line))
        {
            return null;
        }

        var trimmed = line.Trim();
        var close = trimmed.IndexOf(')', StringComparison.Ordinal);
        return close >= 0 ? trimmed[..(close + 1)] : trimmed;
    }

    [Fact]
    public void The_window_s_lines_are_read_by_the_palette_and_the_automation_channel_alone()
    {
        // The palette's lines run as the user's own (or as a tool's, which ToolsWithheldTests holds); the automation
        // channel's lines exist in a run of the automated checks alone (CommandGate's condition 5).
        Assert.Equal(
            [
                "src/AxKit.Forms/AutomationChannel.cs: private object Commands() => _form.MenuLines(CommandOrigin.Choose).Select(entry => entry.Text).ToArray();",
                "src/AxKit.Forms/AutomationChannel.cs: var entry = _form.MenuLines(CommandOrigin.Choose)",
                "src/AxKit.Forms/AxKitForm.Palette.cs: _paletteAll = [.. MenuLines(CommandOrigin.Palette)];",
            ],
            Calls("MenuLines", "internal List<PaletteEntry> MenuLines("));
    }

    [Fact]
    public void An_outside_caller_s_run_passes_the_app_s_door_and_the_gate_before_the_click()
    {
        // One way in for a program: the pipe's run, with the app's control read there.
        Assert.Equal(
            ["src/AxKit.Forms/McpChannel.cs: var (error, label, asked, ticket) = OnWindow(() => _form.AsToolCall(client, () => _form.McpRunCommand(name, menu, client, allowed, text)));"],
            Calls("McpRunCommand", "McpRunCommand(string? name"));
        var run = SourceTexts.Member("src/AxKit.Forms/McpChannel.cs", "private string Run(string argument)", bodyOnly: true);
        var door = run.IndexOf("var allowed = Door() == ToolsAccess.ReadAndControl;", StringComparison.Ordinal);
        Assert.True(door >= 0 && door < run.IndexOf("_form.McpRunCommand(", StringComparison.Ordinal), "the run reads the app's control before the window is asked");

        // The window: the gate's part of the window before the menus are read, the whole gate before a question or a
        // posted run, and a refusal that returns.
        var command = SourceTexts.Member("src/AxKit.Forms/AxKitForm.Mcp.cs", " McpRunCommand(string? name", bodyOnly: true);
        var window = command.IndexOf("if (CommandGate.Window(CommandOrigin.ToolCaller, state) is { } held)", StringComparison.Ordinal);
        var entries = command.IndexOf("var entries = ToolEntries();", StringComparison.Ordinal);
        var decide = command.IndexOf("var verdict = CommandGate.Decide(CommandOrigin.ToolCaller, mark, state", StringComparison.Ordinal);
        var never = command.IndexOf("if (verdict.Answer == CommandAnswer.Never)\n        {\n            return (McpRefusal(verdict.Why), label, false, 0);", StringComparison.Ordinal);
        var asked = command.IndexOf("AskToRunMcp(", StringComparison.Ordinal);
        var posted = command.IndexOf("BeginInvoke(", StringComparison.Ordinal);
        Assert.True(window >= 0 && window < entries, "CommandGate.Window is asked before the menus are read");
        Assert.True(entries < decide && decide < never, "CommandGate.Decide is asked for the entry found, and its refusal returns");
        Assert.True(never < asked && never < posted, "nothing is asked or posted before the gate's verdict");

        // The two ways a tool's click runs: the posted half of that run and the user's Yes to its question, each after
        // the window is asked once more (the door, a notice, the user's hands).
        Assert.Equal(
            [
                "src/AxKit.Forms/AxKitForm.Mcp.cs: RunForMcp(client, ToolRunState.Allowed, label, item, text);",
                "src/AxKit.Forms/AxKitForm.Mcp.cs: RunForMcp(client, ToolRunState.Unasked, label, item, text, note =>",
            ],
            Calls("RunForMcp", "private void RunForMcp("));
        Assert.True(command.IndexOf("WhyNotRunForMcp(allowed: true)", posted, StringComparison.Ordinal) is var again and > 0
            && again < command.IndexOf("RunForMcp(client, ToolRunState.Unasked", StringComparison.Ordinal), "the posted run asks the window again before it runs");
        Assert.Equal(
            ["src/AxKit.Forms/AxKitForm.Mcp.cs: AskToRunMcp(client, label, menus, CommandPalette.ActsOnSelection(found.Item), pathText ?? text, mark == CommandMark.Open, takesPath, CommandPalette.PayloadOf(found.Item));"],
            Calls("AskToRunMcp", "private void AskToRunMcp("));
        var yes = SourceTexts.Member("src/AxKit.Forms/AxKitForm.Mcp.cs", "private void AskToRunMcp(", bodyOnly: true);
        var reason = yes.IndexOf("var reason = WhyNotRunForMcp(allowed);", StringComparison.Ordinal);
        Assert.True(reason >= 0 && reason < yes.IndexOf("RunForMcp(client, ToolRunState.Allowed", StringComparison.Ordinal), "the user's Yes asks the window again before it runs");
    }

    [Fact]
    public void A_command_s_own_run_is_reached_by_its_menu_item_and_its_key_alone()
    {
        // A command's Run is called in one place, which writes it into the recent actions, and that place is called by
        // the menu item Add makes and by the key handling (every run of a delegate named Run, whatever its variable, is
        // A_delegate_named_run_is_run_in_the_listed_members_alone).
        Assert.Equal(
            [
                "src/AxKit.Forms/AxKitForm.cs: Run(command);",
                "src/AxKit.Forms/AxKitForm.cs: var item = Item(command.Label, () => Run(command), command.Key, command.Mark);",
            ],
            Calls("Run(command)", null));
        Assert.Equal(
            [
                "src/AxKit.Forms/AxKitForm.cs: if (NoticeOpen || !(ProcessWindowKey(ContextMenuOfWindows) || RunCommandKey(ContextMenuOfWindows)))",
                "src/AxKit.Forms/AxKitForm.cs: if (ProcessWindowKey(keyData) || RunCommandKey(keyData))",
            ],
            Calls("RunCommandKey", "private bool RunCommandKey("));
    }

    /// <summary>
    /// Every line of the sources (<c>src</c>, or <paramref name="sources"/>, a copy with a planted line) that holds
    /// <paramref name="call"/>, as "file: the line trimmed", sorted: comment lines and the line that declares it
    /// (<paramref name="declaration"/>) left out. A guarded name is matched as a whole word, with or without its
    /// parenthesis, so that the name handed on as a method group is a line too; a text that is no name (Run(command))
    /// as it is written.
    /// </summary>
    private static List<string> Calls(string call, string? declaration, List<(string Path, string[] Lines)>? sources = null)
    {
        var found = new List<string>();
        var name = call.All(one => char.IsLetterOrDigit(one) || one == '_');
        foreach (var (path, lines) in sources ?? Sources())
        {
            foreach (var line in lines)
            {
                var trimmed = line.Trim();
                if ((name ? Named(trimmed, call) : Holds(trimmed, call)) && !trimmed.StartsWith("//", StringComparison.Ordinal)
                    && (declaration is null || !trimmed.Contains(declaration, StringComparison.Ordinal)))
                {
                    found.Add($"{path}: {trimmed}");
                }
            }
        }

        return [.. found.Order(StringComparer.Ordinal)];
    }

    /// <summary>Whether the line holds the call as a name of its own: not the end of a longer name (WhyNotRunForMcp is not RunForMcp).</summary>
    private static bool Holds(string line, string call)
    {
        for (var at = line.IndexOf(call, StringComparison.Ordinal); at >= 0; at = line.IndexOf(call, at + 1, StringComparison.Ordinal))
        {
            if (at == 0 || !IsNameChar(line[at - 1]))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Whether the line holds the name as a whole word: neither the end nor the start of a longer name (RunWindowKey is not RunWindowKeys).</summary>
    private static bool Named(string line, string name)
    {
        for (var at = line.IndexOf(name, StringComparison.Ordinal); at >= 0; at = line.IndexOf(name, at + 1, StringComparison.Ordinal))
        {
            var end = at + name.Length;
            if ((at == 0 || !IsNameChar(line[at - 1])) && (end == line.Length || !IsNameChar(line[end])))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsNameChar(char one) => char.IsLetterOrDigit(one) || one == '_';
}
