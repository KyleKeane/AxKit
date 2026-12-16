using AxKit.Core;
using AxKit.Core.Reports;

namespace AxKit.Tests;

/// <summary>A report as the form holds it, as an item of the Reports list, as plain text and as an issue's sealed body (docs/axKit/reports.md RP-3, RP-5, RP-6.1).</summary>
[Trait("Holds", "user-privacy")]
public sealed class ReportsTests
{
    private static readonly DateTime Created = new(2026, 11, 7, 14, 30, 0, DateTimeKind.Utc);
    private static readonly Guid Reporter = Guid.Parse("6f1c2d3e-4a5b-4c6d-8e7f-901234567890");

    private static Report Sample() => new(
        "The list loses my place",
        ReportKind.Bug,
        "The list loses my place.\r\nAfter Ctrl+F the focus lands on the first item.",
        "axFile 5.1.0, Windows 11 build 26200, NVDA 2025.3",
        "Files, item 7 of 40",
        ["12 s ago: Find, Ctrl+F", "11 s ago, said: 3 matches"],
        ["14:29:58 Find: 3 matches for notes"],
        Created);

    [Theory]
    [InlineData("Short idea", "Short idea")]
    [InlineData("\r\n\r\n  First line with text  \r\nsecond", "First line with text")]
    [InlineData("", "Report")]
    [InlineData("   ", "Report")]
    public void The_title_is_the_first_line_with_text(string words, string expected)
    {
        Assert.Equal(expected, Report.TitleFrom(words));
    }

    [Fact]
    public void A_long_first_line_is_cut_at_a_word_within_eighty_characters()
    {
        var words = string.Join(' ', Enumerable.Repeat("word", 30));
        var title = Report.TitleFrom(words);
        Assert.True(title.Length <= Report.TitleLength + 1, title);
        Assert.EndsWith("…", title);
        Assert.DoesNotContain("  ", title);
    }

    [Theory]
    [InlineData(ReportKind.Feedback, "Feedback", "feedback")]
    [InlineData(ReportKind.Bug, "Bug", "bug")]
    [InlineData(ReportKind.Feature, "Feature request", "feature")]
    public void Kinds_have_a_name_and_a_label_and_are_read_back_from_either(ReportKind kind, string name, string label)
    {
        Assert.Equal(name, ReportKinds.Name(kind));
        Assert.Equal(label, ReportKinds.Label(kind));
        Assert.Equal(kind, ReportKinds.Parse(name));
        Assert.Equal(kind, ReportKinds.Parse(label.ToUpperInvariant()));
        Assert.Null(ReportKinds.Parse("question"));
    }

    [Fact]
    public void Statuses_say_whether_the_sender_should_try()
    {
        Assert.Equal("Not sent yet: no network", ReportStatus.NotSent("no network"));
        Assert.Equal("Not sent yet", ReportStatus.NotSent(null));
        Assert.True(ReportStatus.AwaitsSending(ReportStatus.NotSent("blocked")));
        Assert.False(ReportStatus.AwaitsSending(ReportStatus.Draft));
        Assert.False(ReportStatus.AwaitsSending(ReportStatus.Sent));
    }

    [Fact]
    public void A_report_goes_into_an_item_and_comes_back()
    {
        var item = ReportFiles.ToItem(Sample(), ReportStatus.NotSent("no network"));
        Assert.Equal("The list loses my place", item.Title);
        // The link first, then the Title and every field of a report, in the list's order.
        Assert.Equal(ListConfig.FileName, item.Schema);
        Assert.Equal(["Title", .. ReportFiles.Template.Select(field => field.Title)], item.Values.Select(pair => pair.Key));
        Assert.Equal("Not sent yet: no network", ReportFiles.Status(item));

        // A record with lists compares them by reference, so field by field.
        var back = ReportFiles.FromItem(FlatItem.Parse(item.ToText()));
        Assert.NotNull(back);
        var sample = Sample();
        Assert.Equal(sample.Title, back.Title);
        Assert.Equal(sample.Kind, back.Kind);
        Assert.Equal(sample.Words, back.Words);
        Assert.Equal(sample.App, back.App);
        Assert.Equal(sample.Where, back.Where);
        Assert.Equal(sample.Actions, back.Actions);
        Assert.Equal(sample.Log, back.Log);
        Assert.Equal(Created.ToString("yyyy-MM-dd HH:mm"), back.Created.ToString("yyyy-MM-dd HH:mm"));
    }

    [Fact]
    public void An_item_that_is_not_a_report_reads_as_none()
    {
        var task = FlatItem.Parse("""{ "schema": "list.json", "Title": "Fix the tap", "Done": false }""");
        Assert.Null(ReportFiles.FromItem(task));
    }

    [Fact]
    public void Sent_fills_the_issue_fields()
    {
        var item = ReportFiles.WithSent(ReportFiles.ToItem(Sample(), ReportStatus.NotSent(null)), 12, "https://github.com/KyleKeane/AxKit-reports/issues/12");
        Assert.Equal(ReportStatus.Sent, ReportFiles.Status(item));
        var text = item.ToText();
        Assert.Contains("\"https://github.com/KyleKeane/AxKit-reports/issues/12\"", text);
        Assert.Contains("\"Number\": \"12\"", text);
    }

    [Fact]
    public void Save_makes_the_folder_with_its_list_and_names_the_item_after_the_title()
    {
        var folder = Path.Combine(Path.GetTempPath(), "axkit-tests", "reports-" + Guid.NewGuid().ToString("N"));
        try
        {
            var first = ReportFiles.Save(Sample(), ReportStatus.NotSent("no network"), folder);
            var second = ReportFiles.Save(Sample() with { Words = "again" }, ReportStatus.Sent, folder);
            Assert.Equal("The list loses my place.json", Path.GetFileName(first));
            Assert.Equal("The list loses my place - 2.json", Path.GetFileName(second));

            var list = ListConfig.Parse(File.ReadAllText(Path.Combine(folder, ItemDocument.ListFile)));
            Assert.Empty(list.Problems);
            Assert.Equal(ReportFiles.Template.Select(f => f.Title), list.ItemFields.Select(f => f.Title));
            Assert.Equal(ReportKinds.Name(ReportKind.Feedback), FieldTypes.TextOf(list.ItemFields.First(f => f.Title == ReportFiles.KindField).Value));
            Assert.Equal(ReportStatus.Draft, FieldTypes.TextOf(list.ItemFields.First(f => f.Title == ReportFiles.StatusField).Value));
            // The three actions that set the kind, on Ctrl+1 to Ctrl+3.
            Assert.Equal(["Ctrl+1", "Ctrl+2", "Ctrl+3"], list.Actions!.Select(action => FieldTypes.TextOf(action!["key"])));
            Assert.All(list.Actions!, action => Assert.Equal("set", FieldTypes.TextOf(action!["does"])));

            // The item holds the link and its values, each a field of the list: no id is written into it (RP-6.9).
            var saved = FlatItem.Parse(File.ReadAllText(first));
            Assert.Empty(ItemView.Of(saved, list).Kept);

            // The unsent ones, and only those, oldest first.
            var unsent = ReportFiles.Unsent(folder);
            Assert.Equal([first], unsent.Select(entry => entry.Path));
            Assert.Equal("The list loses my place", unsent[0].Item.Title);
            Assert.Empty(ReportFiles.Unsent(Path.Combine(folder, "missing")));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void The_plain_report_puts_the_words_first_and_the_reporter_line_last()
    {
        var body = ReportBody.Markdown(Sample(), "5.1.0", Reporter);
        Assert.StartsWith("The list loses my place.\nAfter Ctrl+F the focus lands on the first item.\n\n### Context\n", body);
        Assert.Contains("- App and version: axFile 5.1.0, Windows 11 build 26200, NVDA 2025.3\n", body);
        Assert.Contains("- Where the focus was: Files, item 7 of 40\n", body);
        Assert.Contains("### Last actions\n\n```text\n12 s ago: Find, Ctrl+F\n11 s ago, said: 3 matches\n```\n", body);
        Assert.Contains("<details>\n<summary>Log lines</summary>\n\n```text\n14:29:58 Find: 3 matches for notes\n```\n\n</details>\n", body);
        Assert.EndsWith("\nSent from axKit 5.1.0 with F4; reporter 6f1c2d3e-4a5b-4c6d-8e7f-901234567890\n", body);
    }

    [Theory]
    [InlineData(ReportKind.Bug, "Bug report, axKit 5.9.0")]
    [InlineData(ReportKind.Feature, "Feature request, axKit 5.9.0")]
    [InlineData(ReportKind.Feedback, "Feedback, axKit 5.9.0")]
    public void The_issue_title_is_the_kind_and_the_version_and_never_the_users_words(ReportKind kind, string expected)
    {
        Assert.Equal(expected, ReportBody.IssueTitle(kind, " 5.9.0 "));
    }

    [Fact]
    public void The_issue_body_is_the_envelope_alone_and_holds_nothing_of_the_report_in_the_clear()
    {
        var report = Sample();
        var body = ReportBody.Sealed(report, "5.9.0", Reporter, ReportSealTests.Keys.Public);

        // One JSON object between the two lines of a code fence, and nothing else.
        Assert.StartsWith("```json\n{\n", body);
        Assert.EndsWith("\n}\n```\n", body);
        using var json = System.Text.Json.JsonDocument.Parse(body["```json\n".Length..^"```\n".Length]);
        Assert.Equal(11, json.RootElement.EnumerateObject().Count());

        // What is read without a key: who sent it (a random id), with which version, of which kind.
        var envelope = ReportSeal.Read(body);
        Assert.NotNull(envelope);
        Assert.Equal(Reporter, envelope.Reporter);
        Assert.Equal("5.9.0", envelope.Version);
        Assert.Equal("bug", envelope.Kind);

        // Nothing the user wrote and nothing the window added: no title, no words, no context line, no action, no log line.
        var title = ReportBody.IssueTitle(report.Kind, "5.9.0");
        foreach (var text in new[] { title, body })
        {
            Assert.DoesNotContain("loses", text);
            Assert.DoesNotContain("my place", text);
            Assert.DoesNotContain("focus lands", text);
            Assert.DoesNotContain("axFile", text);
            Assert.DoesNotContain("Windows 11", text);
            Assert.DoesNotContain("NVDA 2025.3", text);
            Assert.DoesNotContain("item 7 of 40", text);
            Assert.DoesNotContain("Ctrl+F", text);
            Assert.DoesNotContain("3 matches", text);
            Assert.DoesNotContain("14:29:58", text);
            Assert.DoesNotContain("Context", text);
            Assert.DoesNotContain("Sent from axKit", text);
        }

        // The maintainer's key gives the whole report back: its title and kind, then the plain report unchanged.
        var plain = ReportSeal.Open(body, ReportSealTests.Keys.Private);
        Assert.Equal(ReportBody.Plain(report, "5.9.0", Reporter), plain);
        Assert.StartsWith("Title: The list loses my place\nKind: Bug\n\nThe list loses my place.\nAfter Ctrl+F", plain);
        Assert.EndsWith(ReportBody.Markdown(report, "5.9.0", Reporter), plain);
    }

    [Fact]
    public void An_agreement_to_the_public_issues_of_earlier_versions_does_not_count_for_the_sealed_reports()
    {
        var file = Path.Combine(Path.GetTempPath(), "axkit-tests", "consent-" + Guid.NewGuid().ToString("N") + ".json");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        try
        {
            // What 5.1.0 to 5.8.0 recorded, the target "GitHub", and what the words after them recorded, the target
            // "GitHub, encrypted reports": neither counts.
            Assert.Equal(new[] { "GitHub", "GitHub, encrypted reports" }, ConsentTarget.GitHubReportsBefore.ToArray());
            Consent.Record(file, "axKit", "GitHub", "5.8.0", new DateTime(2026, 11, 8));
            Consent.Record(file, "axKit", "GitHub, encrypted reports", "5.9.0", new DateTime(2026, 11, 14));
            Assert.False(Consent.Given(file, "axKit", ConsentTarget.GitHubReports.Program));

            // Agreeing to the new words takes the old records out and counts from then on, as ReportFlow does it.
            foreach (var before in ConsentTarget.GitHubReportsBefore)
            {
                Consent.Withdraw(file, "axKit", before);
            }

            Consent.Record(file, "axKit", ConsentTarget.GitHubReports.Program, "6.0.0", new DateTime(2026, 12, 14));
            Assert.True(Consent.Given(file, "axKit", ConsentTarget.GitHubReports.Program));
            Assert.Equal("axKit, GitHub, reports encrypted for the maintainer, 14 December 2026, axKit 6.0.0", Consent.Line(Assert.Single(Consent.Read(file))));
        }
        finally
        {
            File.Delete(file);
        }

    }

    /// <summary>
    /// The words the user agrees to and the check box, whole (RP-6.6). An agreement is found by its target's name alone,
    /// so these words and that name go together: a test that fails here is a change of the words, which needs a new
    /// target, the old name joining <see cref="ConsentTarget.GitHubReportsBefore"/>, so that the user is asked again.
    /// </summary>
    [Fact]
    public void The_reports_consent_words_and_check_box_are_those_of_their_target()
    {
        const string Changed = "The reports' consent changed: give ConsentTarget.GitHubReports a new target name and add the old name to GitHubReportsBefore, so that a user who agreed to the old words is asked again; then pin the new words here.";
        Assert.True(ConsentTarget.GitHubReports.Program == "GitHub, reports encrypted for the maintainer", Changed);
        Assert.True(ConsentTarget.GitHubReports.Work ==
            "Your report is encrypted on your computer before it is sent. It is stored as an issue in a private repository on GitHub. The token inside every copy of axKit that posts reports can also read and change that repository's issues, so the encryption is what keeps your report private: only the maintainer's key can read it. "
            + "The maintainer may use tools of his choice to process reports, such as AI assistants, which then receive what a report holds. "
            + "GitHub, a Microsoft company, stores the encrypted text and sees when and from which network address it was sent. "
            + "It is posted with axKit's reporter token, never with an account of yours, and carries, not encrypted, a random id of this install, axKit's version, the report's kind and the time it was sent. Nothing in it is meant to name you or your files unless you write it or check the box for more detail. "
            + "The maintainer may quote or summarise a report in axKit's public repository when fixing it, without anything that identifies you.",
            Changed);
        Assert.True(ConsentTarget.GitHubReportsBox ==
            "I understand that my report is sent encrypted to a private repository on GitHub, that only the maintainer's key can open it, that the maintainer may use tools of his choice to process it, such as AI assistants, and that GitHub's terms apply to what GitHub stores",
            Changed);
        Assert.DoesNotContain(ConsentTarget.GitHubReports.Program, ConsentTarget.GitHubReportsBefore);
    }

    /// <summary>
    /// The window's gate, read from its source as SensitiveCallSiteTests reads sources (RP-6.6): whether the reports
    /// were agreed to and what Send records name the current target alone, and Send takes out every earlier target.
    /// </summary>
    [Fact]
    public void The_report_flow_asks_and_records_under_the_current_target_alone()
    {
        var text = File.ReadAllText(Path.Combine(AxKit.TestShared.SourceTexts.RepositoryRoot(), "src", "AxKit.Forms", "ReportFlow.cs"));
        var given = System.Text.RegularExpressions.Regex.Matches(text, @"Consent\.Given\(([^()]*)\)").Select(match => match.Groups[1].Value).ToList();
        var recorded = System.Text.RegularExpressions.Regex.Matches(text, @"Consent\.Record\(([^()]*)\)").Select(match => match.Groups[1].Value).ToList();
        var withdrawn = System.Text.RegularExpressions.Regex.Matches(text, @"Consent\.Withdraw\(([^()]*)\)").Select(match => match.Groups[1].Value).ToList();
        Assert.Equal("AppPaths.ConsentFile, ReportsConsentApp, ConsentTarget.GitHubReports.Program", Assert.Single(given));
        Assert.Equal("AppPaths.ConsentFile, ReportsConsentApp, ConsentTarget.GitHubReports.Program, BundleInfo.Version, DateTime.Now", Assert.Single(recorded));
        Assert.Equal("AppPaths.ConsentFile, ReportsConsentApp, before", Assert.Single(withdrawn));
        Assert.Contains("foreach (var before in ConsentTarget.GitHubReportsBefore)", text, StringComparison.Ordinal);
        Assert.Contains("Consent = ConsentTarget.GitHubReportsBox,", text, StringComparison.Ordinal);
        Assert.True(text.IndexOf("foreach (var before in ConsentTarget.GitHubReportsBefore)", StringComparison.Ordinal) < text.IndexOf("Consent.Record(", StringComparison.Ordinal), "The earlier targets are taken out before the new one is recorded.");
    }

    [Fact]
    public void A_list_made_when_reports_were_public_gets_the_new_notes_and_keeps_what_the_user_set()
    {
        var folder = Path.Combine(Path.GetTempPath(), "axkit-tests", "reports-" + Guid.NewGuid().ToString("N"));
        try
        {
            ReportFiles.EnsureList(folder);
            var file = Path.Combine(folder, ItemDocument.ListFile);
            var made = File.ReadAllText(file);
            Assert.Contains("sent encrypted to a private repository", made);
            Assert.DoesNotContain("public", made);
            Assert.DoesNotContain("Open on GitHub", made);

            // A list whose Notes are still the words of an earlier version (the public issue, then the repository
            // "that only the maintainer can read"), with an action the user added.
            var list = ListConfig.Parse(made);
            var mine = new System.Text.Json.Nodes.JsonObject { ["name"] = "Mine", ["key"] = "Ctrl+7", ["does"] = "open", ["open"] = "Issue" };
            Assert.Equal(
                new[]
                {
                    "Your reports to axKit's maintainer, from F4 in any window: each one is saved here first, then sent to GitHub as a public issue; Status says whether it went, and Issue is its address once it has. Delete removes a report from this list only.",
                    "Your reports to axKit's maintainer, from F4 in any window: each one is saved here first, as you wrote it, then sent encrypted to a private repository on GitHub that only the maintainer can read; Status says whether it went, and Number is the report's number there, to quote to the maintainer. Delete removes a report from this list only.",
                },
                ReportFiles.ListNotesBefore.ToArray());
            foreach (var before in ReportFiles.ListNotesBefore)
            {
                var old = list.WithDetail("Notes", System.Text.Json.Nodes.JsonValue.Create(before))
                    .WithExtra(ListConfig.ActionsKey, new System.Text.Json.Nodes.JsonArray([.. list.Actions!.Select(action => action!.DeepClone()), mine.DeepClone()]));
                File.WriteAllText(file, old.ToText());
                ReportFiles.EnsureList(folder);
                var after = File.ReadAllText(file);
                Assert.DoesNotContain("public issue", after);
                Assert.DoesNotContain("that only the maintainer can read", after);
                Assert.Contains("\"Mine\"", after);
                Assert.Equal(ReportFiles.ListNotes, ListConfig.Parse(after).Detail("Notes"));
            }

            // Notes the user wrote themselves stay.
            File.WriteAllText(file, list.WithDetail("Notes", System.Text.Json.Nodes.JsonValue.Create("My own words")).ToText());
            ReportFiles.EnsureList(folder);
            Assert.Contains("My own words", File.ReadAllText(file));

            // A list.json changed into something that is no list is the user's: left as it is.
            File.WriteAllText(file, "{ \"mine\": true }");
            ReportFiles.EnsureList(folder);
            Assert.Equal("{ \"mine\": true }", File.ReadAllText(file));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void A_list_of_the_earlier_format_is_converted_so_that_its_waiting_reports_are_still_sent()
    {
        // The reports list an earlier version of axKit made, with a report that waits and its id beside its fields.
        var above = Path.Combine(Path.GetTempPath(), "axkit-tests", "reports-" + Guid.NewGuid().ToString("N"));
        var folder = Path.Combine(above, "reports");
        Directory.CreateDirectory(folder);
        try
        {
            File.WriteAllText(Path.Combine(folder, "list.json"), """
                {
                  "format": "axkit-list 1",
                  "fields": [ { "title": "Notes", "type": "longtext", "value": "My reports." } ],
                  "new item": [
                    { "title": "Kind", "type": "choice", "value": "Feedback", "options": ["Bug", "Feature request", "Feedback"] },
                    { "title": "Report", "type": "longtext", "value": "" },
                    { "title": "Created", "type": "datetime", "value": "" },
                    { "title": "Status", "type": "text", "value": "Draft" }
                  ],
                  "keys": { "1": { "name": "Make it a bug", "set": { "Kind": "Bug" } } }
                }
                """);
            var waiting = Path.Combine(folder, "It froze.json");
            File.WriteAllText(waiting, """
                {
                  "format": "axkit-item 1",
                  "fields": [
                    { "title": "Title", "type": "text", "value": "It froze" },
                    { "title": "Kind", "type": "choice", "value": "Bug", "options": ["Bug", "Feature request", "Feedback"] },
                    { "title": "Report", "type": "longtext", "value": "The window froze." },
                    { "title": "Created", "type": "datetime", "value": "2026-11-01T10:00" },
                    { "title": "Status", "type": "text", "value": "Not sent yet: no network" }
                  ],
                  "reportId": "0123456789abcdef0123456789abcdef"
                }
                """);
            // Nothing of the shape now reads it before the conversion.
            Assert.Empty(ReportFiles.Unsent(folder));

            ReportFiles.EnsureList(folder);

            var unsent = ReportFiles.Unsent(folder);
            Assert.Equal([waiting], unsent.Select(entry => entry.Path));
            Assert.Equal("The window froze.", ReportFiles.FromItem(unsent[0].Item)!.Words);
            Assert.Equal(ReportKind.Bug, ReportFiles.FromItem(unsent[0].Item)!.Kind);
            // What an earlier version wrote into the file beside the fields is kept as it was.
            Assert.Equal("0123456789abcdef0123456789abcdef", unsent[0].Item.Text("reportId"));
            var list = ListConfig.Parse(File.ReadAllText(Path.Combine(folder, "list.json")));
            Assert.Equal("My reports.", list.Detail("Notes"));
            Assert.Equal(["Kind", "Report", "Created", "Status"], list.ItemFields.Select(field => field.Title));
            Assert.Single(list.Actions!);

            // The copy kept beside the folder holds the files as they were.
            var copy = Path.Combine(above, "reports, before conversion");
            Assert.Contains("axkit-item 1", File.ReadAllText(Path.Combine(copy, "It froze.json")));
            Assert.Contains("axkit-list 1", File.ReadAllText(Path.Combine(copy, "list.json")));

            // Asked again, nothing is converted or copied a second time.
            ReportFiles.EnsureList(folder);
            Assert.False(Directory.Exists(Path.Combine(above, "reports, before conversion 2")));
        }
        finally
        {
            Directory.Delete(above, recursive: true);
        }
    }

    [Fact]
    public void A_body_without_actions_or_log_has_no_empty_sections_and_a_fence_inside_a_line_is_defused()
    {
        var report = Sample() with { Actions = ["said: ``` three backticks"], Log = [], Where = " " };
        var body = ReportBody.Markdown(report, "5.1.0", Reporter);
        Assert.DoesNotContain("Log lines", body);
        Assert.DoesNotContain("Where the focus was", body);
        Assert.Contains("said: ''' three backticks", body);
    }
}
