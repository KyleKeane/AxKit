using AxKit.Core;
using AxKit.Core.Mcp;

namespace AxKit.Tests;

/// <summary>
/// The windows whose content never leaves them by axKit's own means (docs/axKit/mcp.md MC-4; docs/axKit/reports.md
/// RP-4.2; docs/axChatLocal/local-system.md D1, D2): one table, <see cref="McpTools.NeverReadApps"/>, and every app of
/// <see cref="Dispatch.Apps"/> placed on one side of it, so that the next app whose window shows a secret or a model's
/// words that stay on this computer cannot be missed (the second look at axChatLocal's first batch, 2026-11-30, H1: axChatLocal's
/// replies went into the recent actions, a report and AI help). An app is never read when its row is in the table, and
/// readable when it is listed below with the reason its window holds nothing of that kind; a new app is in neither
/// until its author decides. And an app whose own code keeps a secret (<c>UserSecret</c>), talks to a model server
/// (<c>AxKitHttp.ForChat</c>) or shows a model's replies (<c>AiCaution.Replies</c>) must be in the table whatever the
/// list says.
/// </summary>
public sealed class PrivateWindowsTests
{
    /// <summary>The apps whose windows may be read, each with why nothing private stands in them.</summary>
    private static readonly IReadOnlyDictionary<string, string> Readable = new Dictionary<string, string>
    {
        [Dispatch.AxStart] = "the launcher: the apps and the user's own app keys",
        [Dispatch.AxFile] = "the file manager: names of files and folders, which the AI tools are there to read",
        [Dispatch.AxTemplate] = "the templates the user wrote to paste",
        [Dispatch.AxDown] = "a document the user opened in it",
        [Dispatch.AxJSON] = "a document the user opened in it",
        [Dispatch.AxPreview] = "a document the user opened in it",
        [Dispatch.AxMedia] = "the media files of a folder and the player",
        [Dispatch.AxTask] = "the user's task lists, which the AI tools read and add to on purpose (MC-8); a passphrase field is secret by its control",
        [Dispatch.AxCalc] = "sums",
        [Dispatch.AxProcess] = "the running processes",
        [Dispatch.AxAutomate] = "the workflows and their runs",
        [Dispatch.AxTerminal] = "a shell's output, which it records no announcement of (ConsoleForm)",
        [Dispatch.AxGit] = "a repository's state",
        [Dispatch.AxClaude] = "Claude Code's conversation, which Claude Code sends to Anthropic itself; its console records no announcement",
        [Dispatch.AxHelp] = "a conversation with Claude in axClaude's window",
        [Dispatch.AxMCP] = "the MCP servers the user added",
    };

    /// <summary>What in an app's own code says that its window holds a secret or a model's words.</summary>
    private static readonly string[] Signs = ["UserSecret.", "AxKitHttp.ForChat", "AiCaution.Replies"];

    [Fact]
    public void The_password_database_the_clipboard_and_the_local_conversation_are_never_read()
    {
        Assert.Equal([Dispatch.AxPass, Dispatch.AxClip, Dispatch.AxChatLocal], McpTools.NeverRead);
        Assert.Equal(McpTools.NeverRead, McpRun.NeverRun);
        Assert.Equal("axPass, axClip and axChatLocal", McpTools.NeverReadNames("and"));
        Assert.Equal("axPass, axClip or axChatLocal", McpTools.NeverReadNames("or"));
        Assert.Same(McpTools.NeverReadApps[2], McpTools.NeverReadOf("CHATLOCAL"));
        Assert.Null(McpTools.NeverReadOf(Dispatch.AxDown));
    }

    [Fact]
    public void Every_app_is_on_one_side_of_the_table()
    {
        foreach (var app in Dispatch.Apps)
        {
            var never = McpTools.NeverRead.Contains(app.Verb);
            var readable = Readable.ContainsKey(app.Verb);
            Assert.True(never != readable, $"{app.Name} must be either a row of McpTools.NeverReadApps or one of this test's readable apps, with its reason, and is {(never ? "both" : "neither")}");
        }

        Assert.All(Readable.Keys, verb => Assert.Contains(verb, Dispatch.Apps.Select(app => app.Verb)));
        Assert.All(McpTools.NeverReadApps, row => Assert.Contains(row.Verb, Dispatch.Apps.Select(app => app.Verb)));
    }

    [Fact]
    public void An_app_whose_code_keeps_a_secret_or_shows_a_models_replies_is_never_read()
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
                        Assert.True(McpTools.NeverRead.Contains(app.Verb), $"{app.Name} uses {sign} in {Path.GetRelativePath(root, file)}: its window holds a secret or a model's words, so it needs its row in McpTools.NeverReadApps");
                    }
                }
            }
        }
    }

    [Fact]
    public void The_words_of_each_row_are_the_refusals()
    {
        // MC-7.4: the AI tools' refusal in each row's words; axPass's and axClip's as they were before the table.
        Assert.Equal("axPass's commands are never run by AI tools: its windows hold passwords. The user runs them.", McpRun.AppRefusal(Dispatch.AxPass));
        Assert.Equal("axClip's commands are never run by AI tools: its window holds the clipboard's history. The user runs them.", McpRun.AppRefusal(Dispatch.AxClip));
        Assert.NotNull(McpRun.AppRefusal(Dispatch.AxChatLocal));
        // AH-1.5: AI help is not offered in axChatLocal, with the reason; axPass and axClip keep it.
        Assert.Equal("AI help is not offered in axChatLocal: what this window holds stays on this computer", McpTools.NeverReadOf(Dispatch.AxChatLocal)!.NoAiHelp);
        Assert.Null(McpTools.NeverReadOf(Dispatch.AxPass)!.NoAiHelp);
        Assert.Null(McpTools.NeverReadOf(Dispatch.AxClip)!.NoAiHelp);
        // RP-4.2: the report from axChatLocal says that it carries nothing of the conversation.
        Assert.Contains("Nothing of the conversation", McpTools.NeverReadOf(Dispatch.AxChatLocal)!.Report, StringComparison.Ordinal);
    }
}
