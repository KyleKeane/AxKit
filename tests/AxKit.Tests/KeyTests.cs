using AxKit.Core;
using AxKit.Forms;

namespace AxKit.Tests;

/// <summary>
/// The key tables (docs/axKit/SPEC.md AX-8.4): no window-specific key equals a bundle-wide key, no table repeats a
/// key, and the keys two windows use for different actions are listed so that a collision between apps is seen
/// before it is felt. The text a menu shows for a key (AX-8.5) is checked here too, and the key as a chord, the words
/// a script presses it with (docs/axKit/user-workflows.md WF-2.2).
/// </summary>
[Trait("Holds", "keys")]
public sealed class KeyTests
{
    /// <summary>The name of the one table that is no app's first window: axTemplate's launcher, beside its browser (TP-D8).</summary>
    private const string TemplateLauncher = "axTemplate launcher";

    private static readonly IReadOnlyDictionary<string, IReadOnlyList<(string Name, Keys Key)>> Windows =
        new Dictionary<string, IReadOnlyList<(string Name, Keys Key)>>
        {
            ["axDown"] = AxDown.AxDownKeys.All,
            ["axJSON"] = AxJSON.AxJSONKeys.All,
            ["axChatCloud"] = AxChatCloud.AxChatCloudKeys.All,
            ["axTerminal"] = AxTerminal.AxTerminalKeys.All,
            ["axFile"] = AxFile.AxFileKeys.All,
            ["axMedia"] = AxMedia.AxMediaKeys.All,
            ["axRead"] = AxRead.AxReadKeys.All,
            ["axOpen"] = AxOpen.AxOpenKeys.All,
            ["axProcess"] = AxProcess.AxProcessKeys.All,
            ["axList"] = AxList.AxListKeys.All,
            ["axPass"] = AxPass.AxPassKeys.All,
            ["axCalc"] = AxCalc.AxCalcKeys.All,
            ["axClipboard"] = AxClipboard.AxClipboardKeys.All,
            ["axMCP"] = AxMCP.AxMCPKeys.All,
            ["axHelp"] = AxHelp.AxHelpKeys.All,
            ["axWorkflow"] = AxWorkflow.AxWorkflowKeys.All,
            ["axTemplate"] = AxTemplate.AxTemplateKeys.All,
            ["axChatLocal"] = AxChatLocal.AxChatLocalKeys.All,
            // axTemplate's second window, the launcher behind the hotkey (docs/axTemplate/SPEC.md TP-D8): a table of its own.
            [TemplateLauncher] = AxTemplate.AxTemplateKeys.Launcher,
        };

    /// <summary>
    /// The window keys that take a bundle key's place on purpose, each with its spec line (bundle AX-8.4). axTerminal's
    /// command field: Ctrl+Up and Ctrl+Down go through the history instead of by line (AT-3.9, the user's choice on
    /// 2026-10-23 over Up and Down on the field's first and last line; an exception to the keys as the lines of every
    /// text, for the maintainer to weigh: a command is the field's unit). The item apps' navigator: Ctrl+Shift+Up and
    /// Ctrl+Shift+Down go by section, the parent of a list's rows as the paragraph is a line's (AX-8.19, the
    /// maintainer's rule of 2026-11-30); a list has no paragraphs. axFile: Alt+Enter shows the Properties of what is
    /// selected, Windows' own key (AF-4, AX-8.18's exceptions), where a text field's Alt+Enter adds a line.
    /// </summary>
    private static readonly HashSet<(string Window, Keys Key)> Overrides =
    [
        ("axTerminal", Keys.Control | Keys.Up),
        ("axTerminal", Keys.Control | Keys.Down),
        ("axList", Keys.Control | Keys.Shift | Keys.Up),
        ("axList", Keys.Control | Keys.Shift | Keys.Down),
        ("axPass", Keys.Control | Keys.Shift | Keys.Up),
        ("axPass", Keys.Control | Keys.Shift | Keys.Down),
        ("axMCP", Keys.Control | Keys.Shift | Keys.Up),
        ("axMCP", Keys.Control | Keys.Shift | Keys.Down),
        ("axWorkflow", Keys.Control | Keys.Shift | Keys.Up),
        ("axWorkflow", Keys.Control | Keys.Shift | Keys.Down),
        // axMedia: the sections, as in the other item windows (AM-D8); a list, no text.
        ("axMedia", Keys.Control | Keys.Shift | Keys.Up),
        ("axMedia", Keys.Control | Keys.Shift | Keys.Down),
        ("axFile", Keys.Alt | Keys.Return),
        // axDown and axRead: a Markdown text's parent is the heading section (docs/axDown/SPEC.md AD-2.3b, the
        // maintainer's rule of 2026-11-30): Ctrl+Shift+Up and Down by heading, Ctrl+Page Up and Down to the section's
        // first and last line, where every other text goes by paragraph.
        ("axDown", Keys.Control | Keys.Shift | Keys.Up),
        ("axDown", Keys.Control | Keys.Shift | Keys.Down),
        ("axDown", Keys.Control | Keys.PageUp),
        ("axDown", Keys.Control | Keys.PageDown),
        ("axRead", Keys.Control | Keys.Shift | Keys.Up),
        ("axRead", Keys.Control | Keys.Shift | Keys.Down),
        ("axRead", Keys.Control | Keys.PageUp),
        ("axRead", Keys.Control | Keys.PageDown),
        // Every list of the item window (AX-8.18): Ctrl+Page Up and Ctrl+Page Down go to the first and the last item of
        // the section, the parent's edges as the paragraph's in a text; a list has no paragraphs.
        .. new[] { "axList", "axPass", "axMCP", "axWorkflow", "axMedia", "axProcess", "axFile", "axTemplate" }
            .SelectMany(window => new[] { (window, Keys.Control | Keys.PageUp), (window, Keys.Control | Keys.PageDown) }),
        // axJSON (docs/axJSON/SPEC.md AJ-6.2, the maintainer's rules of 2026-11-30): in a JSON file the unit is the
        // value and its parent the object or array around it, so Ctrl+Up and Down go to the previous and the next
        // sibling, Ctrl+Shift with them to the parent's, Ctrl+Page Up and Down to the first and the last sibling, where
        // every other text goes by line and paragraph (and axJSON's too, in a file of another kind).
        ("axJSON", Keys.Control | Keys.Up),
        ("axJSON", Keys.Control | Keys.Down),
        ("axJSON", Keys.Control | Keys.Shift | Keys.Up),
        ("axJSON", Keys.Control | Keys.Shift | Keys.Down),
        ("axJSON", Keys.Control | Keys.PageUp),
        ("axJSON", Keys.Control | Keys.PageDown),
    ];

    /// <summary>
    /// The table above and the F1 texts below are written by hand, so they are held to <c>Dispatch.Apps</c>, the one
    /// list of the apps: every app has a window, and every window its key table and its F1 text here. An app added to
    /// <c>Dispatch.Apps</c> and forgotten here would have its keys checked by nothing (the root CLAUDE.md, rule 5); an
    /// app without a window, should one come, is taken out of the expected names in this test, by name.
    /// </summary>
    [Fact]
    public void The_tables_name_exactly_the_apps()
    {
        // And the one second window of an app, which has a table and an F1 text of its own.
        var apps = AxKit.Core.Dispatch.Apps.Select(app => app.Name).Append(TemplateLauncher).OrderBy(name => name, StringComparer.Ordinal).ToList();
        Assert.Equal(apps, Windows.Keys.OrderBy(name => name, StringComparer.Ordinal));
        Assert.Equal(apps, F1Texts.Keys.OrderBy(name => name, StringComparer.Ordinal));
    }

    /// <summary>
    /// The editors' tables (axDown, axJSON) are made from the window's record of commands, so a key constant that no
    /// command of the record has would be checked for no collision: every key the table names is in its All.
    /// </summary>
    [Theory]
    [InlineData(typeof(AxDown.AxDownKeys))]
    [InlineData(typeof(AxJSON.AxJSONKeys))]
    public void Every_key_an_editor_table_names_is_in_its_All(Type table)
    {
        var all = (IReadOnlyList<(string Name, Keys Key)>)table.GetProperty("All")!.GetValue(null)!;
        var missing = table.GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
            .Where(field => field.IsLiteral && field.FieldType == typeof(Keys) && !all.Any(named => named.Key == (Keys)field.GetRawConstantValue()!))
            .Select(field => field.Name)
            .ToList();
        Assert.True(missing.Count == 0, $"{table.Name}: no command of the window's record has " + string.Join(", ", missing));
    }

    /// <summary>
    /// No window key is a bundle key, but for the exceptions above, each by its window and spec line, and for the rule
    /// of AX-8.4a: a bundle key of <see cref="BundleKeys.OwnInLists"/> (the mode key) may be a window's toggle of a
    /// row's own in its lists, where it has no mode to toggle (axFile's favorite). The rule is by the kind of place,
    /// never by a window's name; what holds it to lists is the next two tests.
    /// </summary>
    [Fact]
    public void No_window_key_equals_a_bundle_key()
    {
        var bundle = BundleKeys.All.ToDictionary(k => k.Key, k => k.Name);
        var collisions = new List<string>();
        foreach (var (window, keys) in Windows)
        {
            foreach (var (name, key) in keys)
            {
                if (bundle.TryGetValue(key, out var bundleName) && !Overrides.Contains((window, key)) && !BundleKeys.OwnInLists.Contains(key))
                {
                    collisions.Add($"{window}: {name} is {key}, the bundle's {bundleName}.");
                }
            }
        }

        Assert.Empty(collisions);
    }

    /// <summary>
    /// AX-8.4a: the bundle keys a window may give a meaning of its own in its lists are the mode key alone (the
    /// maintainer's decision of 2026-12-19: Space selects, Ctrl+Space toggles the row's own switch). Another key joins
    /// only by a decision written into AX-8.4a with its reason.
    /// </summary>
    [Fact]
    public void The_one_bundle_key_a_list_may_take_is_the_mode_key()
    {
        Assert.Equal([BundleKeys.ToggleMode], BundleKeys.OwnInLists);
    }

    /// <summary>
    /// AX-8.4a: a window's command on a key of <see cref="BundleKeys.OwnInLists"/> acts where it says, never
    /// everywhere: its <c>new Command(</c> line gives a <c>When</c>, so that the window base gives the key to it only
    /// while a list of the window has the focus (<c>AxKitForm.ListOwnsKey</c>) and every text and form keeps its mode.
    /// The keys are found by the tables' own names for them (a constant of a key table whose value is such a key).
    /// </summary>
    [Fact]
    public void A_command_on_a_key_a_list_may_take_acts_in_a_place()
    {
        _ = Windows.Count;
        var names = AppDomain.CurrentDomain.GetAssemblies()
            .Where(assembly => assembly.GetName().Name is { } name && name.StartsWith("Ax", StringComparison.OrdinalIgnoreCase) && !name.EndsWith(".Tests", StringComparison.Ordinal))
            .SelectMany(assembly => assembly.GetTypes())
            .Where(type => type.IsAbstract && type.IsSealed && type.Name.EndsWith("Keys", StringComparison.Ordinal) && type != typeof(BundleKeys))
            .SelectMany(type => type.GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
                .Where(field => field.IsLiteral && field.FieldType == typeof(Keys) && BundleKeys.OwnInLists.Contains((Keys)field.GetRawConstantValue()!))
                .Select(field => $"{type.Name}.{field.Name}"))
            .ToList();
        Assert.Contains("AxFileKeys.Bookmark", names);

        var root = SourceTexts.RepositoryRoot();
        var wrong = new List<string>();
        foreach (var file in Directory.EnumerateFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories))
        {
            foreach (var line in File.ReadLines(file))
            {
                if (line.Contains("new Command(", StringComparison.Ordinal)
                    && names.Any(name => line.Contains(name + ",", StringComparison.Ordinal) || line.Contains(name + ")", StringComparison.Ordinal))
                    && !line.Contains("When =", StringComparison.Ordinal))
                {
                    wrong.Add($"{Path.GetRelativePath(root, file)}: {line.Trim()}");
                }
            }
        }

        Assert.True(wrong.Count == 0, "A command on a bundle key a list may take (AX-8.4a) that acts everywhere: give it the When of its lists.\n" + string.Join("\n", wrong));
    }

    /// <summary>
    /// AX-8.18 rule 6: every Ctrl and Ctrl+Shift function key is the app keys', the defaults' and the ones a user's
    /// app-keys.json may give (<c>AppLaunchKeys.Resolve</c>),
    /// so no window's table and no bundle key of <see cref="BundleKeys.Fixed"/> holds one: the base takes an app key
    /// before the window's own keys, and a key the user gave an app would silently end a window's command.
    /// </summary>
    [Fact]
    public void No_table_holds_a_Ctrl_or_Ctrl_Shift_function_key()
    {
        var tables = new Dictionary<string, IReadOnlyList<(string Name, Keys Key)>>(Windows) { ["Bundle"] = BundleKeys.Fixed };
        var taken = new List<string>();
        foreach (var (table, keys) in tables)
        {
            foreach (var (name, key) in keys)
            {
                var code = key & Keys.KeyCode;
                var modifiers = key & Keys.Modifiers;
                if (code is >= Keys.F1 and <= Keys.F12 && modifiers is Keys.Control or (Keys.Control | Keys.Shift))
                {
                    taken.Add($"{table}: {name} is {BundleKeys.Text(key)}, kept for the app keys.");
                }
            }
        }

        Assert.Empty(taken);
    }

    [Fact]
    public void No_table_repeats_a_key()
    {
        var tables = new Dictionary<string, IReadOnlyList<(string Name, Keys Key)>>(Windows) { ["Bundle"] = BundleKeys.All };
        var repeats = new List<string>();
        foreach (var (table, keys) in tables)
        {
            foreach (var group in keys.GroupBy(k => k.Key).Where(g => g.Count() > 1))
            {
                repeats.Add($"{table}: {group.Key} is {string.Join(" and ", group.Select(k => k.Name))}.");
            }
        }

        Assert.Empty(repeats);
    }

    /// <summary>
    /// AX-8.10 rule 3: Ctrl+Enter is the bundle's main action and no window's own key. A window gives it its main
    /// action as a command on <see cref="BundleKeys.MainAction"/> (axMCP's call, axFile's play the
    /// folder, the console windows' send); a table that names Ctrl+Enter for anything else fails the collision test
    /// above, and this one says why in plain words.
    /// </summary>
    [Fact]
    public void Ctrl_Enter_is_the_bundles_main_action_and_in_no_windows_table()
    {
        Assert.Equal(Keys.Control | Keys.Return, BundleKeys.MainAction);
        Assert.Contains(BundleKeys.All, key => key.Key == BundleKeys.MainAction);
        var own = Windows.Where(window => window.Value.Any(key => key.Key == BundleKeys.MainAction)).Select(window => window.Key).ToList();
        Assert.True(own.Count == 0, "Ctrl+Enter is the bundle's main action (AX-8.10), not a window's own key: " + string.Join(", ", own));
    }

    /// <summary>
    /// docs/axDown/SPEC.md AD-2.9: Shift+F12, F12's other form, is the editor shell's Say the line number in the three
    /// editors, and no window's key for anything else.
    /// </summary>
    [Fact]
    public void Shift_F12_says_the_line_in_the_three_editors_and_is_nothing_else_anywhere()
    {
        Assert.Equal(Keys.Shift | Keys.F12, EditorKeys.SayLine);
        foreach (var (window, keys) in Windows)
        {
            var named = keys.Where(key => key.Key == EditorKeys.SayLine).Select(key => key.Name).ToList();
            if (window is "axDown" or "axJSON" or "axRead")
            {
                Assert.Equal(["Say the line number"], named);
            }
            else
            {
                Assert.True(named.Count == 0, $"{window} has Shift+F12, the editors' Say the line number: " + string.Join(", ", named));
            }
        }
    }

    /// <summary>
    /// AX-8.11: a system-wide key, a background app's hotkey as it is at first or the one kept for a later help
    /// launcher, is in no table: Windows takes it from every program, so a window's command on it would never run.
    /// </summary>
    [Fact]
    public void No_table_holds_a_system_wide_key()
    {
        var tables = new Dictionary<string, IReadOnlyList<(string Name, Keys Key)>>(Windows) { ["Bundle"] = BundleKeys.All };
        var taken = new List<string>();
        foreach (var (table, keys) in tables)
        {
            foreach (var (name, key) in keys)
            {
                var systemWide = BundleKeys.SystemWide.FirstOrDefault(k => k.Key == key);
                if (systemWide.Name is not null)
                {
                    taken.Add($"{table}: {name} is {BundleKeys.Text(key)}, system-wide: {systemWide.Name}.");
                }
            }
        }

        Assert.Empty(taken);
    }

    /// <summary>
    /// AX-8.11: the list the test above reads holds the hotkeys the background apps really start with (a default
    /// changed in its settings class must change here): axOpen's search and its two keys that say what they will soon
    /// do, Period and Slash (axHelp's until the maintainer's keys of 2026-12-20); axHelp's Semicolon and Apostrophe;
    /// axClipboard's Comma; axTemplate's search on Right bracket, Replace at once on Left bracket and New template on
    /// Backslash; and no Windows+Alt key of axHelp's or axClipboard's.
    /// </summary>
    [Fact]
    public void The_system_wide_keys_are_the_background_apps_defaults()
    {
        // New settings, as an app has them without a file.
        var starts = new AxOpen.Core.StartSettings();
        var start = starts.Key;
        var help = new AxHelp.Core.HelpSettings();
        var clip = new AxClipboard.Core.ClipSettings().Key;
        var templates = new AxTemplate.Core.TemplateSettings();
        var template = templates.Key;
        AxKit.Core.Hotkey[] defaults = [start, starts.AddTaskKey!, starts.AutomationKey!, help.Key, help.ScreenshotKey, clip, template, templates.ReplaceKey!, templates.NewTemplateKey!];
        Assert.Equal(defaults.Select(AsKeys), BundleKeys.SystemWide.Select(k => k.Key));
        Assert.Equal(["Ctrl+Shift+Space", "Ctrl+Shift+Period", "Ctrl+Shift+Slash", "Ctrl+Shift+Semicolon", "Ctrl+Shift+Apostrophe", "Ctrl+Shift+Comma", "Ctrl+Shift+Right bracket", "Ctrl+Shift+Left bracket", "Ctrl+Shift+Backslash"],
            defaults.Select(key => key.ToString()));
        // The menus' way of writing them is the same.
        Assert.Equal(defaults.Select(key => key.ToString()), BundleKeys.SystemWide.Select(k => BundleKeys.Text(k.Key)));
        // Backslash is VK_OEM_5, the key right of Right bracket on a US keyboard (Keys.OemPipe), not the 102-key
        // keyboard's extra key beside the left Shift (Keys.OemBackslash).
        Assert.Equal(Keys.OemPipe, BundleKeys.SystemWide[^1].Key & Keys.KeyCode);
        Assert.Equal(0xDC, (int)Keys.OemPipe);

        static Keys AsKeys(AxKit.Core.Hotkey hotkey) =>
            (Keys)hotkey.Key
            | ((hotkey.Modifiers & AxKit.Core.Hotkey.Control) != 0 ? Keys.Control : Keys.None)
            | ((hotkey.Modifiers & AxKit.Core.Hotkey.Shift) != 0 ? Keys.Shift : Keys.None)
            | ((hotkey.Modifiers & AxKit.Core.Hotkey.Alt) != 0 ? Keys.Alt : Keys.None);
    }

    /// <summary>
    /// AX-8.11 (the maintainer's keys of 2026-12-20): the settings files of before that day, every key at its default
    /// then, read at the first start of the new version as the keys of now, each app's by its own load before it
    /// registers anything; so no two background apps ask for one key, whichever of them starts first. axTemplate's
    /// launcher leaves Semicolon for Right bracket and its New template Right bracket for Backslash, its Search with the
    /// text is dropped, axHelp leaves Slash and Period for Semicolon and Apostrophe, and axOpen's file, without its two
    /// new keys, gets Period and Slash.
    /// </summary>
    [Fact]
    public void The_files_of_before_the_keys_of_2026_12_20_read_as_the_keys_of_now_without_a_collision()
    {
        var folder = Path.Combine(Path.GetTempPath(), "axkit-test-" + TempFolder.Run + "keys-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            var templatePath = Path.Combine(folder, "axTemplate.json");
            File.WriteAllText(templatePath, """{ "hotkey": "Ctrl+Shift+Semicolon", "searchWithTextHotkey": "Ctrl+Shift+Apostrophe", "replaceAtOnceHotkey": "Ctrl+Shift+Left bracket", "newTemplateHotkey": "Ctrl+Shift+Right bracket" }""");
            var helpPath = Path.Combine(folder, "axHelp.json");
            File.WriteAllText(helpPath, """{ "hotkey": "Ctrl+Shift+Slash", "screenshotHotkey": "Ctrl+Shift+Period" }""");
            var startPath = Path.Combine(folder, "axOpen.json");
            File.WriteAllText(startPath, """{ "hotkey": "Ctrl+Shift+Space" }""");
            var clipPath = Path.Combine(folder, "axClipboard.json");
            File.WriteAllText(clipPath, """{ "hotkey": "Ctrl+Shift+Comma" }""");

            var templates = AxTemplate.Core.TemplateSettings.Load(templatePath, out _);
            var help = AxHelp.Core.HelpSettings.Load(helpPath, out _);
            var starts = AxOpen.Core.StartSettings.Load(startPath, out _);
            var clip = AxClipboard.Core.ClipSettings.Load(clipPath, out _);
            string[] keys =
            [
                starts.Key.ToString(), starts.AddTaskKey!.ToString(), starts.AutomationKey!.ToString(),
                help.Key.ToString(), help.ScreenshotKey.ToString(), clip.Key.ToString(),
                templates.Key.ToString(), templates.ReplaceKey!.ToString(), templates.NewTemplateKey!.ToString(),
            ];
            Assert.Equal(["Ctrl+Shift+Space", "Ctrl+Shift+Period", "Ctrl+Shift+Slash", "Ctrl+Shift+Semicolon", "Ctrl+Shift+Apostrophe", "Ctrl+Shift+Comma", "Ctrl+Shift+Right bracket", "Ctrl+Shift+Left bracket", "Ctrl+Shift+Backslash"], keys);
            Assert.Equal(keys.Length, keys.Distinct(StringComparer.Ordinal).Count());
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    private static readonly IReadOnlyDictionary<string, string> F1Texts =new Dictionary<string, string>
    {
        ["axDown"] = AxDown.HelpText.Shortcuts,
        ["axJSON"] = AxJSON.HelpText.Shortcuts,
        ["axChatCloud"] = AxChatCloud.HelpText.Shortcuts,
        ["axTerminal"] = AxTerminal.HelpText.Shortcuts,
        ["axFile"] = AxFile.HelpText.Shortcuts,
        ["axMedia"] = AxMedia.HelpText.Shortcuts,
        ["axRead"] = AxRead.HelpText.Shortcuts,
        ["axOpen"] = AxOpen.HelpText.Shortcuts,
        ["axProcess"] = AxProcess.HelpText.Shortcuts,
        ["axList"] = AxList.HelpText.Shortcuts,
        ["axPass"] = AxPass.HelpText.Shortcuts,
        ["axCalc"] = AxCalc.HelpText.Shortcuts,
        ["axClipboard"] = AxClipboard.HelpText.Shortcuts,
        ["axMCP"] = AxMCP.HelpText.Shortcuts,
        ["axHelp"] = AxHelp.HelpText.Shortcuts,
        ["axWorkflow"] = AxWorkflow.HelpText.Shortcuts,
        ["axTemplate"] = AxTemplate.HelpText.Shortcuts,
        ["axChatLocal"] = AxChatLocal.HelpText.Shortcuts,
        [TemplateLauncher] = AxTemplate.HelpText.LauncherShortcuts,
    };

    // No test holds the hand-written part of an F1 text to naming every key of the window's table: the F1 text ends
    // with every key made from the window's own commands (AX-7.2a, KeyReferenceTests), and its hand-written part says
    // only what the generated list cannot (WF-D-25).

    /// <summary>Every F1 text names the axKit menu with its items in the bundle's words, the whole line (AX-9), so that the menu is found from any window's help and the texts do not drift apart.</summary>
    [Fact]
    public void Every_F1_text_names_the_AxKit_menu_and_its_first_items()
    {
        // The line itself, never a copy of its words, which would otherwise keep a wrong letter unseen.
        var line = BundleHelp.BundleMenusLine;
        var missing = F1Texts.Where(pair => !pair.Value.Contains(line, StringComparison.Ordinal)).Select(pair => pair.Key).ToList();
        Assert.True(missing.Count == 0, "Without the axKit menu line: " + string.Join(", ", missing));
    }

    /// <summary>Every F1 text names the bundle keys every window has (AX-8.2, AX-10.6): F1, the palette, find, the text size.</summary>
    [Fact]
    public void Every_F1_text_names_the_keys_every_window_has()
    {
        Keys[] everywhere = [BundleKeys.CommandPalette, BundleKeys.CommandPaletteAlso, BundleKeys.Report, BundleKeys.AskClaude, BundleKeys.AskClaudeAlso, BundleKeys.ContextMenu, BundleKeys.SayStatus, BundleKeys.ReadInFull, BundleKeys.MainAction, BundleKeys.ToggleMode, BundleKeys.Find, BundleKeys.FindNext, BundleKeys.FindPrevious, BundleKeys.LargerText, BundleKeys.SmallerText];
        var missing = new List<string>();
        foreach (var (window, text) in F1Texts)
        {
            foreach (var key in everywhere)
            {
                if (!text.Contains(BundleKeys.Text(key), StringComparison.OrdinalIgnoreCase))
                {
                    missing.Add($"{window}: {BundleKeys.Text(key)}");
                }
            }
        }

        Assert.True(missing.Count == 0, "Not in the F1 text: " + string.Join("; ", missing));
    }

    /// <summary>
    /// AX-8.4: the keys two windows use for different actions, held here as the known list, so that a new one fails
    /// this test and is added on purpose rather than felt under the fingers. Most are one gesture with the window's
    /// own meaning (Ctrl+N new, Ctrl+O open, Enter act on the item). The list is by key, so that renaming an action
    /// changes nothing here; the test's message names the windows and actions of a key not in the list.
    /// </summary>
    [Fact]
    public void Keys_used_differently_by_two_windows_are_the_known_ones()
    {
        string[] known =
        [
            // AX-8.18: F8 read with details and F12 go to, each a window's own; Ctrl+Delete clears the filter or
            // axCalc's field. The section keys are Ctrl+Shift+Up and Ctrl+Shift+Down (AX-8.19), axMedia's named for its
            // queue.
            "Alt+1", "Alt+2", "Alt+3", "Alt+Down", "Alt+Up", "Ctrl+Delete", "Ctrl+Shift+Down", "Ctrl+H", "F8", "F12", "Ctrl+J", "Ctrl+M", "Ctrl+Shift+N", "Ctrl+Shift+Up", "F2", "Left", "Right",
            "Apps", "Backspace", "Ctrl+1", "Ctrl+B", "Ctrl+2", "Ctrl+3", "Ctrl+4", "Ctrl+5", "Ctrl+6", "Ctrl+C", "Ctrl+D", "Ctrl+E", "Ctrl+I", "Ctrl+K", "Ctrl+L",
            // Ctrl+Shift+1 to 6: the previous heading of a level in the editors, an action of the list in axList (forms-framework.md AF-6.1).
            "Ctrl+Shift+1", "Ctrl+Shift+2", "Ctrl+Shift+3", "Ctrl+Shift+4", "Ctrl+Shift+5", "Ctrl+Shift+6",
            "Ctrl+N", "Ctrl+O", "Ctrl+P", "Ctrl+Q", "Ctrl+R", "Ctrl+Shift+C", "Ctrl+Shift+I",
            "Ctrl+Shift+K", "Ctrl+Shift+L", "Ctrl+Shift+R", "Ctrl+Shift+S", "Ctrl+T",
            "Ctrl+Z", "Delete", "Down", "Enter", "Escape", "F5", "O", "Shift+Enter", "Shift+F10", "Space", "Up",
            // axChatLocal's conversation: c goes to a reply's first line as axChatCloud's goes to Claude's.
            "C",
            // a beside c in both chat apps, the reply's first line under each app's name for it; axCalc's Answer.
            "A",
            // axDown's moves (AX-8.18's Alt rule): Alt with Page Up and Down moves the line to its section's edge as a
            // list's moves an item to its section's.
            "Alt+Page Up", "Alt+Page Down",
            // Alt+Shift with Up, Down, Page Up and Page Down move a section, of a text in axDown and of a list in the
            // item windows; Ctrl+Page Up and Down go to the section's edges, its first and last line in axDown and
            // axRead, its first and last item in a list. axMedia's speed is on Ctrl+U and Ctrl+Shift+U; Ctrl+U is
            // axPass's Open URL.
            "Shift+Alt+Up", "Shift+Alt+Down", "Shift+Alt+Page Up", "Shift+Alt+Page Down", "Ctrl+Page Up", "Ctrl+Page Down", "Ctrl+U",
            // axJSON's value goes into the value before it and out of its parent on Alt+Right and Left, its parent on
            // Alt+Shift with them, where axDown's list item goes deeper and shallower and its heading takes a level;
            // Ctrl+Up and Down go to a value's siblings in a JSON file, where axTerminal's command field goes through
            // its history.
            "Alt+Right", "Alt+Left", "Shift+Alt+Right", "Shift+Alt+Left", "Ctrl+Up", "Ctrl+Down",
            // TK-4.1b: axList's New list from a template, T for template, the wider form of Ctrl+T, which stays free
            // there for a new item from a template (AX-8.18 rule 2); axDown's and axRead's Previous table.
            "Ctrl+Shift+T",
        ];
        var differing = Windows.SelectMany(w => w.Value.Select(k => (Window: w.Key, k.Name, k.Key)))
            .GroupBy(k => k.Key)
            .Where(g => g.Select(k => k.Name).Distinct().Count() > 1)
            .ToDictionary(g => BundleKeys.Text(g.Key).TrimEnd('.'), g => string.Join(", ", g.Select(k => $"{k.Window} {k.Name}")));
        var unexpected = differing.Where(pair => !known.Contains(pair.Key)).Select(pair => $"{pair.Key}: {pair.Value}").ToList();
        Assert.True(unexpected.Count == 0, "Used differently by two windows and not in the known list: " + string.Join("; ", unexpected));
        Assert.Equal(known.OrderBy(text => text, StringComparer.Ordinal), differing.Keys.OrderBy(text => text, StringComparer.Ordinal));
    }

    /// <summary>
    /// AX-8.5: the menu text of a key; a key of the number row ends in a full stop, so that NVDA does not run
    /// "Ctrl+1" and the item's position "1 of 9" together into "Ctrl+11 of 9".
    /// </summary>
    [Theory]
    [InlineData(Keys.Control | Keys.D1, "Ctrl+1.")]
    [InlineData(Keys.Control | Keys.D3, "Ctrl+3.")]
    [InlineData(Keys.Alt | Keys.D1, "Alt+1.")]
    [InlineData(Keys.Control | Keys.OemPeriod, "Ctrl+Period")]
    [InlineData(Keys.Control | Keys.OemQuestion, "Ctrl+Slash")]
    [InlineData(Keys.Control | Keys.Shift | Keys.S, "Ctrl+Shift+S")]
    [InlineData(Keys.F3, "F3")]
    [InlineData(Keys.Shift | Keys.Escape, "Shift+Escape")]
    [InlineData(Keys.Control | Keys.Oemplus, "Ctrl+Plus")]
    [InlineData(Keys.Control | Keys.Shift | Keys.OemPeriod, "Ctrl+Shift+Period")]
    [InlineData(Keys.Control | Keys.Shift | Keys.Oemcomma, "Ctrl+Shift+Comma")]
    [InlineData(Keys.Control | Keys.Shift | Keys.OemQuestion, "Ctrl+Shift+Slash")]
    [InlineData(Keys.Control | Keys.Shift | Keys.OemSemicolon, "Ctrl+Shift+Semicolon")]
    [InlineData(Keys.Control | Keys.Shift | Keys.OemPipe, "Ctrl+Shift+Backslash")]
    [InlineData(Keys.Control | Keys.Up, "Ctrl+Up")]
    [InlineData(Keys.Back, "Backspace")]
    [InlineData(Keys.Return, "Enter")]
    [InlineData(Keys.Alt | Keys.Return, "Alt+Enter")]
    [InlineData(Keys.PageDown, "Page Down")]
    [InlineData(Keys.Control | Keys.PageUp, "Ctrl+Page Up")]
    public void Menu_text_of_a_key(Keys key, string expected)
    {
        Assert.Equal(expected, BundleKeys.Text(key));
    }

    /// <summary>
    /// docs/axKit/user-workflows.md WF-2.2: a key as data, in the words a script's <c>keys</c> step presses it with
    /// (<c>AxKit.Core/KeyChord</c>): lower case, the modifiers in the order ctrl, shift, alt, no full stop after a
    /// number-row key; empty for no key and for a key the vocabulary has no name for.
    /// </summary>
    [Theory]
    [InlineData(Keys.Control | Keys.Shift | Keys.W, "ctrl+shift+w")]
    [InlineData(Keys.Control | Keys.D1, "ctrl+1")]
    [InlineData(Keys.Control | Keys.Return, "ctrl+enter")]
    [InlineData(Keys.Control | Keys.Oemplus, "ctrl+plus")]
    [InlineData(Keys.Control | Keys.Add, "ctrl+add")]
    [InlineData(Keys.Control | Keys.Shift | Keys.OemQuestion, "ctrl+shift+slash")]
    [InlineData(Keys.Control | Keys.Shift | Keys.OemSemicolon, "ctrl+shift+semicolon")]
    [InlineData(Keys.Alt | Keys.Shift | Keys.Control | Keys.Up, "ctrl+shift+alt+up")]
    [InlineData(Keys.F3, "f3")]
    [InlineData(Keys.Shift | Keys.Escape, "shift+escape")]
    [InlineData(Keys.Back, "backspace")]
    [InlineData(Keys.Apps, "apps")]
    [InlineData(Keys.None, "")]
    [InlineData(Keys.Control | Keys.Scroll, "")]
    public void A_key_is_a_chord_in_the_scripts_words(Keys key, string expected)
    {
        Assert.Equal(expected, BundleKeys.Chord(key));
    }

    /// <summary>
    /// WF-2.2: every key of the bundle's table and of every window's has a chord, and the chord names that very key,
    /// so that a window can list each of its commands' keys as data and a script can press what the window listed. A
    /// key without a name in <c>KeyChord</c> would be listed with its menu text alone, and no step could press it by
    /// the command's name: give the vocabulary its name, with its code, when a table gains such a key.
    /// </summary>
    [Fact]
    public void Every_key_of_the_tables_has_a_chord_that_names_it()
    {
        var tables = new Dictionary<string, IReadOnlyList<(string Name, Keys Key)>>(Windows) { ["Bundle"] = BundleKeys.All };
        var wrong = new List<string>();
        foreach (var (table, keys) in tables)
        {
            foreach (var (name, key) in keys)
            {
                // Modifiers alone stand for several keys (the console windows' Ctrl+Alt with a quick key letter): no
                // one key, and so no chord.
                if ((key & Keys.KeyCode) == Keys.None)
                {
                    continue;
                }

                var chord = BundleKeys.Chord(key);
                var code = AxKit.Core.KeyChord.Code(chord.Split('+')[^1]);
                if (chord.Length == 0 || code != (int)(key & Keys.KeyCode))
                {
                    wrong.Add($"{table}: {name} ({BundleKeys.Text(key)}) has the chord \"{chord}\"");
                }
            }
        }

        Assert.True(wrong.Count == 0, "A key of a table without a chord of its own (AxKit.Core/KeyChord): " + string.Join("; ", wrong));
    }

    /// <summary>
    /// Keys a guide may name in bold that are no key of a table: Windows' own close, which every window's Exit or Hide
    /// is on, and the access keys of the menus the bar holds in every window (bundle AX-9.1), which WinForms gives
    /// each menu from its name.
    /// </summary>
    private static readonly string[] KeysOfNoTable = ["Alt+F4", "Alt+S", "Alt+A", "Alt+N", "Alt+C", "Alt+O", "Alt+W", "Alt+K", "Alt+H"];

    /// <summary>
    /// Every key a user guide names in bold (docs/&lt;app&gt;/user-guide.md, "**Ctrl+I** says ...") is a key of its
    /// window: of its table, the bundle's and the shared tables (BundleKeys, ItemKeys, SelectionKeys, EditorKeys), a
    /// background app's hotkey as it starts, or a row of the window's command inventory (docs/axKit/window-commands.json;
    /// the maintainer, 2026-11-23: "make the documentation fully automatically made from the underlying data spec for
    /// things like keyboards to avoid documentation drift"). A key changed in its table and left in a guide's prose
    /// fails here. Only chords with a modifier and function keys are looked at.
    /// </summary>
    [Fact]
    public void Every_key_a_guide_names_in_bold_is_a_key_of_its_window()
    {
        var root = SourceTexts.RepositoryRoot();
        var inventory = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(Path.Combine(root, "docs", "axKit", "window-commands.json")))!["apps"]!.AsArray();
        var shared = BundleKeys.All.Concat(BundleKeys.SystemWide).Concat(ItemKeys.All).Concat(SelectionKeys.All).Concat(EditorKeys.All)
            .Select(key => NameOf(key.Key)).Concat(KeysOfNoTable).ToList();
        var chord = new System.Text.RegularExpressions.Regex(@"^(?:(?:Ctrl|Alt|Shift|Windows)\+)+(?:[A-Z][A-Za-z]*|F[0-9]+|[0-9])$|^F[0-9]+$");
        var bold = new System.Text.RegularExpressions.Regex(@"\*\*([^*]+)\*\*");
        var wrong = new List<string>();
        foreach (var app in AxKit.Core.Dispatch.Apps)
        {
            var guide = Path.Combine(root, "docs", app.Name, "user-guide.md");
            if (!File.Exists(guide))
            {
                continue;
            }

            var known = new HashSet<string>(shared, StringComparer.OrdinalIgnoreCase);
            foreach (var window in Windows.Where(window => window.Key == app.Name || (app.Name == "axTemplate" && window.Key == TemplateLauncher)))
            {
                known.UnionWith(window.Value.Select(key => NameOf(key.Key)));
            }

            foreach (var row in inventory.Where(row => (string?)row!["app"] == app.Name).SelectMany(row => row!["commands"]!.AsArray()))
            {
                if ((string?)row!["keyText"] is { Length: > 0 } text)
                {
                    known.Add(text.TrimEnd('.'));
                }
            }

            foreach (System.Text.RegularExpressions.Match match in bold.Matches(File.ReadAllText(guide)))
            {
                foreach (var part in System.Text.RegularExpressions.Regex.Split(match.Groups[1].Value, @",\s*|\s+or\s+|\s+and\s+"))
                {
                    var key = part.Trim();
                    if (chord.IsMatch(key) && !known.Contains(key))
                    {
                        wrong.Add($"docs/{app.Name}/user-guide.md: **{key}**");
                    }
                }
            }
        }

        Assert.True(wrong.Count == 0, "A key a guide names in bold that no table of its window has (a key changed and the guide left behind):\n" + string.Join("\n", wrong.Distinct()));

        static string NameOf(Keys key) => BundleKeys.Text(key).TrimEnd('.');
    }
}
