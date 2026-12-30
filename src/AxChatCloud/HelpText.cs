using System.Reflection;
using AxChatCloud.Core.Pty;
using AxKit.Core;
using AxKit.Forms;

namespace AxChatCloud;

/// <summary>The texts the window shows as notices: the keyboard shortcuts (F1), the user guide, and the help when Claude Code is missing.</summary>
public static class HelpText
{
    /// <summary>The F1 text (SPEC.md §6.3): a first line naming the text's own keys, then one Markdown heading per group, so that the heading letters walk it (bundle AX-7.2). The first line and the bundle's section come from <c>BundleHelp</c>; every key with its command follows from the window's own list (AX-7.2a), so this part says only what a key does in context, and the conversation's letters, which no command carries.</summary>
    public static readonly string Shortcuts = BundleHelp.Section(
        AxChatCloudApp.Name,
        [
            "axChatCloud talks to Claude Code over its stream. Typing /login asks to sign in to Claude Code, which opens your browser.",
            "Alt+1 and Alt+2, the message field and the conversation, say where you are, also when you are there already.",
            $"Tab, Shift+Tab or F6 moves between the message field, or Claude's question in its place, and the conversation.",
            $"{BundleKeys.Text(AxChatCloudKeys.Interrupt)} interrupts the turn. While a question waits, it answers no to the question.",
            "New session asks for the folder and how Claude starts: continue, resume, plan mode or your own arguments.",
            "Force Claude to restart starts Claude again in the same folder with the same arguments, after a confirmation.",
            "Ctrl+Alt and a letter of the Conversation section below reads every line of that kind from the caret to the end of the conversation in one go, without moving; Ctrl+Alt+P reads the paragraphs whole. Control stops NVDA.",
            "Background music says whether it is on or off.",
            $"What runs in the background says how many things run and of which kinds, each shell command by Claude's description of it, and each agent's type and what it does. The status bar ({BundleKeys.Text(BundleKeys.SayStatus)}) says the number. Three quick notes going up say that background work started, the same three going down that it ended, and while it runs a slow soft chord with a long fading tail comes again and again with a short pause between, a different chord each time, fuller with each thing running (Claude Code, Background work).",
            "Claude's question again reads the question at any time, all its lines, the short instruction after it and the answer you are on, without moving you, and opens a question that waits behind the message you are typing, sending nothing.",
            $"The Claude Code menu, Alt+{char.ToUpperInvariant(MainForm.ClaudeCodeMenuName[MainForm.ClaudeCodeMenuName.IndexOf('&') + 1])}, holds what axChatCloud has only because the program behind it is Claude Code: its restart, its permission mode, its effort, its background work, the folder's trust, and their settings.",
        ],
        altF4: "close axChatCloud (asks first while Claude is working); in axHelp's conversation it hides the window and Claude runs on, and Session, End Claude and close this window ends it",
        heading: "Anywhere") + $"""
        ## Message field
          Enter sends the message; in an empty field it sends nothing and says "Nothing to send". With a question waiting behind your message, Enter opens the question and sends nothing yet; your message is sent by itself once you have answered, or, if the question ends another way, stays in the field: "Message not sent, still in the field".
          Shift+Enter makes a new line.
          Page Up and Page Down move one screen of the field, or to the first or the last line of the message.
          Escape does nothing; a reminder says that {BundleKeys.Text(AxChatCloudKeys.Interrupt)} interrupts Claude.
          {EditKeys.KeysLine(editable: true)}

        ## Conversation
          Arrow keys, Home, End, Ctrl+Home and Ctrl+End move as in any text. Page Up and Page Down move one screen.
          {EditKeys.KeysLine(editable: false)}
          l: say the line number, like "Line 12 of 340".
          i and Shift+I: the next and the previous "# Input" line, a message you sent.
          o and Shift+O, or r and Shift+R: the next and the previous "# Output" line, a reply from Claude.
          h and Shift+H: the next and the previous heading. 1 to 6: a heading of that level. Input and Output lines are level 1, Claude's headings level 2 and deeper. Both work in the user guide and the other help texts too, by their Markdown headings.
          c and Shift+C, or a and {BundleKeys.Text(Keys.Shift | AxChatCloudKeys.ClaudeReplyAlso)}: the next and the previous "claude:" line, or the "thinking:" line that starts Claude's thinking.
          t and Shift+T: the next and the previous tool line.
          p and Shift+P: the next and the previous paragraph: the first line after a blank line, or a "claude:" line, never a tool or thinking line.
          e and Shift+E: the next and the previous error, or a tool call that failed.
          s and Shift+S: the next and the previous system line.
          q and Shift+Q: the next and the previous question Claude asked, its "Question:" line.
          m bookmarks the line, and a "Bookmark 1" line appears above it; m again takes the bookmark away. k and Shift+K read the next and the previous bookmark together with the line it marks.
          Enter copies the line into the message field under a marker line and goes there, so that you can comment on it.
          Backspace goes back to the line you were on before the last jump; again, to the jump before that.
          Ctrl+End, then Shift and a letter, goes to the last line of that kind.
          Shift with the arrow keys, or Ctrl+A, selects text. New output waits while text is selected.
          Escape clears the selection, or goes to the message field.

        ## When Claude asks something
          A list of the answers takes the message field's place; the question is read each time you arrive there. Claude's own questions start with "Question:", or "Question 1 of 2:" when Claude asks several at once, its requests for permission with "Permission request:", and a plan to approve with "Approval:". A request of an AI assistant to run a command for you starts with "Automation request:".
          Just before every question that arrives by itself your word is said, "Attention", and then the question, which starts with its kind. Not before a list you open yourself, or a question you bring up with your own key. Options, Word said before a question changes the word, or leaves it empty for no word.
          Tab, Shift+Tab or F6 moves between the conversation and the answers.
          Each of Claude's questions ends with "Arrows select, Enter twice submits", or "Arrows select, Space ticks, Enter twice submits" where several answers are allowed.
          Up and Down choose. In Claude's question every letter, digit or sign typed makes a wooden bonk and reads the whole question again, and none jumps to an answer.
          In a question that came by itself the first Enter answers nothing: it charges the answer, with a rising sound and "Enter again answers:" and the answer you are on. The next Enter sends it, however long after. Any other key, or leaving the list, loses the charge, with a falling sound. {BundleKeys.Text(Keys.Shift | AxChatCloudKeys.Enter)} or {BundleKeys.Text(BundleKeys.MainAction)} sends at once.
          When Claude asks by itself while you type in the message field, the question waits: its sound and "Question waiting", "Permission request waiting" or "Approval waiting", and you go on typing. Enter opens it and sends your message by itself after your answer; Claude's question again opens it and keeps your text unsent. With Claude Code, Questions, Questions wait while I type off, the question opens at once, and your message stays for after the answer.
          An AI assistant's request that comes while you type waits too, whatever that switch says: its sound and "Automation request waiting". Enter, or Claude's question again, opens it and sends nothing; its list takes Enter twice; after your answer your message is still in the field, for your own Enter. A question of Claude's comes first.
          In the other lists, an answer's number chooses: the number again goes to the next answer starting with it, Shift and the number back, and 0 to answers 1 to 9.
          A permission question's answers each end with its tool and target.
          Page Up and Page Down move ten answers, Home and End to the first and the last. Space ticks an answer when several are allowed.
          Enter twice, {BundleKeys.Text(Keys.Shift | AxChatCloudKeys.Enter)} or {BundleKeys.Text(BundleKeys.MainAction)} answers; in a list you opened yourself, one Enter. Escape cancels the question, or goes back a step: in a question that came by itself Escape twice, the first with the rising sound and "Escape again leaves", or {BundleKeys.Text(Keys.Shift | Keys.Escape)} at once.
          After Other, or another answer that asks for your own words, a field takes the list's place, named with the answer you chose: "Other chosen. Type your answer. Enter submits, Escape goes back to the answers". What you type goes into it; the question is not read again as it opens.
          {BundleKeys.Text(AxChatCloudKeys.ReadQuestionHere)} reads the question again on demand, in the list and in that field alike, moving nothing and sending nothing; {BundleKeys.Text(AxChatCloudKeys.ReadQuestion)} does the same from anywhere.
          The message field comes back when Claude has your answer.

        ## Claude Code itself
          Type /help in the message field and press Enter for these keyboard shortcuts.
          The Help menu opens the Claude Code documentation in your browser.
        """ + BundleHelp.NoticesSection(AxChatCloudApp.Name, "the conversation");

    /// <summary>docs/axChatCloud/user-guide.md, embedded in the executable at build time.</summary>
    public static string UserGuide() => EmbeddedText.Read(Assembly.GetExecutingAssembly(), "UserGuide.md", "docs/axChatCloud/user-guide.md");

    /// <summary>FR-1.9: where the app looked, the install command, and the ways back.</summary>
    public static string ClaudeNotFound(IReadOnlyList<string> candidates)
    {
        var lines = new List<string>
        {
            "Claude Code was not found, so axChatCloud cannot start it.",
            string.Empty,
            "axChatCloud looked here:",
        };
        lines.AddRange(candidates.Select(c => "  " + c));
        lines.AddRange(
        [
            string.Empty,
            "Install Claude Code now runs Claude Code's own installer, for your account only; axChatCloud then starts it, and Claude Code asks you to log in. Or install it by hand: open Windows PowerShell and run this command (the Copy install command button copies it):",
            "  " + ClaudeLauncher.InstallCommand,
            string.Empty,
            "Then run claude once in PowerShell to log in. Come back here, close this notice and press Ctrl+Shift+R.",
            string.Empty,
            "If Claude Code is installed somewhere else, use Locate claude.exe. axChatCloud remembers the path.",
            string.Empty,
            "Install page: " + ClaudeLauncher.InstallUrl,
        ]);
        return string.Join("\n", lines);
    }
}
