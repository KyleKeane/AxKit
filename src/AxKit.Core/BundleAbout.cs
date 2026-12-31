using AxKit.Core.Updates;

namespace AxKit.Core;

/// <summary>
/// The About submenu of the Help menu (docs/axKit/SPEC.md AX-9.9), the same in every window: Version (with the
/// window's latest-release state), Licence, Attribution and the axKit guide (docs/axKit/README.md, embedded by
/// AxKit.Core.csproj), each the text of a notice; axKit on GitHub is <see cref="UpdateCheck.RepositoryPage"/>. The
/// Licence notice is NOTICE.md, the terms and the disclaimer; the LICENSE file beside it is the AGPL itself.
/// </summary>
public static class BundleAbout
{
    public static string VersionTitle => $"axKit {BundleInfo.Version}";

    /// <param name="latestRelease">The window's latest-release state: "axKit 2.9.0 (this version)", "not checked yet", "checking…".</param>
    public static string Version(string latestRelease) =>
        $"axKit {BundleInfo.Version}.\n" +
        (PackageIdentity.IsPackaged ? $"Installed from the Microsoft Store, which keeps it current by itself (the package {PackageIdentity.FullName}; {StoreListing.WebUrl}).\n" : string.Empty) +
        TextHoles.Fill(StandaloneWords, ("apps", string.Join(", ", Dispatch.Apps.Where(app => !app.IsAccessLayer).Select(app => app.Name)))) +
        TextHoles.Fill(LayersWords, ("layers", string.Join(", ", Dispatch.Apps.Where(app => app.IsAccessLayer).Select(app => TextHoles.Fill(LayerWords, ("app", app.Name), ("program", app.AccessLayerFor)))))) +
        "The axKit guide below says what each app is.\n\n" +
        $"Latest release on GitHub: {latestRelease}\nReleases: {UpdateCheck.ReleasesPage}\n\n" +
        TextHoles.Fill(FilesWords, ("folder", AppPaths.SettingsFolder), ("files", string.Join(", ", Dispatch.Apps.Select(app => app.Name + ".json"))), ("logs", AppPaths.LogsFolder));

    // The sentences of the version text that take the apps' names, each a constant with named holes that TextHoles
    // fills: apps and layers, the names in a row; app and program, one access layer and the program it is over;
    // folder and logs, the two folders; files, the settings files' names.
    private const string StandaloneWords = "Standalone apps, which need only Windows: {apps}.\n";
    private const string LayersWords = "Access layers, which only show and pass on the work of a program you install, under its maker's terms: {layers}. About, Licence has the reminders and what you have agreed to.\n";
    private const string LayerWords = "{app} for {program}";
    private const string FilesWords = "Settings: {folder}, one file per app ({files})\nLogs: {logs}";

    public const string LicenceTitle = "Licence";

    /// <summary>NOTICE.md, embedded by AxKit.Core.csproj: the AGPL notice, the additional terms of the licence's section 7 and the disclaimer in full words, the same page as the repository's and the zip's; LICENSE is the licence itself.</summary>
    public static string Licence() => EmbeddedText.Read(typeof(BundleAbout).Assembly, "Notice.md", "NOTICE.md");

    /// <summary>
    /// About, Licence (AX-11.8): NOTICE.md, then what the user has agreed to on this computer, one line each, so that the
    /// record needs no menu of its own. An agreement to the reports' earlier words (<see cref="ConsentTarget.GitHubReportsBefore"/>)
    /// counts for nothing, nor does one under a name no app has now, which no window takes back: neither is listed
    /// (<see cref="Counts"/>). <paramref name="wordsForMark"/> gives, for a record's mark, the words to say in place of its target, or null (the window's own names, worked out as About opens, never kept). Deleting consent.json forgets every agreement at once, which the last line says.
    /// </summary>
    public static string LicenceWithAgreements(IReadOnlyList<ConsentRecord> agreed, Func<string, string?>? wordsForMark = null)
    {
        var counted = agreed.Where(Counts).ToList();
        return Licence().TrimEnd() + "\n\n## What you have agreed to on this computer\n\n" +
            (counted.Count == 0
                ? "Nothing yet."
                : string.Join("\n", counted.Select(item => "- " + Consent.Line(item, item.Mark is { Length: > 0 } mark ? wordsForMark?.Invoke(mark) : null)))) +
            $"\n\nDeleting consent.json in {AppPaths.SettingsFolder} forgets every agreement at once: each program's first connection, each update's terms, the reports, the folders and repositories you trusted, the actions of your lists and the files of Claude's working folder, so that each is asked again.\n";
    }

    /// <summary>
    /// Whether an agreement still counts: one of an app of <see cref="Dispatch.Apps"/>, of the whole bundle (its reports
    /// by their present words alone), of an update, or of AI help, which every window shares.
    /// </summary>
    private static bool Counts(ConsentRecord item) => item.App switch
    {
        Consent.BundleApp => !ConsentTarget.GitHubReportsBefore.Contains(item.Target),
        Consent.UpdateApp or Ai.AiFolderCheck.ConsentApp => true,
        _ => Dispatch.ByName(item.App) is not null,
    };

    public const string AttributionTitle = "Attribution";

    public const string Attribution = """
        axKit is made by Dr. Kyle Keane, www.kylekeane.com.
        Everything you type in axChatCloud goes to Claude Code and, through it, to Anthropic under Anthropic's own terms; the developer has no access to it. axKit is an independent project, not affiliated with or endorsed by Anthropic. Claude and Claude Code are products of Anthropic.
        axKit is built with .NET and Windows Forms and uses no third-party packages; About, Third-party notices names what the program carries from others, and About, Privacy everything axKit contacts.
        """;

    public const string PrivacyTitle = "Privacy";

    /// <summary>PRIVACY.md, embedded by AxKit.Core.csproj: what axKit sends anywhere and when, the same page as the repository's and the zip's.</summary>
    public static string Privacy() => EmbeddedText.Read(typeof(BundleAbout).Assembly, "Privacy.md", "PRIVACY.md");

    public const string NoticesTitle = "Third-party notices";

    /// <summary>THIRD-PARTY-NOTICES.md, embedded by AxKit.Core.csproj: the .NET runtime and Windows Forms inside the program, and their licence.</summary>
    public static string Notices() => EmbeddedText.Read(typeof(BundleAbout).Assembly, "ThirdPartyNotices.md", "THIRD-PARTY-NOTICES.md");

    public const string GuideTitle = "axKit guide";

    /// <summary>docs/axKit/README.md, the guide shipped in the zip: install, start, update, remove.</summary>
    public static string Guide() => EmbeddedText.Read(typeof(BundleAbout).Assembly, "AxKitGuide.md", "docs/axKit/README.md");

    public const string SoundsPageTitle = "Sounds";

    /// <summary>
    /// docs/axKit/sounds.md, embedded by AxKit.Core.csproj: every sound of axKit in a user's words, what is heard,
    /// when, and the switch that turns it off; written by tools/sounds-page.ps1 from the file the sounds come from, so
    /// that it follows when a sound changes. Help, Sounds in every window shows it. Named "page": the word Sounds with a
    /// full stop after it reads, in the sources, as a sound played outside the door (EventDoorTests).
    /// </summary>
    public static string SoundsPage() => EmbeddedText.Read(typeof(BundleAbout).Assembly, "SoundsPage.md", "docs/axKit/sounds.md");
}
