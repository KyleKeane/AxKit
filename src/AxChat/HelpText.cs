using System.Reflection;
using AxKit.Core;
using AxKit.Forms;

namespace AxChat;

/// <summary>The texts axChat shows as notices: the keyboard shortcuts (F1) and the user guide; About is the bundle's (<c>AxKit.Core.BundleAbout</c>).</summary>
public static class HelpText
{
    /// <summary>
    /// The F1 text (SPEC.md CH-8.2, CH-6.1): a first line naming the text's own keys, then one Markdown heading per
    /// group (bundle AX-7.2): the bundle-wide keys, axChat's own with the caution of what a model wrote (rule 11,
    /// <c>AiCaution.Replies</c>), the bundle's Notices section. Every key with its command follows from the window's
    /// own list (AX-7.2a), so this part says only what a key does in context.
    /// </summary>
    public static readonly string Shortcuts = BundleHelp.Section("axChat", []) + $"""
        ## axChat
          {AiCaution.Replies("the model of the server you connected to")}
          The window has the conversation above and the message field under it, as axClaude's. At the start the connection used last opens by itself; with none kept, the connection form asks for the kind of server, its address and a key when it needs one; Go asks the server for its models, and with several the list of them stands in the field's place.
          Session, Connect to lists the kept connections and the form; Session, Connections renames and removes them and holds each one's system prompt, kept encrypted for your Windows account and sent first with every message; Session, Choose the model changes the model from the next message.
          Conversations are kept only once Options, Keep conversations is on: then each is one file in Documents, axKit, axChat, conversations, encrypted for your Windows account, and removed at axChat's start once it is older than Options, Keep conversations for (a month at first). Session, Open a conversation lists them by date and first words: Enter opens one where it ended, {BundleKeys.Text(AxChatKeys.RemoveKept)} removes one after a question. A kept conversation is open in one axChat window at a time, in this Windows session. One opened goes on with the server it was held with; to send it to another, axChat asks first, the list on Keep it here unsent, and asks again at each message until you answer Send it.
          When the server says the conversation is longer than the model takes, axChat offers to send it again without the oldest exchanges and says how many; nothing is left out without your word, and what is left out stays in the conversation, marked not sent.
          Session, Start the server starts llama.cpp's server on this computer alone, with your program and model folder, and connects to it; Stop the server ends it, as closing the window does. Session, Models lists its models: Enter on one loads it, unloads it, or uses it in this conversation.
          axChat starts only the program and the libraries of its folder you approved when you chose it, asks again when one of them is changed, added or removed, checks that the program Windows starts is that file before it runs, and holds every one of them unchanged while the server runs. The server finds libraries in its own folder and in Windows' own folders alone, Windows' first for a name Windows has: a GPU build's libraries belong in the program's folder, where they join your approval. While it runs, the watchdog checks every 2 seconds that it and its model processes have no listener but 127.0.0.1 or ::1, no connection outside this computer, no program but that file and no library added to its folder; on any violation, or anything it could not check, it stops the server and says why. A connection that opens and closes between two checks, a name looked up through Windows, a process started outside its job, a library added and loaded between two checks, or a library added in the moment between the check before the start and its load is not seen, and code already running inside the server can hide from any check: the firewall rule or a sandbox, your decision, covers those. Session, Safety, {BundleKeys.Text(AxChatKeys.Safety)}, says the watchdog's state and the approved program's fingerprint in short. Session, Block the server's traffic shows the command of a Windows Firewall rule that blocks the server's program from anything but the loopback, for you to run as administrator; axChat runs nothing of it.
          axChat speaks only https, to every server, this computer included: a plain http address is refused. A certificate Windows cannot verify is asked about once, by its fingerprint, the list on Do not trust; the one you trust is kept with the connection, and a different one later is refused until you forget it in Session, Connections. The server axChat starts has a certificate of axChat's own.
          In the message field, Enter sends the message and {BundleKeys.Text(Keys.Shift | AxChatKeys.Enter)} makes a new line. The reply arrives into the conversation as it is written, under ai:, and is spoken a sentence at a time; Done is said when it ends. {BundleKeys.Text(AxChatKeys.Stop)} stops it: what came stays, with the line stopped. Escape in the field only says this.
          {BundleKeys.Text(AxChatKeys.Details)} says the model, the tokens of the last reply and of the conversation, and how long the reply took.
          In the conversation
            Up and Down read one line at a time. i and o go to the next message and reply, c to the next reply's first line, h to the next heading, p to the next paragraph, e to the next error, d to the next line that ends a reply that the model did not end, s to the next line of axChat's own; Shift with the letter goes back. l says the line number.
            Enter quotes the line into the message field; Escape goes back to the field.
            m bookmarks the line; {BundleKeys.Text(AxChatKeys.BookmarkLine)} does the same from the field too. Backspace goes back to the line before a jump.
            Ctrl and Alt with one of the letters, from anywhere, read every line of that kind from the line you are on to the end.
        """ + BundleHelp.NoticesSection("axChat", "the message field");

    /// <summary>docs/axChat/user-guide.md, embedded by AxChat.csproj.</summary>
    public static string UserGuide() => EmbeddedText.Read(Assembly.GetExecutingAssembly(), "UserGuide.md", "docs/axChat/user-guide.md");
}
