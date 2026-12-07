using AxKit.Core;

namespace AxAutomate.Core;

/// <summary>What one <c>run</c> step's command line opens (<see cref="SensitiveSteps.ReadCommandLine"/>): the sensitive apps, each once, and how many texts were read for it, the command line and each written file once.</summary>
public sealed record CommandReading(IReadOnlyList<App> Apps, int Texts);

/// <summary>
/// No step of a workflow run from axAutomate's window reaches a sensitive app's window (SPEC.md AU-6b.10; the
/// maintainer's rule: "Until the launcher is built, no workflow opens a sensitive app's door"). The sensitive apps are
/// the ones the list given marks (<see cref="App.Sensitive"/>; the callers pass <see cref="Dispatch.Apps"/>), and the
/// names and verbs apps had before come from the former table given (the callers pass <see cref="Dispatch.Former"/>):
/// nothing here is a list of its own. Pure: the lines are read, and nothing is asked of a window, a process or a file.
///
/// The rule has two holds. The first is this reading, before a run's first step (<see cref="Opened"/>): it reads the
/// <c>file</c>, <c>start</c>, <c>launch</c> and <c>run</c> lines and catches the plain spellings and those its tests
/// hold: a <c>start</c> or <c>launch</c> whose first word is a sensitive app's verb or a file of a sensitive app's kind
/// (a <c>.kdbx</c> is axPass's), and a <c>run</c> step whose command line names a sensitive app's console command
/// (<c>axpass</c>) or this program (<c>AxKit.exe</c>, <c>axkit</c>) followed by such a verb or file, with the text of
/// each file a <c>file</c> step wrote whose name the command line holds. It does not catch every spelling: a <c>run</c>
/// step hands its text to cmd.exe (a variable, an encoded command, another program's name), a key or a command opens an
/// app no line names, and in the Store's copy a bare <c>start</c> can follow the window's own entry. Then the steps
/// before run, and the second hold is what keeps the rule: at run time the one place that makes a window the run's
/// (<c>Run.Bind</c>) asks <see cref="OfWindow"/> of the window's app, named in its channel's first answer, and a
/// sensitive window is ended before any step reaches it; a <c>start</c> or <c>launch</c> asks <see cref="OfStart"/>
/// before its process starts. What a program the workflow starts opens (a <c>run</c> step's command line, a command
/// typed into the run's axTerminal, an axAutomate inside the run) is outside both holds and takes no step of the run.
/// The command line's check runs hold neither: they play the sensitive apps' own scripts, which open the door as a
/// user does.
/// </summary>
public static class SensitiveSteps
{
    /// <summary>The start of the refusal before a run, which axAutomate's window says before <see cref="Why"/>.</summary>
    public const string CannotRun = "This workflow cannot run: ";

    /// <summary>The start of the refusal at run time, at the step that would use a sensitive app's window (<see cref="Stops"/>).</summary>
    public const string StopsHere = "This workflow stops here: ";

    /// <summary>The last sentence of every refusal of a sensitive app.</summary>
    private const string NotYet = "Workflows cannot use sensitive apps yet.";

    /// <summary>A window of a run that does not name an app of the bundle in its channel's first answer: refused at run time, since its app cannot be told (<see cref="OfWindow"/>).</summary>
    public const string UnnamedWindow = StopsHere + "this step reaches a window that does not say which app it is.";

    /// <summary>
    /// Why a workflow that opens the sensitive apps named cannot run, after <see cref="CannotRun"/>: one sentence per
    /// app, in the order given, each app once, then the rule. "it opens axPass, a sensitive app. Workflows cannot use
    /// sensitive apps yet."; with a second app, "It also opens axClip, a sensitive app." between them.
    /// </summary>
    public static string Why(IReadOnlyList<string> names)
    {
        var sentences = names.Distinct(StringComparer.OrdinalIgnoreCase)
            .Select((name, index) => index == 0 ? $"it opens {name}, a sensitive app." : $"It also opens {name}, a sensitive app.");
        return string.Join(" ", sentences) + " " + NotYet;
    }

    /// <summary>The whole refusal before a run: <see cref="CannotRun"/> and <see cref="Why"/>.</summary>
    public static string Refusal(IReadOnlyList<string> names) => CannotRun + Why(names);

    /// <summary>The refusal at run time, at the step that would use the app's window: "This workflow stops here: this step uses axPass, a sensitive app. Workflows cannot use sensitive apps yet."</summary>
    public static string Stops(string name) => $"{StopsHere}this step uses {name}, a sensitive app. {NotYet}";

    /// <summary>
    /// At run time, why a window whose channel named <paramref name="app"/> may not be the run's: <see cref="Stops"/>
    /// for a sensitive app, <see cref="UnnamedWindow"/> for a name that is no app's of the list (an empty one among
    /// them; a name the app had before counts as the app's); null for a standard app.
    /// </summary>
    public static string? OfWindow(string app, IReadOnlyList<App> apps, IReadOnlyList<FormerApp> formers)
    {
        var named = apps.FirstOrDefault(candidate => string.Equals(candidate.Name, app, StringComparison.OrdinalIgnoreCase))
            ?? formers.Where(former => string.Equals(former.Name, app, StringComparison.OrdinalIgnoreCase))
                .Select(former => apps.FirstOrDefault(candidate => candidate.Verb == former.Now))
                .FirstOrDefault(candidate => candidate is not null);
        return named is null ? UnnamedWindow : named.Sensitive ? Stops(named.Name) : null;
    }

    /// <summary>At run time, why a <c>start</c> or <c>launch</c> with these arguments may not start its process (<see cref="OfArguments"/>): <see cref="Stops"/>, or null.</summary>
    public static string? OfStart(string arguments, IReadOnlyList<App> apps, IReadOnlyList<FormerApp> formers) =>
        OfArguments(arguments, apps, formers) is { } app ? Stops(app.Name) : null;

    /// <summary>
    /// Every line that opens a sensitive app of <paramref name="apps"/>, by its index in <paramref name="lines"/>, with
    /// the app; a line that opens two is given twice. The lines as the engine plays them (<see cref="ScriptLines"/>:
    /// <c>{temp}</c> left as it is, <c>\uXXXX</c> escapes filled in here, every <c>iffound</c> in front taken away).
    /// Empty when none does.
    /// </summary>
    public static IReadOnlyList<(int Line, App App)> Opened(IReadOnlyList<string> lines, IReadOnlyList<App> apps, IReadOnlyList<FormerApp> formers)
    {
        var found = new List<(int, App)>();
        var files = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < lines.Count; i++)
        {
            var line = ScriptLines.Filled(lines[i], "{temp}").Trim();
            while (line.StartsWith("iffound", StringComparison.Ordinal) && (line.Length == 7 || char.IsWhiteSpace(line[7])))
            {
                line = line[7..].TrimStart();
            }

            var space = line.IndexOfAny([' ', '\t']);
            var verb = space < 0 ? line : line[..space];
            var rest = space < 0 ? string.Empty : line[(space + 1)..];
            switch (verb)
            {
                case "file":
                    // The path as Run.Step reads it: to the first space, or in quotes; the text after it.
                    var quoted = rest.StartsWith('"') && rest.IndexOf('"', 1) > 0;
                    var at = quoted ? rest.IndexOf('"', 1) + 1 : rest.IndexOf(' ');
                    var name = quoted ? rest[1..(at - 1)] : at < 0 ? rest : rest[..at];
                    var text = at < 0 || at >= rest.Length ? string.Empty : rest[(at + 1)..];
                    if (Path.GetFileName(name) is { Length: > 0 } fileName)
                    {
                        files[fileName] = text.Replace("\\n", "\n");
                    }

                    break;
                case "start" or "launch":
                    if (OfArguments(rest, apps, formers) is { } started)
                    {
                        found.Add((i, started));
                    }

                    break;
                case "run":
                    found.AddRange(ReadCommandLine(rest, apps, formers, files).Apps.Select(app => (i, app)));
                    break;
            }
        }

        return found;
    }

    /// <summary>
    /// The sensitive app a <c>start</c> or <c>launch</c> with these arguments opens, as <c>Dispatch.Decide</c> reads
    /// them (the words as Windows splits a command line): the app of a first word that is a verb, a present one or one
    /// it had before, in any case; or, for a first word that is no verb, the sensitive app whose file types hold its
    /// extension. Null for a standard app, an option, or no arguments (axChatCloud).
    /// </summary>
    public static App? OfArguments(string arguments, IReadOnlyList<App> apps, IReadOnlyList<FormerApp> formers) =>
        Words(arguments) is [var first, ..] ? OfFirstWord(first, apps, formers) : null;

    /// <summary>The sensitive app a first argument of this program names (<see cref="OfArguments"/>), or null.</summary>
    private static App? OfFirstWord(string word, IReadOnlyList<App> apps, IReadOnlyList<FormerApp> formers)
    {
        if (word.StartsWith("--", StringComparison.Ordinal))
        {
            return null;
        }

        if (OfVerb(word, apps, formers) is { } named)
        {
            return named.Sensitive ? named : null;
        }

        var extension = Path.GetExtension(word);
        return extension.Length == 0
            ? null
            : apps.FirstOrDefault(app => app.Sensitive
                && (app.OpenWith.Contains(extension, StringComparer.OrdinalIgnoreCase) || app.Types.Contains(extension, StringComparer.OrdinalIgnoreCase)));
    }

    /// <summary>The app of <paramref name="apps"/> with the verb, or the one a former verb names now, in any case; null for no app's.</summary>
    private static App? OfVerb(string word, IReadOnlyList<App> apps, IReadOnlyList<FormerApp> formers) =>
        apps.FirstOrDefault(app => string.Equals(app.Verb, word, StringComparison.OrdinalIgnoreCase))
        ?? formers.Where(former => string.Equals(former.Verb, word, StringComparison.OrdinalIgnoreCase))
            .Select(former => apps.FirstOrDefault(app => app.Verb == former.Now))
            .FirstOrDefault(app => app is not null);

    /// <summary>The extensions a word naming a program may carry: none, or a program's or a batch file's.</summary>
    private static readonly string[] ProgramExtensions = ["", ".exe", ".cmd", ".bat", ".com"];

    /// <summary>The characters a <c>run</c> line's words are split at: white space, cmd.exe's and PowerShell's operators, and the quotes.</summary>
    private static readonly char[] Separators = [' ', '\t', '\r', '\n', '"', '\'', '`', '&', '|', '(', ')', '<', '>', ';', ',', '='];

    /// <summary>
    /// The sensitive apps a <c>run</c> step's command line opens, each once: a word that is a sensitive app's console
    /// command (its name, or a name it had before, as <c>axpass</c> or <c>axPass.exe</c>), and a word that is this
    /// program (<see cref="Dispatch.Bundle"/>, <c>AxKit.exe</c>) with a next word that names a sensitive app as its
    /// first argument does. The carets are taken away and the words read twice: split at white space, the quotes and
    /// cmd.exe's and PowerShell's operators, and again with the quotes taken away as the carets are, since cmd.exe and
    /// a program join what quotes inside a word split (<c>p"a"ss</c>); what either reading finds counts. The text of
    /// each file the workflow wrote (<paramref name="files"/>, by file name) whose name the command line or a text read
    /// for it holds is read too, each file once.
    /// </summary>
    public static CommandReading ReadCommandLine(string commandLine, IReadOnlyList<App> apps, IReadOnlyList<FormerApp> formers, IReadOnlyDictionary<string, string> files)
    {
        var found = new List<App>();
        var read = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var texts = new Queue<string>();
        texts.Enqueue(commandLine);
        var count = 0;
        while (texts.TryDequeue(out var text))
        {
            count++;
            var bare = text.Replace("^", string.Empty);
            found.AddRange(OfWords(bare.Split(Separators, StringSplitOptions.RemoveEmptyEntries), apps, formers));
            found.AddRange(OfWords(bare.Replace("\"", string.Empty).Replace("'", string.Empty).Split(Separators, StringSplitOptions.RemoveEmptyEntries), apps, formers));
            foreach (var (fileName, fileText) in files)
            {
                if (!read.Contains(fileName) && text.Contains(fileName, StringComparison.OrdinalIgnoreCase))
                {
                    read.Add(fileName);
                    texts.Enqueue(fileText);
                }
            }
        }

        return new CommandReading([.. found.Distinct()], count);
    }

    /// <summary>The sensitive apps one split of a command line's words names (<see cref="ReadCommandLine"/>).</summary>
    private static IEnumerable<App> OfWords(IReadOnlyList<string> split, IReadOnlyList<App> apps, IReadOnlyList<FormerApp> formers)
    {
        var words = split.Select(word => word.Trim('@')).Where(word => word.Length > 0).ToList();
        for (var i = 0; i < words.Count; i++)
        {
            if (!ProgramExtensions.Contains(Path.GetExtension(words[i]), StringComparer.OrdinalIgnoreCase))
            {
                continue;
            }

            var name = Path.GetFileNameWithoutExtension(words[i]);
            if (apps.FirstOrDefault(app => app.Sensitive && CommandsOf(app, formers).Contains(name, StringComparer.OrdinalIgnoreCase)) is { } command)
            {
                yield return command;
            }

            if (string.Equals(name, Dispatch.Bundle, StringComparison.OrdinalIgnoreCase) && i + 1 < words.Count && OfFirstWord(words[i + 1], apps, formers) is { } started)
            {
                yield return started;
            }
        }
    }

    /// <summary>The console commands of an app: its name, and every name it had before.</summary>
    private static IEnumerable<string> CommandsOf(App app, IReadOnlyList<FormerApp> formers) =>
        [app.Name, .. formers.Where(former => former.Now == app.Verb).Select(former => former.Name)];

    /// <summary>A command line's words as Windows splits them: a space or a tab outside quotes separates, the quotes are taken away.</summary>
    private static List<string> Words(string text)
    {
        var words = new List<string>();
        var word = new System.Text.StringBuilder();
        var quoted = false;
        var any = false;
        foreach (var c in text)
        {
            if (c == '"')
            {
                quoted = !quoted;
                any = true;
            }
            else if ((c == ' ' || c == '\t') && !quoted)
            {
                if (any)
                {
                    words.Add(word.ToString());
                }

                word.Clear();
                any = false;
            }
            else
            {
                word.Append(c);
                any = true;
            }
        }

        if (any)
        {
            words.Add(word.ToString());
        }

        return words;
    }
}
