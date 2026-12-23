using System.Diagnostics;
using System.Text;
using AxAutomate.Core;

namespace AxAutomate;

/// <summary>
/// The workflow record in the command line (docs/axKit/user-workflows.md WF-6, WP-B13): under <c>--record</c> every
/// section of every script the run played is entered into <c>docs/axKit/workflow-record.json</c> for the run's tier,
/// after the last script. A section is known by its workflow's label and its title, so a script played from a copy
/// (<c>nvda-pass.ps1</c>) finds its entry; a script that is none of the repository's is not entered. The pure part is
/// <see cref="WorkflowRecord"/>; this class reads the scripts, asks git for the commit (or reads it from a snapshot's
/// <see cref="SnapshotMarker"/>) and writes the file. A recorded run changes this one file and no page (WF-6.6). A run
/// of a snapshot writes its own file (<c>--record-file</c>), which <see cref="Bring"/> brings into the checkout's
/// record (WF-6.8).
/// </summary>
internal static class RecordRun
{
    /// <summary>The record's path from the repository's root, as the run's line names it.</summary>
    public const string File = "docs/axKit/workflow-record.json";

    /// <summary>
    /// The file at the top of a snapshot of a commit (<c>tools\window-run.ps1</c>, <c>Get-WindowSnapshot</c>, WF-6.3):
    /// the commit's full id on its first line and its short id on the second, written after <c>git archive</c>'s tree
    /// was whole. A folder that has it and no <c>.git</c> is that commit's tree and nothing else.
    /// </summary>
    public const string SnapshotMarker = ".axkit-snapshot";

    /// <summary>The exit code of <see cref="Bring"/> when the record could not be brought and the run's own file was written beside it.</summary>
    public const int WrittenBeside = 5;

    private static bool _on;
    private static string _repository = string.Empty;
    private static string? _recordFile;
    private static string _tier = WorkflowRecord.Desktop;
    private static string _version = "unknown";

    /// <summary>The sections the run played: the workflow's label, the section's title and its result.</summary>
    private static readonly List<(string Workflow, string Goal, string Result)> Played = [];

    /// <summary>
    /// Whether the run records, its repository, its tier (<c>nvda</c> under <c>--nvda</c>, else <c>desktop</c>), the
    /// AxKit.exe it drives, whose product version up to a <c>+</c> is the version written (WF-6.3), and the file it
    /// enters its sections into: <c>--record-file</c>, else the repository's record.
    /// </summary>
    public static void Start(bool record, string? repository, bool nvda, string exe, string? recordFile)
    {
        _on = record && repository is not null;
        _repository = repository ?? string.Empty;
        _recordFile = recordFile;
        _tier = nvda ? WorkflowRecord.Nvda : WorkflowRecord.Desktop;
        var product = FileVersionInfo.GetVersionInfo(exe).ProductVersion;
        _version = string.IsNullOrEmpty(product) ? "unknown" : product.Split('+')[0];
        Played.Clear();
    }

    /// <summary>After a script: its sections' results kept for the end, under the script's label. A workflow file has no sections and a script without a label is known nowhere: neither is entered.</summary>
    public static void After(string script, ScriptResult result)
    {
        if (!_on || script.EndsWith(WorkflowFile.Extension, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var label = Label(script);
        if (label.Length == 0)
        {
            return;
        }

        foreach (var goal in result.Goals)
        {
            Played.Add((label, goal.Goal.Title, goal.Outcome));
        }
    }

    /// <summary>
    /// After the last script: the record read, every section of the run that a script of the repository has entered,
    /// what no script has any more dropped, and the file written when it changed. The line that says it, or none when
    /// the run does not record.
    /// </summary>
    public static IReadOnlyList<string> End()
    {
        if (!_on)
        {
            return [];
        }

        var existing = Existing(_repository);
        var path = _recordFile ?? Path.Combine(_repository, File.Replace('/', Path.DirectorySeparatorChar));
        var before = System.IO.File.Exists(path) ? Lf(System.IO.File.ReadAllText(path)) : null;
        var goals = before is null ? [] : WorkflowRecord.Read(before);
        var commit = Commit();
        var date = DateTime.Now.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        var entered = 0;
        foreach (var (workflow, goal, result) in Played)
        {
            var place = existing.FirstOrDefault(known => known.Workflow == workflow && known.Goal == goal);
            if (place.Script is null)
            {
                continue;
            }

            goals = WorkflowRecord.With(goals, workflow, goal, place.Script, _tier, new RecordedRun(result, _version, commit, date));
            entered++;
        }

        var text = WorkflowRecord.Write(WorkflowRecord.Pruned(goals, existing));
        if (text != before)
        {
            // The repository's files are checked out with CRLF (.gitattributes, text=auto): written so, as the command
            // inventory is. UTF-8 without a byte order mark.
            System.IO.File.WriteAllText(path, text.Replace("\n", "\r\n", StringComparison.Ordinal), new UTF8Encoding(false));
        }

        return _recordFile is null
            ? [$"Recorded {entered} goals and checks in the workflow record ({File}), at the commit {commit}."]
            : [$"Recorded {entered} goals and checks in the run's own record ({Path.GetFileName(_recordFile)}), at the commit {commit}."];
    }

    /// <summary>
    /// The form <c>AxAutomate --bring-record &lt;file&gt; [--into &lt;file&gt;] [--repository &lt;folder&gt;]</c>
    /// (WF-6.8): the record a run of a snapshot wrote (<c>--record-file</c>) brought into the checkout's record, or the
    /// file of <c>--into</c>, goal by goal by <see cref="WorkflowRecord.Brought"/>, never written whole over it: what
    /// the checkout recorded at a newer commit stays (git is asked which commit comes after which), a goal no script of
    /// the checkout has is left out, and the rest is pruned as every write is (WF-6.2). When the run's commit is not HEAD
    /// or a commit before it and the file is the checkout's own record (a file of its own takes any commit), when the
    /// file there does not read as a record, or when it changed while it was being
    /// brought, nothing is written there: the run's own file is copied
    /// to <c>%TEMP%\axkit-work</c> and the last line says so (exit code <see cref="WrittenBeside"/>). Exit code 0 when
    /// it was brought or there was nothing to bring.
    /// </summary>
    public static int Bring(string played, string into, string repository, Action<string> say)
    {
        _repository = repository;
        var ours = System.IO.File.Exists(played) ? WorkflowRecord.Read(Lf(System.IO.File.ReadAllText(played))) : [];
        if (ours.Count == 0)
        {
            say("Nothing to bring: the run recorded no goal.");
            return 0;
        }

        var commit = ours.SelectMany(goal => goal.Tiers.Values).Select(tier => tier.Last.Commit).FirstOrDefault() ?? "unknown";
        var own = string.Equals(Path.GetFullPath(into), Path.GetFullPath(Path.Combine(repository, File.Replace('/', Path.DirectorySeparatorChar))), StringComparison.OrdinalIgnoreCase);
        var named = own ? File : Path.GetFileName(into);

        // Into the checkout's own record only a run of HEAD or of a commit before it comes in: tools\window-passes.ps1
        // asks git for the window's commits after a pass, and a pass at a commit this branch does not hold (a later one,
        // another branch's, one the checkout left while the run played) would have none after it and count as current
        // (the second reader's finding of 2026-12-22). A file of its own (--into, a trial) takes any commit.
        var outside = own ? ours.SelectMany(goal => goal.Tiers.Values).Select(tier => tier.Last.Commit).Distinct(StringComparer.Ordinal).Where(run => !InHistory(run)).ToList() : [];
        if (outside.Count > 0)
        {
            return Beside(played, commit, $"the run's commit {string.Join(", ", outside)} is neither HEAD nor a commit before it in this repository, and a pass there would count for code this branch does not hold", say);
        }

        var before = System.IO.File.Exists(into) ? Lf(System.IO.File.ReadAllText(into)) : null;
        var goals = before is null ? [] : WorkflowRecord.Read(before);
        if (before is not null && goals.Count == 0 && before != WorkflowRecord.Write([]))
        {
            return Beside(played, commit, $"{named} does not read as a record of the format \"{WorkflowRecord.Format}\"", say);
        }

        var existing = Existing(repository);
        var answers = new Dictionary<string, bool>(StringComparer.Ordinal);
        bool After(string held, string run)
        {
            var key = held + "\n" + run;
            if (!answers.TryGetValue(key, out var answer))
            {
                answer = Comes(held, run);
                answers[key] = answer;
            }

            return answer;
        }

        var brought = 0;
        var left = 0;
        foreach (var entry in ours)
        {
            var place = existing.FirstOrDefault(known => known.Workflow == entry.Workflow && known.Goal == entry.Goal);
            if (place.Script is null)
            {
                left++;
                continue;
            }

            foreach (var (tier, value) in entry.Tiers)
            {
                goals = WorkflowRecord.Brought(goals, entry.Workflow, entry.Goal, place.Script, tier, value.Last, After);
                brought++;
            }
        }

        var text = WorkflowRecord.Write(WorkflowRecord.Pruned(goals, existing));
        var now = System.IO.File.Exists(into) ? Lf(System.IO.File.ReadAllText(into)) : null;
        if (now != before)
        {
            return Beside(played, commit, $"{named} changed while the run's record was being brought into it", say);
        }

        if (text != before)
        {
            System.IO.File.WriteAllText(into, text.Replace("\n", "\r\n", StringComparison.Ordinal), new UTF8Encoding(false));
        }

        var leftOut = left > 0 ? $"; {left} goal(s) that no script of the checkout has are left out" : string.Empty;
        say($"Brought {brought} result(s) of the commit {commit} into {named}, goal by goal; a result recorded there at a newer commit stays{leftOut}.");
        return 0;
    }

    /// <summary>The run's own record copied to <c>%TEMP%\axkit-work</c>, and the line that says why and where (never a silent loss, WF-6.8).</summary>
    private static int Beside(string played, string commit, string why, Action<string> say)
    {
        var folder = Path.Combine(Path.GetTempPath(), "axkit-work");
        Directory.CreateDirectory(folder);
        var name = $"workflow-record-{commit.TrimEnd('+')}-{DateTime.Now:yyyyMMdd-HHmmss-fff}.json";
        System.IO.File.Copy(played, Path.Combine(folder, name), overwrite: false);
        say($"Not brought: {why}. The run's own record is written beside it, %TEMP%\\axkit-work\\{name}: bring it with dotnet run --project tools\\AxAutomate -c Release -- --bring-record <that file>, once the record reads.");
        return WrittenBeside;
    }

    /// <summary>
    /// Whether the commit of a result the record holds comes after the commit of the run brought in: both are commits
    /// of the repository, they differ, and the run's is an ancestor of the held one. A commit written with a <c>+</c> is
    /// asked by the commit before its <c>+</c>; one git does not know comes after nothing.
    /// </summary>
    private static bool Comes(string held, string run)
    {
        var heldId = Git("rev-parse", "--verify", "--quiet", held.TrimEnd('+') + "^{commit}")?.Trim();
        var runId = Git("rev-parse", "--verify", "--quiet", run.TrimEnd('+') + "^{commit}")?.Trim();
        if (string.IsNullOrEmpty(heldId) || string.IsNullOrEmpty(runId) || heldId == runId)
        {
            return false;
        }

        return Git("merge-base", "--is-ancestor", runId, heldId) is not null;
    }

    /// <summary>Whether a run's commit is HEAD or an ancestor of HEAD in the repository, asked at the moment of the bring; one with a <c>+</c> or one git does not know is not.</summary>
    private static bool InHistory(string run)
    {
        if (run.EndsWith('+'))
        {
            return false;
        }

        var runId = Git("rev-parse", "--verify", "--quiet", run + "^{commit}")?.Trim();
        return !string.IsNullOrEmpty(runId) && Git("merge-base", "--is-ancestor", runId, "HEAD") is not null;
    }

    private static string Lf(string text) => text.Replace("\r\n", "\n", StringComparison.Ordinal);

    /// <summary>Every section of every script of <c>tests/scripts</c> and <c>tests/nvda-scripts</c>, in the order of the scripts' paths: the label, the title and the script's path from the repository's root with forward slashes. A label two scripts share belongs to neither.</summary>
    private static IReadOnlyList<(string Workflow, string Goal, string Script)> Existing(string repository)
    {
        var sections = new List<(string Workflow, string Goal, string Script)>();
        foreach (var folder in new[] { "scripts", "nvda-scripts" })
        {
            var under = Path.Combine(repository, "tests", folder);
            if (!Directory.Exists(under))
            {
                continue;
            }

            foreach (var file in Directory.GetFiles(under, "*" + ScriptReader.Extension, SearchOption.AllDirectories))
            {
                var workflow = ScriptReader.Parse(System.IO.File.ReadAllLines(file), Path.GetFileNameWithoutExtension(file), file);
                var label = Label(file);
                if (label.Length == 0)
                {
                    continue;
                }

                var place = Path.GetRelativePath(repository, file).Replace('\\', '/');
                foreach (var goal in workflow.Goals)
                {
                    sections.Add((label, goal.Title, place));
                }
            }
        }

        var shared = sections.GroupBy(section => section.Workflow, StringComparer.Ordinal)
            .Where(group => group.Select(section => section.Script).Distinct(StringComparer.Ordinal).Count() > 1)
            .Select(group => group.Key)
            .ToHashSet(StringComparer.Ordinal);
        return sections.Where(section => !shared.Contains(section.Workflow))
            .OrderBy(section => section.Script.ToLowerInvariant(), StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>A script's label, its <c># Workflow:</c> line; empty when it has none or cannot be read.</summary>
    private static string Label(string script)
    {
        try
        {
            return ScriptReader.Parse(System.IO.File.ReadAllLines(script), string.Empty, script).Title;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return string.Empty;
        }
    }

    /// <summary>
    /// The repository's commit, short, with a <c>+</c> after it when <c>src</c> or <c>tests</c> hold a change not
    /// committed; "unknown" when git does not answer (WF-6.3). A snapshot of a commit (<see cref="SnapshotMarker"/>,
    /// no <c>.git</c>) is that commit's tree and holds nothing uncommitted: its short id, never with a <c>+</c>, and
    /// git is not asked, which would find whatever repository is above the folder.
    /// </summary>
    private static string Commit()
    {
        var marker = Path.Combine(_repository, SnapshotMarker);
        if (System.IO.File.Exists(marker) && !Path.Exists(Path.Combine(_repository, ".git")))
        {
            var lines = System.IO.File.ReadAllLines(marker);
            return lines.Length > 1 && lines[1].Trim().Length > 0 ? lines[1].Trim() : "unknown";
        }

        var head = Git("rev-parse", "--short", "HEAD");
        var status = Git("status", "--porcelain", "--", "src", "tests");
        if (head is null || status is null || head.Trim().Length == 0)
        {
            return "unknown";
        }

        return head.Trim() + (status.Trim().Length > 0 ? "+" : string.Empty);
    }

    /// <summary>What git prints for the arguments in the repository; null when it cannot be started, does not end within 30 s or fails.</summary>
    private static string? Git(params string[] arguments)
    {
        try
        {
            var start = new ProcessStartInfo("git", arguments)
            {
                WorkingDirectory = _repository,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            using var process = Process.Start(start);
            if (process is null)
            {
                return null;
            }

            process.ErrorDataReceived += (_, _) => { };
            process.BeginErrorReadLine();
            var output = process.StandardOutput.ReadToEndAsync();
            if (!process.WaitForExit(30000))
            {
                process.Kill();
                return null;
            }

            return process.ExitCode == 0 ? output.GetAwaiter().GetResult() : null;
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException or IOException)
        {
            return null;
        }
    }
}
