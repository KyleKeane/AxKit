using System.Reflection;
using AxKit.Core;
using AxKit.Forms;

namespace AxChatLocal;

/// <summary>The texts axChatLocal shows as notices: the keyboard shortcuts (F1) and the user guide; About is the bundle's (<c>AxKit.Core.BundleAbout</c>).</summary>
public static class HelpText
{
    /// <summary>
    /// The F1 text (SPEC.md CH-8.2, CH-6.1): a first line naming the text's own keys, then one Markdown heading per
    /// group (bundle AX-7.2): the bundle-wide keys, axChatLocal's own with the caution of what a model wrote (rule 11,
    /// <c>AiCaution.Replies</c>), the bundle's Notices section. Every key with its command follows from the window's
    /// own list (AX-7.2a), so this part says only what a key does in context.
    /// </summary>
    public static readonly string Shortcuts = BundleHelp.Section("axChatLocal", []) + $"""
        ## axChatLocal
          {AiCaution.Replies("the model of the server you connected to")}
          The window has the conversation above and the message field under it, as axChatCloud's. At the start the connection used last opens by itself. Session, Saved connections lists your saved connections by title: choosing one connects at once. Session, A new connection takes two steps: the kind of connection, llama.cpp on this computer started by axChatLocal or a server that is already running, then the kind's page; it is also what opens when nothing is saved. Session, Change a saved connection lists them: Enter opens one's page. Enter goes forward and Escape goes back one step; nothing on a page changes until you press one of its buttons.
          A new connection's page holds its title; every page holds the system prompt, kept encrypted for your Windows account and sent first with every message; a running server's page its kind, address and key, which is never saved with the connection; llama.cpp's page its program and model folder, each typed or chosen with its button. On a new connection's page, Fill from a saved connection fills every field but the title from a saved one of the kind, and the page's button, Connect or Start the server and connect, saves the connection and connects; a title saved already is asked about, Replace it or Continue editing. A saved connection's title never changes: its page shows it, and its button Save saves without connecting; Restore the saved values puts back what it holds, and Delete this connection removes it. When the server does not answer, the page comes back with the reason. Session, Choose the model changes the model from the next message.
          Conversations are kept only once Options, Conversations, Keep conversations is on: then each is one file in Documents, axKit, axChatLocal, conversations, encrypted for your Windows account, and removed at axChatLocal's start once it is older than Options, Conversations, Keep conversations for (a month at first). Session, Open a conversation lists them by date and first words: Enter opens one where it ended, {BundleKeys.Text(AxChatLocalKeys.RemoveKept)} removes one after a question. One opened goes on with the connection in use.
          When the server says the conversation is longer than the model takes, axChatLocal offers to send it again without the oldest exchanges and says how many; nothing is left out without your word, and what is left out stays in the conversation, marked not sent.
          Session, Start the server, or the button of a new llama.cpp connection's page, starts llama.cpp's server on this computer alone, with the connection's program and model folder, and connects to it; one server runs at a time; Stop the server ends it, as closing the window does. Session, Models lists its models: Enter on one loads it, unloads it, or uses it in this conversation.
          axChatLocal starts the server with its own exact options, which download nothing, a new key for each start and none of your other programs' settings, and once it answers checks that its port listens on this computer alone; if not, it stops the server and says so. The server finds libraries in its own folder and in Windows' own folders alone: a GPU build's libraries belong in the program's folder. What keeps the server's program itself from the network is Windows Firewall: Session, Block the server's traffic shows the command of a rule that blocks it from anything but the loopback, for you to run as administrator; axChatLocal runs nothing of it. Session, Safety, {BundleKeys.Text(AxChatLocalKeys.Safety)}, says whether the server listens on this computer alone and whether such a rule is there.
          axChatLocal reaches this computer and your local network alone: any other address is refused, on the page and again at each connection. It speaks plain http to this computer alone: a server on your network needs https, with a certificate Windows itself trusts.
          In the message field, Enter sends the message and {BundleKeys.Text(Keys.Shift | AxChatLocalKeys.Enter)} makes a new line. The reply arrives into the conversation as it is written, under ai:, and is spoken a sentence at a time; Done is said when it ends. Any key you press stops the reading of that reply, Ctrl alone too: it goes on arriving, its end is still said, and the next reply is spoken again. Enter while a reply is coming sends your message to wait its turn: Queued is said, the status bar says how many wait, and when the reply ends Message taken is said and the oldest one goes. {BundleKeys.Text(AxChatLocalKeys.Stop)} stops the reply: what came stays, with the line stopped, and a message that waits goes next. Messages that cannot be sent come back into the field. Escape in the field only says this.
          Options holds axChatCloud's switches under the same names: Sounds, the chimes and the music while a reply is on its way, {BundleKeys.Text(AxChatLocalKeys.ToggleMusic)}; Speech, how much of a reply is spoken, none, its first line or all of it; Announcements, Queued; When the reply is done, the word Done, the taskbar's flash and the louder alert when the window is in the background.
          {BundleKeys.Text(AxChatLocalKeys.Details)} says the model, the tokens of the last reply and of the conversation, and how long the reply took.
          In the conversation
            Up and Down read one line at a time. i and o go to the next message and reply, c or a to the next reply's first line or, while the thinking is shown, the first line of its thinking, h to the next heading, p to the next paragraph, e to the next error, d to the next line that ends a reply that the model did not end, s to the next line of axChatLocal's own; Shift with the letter goes back. l says the line number.
            Enter quotes the line into the message field; Escape goes back to the field.
            m bookmarks the line; {BundleKeys.Text(AxChatLocalKeys.BookmarkLine)} does the same from the field too. Backspace goes back to the line before a jump.
            Ctrl and Alt with one of the letters, from anywhere, read every line of that kind from the line you are on to the end.
        """ + BundleHelp.NoticesSection("axChatLocal", "the message field");

    /// <summary>docs/axChatLocal/user-guide.md, embedded by AxChatLocal.csproj.</summary>
    public static string UserGuide() => EmbeddedText.Read(Assembly.GetExecutingAssembly(), "UserGuide.md", "docs/axChatLocal/user-guide.md");
}
