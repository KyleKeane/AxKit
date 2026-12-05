namespace AxChatCloud.Tests;

/// <summary>
/// The guards of the window's question flow over Claude Code's stream that no pure code decides and no stand-in can
/// play (the moment is the 400 ms between a question's arrival and its list): held here by reading the window's
/// source, the last resort. Each test says the rule and where it is written; a change that moves the lines changes
/// the test with it. They run nothing of the window, so they show that a line stands where it should and never that
/// the window behaves; the behaviour is tested where it can be, the pure rules in <c>StreamModelTests</c> and the
/// bundle's <c>ControlAreaHoldTests</c>, the window on the stand-in by tests/scripts/axChatCloud/62.
/// Until 2026-12-04 these four stood in <c>WindowLastResortTests</c> with the screen's checks, and went with them.
/// </summary>
public sealed class QuestionGuardTests
{
    /// <summary>The body of a method of one of the window's files, from its first line to the line that closes it.</summary>
    private static string Body(string file, string firstLine)
    {
        var lines = File.ReadAllLines(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxChatCloud", file));
        var start = Array.FindIndex(lines, line => line.Contains(firstLine, StringComparison.Ordinal));
        Assert.True(start >= 0, $"{file} has no line with: {firstLine}");
        var indent = lines[start].Length - lines[start].TrimStart().Length;
        var end = Array.FindIndex(lines, start + 1, line => line.Length == indent + 1 && line.TrimStart() == "}");
        Assert.True(end > start, $"{file}: the end of {firstLine} was not found");
        return string.Join("\n", lines[start..(end + 1)]);
    }

    /// <summary>The window's source files, each with its name and its text.</summary>
    private static IEnumerable<(string Name, string Text)> WindowFiles() =>
        Directory.GetFiles(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxChatCloud"), "*.cs").Select(file => (Path.GetFileName(file), File.ReadAllText(file)));

    /// <summary>
    /// No question reaches the control area without the answer hold, and every answer is bound to what it was shown for
    /// (docs/axKit/SPEC.md AX-6.4; docs/axChatCloud/stream-mode.md SM-7.4; SPEC.md D33). The window has one method that
    /// puts a list there and one that puts a field (<c>AreaList</c>, <c>AreaField</c>), which pass <c>hold: true</c>
    /// and wrap Enter and Escape in the caller's check; so what is held here is that no other line of the window calls
    /// the area's own methods. The list's count of checks is 2 since 2026-12-04: its third, a key of the list's own,
    /// went with the screen's lists.
    /// </summary>
    [Theory]
    [InlineData("Area.ShowList(", "private void AreaList(")]
    [InlineData("Area.ShowField(", "private void AreaField(")]
    public void A_control_reaches_the_area_through_the_one_method_that_holds_and_binds_it(string call, string method)
    {
        var calls = WindowFiles().SelectMany(file => file.Text.Split('\n').Select((line, index) => (file.Name, Line: line.Trim(), Number: index + 1)))
            .Where(line => line.Line.Contains(call, StringComparison.Ordinal) && !line.Line.StartsWith("//", StringComparison.Ordinal))
            .Select(line => $"{line.Name}:{line.Number}")
            .ToList();
        Assert.True(calls.Count == 1, $"{call} is called in {calls.Count} places of the window ({string.Join(", ", calls)}): only {method} may call it, so that every control is held and bound.");

        var body = Body("MainForm.Area.cs", method);
        Assert.Contains(call, body, StringComparison.Ordinal);
        Assert.Contains("hold: true", body, StringComparison.Ordinal);
        // Enter and Escape: each behind the caller's check.
        Assert.Equal(2, body.Split("if (still())").Length - 1);
    }

    /// <summary>
    /// The message field's Enter asks first whether what Claude Code waits on has been put to the user: nothing typed
    /// goes while Claude Code waits on a question not yet shown (docs/axChatCloud/stream-mode.md SM-7.4; SPEC.md D33,
    /// "No key goes to a question but through its list").
    /// </summary>
    [Fact]
    public void The_message_fields_Enter_asks_whether_a_question_waits()
    {
        Assert.Contains("FieldWaitsForQuestion(", Body("MainForm.Input.cs", "private void SendInput()"), StringComparison.Ordinal);
    }

    /// <summary>
    /// An AI tool's request never outlives the run it was made in (SPEC.md FR-2.12; docs/axKit/mcp.md MC-7.3): every end
    /// of a run drops the request shown and those that wait.
    /// </summary>
    [Fact]
    public void Every_end_of_a_run_drops_the_offers_of_that_run()
    {
        Assert.Contains("ForgetOffers();", Body("MainForm.Process.cs", "protected override void StopProcess(bool terminateAtOnce = false)"), StringComparison.Ordinal);
        var forget = Body("MainForm.Mcp.cs", "private void ForgetOffers()");
        Assert.Contains("_offers.Clear();", forget, StringComparison.Ordinal);
        Assert.Contains("_offerShown = null;", forget, StringComparison.Ordinal);
    }

    /// <summary>
    /// A new run of Claude Code starts with nothing owed and nothing the user's doing from the run before it (the review
    /// of 2026-11-27, the comment in <c>ClaudeStarted</c>): a bell of the old run said Done in the new one, and what the
    /// new Claude first asked counted as caused by an answer given to the old one. <c>_bellNoMarks</c> went with the
    /// screen on 2026-12-04.
    /// </summary>
    [Theory]
    [InlineData("_wait = null;")]
    [InlineData("_bellPending = false;")]
    [InlineData("_doneAwaitedSince = 0;")]
    [InlineData("_userActedAt = 0;")]
    [InlineData("_readyAnnounced = false;")]
    public void A_new_run_forgets_what_the_run_before_left(string reset)
    {
        Assert.Contains(reset, Body("MainForm.Process.cs", "private void ClaudeStarted()"), StringComparison.Ordinal);
    }
}
