# Repairs

Written by `tools/repairs.ps1` from `docs/axKit/repairs.json`; never edit it by hand. The list of what the audits
found and what became of each finding: change the JSON in the same commit as the fix, then run the script.
`tools/repairs.ps1 -Open` prints what is still open.

## Where it stands

- **done**: 94 (13 high, 41 medium, 40 low)
- **deferred**: 1 (1 medium)
- **declined**: 6 (4 medium, 2 low)

## The principles

- **P1. Say the effect where the thing is made.** Whoever makes a menu item, a command or a run states what it does and what it acts on; nothing important rests on a default. What states nothing is treated as the most careful case. (27 findings)
- **P2. One source, generated views.** A fact lives in one place (the menu bar, Dispatch.Apps, a JSON list); every page or list that repeats it is written by a script and checked by the same gate on the developer's computer and in CI. (15 findings)
- **P3. A failure says what, why and where to read.** Every refusal, error and failed check names the thing, the reason and the document or command that helps; nothing fails silently and nothing passes silently against the wrong thing. (9 findings)
- **P4. Bounded and cleaned up.** Every wait has a limit, every held resource is released on every path (try/finally), every input from outside has a size limit. (22 findings)
- **P5. An entry is its name, never a held object.** What is found in one moment and used in another (a menu item, a file, a selection) is found again by its identity when it is used, and refused when it is gone or changed. (4 findings)
- **P6. Writes are whole or not at all.** A file a user or the app depends on is written through a temporary file and put in place in one step; an undo step is dropped only once it has been applied. (2 findings)
- **P7. Tests check the built thing.** What matters is checked on the running window or the built data; a test that reads source text is lint, a help and never the proof. (5 findings)
- **P8. Documents describe the present.** Reference text says what is true now, in small files a reader with little context can hold; history lives in the changelog and git; open work lives in the priorities list. (17 findings)

## Done

### R-09, high, framework: Palette marks lived in ToolStripItem.Tag, one slot: a second refresh on a menu replaced the first

- Where: src/AxKit.Forms/CommandPalette.cs; src/AxKit.Forms/AxKitForm.Theme.cs; src/AxKit.Forms/ContextBarMenu.cs
- Principle: P2
- Fix: One record per item in one table (MenuItemInfo: its mark, withheld, left out, its refreshes as a list); Tag is no longer used for menus.
- Checked by: tests/AxKit.Tests/CommandPaletteTests (two refreshes both run; marks; withheld through owners)
- Commit: af0fac3
- Note: Shown bug: the palette listed Say new line's old check after Sound on headings registered its refresh on the same Text menu.

### R-11, high, framework: The one command list is not one: items are made by Add(Command), by Item() and by bare ToolStripMenuItem

- Where: src/AxKit.Forms/AxKitForm.cs; src/AxKit.Forms/ItemForm.cs; src/AxTask/TaskForm.cs; src/AxPass; src/AxMCP; src/AxAutomate; src/AxClaude/MainForm.Ui.cs; src/AxTerminal/TerminalForm.Ui.cs; src/AxFile
- Principle: P2
- Fix: In steps, one app per commit: (1) ItemForm's shared actions become Command records the apps place with Add; (2) Item() becomes private to the base; (3) each app's static raw items become commands, its filled lists state a mark; (4) the test counts every item made without a mark and its limit falls to zero.
- Checked by: tests/AxKit.Tests/CommandMarkTests' count falls with each step; every tests/scripts folder of the app passes
- Commit: 5e56218
- Note: About 131 items in the apps and 28 in the base state no mark (they ask before an AI tool runs them; safe, but a question more than needed, and their menu path is not in the report's recent actions). docs/axKit/app-kit.md AK-2 describes MenuSpec, Scope and Help, which do not exist: the document follows the code in the same steps. Settled 2026-11-13: all 160 judged and marked; Item(text, action, key, mark) with the mark required; items filled as a menu opens wrapped in CommandPalette.Marked; the empty-list lines NoEntry. Not done, by choice: ItemForm's shared actions stay AddKey commands with the apps' Context items beside them (the items now carry the same marks), since moving them would change every item app's menus for no gain a user or an AI tool would meet. docs/axKit/app-kit.md AK-2 says what is built.

### R-28, high, core: What axClaude knows of Claude Code's screen is English text spread over seven files

- Where: src/AxClaude.Core/Transcript/LineClassifier.cs; src/AxClaude.Core/Transcript/SessionModel.cs; src/AxClaude.Core/Transcript/QuestionReader.cs; src/AxClaude.Core/Transcript/SurveyReader.cs; src/AxClaude.Core/Transcript/ScreenReader.cs
- Principle: P2
- Fix: Every text and pattern of Claude Code's moves into one table (ClaudeText), each with the Claude Code version it was last seen in and the fixture that shows it; a test fails on such a literal elsewhere in the project; tools/claude-text.ps1 writes the page that is compared when a new Claude Code version comes.
- Checked by: the fixtures and their golden files unchanged; tests/AxClaude.Tests/ClaudeCodeTextsTests
- Note: Done 2026-11-14 as the table ClaudeCodeTexts (src/AxClaude.Core/Transcript/ClaudeCodeTexts.cs), which the readers and the window read with no behaviour changed; not built: the page of tools/claude-text.ps1, and the key sequences and command line options axClaude sends stay where they were (root CLAUDE.md rule 12 names the launcher as their place).

### R-30, high, tooling: The local gate did not run the page checks that failed CI six times in three days

- Where: test.ps1; release.ps1; tools/outside-calls.ps1
- Principle: P2
- Fix: test.ps1 ends with the three page checks (outside calls, workflows, repairs); release.ps1 writes all three pages before its commit; the outside-calls page names the file and function of a call, no line number, so an edit above a call no longer makes it stale.
- Checked by: test.ps1 fails on a stale page; gh run list shows no page failure after it
- Commit: af0fac3

### R-32, high, tooling: The runner drove whatever build lay in src\AxKit\bin\Release when none was named

- Where: tools/AxAutomate/Program.cs; nvda-pass.ps1
- Principle: P1
- Fix: No default: --build or --exe is required; the console and the report's first lines give the program's version and when it was built; the exit codes are 0, 1 (a script failed), 2 (could not start).
- Checked by: a run without either option ends with the message; the report's header
- Commit: af0fac3
- Note: Cost two wrong diagnoses on 2026-11-13.

### R-33, high, tooling: An NVDA run that ended abnormally left NVDA's speech capture on

- Where: tools/AxAutomate/Program.cs; tools/nvda-capture/globalPlugins/axkitCapture.py
- Principle: P4
- Fix: The run's end is a finally; every run deletes an earlier run's flag first; the add-on ignores a flag older than two hours.
- Checked by: reading; nvda-pass.ps1 once
- Commit: af0fac3
- Note: Privacy: the capture writes what NVDA speaks into a file. The add-on installed in NVDA is a copy: tools/nvda-capture is copied to %APPDATA%\nvda\addons\axkitCapture and NVDA restarted for the two-hour rule to hold there.

### R-43, high, docs: Twenty-nine statements in the overview and user documents are false today

- Where: CLAUDE.md; README.md; docs/axKit/README.md; docs/axKit/plan.md; docs/axKit/SPEC.md; SECURITY.md; the user guides and test plans
- Principle: P8
- Fix: Each corrected: axAutomate runs workflows; seventeen apps; the menus by their names since 2026-11-11; About and Check for updates in Help; what plan.md calls unbuilt and is built; the broken sentence in ten user guides.
- Checked by: the list of the audit, each line read again
- Commit: af0fac3
- Note: All 25 groups of the audit's list corrected and read again; six further false statements seen on the way are in R-45 and R-46.

### R-44, high, docs: The list of apps is written by hand in at least eight places

- Where: CLAUDE.md; README.md; docs/axKit/README.md; docs/axKit/SPEC.md; run.ps1; src/AxKit/CLAUDE.md
- Principle: P2
- Fix: tools/apps.ps1 writes docs/axKit/apps.md from Dispatch.Apps (name, verb, group, what it opens, its folders and documents); the hand-written lists point to it or are checked against it; a test fails on an app count written as a word.
- Checked by: tools/apps.ps1 -Check in test.ps1 and build.yml
- Commit: af0fac3
- Note: tools/apps-page.ps1 writes docs/axKit/apps.md; the root CLAUDE.md, tools/new-app.ps1 and InventoryTests use it. Still by hand, and checked by InventoryTests for every app: the user-facing lists of README.md and docs/axKit/README.md, which are prose for readers.

### R-51, high, core: A settings file that cannot be opened at start is overwritten with defaults by the next save

- Where: src/AxKit.Core/SettingsFile.cs; src/AxKit.Forms/AxKitForm.cs
- Principle: P4
- Fix: Load tries again three times; a file still unreadable gives defaults that are never saved over it, and the window says so.
- Checked by: tests/AxKit.Tests/SettingsFileTests (A_file_that_cannot_be_opened_is_never_replaced_by_the_defaults)
- Note: Found on 2026-11-16 by the resilience audit the user asked for (user error and tampering, fixes in code alone). A sync client, a backup or a virus scanner holding the file for a moment at start loses a user's shells, trusted repositories, servers, programs, favourites and hotkeys.

### R-53, high, security: Settings that name what is run are plain files nothing checks

- Where: src/AxTerminal.Core/TerminalSettings.cs; src/AxGit.Core/GitSettings.cs; src/AxKit.Core/Ai/AiSettings.cs; src/AxKit.Core/Consent.cs; src/AxKit.Core/Mcp/McpAccess.cs; src/AxMCP.Core/MCPSettings.cs; src/AxFile.Core/FileSettings.cs; src/AxClaude.Core/AppSettings.cs
- Principle: P1
- Fix: One seal in AxKit.Core, SettingsSeal (docs/axKit/SPEC.md AX-5.6): each settings class seals its run-deciding fields at every save; a field whose seal does not check is put to its default, not used, and the user is told once; a file from before the seal is accepted and sealed at its next save, and the files this install has sealed are listed with the key. McpAccess keeps its file, key and seal value and takes the HMAC from it. A custom shell's consent is for its command line; a repository's trust is for the programs it named.
- Checked by: since the seal's withdrawal, each settings class's test that the file is plain data (The_file_is_plain_data_a_hand_edit_is_used_and_an_old_seal_member_is_passed_over in TerminalSettingsTests and FileSettingsTests; GitSettingsTests.The_consent_file_is_plain_data_a_hand_edit_is_used and FolderTrustTests.An_old_settings_files_trusted_folders_trust_nothing_and_are_never_written_again since the yeses moved into consent.json, AX-11.5a; MCPTests, AiTests, ConsentTests, McpTests), and the consent for a command line (TerminalSettingsTests.A_consent_for_one_command_line_is_not_a_consent_for_another)
- Note: The seal was withdrawn on 2026-12-02 by the maintainer's decision that axKit does not seal its own files or prove itself to itself (docs/axKit/road-to-6.md section 4; SPEC AX-5.6 and AX-11.13): SettingsSeal, the seal members, the refusals and their tests are deleted, a settings file is plain data, and the first start of a program a file names still asks where an agreement is asked. What follows is the record of the repair as it was made. Found on 2026-11-16 by the resilience audit. Every part is done: axTerminal's shell, custom command line and user shells, with the consent bound to the command line and the command line in the start line; AI help's switch, folders, claudePath and working folder, and axClaude's claudePath; consent.json; axGIT's trusted repositories, each with the SHA-256 of the names of what it would run, asked again when that differs; axMCP's servers and axFile's programs. The limit, written in SPEC AX-5.6, SECURITY.md and the guides: a program running as the user can ask Windows for the same key; the seal holds against a file edited by another program or by hand, a profile copied or synced from elsewhere, and an AI tool writing files. Left as open work: AI help's claudePath and workingFolder, and axClaude's claudePath while Claude Code is found, have no menu item, so once their file is sealed they cannot be changed by hand; a trust's mark is of the names of a repository's programs, not of what a hook's file holds.

### R-54, high, security: Files Claude Code obeys in Claude's working folder are outside the self-repair

- Where: src/AxKit.Core/Ai/AiFolderCheck.cs; src/AxKit.Core/Ai/AiRequest.cs; src/AxKit.Core/ClaudeCodeProgram.cs; src/AxHelp/HelpForm.cs; src/AxHelp.Core/WorkingFolderFiles.cs
- Principle: P1
- Fix: Shift+F1's print mode runs Claude Code with --strict-mcp-config and --settings on a file of axKit's own that holds disableAllHooks, written again before each question (ai-help.md AH-2.6). Before axHelp starts its conversation, AiFolderCheck lists the obeyed files axKit did not write (.mcp.json, a hooks member of the folder's settings files, the files under .claude's skills, commands, output-styles, plugins, agents and rules but axKit's own), each with a SHA-256, and compares them with the list the user last accepted, kept under the settings' seal; a new or changed one is named in a notice in axHelp's window whose default is Cancel, and the start in the background does not happen in such a folder (AH-7.8, axHelp HE-2.9).
- Checked by: tests/AxKit.Tests/AiFolderCheckTests; tests/AxKit.Tests/AiTests (the command line, the file put right before a run); tests/AxHelp.Tests/HelpTests (A_working_folder_as_axHelp_prepares_it_holds_no_file_to_ask_about_and_a_changed_agent_is_one); owed: a live print-mode question with a hook and a .mcp.json in the folder (tools/upstream.ps1 -Verify), and a window check and a hearing of the notice, which no script reaches without a live Claude Code
- Note: Since 2026-12-02 the accepted list is plain data (R-53's note), and each accepted file an agreement in consent.json (SPEC AX-11.5a). Found on 2026-11-16 by the resilience audit. Checked against Claude Code's documentation and claude --help of 2.1.325 that day: print mode shows no trust question and obeys a folder's hooks and servers; --strict-mcp-config and --settings exist; --setting-sources user is not used, since it would drop the folder's rules, axKit's two among them. The JSON goes in a file because npm's claude.cmd is refused an argument with a double quote. By decision CLAUDE.md and CLAUDE.local.md are not on the list. Left open: an axClaude window started in that folder by the user is Claude Code's own trust question's; a running conversation is not checked again when brought up; settings members other than hooks that name a command (statusLine, apiKeyHelper) are not checked.

### R-61, high, security: axMCP's consent is for a server's name, not for its command line

- Where: src/AxMCP/MCPForm.cs
- Principle: P1
- Fix: The consent's target is the whole of what would run: the name, the program's resolved path, the arguments, the environment's names with a hash of their values, and the folder; a differing one asks again and the notice reads the command line.
- Checked by: tests/AxMCP.Tests/ServerConsentTests (An_agreement_counts_for_the_same_definition_and_for_no_other, Arguments_cannot_be_moved_between_each_other_under_one_mark, The_notice_reads_the_whole_command_line_the_folder_and_the_variables_names_and_never_a_value); tests/scripts/axMCP/01-start and 02-your-servers-errors-prompts, which now give the agreement in the run and hear the command line in the notice; owed: a hearing of the notice with NVDA, and a live start of a server of Claude Code's own files with environment variables
- Note: Found on 2026-11-16 by the second reading of the resilience audit. The servers of Claude Code's own files (.claude.json, a folder's .mcp.json) are not axKit's to seal, so a rewritten one of a name agreed to earlier started without a question.

### R-75, high, tooling: reports-check printed the account path of the lists on every push

- Where: tools/reports-check.ps1
- Principle: P3
- Fix: The sentence names where the lists are looked for in words, never the path.
- Checked by: read; tests/AxKit.Tests HookTests and the reports tests pass
- Commit: e7f45a49
- Note: Found on 2026-11-24 by the audit of the tools (rule 6): the path holds the account folder, and sync-repos runs the check with every push.

### R-01, medium, security: Recent folders of axClaude and axTerminal started Claude Code or a shell for an AI tool without asking

- Where: src/AxKit.Forms/RecentMenu.cs; src/AxKit.Forms/ConsoleForm.cs
- Principle: P1
- Fix: RecentMenu.Fill and FillFolders take the mark from the caller, with no default; the two console lists pass act, the others open.
- Checked by: tests/AxKit.Tests/CommandMarkTests (the console lists pinned act); tests/scripts/mcp
- Commit: af0fac3
- Note: Introduced 2026-11-13 by the palette parity (070a005), found the same day.

### R-02, medium, security: The test automation channel is gated by an environment variable alone

- Where: src/AxKit.Core/AutomationEnvironment.cs; src/AxKit.Forms/AutomationChannel.cs
- Principle: P1
- Fix: The secret counts only together with the run's home folder, and never when either variable is set in the user's or the computer's persisted environment; a window serving the channel says Test run at its first activation.
- Checked by: tests/AxKit.Tests/AutomationEnvironmentTests; every tests/scripts run still starts
- Commit: af0fac3
- Note: Not done: the words Test run at a window's first activation, which every script's timeline would then hold; the two conditions close the hole without them.

### R-08, medium, framework: A menu item found for an AI tool was held and clicked later, passing its availability check by accident

- Where: src/AxKit.Forms/AxKitForm.Mcp.cs; src/AxKit.Forms/CommandPalette.cs
- Principle: P5
- Fix: A run keeps the entry's name and menus and finds it again among the entries at the moment it runs, posted or after the user's Run; Offered, MenuPath and the command-to-items table go.
- Checked by: tests/scripts/mcp (02 runs, 03 asks first); tests/scripts/axDown/14-recent-from-the-palette.txt
- Commit: af0fac3

### R-12, medium, framework: A run for an AI tool could still execute after the client was told it timed out

- Where: src/AxKit.Forms/McpChannel.cs
- Principle: P4
- Fix: Run gives up as App does: a flag both threads swap, so a request not taken up in time never runs.
- Checked by: reading against App(); tests/scripts/mcp
- Commit: af0fac3
- Note: In OnWindow itself, so every request of the pipe has it; a timeout now answers in words the client can act on.

### R-14, medium, framework: A notice shown over another replaces it and the replaced notice's cancel never runs

- Where: src/AxKit.Forms/AxKitForm.Notices.cs; src/AxKit.Forms/HotkeyForm.cs
- Principle: P4
- Fix: ShowNotice runs the cancel of the notice it replaces, unless it is chained from that notice's own button.
- Checked by: a script: the Hotkey notice replaced by an error, the hotkey then hides the window
- Commit: af0fac3
- Note: Fixed where it bit, not in ShowNotice: running a replaced notice's cancel in general would break the notices that are replaced on purpose and come back (Find inside a notice). The hotkey capture now asks which notice is on view instead of trusting a flag. The rule for new code: state that outlives a notice is read from the notice showing, never from a flag its buttons clear.

### R-18, medium, changes: With Dismiss surveys on, a turn that ended in a survey lost its Done, its chime and its flash

- Where: src/AxClaude/MainForm.Area.cs; src/AxClaude/MainForm.Model.cs
- Principle: P3
- Fix: A survey the app dismisses leaves the bell pending, so Done is said once the survey has gone; the key is sent only while no write of the user's is on its way.
- Checked by: tests/AxClaude.Tests (the survey fixture through the window's rule) and reading; by ear when a survey comes
- Commit: af0fac3
- Note: From e71f67d (2026-11-12). Done is said as the survey arrives, shown or dismissed.

### R-19, medium, changes: A survey arriving within the speech hold dropped the end of the reply unspoken

- Where: src/AxClaude/MainForm.Area.cs; src/AxClaude/MainForm.Model.cs
- Principle: P3
- Fix: A survey is not Claude's question about the turn: reply lines held when it arrives are spoken.
- Checked by: reading; by ear when a survey comes
- Commit: af0fac3
- Note: Suspected from the timing; the fix is safe either way.

### R-21, medium, core: A row rewritten and scrolled away within one frame kept its hidden flags and kind

- Where: src/AxKit.Core/Vt/Screen.cs; src/AxClaude.Core/Transcript/SessionModel.cs
- Principle: P5
- Fix: The screen hands the new text to the store's TextChanged before it commits the line, as it does for a row that stays.
- Checked by: tests/AxClaude.Tests fixtures unchanged, and a new test of a row rewritten and scrolled in one frame
- Commit: af0fac3
- Note: The mechanism is verified; whether Claude Code produces that frame is not. Every fixture's expected transcript is unchanged by it.

### R-22, medium, core: Only the settings were written through a temporary file; documents, items, the theme and the key were written in place

- Where: src/AxKit.Core/TextDocument.cs; src/AxKit.Core/Theme.cs; src/AxKit.Core/Reports/ReportFiles.cs; src/AxKit.Core/Mcp/McpAccess.cs; src/AxKit.Core/SettingsFile.cs
- Principle: P6
- Fix: One SafeFile.Write (a temporary file of its own name beside the target, then replaced in one step, the target's attributes kept) used by all five; the settings' fixed .tmp name, which two windows shared, goes.
- Checked by: tests/AxKit.Tests/SafeFileTests; the editors' and axTask's scripts
- Commit: af0fac3
- Note: Where the swap is refused (another program holds the file open for writing but not for replacing) the file is written in place as before: never stricter than it was. axClaude's git exclude file and axTask's GitHub token too.

### R-23, medium, core: The update signature covers the zip alone, not its version: an older signed release could be offered as a newer one

- Where: src/AxKit.Core/Updates/ReleaseSigning.cs; src/AxKit.Core/Updates/Updater.cs; tools/sign-release.ps1; install.ps1
- Principle: P1
- Fix: The updater refuses a zip whose own version (read from the AxKit.exe inside it, after the signature holds) is not the version the release names and not newer than the one running.
- Checked by: tests/AxKit.Tests/UpdaterTests with a zip of an older version
- Commit: 36c603c
- Note: Needs no change to the signature format, so earlier releases still verify. Threat: the GitHub account taken over; the signing key stays offline. Updater.VersionRefusal, asked after the signature holds and the zip is extracted; UpdaterTests.

### R-24, medium, core: cmd.exe's special characters are checked in two callers that start a .cmd and missed in two

- Where: src/AxKit.Core/Ai/AiRequest.cs; src/AxClaude.Core/Pty/ClaudeLauncher.cs
- Principle: P1
- Fix: One check in the one place that builds a command line for claude.cmd; a folder or argument with such a character is refused with the reason.
- Checked by: tests/AxKit.Tests/SystemProgramsTests and AiTests, tests/AxClaude.Tests/ClaudeLauncherTests: both callers with a folder named R&D, and a real batch file run by cmd.exe
- Note: Done 2026-11-14: SystemPrograms.LineFor is the one command line for a program that may be a batch file, used by every start of Claude Code (session, version, AI help, the AI tools registration) through ClaudeCodeProgram.LineFor; a batch file gets every argument quoted and is refused a percent sign, an exclamation mark, a double quote or a line break with a sentence naming the character and the argument. Only the npm install (claude.cmd) was affected.

### R-25, medium, core: axMCP starts a server by its configured command name without resolving it

- Where: src/AxMCP.Core/StdioServer.cs
- Principle: P1
- Fix: A bare name is found through SystemPrograms.OnPath (full PATH folders only, .exe and .cmd); not found is said with the name.
- Checked by: tests/AxMCP.Tests
- Commit: af0fac3
- Note: A batch program with an argument cmd.exe would act on is refused with the reason.

### R-31, medium, tooling: CI runs no window script, and no document said so

- Where: docs/axKit/automation.md; tools/workflows.ps1
- Principle: P8
- Fix: automation.md and the workflows page say that the window scripts run on the developer's computer (nvda-pass.ps1 and tools/AxAutomate), never in CI, and what CI does prove.
- Checked by: reading
- Commit: af0fac3
- Note: Running the model-free scripts in CI is a later question: whether the runner's own desktop works on a hosted Windows runner is not known.

### R-34, medium, tooling: A window whose thread hung blocked a run forever, in the NVDA tier with the keyboard taken

- Where: src/AxAutomate.Core/Window.cs
- Principle: P4
- Fix: A read of the window's pipe waits 30 seconds at most and then fails the step, naming the window.
- Checked by: tests/AxAutomate.Tests
- Commit: af0fac3

### R-35, medium, tooling: Scripts that depend on a live model or the network read like any other when they fail

- Where: tests/scripts/axClaude; src/AxAutomate.Core/ScriptReader.cs; tools/workflows.ps1
- Principle: P3
- Fix: A script says what it needs in its header (# Needs: Claude Code, the network, KeePassXC); the runner's summary and the workflows page give those apart, so a model's change of wording is not taken for a regression.
- Checked by: tests/AxAutomate.Tests; the summary of a run
- Commit: af0fac3
- Note: 257 fixed waits in 56 scripts stand in for conditions; each is replaced by an expectation when its script is next touched. Done: the # Needs: line on 29 scripts and on the workflows page. Open as part of R-37: the runner's summary giving such scripts apart, and the fixed waits.

### R-36, medium, tooling: Two scripts name KeePassXC by one computer's path, and one overwrites the user's clipboard

- Where: tests/scripts/axPass; tests/scripts/axPreview/04-details-and-kinds.txt; docs/axKit/automation.md
- Principle: P1
- Fix: The path comes from where the tool is found; the clipboard step saves and puts back what was there, or goes.
- Checked by: the scripts pass
- Commit: af0fac3
- Note: KeePassXC's place is stated as the scripts' need; the two scripts that write the clipboard on purpose are named in automation.md.

### R-37, medium, tooling: Tests that read source text can be passed by ordinary code they do not see

- Where: tests/AxKit.Tests/CommandMarkTests.cs; tests/AxKit.Tests/ListTests.cs
- Principle: P7
- Fix: The runner's check commands step, which every app's first script runs on the built window, also fails on a menu entry with no stated mark once R-11 is done; the text tests stay as lint and say so.
- Checked by: check commands in each app's script
- Commit: 5e56218
- Note: AxKitForm.CommandProblems fails on any entry of the built window that states no mark and is not withheld; the first full run found six items the source test could not see (Exit, Check for updates, Update to, Record raw stream, Hotkey, two empty-list lines). The source tests say they are lint.

### R-39, medium, apps: axPass and axTask dropped an undo step before applying it: a failed undo lost it

- Where: src/AxPass/PassForm.Commands.cs; src/AxTask/TaskForm.Commands.cs
- Principle: P6
- Fix: The step is looked at, applied, and removed only when the undo succeeded.
- Checked by: tests/AxTask.Tests; reading for axPass
- Commit: af0fac3
- Note: axPass fixed. axTask left as it is, on purpose: a step that can no longer be undone (its files changed since) is dropped so that the steps before it can still be reached, and says why.

### R-45, medium, docs: What a reader must hold to change one app is about 90,000 tokens; the root instructions alone are 31 KB of three paragraphs

- Where: CLAUDE.md; src/AxKit.Forms/CLAUDE.md; src/AxKit.Core/CLAUDE.md; docs/axKit/SPEC.md
- Principle: P8
- Fix: Root CLAUDE.md is the rules, the gotchas and pointers, 8 KB at most, the commands on a page of their own; the AxKit.Forms notes split by kind of window; reference text loses its dates and until-clauses.
- Checked by: a size check in tools/docs-check.ps1
- Commit: 5e56218
- Note: The root file is loaded into every session: it is rewritten in one commit of its own and read by the maintainer. Done 2026-11-13: the root CLAUDE.md from 32 KB to 14 KB, its long paragraphs moved whole into docs/axKit/commands.md, documents.md and the generated apps.md; the rules, the gotchas and the manual verification unchanged. Open: src/AxKit.Forms/CLAUDE.md (53 KB) split by kind of window, and the dates and until-clauses out of the reference text of the specs. 2026-11-13: src/AxKit.Forms/CLAUDE.md from 54 KB to a 3 KB index over src/AxKit.Forms/notes, one file per kind of window (NotesTests reads them). Open: the dates and until-clauses out of the reference text of the specs; the size check. NotesTests holds the sizes (the root at most 20 KB, any notes file 32 KB). Declined: taking the dates and until-clauses out of the specifications. They record when a decision was made and by whom, which is what a reader needs when a rule is questioned; the load problem this finding named is met by the root file's 15 KB and the split notes.

### R-47, medium, docs: PRIVACY.md and rule 8 name two places where axKit's own code reaches the network; axTask's GitHub lists are a third

- Where: PRIVACY.md; CLAUDE.md; README.md
- Principle: P8
- Fix: The three places stated in the same terms everywhere: the updater, the report sender, and axTask's GitHub lists with the user's own token.
- Checked by: reading against docs/axKit/outside-calls.md
- Commit: af0fac3

### R-52, medium, core: One wrongly typed value in a settings file discards every setting of the file

- Where: src/AxKit.Core/SettingsFile.cs
- Principle: P4
- Fix: A property that does not read is dropped alone and named; the rest of the file is loaded; the copy is kept as now.
- Checked by: tests/AxKit.Tests/SettingsFileTests (One_value_that_does_not_read_costs_that_value_alone)
- Note: Found on 2026-11-16 by the resilience audit. Text that is not a JSON object behaves as now.

### R-55, medium, security: axPass takes any validly signed file as KeePassXC's tool

- Where: src/AxKit.Core/Signatures.cs; src/AxPass.Core/KeePassCli.cs
- Principle: P1
- Fix: The signer's name is read after the signature checks, and only KeePassXC's publisher is accepted; a file another signed is not taken as the tool, the log holds the signer's name, the master password is not given to it, and the window says what it says when KeePassXC is not installed.
- Checked by: tests/AxPass.Tests/PassTests (OnlyKeePassXCsPublisherIsTheTool), with the installed KeePassXC on the development computer
- Note: Found on 2026-11-16 by the resilience audit: the earlier audit's S-19 says the publisher is checked, the code checks only that some trusted publisher signed. The real subject of an installed copy's certificate is read first.

### R-60, medium, framework: A window in its key test listed its keys as acting

- Where: src/AxKit.Forms/AxKitForm.Commands.cs; tests/AxAutomate.Tests/RepositoryWorkflowTests.cs
- Principle: P1
- Fix: While the key test runs the listing gives no chord as acting and names the key test where a notice's title stands, so a do step waits and the converter takes no tested key for a command; a test fails on a do step inside a key test.
- Checked by: tests/AxAutomate.Tests/RepositoryWorkflowTests (No_script_runs_a_command_by_name_inside_a_key_test); the converter over axDown's script 15 on the hidden desktop: 2 presses converted where it had taken 8
- Note: Found on 2026-11-16 when the converter turned the presses of six key-test scripts into named commands, Send a report among them: by the key nothing is run there, through the AI tools the command itself would have been asked for (the window refuses that, AX-8.12, so nothing was sent). The tested keys are key presses again.

### R-62, medium, core: Two windows of one app overwrite each other's settings

- Where: src/AxKit.Core/SettingsFile.cs; src/AxKit.Forms/AxKitForm.cs
- Principle: P4
- Fix: A save keeps what the file gained since this window loaded it: for each top-level setting the file's value stands unless this window changed it.
- Checked by: tests/AxKit.Tests/SettingsFileTests (A_save_keeps_what_another_window_saved_since_this_one_loaded_the_file, A_later_save_of_the_same_window_does_not_take_back_what_the_other_window_changed, A_list_both_windows_changed_is_this_windows_whole, A_file_that_is_no_object_or_holds_a_value_that_does_not_read_gives_nothing_to_a_save, The_merge_takes_the_files_value_unless_this_window_changed_the_member); tests/AxTerminal.Tests/TerminalSealTests (A_save_keeps_another_windows_shells_under_a_seal_that_checks, A_save_takes_nothing_from_a_file_whose_seal_does_not_check); live on the test desktop (2026-11-16): tests/scripts/axFile/11-two-windows-save, two windows of axFile each change a setting and the next start has both
- Note: Found on 2026-11-16 by the second reading. A favourite, a shell, a trusted repository or a server added in one window is lost when a window opened earlier saves anything.

### R-63, medium, forms: A settings file that cannot be written is only logged

- Where: src/AxKit.Forms/AxKitForm.cs
- Principle: P1
- Fix: Said once in a run: the settings could not be saved, why, and that what is changed lasts until the window closes.
- Checked by: tests/AxKit.Tests/SettingsFileTests (A_file_that_cannot_be_written_is_said_once_in_a_run_with_the_reason); live on the test desktop with the run's own settings file made read-only (2026-11-16): tests/scripts/axTask/11-settings-not-saved (an item window, the notice, said once in a run) and axTerminal/12-settings-not-saved (a console window, the system line); the sentences are owed a hearing, each by its script
- Note: Found on 2026-11-16 by the second reading: a read-only file or a full disk.

### R-64, medium, framework: A remembered path on a network share is checked on the window's thread before the window appears

- Where: src/AxFile/FileForm.Browse.cs; src/AxGit/GitForm.cs; src/AxTerminal/TerminalForm.cs; src/AxClaude/MainForm.cs; src/AxPass/PassForm.cs; src/AxTask/TaskForm.cs; src/AxAutomate/AutomateForm.cs; src/AxKit.Core/Dispatch.cs
- Principle: P4
- Fix: A remembered path that is not local is not looked at during the start: the window opens on its fallback and says the path is on the network and was not opened; a test fails on an existence check of a settings path outside LocalPaths.
- Checked by: tests/AxKit.Tests/LocalPathsTests (A_remembered_path_on_the_network_is_not_asked_about_at_a_start_and_is_said, No_window_asks_whether_a_remembered_path_exists_except_through_LocalPaths, the source test, which reads one line at a time); the window scripts of the seven apps still pass with local paths; owed: a live start of each app with a remembered path on a share that is away, and a hearing of the sentence. Left open: a path given on the command line is looked at off the window's thread in axFile and axGIT only; axTask, axAutomate, axClaude, axTerminal and AxKit.exe <path> without a verb still look at it before the window (SPEC AX-9.5a)
- Note: Found on 2026-11-16 by the second reading (rule 3): a laptop away from its network waits in silence for the network's time limit, once per path.

### R-65, medium, apps: A background app that hangs has no spoken way out

- Where: src/AxClip/AxClipApp.cs; src/AxStart/AxStartApp.cs; src/AxHelp/AxHelpApp.cs
- Principle: P1
- Fix: A second start that finds the first not answering asks whether to end it and start again, and ends only this program's own process of that app.
- Checked by: tests/AxKit.Tests/BackgroundStartTests (A_copy_that_answered_ends_the_second_start_and_one_that_did_not_is_asked_about, A_start_at_sign_in_and_a_start_in_a_test_run_never_ask, Only_a_command_line_with_the_apps_verb_is_the_apps_copy, The_question_and_the_failure_name_the_app); the window scripts of axStart, axClip and axHelp, whose second starts still hand over; owed: a live check against a copy that really hangs (the message box, No, Yes, the process ended and the app started), which no script makes since a test run never asks, and the read of another process's command line (NtQueryInformationProcess, class 60) run for real
- Note: Found on 2026-11-16 by the second reading: the hotkey is dead and starting the app again does nothing, without a word.

### R-66, medium, apps: A damaged axTask item is only a count

- Where: src/AxTask/TaskForm.cs; src/AxKit.Core
- Principle: P1
- Fix: Each unreadable item file is a row of its list, named and openable in axJSON, and the lists that gather items say how many could not be read and where.
- Checked by: tests/AxTask.Tests/FolderTests (ReadsALevel, A_damaged_item_is_named_in_its_list_and_counted_with_its_lists_by_what_gathers_items); tests/scripts/axTask/10-damaged-item; heard with NVDA in the pass of 2026-11-16 (f93f1e64)
- Note: Found on 2026-11-16 by the second reading: a due task whose file broke vanishes from Due today. That the gathering lists say nothing was inferred and is to be confirmed first.

### R-67, medium, core: Settings a newer version adds are dropped when an older copy saves the file

- Where: src/AxKit.Core/WindowSettings.cs; src/AxKit.Core/Consent.cs; src/AxKit.Core/RecentlyClosed.cs
- Principle: P4
- Fix: Members a version does not know are kept and written back as they were.
- Checked by: tests/AxTerminal.Tests/TerminalSealTests (A_member_this_version_does_not_know_is_kept_and_is_under_no_seal); tests/AxKit.Tests/ConsentTests (Members_this_version_does_not_know_are_kept_in_the_consent_file_and_in_the_recently_closed_list)
- Note: Found on 2026-11-16 by the second reading. It helps from this version on: an older copy on the same computer still drops them, the seal of R-53 among them.

### R-76, medium, tooling: The commit hook read the commit message as ANSI

- Where: tools/item-of-commit.ps1
- Principle: P4
- Fix: The message is read as UTF-8, as git writes it and as the items are read.
- Checked by: read; ItemScriptTests pass
- Commit: e7f45a49
- Note: Found on 2026-11-24 by the audit of the tools: a word of an item title with a letter outside ASCII never matched.

### R-77, medium, tooling: The pre-push hook synced the lists before its one refusal and tested a push of tags

- Where: tools/hooks/pre-push
- Principle: P1
- Fix: The outside check first, the push check only when a branch is pushed, the sync last.
- Checked by: sh -n on the hook; HookTests pass; the next pushes
- Commit: e7f45a49
- Note: Found on 2026-11-24 by the audit of the tools.

### R-78, medium, docs: The README and the axKit guide gave old hotkeys and keys and put axTemplate among the access layers

- Where: README.md; docs/axKit/README.md
- Principle: P8
- Fix: The keys as the key table has them, Ctrl+Enter and Ctrl+0 in axTask, axTemplate among the apps that stand alone with its Start menu entry and command.
- Checked by: read against BundleKeys.SystemWide, AxTaskKeys and install.ps1; the document tests pass
- Commit: 7d9416bd
- Note: Found on 2026-11-24 by the audit of the documents.

### R-79, medium, docs: Four documents and two guides named the update switch under Options, General

- Where: SECURITY.md; NOTICE.md; docs/axAutomate/user-guide.md; tools/outside-calls.ps1; docs/axKit/window-commands.json
- Principle: P8
- Fix: The axKit menu everywhere; the two old rows of the inventory removed and the pages written again.
- Checked by: tools/pages.ps1 and test.ps1 page checks
- Commit: b0efb41d
- Note: Found on 2026-11-24 by the audit of the documents. Why the rows stayed is R-85.

### R-81, medium, tooling: test.ps1 checks the pages after every test and names one stale page at a time

- Where: test.ps1; tools/pages.ps1; tools/push-check.ps1; .github/workflows/build.yml
- Principle: P2
- Fix: One entry point, tools/pages.ps1 -Check, run before the tests by test.ps1 and push-check.ps1, collecting every failure with the right fix for each kind; the four copies of the list of page checks become that one.
- Checked by: test.ps1 and the push of 2026-11-24 evening ran it before the tests: Every quick check passed
- Commit: 3d90ca3a
- Note: Found on 2026-11-24 by the audit of the tools, met the same evening: every stale page cost a full test run. doc-menus writes nothing, so its failure is fixed in the documents. Whether build.yml keeps one named step per check is the maintainer's choice.

### R-82, medium, tooling: The push check chooses the test projects wrongly

- Where: tools/push-check.ps1
- Principle: P7
- Fix: src/AxKit runs AxKit.Tests alone; tests/Shared, tests/Directory.Build.props and global.json run every project; tests/fixtures runs the projects that read fixtures.
- Checked by: read; HookTests pass
- Commit: 46ab6052
- Note: Found on 2026-11-24 by the audit of the tools: a change to the shared test helpers or the fixtures ran AxKit.Tests alone, and a release commit reran everything.

### R-83, medium, tooling: The folders beside the repository are found eight ways, and some checks pass in silence in a worktree

- Where: tools/item-of-commit.ps1; tools/item.ps1; tools/outside-check.ps1; tools/outside-report.ps1; tools/pin-approval-key.ps1; tools/reports-check.ps1; tools/sync-repos.ps1; test.ps1
- Principle: P3
- Fix: One function finds them through git's common directory, used by every script; a check that cannot find them says so.
- Checked by: item.ps1, reports-check and outside-check run through it; the commit hook found its item; the script tests pass
- Commit: dbe33723
- Note: Found on 2026-11-24 by the audit of the tools: in a worktree not beside the checkout the outside check exits 0 without a word and the commit hook marks no item.

### R-85, medium, tooling: A run with --inventory write adds rows and never removes one

- Where: tools/AxAutomate; docs/axKit/window-commands.json
- Principle: P8
- Fix: A write of part of the suite says that the rows it did not see are kept, with the two runs that remove them (a write of the whole suite, WF-2.9a, or a rewrite of the app's scripts): replacing an app's rows from its own folder would drop the rows other folders' scripts list in other states.
- Checked by: AxAutomate.Tests pass; WF-2.9a says it
- Commit: 9b74855e
- Note: Found on 2026-11-24: the old rows of the update switch and of the editors' Ctrl+Tab stayed beside the new ones, and the guides' Menus sections named the old menu.

### R-86, medium, docs: The root CLAUDE.md is 34 bytes under its limit, and its list of window kinds leaves out axTemplate

- Where: CLAUDE.md; src/AxKit.Forms/CLAUDE.md
- Principle: P2
- Fix: The window kinds as a pointer to docs/axKit/components.md, written from components.json; the probe gotcha moved to automation.md.
- Checked by: NotesTests (the size limit) and ComponentsTests pass; components.md is current
- Commit: 0d424f83
- Note: Found on 2026-11-24 by the audit of the documents. Trimming the mechanics of rule 9 is the maintainer's choice: the words of his rules.

### R-90, medium, framework: The item window forces overrides that can never run

- Where: src/AxKit.Forms/ItemForm.cs; src/AxProcess/ProcessForm.cs; src/AxGit/GitForm.cs; src/AxMedia/MediaForm.cs
- Principle: P2
- Fix: NewItem, NewList, Undo and RenameRefused virtual with a default; the unreachable overrides of axProcess, axGIT and axMedia removed, KeysWithoutUse alone saying what an app does not use.
- Checked by: axProcess, axGIT and axMedia window scripts pass on the hidden desktop with the inventory unchanged
- Commit: 1d796a97
- Note: Found on 2026-11-24 by the audit of the code.

### R-95, medium, forms: Failures, refusals and switches sound and read differently from app to app

- Where: src/AxKit.Forms/AxKitForm.Notices.cs; src/AxKit.Forms/AxKitForm.Theme.cs; src/AxTask/TaskForm.Actions.cs; src/AxMCP/MCPForm.cs
- Principle: P1
- Fix: One Refuse(said) on the window base with the refused sound; Fail through Failed; a switch said through CheckSaid.
- Checked by: every test project passes; every app's window scripts pass on the hidden desktop (the run of 2026-11-25, c025d9ec)
- Commit: 3f13b6d1
- Note: Found on 2026-11-24 by the audit of the code: the refused sound and an announce written inline 17 times, apps that refuse without a sound, three wordings of a switch, ShowError used directly. What is heard changes, so it is the maintainer's to decide.

### R-98, medium, tooling: Rules written as rules with no check

- Where: CHANGELOG.md; src/AxKit.Forms/AxKitForm.cs; tests/AxKit.Tests
- Principle: P7
- Fix: The app prefix of every bullet under Unreleased; a control without an accessible name in check commands; a plain-code test (no interface, no WinForms in a Core project, UI Automation notifications in Announcer alone); the caution words only from AiCaution.
- Checked by: ChangelogTests, PlainCodeTests, AiCautionWordsTests; check commands names an unnamed control
- Commit: d044f902
- Note: Found on 2026-11-24 by the audit of the tests. The AiCaution check waits on two texts that may not be the AI case (TaskForm.Actions.cs, HandedCommand.cs). Done on 2026-11-24: ChangelogTests (efda356d) and PlainCodeTests (0daa39bc). Left: a control without an accessible name in check commands, and the caution words only from AiCaution.

### R-04, low, security: Settings whose effect is more than a setting were marked change

- Where: src/AxKit.Forms/HotkeyForm.cs; src/AxKit.Forms/AxKitForm.cs; src/AxClaude/MainForm.Ui.cs
- Principle: P1
- Fix: Toggle takes a mark; Start with Windows, Check for updates at start, Review answers before they go to Claude and Keep recordings out of git are act.
- Checked by: tests/AxKit.Tests/CommandMarkTests pins them
- Commit: af0fac3

### R-05, low, security: Your reports was marked open but sends unsent reports to GitHub first

- Where: src/AxKit.Forms/AxKitForm.cs
- Principle: P1
- Fix: Marked act.
- Checked by: tests/AxKit.Tests/CommandMarkTests pins it
- Commit: af0fac3

### R-06, low, security: The AI tools' log holds refused paths and no name of what was run

- Where: src/AxKit.Forms/McpBroker.cs; src/AxKit.Core/Mcp/McpAudit.cs
- Principle: P3
- Fix: A refusal is logged by its class, not its text; a run logs the label it matched.
- Checked by: tests/AxKit.Tests McpAudit tests; tests/scripts/mcp reads the log
- Commit: af0fac3
- Note: A run's line names the command, without the path a recent file's entry carries; a refusal's first line goes through Redaction.

### R-07, low, security: A hand-over's text reaches a window from any program of the user without a word

- Where: src/AxKit.Forms/AppMessage.cs; src/AxClaude/MainForm.cs
- Principle: P3
- Fix: The window says what arrived (Text added to the message, from another window).
- Checked by: tests/scripts/axHelp/01-start.txt hears it
- Commit: ddd8dcb
- Note: Said: Text added to your message from another window, not sent. tests/scripts/axHelp/01-start.txt hears it. Since 2026-11-15 the receiving window also takes a hand-over only from a sender that names a window of this very program file (AppMessage.SenderRefusal, every verb): a program that only knows the message is refused, but a program running as the user can name a window not its own, so the words stay said.

### R-10, low, framework: Reading the entries rebuilt a menu the user had open, and listed placeholders that do nothing

- Where: src/AxKit.Forms/CommandPalette.cs; src/AxKit.Forms/RecentMenu.cs
- Principle: P5
- Fix: A menu whose list is showing is read as it stands; the placeholder of an empty list is left out of the entries.
- Checked by: tests/AxKit.Tests/CommandPaletteTests
- Commit: af0fac3

### R-100, low, tooling: test.ps1 starts the build eighteen times

- Where: test.ps1; Directory.Build.rsp
- Principle: P4
- Fix: One dotnet test over a solution filter of the test projects, in Release, if a measurement on the 7 GB computer shows it is faster and fits.
- Checked by: measured: 205 s one by one, 171 s in one run, the same free memory; every test project passes in one run
- Commit: 757e9b50
- Note: Found on 2026-11-24 by the audit of the tools. It changes the one-by-one rule of the root CLAUDE.md and commands.md, so it is measured first and the rule's change is the maintainer's.

### R-101, low, framework: The popup menu tracking is written twice

- Where: src/AxKit.Forms/NativeMenu.cs; src/AxFile/Shell.cs
- Principle: P2
- Fix: NativeMenu.Track(menu, owner, point): the Down posted, then TrackPopupMenuEx, used by axFile's shell menu and by NativeMenu.Choose; the shell's own CreatePopupMenu and DestroyMenu too.
- Checked by: the tests pass; owed a hearing of axFile's Windows menu
- Commit: 0eac476c
- Note: Split off R-92 on 2026-11-24: axFile's Windows menu must be heard with NVDA after the change, since a menu that opens with nothing selected reads nothing.

### R-16, low, framework: Dead code and stale notes in the command layer

- Where: src/AxKit.Forms/AxKitForm.cs; src/AxKit.Forms/CommandPalette.cs; src/AxKit.Forms/Command.cs; src/AxKit.Forms/CLAUDE.md
- Principle: P8
- Fix: Commands, the command-to-items table and MenuPath removed with R-08; the comments corrected.
- Checked by: the Release build (warnings are errors)
- Commit: af0fac3

### R-17, low, framework: Timers are never disposed and one touches the handle without a disposed check

- Where: src/AxKit.Forms/AxKitForm.cs; src/AxClaude/MainForm.Input.cs; src/AxTask/TaskForm.Projects.cs
- Principle: P4
- Fix: One After(ms, action) in the base with the disposed check, used by the three one-shot timers.
- Checked by: the Release build; tests/scripts of axClaude and axTask
- Commit: ddd8dcb
- Note: Harmless today: one window per process. AxKitForm.After; the menu timer of OpenBarMenu keeps its own, since it repeats.

### R-20, low, changes: The silent words tested each screen row alone, so a wrapped line was half spoken

- Where: src/AxClaude/MainForm.Model.cs; src/AxClaude.Core/Transcript/SpeechFilter.cs
- Principle: P5
- Fix: The filter works on whole lines: a row and the rows joined to it are tested and silenced together (SpeechFilter.Spoken).
- Checked by: tests/AxClaude.Tests/SpeechFilterTests
- Commit: af0fac3

### R-26, low, core: A program that exits before reading its input made the run throw instead of giving its error text

- Where: src/AxKit.Core/ProcessRun.cs
- Principle: P3
- Fix: A broken pipe while writing the input is not an error of the run: the outputs and the exit code are returned.
- Checked by: tests/AxKit.Tests/ProcessRunTests
- Commit: af0fac3

### R-27, low, core: A run of combining characters grew one screen cell without limit

- Where: src/AxKit.Core/Vt/Screen.cs
- Principle: P4
- Fix: A cell holds at most 16 characters: its base character and the combining ones on it.
- Checked by: tests/AxKit.Tests/VtScreenTests
- Commit: af0fac3

### R-29, low, core: Smaller core items: PtyHost.Kill after Dispose, JsonDocument not disposed, a report posted before it is marked sent, the seal's unescaped separators, AppPaths' uneven test-run home

- Where: src/AxKit.Core/Pty/PtyHost.cs; src/AxKit.Core/Reports/GitHubIssues.cs; src/AxKit.Core/Reports/ReportSender.cs; src/AxKit.Core/Mcp/McpAccess.cs; src/AxKit.Core/AppPaths.cs
- Principle: P4
- Fix: Each fixed where it stands.
- Checked by: the unit tests of each piece
- Commit: 5e56218
- Note: PtyHost.Kill ends the process under the lock Dispose takes; GitHubIssues disposes its JsonDocument; ReportSender never marks a posted report as not sent when its item cannot be written (it stops and says so); McpAccess.SealOf reads each field with control characters replaced, and Pair cleans the name (McpTests); AppPaths.UpdatesFolder is under a test run's own folder.

### R-38, low, tooling: Hygiene: release.ps1 can wait on CI forever; empty AxList folders; merged branches; two forgotten worktrees; tools/EdgeDrive in no solution

- Where: release.ps1; src/AxList; tools/EdgeDrive
- Principle: P4
- Fix: A time limit on the wait; the empty folders removed; the branches and worktrees listed for the maintainer, who deletes branches himself.
- Checked by: reading
- Commit: ddd8dcb
- Note: Done: the empty AxList folders and two stale worktrees removed (both clean or holding only a generated page). The seventeen merged branches deleted by the maintainer on 2026-11-13, here and on GitHub. Open: the time limit on release.ps1's wait; the two unmerged branches cleanup and night-check, to be read and merged or dropped; tools/EdgeDrive is in no solution. 2026-11-13: release.ps1 asks for the build every 20 s, 40 minutes at most. The branches cleanup and night-check hold nothing main lacks (four commits already in main by content, one accidental commit of the lists hook, one merge of two merged branches): the maintainer deletes them with git branch -D. tools/EdgeDrive stays outside the solution by choice: a maintainer tool for Partner Center, built on its own.

### R-42, low, apps: The same small piece written two or three times: one instance of a hotkey app, the busy guard and its words, the item apps' undo stack

- Where: src/AxStart; src/AxClip; src/AxHelp; src/AxGit/GitForm.Run.cs; src/AxProcess/ProcessForm.cs; src/AxTask; src/AxPass; src/AxMCP
- Principle: P2
- Fix: AppHost.OneInstance; one Busy helper in the base with one wording; the undo stack in ItemForm.
- Checked by: the apps' scripts
- Commit: 5e56218
- Note: With R-11, app by app. AppHost.FirstInstance replaces the three copies of the one-instance mutex. Left as they are, by choice: the busy guards of axGIT, axProcess and axPass hold different things (a verb for the status bar, a phrase in the list's name, a flag) in about ten lines each, and the item apps' undo stacks hold each app's own kind of step; one shared piece would need the generics rule B-10 rules out.

### R-48, low, docs: The Unreleased changelog is 17 KB with entries that later ones replaced and with internals

- Where: CHANGELOG.md
- Principle: P8
- Fix: Replaced entries merged, each entry a user's sentence or two; internals under For developers.
- Checked by: reading
- Commit: ddd8dcb
- Note: 19 KB to 12 KB: replaced entries merged, the AI tools together, internals in one For developers entry.

### R-49, low, docs: Stale names in the notes and a broken bullet in AxKit.Core's

- Where: src/AxKit.Forms/CLAUDE.md; src/AxFile/CLAUDE.md; src/AxKit.Core/CLAUDE.md; docs/axKit/adding-an-app.md
- Principle: P8
- Fix: Corrected; a test pins every backticked identifier of the notes against the sources.
- Checked by: tests/AxKit.Tests/NotesTests
- Commit: af0fac3
- Note: Done: the names and the broken bullet corrected (R-43). Open: the test that pins the notes' identifiers against the sources. tests/AxKit.Tests/NotesTests pins every name the notes give in backticks against the sources, with a short list of names that are Windows' or .NET's.

### R-50, low, forms: The Store's copy shows an empty General submenu under Options in the windows with no General item of their own

- Where: src/AxKit.Forms/AxKitForm.cs
- Principle: P1
- Fix: CreateGeneralMenu makes a General without items not Available, so the menu bar and the command list pass over it.
- Checked by: the apps' scripts on the Store copy: check commands
- Note: Found on 2026-11-14 by the NVDA pass of the Store copy of 5.8.0: Check for updates at start is left out of a packaged copy (AX-13.3), which left General empty in thirteen windows, and check commands named it in eighteen scripts as an entry without a mark. Fixed after 5.8.0; the Store has the fix with the next release's package.

### R-56, low, security: The AI tools read as off without a word when their seal or key fails

- Where: src/AxKit.Core/Mcp/McpAccess.cs
- Principle: P1
- Fix: McpAccess.Problem gives the reason; the axKit menu's AI tools submenu says at every opening that the setting was changed outside axKit or its key is gone, until the tools are turned on again or forgotten, which writes the file anew; the log holds it once in a process.
- Checked by: tests/AxKit.Tests/McpTests (The_setting_is_plain_data_a_hand_edit_is_used_and_an_old_seal_member_is_passed_over), since the seal's withdrawal
- Note: Withdrawn with the seal on 2026-12-02 (R-53's note): the AI tools' setting is plain data, nothing reads as off against what the file says, and the sentence is gone. The record as it was: Found on 2026-11-16 by the resilience audit. The default is the safe one; what is missing is that the user learns pairings were dropped or something wrote the file.

### R-57, low, security: Report items planted in the reports folder go out with the user's next report

- Where: src/AxKit.Core/Reports/ReportWritten.cs; src/AxKit.Core/Reports/ReportFiles.cs; src/AxKit.Core/Reports/ReportSender.cs; src/AxKit.Forms/ReportFlow.cs
- Principle: P1
- Fix: axKit keeps the names of the report files its own form saved, under the settings' seal, written as each report is saved; the sender sends only waiting items on that list, leaves the others untouched and counts them, and what the window says after a send ends with how many were not sent (reports.md RP-6.9). No question is asked. Until the first report this version saves the list is not kept and the sender sends as before; that save takes the waiting reports onto the list; afterwards a deleted or refused list is empty.
- Checked by: tests/AxKit.Tests/ReportSenderTests (A_planted_item_is_not_sent_and_is_counted_and_the_forms_own_report_is_sent, Before_the_first_report_of_this_version_older_waiting_reports_are_still_sent, The_first_save_takes_the_waiting_reports_onto_the_list_and_a_later_file_is_not_the_forms, A_report_changed_in_axTask_is_still_sent_since_the_list_is_by_name, The_list_is_plain_data_what_it_names_counts_and_without_it_the_list_is_not_kept_yet); tests/AxKit.Tests/ReportSenderTests (A_report_whose_title_was_changed_in_axTask_is_still_sent_since_its_id_is_on_the_list); the added sentence is owed a hearing
- Note: Since 2026-12-02 the list is plain data (R-53's note): a name written into it counts, and a deleted list is not kept yet again. Found on 2026-11-16 by the resilience audit. The fix first proposed, a question before earlier reports go, was replaced the same day by the list, which needs no interaction. The leftover, that axTask renames a report's file with its title so that a waiting report fell off the list, was repaired the same day: the form writes an id into each report and the list holds it beside the name (reports.md RP-6.9). Left open: a report an earlier version saved has no id and is known by its name alone; an item planted before this version's first report is taken onto the list with the real ones.

### R-58, low, forms: A stored window place can put a window almost wholly off the screen

- Where: src/AxKit.Core/WindowSettings.cs; src/AxKit.Forms/AxKitForm.cs
- Principle: P4
- Fix: The place is fitted into the working area of the screen it meets most, by a pure function with tests.
- Checked by: tests/AxKit.Tests/WindowPlaceTests
- Note: Found on 2026-11-16 by the resilience audit.

### R-59, low, security: A downloaded update is not checked again between its hash and its extraction

- Where: src/AxKit.Core/Updates/Updater.cs
- Principle: P4
- Fix: The bytes that were hashed are the bytes that are extracted.
- Checked by: read; the update flow is exercised only by a real update, so this is owed a run at the next release
- Note: Found on 2026-11-16 by the resilience audit. Low: a program that can write there can write the install folder too.

### R-68, low, core: The recently closed list takes any text as a path and is written by several windows at once

- Where: src/AxKit.Core/RecentlyClosed.cs; src/AxKit.Core/RecentPaths.cs; src/AxKit.Forms/WindowMenu.cs
- Principle: P4
- Fix: Only full paths are kept, so that an entry can never be read as an option; one writer at a time.
- Checked by: tests/AxKit.Tests/RecentPathsTests (Only_whole_paths_are_kept_so_no_entry_can_be_read_as_an_option); tests/AxKit.Tests/RecentlyClosedTests (Only_whole_paths_are_read_from_the_file_and_written_to_it, Writers_at_the_same_time_all_end_up_on_the_list, A_writer_that_waits_too_long_writes_nothing_and_does_not_hang)
- Note: Found on 2026-11-16 by the second reading. RecentPaths.Sanitize and RecentlyClosed.Read keep whole paths only (RecentPaths.IsWhole, RecentlyClosed.Keeps); RecentlyClosed.Remember reads, adds and writes under a mutex named after the file and gives up after half a second with a line in the log (SPEC AX-9.4). Left as it is: a settings class's own save of its recent list is the merge of R-62, where a list both windows changed is the last writer's.

### R-69, low, apps: A kept clipboard history that can no longer be opened is dropped without a word

- Where: src/AxClip.Core/ClipSettings.cs; src/AxClip/ClipForm.cs
- Principle: P1
- Fix: The unreadable history is kept once beside the file and the window says the history starts empty; the kept total has a limit.
- Checked by: Until 2026-12-03 tests/AxClip.Tests/ClipHistoryTests (A_kept_history_that_cannot_be_opened_is_kept_once_as_bad_and_is_said and two more) and tests/scripts/axClip/03-history-not-read, heard with NVDA in the pass of 2026-11-16 (f93f1e64). Since 2026-12-03 no history is kept on disk, so none can fail to open (docs/axClip/SPEC.md CP-3.4, CP-D5): a kept one an earlier version left is removed and said once, tests/AxClip.Tests/ClipHistoryTests (A_file_with_a_kept_history_loses_it_and_says_so_once) and tests/scripts/axClip/03-kept-history-removed
- Note: Found on 2026-11-16 by the second reading: a profile moved to another computer, a password reset. The window says once, at its first showing, "The kept clipboard history could not be read on this computer and starts empty."; the settings file as it was is copied once to axClip.json.bad, the history in it still encrypted, and Clear history deletes the copy; the kept total is 8 MB of text, the oldest left out first (docs/axClip/SPEC.md CP-3.6). Left open: axClip started hidden and ended before it was ever shown saves the empty history without the sentence having been said; the log and the copy hold it. Overtaken on 2026-12-03: the maintainer removed Keep history between runs ("Remove the kept file"), and with it the kept history, its sentence, the copy and the limit.

### R-70, low, security: git and PowerShell 7 are taken from the PATH before Program Files

- Where: src/AxGit.Core/GitRunner.cs; src/AxTerminal.Core/ShellLauncher.cs
- Principle: P1
- Fix: The install folders only an administrator can write come first, and PATH folders that are not local are passed over.
- Checked by: tests/AxKit.Tests/SystemProgramsTests (An_installed_program_is_found_in_its_install_folder_before_the_path_and_never_in_a_path_folder_off_this_computer, The_install_folders_are_under_Program_Files_as_Windows_names_them); tests/AxGit.Tests and tests/AxTerminal.Tests still pass with the installed git and PowerShell; owed: a live start of axGIT and of PowerShell 7 in axTerminal on a computer where the program is installed for the user alone (found through the PATH)
- Note: Found on 2026-11-16 by the second reading. Read first, as asked: the agreements are for the program's name alone (the consent's targets are "Git" and "PowerShell 7"; only a custom shell's target holds its command line, R-53), the question's words name no path, and axTerminal's start line is "Shell started: PowerShell 7 in <folder>", again without the path; axGIT says no path of git anywhere. So nothing told the user which file ran, and the finding stands. git.exe and pwsh.exe are now looked for in Git\cmd and PowerShell\7 under Program Files and Program Files (x86), as Windows names those folders, before the PATH, and PATH folders that are not on a drive of this computer are passed over (SystemPrograms.Installed; SPEC AX-11.5; the same for the git.exe Git Bash is found beside and for a powershell.exe on the PATH). Left as they are: axMCP's servers and KeePassXC's tool are still found through the whole PATH (a server's agreement is for its resolved path, R-61; KeePassXC's tool must carry its publisher's signature, R-55).

### R-71, low, security: axHelp's model setting reaches Claude Code's command line unchecked

- Where: src/AxHelp.Core/HelpSettings.cs
- Principle: P1
- Fix: A model name is letters, digits, dots, hyphens and brackets, starting with a letter or digit; anything else is the default.
- Checked by: tests/AxHelp.Tests/HelpTests (Only_a_models_name_is_kept_and_reaches_the_command_line)
- Note: Found on 2026-11-16 by the second reading. HelpSettings.IsModelName, the pattern ^[A-Za-z0-9][A-Za-z0-9._\[\]-]*$ with a hundred characters at most, checked at the load and once more where the command line is made; a refused value is the fast model, with its length in the log and nothing said (docs/axHelp/SPEC.md HE-2.3). Not touched: axClaude's own --model, which is the user's command line and passed on as typed.

### R-72, low, apps: A list's action keys in list.json are not checked

- Where: src/AxTask/TaskForm.Actions.cs
- Principle: P1
- Fix: An action key that opens or moves says what it now does and waits for a second press when the list's keys differ from the ones this install wrote or accepted.
- Checked by: tests/AxTask.Tests/ListActionsTests (An_action_that_moves_or_opens_asks_first_and_one_that_sets_fields_does_not) and ActionKeysTests (An_action_is_accepted_whole_for_one_list_and_any_change_to_it_is_not, An_old_settings_files_acceptances_accept_nothing_and_are_never_written_again); tests/scripts/axTask/04-action-keys for the window (the first press says, the second does, the third acts at once); heard with NVDA in the pass of 2026-11-16 (f93f1e64)
- Note: Since 2026-12-02 an acceptance is a plain mark, a SHA-256 under no key (R-53's note), kept as an agreement in consent.json (SPEC AX-11.5a); the acceptances kept until then ask once more. Found on 2026-11-16 by the second reading: a shared or rewritten list. The words: "Ctrl+2 in this list now moves to ../Later. Press it again to do it." The seal is per list and key, not per list: an acceptance is the bundle's seal (SettingsSeal.Of) over the list's folder, the digit and the action, kept in axTask's settings as acceptedActionKeys, so that accepting one key says nothing of the eight others the user has not heard (docs/axTask/SPEC.md TK-7a.3). A key written in Actions, Action keys is accepted as it is written. Left open: every move or open key of a list made before this version asks once; a key set in the form and then taken back by Ctrl+Z stays accepted.

### R-74, low, apps: An MCP server's error lines go into axMCP's log

- Where: src/AxMCP.Core/StdioServer.cs; src/AxMCP/MCPForm.cs
- Principle: P4
- Fix: The log holds a line's length; the text stays in the window.
- Checked by: tests/AxMCP.Tests/StdioServerTests (An_error_line_is_kept_for_the_window_and_only_its_length_is_logged, What_a_started_server_writes_to_its_standard_error_is_not_in_the_log, the second through a real process); tests/scripts/axMCP still pass; on the test desktop (2026-11-16): tests/scripts/axMCP/01-start, the fake server writes a line to its standard error as it starts and the started server's details end with the words Error lines: 1, shown below, and the line; owed: a hearing of them
- Note: Found on 2026-11-16 by the second reading: the fuller form of a report would carry the lines. Until now the lines were nowhere in the window, only in the log. They are kept in memory, the last 50 since the server's start, and the details of a started server end with "Error lines: none" or their number and the newest ten; the log holds "<server>: error line 3, 41 characters" (docs/axMCP/SPEC.md MP-10).

### R-80, low, docs: documents.md said of four built pieces that nothing was built, and left documents out

- Where: docs/axKit/documents.md
- Principle: P8
- Fix: The status of the stream source, the event schema, the framework and families.json corrected; outside-reports.md, approval-key.pub, the list options file, NOTICE.md and the generated Menus sections listed.
- Checked by: NotesTests and the document tests pass
- Commit: 7ab6a19f
- Note: Found on 2026-11-24 by the audit of the documents.

### R-84, low, tooling: The hooks-installed check is written twice and the copies disagree on worktrees

- Where: test.ps1; release.ps1
- Principle: P2
- Fix: One function, accepting a worktree's common hooks folder.
- Checked by: the release rehearsal passes the hooks check; the release script tests pass
- Commit: a4de5e5d
- Note: Found on 2026-11-24 by the audit of the tools. Whether it sets core.hooksPath itself instead of refusing is the maintainer's choice.

### R-87, low, docs: commands.md and session-start disagree with the scripts

- Where: docs/axKit/commands.md; tools/session-start.ps1; docs/axKit/development-environment.md; release.ps1; run.ps1
- Principle: P8
- Fix: session-start's six checks named; components.ps1 and pages.ps1 listed with the generated pages; the sentence that no command submits to the Store taken out; release.ps1 names window-passes.ps1 -Run; run.ps1's header says what it ends.
- Checked by: read against the scripts; ReleaseScriptTests and the script lint pass
- Commit: d7ff0986
- Note: Found on 2026-11-24 by the audits of the documents and the tools.

### R-88, low, docs: Notes and plans behind the code

- Where: src/AxKit/CLAUDE.md; src/AxKit.Forms/CLAUDE.md; docs/axKit/framework.md; docs/axKit/ai-help.md; docs/axKit/plan.md; manual_tests/_main.md; docs/axClaude/stream.md
- Principle: P8
- Fix: The ask relay is started by the stream source; axTemplate's two windows in the Forms index; eighteen apps; the screenshot on Period; axTemplate out of Parked; axPass and axTask in the manual tests; stream.md says its decision was taken.
- Checked by: NotesTests pass, the backticked names exist
- Commit: 3f3d6f4f
- Note: Found on 2026-11-24 by the audit of the documents.

### R-89, low, docs: axClaude's window notes are 26 KB, with one bullet of 6,555 characters and gotchas of every window

- Where: src/AxClaude/CLAUDE.md; src/AxKit.Forms/notes; src/AxClaude.Core/notes/stream.md
- Principle: P8
- Fix: One short bullet per partial file; the WinForms and NVDA gotchas that are not axClaude's moved to the Forms notes; stream.md in a section per file.
- Checked by: NotesTests pass: the names of the moved gotchas exist; the Forms index lists the new file
- Commit: 246d36c6
- Note: Found on 2026-11-24 by the audit of the documents. Next at the 32 KB limit: AxClaude.Core, AxFile, controls.md, AxAutomate.Core, window-base.md.

### R-91, low, framework: The undo stack is written three times

- Where: src/AxTask/TaskForm.Commands.cs; src/AxTemplate/BrowserForm.cs; src/AxPass/PassForm.Commands.cs
- Principle: P2
- Fix: A small StepHistory in AxKit.Core beside Changes, its cap a parameter.
- Checked by: tests/AxKit.Tests/StepHistoryTests; axTask's and axTemplate's window scripts pass on the hidden desktop
- Commit: b50dd3df
- Note: Found on 2026-11-24 by the audit of the code. axPass has a Step of its own and follows later.

### R-92, low, framework: The same Windows functions are declared in several files

- Where: src/AxKit.Forms/User32.cs; src/AxKit.Forms/NativeMenu.cs; src/AxFile/Shell.cs; src/AxKit.Forms/AxKitForm.Mcp.cs; src/AxPass/PassForm.cs; src/AxKit.Forms/ConsoleForm.Signals.cs; src/AxKit/Program.cs; src/AxTemplate/WindowInFront.cs; src/AxClaude/MainForm.PutAway.cs; src/AxProcess.Core/SystemInfo.cs; src/AxKit.Core/ThisProgram.cs; src/AxKit.Forms/UserPipe.cs
- Principle: P2
- Fix: Each in one place: the popup menu tracking in NativeMenu, the idle time, the taskbar flash, the window thread and long in User32, a process's image path and a pipe's server in ThisProgram.
- Checked by: axProcess's, axPass's, axTemplate's and the AI tools' window scripts pass on the hidden desktop; the popup menu tracking is R-101
- Commit: 9dc7bbbb
- Note: Found on 2026-11-24 by the audit of the code: 33 functions are declared more than once. The shell menu's move needs an NVDA hearing of axFile's Windows menu.

### R-93, low, framework: Members no code calls

- Where: src/AxFile/FileForm.Browse.cs; src/AxKit.Forms/AxKitForm.cs; src/AxKit.Forms/AxKitForm.Find.cs; src/AxKit.Forms/ItemForm.Arrange.cs; src/AxKit.Forms/FormControls.cs; src/AxKit.Core/FlatItem.cs; src/AxKit.Core/Mcp/McpRun.cs
- Principle: P8
- Fix: IndexOfName, KeyTakenAnywhere, AddFindInListKeys, FilterText, FieldKeys, WithSchema and McpRun.SwitchLabel removed with the notes that name them; AddRadioList stays, its spec's.
- Checked by: each name searched across src, tests and tools; the tests of AxKit, AxFile, AxMCP and AxTask pass
- Commit: 39dbad6c
- Note: Found on 2026-11-24 by the audit of the code, each name searched across src, tests and tools.

### R-94, low, core: Small helpers written several times

- Where: src/AxAutomate.Core/StepText.cs; src/AxKit.Forms/ItemForm.cs; src/AxTask.Core/ListActions.cs; src/AxTask.Core/ManyItems.cs; src/AxKit.Core/JsonElements.cs; src/AxKit.Core/Reports/ReportSeal.cs; src/AxKit.Forms/AutomationChannel.cs; src/AxClaude.Core/Streaming/ClaudeCodeStream.cs
- Principle: P2
- Fix: One Count(number, noun) in AxKit.Core; JsonElements public and used where a string member is read by hand (ReportSeal's copy can throw on a value that is not an object).
- Checked by: the tests of AxKit, AxClaude, AxTask and AxAutomate pass
- Commit: aa4d75e0
- Note: Found on 2026-11-24 by the audit of the code.

### R-96, low, tooling: Test helpers copied across the test projects

- Where: tests/Shared/SourceTexts.cs; tests/AxKit.Tests/LayoutTests.cs; tests/AxAutomate.Tests; tests/AxClaude.Tests/TestHelpers.cs; tests/AxTerminal.Tests/TestHelpers.cs
- Principle: P2
- Fix: SourceTexts.RepositoryRoot and one list of C# files without bin and obj used everywhere; the fixture helpers in tests/Shared/Fixtures.cs.
- Checked by: every test project passes
- Commit: fa2ac521
- Note: Found on 2026-11-24 by the audit of the tests: the repository root is found in 16 copies; six source checks skip obj and not bin. Done on 2026-11-24 (115719ef): the repository root is SourceTexts.RepositoryRoot everywhere, LayoutTests' copy and three inline ones gone. Left: the fixture helpers of AxClaude.Tests and AxTerminal.Tests, and one list of C# files without bin and obj.

### R-97, low, tooling: Window scripts carry a setting that does nothing and sections that check nothing

- Where: tests/scripts
- Principle: P7
- Fix: checkForUpdates false taken out of the 200 scripts (a test run never checks at start), its comments with it; expect closed where three sections end on a close with no check; a test that every section holds a check.
- Checked by: the full window run of 2026-11-25 passes, axDown's 06 with its setting back (c025d9ec)
- Commit: 3f13b6d1
- Note: Found on 2026-11-24 by the audit of the tests. A shared setup step for the consent file and axTask's lists would follow.

### R-99, low, tooling: Checks pinned to exact code text

- Where: tests/AxKit.Tests/CommandMarkTests.cs; tests/AxKit.Tests/WindowReachTests.cs
- Principle: P7
- Fix: The pinned pieces compared with every white space taken out of both, so that a reformat passes and a rename fails; pinning them as inventory rows was weighed and not done, since several items show only in states the scripts never reach.
- Checked by: CommandMarkTests pass
- Commit: 53b3bd38
- Note: Found on 2026-11-24 by the audit of the tests: 33 substrings break on any reformat.

## Deferred

### R-15, medium, framework: AxKitForm is one class of about 3,400 lines in twelve files that every app inherits whole

- Where: src/AxKit.Forms/AxKitForm*.cs
- Principle: P8
- Fix: The services with their own state move out into plain classes the base holds (the updater flow, the installer, the report sender, AI help, the AI tools' window side), one per commit, the base keeping the hooks; no behaviour changes.
- Checked by: every tests/scripts folder after each move
- Note: Done in part on 2026-11-14, one move per step, the window checks after each. Moved, each a plain sealed class the base makes in its constructor with the window as its one collaborator: UpdateFlow (the check, the offer, the install in place, the restart), ProgramInstaller (Install it now), ReportFlow (the report notice, the saving, the sending), AiHelpFlow (the switch, the question, the answer, the folders) and AiToolsSetup (what the AI tools submenu's items do, and the pairing notice). The base keeps the members an app calls, the menu items with their marks and every hook, unchanged; no app's code changed. Not moved, and why: the run of a command for an AI tool (McpRunCommand, AskToRunMcp, RunForMcp, McpAfterRun, with its ticket, the minute after a Deny and the chime's time) and the request list (ShowOfferedRequest, ShowOfferedRequestIn). Their fields are touched by AxKitForm.Mcp.cs alone, but the code reads and sets the window's notice, dialog, focus and menus in many places and calls three hooks (McpTarget, ShowOfferedRequest, NoticeChime): coupling to describe, not a service to cut, and the test of the order of focus and comparison in AskToRunMcp reads it where it is. Deferred for that part alone, until the agent window's shared layer says what it needs of it. The pattern is written in src/AxKit.Forms/notes/window-base.md, The services the window holds.

## Declined

### R-13, medium, framework: Menu refreshes read files on the window's thread at every palette opening and AI call

- Where: src/AxKit.Forms/AxKitForm.Mcp.cs; src/AxKit.Forms/AxKitForm.Ai.cs; src/AxKit.Forms/WindowMenu.cs
- Principle: P4
- Fix: The switches' states are read once per reading of the entries and cached for a second; the Window menu's lists likewise.
- Checked by: a count of file reads per Entries call in CommandPaletteTests
- Note: The reads are of small files in the user's own settings folder, a few milliseconds, as every opening of these menus always did; rule 3 is about I/O that can block (a network, a program). Counted: three files per reading of the entries, at most ten readings a second from an AI tool (the rate limit). A cache would add stale checks to save nothing a user can perceive.

### R-40, medium, apps: Windows ask whether their last folder exists on the window's thread, without the local-drive guard

- Where: src/AxFile/FileForm.Browse.cs; src/AxGit/GitForm.cs; src/AxClaude/MainForm.cs; src/AxTerminal/TerminalForm.cs; src/AxPass/PassForm.cs; src/AxMedia/MediaForm.cs
- Principle: P4
- Fix: One LocalPaths.ExistingOr(last, fallback) for the start-up folder, asking of a local path only.
- Checked by: tests/AxKit.Tests/LocalPathsTests
- Note: A last folder on an unreachable share would stall the start. Kept as it is, on purpose. The guard that fits a menu (list a network path without asking) is wrong for a start: skipping a remembered folder because it is on a network drive would cost everyone who works on one their folder at every start, to spare a wait that only comes when the share cannot be reached and that Windows bounds. The right fix, if it is ever reported, is the start-up check off the window's thread, one app at a time.

### R-41, medium, apps: axPass reads an entry in an async void outside Do

- Where: src/AxPass/PassForm.cs
- Principle: P3
- Fix: Through Do, so that any failure is a notice.
- Checked by: tests/scripts/axPass
- Note: The read is a background convenience: its failures are logged, not shown, on purpose, and an exception outside the filter reaches the crash handler, which shows it as a notice in the window. A notice for every failed read would interrupt the user for nothing they asked for.

### R-46, medium, docs: plan.md mixes built and unbuilt work; dated reviews stand among the reference documents

- Where: docs/axKit/plan.md
- Principle: P8
- Fix: plan.md keeps the unbuilt apps only; the dated documents move to docs/axKit/archive once their open lines are in the priorities list.
- Checked by: reading
- Note: plan.md now marks what was built (R-43). The dated documents stay where they are: code comments, specs and the priorities list point at their paths in dozens of places, and moving them would break more than it tidies. docs/axKit/documents.md lists them apart as dated records.

### R-03, low, security: The pairing Deny cool-down and the rate limit live in the broker, which a client can start again

- Where: src/AxKit.Forms/McpBroker.cs; src/AxKit.Forms/AxKitForm.Mcp.cs
- Principle: P4
- Fix: The window keeps the denied-until time by client program, as it does for a denied run.
- Checked by: tests/scripts/mcp/01-read-and-pair.txt, a second broker after Deny
- Note: Declined 2026-11-13: that a new session of a client is asked again is the design (MC-6.4, held by tests/scripts/mcp/01-read-and-pair.txt): a user who denied by mistake restarts the client to be asked. The question is unprompted with Deny as default and a moment in which keys do nothing, so a client that restarts its broker gains a repeated question, never an answer.

### R-73, low, security: A window started as a test run looks like the user's own

- Where: src/AxKit.Core/AutomationEnvironment.cs
- Principle: P1
- Fix: Such a window's title says that it is a test run.
- Note: Declined on 2026-11-16 under the boundary the user set that day: axKit answers for what axKit does, and a program that can start AxKit.exe with a home and a secret of its own choosing already runs as the user and can do anything the user can. A mark in the title would also cost 64 pinned titles in 26 scripts and the exact-title lookups of the background apps. Found on 2026-11-16 by the second reading, plausible: any program can start the exe with a secret and a home folder of its own choosing. Left open on 2026-11-16 after reading how a title is made: 26 scripts of tests/scripts pin 64 whole titles ("title":"..." with its closing quote), each of which ", test run" at the end would change, and the title is more than a label: a second start of axStart, axClip, axHelp and of axHelp's conversation finds the running window by its exact title (BundleWindows.Titled), and titles are set in four kinds of place (AxKitForm.SetTitle, ConsoleForm, HotkeyForm and the windows' own UpdateTitle). So the words in the title mean either editing those 26 scripts or making a test run's windows look themselves up differently from the user's, which is the code the scripts are there to check. A way that changes no title is to be chosen first, for example the words in the window's accessible description or as the first thing a test run's window says.
