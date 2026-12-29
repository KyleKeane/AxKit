using System.Diagnostics;
using System.Text;

namespace AxKit.Core.Ai;

/// <summary>
/// One question to Claude Code in its print mode (docs/axKit/ai-help.md AH-2): the command line, the folder it runs
/// in, and the run itself with the prompt on standard input, never on the command line (it is long and holds the
/// user's words). One process per question; a follow-up resumes the session (AH-6.3).
/// </summary>
public static class AiRequest
{
    /// <summary>AH-2.4: a question that takes longer is ended and said.</summary>
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(120);

    /// <summary>
    /// The arguments: print mode with a JSON answer, Claude Code's don't-ask mode with no tool allowed ahead (AH-2.2: it
    /// reads in its working folder and the allowed folders and is refused every other read; the user's and the project's settings
    /// are read, the working folder's local settings are not, SR-60), no server of the working folder's
    /// <c>.mcp.json</c> and no hook of its settings files (AH-2.6: print mode shows no trust question and would obey
    /// both; the words are <see cref="ClaudeCodeProgram"/>'s, <paramref name="noHooksFile"/> the file of
    /// <see cref="ClaudeCodeProgram.NoHooksSettings"/>), every allowed folder as <c>--add-dir</c> (but the working
    /// one, which Claude Code has already), then the model and the session to resume when given.
    /// </summary>
    public static IReadOnlyList<string> Arguments(IReadOnlyList<string> folders, string workingDirectory, string? model, string? resume, string noHooksFile)
    {
        var arguments = new List<string>
        {
            // Security rule SR-60: A question of AI help runs Claude Code in its don't-ask mode with no tool allowed ahead and without the working folder's local settings, so that it reads in Claude's working folder and the folders the user allowed and nowhere else.
            // The local settings (where a lasting yes given in axHelp's Claude Code lands) can hold a bare allow rule that opens every path; the user's and the project's settings stay.
            "-p", "--output-format", "json", "--permission-mode", "dontAsk", "--setting-sources", "user,project",
            // Security rule SR-59: A question of AI help runs Claude Code with no server of the folder's .mcp.json and every hook off.
            ClaudeCodeProgram.StrictMcpConfigOption, ClaudeCodeProgram.SettingsOption, noHooksFile,
        };
        foreach (var folder in folders.Where(folder => !string.Equals(folder, workingDirectory, StringComparison.OrdinalIgnoreCase)))
        {
            arguments.Add("--add-dir");
            arguments.Add(folder);
        }

        if (!string.IsNullOrWhiteSpace(model))
        {
            arguments.Add("--model");
            arguments.Add(model);
        }

        if (!string.IsNullOrWhiteSpace(resume))
        {
            arguments.Add("--resume");
            arguments.Add(resume);
        }

        return arguments;
    }

    /// <summary>
    /// How Claude Code is started for a question (AH-2.1): <see cref="Arguments"/> on the bundle's one command line
    /// for Claude Code (<see cref="ClaudeCodeProgram.LineFor"/>), which runs npm's <c>claude.cmd</c> through cmd.exe
    /// with every argument quoted, or refuses a folder or a model cmd.exe would act on (a percent sign, an
    /// exclamation mark, a double quote), with the reason.
    /// </summary>
    public static ProgramLine Line(string claude, string workingFolder, IReadOnlyList<string> folders, string? model, string? resume, string noHooksFile) =>
        ClaudeCodeProgram.LineFor(claude, Arguments(folders, workingFolder, model, resume, noHooksFile));

    /// <summary>
    /// The process of a <see cref="Line"/> that was not refused, started in <paramref name="workingFolder"/> (AH-2.1,
    /// <see cref="AiSettings.EnsureWorkingFolder"/>) with the environment of every Claude Code axKit starts (AH-2.7,
    /// <see cref="ClaudeCodeProgram.SetEnvironment"/>).
    /// </summary>
    public static ProcessStartInfo StartInfo(ProgramLine line, string workingFolder)
    {
        var start = new ProcessStartInfo(line.FileName, line.Arguments)
        {
            WorkingDirectory = workingFolder,
            StandardInputEncoding = new UTF8Encoding(false),
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };
        ClaudeCodeProgram.SetEnvironment(start);
        return start;
    }

    /// <summary>
    /// Claude Code run to its end with the prompt on its standard input; the answer, or an error answer after the time
    /// limit, or, without a run, when the command line was refused (<see cref="Line"/>). Throws as
    /// <see cref="Process.Start()"/> does when the program cannot be started; a cancelled wait ends the process and
    /// throws <see cref="OperationCanceledException"/>. It runs in a job that ends it, and whatever it started, with
    /// this process and when the question is over, as every Claude Code axKit starts (<see cref="ChildJob.AddOrEnd"/>):
    /// where Windows will not put it into the job it is ended, and <see cref="InvalidOperationException"/> is thrown
    /// with <see cref="ChildJob.RefusedWords"/>; where Windows gave no job at all, it runs without one. The file that turns the hooks off (AH-2.6,
    /// <paramref name="noHooksFile"/>, the window's <see cref="AppPaths.ClaudeNoHooksFile"/>) is seen to first; when it cannot be written Claude Code is not run.
    /// </summary>
    public static async Task<AiAnswer> AskAsync(string claude, string prompt, string workingFolder, IReadOnlyList<string> folders, string? model, string? resume, string noHooksFile, CancellationToken cancellation)
    {
        // A run through axKit Tools the user was not asked about starts no program and writes nothing for one (ToolDoor).
        ToolDoor.StartProgram();
        try
        {
            ClaudeCodeProgram.WriteNoHooksSettings(noHooksFile);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new AiAnswer("Claude Code was not run. The file that turns off the hooks of Claude's working folder for a question could not be written: " + ex.Message, true, null);
        }

        var line = Line(claude, workingFolder, folders, model, resume, noHooksFile);
        if (line.Refusal is { } refusal)
        {
            return new AiAnswer("Claude Code was not run. " + refusal + " The folders Claude may read are in AI help's settings.", true, null);
        }

        var start = StartInfo(line, workingFolder);
        // The job of this one question (AH-2.8): let go when the question is over, which ends what Claude Code left running.
        using var job = ChildJob.TryCreate();
        // Outside call, program, Claude Code: claude -p in its working folder with the folders the user allowed, with read-only tools, without the folder's servers and hooks, the prompt on its standard input (docs/axKit/ai-help.md AH-2.1); Claude Code talks to Anthropic under the user's account.
        var result = await ProcessRun.RunAsync(start, [prompt], Timeout, cancellation, process => job?.AddOrEnd(process)).ConfigureAwait(false);
        // Ended at the limit, what it printed until then is a part and no answer; an answer Claude Code finished while
        // a program it started held its output open is the answer.
        return result.Stopped
            ? new AiAnswer("No answer in two minutes: Claude Code was ended. Ask again, or a shorter question.", true, null)
            : AiAnswer.Parse(result.Output, result.Error, result.ExitCode);
    }
}
