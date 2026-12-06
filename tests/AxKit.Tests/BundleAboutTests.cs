using AxKit.Core;
using AxKit.Core.Updates;

namespace AxKit.Tests;

/// <summary>The About sections of the axKit menu (docs/axKit/SPEC.md AX-9.9): the version text names every app, from the one list, so that it never goes stale again (it named four of nine until 2026-10-23).</summary>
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
        // The licence notice is NOTICE.md (2026-10-29): the AGPL, its section 7 terms and the disclaimer.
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
        // The second look at 2032522e, L1: what deleting the file forgets, in one sentence.
        Assert.EndsWith(
            "Deleting consent.json in " + Path.GetDirectoryName(AppPaths.ConsentFile) + " forgets every agreement at once: each program's first connection, each update's terms, the reports, the folders and repositories you trusted, the actions of your lists and the files of Claude's working folder, so that each is asked again.\n",
            BundleAbout.LicenceWithAgreements([]));
        Assert.Contains("Nothing yet.", BundleAbout.LicenceWithAgreements([]));
        var text = BundleAbout.LicenceWithAgreements([new ConsentRecord(Consent.ChatCloudApp, "Claude Code", "4.0.0", new DateTime(2026, 10, 31))]);
        Assert.Contains("- axChatCloud, Claude Code, 31 October 2026, axKit 4.0.0", text);
    }

    /// <summary>
    /// The second look at 2032522e, M2 (bundle AX-11.5a): the list of agreements holds folders, repositories and files,
    /// so wherever a window shows it, the menu item is withheld from the AI tools and the notice's text is not given to
    /// them; and that mark of the notice lasts through what the window base does to a notice as it shows it. The window
    /// itself is checked by tests/scripts/mcp/01-read-and-pair.
    /// </summary>
    [Fact]
    public void The_list_of_agreements_is_shown_only_withheld_from_the_AI_tools()
    {
        var root = AxKit.TestShared.SourceTexts.RepositoryRoot();
        var shown = Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal) && Path.GetFileName(file) != "BundleAbout.cs")
            .SelectMany(file => File.ReadLines(file).Where(line => line.Contains("LicenceWithAgreements(", StringComparison.Ordinal)))
            .ToList();
        Assert.NotEmpty(shown);
        Assert.All(shown, line =>
        {
            Assert.Contains("CommandPalette.NeverForAiTools(", line, StringComparison.Ordinal);
            Assert.Contains("NotForAiTools = true", line, StringComparison.Ordinal);
        });

        var notice = AxKit.Forms.Notice.Plain(BundleAbout.LicenceTitle, "the list") with { NotForAiTools = true };
        Assert.True(notice.ByUser().NotForAiTools);
        Assert.True(AxKit.Forms.Notice.AsShown(notice.ByUser(), followsAnswer: true, forAiTool: false, userKey: null).NotForAiTools);
        Assert.True(notice.Replacing(AxKit.Forms.Notice.Plain("Asked", "x")).NotForAiTools);
        Assert.False(AxKit.Forms.Notice.Plain("Version", "x").NotForAiTools);
    }

    [Fact]
    public void Privacy_and_the_notices_are_the_shipped_pages()
    {
        // The pages the zip ships, embedded whole (2026-10-25): the update check, its setting, and .NET's licence.
        Assert.StartsWith("# Privacy", BundleAbout.Privacy());
        Assert.Contains("Check for updates at start", BundleAbout.Privacy());
        Assert.Contains("Copyright (c) .NET Foundation and Contributors", BundleAbout.Notices());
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
