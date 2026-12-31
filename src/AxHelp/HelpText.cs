using System.Reflection;
using AxKit.Core;
using AxKit.Forms;

namespace AxHelp;

/// <summary>The texts axHelp shows: the window's own text, the keyboard shortcuts (F1) and the user guide; About is the bundle's (<c>AxKit.Core.BundleAbout</c>).</summary>
public static class HelpText
{
    /// <summary>The window's one text (SPEC.md HE-2.2), with the hotkeys as they are set and whether each is registered.</summary>
    public static string Window(string conversationKey, string screenshotKey, bool screenshotRegistered, string workingFolder) => $"""
        axHelp: your conversation with Claude, from any program.

        {conversationKey}: the conversation, an axChatCloud window titled axHelp, the focus in its message field. It is one conversation that goes on until you clear it there with Session, New session, so that earlier answers stay readable with axChatCloud's keys. Alt+F4 there hides it, Claude Code running on, and {conversationKey} brings the same window back at once; Session, End Claude and close this window ends it. Claude Code works in its own folder, {workingFolder}, and asks before it changes anything on your computer. Ask it about axKit too: it answers from axKit's guides, kept in the documentation folder there.

        {screenshotKey}: a screenshot of the window in front, put into the conversation's message field with its path, which is on the clipboard too; type your question after it and press Enter. No screenshot is taken while a window of axClipboard, axPass or axChatLocal is in front or in the picture over it.{(screenshotRegistered ? string.Empty : $" {screenshotKey} is taken by another program now: change screenshotHotkey in axHelp.json (Options, Developer, Open settings file) and start axHelp again.")}

        Here: Enter or {BundleKeys.Text(BundleKeys.MainAction)} opens the conversation,{BundleKeys.Text(AxHelpKeys.PictureFile)} puts a picture file of yours into it, {BundleKeys.Text(AxHelpKeys.OpenScreenshot)} opens the last screenshot in axRead, Escape hides this window. Options, Hotkey changes {conversationKey}.
        """;

    /// <summary>The F1 text (SPEC.md HE-6): the bundle-wide keys, then axHelp's own, then the bundle's Notices section; every key with its command follows from the window's own list (AX-7.2a), so this part says only what a key does in context and the hotkeys, which no command carries.</summary>
    public static readonly string Shortcuts = BundleHelp.Section(
        AxHelpApp.Name,
        [
            $"{BundleKeys.Text(BundleKeys.Save)} has nothing to save here, and axHelp says so.",
        ],
        altF4: "hide axHelp (Session, Quit axHelp ends it)") + $"""
        ## From any program
          The conversation's hotkey, Ctrl+Shift+Semicolon (the semicolon key, beside L) unless you chose another in Options, Hotkey, opens the conversation with Claude, an axChatCloud window titled axHelp, with the focus in its message field.
          The screenshot's hotkey, Ctrl+Shift+Apostrophe (the quote key, right of the semicolon) unless axHelp.json names another, takes a picture of the window in front, puts its path into the conversation's message field and on the clipboard; type your question after it and press Enter. It takes none while a window of axClipboard, axPass or axChatLocal, the sensitive apps, is in front or in the picture over it.
          Alt+F4 in the conversation hides it, and Claude Code runs on; the hotkey brings the same window back with the caret in the message field. Its Session menu has End Claude and close this window; Quit axHelp ends it too, and it asks first when Claude is working or a message is typed and not sent.
          Options, Keep the conversation ready in the background is off at first: Claude Code starts at your first press. On, axHelp started at sign-in starts Claude Code hidden, so that the first press is quick too; Claude Code then runs from sign-in.
          A question about axKit or one of its apps is answered from axKit's guides, kept in the documentation folder of Claude's working folder.
          While axKit Tools can read an app (axKit menu, axKit Tools, axKit Tools can read this app, in that app's window), Claude in the conversation can read its windows and open it when you ask, and with control on too, run its commands and add tasks. While every app is closed it cannot, and says where to open one.
          The first time, axChatCloud's reminder of what goes to Anthropic comes, and Claude Code's question whether to trust its working folder.

        ## In this window
          Put a picture file into the conversation takes a .png, .jpg, .jpeg, .gif or .webp file of yours, as the screenshot is put in.
          Open the last screenshot in axRead has its text read by Windows' own reader.
        """ + BundleHelp.NoticesSection(AxHelpApp.Name, "the text");

    /// <summary>docs/axHelp/user-guide.md, embedded by AxHelp.csproj.</summary>
    public static string UserGuide() => EmbeddedText.Read(Assembly.GetExecutingAssembly(), "UserGuide.md", "docs/axHelp/user-guide.md");
}
