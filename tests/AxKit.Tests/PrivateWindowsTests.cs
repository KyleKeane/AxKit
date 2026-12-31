using AxKit.Core;
using AxKit.Core.Mcp;
using AxKit.Forms;

namespace AxKit.Tests;

/// <summary>
/// The sensitive apps, whose windows' content leaves them by axKit's own means only while the user has opened that
/// window to axKit Tools, in it, until it closes (docs/axKit/mcp.md MC-4.6; docs/axKit/reports.md RP-4.2;
/// docs/axChatLocal/local-system.md D1, D2): one class, <see cref="DataClass.Secret"/> of <see cref="App.Data"/> in <see cref="Dispatch.Apps"/>, and
/// every app placed on one side of it, so that the next app whose window shows a secret or a model's words that stay on
/// this computer cannot be missed (were axChatLocal missed, its replies would go into the recent actions, a report and
/// AI help). Every app states what its window holds and its class in the one table of each app's kind of data
/// (<see cref="App.Data"/>, shown in docs/axKit/apps.md): an app is sensitive exactly when its class is
/// <see cref="DataClass.Secret"/>, and a new app is in neither until its author decides. And an app whose own
/// code keeps a secret (<c>UserSecret</c>), talks to a model server (<c>AxKitHttp.ForChat</c>) or shows a model's
/// replies (<c>AiCaution.Replies</c>) must be sensitive whatever the table says.
/// </summary>
[Trait("Holds", "tools-door")]
public sealed class PrivateWindowsTests
{
    /// <summary>What in an app's own code says that its window holds a secret or a model's words.</summary>
    private static readonly string[] Signs = ["UserSecret.", "AxKitHttp.ForChat", "AiCaution.Replies"];

    [Fact]
    public void The_password_database_the_clipboard_and_the_local_conversation_are_the_sensitive_apps()
    {
        Assert.Equal([Dispatch.AxClipboard, Dispatch.AxPass, Dispatch.AxChatLocal], Dispatch.Apps.Where(app => app.Sensitive).Select(app => app.Verb));
        Assert.Equal("axClipboard, axPass and axChatLocal", Dispatch.SensitiveNames("and"));
        Assert.Equal("axClipboard, axPass or axChatLocal", Dispatch.SensitiveNames("or"));
        Assert.Same(Dispatch.Of(Dispatch.AxChatLocal), Dispatch.OfVerb("CHATLOCAL"));
        Assert.Null(Dispatch.OfVerb("no such app"));
        Assert.Null(Dispatch.OfVerb(null));
        Assert.False(Dispatch.Of(Dispatch.AxDown).Sensitive);
        Assert.All(McpAccess.StandardApps, app => Assert.False(app.Sensitive));
        Assert.Equal(Dispatch.Apps.Count(app => !app.Sensitive), McpAccess.StandardApps.Count());
    }

    /// <summary>
    /// The set of sensitive apps, by the literal words of each: what an AI assistant may read is decided by it
    /// (docs/axKit/mcp.md MC-4.6), so a change of the set is made here, on purpose and seen in a review, never through
    /// a change of how <see cref="App.Sensitive"/> is worked out.
    /// </summary>
    [Fact]
    public void The_sensitive_apps_are_exactly_these_three_by_their_literal_names_verbs_and_folders()
    {
        var sensitive = Dispatch.Apps.Where(app => app.Sensitive).ToList();
        Assert.Equal(["axClipboard", "axPass", "axChatLocal"], sensitive.Select(app => app.Name));
        Assert.Equal(["clipboard", "pass", "chatlocal"], sensitive.Select(app => app.Verb));
        Assert.Equal(["AxClipboard", "AxPass", "AxChatLocal"], sensitive.Select(app => app.Project));
        Assert.Equal(3, Dispatch.Apps.Count(app => app.Sensitive));
        Assert.Equal(Dispatch.Apps.Count - 3, Dispatch.Apps.Count(app => !app.Sensitive));
    }

    /// <summary>The window's own words (<see cref="App.Holds"/>) are there for each secret app and for no other.</summary>
    [Fact]
    public void Exactly_the_secret_apps_have_the_words_of_what_their_window_holds()
    {
        foreach (var app in Dispatch.Apps)
        {
            var secret = app.Data?.Class == DataClass.Secret;
            Assert.True(secret == (app.Holds is not null), $"{app.Name}: {(secret ? "its class is Secret and it has no Holds" : "it has Holds and its class is not Secret")}");
            Assert.True(app.Holds is null || app.Holds.EndsWith('.'), $"{app.Name}'s Holds is a sentence");
        }
    }

    [Fact]
    public void Every_app_states_its_kind_of_data_and_the_sensitive_apps_are_the_secret_class()
    {
        foreach (var app in Dispatch.Apps)
        {
            Assert.True(app.Data is not null, $"{app.Name} must say what its window holds and its class (Dispatch.App.Data): secret, personal, user content, settings or nothing personal");
            Assert.False(string.IsNullOrWhiteSpace(app.Data!.What), $"{app.Name}'s Data says nothing of what its window holds");
            Assert.False(app.Data.What.EndsWith('.'), $"{app.Name}'s Data ends with a full stop: it is a few words, read inside a sentence");
            Assert.True(app.Sensitive == (app.Data.Class == DataClass.Secret), $"{app.Name} is {(app.Sensitive ? "sensitive" : "a standard app")} and its class is {app.Data.Class}: an app is sensitive exactly when what its window holds is of the class Secret");
        }

        // The table as it stands, so that a class is changed on purpose and seen in a review.
        string[] Of(DataClass kind) => [.. Dispatch.Apps.Where(app => app.Data!.Class == kind).Select(app => app.Name)];
        Assert.Equal(["axClipboard", "axPass", "axChatLocal"], Of(DataClass.Secret));
        Assert.Equal(["axOpen", "axFile", "axDown", "axJSON", "axRead", "axMedia", "axTerminal", "axChatCloud", "axHelp", "axMCP"], Of(DataClass.Personal));
        Assert.Equal(["axTemplate", "axList", "axWorkflow"], Of(DataClass.UserContent));
        Assert.Empty(Of(DataClass.Settings));
        Assert.Equal(["axCalc", "axProcess"], Of(DataClass.NothingPersonal));
    }

    [Fact]
    public void An_app_whose_code_keeps_a_secret_or_shows_a_models_replies_is_sensitive()
    {
        var root = SourceTexts.RepositoryRoot();
        foreach (var app in Dispatch.Apps)
        {
            foreach (var folder in new[] { app.Project, app.Project + ".Core" }.Select(name => Path.Combine(root, "src", name)).Where(Directory.Exists))
            {
                foreach (var file in Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories).Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)))
                {
                    var text = File.ReadAllText(file);
                    foreach (var sign in Signs.Where(sign => text.Contains(sign, StringComparison.Ordinal)))
                    {
                        Assert.True(app.Sensitive, $"{app.Name} uses {sign} in {Path.GetRelativePath(root, file)}: its window holds a secret or a model's words, so its Data must be of the class Secret (Dispatch.App.Data) and say so in Dispatch.App.Holds");
                    }
                }
            }
        }
    }

    [Fact]
    public void The_words_of_each_sensitive_app()
    {
        // MC-4.6: what each window holds, said in the notice that opens it to axKit Tools.
        Assert.Equal("This window holds passwords.", Dispatch.Of(Dispatch.AxPass).Holds);
        Assert.Equal("This window holds the clipboard's history.", Dispatch.Of(Dispatch.AxClipboard).Holds);
        Assert.Equal("This window holds a private conversation with a language model on this computer or your local network.", Dispatch.Of(Dispatch.AxChatLocal).Holds);
        // MC-7.4: the refusal of a sensitive app names it.
        Assert.Equal("axKit Tools are closed for axPass, a sensitive app: only the user opens it, in its window: Session, Open this window to axKit Tools.", McpRun.Refusal(CommandRefusal.AppNeverRun, Dispatch.AxPass, null));
        // AH-1.5: AI help is not offered in axChatLocal, with the reason; axPass and axClipboard keep it.
        Assert.Equal("AI help is not offered in axChatLocal: what this window holds stays on this computer", Dispatch.Of(Dispatch.AxChatLocal).NoAiHelp);
        Assert.Null(Dispatch.Of(Dispatch.AxPass).NoAiHelp);
        Assert.Null(Dispatch.Of(Dispatch.AxClipboard).NoAiHelp);
        // RP-4.2: the report from axChatLocal says that it carries nothing of the conversation.
        Assert.Contains("Nothing of the conversation", Dispatch.Of(Dispatch.AxChatLocal).Report, StringComparison.Ordinal);
    }

    /// <summary>
    /// The windows Windows leaves out of every picture of the screen (docs/axKit/SPEC.md AX-11.14): the window base's
    /// <c>LeftOutOfScreenPictures</c> follows the app's sensitivity, and only axChatLocal's window says otherwise (the
    /// maintainer's answer of 2026-12-14), so that axPass and axClipboard are left out, a third sensitive app is too unless
    /// its window says otherwise here, and no standard app is; the call is the first step of the base's
    /// <c>OnHandleCreated</c>. It reads the sources alone, so it cannot catch: wrong constants or a wrong signature of
    /// the Windows call, an override of <c>OnHandleCreated</c> further down that does not call the base, another place
    /// that sets the affinity back to none, an override written in another spacing or over two lines, a sensitive app
    /// whose window is not an <c>AxKitForm</c>, or whether Windows honoured the call. What Windows says of a running
    /// window is the automation channel's <c>state</c>, <c>leftOutOfPictures</c>, which a script of axPass, axClipboard,
    /// axCalc and axChatLocal each expects.
    /// </summary>
    [Fact]
    public void Only_the_windows_of_axPass_and_axClipboard_are_left_out_of_pictures_of_the_screen()
    {
        var root = SourceTexts.RepositoryRoot();
        Assert.Contains("protected virtual bool LeftOutOfScreenPictures => Sensitive;", File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", "AxKitForm.cs")), StringComparison.Ordinal);
        var created = SourceTexts.Member("src/AxKit.Forms/AxKitForm.cs", "protected override void OnHandleCreated(EventArgs e)", bodyOnly: true);
        var firstStep = created.Split('\n').Select(line => line.Trim()).First(line => line.Length > 0 && line != "{" && !line.StartsWith("//", StringComparison.Ordinal));
        Assert.Equal("if (LeftOutOfScreenPictures && !LeaveOutOfScreenPictures(Handle, out var error))", firstStep);
        Assert.Contains("SayAtStart(SeenInScreenPictures);", created, StringComparison.Ordinal);
        Assert.Equal("This window can be seen in pictures of the screen: Windows refused to leave it out", AxKitForm.SeenInScreenPictures);
        var separator = Path.DirectorySeparatorChar;
        var overrides = Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{separator}obj{separator}", StringComparison.Ordinal) && !file.Contains($"{separator}bin{separator}", StringComparison.Ordinal))
            .Where(file => File.ReadAllText(file).Contains("override bool LeftOutOfScreenPictures", StringComparison.Ordinal))
            .Select(file => Path.GetRelativePath(root, file).Replace(separator, '/'))
            .ToList();
        Assert.Equal(["src/AxChatLocal/ChatForm.cs"], overrides);
        Assert.Contains("protected override bool LeftOutOfScreenPictures => false;", File.ReadAllText(Path.Combine(root, "src", "AxChatLocal", "ChatForm.cs")), StringComparison.Ordinal);
        Assert.Equal(["axClipboard", "axPass"], Dispatch.Apps.Where(app => app.Sensitive && app.Verb != Dispatch.AxChatLocal).Select(app => app.Name));
    }

    [Fact]
    public void A_menu_item_that_opens_a_sensitive_app_is_never_offered_to_axKit_Tools()
    {
        // MC-6.5: a sensitive app is never opened by a tool, by a menu item of the axKit menu (a new window, Recently
        // closed, Show in, axFile's Open with) no more than by axkit_open. Every such item is made by WindowMenu.OpensApp.
        foreach (var app in Dispatch.Apps)
        {
            using var item = WindowMenu.OpensApp(new ToolStripMenuItem(app.Name), app.Verb);
            Assert.Equal(!app.Sensitive, CommandPalette.ForAxKitTools(item));
        }

        // And the items of the Apps and Access layers menus, as every window makes them.
        var (apps, layers) = WindowMenu.CreateAppMenus();
        var items = apps.DropDownItems.OfType<ToolStripMenuItem>().Concat(layers.DropDownItems.OfType<ToolStripMenuItem>()).ToList();
        Assert.Equal(Dispatch.Apps.Count, items.Count);
        foreach (var app in Dispatch.Apps)
        {
            var item = Assert.Single(items, item => item.Text == AxKitWindows.AppLabel(app));
            Assert.Equal(!app.Sensitive, CommandPalette.ForAxKitTools(item));
        }

        apps.Dispose();
        layers.Dispose();
    }
}
