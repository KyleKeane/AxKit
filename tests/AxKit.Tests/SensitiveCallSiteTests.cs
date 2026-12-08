using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// Where the window base and its helpers hand a sensitive window's state to the pure decisions that keep its content
/// out (docs/axKit/mcp.md MC-4.6, docs/axKit/reports.md RP-4.1 and RP-4.2): the decisions are tested where they live
/// (RecentActionsTests, ReportPrivacyTests, AxKitWindowsTests, RecentlyClosedTests, CommandLineTextTests, McpTests);
/// these read the lines that call them, so that a call left out or given a fixed value shows itself.
/// </summary>
public sealed class SensitiveCallSiteTests
{
    [Theory]
    [InlineData("src/AxKit.Forms/AxKitForm.Notices.cs", "Recent.Add(RecentActionKind.Notice, RecentActions.NoticeText(Sensitive, notice.Title, notice.Recorded), DateTime.UtcNow);")]
    [InlineData("src/AxKit.Forms/AxKitForm.Report.cs", "if (!ReportPrivacy.NamesFocus(named, Sensitive))")]
    [InlineData("src/AxKit.Forms/AxKitForm.cs", "internal string KeptTitle => AxKitWindows.KeptTitle(Dispatch.Of(AppVerb), Title);")]
    [InlineData("src/AxKit.Forms/AxKitForm.Ai.cs", "WindowContext.Redacted(AppTitle, KeptTitle, FocusDescription(), ShortcutsText(), _userGuide?.Invoke(), Recent.Lines(DateTime.UtcNow));")]
    [InlineData("src/AxKit.Forms/ReportFlow.cs", "Redact(ReportPrivacy.AppLine(_form.AppName, BundleInfo.Version, windows, nvda, _form.KeptTitle)),")]
    [InlineData("src/AxKit.Forms/ReportFlow.cs", "ReportPrivacy.LogLinesOf(_form.Sensitive, ReportPrivacy.Errors(LogTail(ReportPrivacy.LogRead), DateTime.Now)));")]
    [InlineData("src/AxKit.Forms/ReportFlow.cs", "ReportPrivacy.LogLinesOf(_form.Sensitive, LogTail(ReportPrivacy.LogLines).Select(Redact).ToList()));")]
    [InlineData("src/AxKit.Forms/AxKitForm.cs", ".. AxKit.Core.Reports.ReportPrivacy.LogLinesOf(Sensitive, [Log.Tail(200)]),")]
    [InlineData("src/AxKit.Forms/AxKitForm.cs", "RecentlyClosed.Remember(AppName, RecentlyClosed.PathKept(Sensitive, held));")]
    [InlineData("src/AxKit.Forms/AxKitForm.cs", "protected virtual bool RecordsAnnouncements => !Sensitive;")]
    [InlineData("src/AxKit.Forms/AppHost.cs", "arguments: {CommandLineText.ForStartLine(Dispatch.ByName(name)?.Sensitive == true, args)}")]
    [InlineData("src/AxKit.Forms/AppHost.cs", "Log.Error(\"Bad command line: \" + CommandLineText.ForBadLine(Dispatch.ByName(name)?.Sensitive == true, message));")]
    [InlineData("src/AxKit.Forms/McpChannel.cs", "var (client, tool, result) = McpAudit.OfRequest(verb, argument, answer, _form.Sensitive);")]
    [InlineData("src/AxKit.Forms/WindowOwner.cs", "public static (string? Program, string? Title) DescribeForAi(nint window) => Read(window, kept: true);")]
    [InlineData("src/AxKit.Forms/WindowOwner.cs", "return (program, kept ? AxKitWindows.KeptTitle(title) : title);")]
    [InlineData("src/AxHelp/HelpForm.cs", "var (program, title) = WindowOwner.DescribeForAi(window);")]
    public void A_sensitive_window_s_state_reaches_the_decision_at_its_call(string file, string line)
    {
        var lines = Lines(file);
        Assert.Contains(lines, text => text.Trim() == line || text.Contains(line, StringComparison.Ordinal));
    }

    [Fact]
    public void A_notice_is_recorded_through_the_decision_inside_ShowNotice()
    {
        var body = Body("src/AxKit.Forms/AxKitForm.Notices.cs", "protected internal void ShowNotice(Notice notice)");
        Assert.Contains("RecentActions.NoticeText(Sensitive, notice.Title, notice.Recorded)", body, StringComparison.Ordinal);
    }

    /// <summary>
    /// A sensitive app neither turns the record of what it says back on nor writes into the record itself
    /// (<c>Recent</c> is the window base's, and every line of it goes through the base's decisions).
    /// </summary>
    [Fact]
    public void No_sensitive_app_records_its_announcements_or_writes_the_record_itself()
    {
        var root = SourceTexts.RepositoryRoot();
        foreach (var folder in new[] { "AxPass", "AxClip", "AxChatLocal" })
        {
            foreach (var path in Directory.GetFiles(Path.Combine(root, "src", folder), "*.cs", SearchOption.AllDirectories))
            {
                var text = File.ReadAllText(path);
                Assert.DoesNotContain("RecordsAnnouncements", text, StringComparison.Ordinal);
                Assert.DoesNotMatch(@"\bRecent\.", text);
            }
        }
    }

    /// <summary>Each line the window base records of what a window says stands under the decision, on the line but one above it.</summary>
    [Fact]
    public void Every_said_line_is_recorded_under_the_decision()
    {
        var root = SourceTexts.RepositoryRoot();
        var found = 0;
        foreach (var path in Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories))
        {
            var lines = File.ReadAllLines(path);
            for (var i = 0; i < lines.Length; i++)
            {
                if (!lines[i].Contains("Recent.Add(RecentActionKind.Said", StringComparison.Ordinal))
                {
                    continue;
                }

                found++;
                Assert.True(
                    i >= 2 && lines[i - 2].Trim() == "if (RecordsAnnouncements)" && lines[i - 1].Trim() == "{",
                    $"{Path.GetFileName(path)}:{i + 1} records a said line outside \"if (RecordsAnnouncements)\"");
            }
        }

        Assert.Equal(2, found);
    }

    /// <summary>The decision is changed in one place alone, a console window's, which records less.</summary>
    [Fact]
    public void Only_a_console_window_changes_whether_announcements_are_recorded()
    {
        var root = SourceTexts.RepositoryRoot();
        var overrides = new List<string>();
        foreach (var path in Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories))
        {
            overrides.AddRange(File.ReadAllLines(path)
                .Where(line => line.Contains("override bool RecordsAnnouncements", StringComparison.Ordinal))
                .Select(line => $"{Path.GetFileName(path)}: {line.Trim()}"));
        }

        Assert.Equal(["ConsoleForm.cs: protected override bool RecordsAnnouncements => false;"], overrides);
    }

    [Fact]
    public void Every_read_of_the_log_for_a_report_or_diagnostics_goes_through_the_decision()
    {
        var root = SourceTexts.RepositoryRoot();
        var wrong = new List<string>();
        foreach (var path in Directory.GetFiles(Path.Combine(root, "src", "AxKit.Forms"), "*.cs", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(root, path).Replace('\\', '/');
            var lines = File.ReadAllLines(path);
            for (var i = 0; i < lines.Length; i++)
            {
                var line = lines[i];
                var reads = line.Contains("Log.Tail(", StringComparison.Ordinal) || line.Contains("LogTail(", StringComparison.Ordinal);
                // ReportFlow's own reader, which both of its calls pass through the decision.
                var reader = line.Contains("IReadOnlyList<string> LogTail(int lines)", StringComparison.Ordinal)
                    || line.Contains("return Log.Tail(lines)", StringComparison.Ordinal);
                if (reads && !reader && !line.Contains("LogLinesOf(", StringComparison.Ordinal))
                {
                    wrong.Add($"{relative}:{i + 1}: {line.Trim()}");
                }
            }
        }

        Assert.True(wrong.Count == 0, "Reads of the log outside ReportPrivacy.LogLinesOf:\n" + string.Join("\n", wrong));
    }

    [Theory]
    [InlineData("src/AxKit.Core/Mcp/McpAudit.cs", "public static string Result(string tool, bool failed, string text, bool sensitive)")]
    [InlineData("src/AxKit.Core/Mcp/McpAudit.cs", "RunResult(string answer, bool sensitive)")]
    [InlineData("src/AxKit.Core/Mcp/McpAudit.cs", "OfRequest(string verb, string argument, string answer, bool sensitive)")]
    [InlineData("src/AxKit.Core/Mcp/McpRun.cs", "public static string HeardInFront(string app, string title, string label, string menus, string client, bool sensitive)")]
    public void The_sensitive_argument_has_no_default(string file, string signature)
    {
        Assert.Contains(Lines(file), line => line.Contains(signature, StringComparison.Ordinal));
    }

    private static string[] Lines(string file) => File.ReadAllLines(Path.Combine(SourceTexts.RepositoryRoot(), file));

    /// <summary>A member's text from its signature to the closing brace at the signature's own indent.</summary>
    private static string Body(string file, string signature)
    {
        var lines = Lines(file);
        var start = Array.FindIndex(lines, line => line.Contains(signature, StringComparison.Ordinal));
        Assert.True(start >= 0, $"{signature} is not in {file}");
        var indent = lines[start][..(lines[start].Length - lines[start].TrimStart().Length)];
        var end = Array.FindIndex(lines, start + 1, line => line == indent + "}");
        Assert.True(end > start, $"The end of {signature} is not found in {file}");
        return string.Join("\n", lines[start..end]);
    }
}
