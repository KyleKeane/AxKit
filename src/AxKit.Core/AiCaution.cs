namespace AxKit.Core;

// Security rule SR-40: The words that say an AI wrote or asks for something.
/// <summary>
/// The words that go with anything an AI wrote or asks to do (docs/axKit/SPEC.md AX-11.12; the root CLAUDE.md, rule
/// 11; the user's decision of 2026-11-13): who wrote it, that it can be wrong, that axKit checked nothing of it, and
/// that acting on it is the user's own choice. One place, so that every window says it in the same words and none
/// forgets it. Reminders in plain words, as the consent notices are (AX-11.10): not legal advice.
/// </summary>
public static class AiCaution
{
    /// <summary>Under a text an AI wrote for the user to read (an answer of AI help).</summary>
    public const string Written = "Written by Claude, an AI model. It can be wrong: check what matters before you rely on it.";

    /// <summary>
    /// Over a conversation with a language model in axChatLocal (docs/axChatLocal/SPEC.md CH-6.1), the first time a
    /// connection is used in a window and in the F1 text: every reply labelled <c>ai:</c> is the model's, it can be
    /// wrong, axKit checked none of it, nothing in it is run, and acting on it is the user's own choice.
    /// </summary>
    public static string Replies(string who) =>
        $"Every reply under ai: is written by {who}, an AI model. It can be wrong, and axKit has checked none of it. "
        + "axChatLocal runs nothing a reply holds: a command or code in it is text, and running it or acting on what a reply says is your own choice. Check what matters before you rely on it.";

    /// <summary>
    /// Who asks when a program connected to axKit Tools without a name of its own (docs/axKit/mcp.md MC-6.6), as a
    /// sentence starts with it (<see cref="InLine"/> inside one). Words that say already that it is an AI, so the
    /// sentences below add nothing after them and say them once in a text (<see cref="SaysAi"/>).
    /// </summary>
    public const string Unnamed = "An AI assistant that gave no name";

    /// <summary>
    /// Who asks in what a sensitive window keeps of a tool's question, in place of the name the tool gave itself
    /// (docs/axKit/mcp.md MC-4.6), as a sentence starts with it; words that say it is an AI, as <see cref="Unnamed"/> are.
    /// </summary>
    public const string Assistant = "An AI assistant";

    /// <summary>Whether <paramref name="who"/> is words that say already that it is an AI (<see cref="Unnamed"/>, <see cref="Assistant"/>), not a name: the sentences here then add no "an AI model" after it.</summary>
    public static bool SaysAi(string who) => who is Unnamed or Assistant;

    /// <summary><paramref name="who"/> inside a sentence: <see cref="Unnamed"/> and <see cref="Assistant"/> with a small letter, a name as it is.</summary>
    public static string InLine(string who) => SaysAi(who) ? "a" + who[1..] : who;

    /// <summary>
    /// <paramref name="who"/> named again in the same text after a sentence that named it with the caution: a name as
    /// it is, and for the words of <see cref="SaysAi"/> "The assistant", so that "an AI assistant that gave no name"
    /// stands once.
    /// </summary>
    public static string Again(string who) => SaysAi(who) ? "The assistant" : who;

    /// <summary>Who asks as a sentence starts with it, with what it is: "Claude, an AI model,"; the words of <see cref="SaysAi"/> alone.</summary>
    private static string Subject(string who) => SaysAi(who) ? who : $"{who}, an AI model,";

    /// <summary>
    /// In the name of the question a run of a window command through axKit Tools asks, heard every time the question
    /// is read, after the sentence that names who asks: "Asked by Claude, an AI"; for the words of <see cref="SaysAi"/>,
    /// which that sentence said already, "Asked by an AI assistant".
    /// </summary>
    public static string Asked(string who) => SaysAi(who)
        ? "Asked by an AI assistant: read the explanation before you allow it"
        : $"Asked by {who}, an AI: read the explanation before you allow it";

    /// <summary>
    /// The first section of the explanation of a tool call an AI asks leave for (axChatCloud over Claude Code's stream,
    /// docs/axChatCloud/stream-mode.md SM-7.6): the request and everything said about it are the AI's own, nothing of
    /// it is checked, and allowing it is the user's own act.
    /// </summary>
    public static string ToolCall(string who) =>
        $"{who}, an AI model, asks to do this, and everything below is {who}'s own request. It can be wrong, and axKit has checked none of it. "
        + "Read all of it, and the conversation that led to it, before you allow it. If you do not understand what it does, do not allow it. "
        + "Allowing it is your own act, as if you had done it yourself: what it does to your files, your accounts and your computer is yours to answer for, not axKit's and not its maker's.";

    /// <summary>
    /// How the title of an extra sensitive question starts (axChatCloud over Claude Code's stream, docs/axChatCloud/SPEC.md
    /// FR-14.6 and FR-14.7; the maintainer's decision of 2026-12-18): a tool call whose yes the window itself can remember for the
    /// session, since Claude Code offers no lasting yes of its own for it, and the question that gives full permission
    /// in a folder. <see cref="ExtraCare"/> is in the question's text.
    /// </summary>
    public const string ExtraSensitive = "Extra sensitive: ";

    /// <summary>The sentence of an extra sensitive question's text (<see cref="ExtraSensitive"/>), heard every time the question is read.</summary>
    public const string ExtraCare = "This is an extra sensitive operation: take extra care before you allow it.";

    /// <summary>
    /// What the question that gives full permission in a folder says it does (axChatCloud, docs/axChatCloud/SPEC.md
    /// FR-14.7; the maintainer's decision of 2026-12-18), after <see cref="ExtraCare"/>: every permission question of
    /// Claude Code's there is answered yes without being shown, a hook that asks included, until it is switched off;
    /// what a hook or a setting refuses stays refused; Claude's own questions and plans are still asked; the AI's
    /// requests can be wrong and nothing of them is checked; and giving it is the user's own act.
    /// </summary>
    public static string FullPermission(string who) =>
        $"With full permission, axChatCloud answers yes by itself to every permission question Claude Code asks in this folder, without showing it to you, until you switch it off in the Claude Code menu. "
        + $"{who}, an AI model, can then do here whatever it asks for. It can be wrong, and axKit checks none of it. "
        + "A hook or a setting that asks you before a call is answered yes too; only what a hook or a setting refuses stays refused. "
        + $"{who}'s own questions and its plans are still asked, and so is a call that names a place in axKit's own folders. Each call allowed so is written into the conversation, and said unless you switch that off. "
        + $"Giving full permission is your own act: what {who} then does to your files, your accounts and your computer is yours to answer for, not axKit's and not its maker's.";

    /// <summary>
    /// In the name of the question about a plan an AI asks the user to approve (axChatCloud over Claude Code's stream,
    /// docs/axChatCloud/stream-mode.md SM-7.7), heard every time the question is read: who wrote it, and that approving it
    /// lets the AI carry it out.
    /// </summary>
    public static string PlanAsked(string who) => $"Written by {who}, an AI: read the whole plan before you approve it. Approving lets {who} carry it out";

    /// <summary>
    /// The first section of the whole text of a plan an AI asks the user to approve (SM-7.7): the plan is the AI's own,
    /// nothing of it is checked, approving it lets the AI act on it, with auto mode without asking for each step, and
    /// approving is the user's own act.
    /// </summary>
    public static string Plan(string who) =>
        $"{who}, an AI model, wrote this plan, and everything in it is {who}'s own. It can be wrong, and axKit has checked none of it. "
        + $"Approving it lets {who} carry it out: with manual approval {who} still asks before each edit, with auto mode Claude Code's own checks decide alone what runs without asking you. "
        + "Read all of it, and the conversation that led to it, before you approve it. If you do not understand what it would do, do not approve it. "
        + "Approving it is your own act: what it does to your files, your accounts and your computer is yours to answer for, not axKit's and not its maker's.";

    /// <summary>
    /// In the name of the question about an action of a list that runs a program or hands a command to a shell's
    /// window (axTask, docs/axTask/forms-framework.md AF-7.2), heard every time the question is read. Who wrote the
    /// action is not known: the user, another program or an AI.
    /// </summary>
    public const string ActionShort = "An AI may have written it: read the explanation before you run it";

    /// <summary>
    /// The first section of that question's explanation (the maintainer's decision of 2026-11-21: the run question
    /// uses the AI caution's words): the action may be an AI's, it can be wrong, nothing of it is checked, an AI may
    /// have put it there because its own checks refused the command, and running it is the user's own act.
    /// </summary>
    public const string Action =
        "This action is written in the list's configuration file. axKit does not know who wrote it: you, another program, or an AI model. It can be wrong, and axKit has checked none of it. "
        + "An AI can write an action into a list when it could not or should not run a command itself. That can be because its own permission or safety checks refused it, so run it with care. "
        + "Read all the details here before you run anything. If you do not understand what it does, do not run it. "
        + "Running it is your own act, as if you had typed it: what it does to your files, your accounts and your computer is yours to answer for, not axKit's and not its maker's.";

    /// <summary>
    /// With axHelp's offer to carry out the steps it gave (docs/axKit/ai-help.md AH-7.3b; the maintainer's decision of
    /// 2026-11-16, "Explain, then offer to do it"): who would act, that it can be wrong, that each command is heard,
    /// and that saying yes is the user's own choice. Claude says it with the offer, word for word.
    /// </summary>
    public const string OfferToDo = "Claude, an AI, would run these steps for you through axKit Tools. It can be wrong; you hear each command as it runs, and a command that acts outside the window asks you first. Say yes only if you want it done.";

    /// <summary>
    /// The first words of the report form an AI assistant filled (docs/axKit/mcp.md MC-9.11): who wrote the draft, that it
    /// can be wrong, and that nothing is sent but by the user's own Send.
    /// </summary>
    public static string Drafted(string who) =>
        $"{Subject(who)} drafted this report. It can be wrong: read every word, change what is not so, and send it only if it says what you mean. Nothing is sent until you press Send.";

    /// <summary>
    /// The first words of the question an AI assistant's <c>axkit_open</c> asks before an app that starts a program, or
    /// axTask on a folder, opens (docs/axKit/mcp.md MC-6.5a): who asks, that it can be wrong, and that opening is the
    /// user's own choice (<see cref="OpenCaution"/>).
    /// </summary>
    public static string OpenAsked(string who) => $"{Subject(who)} asks for this. {OpenCaution}";

    /// <summary>What follows the sentence that says who asks to open: that it can be wrong, that nothing of why it asks is checked, and that opening is the user's own choice.</summary>
    public const string OpenCaution = "It " + OpenCautionRest;

    /// <summary>
    /// <see cref="OpenCaution"/> after a sentence that ends in words a tool chose (a path, <see cref="OpenPathAsked"/>):
    /// who asks named again in axKit's own words (<see cref="Again"/>: "Claude can be wrong, ...", "The assistant can be
    /// wrong, ..."), so that the caution never reads as said of the path.
    /// </summary>
    public static string OpenCautionFor(string who) => $"{Again(who)} {OpenCautionRest}";

    private const string OpenCautionRest = "can be wrong, and axKit has checked nothing of why it asks. Open it only if you want it open: that is your own choice.";

    /// <summary>
    /// The sentence a path a tool gave is asked with, every time (docs/axKit/mcp.md MC-6.5a): who asks, the full path
    /// as it would be opened, and the app. Said first, <see cref="OpenCautionFor"/> after it.
    /// </summary>
    public static string OpenPathAsked(string who, string path, string app) =>
        $"{Subject(who)} asks to open {path} in {app}.";

    /// <summary>
    /// The first line of the words of a report an AI assistant drafted (docs/axKit/mcp.md MC-9.11), kept in the report unless
    /// the user takes it out, so that the maintainer knows who wrote it. Here because rule 11's words come from
    /// this class alone.
    /// </summary>
    public static string ReportMark(string who) => SaysAi(who)
        ? $"(Drafted by {InLine(who)}; read by me before sending.)"
        : $"(Drafted by {who}, an AI assistant; read by me before sending.)";

    /// <summary>The first sentence of the notice of a run of a window command through axKit Tools (MC-7.3): who asks, and what is asked; <see cref="Request"/> follows it.</summary>
    public static string RunAsked(string who) => $"{Subject(who)} asks to run a command of this window, as if you had chosen it from the menu.";

    /// <summary>
    /// In the question a run of a window command through axKit Tools asks, and first in its explanation (MC-7.3; the maintainer's
    /// decision of 2026-12-05, in the terms of <see cref="Action"/>): the request can be wrong, nothing of it is
    /// checked, the AI may ask because its own checks refused the same thing, to allow it with care, and that allowing
    /// it is the user's own act.
    /// </summary>
    public const string Request =
        "The request comes from an AI assistant. It can be wrong, and axKit has checked none of it. "
        + "An AI can ask axKit to run a command when it could not or should not do the same itself. That can be because its own permission or safety checks refused it, "
        + "so allow it with care, and only if you know what the command will do here. "
        + "Allowing it is your own act, as if you had chosen the command yourself.";

    /// <summary>After <see cref="Request"/> in the explanation of a run of a window command through axKit Tools (MC-7.3): axKit does not know the reason for the request.</summary>
    public static string RunWhy(string who) => $"axKit does not know why {(SaysAi(who) ? "the assistant" : who)} asks: the conversation with it may say.";
}
