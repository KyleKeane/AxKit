using AxKit.Core;
using AxKit.Core.Updates;

namespace AxKit.Tests;

/// <summary>
/// The About sections of the axKit menu (docs/axKit/SPEC.md AX-9.9): the version text names every app, from the one
/// list, so that it never goes stale; and every page the About and Help menus show from a file is that file whole.
/// </summary>
[Trait("Holds", "documents")]
[Trait("Holds", "tools-door")]
public sealed class BundleAboutTests
{
    [Fact]
    public void The_version_text_names_every_app_and_its_settings_file()
    {
        var text = BundleAbout.Version("not checked yet");
        foreach (var app in Dispatch.Apps)
        {
            Assert.Contains(app.Name, text);
            Assert.Contains(app.Name + ".json", text);
        }

        Assert.Contains("not checked yet", text);
        Assert.Contains(UpdateCheck.ReleasesPage, text);
    }

    [Fact]
    public void The_licence_and_attribution_name_the_maker_and_the_terms()
    {
        // The licence notice is NOTICE.md: the AGPL, its section 7 terms and the disclaimer.
        Assert.StartsWith("# Licence and reminders", BundleAbout.Licence());
        Assert.Contains("not a product or a service", BundleAbout.Licence());
        Assert.Contains("GNU Affero General Public License", BundleAbout.Licence());
        Assert.Contains("WITHOUT ANY WARRANTY", BundleAbout.Licence());
        Assert.Contains("Dr. Kyle Keane", BundleAbout.Attribution);
        Assert.Contains("no third-party packages", BundleAbout.Attribution);
    }

    /// <summary>AX-11.8: About, Licence ends with what was agreed to on this computer, with no menu of its own.</summary>
    [Fact]
    public void The_licence_notice_ends_with_what_was_agreed()
    {
        // What deleting the file forgets, in one sentence.
        Assert.EndsWith(
            "Deleting consent.json in " + Path.GetDirectoryName(AppPaths.ConsentFile) + " forgets every agreement at once: each program's first connection, each update's terms, the reports, the folders and repositories you trusted, the actions of your lists and the files of Claude's working folder, so that each is asked again.\n",
            BundleAbout.LicenceWithAgreements([]));
        Assert.Contains("Nothing yet.", BundleAbout.LicenceWithAgreements([]));
        var text = BundleAbout.LicenceWithAgreements([new ConsentRecord(FolderTrust.App, "Claude Code", "4.0.0", new DateTime(2026, 10, 31))]);
        Assert.Contains("- axChatCloud, Claude Code, 31 October 2026, axKit 4.0.0", text);

        // An agreement to the reports' earlier words counts for nothing, so it is not listed; the current one is.
        var reports = BundleAbout.LicenceWithAgreements(
        [
            new ConsentRecord("axKit", "GitHub", "5.8.0", new DateTime(2026, 11, 8)),
            new ConsentRecord("axKit", "GitHub, encrypted reports", "5.10.0", new DateTime(2026, 11, 18)),
            new ConsentRecord("axKit", ConsentTarget.GitHubReports.Program, "6.0.0", new DateTime(2026, 12, 14)),
        ]);
        Assert.DoesNotContain("- axKit, GitHub, 8 November 2026", reports);
        Assert.DoesNotContain("- axKit, GitHub, encrypted reports", reports);
        Assert.Contains("- axKit, GitHub, reports encrypted for the maintainer, 14 December 2026, axKit 6.0.0", reports);
        Assert.Contains("Nothing yet.", BundleAbout.LicenceWithAgreements([new ConsentRecord("axKit", "GitHub, encrypted reports", "5.10.0", new DateTime(2026, 11, 18))]));
    }

    /// <summary>
    /// AX-11.8: an agreement kept under a name no app has now (a name an app had before, an app that left) counts for
    /// nothing and no window takes it back, so it is not listed; every app's own, the bundle's, an update's and AI
    /// help's are.
    /// </summary>
    [Fact]
    public void The_licence_notice_lists_no_agreement_under_a_name_no_app_has()
    {
        var when = new DateTime(2026, 11, 18);
        ConsentRecord Kept(string app) => new(app, "something agreed to", "6.0.0", when);
        string[] listed = [.. Dispatch.Apps.Select(app => app.ConsentApp), Consent.BundleApp, Consent.UpdateApp, AxKit.Core.Ai.AiFolderCheck.ConsentApp];
        string[] before = ["axClaude", "axTask", "a name no app has"];
        var text = BundleAbout.LicenceWithAgreements([.. before.Concat(listed).Select(Kept)]);
        Assert.All(listed, app => Assert.Contains("\n- " + Consent.Line(Kept(app)), text, StringComparison.Ordinal));
        Assert.All(before, app => Assert.DoesNotContain("\n- " + app + ",", text, StringComparison.Ordinal));
        Assert.Contains("Nothing yet.", BundleAbout.LicenceWithAgreements([Kept("axClaude")]), StringComparison.Ordinal);
    }

    /// <summary>
    /// Bundle AX-11.5a: the list of agreements holds folders, repositories and files, so wherever a window shows it,
    /// the menu item is withheld from axKit Tools and the notice's text is not given to them; and that mark of the
    /// notice lasts through what the window base does to a notice as it shows it. The window itself is checked by
    /// tests/scripts/mcp/01-read-and-pair.
    /// </summary>
    [Fact]
    public void The_list_of_agreements_is_shown_only_withheld_from_axKit_Tools()
    {
        var root = AxKit.TestShared.SourceTexts.RepositoryRoot();
        var shown = Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal) && Path.GetFileName(file) != "BundleAbout.cs")
            .SelectMany(file => File.ReadLines(file).Where(line => line.Contains("LicenceWithAgreements(", StringComparison.Ordinal)))
            .ToList();
        Assert.NotEmpty(shown);
        Assert.All(shown, line =>
        {
            Assert.Contains("CommandPalette.NeverForAxKitTools(", line, StringComparison.Ordinal);
            Assert.Contains("NotForAxKitTools = true", line, StringComparison.Ordinal);
        });

        var notice = AxKit.Forms.Notice.Plain(BundleAbout.LicenceTitle, "the list") with { NotForAxKitTools = true };
        Assert.True(notice.ByUser().NotForAxKitTools);
        Assert.True(AxKit.Forms.Notice.AsShown(notice.ByUser(), followsAnswer: true, forToolCaller: false, afterModalLoop: false, userMoment: true).NotForAxKitTools);
        Assert.True(notice.Replacing(AxKit.Forms.Notice.Plain("Asked", "x")).NotForAxKitTools);
        Assert.False(AxKit.Forms.Notice.Plain("Version", "x").NotForAxKitTools);
    }

    [Fact]
    public void Privacy_and_the_notices_are_the_shipped_pages()
    {
        // The pages the zip ships, embedded whole: the update check, its setting, and .NET's licence.
        Assert.StartsWith("# Privacy", BundleAbout.Privacy());
        Assert.Contains("Check for updates at start", BundleAbout.Privacy());
        Assert.Contains("Copyright (c) .NET Foundation and Contributors", BundleAbout.Notices());
    }

    /// <summary>Help, Sounds shows the generated page of the sounds, embedded whole: its heading and a line with a switch.</summary>
    [Fact]
    public void The_sounds_page_is_the_generated_page()
    {
        var page = BundleAbout.SoundsPage();
        Assert.StartsWith("# The sounds of axKit", page);
        Assert.Contains("Switch: ", page);
        Assert.Equal("Sounds", BundleAbout.SoundsPageTitle);
    }

    /// <summary>
    /// Every page the About and Help menus show from a file of the repository is that file whole, as a window shows it
    /// (EmbeddedText.Shown leaves out the scripts' marker lines): a file embedded under another's name in
    /// AxKit.Core.csproj, a page read from the wrong name or cut short fails here. Whether a generated page is current
    /// with its sources is its own script's -Check in the quick checks (the sounds page: tools/sounds-page.ps1); this
    /// test holds that the window shows the page the repository holds.
    /// </summary>
    [Fact]
    public void Every_page_the_menus_show_is_its_file_whole()
    {
        var root = AxKit.TestShared.SourceTexts.RepositoryRoot();
        (string Shown, string Source)[] pages =
        [
            (BundleAbout.Licence(), "NOTICE.md"),
            (BundleAbout.Privacy(), "PRIVACY.md"),
            (BundleAbout.Notices(), "THIRD-PARTY-NOTICES.md"),
            (BundleAbout.Guide(), "docs/axKit/README.md"),
            (BundleAbout.SoundsPage(), "docs/axKit/sounds.md"),
        ];
        foreach (var (shown, file) in pages)
        {
            var written = EmbeddedText.Shown(File.ReadAllText(Path.Combine(root, file.Replace('/', Path.DirectorySeparatorChar))));
            Assert.True(shown == written, $"The page shown for {file} is not that file whole: see its line in src/AxKit.Core/AxKit.Core.csproj and its member of BundleAbout.");
        }
    }

    [Fact]
    public void The_privacy_page_names_the_addresses_the_code_contacts()
    {
        // The page follows the code: the update check's address and the installers Install it now runs, from the
        // places that hold them, so that changing one without the page fails here.
        var privacy = BundleAbout.Privacy();
        Assert.Contains(UpdateCheck.LatestReleaseApi, privacy);
        Assert.Contains(ProgramInstall.ClaudeCode.PowerShellCommand!, privacy);
        Assert.Contains("--source winget", privacy);
        // axChatLocal's download of the model (docs/axChatLocal/SPEC.md CH-10.4a): its first address, and the hosts a
        // redirect may send it on to.
        Assert.Contains(AxChatLocal.Core.ModelDownload.Ministral.Address.AbsoluteUri, privacy);
        Assert.Contains("`hf.co`", privacy);
        foreach (var program in new[] { ProgramInstall.Git, ProgramInstall.KeePassXC, ProgramInstall.PowerShell7, ProgramInstall.ClaudeCode, ProgramInstall.LlamaCpp })
        {
            Assert.Contains(program.Name, privacy);
            if (program.WingetId is { } id)
            {
                Assert.Contains($"`{id}`", privacy);
            }
        }
    }
}
