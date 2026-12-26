namespace AxAutomate;

/// <summary>
/// The command line of a run, read once (docs/axKit/user-workflows.md section 6.4):
/// <c>AxAutomate &lt;script or folder&gt; (--exe &lt;AxKit.exe&gt; | --build) [--report &lt;file.md&gt;] [--keep]
/// [--nvda] [--repository &lt;folder&gt;] [--inventory check|write|rewrite|off] [--record [--record-file &lt;file&gt;]] [--live] [--no-replay]</c>.
/// <paramref name="Repository"/> is the folder named by <c>--repository</c>, else the one above the program that holds
/// <c>AxKit.sln</c> (<see cref="FindRepository"/>), else null: without one the command inventory is off.
/// <paramref name="Inventory"/> is one of <see cref="Check"/> (the default), <see cref="Write"/>,
/// <see cref="Rewrite"/> and <see cref="Off"/>. <paramref name="Record"/>: the run enters its sections into the
/// workflow record (RecordRun, WF-6), which needs a repository.
/// The command line's other form, <c>AxAutomate --reference [--check] [--repository &lt;folder&gt;]</c>, plays nothing
/// and is read by <see cref="ReadReference"/>.
/// </summary>
internal sealed record RunOptions(string Target, string? Exe, bool Build, string? Report, bool Keep, bool Nvda, string? Repository, string Inventory, bool Record)
{
    /// <summary>
    /// The option that lets a run play live scripts (docs/axKit/automation.md): the ones whose <c># Needs:</c> line
    /// names Claude Code signed in, the network or GitHub (<c>ScriptReader.IsLive</c>), which start the real Claude
    /// Code on the user's account or ask a server. Without it a folder's run leaves them out and says how many
    /// (otherwise a run of a whole folder, meant as a check of the windows, would start Claude Code for every live
    /// script of axChatCloud), and a live script named by its own file is not started (otherwise an agent that names
    /// one by its file would start Claude Code).
    /// </summary>
    public const string LiveOption = "--live";

    /// <summary>Whether <see cref="LiveOption"/> was given.</summary>
    public bool Live { get; init; }

    /// <summary>
    /// The file of <c>--record-file</c>, full: under <c>--record</c> the run enters its sections there in place of the
    /// repository's record (a run of a snapshot, whose record is brought into the checkout's afterwards, WF-6.8); null
    /// without it.
    /// </summary>
    public string? RecordFile { get; init; }

    /// <summary>
    /// Whether <c>--no-replay</c> (<see cref="AxAutomate.Core.PlayedAgain.Option"/>) was given: a script that failed is
    /// not played once more alone after the run's last script.
    /// </summary>
    public bool NoReplay { get; init; }

    public const string Check = "check";
    public const string Write = "write";
    public const string Rewrite = "rewrite";
    public const string Off = "off";

    /// <summary>The first word of the reference's form: the workflow pages written, or checked (ReferenceRun, WF-7.1).</summary>
    public const string ReferenceOption = "--reference";

    /// <summary>
    /// The options of a command line, or why it cannot run: an option not known, one without its value, an inventory
    /// mode not known, a repository without <c>AxKit.sln</c>, and a writing inventory or <c>--record</c> without a
    /// repository. Every refusal ends the run with exit code 2.
    /// </summary>
    public static (RunOptions? Options, string Refusal) Read(IReadOnlyList<string> args)
    {
        if (args[0].StartsWith("--", StringComparison.Ordinal))
        {
            return (null, $"Name the script or folder first, then the options: {args[0]} came first.");
        }

        string? exe = null;
        string? report = null;
        string? repository = null;
        string? recordFile = null;
        var keep = false;
        var build = false;
        var nvda = false;
        var record = false;
        var live = false;
        var noReplay = false;
        var inventory = Check;
        for (var i = 1; i < args.Count; i++)
        {
            var option = args[i];
            if (option is "--exe" or "--report" or "--repository" or "--inventory" or "--record-file" && i + 1 >= args.Count)
            {
                return (null, $"{option} needs a value.");
            }

            switch (option)
            {
                case "--exe": exe = args[++i]; break;
                case "--build": build = true; break;
                case "--report": report = args[++i]; break;
                case "--keep": keep = true; break;
                case "--nvda": nvda = true; break;
                case "--record": record = true; break;
                case LiveOption: live = true; break;
                case AxAutomate.Core.PlayedAgain.Option: noReplay = true; break;
                case "--repository": repository = args[++i]; break;
                case "--record-file": recordFile = Path.GetFullPath(args[++i]); break;
                case "--inventory":
                    inventory = args[++i];
                    if (inventory is not (Check or Write or Rewrite or Off))
                    {
                        return (null, $"--inventory takes check, write, rewrite or off, not {inventory}.");
                    }

                    break;
                case ReferenceOption or "--check":
                    return (null, $"{option} goes with the form that writes the workflow pages and plays nothing: AxAutomate {ReferenceOption} [--check] [--repository <folder>].");
                default:
                    return (null, $"Unknown option: {option}.");
            }
        }

        if (repository is not null)
        {
            repository = Path.GetFullPath(repository);
            if (!File.Exists(Path.Combine(repository, "AxKit.sln")))
            {
                return (null, $"--repository names a folder without AxKit.sln: {repository}.");
            }
        }

        repository ??= FindRepository();
        if (repository is null && inventory is Write or Rewrite)
        {
            return (null, $"--inventory {inventory} writes the repository's docs/axKit/window-commands.json, and this program is not in a repository: name it with --repository.");
        }

        if (record && repository is null)
        {
            return (null, "--record writes the repository's docs/axKit/workflow-record.json, and this program is not in a repository: name it with --repository.");
        }

        if (recordFile is not null && !record)
        {
            return (null, "--record-file names the file a recorded run writes: it goes with --record.");
        }

        return (new RunOptions(args[0], exe, build, report, keep, nvda, repository, inventory, record) { Live = live, NoReplay = noReplay, RecordFile = recordFile }, string.Empty);
    }

    /// <summary>The first word of the form that brings a snapshot's record into the checkout's (RecordRun.Bring, WF-6.8).</summary>
    public const string BringRecordOption = "--bring-record";

    /// <summary>
    /// The bringing form read: <c>AxAutomate --bring-record &lt;file&gt; [--into &lt;file&gt;] [--repository
    /// &lt;folder&gt;]</c>. The file a run wrote under <c>--record-file</c>; the record it is brought into, by default
    /// the repository's; the repository, whose scripts and history decide, read as the reference's form reads it
    /// (<see cref="ReadReference"/>). Null with why it cannot run: no file named, an option not known or without its
    /// value, a repository without <c>AxKit.sln</c>, none found; every refusal ends the run with exit code 2.
    /// </summary>
    public static (string? Played, string? Into, string? Repository, string Refusal) ReadBring(IReadOnlyList<string> args)
    {
        if (args.Count < 2 || args[1].StartsWith("--", StringComparison.Ordinal))
        {
            return (null, null, null, $"{BringRecordOption} needs the file the run wrote, first: {BringRecordOption} <file> [--into <file>] [--repository <folder>].");
        }

        string? into = null;
        var rest = new List<string> { args[0] };
        for (var i = 2; i < args.Count; i++)
        {
            switch (args[i])
            {
                case "--into" when i + 1 < args.Count:
                    into = Path.GetFullPath(args[++i]);
                    break;
                case "--into":
                    return (null, null, null, "--into needs a file.");
                case "--repository" when i + 1 < args.Count:
                    rest.Add(args[i]);
                    rest.Add(args[++i]);
                    break;
                default:
                    return (null, null, null, $"{BringRecordOption} takes --into <file> and --repository <folder> alone, not {args[i]}.");
            }
        }

        var (repository, _, refused) = ReadReference(rest);
        if (repository is null)
        {
            return (null, null, null, refused.Replace(ReferenceOption, BringRecordOption, StringComparison.Ordinal));
        }

        return (Path.GetFullPath(args[1]), into ?? Path.Combine(repository, "docs", "axKit", "workflow-record.json"), repository, string.Empty);
    }

    /// <summary>
    /// The reference's form read (6.4, WF-7.1): <c>AxAutomate --reference [--check] [--repository &lt;folder&gt;]</c>,
    /// the first word <see cref="ReferenceOption"/>. Whether it checks or writes, and the repository whose pages it
    /// writes, <c>--repository</c> or else the one above the program (<see cref="FindRepository"/>). The repository is
    /// null with why it cannot run: an option not known, a repository without <c>AxKit.sln</c>, none found; every
    /// refusal ends the run with exit code 2.
    /// </summary>
    public static (string? Repository, bool CheckPages, string Refusal) ReadReference(IReadOnlyList<string> args)
    {
        string? repository = null;
        var checkPages = false;
        for (var i = 1; i < args.Count; i++)
        {
            switch (args[i])
            {
                case "--check":
                    checkPages = true;
                    break;
                case "--repository" when i + 1 < args.Count:
                    repository = Path.GetFullPath(args[++i]);
                    if (!File.Exists(Path.Combine(repository, "AxKit.sln")))
                    {
                        return (null, false, $"--repository names a folder without AxKit.sln: {repository}.");
                    }

                    break;
                case "--repository":
                    return (null, false, "--repository needs a value.");
                default:
                    return (null, false, $"{ReferenceOption} takes --check and --repository <folder> alone, not {args[i]}.");
            }
        }

        repository ??= FindRepository();
        return repository is null
            ? (null, false, $"{ReferenceOption} writes the pages of a repository, and this program is not in one: name it with --repository.")
            : (repository, checkPages, string.Empty);
    }

    /// <summary>The first word of the bounds' form: the goals' counts written or checked, or the page of the goals over the bounds printed (BoundsRun, docs/axKit/workflow-graph.md WG-3.4).</summary>
    public const string BoundsOption = "--bounds";

    /// <summary>
    /// The bounds' form read: <c>AxAutomate --bounds [--check | --write | --page] [--repository &lt;folder&gt;]</c>, read
    /// as the reference's form is (<see cref="ReadReference"/>), with <c>--write</c> besides, the counts that grew taken
    /// into the baseline, and <c>--page</c>, the page printed. <c>--check</c> and <c>--write</c> together are refused,
    /// and <c>--page</c> with either.
    /// </summary>
    public static (string? Repository, bool Check, bool Write, bool Page, string Refusal) ReadBounds(IReadOnlyList<string> args)
    {
        var write = args.Skip(1).Contains("--write");
        var page = args.Skip(1).Contains("--page");
        var (repository, check, refused) = ReadReference([.. args.Where((arg, index) => index == 0 || (arg != "--write" && arg != "--page"))]);
        if (repository is null)
        {
            return (null, false, false, false, refused.Replace(ReferenceOption, BoundsOption, StringComparison.Ordinal).Replace("--check and", "--check, --write, --page and", StringComparison.Ordinal));
        }

        if (check && write)
        {
            return (null, false, false, false, $"{BoundsOption} takes --check or --write, not both.");
        }

        return page && (check || write)
            ? (null, false, false, false, $"{BoundsOption} takes --page alone, without --check or --write.")
            : (repository, check, write, page, string.Empty);
    }

    /// <summary>The first word of the API's form: the page of every command's contract written or checked (ApiRun, docs/axKit/app-kit.md AK-2.7).</summary>
    public const string ApiOption = "--api";

    /// <summary>The API's form read: <c>AxAutomate --api [--check] [--repository &lt;folder&gt;]</c>, read as the reference's form is (<see cref="ReadReference"/>).</summary>
    public static (string? Repository, bool Check, string Refusal) ReadApi(IReadOnlyList<string> args)
    {
        var (repository, check, refused) = ReadReference(args);
        return repository is null ? (null, false, refused.Replace(ReferenceOption, ApiOption, StringComparison.Ordinal)) : (repository, check, string.Empty);
    }

    /// <summary>
    /// The first word of the taxonomy's form, <c>AxAutomate --taxonomy [--check | --confirm] [--repository &lt;folder&gt;]</c>,
    /// read as the reference's form is (<see cref="ReadReference"/>) with <see cref="ConfirmOption"/> besides:
    /// docs/axKit/taxonomy.json held and docs/why/goals.md written or checked (TaxonomyRun).
    /// </summary>
    public const string TaxonomyOption = "--taxonomy";

    /// <summary>The taxonomy's switch that writes its baseline (new ids taken in, the workflows placed whole confirmed); tools\pages.ps1 never passes it.</summary>
    public const string ConfirmOption = "--confirm";

    /// <summary>The first word of the coverage's form: the page of what the scripts reach of the command inventory printed, or whether it can be made (CoverageRun, docs/axKit/local-help.md LH-3.3).</summary>
    public const string CoverageOption = "--coverage";

    /// <summary>
    /// The coverage's form read: <c>AxAutomate --coverage [--app &lt;app&gt;] [--unreached] [--check] [--repository
    /// &lt;folder&gt;]</c>, read as the reference's form is (<see cref="ReadReference"/>), with <c>--app</c> and its name
    /// (one app's part of the page) and <c>--unreached</c> (the commands not reached listed) besides. <c>--check</c>
    /// prints no page, so it is refused with either.
    /// </summary>
    public static (string? Repository, string? App, bool Unreached, bool Check, string Refusal) ReadCoverage(IReadOnlyList<string> args)
    {
        string? app = null;
        var unreached = false;
        var rest = new List<string> { args[0] };
        for (var i = 1; i < args.Count; i++)
        {
            switch (args[i])
            {
                case "--app" when i + 1 < args.Count:
                    app = args[++i];
                    break;
                case "--app":
                    return (null, null, false, false, "--app needs an app's name.");
                case "--unreached":
                    unreached = true;
                    break;
                default:
                    rest.Add(args[i]);
                    break;
            }
        }

        var (repository, check, refused) = ReadReference(rest);
        if (repository is null)
        {
            return (null, null, false, false, refused.Replace(ReferenceOption, CoverageOption, StringComparison.Ordinal).Replace("--check and", "--app <app>, --unreached, --check and", StringComparison.Ordinal));
        }

        return check && (app is not null || unreached)
            ? (null, null, false, false, $"{CoverageOption} takes --check alone, without --app or --unreached: the check prints no page.")
            : (repository, app, unreached, check, string.Empty);
    }

    /// <summary>The first word of the lint's form: window scripts read for faults, nothing played (LintRun, AxAutomate.Core ScriptLint).</summary>
    public const string LintOption = "--lint";

    /// <summary>
    /// The lint's form read: <c>AxAutomate --lint &lt;script or folder&gt; [&lt;script or folder&gt; ...] [--repository
    /// &lt;folder&gt;]</c>, the repository read as the reference's form reads it (<see cref="ReadReference"/>): its
    /// command inventory and goals' baseline are what the lint holds the scripts to. Null with why it cannot run: no
    /// script or folder named, an option not known or without its value, a repository without <c>AxKit.sln</c>, none
    /// found; every refusal ends the run with exit code 2.
    /// </summary>
    public static (IReadOnlyList<string>? Targets, string? Repository, string Refusal) ReadLint(IReadOnlyList<string> args)
    {
        var targets = new List<string>();
        var rest = new List<string> { args[0] };
        for (var i = 1; i < args.Count; i++)
        {
            if (args[i] == "--repository")
            {
                rest.Add(args[i]);
                if (i + 1 < args.Count)
                {
                    rest.Add(args[++i]);
                }
            }
            else if (args[i].StartsWith("--", StringComparison.Ordinal))
            {
                return (null, null, $"{LintOption} takes scripts and folders and --repository <folder> alone, not {args[i]}.");
            }
            else
            {
                targets.Add(args[i]);
            }
        }

        if (targets.Count == 0)
        {
            return (null, null, $"{LintOption} needs a script or a folder of scripts: {LintOption} <script or folder> [...] [--repository <folder>].");
        }

        var (repository, _, refused) = ReadReference(rest);
        return repository is null
            ? (null, null, refused.Replace(ReferenceOption, LintOption, StringComparison.Ordinal))
            : (targets, repository, string.Empty);
    }

    /// <summary>
    /// The folder above the program that holds <c>AxKit.sln</c>, or null when none does (6.4): a runner built into
    /// <c>%TEMP%</c>, as <c>nvda-pass.ps1</c> builds it, never reads or writes the files of whatever folder it was
    /// started in. The build keeps its own fallback to the current folder.
    /// </summary>
    public static string? FindRepository()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "AxKit.sln")))
            {
                return dir.FullName;
            }
        }

        return null;
    }
}
