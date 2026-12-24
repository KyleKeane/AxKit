using System.Text;
using System.Text.RegularExpressions;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// Root rule 3 for the consent file in the two windows that write it most (road-to-6.1.md Stage 3, point 2): in
/// axChatCloud and axTask every write of an agreement (the folder's yes and its forgetting, full permission on and off,
/// an action of a list accepted) and every read of one that was moved off the window's thread stands inside a body that
/// runs on the pool: the work of axChatCloud's <c>OnConsentChain</c>, one chain whose own body is a <c>ContinueWith</c>
/// (in axChatCloud, the only place allowed), or in axTask a <c>Task.Run</c>, a <c>ContinueWith</c> or the work of the
/// item window's <c>RunWork</c>. A locked or slow consent file then freezes neither the window nor NVDA with it. The
/// places left on the window's thread are named below, each with why. The check reads the code of a line without its
/// comment and its strings (<see cref="WriteSites.CodeOf"/>), from the member's declaration to the call, and asks which
/// calls' parentheses are still open around it, the innermost first: a body handed back to the window's thread
/// (<c>Post</c>, <c>BeginInvoke</c>, <c>Invoke</c>, or an argument of a pool call other than its work, such as
/// <c>OnConsentChain</c>'s answer) is the window's thread, however deep inside a pool call it stands. Arguments are
/// told apart by their commas outside brackets; a generic type with a comma (<c>Func&lt;int, bool&gt;</c>) in an earlier
/// argument would miscount, and none is there. The same reading holds every other window and the shared window base
/// to the writes alone (<see cref="A_window_writes_the_consent_file_off_its_own_thread_or_is_named_with_why"/>).
/// </summary>
[Trait("Holds", "ui-thread")]
public sealed partial class ConsentOffThreadTests
{
    /// <summary>The calls that write the consent file, and the reads of it that were moved off the window's thread.</summary>
    [GeneratedRegex(@"\b(FolderTrust\.(Trust|Forget|IsTrusted)|FullPermission\.(Give|Withdraw|IsGiven)|ListActions\.(Accept|Accepted))\(")]
    private static partial Regex ConsentCall();

    /// <summary>A call one of whose arguments runs on the pool, as it stands just before its open parenthesis.</summary>
    [GeneratedRegex(@"(?<name>\bTask\.Run|\.ContinueWith|\bRunWork|\bOnConsentChain)(<[^<>()]*>)?\s*$")]
    private static partial Regex OffThread();

    /// <summary>A call whose argument runs on the window's thread, as it stands just before its open parenthesis.</summary>
    [GeneratedRegex(@"\b(Post|BeginInvoke|Invoke)\s*$")]
    private static partial Regex OnTheWindowsThread();

    /// <summary>
    /// The calls that stay on the window's thread, by file, member and call, with how many and why. Each is a read;
    /// no write is here.
    /// </summary>
    private static readonly (string File, string Member, string Call, int Count, string Why)[] LeftOnTheThread =
    [
        ("src/AxTask/TaskForm.Actions.cs", "StartRun", "ListActions.Accepted", 1,
            "the question \"Run <name>?\" is the first result of the user's key; shown after an await it would come by itself, with the chime and its keys held by time (AX-6.4), a change of what the user hears and of how the keys answer"),
        ("src/AxTask/TaskForm.Actions.cs", "StartTerminal", "ListActions.Accepted", 1,
            "the question \"Put <name> into axTerminal?\", for the same reason as StartRun's"),
        ("src/AxTask/TaskForm.Actions.cs", "WhenAccepted", "ListActions.Accepted", 1,
            "a run through axKit Tools: what it does belongs to the run's click, whose doors judge it and say their refusal at once; the user's own press reads in RunWork"),
    ];

    /// <summary>
    /// The calls of <see cref="ConsentCall"/> in <paramref name="lines"/>, each as its member, its call and the pool
    /// call whose work it stands in ("OnConsentChain", "RunWork", "Task.Run", ".ContinueWith"), or null on the window's thread.
    /// </summary>
    private static List<(string Member, string Call, string? Pool)> Placed(string[] lines) => Placed(lines, ConsentCall());

    /// <summary>
    /// Every write of the consent file a window's code can call: the file's own two, and each write of the pure code
    /// that ends in one of them (a folder's trust and its forgetting, full permission on and off, an action of a list
    /// accepted, the files of Claude's working folder accepted).
    /// </summary>
    [GeneratedRegex(@"\b(Consent\.(?:Record|Withdraw)|AiFolderCheck\.Accept|FolderTrust\.(?:Trust|Forget)|FullPermission\.(?:Give|Withdraw)|ListActions\.Accept)\(")]
    private static partial Regex ConsentWrite();

    /// <summary>The writes that stay on a window's thread, by file, member and call, each with why. One, and no second without the maintainer.</summary>
    private static readonly (string File, string Member, string Call, string Why)[] WritesLeftOnTheThread =
    [
        ("src/AxHelp/HelpForm.cs", "StartConversation", "FolderTrust.Trust",
            "once for Claude's working folder, at the first start of the conversation there: the conversation's window reads the trust as it starts, so the write is through before the start, and the start follows the hotkey in the same breath, which keeps this process's right to bring the window to the front; a wait in front of it could lose that right"),
    ];

    /// <summary><see cref="Placed(string[])"/> for the calls <paramref name="calls"/> finds, each named by its first group.</summary>
    private static List<(string Member, string Call, string? Pool)> Placed(string[] lines, Regex calls)
    {
        var found = new List<(string Member, string Call, string? Pool)>();
        for (var i = 0; i < lines.Length; i++)
        {
            foreach (Match call in calls.Matches(WriteSites.CodeOf(lines[i])))
            {
                var (member, start) = WriteSites.MemberAt(lines, i);
                var before = new StringBuilder();
                for (var j = start; j < i; j++)
                {
                    before.Append(WriteSites.CodeOf(lines[j])).Append('\n');
                }

                before.Append(WriteSites.CodeOf(lines[i])[..call.Index]);
                found.Add((member, call.Groups[1].Value, PoolAround(before.ToString())));
            }
        }

        return found;
    }

    /// <summary>The calls of <see cref="ConsentCall"/> in <paramref name="lines"/> that stand outside every body run on the pool, each as its member and its call.</summary>
    private static List<(string Member, string Call)> OnTheThread(string[] lines) =>
        [.. Placed(lines).Where(place => place.Pool is null).Select(place => (place.Member, place.Call))];

    /// <summary>
    /// The pool call whose work holds the end of <paramref name="code"/>, or null: the parentheses still open there,
    /// innermost first, until one decides. A pool call decides by the argument the end stands in (its work, the first
    /// argument, or the second of <c>RunWork</c>, is the pool; another of its arguments is the window's thread); a call
    /// of <see cref="OnTheWindowsThread"/> decides for the window's thread; any other call does not decide.
    /// </summary>
    private static string? PoolAround(string code)
    {
        var open = new Stack<int>();
        for (var i = 0; i < code.Length; i++)
        {
            if (code[i] == '(')
            {
                open.Push(i);
            }
            else if (code[i] == ')' && open.Count > 0)
            {
                open.Pop();
            }
        }

        foreach (var at in open)
        {
            var pool = OffThread().Match(code[..at]);
            if (pool.Success)
            {
                var name = pool.Groups["name"].Value;
                return ArgumentAt(code, at) == (name == "RunWork" ? 1 : 0) ? name : null;
            }

            if (OnTheWindowsThread().IsMatch(code[..at]))
            {
                return null;
            }
        }

        return null;
    }

    /// <summary>Which argument, from 0, the end of <paramref name="code"/> stands in, of the call whose parenthesis opens at <paramref name="at"/>.</summary>
    private static int ArgumentAt(string code, int at)
    {
        var depth = 0;
        var argument = 0;
        for (var i = at + 1; i < code.Length; i++)
        {
            switch (code[i])
            {
                case '(' or '[' or '{':
                    depth++;
                    break;
                case ')' or ']' or '}':
                    depth--;
                    break;
                case ',' when depth == 0:
                    argument++;
                    break;
            }
        }

        return argument;
    }

    /// <summary>A member's text from its declaration to the summary of the next member, an expression-bodied one included.</summary>
    private static string Declared(string text, string declaration)
    {
        var start = text.IndexOf(declaration, StringComparison.Ordinal);
        Assert.True(start >= 0, $"No member with {declaration} was found.");
        var end = text.IndexOf("\n    /// <summary>", start, StringComparison.Ordinal);
        return end < 0 ? text[start..] : text[start..end];
    }

    [Fact]
    public void The_consent_file_is_written_off_the_windows_thread_in_axChatCloud_and_axTask()
    {
        var root = SourceTexts.RepositoryRoot();
        var seen = new List<(string File, string Member, string Call)>();
        var unheld = new List<string>();
        var offTheChain = new List<string>();
        foreach (var folder in new[] { "src/AxChatCloud", "src/AxTask" })
        {
            foreach (var (file, lines) in WriteSites.Sources(root, folder))
            {
                var placed = Placed(lines);
                seen.AddRange(placed.Select(place => (file, place.Member, place.Call)));
                foreach (var group in placed.Where(place => place.Pool is null).GroupBy(place => (place.Member, place.Call)))
                {
                    var left = LeftOnTheThread.FirstOrDefault(entry => entry.File == file && entry.Member == group.Key.Member && entry.Call == group.Key.Call);
                    if (left.File is null || group.Count() > left.Count)
                    {
                        unheld.Add($"{file} {group.Key.Member}: {group.Key.Call}, {group.Count()} on the window's thread");
                    }
                }

                // axChatCloud's reads and writes of the file are links of its one chain, so that each comes after
                // every one the window asked for before it (a start's read after a forget, a question's read after a
                // withdrawal); a Task.Run of its own could overtake them.
                if (folder == "src/AxChatCloud")
                {
                    offTheChain.AddRange(placed.Where(place => place.Pool is not null and not "OnConsentChain").Select(place => $"{file} {place.Member}: {place.Call} in {place.Pool}"));
                }
            }
        }

        Assert.True(unheld.Count == 0, "Root rule 3: the consent file is read or written on the window's thread here. Run it in axChatCloud's OnConsentChain, or in axTask in a Task.Run, a ContinueWith or the item window's RunWork, or, for a read that cannot wait, name it in LeftOnTheThread with why:\n" + string.Join("\n", unheld));
        Assert.True(offTheChain.Count == 0, "axChatCloud reads and writes the consent file as links of OnConsentChain alone, in the order the window asked for them:\n" + string.Join("\n", offTheChain));

        // The places this check was written for are still where it looks, so that a rename cannot make it pass empty.
        Assert.Contains(("src/AxChatCloud/MainForm.Stream.cs", "AskStreamTrust", "FolderTrust.Trust"), seen);
        Assert.Contains(("src/AxChatCloud/MainForm.Stream.cs", "StartStream", "FolderTrust.IsTrusted"), seen);
        Assert.Contains(("src/AxChatCloud/MainForm.Stream.cs", "StartStream", "FullPermission.IsGiven"), seen);
        Assert.Contains(("src/AxChatCloud/MainForm.Stream.cs", "AllowedUnasked", "FullPermission.IsGiven"), seen);
        Assert.Contains(("src/AxChatCloud/MainForm.Stream.cs", "ForgetFolderTrust", "FolderTrust.Forget"), seen);
        Assert.Contains(("src/AxChatCloud/MainForm.Stream.cs", "GiveFullPermission", "FullPermission.Give"), seen);
        Assert.Contains(("src/AxChatCloud/MainForm.Stream.cs", "ToggleFullPermission", "FullPermission.Withdraw"), seen);
        Assert.Contains(("src/AxTask/TaskForm.Actions.cs", "AcceptAction", "ListActions.Accept"), seen);
        Assert.Empty(LeftOnTheThread.Where(entry => !seen.Contains((entry.File, entry.Member, entry.Call))).Select(entry => $"{entry.File} {entry.Member} {entry.Call} (listed, no such call there now)"));

        // WhenAccepted keeps two reads: the user's press in RunWork, and the one left on the thread, which is the run
        // through axKit Tools alone. One read for both would pass the count above with the user's press on the thread.
        Assert.Equal(2, seen.Count(place => place == ("src/AxTask/TaskForm.Actions.cs", "WhenAccepted", "ListActions.Accepted")));
        var actions = File.ReadAllText(Path.Combine(root, "src", "AxTask", "TaskForm.Actions.cs")).ReplaceLineEndings("\n");
        Assert.Contains("if (forToolCaller)\n        {\n            AcceptedOrAsked(action, mark, how, pressed, forToolCaller, ListActions.Accepted(AppPaths.ConsentFile, mark), act);\n            return;\n        }",
            SourceTexts.MemberOfText(actions, "private void WhenAccepted(ConfiguredAction action, string folder, string how, bool pressed, bool forToolCaller, Action act)"), StringComparison.Ordinal);

        // The two helpers a call may stand in run it on the pool themselves, and the chain answers a link whose work
        // throws with the caller's own failure value, posted as any answer is: a failing link loses no start or word.
        var stream = File.ReadAllText(Path.Combine(root, "src", "AxChatCloud", "MainForm.Stream.cs")).ReplaceLineEndings("\n");
        Assert.Matches(@"_consentWrites = _consentWrites\.ContinueWith\(_ =>\n\s*\{\n\s*T answer;\n\s*try\n\s*\{\n\s*answer = work\(\);\n\s*\}\n\s*catch \(Exception ex\)\n\s*\{\n[^\n]*\n\s*answer = failed;\n\s*\}\n\n\s*Post\(\(\) => done\(answer\)\);\n\s*\}, TaskScheduler\.Default\);",
            Declared(stream, "private void OnConsentChain<T>(Func<T> work, T failed, Action<T> done) =>"));

        // The link a start or a question waits on (the working music while it waits, SPEC.md FR-7.9) is that same
        // chain and nothing more: the music asked for first, the work and its failure value passed through unchanged,
        // the answer handled once, and the wait ended after it, however the handling ends. Running the work here, on
        // the window's thread, changing the answer or reordering the links fails this.
        Assert.Matches(@"^private void OnConsentChain<T>\(Func<T> work, T failed, Action<T> done, int wait\)\n\s*\{\n\s*UpdateMusic\(\);\n\s*OnConsentChain\(work, failed, answer =>\n\s*\{\n\s*try\n\s*\{\n\s*done\(answer\);\n\s*\}\n\s*finally\n\s*\{\n\s*if \(_consentWait\.End\(wait\)\)\n\s*\{\n\s*UpdateMusic\(\);\n\s*\}\n\s*\}\n\s*\}\);\n\s*\}\s*$",
            Declared(stream, "private void OnConsentChain<T>(Func<T> work, T failed, Action<T> done, int wait)"));

        // The music follows those waits: the console window's source of it is the program at work or a wait of the
        // window's own, and axChatCloud's own wait is its consent waits (the decision ConsentWaitTests holds, pure).
        Assert.Contains("\n    protected override bool WaitsOnItsOwnWork => _consentWait.Waiting;\n", stream, StringComparison.Ordinal);
        var console = File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", "ConsoleForm.cs")).ReplaceLineEndings("\n");
        Assert.Contains("\n    protected virtual bool WaitsOnItsOwnWork => false;\n", console, StringComparison.Ordinal);
        Assert.Contains("\n    protected sealed override bool SourceWorking => (ProcessRunning && Working) || WaitsOnItsOwnWork;\n", console, StringComparison.Ordinal);
        var work =SourceTexts.MemberOfText(File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", "ItemForm.Work.cs")).ReplaceLineEndings("\n"), "protected async Task<(bool Ran, T Result)> RunWork<T>(string what, Func<T> work)");
        Assert.Contains("return (true, await Task.Run(work));", work, StringComparison.Ordinal);
    }

    /// <summary>
    /// The shared window base and every other window (road-to-6.1.md Stage 3, point 2, its second part): a write of
    /// the consent file stands on a window's thread nowhere under <c>src</c> but where
    /// <see cref="WritesLeftOnTheThread"/> names it with why. The pure projects have no window's thread and are passed
    /// over. The reads of an agreement of AX-11.5 stay on the thread by the specification's own word (AX-11.5a: "as
    /// every agreement of AX-11.5 is read, a small local file"), each the first result of the user's key or part of a
    /// window's start; a write waits for the file's mutex for up to two seconds, which a window's thread is not to do.
    /// </summary>
    [Fact]
    public void A_window_writes_the_consent_file_off_its_own_thread_or_is_named_with_why()
    {
        var root = SourceTexts.RepositoryRoot();
        var seen = new List<(string File, string Member, string Call)>();
        var onTheThread = new List<(string File, string Member, string Call)>();
        foreach (var (file, lines) in WriteSites.Sources(root))
        {
            if (file.Split('/')[1].EndsWith(".Core", StringComparison.Ordinal))
            {
                continue;
            }

            foreach (var place in Placed(lines, ConsentWrite()))
            {
                seen.Add((file, place.Member, place.Call));
                if (place.Pool is null)
                {
                    onTheThread.Add((file, place.Member, place.Call));
                }
            }
        }

        var unheld = onTheThread.Where(place => !WritesLeftOnTheThread.Any(left => (left.File, left.Member, left.Call) == place)).Select(place => $"{place.File} {place.Member}: {place.Call}").ToList();
        Assert.True(unheld.Count == 0, "Root rule 3: the consent file is written on a window's thread here. Run the write in a Task.Run and go on when it comes back (ReportFlow.SendReports), or let the caller go on at once where the window keeps the agreement itself (AxKitForm.ConsentNotice):\n" + string.Join("\n", unheld));
        Assert.Empty(WritesLeftOnTheThread.Where(left => onTheThread.Count(place => place == (left.File, left.Member, left.Call)) != 1).Select(left => $"{left.File} {left.Member} {left.Call} (listed; not one such call on the thread there now)"));

        // The places this check was written for are still where it looks, so that a rename cannot make it pass empty.
        Assert.Contains(("src/AxKit.Forms/AxKitForm.Consent.cs", "ConsentNotice", "Consent.Record"), seen);
        Assert.Contains(("src/AxKit.Forms/ReportFlow.cs", "SendReports", "Consent.Withdraw"), seen);
        Assert.Contains(("src/AxKit.Forms/ReportFlow.cs", "SendReports", "Consent.Record"), seen);
        Assert.Contains(("src/AxKit.Forms/UpdateFlow.cs", "InstallUpdate", "Consent.Record"), seen);
        Assert.Contains(("src/AxHelp/HelpForm.cs", "AskAboutFiles", "AiFolderCheck.Accept"), seen);
        Assert.Contains(("src/AxChatCloud/MainForm.Stream.cs", "AskStreamTrust", "FolderTrust.Trust"), seen);
        Assert.Contains(("src/AxTask/TaskForm.Actions.cs", "AcceptAction", "ListActions.Accept"), seen);

        // What comes after each write, in its order. The reminder: the agreement counts for the window first, the
        // write is handed to the pool, and the caller goes on in the user's own moment, never after an await.
        var consent = File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", "AxKitForm.Consent.cs")).ReplaceLineEndings("\n");
        Assert.Matches(@"_agreed\.Add\(key \+ ""/"" \+ target\.Program \+ ""/"" \+ target\.Mark\);\n\s*Do\(\(\) => Task\.Run\(\(\) => Consent\.Record\(AppPaths\.ConsentFile, key, target\.Program, BundleInfo\.Version, DateTime\.Now, target\.Mark\)\)\);\n\s*go\(\);", consent);

        // The reports: the sending waits for the write, a yes the file did not take is said before it, and a window
        // that is gone sends nothing.
        var reports = SourceTexts.MemberOfText(File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", "ReportFlow.cs")).ReplaceLineEndings("\n"), "private void SendReports(Report saved)");
        var written = reports.IndexOf("var kept = await Task.Run(() =>", StringComparison.Ordinal);
        var gone = reports.IndexOf("if (_form.IsDisposed)", Math.Max(written, 0), StringComparison.Ordinal);
        var said = reports.IndexOf("_form.SettingsNotSaved(Consent.NotKept);", StringComparison.Ordinal);
        var sent = reports.IndexOf("SendSaved(saved);\n                }), IsDefault: true)", StringComparison.Ordinal);
        Assert.True(written >= 0 && gone > written && said > gone && sent > said, "the reports' yes is written on the pool, then the window is asked whether it is still there, then a yes not kept is said, then the report goes");

        // The update: the acceptance is written as the install's first step, with the progress notice up and the
        // update's items off (so that the notice follows the user's answer and no second install starts meanwhile),
        // and before the download, long before the install ends this program.
        var update = SourceTexts.MemberOfText(File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", "UpdateFlow.cs")).ReplaceLineEndings("\n"), "private async void InstallUpdate(ReleaseInfo release, bool restart)");
        var busy = update.IndexOf("SetUpdateBusy(true);", StringComparison.Ordinal);
        var notice = update.IndexOf("_form.ShowNotice(new Notice($\"Updating to axKit {version}\"", StringComparison.Ordinal);
        var accepted = update.IndexOf("await Task.Run(() => Consent.Record(AppPaths.ConsentFile, Consent.UpdateApp, $\"axKit {version}\", BundleInfo.Version, DateTime.Now));", StringComparison.Ordinal);
        var download = update.IndexOf("await Updater.DownloadAsync(", StringComparison.Ordinal);
        Assert.True(busy >= 0 && notice > busy && accepted > notice && download > accepted, "the update's acceptance is written on the pool after the items are off and the progress notice is up, and before the download");
    }

    [Fact]
    public void A_planted_write_of_the_shared_base_on_the_windows_thread_is_found()
    {
        string[] planted =
        [
            "public abstract partial class AxKitForm",
            "{",
            "    private void OnTheThread(string key)",
            "    {",
            "        Consent.Record(AppPaths.ConsentFile, key, \"x\", \"1\", DateTime.Now);",
            "        Do(async () =>",
            "        {",
            "            await Task.Run(() => 1);",
            "            Consent.Withdraw(AppPaths.ConsentFile, key, \"x\");",
            "        });",
            "    }",
            "",
            "    private void OffTheThread(string key)",
            "    {",
            "        Do(() => Task.Run(() => Consent.Record(AppPaths.ConsentFile, key, \"x\", \"1\", DateTime.Now)));",
            "        Do(async () =>",
            "        {",
            "            var kept = await Task.Run(() =>",
            "            {",
            "                Consent.Withdraw(AppPaths.ConsentFile, key, \"x\");",
            "                return AiFolderCheck.Accept(key, AppPaths.ConsentFile, key, [], \"1\", DateTime.Now);",
            "            });",
            "        });",
            "    }",
            "}",
        ];

        var placed = Placed(planted, ConsentWrite());
        var expected = new List<(string Member, string Call)> { ("OnTheThread", "Consent.Record"), ("OnTheThread", "Consent.Withdraw") };
        Assert.Equal(expected, placed.Where(place => place.Pool is null).Select(place => (place.Member, place.Call)).ToList());
        Assert.Equal(3, placed.Count(place => place.Pool == "Task.Run"));
    }

    [Fact]
    public void A_yes_or_an_acceptance_coming_back_from_the_file_acts_only_while_it_still_stands()
    {
        var root = SourceTexts.RepositoryRoot();
        var stream = File.ReadAllText(Path.Combine(root, "src", "AxChatCloud", "MainForm.Stream.cs")).ReplaceLineEndings("\n");

        // SM-7.1: the folder's yes waits in a field while the file is written; Forget this folder's trust, a stop,
        // another start and the interrupt take it back, and its return starts nothing unless the field still holds it.
        Assert.Contains("_yesWaiting = null;", SourceTexts.MemberOfText(stream, "private void StartStream(string claude)"), StringComparison.Ordinal);
        Assert.Contains("_yesWaiting = null;", SourceTexts.MemberOfText(stream, "private void StopStream(bool terminateAtOnce)"), StringComparison.Ordinal);
        // The interrupt with no Claude Code up, and Forget this folder's trust while none runs, end a start under way
        // as a stop does (its ticket moved): after the sign-in's check or the older conversation's read, nothing
        // starts, so that the interrupt's "Claude stopped" is true and no Claude Code starts in a folder just forgotten.
        Assert.Matches(@"if \(_stream is not \{ \} host\)\n        \{\n(            //[^\n]*\n)*            _yesWaiting = null;\n            _unsavedYesWhileReading = false;\n            _streamStarts\+\+;\n            Refuse\(ClaudeStopped\);\n            return;\n        \}",
            SourceTexts.MemberOfText(stream, "private void StreamInterrupt()"));
        var forget = SourceTexts.MemberOfText(stream, "private void ForgetFolderTrust()");
        Assert.Contains("var carried = _unsavedYes || _unsavedYesWhileReading || _resuming is { UnsavedYes: true } || _yesWaiting is not null;", forget, StringComparison.Ordinal);
        Assert.True(forget.IndexOf("_yesWaiting = null;", StringComparison.Ordinal) > forget.IndexOf("var carried = ", StringComparison.Ordinal), "Forget takes the waiting yes back after it counted it");
        Assert.Matches(@"_yesWaiting = null;\n(        //[^\n]*\n)*        if \(!ProcessRunning\)\n        \{\n            _streamStarts\+\+;\n        \}", forget);
        // FR-14.7: a full permission whose write, or a start's reading, was asked before the forget comes back on just
        // before the forget's own answer; the forget, the later word, switches the window's copy off first thing as it
        // comes back, so that the menu's check and the status bar never say full permission on after a forget.
        Assert.Matches(@"\}, \(Trusted: true, Forgotten: false, Full: hadFull, FullKept: hadFull\), done =>\n        \{\n(            //[^\n]*\n)*            if \(FullPermissionOn && string\.Equals\(_folder, folder, StringComparison\.Ordinal\)\)\n            \{\n                SetFullPermission\(null\);\n            \}\n", forget);
        // Every step of a start that waits checks the ticket, a running Claude Code and the close when it comes back,
        // so the ticket moved by a stop, the interrupt or Forget ends it at whichever step it is.
        Assert.Contains("if (reading != _streamStarts || ProcessRunning || _windowCloses)", stream, StringComparison.Ordinal);
        Assert.Contains("if (asking != _streamStarts || ProcessRunning || _windowCloses)", stream, StringComparison.Ordinal);
        Assert.Contains("if (asking == _streamStarts && !ProcessRunning && !_windowCloses)", stream, StringComparison.Ordinal);
        Assert.Contains("if (start == _streamStarts && !ProcessRunning && !_windowCloses)", stream, StringComparison.Ordinal);
        Assert.Contains("if (start != _streamStarts || ProcessRunning || _windowCloses)", stream, StringComparison.Ordinal);
        Assert.Single(Regex.Matches(stream, @"\b_yesWaiting = yes;"));

        var trust = Declared(stream, "private void AskStreamTrust(string folder) =>");
        var waits = trust.IndexOf("_yesWaiting = yes;", StringComparison.Ordinal);
        var live = trust.IndexOf("var live = _yesWaiting == yes && yes == _streamStarts && !ProcessRunning && !_windowCloses && string.Equals(_folder, folder, StringComparison.Ordinal);", StringComparison.Ordinal);
        var over = trust.IndexOf("if (!live)\n                    {\n                        return;\n                    }", StringComparison.Ordinal);
        var notKept = trust.IndexOf("SettingsNotSaved(Consent.NotKept);", StringComparison.Ordinal);
        var start = trust.IndexOf("StartClaude();", StringComparison.Ordinal);
        Assert.True(waits >= 0 && waits < trust.IndexOf("OnConsentChain(", StringComparison.Ordinal), "the yes waits in its field before the write is asked");
        Assert.True(live > waits && over > live, "the write's return checks that the yes still waits, its start is still the one, and the window and folder are the same");
        Assert.True(notKept > over && start > notKept, "a yes the file did not take is said only when its start goes on");

        // A start reads the file on the chain, after every write asked before it; a read that fails asks the question.
        Assert.Contains("}, (Given: false, Full: false), read =>", SourceTexts.MemberOfText(stream, "private void StartStream(string claude)"), StringComparison.Ordinal);
        Assert.Contains("}, (Trusted: true, Forgotten: false, Full: hadFull, FullKept: hadFull), done =>", forget, StringComparison.Ordinal);

        // axTask: the acceptance written for good compares the list and the items shown again when the write comes
        // back, as WhenAccepted does after its read; both buttons and the second press go through it.
        var actions = File.ReadAllText(Path.Combine(root, "src", "AxTask", "TaskForm.Actions.cs")).ReplaceLineEndings("\n");
        var accept = Declared(actions, "private void AcceptAction(string mark, string name, Action then) => Do(async () =>");
        Assert.Contains("var list = _folder;\n        var shown = McpTarget().Identity;\n        var (ran, kept) = await RunWork(", accept, StringComparison.Ordinal);
        // Shown no longer (an add through axKit Tools that selected its new item, a key of the user's): nothing is done,
        // and it is said, with whether the acceptance was kept, never in silence.
        Assert.Contains("if (!ran || IsDisposed)\n        {\n            return;\n        }\n\n        if (_folder != list || McpTarget().Identity != shown)\n        {\n            Announce(ActionNotDone(name, kept), false);\n            return;\n        }\n\n        if (!kept)", accept, StringComparison.Ordinal);
        Assert.Equal(3, Regex.Matches(actions, @"\bAcceptAction\(mark, action\.Name, ").Count);
        // The user's press whose read came back to a window that no longer shows what it was asked on says so too.
        var when = SourceTexts.MemberOfText(actions, "private void WhenAccepted(ConfiguredAction action, string folder, string how, bool pressed, bool forToolCaller, Action act)");
        Assert.Matches(@"if \(!read\.Same \|\| _folder != list \|\| McpTarget\(\)\.Identity != shown\)\n            \{\n(                //[^\n]*\n)*                Announce\(ActionNotDone\(action\.Name, accepted: false\), false\);\n                return;\n            \}", when);
        Assert.Single(Regex.Matches(actions, @"\bListActions\.Accept\("));
        // A run or a terminal action reads the file on the window's thread and never asks RunWork, so each refuses
        // first thing while an acceptance is read or written (TK-7a.3: "Working…", and the press counts for nothing):
        // else a second key during the write would ask again, or hand the command to axTerminal twice.
        foreach (var starter in new[] { "StartRun", "StartTerminal" })
        {
            var member = SourceTexts.MemberOfText(actions, $"private void {starter}(ConfiguredAction action, ItemFile item, string folder, ActionContext context, bool forToolCaller)");
            var refuses = member.IndexOf("if (RefusedWhileWorking())\n        {\n            return;\n        }", StringComparison.Ordinal);
            var fills = member.IndexOf("ActionValues.", StringComparison.Ordinal);
            Assert.True(refuses >= 0 && fills > refuses, $"{starter} refuses while work runs before it fills or reads anything");
        }
    }

    [Fact]
    public void A_planted_write_on_the_windows_thread_is_found()
    {
        string[] planted =
        [
            "public sealed partial class MainForm",
            "{",
            "    private void OnTheThread(string folder)",
            "    {",
            "        // FolderTrust.Trust(AppPaths.ConsentFile, folder) in a comment is no call.",
            "        var kept = FolderTrust.Trust(AppPaths.ConsentFile, folder, \"1\", DateTime.Now);",
            "        Post(() => FullPermission.Withdraw(AppPaths.ConsentFile, folder));",
            "        Announce($\"{(kept ? \"(\" : \")\")}\", true);",
            "        ListActions.Accept(AppPaths.ConsentFile, folder, \"1\", DateTime.Now);",
            "    }",
            "",
            "    private void InACallback(string folder)",
            "    {",
            "        Task.Run(() =>",
            "        {",
            "            Post(() => FolderTrust.Forget(AppPaths.ConsentFile, folder));",
            "        });",
            "        OnConsentChain(() => 1, 0, done =>",
            "        {",
            "            FullPermission.Give(AppPaths.ConsentFile, folder, \"1\", DateTime.Now);",
            "        });",
            "        Do(async () => await RunWork(ListActions.Accepted(AppPaths.ConsentFile, folder) ? ReadingState : ReadingState, () => 1));",
            "    }",
            "",
            "    private void OffTheThread(string folder)",
            "    {",
            "        Task.Run(() =>",
            "        {",
            "            var given = FullPermission.IsGiven(AppPaths.ConsentFile, folder);",
            "            Post(() => Said(given));",
            "        });",
            "        OnConsentChain(() => FolderTrust.Forget(AppPaths.ConsentFile, folder), false, forgotten => Said(forgotten));",
            "        OnConsentChain(() =>",
            "        {",
            "            var trusted = FolderTrust.IsTrusted(AppPaths.ConsentFile, folder);",
            "            return (Trusted: trusted, Full: FullPermission.IsGiven(AppPaths.ConsentFile, folder));",
            "        }, (Trusted: false, Full: false), read => Said(read.Trusted));",
            "        Do(async () => Said((await RunWork(ReadingState, () => ListActions.Accepted(AppPaths.ConsentFile, folder))).Result));",
            "        _consentWrites = _consentWrites.ContinueWith(_ => FullPermission.Give(AppPaths.ConsentFile, folder, \"1\", DateTime.Now), TaskScheduler.Default);",
            "    }",
            "}",
        ];

        var expected = new List<(string Member, string Call)>
        {
            ("OnTheThread", "FolderTrust.Trust"),
            ("OnTheThread", "FullPermission.Withdraw"),
            ("OnTheThread", "ListActions.Accept"),
            ("InACallback", "FolderTrust.Forget"),
            ("InACallback", "FullPermission.Give"),
            ("InACallback", "ListActions.Accepted"),
        };
        Assert.Equal(expected, OnTheThread(planted));

        // In axChatCloud a body on the pool that is not a link of the chain is found as such.
        var offTheChain = new List<(string Member, string Call, string? Pool)>
        {
            ("OffTheThread", "FullPermission.IsGiven", "Task.Run"),
            ("OffTheThread", "ListActions.Accepted", "RunWork"),
            ("OffTheThread", "FullPermission.Give", ".ContinueWith"),
        };
        Assert.Equal(offTheChain, Placed(planted).Where(place => place.Pool is not null and not "OnConsentChain").ToList());
    }
}
