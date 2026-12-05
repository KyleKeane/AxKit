using AxKit.Core;

namespace AxKit.Tests;

/// <summary>Which app a command line starts (docs/axKit/SPEC.md AX-1.1 to AX-1.3).</summary>
public sealed class DispatchTests
{
    private static readonly string Folder = Path.GetTempPath();

    [Fact]
    public void NoArgumentsStartAxChatCloud()
    {
        var launch = Dispatch.Decide([]);
        Assert.Equal(Dispatch.AxChatCloud, launch.App);
        Assert.Empty(launch.Arguments);
        Assert.Null(launch.Error);
    }

    /// <summary>The Store's copy: the package entry a process was started from gives the verb (docs/axKit/store-distribution.md 3.2).</summary>
    [Fact]
    public void PackageEntryGivesTheVerbWhenTheCommandLineHasNone()
    {
        Assert.Equal(["down"], Dispatch.WithApplicationVerb([], "AxDown"));
        Assert.Equal(["down", "notes.md"], Dispatch.WithApplicationVerb(["notes.md"], "AxDown"));
        Assert.Equal(["start"], Dispatch.WithApplicationVerb([], "AxStart"));

        // Windows passed the entry's own parameters as well: nothing is added twice.
        Assert.Equal(["down", "notes.md"], Dispatch.WithApplicationVerb(["down", "notes.md"], "AxDown"));
        Assert.Equal(["start", "--hidden"], Dispatch.WithApplicationVerb(["start", "--hidden"], "AxStart"));
        Assert.Equal(["Down", "notes.md"], Dispatch.WithApplicationVerb(["Down", "notes.md"], "AxDown"));

        // The first entry ("AxKit"), no entry, an unknown entry, or a word of the bundle's first: the command line as it is.
        Assert.Equal(["down", "notes.md"], Dispatch.WithApplicationVerb(["down", "notes.md"], "AxKit"));
        Assert.Equal(["notes.md"], Dispatch.WithApplicationVerb(["notes.md"], "AxKit"));
        Assert.Equal(["notes.md"], Dispatch.WithApplicationVerb(["notes.md"], null));
        Assert.Equal(["notes.md"], Dispatch.WithApplicationVerb(["notes.md"], "Nothing"));
        Assert.Equal(["--version"], Dispatch.WithApplicationVerb(["--version"], "AxDown"));
        Assert.Equal(["apps"], Dispatch.WithApplicationVerb(["apps"], "AxDown"));
    }

    /// <summary>The console commands of the Store's package all run through its first entry; the command's own name, the command line's first word, says the app (AX-13.2).</summary>
    [Fact]
    public void ConsoleCommandNameGivesTheVerbBeforeTheEntryDoes()
    {
        Assert.Equal("json", Dispatch.VerbOfProgramName(@"D:\WindowsApps\axJSON.exe"));
        Assert.Equal("git", Dispatch.VerbOfProgramName("AXGIT.EXE"));
        Assert.Null(Dispatch.VerbOfProgramName(@"D:\WindowsApps\axKit.exe"));
        Assert.Null(Dispatch.VerbOfProgramName(@"C:\Program Files\WindowsApps\axKit.axKit_5.2.1.0_x64__abc\AxKit.exe"));
        Assert.Null(Dispatch.VerbOfProgramName(null));

        Assert.Equal(["json", "data.json"], Dispatch.WithApplicationVerb(["data.json"], "AxKit", @"C:\WindowsApps\axJSON.exe"));
        Assert.Equal(["calc"], Dispatch.WithApplicationVerb([], "AxKit", @"C:\WindowsApps\axCalc.exe"));
        Assert.Equal(["data.json"], Dispatch.WithApplicationVerb(["data.json"], "AxKit", @"C:\WindowsApps\axKit.exe"));
        // The command's name wins over the entry it hangs on.
        Assert.Equal(["media", "song.mp3"], Dispatch.WithApplicationVerb(["song.mp3"], "AxDown", @"C:\WindowsApps\axMedia.exe"));
    }

    [Fact]
    public void TheStoreHasAtMostEightEntriesAndAxChatCloudIsOne()
    {
        var entries = Dispatch.Apps.Where(app => app.StoreEntry).ToList();
        Assert.InRange(entries.Count, 1, 8);
        Assert.Contains(entries, app => app.Verb == Dispatch.AxChatCloud);
        // A startup task hangs on an entry (AX-13.2): an app that starts at sign-in without one has no sign-in start in
        // the Store's copy and is started from another window there (AX-13.4). Since 2026-11-11 axHelp has axGIT's
        // entry (the user's choice) and every such app has one; a new app without one is added here on purpose.
        Assert.Empty(Dispatch.Apps.Where(app => app.AtSignIn && !app.StoreEntry).Select(app => app.Name));
        Assert.Contains(entries, app => app.Verb == Dispatch.AxHelp);
    }

    [Fact]
    public void TestsRunOutsideAPackage()
    {
        Assert.False(PackageIdentity.IsPackaged);
        Assert.Null(PackageIdentity.ApplicationId);
        Assert.Equal(Environment.ProcessPath, PackageIdentity.ProgramPath);
        Assert.EndsWith(@"\Microsoft\WindowsApps\axKit.exe", PackageIdentity.AliasPath);
        Assert.Equal("ms-windows-store://pdp/?productid=9PK01L2K5000", StoreListing.PageUri);
    }

    [Fact]
    public void ListingSaysWhichAppsStartAtSignIn()
    {
        var listing = System.Text.Json.JsonDocument.Parse(Dispatch.ListingJson());
        var atSignIn = listing.RootElement.EnumerateArray()
            .Where(app => app.GetProperty("atSignIn").GetBoolean())
            .Select(app => app.GetProperty("verb").GetString()!)
            .ToArray();
        Assert.Equal([Dispatch.AxStart, Dispatch.AxClip, Dispatch.AxHelp], atSignIn);
    }

    [Fact]
    public void VerbNamesTheAppAndPassesTheRestOn()
    {
        var launch = Dispatch.Decide(["claude", Folder, "--record", "x.vt"]);
        Assert.Equal(Dispatch.AxChatCloud, launch.App);
        Assert.Equal([Folder, "--record", "x.vt"], launch.Arguments);

        launch = Dispatch.Decide(["down", "notes.md"]);
        Assert.Equal(Dispatch.AxDown, launch.App);
        Assert.Equal(["notes.md"], launch.Arguments);

        // axGIT is always named by its verb: a folder alone still means axChatCloud (docs/axGIT/SPEC.md AG-1.1).
        launch = Dispatch.Decide(["git", Folder]);
        Assert.Equal(Dispatch.AxGit, launch.App);
        Assert.Equal([Folder], launch.Arguments);
        Assert.Equal(Dispatch.AxChatCloud, Dispatch.Decide([Folder]).App);
        Assert.Contains(Dispatch.Apps, app => app.Verb == Dispatch.AxGit && app.Name == "axGIT");
        launch = Dispatch.Decide(["terminal", Folder]);
        Assert.Equal(Dispatch.AxTerminal, launch.App);
        Assert.Equal([Folder], launch.Arguments);
        Assert.Contains(Dispatch.Apps, app => app.Verb == Dispatch.AxTerminal && app.Name == "axTerminal");
        // axFile is always named by its verb too (docs/axFile/SPEC.md AF-1.1).
        launch = Dispatch.Decide(["file", Folder]);
        Assert.Equal(Dispatch.AxFile, launch.App);
        Assert.Equal([Folder], launch.Arguments);
        Assert.Contains(Dispatch.Apps, app => app.Verb == Dispatch.AxFile && app.Name == "axFile");
        Assert.Contains("AxKit file", Dispatch.Usage);
        // axMedia takes several paths and its own options, passed on whole (docs/axMedia/SPEC.md AM-1.1).
        launch = Dispatch.Decide(["media", "a.mp3", "b.mp3", "--add"]);
        Assert.Equal(Dispatch.AxMedia, launch.App);
        Assert.Equal(["a.mp3", "b.mp3", "--add"], launch.Arguments);
        Assert.Contains(Dispatch.Apps, app => app.Verb == Dispatch.AxMedia && app.Name == "axMedia");
        Assert.Contains("AxKit media", Dispatch.Usage);
        // axPreview is always named by its verb: a file alone keeps going to its editor (docs/axPreview/SPEC.md AP-1.1).
        launch = Dispatch.Decide(["preview", "notes.md", "--new"]);
        Assert.Equal(Dispatch.AxPreview, launch.App);
        Assert.Equal(["notes.md", "--new"], launch.Arguments);
        Assert.Contains(Dispatch.Apps, app => app.Verb == Dispatch.AxPreview && app.Name == "axPreview");
        Assert.Contains("AxKit preview", Dispatch.Usage);
        // axStart, the launcher, takes no path (docs/axStart/SPEC.md AS-1.1).
        launch = Dispatch.Decide(["start", "--hidden"]);
        Assert.Equal(Dispatch.AxStart, launch.App);
        Assert.Equal(["--hidden"], launch.Arguments);
        Assert.Contains(Dispatch.Apps, app => app.Verb == Dispatch.AxStart && app.Name == "axStart");
        Assert.Contains("AxKit start", Dispatch.Usage);
    }

    /// <summary>AX-1.2: a sound or video file alone on the command line starts axMedia, as a double click in File Explorer would once it is the default.</summary>
    [Fact]
    public void MediaFileGoesToAxMedia()
    {
        var file = Path.Combine(Folder, $"axkit-dispatch-{Guid.NewGuid():N}.mp3");
        File.WriteAllBytes(file, []);
        try
        {
            var launch = Dispatch.Decide([file]);
            Assert.Equal(Dispatch.AxMedia, launch.App);
            Assert.Equal([file], launch.Arguments);
        }
        finally
        {
            File.Delete(file);
        }
    }

    [Fact]
    public void VerbIgnoresCase()
    {
        Assert.Equal(Dispatch.AxDown, Dispatch.Decide(["Down"]).App);
        Assert.Equal(Dispatch.AxChatCloud, Dispatch.Decide(["CLAUDE"]).App);
        Assert.Equal(Dispatch.AxChatCloud, Dispatch.Decide(["ChatCloud"]).App);
    }

    /// <summary>AX-1.1a: the rename of axClaude (2026-12-05): the present verb is chatcloud, and the verb before still starts the app with every argument, under its present verb.</summary>
    [Fact]
    public void The_verb_before_still_starts_the_app_with_its_arguments()
    {
        Assert.Equal("chatcloud", Dispatch.AxChatCloud);
        foreach (var word in new[] { "claude", "CLAUDE", "Claude" })
        {
            var launch = Dispatch.Decide([word, Folder, "--", "--continue"]);
            Assert.Equal(Dispatch.AxChatCloud, launch.App);
            Assert.Equal([Folder, "--", "--continue"], launch.Arguments);
            Assert.Null(launch.Error);
        }

        var described = Dispatch.Decide(["describe", "picture.png"]);
        Assert.Equal(Dispatch.AxHelp, described.App);
        Assert.Equal(["picture.png"], described.Arguments);
    }

    /// <summary>AX-1.1a: the table of former verbs and names is one table, apart from the apps: no former verb is a present one, no former name is another app's, and each names an app by its present verb.</summary>
    [Fact]
    public void The_former_verbs_and_names_are_one_table_apart_from_the_apps()
    {
        // axClaude's command was installed by the release before and stays; axDescribe's went in 5.7.0 and does not come back (M2).
        Assert.Equal([("describe", "axDescribe", Dispatch.AxHelp, false), ("claude", "axClaude", Dispatch.AxChatCloud, true)], Dispatch.Former.Select(former => (former.Verb, former.Name, former.Now, former.KeepsCommand)));
        foreach (var former in Dispatch.Former)
        {
            Assert.Contains(Dispatch.Apps, app => app.Verb == former.Now);
            Assert.DoesNotContain(Dispatch.Apps, app => string.Equals(app.Verb, former.Verb, StringComparison.OrdinalIgnoreCase));
            Assert.DoesNotContain(Dispatch.Apps, app => app.Verb != former.Now && string.Equals(app.Name, former.Name, StringComparison.OrdinalIgnoreCase));
            Assert.DoesNotContain(former.Verb, new[] { Dispatch.Bundle, Dispatch.Mcp, Dispatch.Listing });
        }

        Assert.Equal(Dispatch.Former.Count, Dispatch.Former.Select(former => former.Verb.ToLowerInvariant()).Distinct().Count());
        Assert.Equal(Dispatch.Former.Count, Dispatch.Former.Select(former => former.Name.ToLowerInvariant()).Distinct().Count());
    }

    /// <summary>AX-1.1a: OfVerb and ByName give the app a former verb or name now is; Of takes a present verb alone.</summary>
    [Fact]
    public void A_former_verb_or_name_gives_the_app_it_now_is()
    {
        Assert.Same(Dispatch.Of(Dispatch.AxChatCloud), Dispatch.OfVerb("claude"));
        Assert.Same(Dispatch.Of(Dispatch.AxChatCloud), Dispatch.OfVerb("CHATCLOUD"));
        Assert.Same(Dispatch.Of(Dispatch.AxHelp), Dispatch.OfVerb("Describe"));
        Assert.Same(Dispatch.Of(Dispatch.AxChatCloud), Dispatch.ByName("AXCLAUDE"));
        Assert.Same(Dispatch.Of(Dispatch.AxHelp), Dispatch.ByName("axDescribe"));
        Assert.Null(Dispatch.OfVerb("axClaude"));
        Assert.Null(Dispatch.ByName("claude"));
        Assert.Throws<InvalidOperationException>(() => Dispatch.Of("claude"));
    }

    /// <summary>AX-1.1a, AX-13.2: a former name's console command in the Store's copy gives the present verb, and a command line that begins with a former verb is left as it is.</summary>
    [Fact]
    public void A_former_command_name_and_a_former_verb_in_the_Stores_copy()
    {
        Assert.Equal(Dispatch.AxChatCloud, Dispatch.VerbOfProgramName(@"C:\WindowsApps\axClaude.exe"));
        Assert.Equal(Dispatch.AxHelp, Dispatch.VerbOfProgramName("AXDESCRIBE.EXE"));
        Assert.Equal([Dispatch.AxChatCloud, Folder], Dispatch.WithApplicationVerb([Folder], "AxKit", @"C:\WindowsApps\axClaude.exe"));
        Assert.Equal(["claude", Folder], Dispatch.WithApplicationVerb(["claude", Folder], "AxDown"));
        Assert.Equal(["describe"], Dispatch.WithApplicationVerb(["describe"], "AxHelp"));
    }

    /// <summary>
    /// AX-1.4, AX-1.1a: the listing names the present verbs alone; each app's former names
    /// (formerNames, the Start menu entries the installer removes) and of those the ones whose row keeps a command
    /// (formerCommands, the installer's commands and the package's aliases): axDescribe's Start entry goes, and no
    /// command of it comes back.
    /// </summary>
    [Fact]
    public void The_listing_carries_the_former_names()
    {
        var listing = System.Text.Json.Nodes.JsonNode.Parse(Dispatch.ListingJson())!.AsArray();
        IEnumerable<string> NamesIn(System.Text.Json.Nodes.JsonNode node, string member) => node[member]!.AsArray().Select(name => (string)name!);
        Assert.DoesNotContain(listing, node => Dispatch.Former.Any(former => former.Verb == (string)node!["verb"]!));
        var help = listing.Single(node => (string)node!["verb"]! == Dispatch.AxHelp)!;
        Assert.Equal(["axDescribe"], NamesIn(help, "formerNames"));
        Assert.Empty(NamesIn(help, "formerCommands"));
        var down = listing.Single(node => (string)node!["verb"]! == Dispatch.AxDown)!;
        Assert.Empty(NamesIn(down, "formerNames"));
        Assert.Empty(NamesIn(down, "formerCommands"));

        // No former name is the app's present name, so no command is written twice.
        foreach (var app in Dispatch.Apps)
        {
            Assert.DoesNotContain(Dispatch.FormerNamesOf(app), name => string.Equals(name, app.Name, StringComparison.OrdinalIgnoreCase));
            Assert.All(Dispatch.FormerCommandsOf(app), name => Assert.Contains(name, Dispatch.FormerNamesOf(app)));
        }

        // axChatCloud, called axClaude until 2026-12-05: the old name's Start entry goes and its command stays.
        var chatCloud = Dispatch.Of(Dispatch.AxChatCloud);
        Assert.Equal("axChatCloud", chatCloud.Name);
        string[] expected = ["axClaude"];
        var entry = listing.Single(node => (string)node!["verb"]! == Dispatch.AxChatCloud)!;
        Assert.Equal(expected, Dispatch.FormerNamesOf(chatCloud));
        Assert.Equal(expected, Dispatch.FormerCommandsOf(chatCloud));
        Assert.Equal(expected, NamesIn(entry, "formerNames"));
        Assert.Equal(expected, NamesIn(entry, "formerCommands"));
    }

    /// <summary>AX-1.1, AX-1.1a: the usage names the present verb and says the one before still works.</summary>
    [Fact]
    public void The_usage_names_the_present_verb_and_the_one_before()
    {
        Assert.Contains("AxKit chatcloud [<folder>]", Dispatch.Usage);
        Assert.Contains("AxKit claude [<folder>] ...  the same: the verb before, which still works", Dispatch.Usage);
        Assert.Contains("the same as AxKit chatcloud <folder>", Dispatch.Usage);
        Assert.Contains("Usage: AxKit [chatcloud|", Dispatch.Usage);
        // The installed console command follows the name; the one before still works (the second look at the rename, for step 3, point 6).
        Assert.Contains("The installed console commands axkit, axChatCloud, ", Dispatch.Usage);
        Assert.Contains("axclaude, the command before axChatCloud, still stands for AxKit chatcloud.", Dispatch.Usage);
        Assert.DoesNotContain("axClaude", Dispatch.Usage);
    }

    [Fact]
    public void HelpAndVersionGoToTheBundle()
    {
        foreach (var flag in new[] { "--help", "-h", "-?", "/?", "--version" })
        {
            var launch = Dispatch.Decide([flag]);
            Assert.Equal(Dispatch.Bundle, launch.App);
            Assert.Equal([flag], launch.Arguments);
            Assert.Null(launch.Error);
            Assert.Equal(flag != "--version", Dispatch.IsHelpFlag(flag));
        }

        Assert.False(Dispatch.IsHelpFlag("help"));
    }

    [Fact]
    public void OptionsWithoutAVerbMeanAxChatCloud()
    {
        var launch = Dispatch.Decide(["--project", Folder]);
        Assert.Equal(Dispatch.AxChatCloud, launch.App);
        Assert.Equal(["--project", Folder], launch.Arguments);

        launch = Dispatch.Decide(["--"]);
        Assert.Equal(Dispatch.AxChatCloud, launch.App);
        Assert.Equal(["--"], launch.Arguments);
    }

    [Fact]
    public void FolderGoesToAxChatCloudWithEveryArgument()
    {
        var launch = Dispatch.Decide([Folder, "--", "--resume"]);
        Assert.Equal(Dispatch.AxChatCloud, launch.App);
        Assert.Equal([Folder, "--", "--resume"], launch.Arguments);
    }

    [Fact]
    public void FileGoesToAxDown()
    {
        var file = Path.Combine(Folder, $"axkit-dispatch-{Guid.NewGuid():N}.md");
        File.WriteAllText(file, "# Hello");
        try
        {
            var launch = Dispatch.Decide([file]);
            Assert.Equal(Dispatch.AxDown, launch.App);
            Assert.Equal([file], launch.Arguments);
        }
        finally
        {
            File.Delete(file);
        }
    }

    [Theory]
    [InlineData("notes.md", "down")]
    [InlineData("README.MARKDOWN", "down")]
    [InlineData("report.pdf", "down")]
    [InlineData("settings.JSON", "json")]
    public void The_editor_is_AxJSON_for_json_and_AxDown_for_the_rest(string name, string expected)
    {
        Assert.Equal(expected, Dispatch.EditorOf(Path.Combine("C:\\x", name)));
    }

    [Fact]
    public void KeePassDatabaseGoesToAxPass()
    {
        var file = Path.Combine(Folder, $"axkit-dispatch-{Guid.NewGuid():N}.kdbx");
        File.WriteAllBytes(file, [0x03, 0xD9, 0xA2, 0x9A]);
        try
        {
            Assert.Equal(Dispatch.AxPass, Dispatch.Decide([file]).App);
        }
        finally
        {
            File.Delete(file);
        }
    }

    [Fact]
    public void JsonFileGoesToAxJSONAndSoDoesTheVerb()
    {
        var file = Path.Combine(Folder, $"axkit-dispatch-{Guid.NewGuid():N}.JSON");
        File.WriteAllText(file, "{}");
        try
        {
            var launch = Dispatch.Decide([file]);
            Assert.Equal(Dispatch.AxJSON, launch.App);
            Assert.Equal([file], launch.Arguments);
        }
        finally
        {
            File.Delete(file);
        }

        Assert.Equal(Dispatch.AxJSON, Dispatch.Decide(["json", "x.json"]).App);
        Assert.Equal(["x.json"], Dispatch.Decide(["JSON", "x.json"]).Arguments);
        Assert.Contains("AxKit json", Dispatch.Usage);
        Assert.Equal(["axStart", "axFile", "axClip", "axTemplate", "axDown", "axJSON", "axPreview", "axMedia", "axTask", "axCalc", "axProcess", "axAutomate", "axTerminal", "axGIT", "axPass", "axChatCloud", "axChatLocal", "axHelp", "axMCP"], Dispatch.Apps.Select(a => a.Name));
    }

    [Fact]
    public void MissingPathIsAnError()
    {
        var missing = Path.Combine(Folder, $"axkit-dispatch-{Guid.NewGuid():N}");
        var launch = Dispatch.Decide([missing]);
        Assert.Equal(Dispatch.Bundle, launch.App);
        Assert.Contains(missing, launch.Error);
    }

    [Fact]
    public void UsageNamesEveryWayToStart()
    {
        foreach (var app in Dispatch.Apps)
        {
            Assert.Contains($"AxKit {app.Verb}", Dispatch.Usage);
            Assert.Contains(app.Name, Dispatch.Usage);
        }

        Assert.Contains("--version", Dispatch.Usage);
    }

    /// <summary>Every app's verb starts it, with the rest of the arguments (AX-1.1); the apps are the one list, so a new one needs no new branch.</summary>
    [Fact]
    public void EveryVerbStartsItsApp()
    {
        foreach (var app in Dispatch.Apps)
        {
            var launch = Dispatch.Decide([app.Verb, "x", "--y"]);
            Assert.Equal(app.Verb, launch.App);
            Assert.Equal(["x", "--y"], launch.Arguments);
            Assert.Null(launch.Error);
        }
    }

    /// <summary>AX-1.4: <c>axKit apps</c> is the bundle's, never an app, and lists every app for the installer.</summary>
    [Fact]
    public void The_apps_verb_lists_every_app_as_json()
    {
        Assert.Equal(Dispatch.Listing, Dispatch.Decide(["apps"]).App);
        Assert.Equal(Dispatch.Listing, Dispatch.Decide(["APPS"]).App);
        Assert.DoesNotContain(Dispatch.Apps, app => app.Verb == Dispatch.Listing);
        Assert.Contains("AxKit apps", Dispatch.Usage);

        var listing = System.Text.Json.Nodes.JsonNode.Parse(Dispatch.ListingJson())!.AsArray();
        Assert.Equal(Dispatch.Apps.Select(app => app.Verb), listing.Select(node => (string)node!["verb"]!));
        var git = listing.Single(node => (string)node!["verb"]! == Dispatch.AxGit)!;
        Assert.Equal(["folders"], git["explorer"]!.AsArray().Select(node => (string)node!));
        var media = listing.Single(node => (string)node!["verb"]! == Dispatch.AxMedia)!;
        Assert.Equal(["files"], media["explorer"]!.AsArray().Select(node => (string)node!));
        Assert.Equal(MediaFiles.Extensions.Order(), media["openWith"]!.AsArray().Select(node => (string)node!).Order());
        var calc = listing.Single(node => (string)node!["verb"]! == Dispatch.AxCalc)!;
        Assert.Empty(calc["explorer"]!.AsArray());
    }

    /// <summary>AX-2.2, AX-2.3: every app has what the installer and the icon script take from it, and no two icons look alike.</summary>
    [Fact]
    public void Every_app_has_its_description_and_icon()
    {
        foreach (var app in Dispatch.Apps)
        {
            Assert.StartsWith(app.Name + ", ", app.Description);
            Assert.Equal(2, app.Icon.Letters.Length);
            Assert.Equal(app.OpenWith.Count > 0, app.TypeName.Length > 0);
        }

        Assert.Equal(Dispatch.Apps.Count, Dispatch.Apps.Select(app => app.Icon.Letters).Distinct().Count());
    }

    /// <summary>AX-9.2: the apps of a group stand together, in the groups' order, so that the menus' separators fall between groups; a new app is placed by its group.</summary>
    [Fact]
    public void The_apps_stand_in_their_groups_in_order()
    {
        var groups = Dispatch.Apps.Select(app => app.Group).ToList();
        Assert.Equal(groups.OrderBy(group => group).ToList(), groups);
        Assert.Equal(Enum.GetValues<AppGroup>(), groups.Distinct());
    }

    /// <summary>AX-11.1 to AX-11.3: the access layers are the last two groups (the Claude apps last of all, AX-9.2), each names its program in its title with the keyword, and a standalone app's title is its name.</summary>
    [Fact]
    public void Access_layers_come_last_and_carry_the_keyword()
    {
        foreach (var app in Dispatch.Apps)
        {
            Assert.Equal(app.Group >= AppGroup.Programs, app.IsAccessLayer);
            if (app.IsAccessLayer)
            {
                Assert.Equal($"{app.Name}, access layer for {app.AccessLayerFor}", app.Title);
                Assert.StartsWith(app.Title + ":", app.Description);
            }
            else
            {
                Assert.Equal(app.Name, app.Title);
            }
        }

        Assert.Equal(
            ["axTerminal", "axGIT", "axPass", "axChatCloud", "axChatLocal", "axHelp", "axMCP"],
            Dispatch.Apps.Where(app => app.IsAccessLayer).Select(app => app.Name));
        Assert.Equal(["axChatCloud", "axChatLocal"], Dispatch.Apps.Where(app => app.Group == AppGroup.Ai).Select(app => app.Name));
        Assert.Equal(AppGroup.Utilities, Enum.GetValues<AppGroup>().Max());
    }

    /// <summary>AX-9.10, AF-4.9: what an app is started on from a file or a folder in hand.</summary>
    [Fact]
    public void An_app_is_started_on_the_kind_of_path_it_opens()
    {
        var file = Path.Combine("C:\\work", "notes.md");
        Assert.Equal(file, Dispatch.PathFor(Dispatch.Of(Dispatch.AxDown), file, isFolder: false));
        Assert.Null(Dispatch.PathFor(Dispatch.Of(Dispatch.AxDown), "C:\\work", isFolder: true));
        Assert.Equal("C:\\work", Dispatch.PathFor(Dispatch.Of(Dispatch.AxChatCloud), file, isFolder: false));
        Assert.Equal("C:\\work", Dispatch.PathFor(Dispatch.Of(Dispatch.AxTerminal), "C:\\work", isFolder: true));
        Assert.Equal(file, Dispatch.PathFor(Dispatch.Of(Dispatch.AxFile), file, isFolder: false));
        Assert.Equal(file, Dispatch.PathFor(Dispatch.Of(Dispatch.AxGit), file, isFolder: false));
        Assert.Null(Dispatch.PathFor(Dispatch.Of(Dispatch.AxCalc), file, isFolder: false));
    }

    /// <summary>AX-9.10: the Show in submenus offer the apps that work in a folder, and only apps that open one.</summary>
    [Fact]
    public void Show_in_offers_the_folder_apps()
    {
        Assert.Equal(["axFile", "axTerminal", "axGIT", "axChatCloud"], Dispatch.Apps.Where(app => app.ShowIn).Select(app => app.Name));
        Assert.All(Dispatch.Apps.Where(app => app.ShowIn), app => Assert.NotEqual(Opens.Files, app.Opens));
    }
}