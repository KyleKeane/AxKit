using AxKit.Core;
using AxKit.Core.Mcp;
using AxKit.Forms;

namespace AxKit.Tests;

/// <summary>
/// The sensitive apps, whose windows' content leaves them by axKit's own means only while the user has opened that
/// window to axKit Tools, in it, until it closes (docs/axKit/mcp.md MC-4.6; docs/axKit/reports.md RP-4.2;
/// docs/axChatLocal/local-system.md D1, D2): one field, <see cref="App.Holds"/> of <see cref="Dispatch.Apps"/>, and
/// every app placed on one side of it, so that the next app whose window shows a secret or a model's words that stay
/// on this computer cannot be missed (the second look at axChatLocal's first batch, 2026-11-30, H1: axChatLocal's
/// replies went into the recent actions, a report and AI help). An app is sensitive when it says what its window
/// holds, and standard when it is listed below with the reason its window holds nothing of that kind; a new app is in
/// neither until its author decides. And an app whose own code keeps a secret (<c>UserSecret</c>), talks to a model
/// server (<c>AxKitHttp.ForChat</c>) or shows a model's replies (<c>AiCaution.Replies</c>) must be sensitive whatever
/// the list says.
/// </summary>
public sealed class PrivateWindowsTests
{
    /// <summary>The standard apps, whose windows the user may let axKit Tools read, each with why nothing private stands in them.</summary>
    private static readonly IReadOnlyDictionary<string, string> Readable = new Dictionary<string, string>
    {
        [Dispatch.AxStart] = "the launcher: the apps and the user's own app keys",
        [Dispatch.AxFile] = "the file manager: names of files and folders, which axKit Tools are there to read",
        [Dispatch.AxTemplate] = "the templates the user wrote to paste",
        [Dispatch.AxDown] = "a document the user opened in it",
        [Dispatch.AxJSON] = "a document the user opened in it",
        [Dispatch.AxPreview] = "a document the user opened in it",
        [Dispatch.AxMedia] = "the media files of a folder and the player",
        [Dispatch.AxTask] = "the user's task lists, which axKit Tools read and add to on purpose (MC-8); a passphrase field is secret by its control",
        [Dispatch.AxCalc] = "sums",
        [Dispatch.AxProcess] = "the running processes",
        [Dispatch.AxAutomate] = "the workflows and their runs",
        [Dispatch.AxTerminal] = "a shell's output, which it records no announcement of (ConsoleForm)",
        [Dispatch.AxGit] = "a repository's state",
        [Dispatch.AxChatCloud] = "Claude Code's conversation, which Claude Code sends to Anthropic itself; its console records no announcement",
        [Dispatch.AxHelp] = "a conversation with Claude in axChatCloud's window",
        [Dispatch.AxMCP] = "the MCP servers the user added",
    };

    /// <summary>What in an app's own code says that its window holds a secret or a model's words.</summary>
    private static readonly string[] Signs = ["UserSecret.", "AxKitHttp.ForChat", "AiCaution.Replies"];

    [Fact]
    public void The_password_database_the_clipboard_and_the_local_conversation_are_the_sensitive_apps()
    {
        Assert.Equal([Dispatch.AxClip, Dispatch.AxPass, Dispatch.AxChatLocal], Dispatch.Apps.Where(app => app.Sensitive).Select(app => app.Verb));
        Assert.Equal("axClip, axPass and axChatLocal", Dispatch.SensitiveNames("and"));
        Assert.Equal("axClip, axPass or axChatLocal", Dispatch.SensitiveNames("or"));
        Assert.Same(Dispatch.Of(Dispatch.AxChatLocal), Dispatch.OfVerb("CHATLOCAL"));
        Assert.Null(Dispatch.OfVerb("no such app"));
        Assert.Null(Dispatch.OfVerb(null));
        Assert.False(Dispatch.Of(Dispatch.AxDown).Sensitive);
        Assert.All(McpAccess.StandardApps, app => Assert.False(app.Sensitive));
        Assert.Equal(Dispatch.Apps.Count(app => !app.Sensitive), McpAccess.StandardApps.Count());
    }

    [Fact]
    public void Every_app_is_on_one_side_of_the_field()
    {
        foreach (var app in Dispatch.Apps)
        {
            var readable = Readable.ContainsKey(app.Verb);
            Assert.True(app.Sensitive != readable, $"{app.Name} must either say what its window holds (Dispatch.App.Holds) or be one of this test's standard apps, with its reason, and is {(app.Sensitive ? "both" : "neither")}");
        }

        Assert.All(Readable.Keys, verb => Assert.Contains(verb, Dispatch.Apps.Select(app => app.Verb)));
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
                        Assert.True(app.Sensitive, $"{app.Name} uses {sign} in {Path.GetRelativePath(root, file)}: its window holds a secret or a model's words, so it must say so in Dispatch.App.Holds");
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
        Assert.Equal("This window holds the clipboard's history.", Dispatch.Of(Dispatch.AxClip).Holds);
        Assert.Equal("This window holds a private conversation with a language model on this computer or your local network.", Dispatch.Of(Dispatch.AxChatLocal).Holds);
        // MC-7.4: the refusal of a sensitive app names it.
        Assert.Equal("axKit Tools are closed for axPass, a sensitive app: only the user opens it, in its window: Session, Open this window to axKit Tools.", McpRun.Refusal(CommandRefusal.AppNeverRun, Dispatch.AxPass, null));
        // AH-1.5: AI help is not offered in axChatLocal, with the reason; axPass and axClip keep it.
        Assert.Equal("AI help is not offered in axChatLocal: what this window holds stays on this computer", Dispatch.Of(Dispatch.AxChatLocal).NoAiHelp);
        Assert.Null(Dispatch.Of(Dispatch.AxPass).NoAiHelp);
        Assert.Null(Dispatch.Of(Dispatch.AxClip).NoAiHelp);
        // RP-4.2: the report from axChatLocal says that it carries nothing of the conversation.
        Assert.Contains("Nothing of the conversation", Dispatch.Of(Dispatch.AxChatLocal).Report, StringComparison.Ordinal);
    }

    [Fact]
    public void A_menu_item_that_opens_a_sensitive_app_is_never_offered_to_axKit_Tools()
    {
        // MC-6.5: a sensitive app is never opened by a tool, by a menu item of the axKit menu (a new window, Recently
        // closed, Show in, axFile's Open with) no more than by axkit_open. Every such item is made by WindowMenu.OpensApp.
        foreach (var app in Dispatch.Apps)
        {
            using var item = WindowMenu.OpensApp(new ToolStripMenuItem(app.Name), app.Verb);
            Assert.Equal(!app.Sensitive, CommandPalette.ForAiTools(item));
        }

        // And the items of the Apps and Access layers menus, as every window makes them.
        var (apps, layers) = WindowMenu.CreateAppMenus();
        var items = apps.DropDownItems.OfType<ToolStripMenuItem>().Concat(layers.DropDownItems.OfType<ToolStripMenuItem>()).ToList();
        Assert.Equal(Dispatch.Apps.Count, items.Count);
        foreach (var app in Dispatch.Apps)
        {
            var item = Assert.Single(items, item => item.Text == AxKitWindows.AppLabel(app));
            Assert.Equal(!app.Sensitive, CommandPalette.ForAiTools(item));
        }

        apps.Dispose();
        layers.Dispose();
    }
}
