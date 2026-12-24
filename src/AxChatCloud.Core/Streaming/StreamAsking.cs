using System.Globalization;
using System.Text.Json;
using AxChatCloud.Core.Transcript;
using AxKit.Core;

namespace AxChatCloud.Core.Streaming;

/// <summary>
/// One question Claude Code asked on its stream, as a window asks the user (docs/axChatCloud/stream-mode.md SM-7.4 to
/// SM-7.6), and the answer that goes back to it. Two kinds. A tool call that needs the user's word is one question with
/// No where the list starts, then Yes once, a fourth answer that always exists (Claude Code's own lasting yes where it
/// suggests one, else the window's own yes for the session, the question then extra sensitive), and an answer that
/// only explains: it opens everything Claude asks to do and answers nothing. A question of Claude's own is its
/// questions one after another, each with its choices and Other for the user's own words, answered as a whole after
/// the last. The words to the user are axChatCloud's own and the caution's are <see cref="AiCaution"/>'s (bundle rule
/// 11); what Claude Code is told is <see cref="ClaudeCodeStream"/>'s. Pure: the window shows <see cref="Current"/>, or
/// asks for the words of <see cref="WordsPrompt"/>, and hands back what the user chose.
/// </summary>
public sealed class StreamAsking
{
    /// <summary>
    /// The keys of a tool call's question, in the list's order: no is first, where a list starts, and the no with the
    /// user's words why follows it (SM-7.4), so that both refusals stand before any yes. Each key means one answer in
    /// every question: <see cref="LastingKey"/> is Claude Code's own lasting yes where it offers one and the window's
    /// yes for the session everywhere else (<see cref="OffersSessionYes"/>), and the explanation keeps
    /// <see cref="ExplainKey"/>.
    /// </summary>
    public const string RefuseKey = "1";
    public const string RefuseWhyKey = "2";
    public const string OnceKey = "3";
    public const string LastingKey = "4";
    public const string ExplainKey = "5";

    /// <summary>How the label of the fourth answer begins: Claude Code's own lasting yes, what it allows following from Claude Code's suggestion, or the window's yes for the session (SM-7.4).</summary>
    public const string LastingStart = "Yes, and ";

    /// <summary>The label of the window's yes for the session after <see cref="LastingStart"/>, the tool's name after it, where no hook asks: its true reach.</summary>
    public const string SessionAnyUse = "do not ask again in this session for any use of ";

    /// <summary>
    /// The same where a hook asks and gives a reason: the yes covers every question a hook forces with this same reason
    /// about the tool, whichever call it is (a hook with one reason for all it guards is silenced for the tool), and
    /// the label says that reach, not "this" call.
    /// </summary>
    public const string SessionHookAsks = "do not ask again in this session whenever a hook asks with this same reason about any use of ";

    /// <summary>The same where the hook gave no reason: every question a hook forces without a reason about the tool.</summary>
    public const string SessionHookNoReason = "do not ask again in this session whenever a hook asks without a reason about any use of ";

    /// <summary>
    /// The explanation's line for a call that names a file or folder in axKit's own folders (<see cref="AlwaysAsked"/>):
    /// no yes for the session is offered, and the window never answers it by itself.
    /// </summary>
    public const string OwnPlaceAsked =
        "This call names a place in axKit's own folders, where its settings and your agreements are kept: it is asked every time, whatever you allowed for the session or the folder.";

    /// <summary>The explanation's line of why the fourth answer is the window's own (SM-7.4): Claude Code suggested nothing.</summary>
    public const string NoLasting = "Claude Code offers no lasting yes of its own for this call.";

    /// <summary>The same where a hook asks.</summary>
    public const string HookNoLasting = "Claude Code offers no lasting yes for a hook's question: the hook asks at every call.";

    /// <summary>The same where Claude Code suggested something axKit cannot say whole (fail closed: never a part of it).</summary>
    public const string NotDescribed = "Claude Code suggested a lasting yes that axKit cannot describe, so it is not offered.";

    /// <summary>The explanation's line of what the window's yes for the session remembers, after the line of why (SM-7.4).</summary>
    private string SessionExplained =>
        $"Answer {LastingKey} is axChatCloud's own yes for this session in its place. It allows this call, and from then on axChatCloud answers yes by itself, without asking you, "
        + (!_ask.HookAsks ? $"to every use of {Shown(_ask.Tool)} that Claude Code asks you about, unless a hook asks."
            : _ask.Reason.Length == 0 ? $"whenever a hook asks, without a reason, about any use of {Shown(_ask.Tool)}."
            : $"whenever a hook asks, with this same reason, about any use of {Shown(_ask.Tool)}.");

    /// <summary>Where the window's yes for the session is kept, how long it lasts, that each use of it is written down and said, and where it is forgotten.</summary>
    public const string SessionKept =
        "Only this window remembers it, in its memory alone: it is written nowhere, and it ends when Claude Code stops or is started again. "
        + "Each yes given so is written into the conversation, and said unless you switched that off. A call that names a place in axKit's own folders is still asked. "
        + "Claude Code, Forget this session's remembered answers, forgets it at once.";

    /// <summary>How the line of a hook's question that gives the hook's reason begins (SM-7.4): the words after it are the hook's own.</summary>
    public const string HookReasonStart = "The hook's reason: ";

    /// <summary>That line when the hook gave no reason.</summary>
    public const string HookNoReason = "The hook gave no reason.";

    /// <summary>The permission modes a suggestion may set for the session and be offered (Claude Code's own names): those that ask no less than the manual mode does for anything but edits; any other mode is not offered.</summary>
    private static readonly string[] ModesOffered = [ClaudeCodeStream.AcceptEditsMode, ClaudeCodeStream.ManualMode, ClaudeCodeStream.PlanMode];

    /// <summary>The answer that refuses with the user's own words, which go back to Claude with the refusal (SM-7.4; measured 2026-11-26: Claude reads them).</summary>
    public const string RefuseWhyLabel = "No, and tell " + Who + " why";

    /// <summary>
    /// The keys of a plan's question (SM-7.7), in the list's order: the screen's three answers with running never where
    /// the list starts (bundle rule 11), so the no that keeps planning first, then the yes that still asks before each
    /// edit, then the yes with auto mode; and an answer that only opens the whole plan.
    /// </summary>
    public const string KeepPlanningKey = "1";
    public const string PlanManualKey = "2";
    public const string PlanAutoKey = "3";
    public const string PlanReadKey = "4";

    /// <summary>The plan's answers, in the screen's words where it has them ("No, keep planning", "Yes, manually approve edits", "Yes, and use auto mode").</summary>
    public const string KeepPlanningLabel = "No, keep planning, and tell " + Who + " what to change";
    public const string PlanManualLabel = "Yes, and manually approve edits";
    public const string PlanAutoLabel = "Yes, and use auto mode";

    /// <summary>The user's words after <see cref="RefuseWhyLabel"/> or <see cref="KeepPlanningLabel"/>, kept from the answer that sent them for the line that stays in the conversation; null before.</summary>
    public string? ToldWhy { get; private set; }

    /// <summary>The line that stays in the conversation once the refusal, or a plan sent back, went with the user's words, so that what Claude was told can be found again; null before and for every other answer.</summary>
    public string? ToldWhyLine => ToldWhy is null ? null
        : IsPlan ? $"You sent {Who}'s plan back to keep planning and told {Who}: {Shown(ToldWhy)}"
        : $"You refused {Who}'s use of {Shown(_ask.Tool)} and told {Who}: {Shown(ToldWhy)}";

    /// <summary>The question is Claude's plan for the user's approval (<see cref="ClaudeCodeStream.PlanTool"/>, SM-7.7), and no other tool call.</summary>
    public bool IsPlan => !_ask.IsQuestion && _ask.Tool == ClaudeCodeStream.PlanTool;

    /// <summary>The answer given to a plan, while it stays on record: the key of a yes; null before and for any other answer.</summary>
    private string? _planApproved;

    /// <summary>
    /// The plan's lines as a reader reads them: its Markdown made plain as a reply's is (SM-4.5), a heading without its
    /// marks, each with its hidden characters written out; empty for no plan.
    /// </summary>
    private IReadOnlyList<string> PlanLines()
    {
        var plan = _ask.Input.ValueKind == JsonValueKind.Object && _ask.Input.TryGetProperty(ClaudeCodeStream.PlanMember, out var given) && given.ValueKind == JsonValueKind.String
            ? given.GetString() ?? string.Empty
            : string.Empty;
        return plan.Trim().Length == 0 ? [] : [.. ClaudeCodeMarkdown.Plain(plan.Trim().Replace("\r\n", "\n").Split('\n')).Select(line => Shown(Unmarked(line.TrimEnd())))];

        // "## Steps" as "Steps": one to six marks and a space.
        static string Unmarked(string line)
        {
            var marks = line.TakeWhile(c => c == '#').Count();
            return marks is >= 1 and <= 6 && marks < line.Length && line[marks] == ' ' ? line[(marks + 1)..].TrimStart() : line;
        }
    }

    /// <summary>Who asks, as the caution names it.</summary>
    public const string Who = "Claude";

    /// <summary>After what a tool call is about, when the question's title holds only its start.</summary>
    public const string MoreWords = ", and more, which the explanation shows";

    private readonly StreamAsk _ask;

    /// <summary>The folder Claude works in, with its separator at the end, by which a file the call names is shortened; empty when not known.</summary>
    private readonly string _folder;

    /// <summary>
    /// The answers given so far to Claude's own questions, by each question's text, as Claude Code's answer carries
    /// them: two questions of one call with the same text have one place here, the later answer's.
    /// </summary>
    private readonly Dictionary<string, string> _answers = new(StringComparer.Ordinal);

    /// <summary>The same answers in the order the questions were asked, one for each, for the record the conversation keeps (<see cref="AnswerRecord"/>).</summary>
    private readonly List<string> _given = [];

    /// <summary>Which of Claude's own questions is asked now.</summary>
    private int _at;

    /// <summary>The choices ticked beside Other, kept while the user's own words are awaited.</summary>
    private List<string> _chosen = [];

    /// <summary>
    /// What Claude Code's lasting yes allows, one part for each thing it suggested, in its order; null when the
    /// question offers none: Claude Code suggested nothing, a hook asks, or one of the suggestions is of a kind, a
    /// place or a mode not offered (fail closed: never a part of what it suggested). Only a tool call's question
    /// offers one.
    /// </summary>
    private readonly IReadOnlyList<LastingPart>? _lasting;

    /// <summary>
    /// One thing the lasting yes allows: its reach, said first so that nothing of a rule can stand in front of it or
    /// read as a reach of its own (SM-7.4); what it allows, whole (the explanation, the conversation's line); and the
    /// same with each rule or folder cut at <see cref="LabelPartLimit"/> and its first line, for the answer's label.
    /// </summary>
    private sealed record LastingPart(string Reach, string What, string WhatInLabel);

    /// <summary>How many characters of a rule or a folder the answer's label says before <see cref="MoreWords"/>.</summary>
    public const int LabelPartLimit = 60;

    /// <param name="folder">The folder Claude works in, for shortening a file the call names; null when not known.</param>
    public StreamAsking(StreamAsk ask, string? folder = null)
    {
        _ask = ask;
        _folder = string.IsNullOrEmpty(folder) ? string.Empty : folder.TrimEnd('\\', '/') + "\\";
        var described = ask.Suggestions.Select(Described).ToList();
        // Security rule SR-42: Claude Code's permission question is passed on as Claude Code asks it.
        _lasting = !ask.IsQuestion && !IsPlan && !ask.HookAsks && described.Count > 0 && described.All(part => part is not null)
            ? [.. described.Select(part => part!)]
            : null;
        Current = ask.IsQuestion ? Own(0) : IsPlan ? Plan() : Permission();
    }

    /// <summary>Whether the question offers Claude Code's own lasting yes (<see cref="LastingKey"/>).</summary>
    public bool OffersLasting => _lasting is not null;

    /// <summary>Whether the question is a tool call's (no question of Claude's own, no plan): the only kind the window may answer yes by itself.</summary>
    public bool IsToolCall => !_ask.IsQuestion && !IsPlan;

    /// <summary>
    /// Whether the fourth answer (<see cref="LastingKey"/>) is the window's own yes for the session (SM-7.4, SPEC.md
    /// FR-14.6): a tool call's question for which Claude Code offers no lasting yes of its own (it suggested none, a hook
    /// asks, or a suggestion cannot be described). Such a question is extra sensitive: its title starts with
    /// <see cref="AiCaution.ExtraSensitive"/> and its text holds <see cref="AiCaution.ExtraCare"/>.
    /// </summary>
    public bool OffersSessionYes => IsToolCall && _lasting is null && !AlwaysAsked;

    /// <summary>
    /// A tool call the window never answers by itself, whatever the user allowed for the session or the folder, and for
    /// which no yes for the session is offered (security record SR-103): Claude's question tool, which reaches here
    /// only when none of its questions could be read, and a call that names, as written, a file or folder in axKit's
    /// own folders (<see cref="ToolDoor.IsAxKitPlaceAsWritten"/>), where the consent file that holds full permission
    /// and the settings that switch the saying off are: a yes given for one tool and one session must not be able to
    /// write itself a wider one. Judged by the path as written, nothing asked of the disk; a shell's command is not
    /// judged, which the rule's cost says.
    /// </summary>
    public bool AlwaysAsked =>
        // Security rule SR-103: The window answers a permission question of Claude Code's yes by itself only for what the user said yes to.
        _ask.Tool == ClaudeCodeStream.QuestionTool
        || (_ask.PathAsWritten.Length > 0 && ToolPaths.Resolve(_ask.PathAsWritten, _folder) is { } path && ToolDoor.IsAxKitPlaceAsWritten(path));

    /// <summary>The question as Claude Code asked it, read down: what the window's memory of a yes for the session is keyed by (<see cref="SessionYes"/>).</summary>
    public StreamAsk Ask => _ask;

    /// <summary>
    /// Whether these keys give the window's yes for the session, so that the window remembers it (<see cref="SessionYes"/>):
    /// asked before <see cref="Answer"/>, as <see cref="StandingWords"/> is. Never while the user's own words are
    /// awaited: words that are that key are words.
    /// </summary>
    public bool GivesSessionYes(string given) => OffersSessionYes && WordsPrompt is null && given.Trim() == LastingKey;

    /// <summary>
    /// Why Claude Code suggested a lasting yes and none is offered, for the window's log in fixed words and Claude
    /// Code's word for a kind alone (<see cref="ClaudeCodeStream.LogWord"/>); null when one is offered or none was
    /// suggested. Nothing of a rule, a folder or a reason.
    /// </summary>
    public string? LastingWithheld =>
        _lasting is not null || _ask.Suggestions.Count == 0 || _ask.IsQuestion || IsPlan ? null
        : _ask.HookAsks ? "a hook asks"
        : "a suggestion not offered, of the kind " + ClaudeCodeStream.LogWord(_ask.Suggestions.First(suggestion => Described(suggestion) is null).Word);

    /// <summary>
    /// One thing Claude Code suggests, said for the user from its closed words: how far it reaches and where Claude
    /// Code keeps it, then what it allows, with each rule as Claude Code writes it ("every use of" a tool for a rule
    /// without content). Null for what is not offered: a kind or a place not known, a mode other than
    /// <see cref="ModesOffered"/>, or a mode kept anywhere but in the session.
    /// </summary>
    private static LastingPart? Described(AskSuggestion suggestion)
    {
        var reach = suggestion.Place switch
        {
            SuggestionPlace.Session => "for this session",
            SuggestionPlace.LocalSettings => $"from now on in this folder, written by Claude Code into {ClaudeCodeStream.PlaceFile(suggestion.Place)}",
            SuggestionPlace.ProjectSettings => $"from now on for this project, written by Claude Code into {ClaudeCodeStream.PlaceFile(suggestion.Place)}, which the project shares",
            SuggestionPlace.UserSettings => $"from now on in every folder, written by Claude Code into {ClaudeCodeStream.PlaceFile(suggestion.Place)} of your user folder",
            _ => null,
        };
        if (reach is null)
        {
            return null;
        }

        string Rules(bool whole) => "allow: " + string.Join(" and ", suggestion.Rules.Select(rule => Rule(rule, whole)));
        string Folders(bool whole) => $"let {Who} work in: " + string.Join(" and ", suggestion.Directories.Select(folder => Part(folder, whole)));
        return suggestion.Kind switch
        {
            SuggestionKind.SetMode when suggestion.Place == SuggestionPlace.Session && ModesOffered.Contains(suggestion.Mode) =>
                new LastingPart(reach, $"turn {ClaudeCodeStream.ModeWords(suggestion.Mode)}", $"turn {ClaudeCodeStream.ModeWords(suggestion.Mode)}"),
            SuggestionKind.AddRules => new LastingPart(reach, Rules(whole: true), Rules(whole: false)),
            SuggestionKind.AddDirectories => new LastingPart(reach, Folders(whole: true), Folders(whole: false)),
            _ => null,
        };
    }

    /// <summary>
    /// One rule as shown ("every use of" a tool for a rule without content), never saying less than Claude Code allows
    /// (the phase's reading of 2026-12-22): a rule of a tool whose rule reaches further than its name
    /// (<see cref="LastingReach.Family"/>: Edit, Read, a whole MCP server) is followed, whole, by that family, and in the
    /// label by <see cref="MoreWords"/>, once, since a rule cut short carries them already.
    /// </summary>
    private static string Rule(AskRule rule, bool whole)
    {
        var shown = rule.Content.Length == 0 ? "every use of " + DisplayText.VisibleCommand(rule.Tool) : Part(ClaudeCodeStream.RuleText(rule), whole);
        if (LastingReach.Family(rule.Tool) is not { } family)
        {
            return shown;
        }

        return whole ? shown + LastingReach.FamilyStart + family : shown.EndsWith(MoreWords, StringComparison.Ordinal) ? shown : shown + MoreWords;
    }

    /// <summary>
    /// A rule or a folder as shown, every hidden character written out: whole, or for the label its first line cut at
    /// <see cref="LabelPartLimit"/>, with <see cref="MoreWords"/> when anything was left out.
    /// </summary>
    private static string Part(string text, bool whole)
    {
        if (whole)
        {
            return DisplayText.VisibleCommand(text);
        }

        var line = text.Split('\r', '\n')[0];
        var cut = line.Length > LabelPartLimit ? line[..LabelPartLimit] : line;
        if (cut.Length > 0 && char.IsHighSurrogate(cut[^1]))
        {
            cut = cut[..^1];
        }

        return DisplayText.VisibleCommand(cut) + (cut.Length < text.Length ? MoreWords : string.Empty);
    }

    /// <summary>
    /// The label of the fourth answer: Claude Code's lasting yes, <see cref="LastingStart"/> and each thing it allows, its
    /// reach first and its rules cut; or the window's yes for the session with its true reach (<see cref="SessionAnyUse"/>,
    /// <see cref="SessionHookAsks"/>).
    /// </summary>
    private string LastingLabel => _lasting is null
        ? LastingStart + (!_ask.HookAsks ? SessionAnyUse : _ask.Reason.Length == 0 ? SessionHookNoReason : SessionHookAsks) + Shown(_ask.Tool)
        : LastingStart + string.Join(", and ", _lasting.Select(part => $"{part.Reach}, {part.WhatInLabel}"));

    /// <summary>Each thing the lasting yes allows, whole, its reach first.</summary>
    private IEnumerable<string> LastingWhole => (_lasting ?? []).Select(part => $"{part.Reach}, {part.What}");

    /// <summary>The question the window shows now.</summary>
    public Question Current { get; private set; }

    /// <summary>
    /// While the user's own words are awaited (Other was chosen): the row that asks for them, in Claude Code's
    /// wording, by which the window names its field for the words; null otherwise.
    /// </summary>
    public string? WordsPrompt { get; private set; }

    /// <summary>Whether these keys only open the explanation of a tool call, or a plan's whole text: nothing is answered by them.</summary>
    public bool Explains(string keys) => !_ask.IsQuestion && keys.Trim() == (IsPlan ? PlanReadKey : ExplainKeyHere);

    /// <summary>
    /// The key of this tool call's explaining answer: <see cref="ExplainKey"/>, or the fourth answer's key where the
    /// question has no fourth answer (<see cref="AlwaysAsked"/> and no lasting yes of Claude Code's), so that the
    /// list's numbers have no gap.
    /// </summary>
    public string ExplainKeyHere => _lasting is null && !OffersSessionYes ? LastingKey : ExplainKey;

    /// <summary>The title of the explanation's text.</summary>
    public string ExplainTitle => IsPlan ? $"{Who}'s plan" : $"What {Who} asks to do";

    /// <summary>
    /// Everything Claude asks to do, to be read before it is allowed: the caution first, then the tool and each
    /// member of the call's input by Claude Code's own name for it, a text on its own lines. For a plan, the plan's
    /// caution and then the whole plan as a reader reads it.
    /// </summary>
    public string ExplainText
    {
        get
        {
            if (IsPlan)
            {
                return string.Join("\n", new[] { AiCaution.Plan(Who), string.Empty }.Concat(PlanLines()));
            }

            var lines = new List<string> { AiCaution.ToolCall(Who), string.Empty, "Tool: " + Shown(_ask.Tool) };

            // Who asks and why, each labelled as whose words they are (SM-7.4), and what answer 4 does: right after the
            // caution and the tool, in front of the call's input, so that nothing of the input can imitate these lines
            // in front of the true ones.
            if (_ask.HookAsks)
            {
                lines.AddRange([string.Empty, "A hook asks: a hook of your settings or of the project's asks you before this call, at every call."]);
                lines.AddRange(ReasonLines(HookReasonStart, HookNoReason));
            }
            else if (_ask.Reason.Trim().Length > 0)
            {
                lines.AddRange([string.Empty, .. ReasonLines("Claude Code's reason for asking: ", string.Empty)]);
            }

            // What the lasting yes gives, exactly as Claude Code suggested it, and where Claude Code keeps it.
            if (_lasting is not null)
            {
                lines.AddRange([string.Empty, $"Answer {LastingKey} gives Claude Code back what Claude Code itself suggested, unchanged, and axKit keeps none of it. Claude Code will then:"]);
                lines.AddRange(LastingWhole.Select(text => "- " + text));
                // How far that reaches, in one plain sentence (LastingReach): a yes for one exact command or for the
                // edits alone leaves the next call that differs asked again, which is then no yes that did not hold.
                lines.Add(LastingReach.Sentence(_ask.Suggestions));
            }
            else if (OffersSessionYes)
            {
                // The window's own yes for the session in its place (SM-7.4, SPEC.md FR-14.6): why Claude Code offers
                // none, what answer 4 remembers and for how long, and where it is forgotten.
                lines.AddRange([string.Empty, _ask.HookAsks ? HookNoLasting : _ask.Suggestions.Count > 0 ? NotDescribed : NoLasting, SessionExplained, SessionKept]);
            }
            else if (_ask.Tool != ClaudeCodeStream.QuestionTool)
            {
                // A place in axKit's own folders: no fourth answer, and why (AlwaysAsked).
                lines.AddRange([string.Empty, OwnPlaceAsked]);
            }

            lines.AddRange([string.Empty, "What the call holds:"]);
            var held = new List<string>();
            if (_ask.Input.ValueKind == JsonValueKind.Object)
            {
                foreach (var member in _ask.Input.EnumerateObject())
                {
                    var value = member.Value.ValueKind == JsonValueKind.String ? member.Value.GetString() ?? string.Empty : member.Value.GetRawText();
                    var parts = value.Replace("\r\n", "\n").Split('\n');
                    if (parts.Length == 1)
                    {
                        held.Add($"{Shown(member.Name)}: {Shown(parts[0])}");
                    }
                    else
                    {
                        held.Add(Shown(member.Name) + ":");
                        held.AddRange(parts.Select(Shown));
                    }
                }
            }

            // The explanation is a notice's text, read by heading: a line of the input that would start a heading, an
            // underline, a code block or a comment is written as axKit Tools' explanation writes it (McpRun.OnItsOwnLine),
            // the input as one text, so that each line is judged under the one above it.
            if (held.Count > 0)
            {
                // Security rule SR-121: The headings of the explanation of a program's request, and of its question's text, are axKit's own.
                lines.Add(AxKit.Core.Mcp.McpRun.OnItsOwnLine(string.Join("\n", held)));
            }

            return string.Join("\n", lines);
        }
    }

    /// <summary>
    /// The reason that came with the question as one line after <paramref name="start"/>, its lines joined by a space and
    /// its hidden characters written out, so that every word of it follows the label that says whose words they are and
    /// none can stand on a line of its own as axKit's; <paramref name="none"/> alone when it is empty.
    /// </summary>
    private IEnumerable<string> ReasonLines(string start, string none)
    {
        var parts = _ask.Reason.Split('\r', '\n').Select(part => part.Trim()).Where(part => part.Length > 0).ToList();
        return parts.Count == 0 ? [none] : [start + Shown(string.Join(" ", parts))];
    }

    /// <summary>
    /// One line of what Claude asks, as it is put into a control: every character that is not seen or heard itself
    /// (a control character, a zero-width or direction character) written out as its code, a tab kept. A text box
    /// ends its text at a character of code 0, so that without this the explanation could stop before the part that
    /// matters, while a yes would run all of it.
    /// </summary>
    private static string Shown(string line) => DisplayText.VisibleLine(line);

    /// <summary>
    /// Takes what the user chose: the key of an answer ("2"), several keys where several may be chosen ("1,3"), or,
    /// while <see cref="WordsPrompt"/> is set, the user's own words. Gives the answer for Claude Code when the whole
    /// is answered; null while more follows (<see cref="Current"/> or <see cref="WordsPrompt"/> has changed) and for
    /// what is no answer here, which changes nothing.
    /// </summary>
    public string? Answer(string given)
    {
        if (IsPlan)
        {
            return AnswerPlan(given);
        }

        if (!_ask.IsQuestion)
        {
            if (WordsPrompt is not null)
            {
                // The words after "No, and tell Claude why": the refusal goes with them.
                var why = given.Trim();
                if (why.Length == 0)
                {
                    return null;
                }

                WordsPrompt = null;
                ToldWhy = why;
                return ClaudeCodeStream.DenyAnswer(ClaudeCodeStream.RefusedWithWords(why));
            }

            switch (given.Trim())
            {
                case RefuseWhyKey:
                    // The words are asked for next, in the window's field, as for Other on Claude's own question.
                    WordsPrompt = ClaudeCodeTexts.TextPromptFor(int.Parse(RefuseWhyKey, CultureInfo.InvariantCulture), RefuseWhyLabel);
                    return null;
                case RefuseKey:
                    return Refusal();
                case OnceKey:
                    return ClaudeCodeStream.AllowAnswer(_ask.Input);
                case LastingKey when _lasting is not null:
                    // What Claude Code suggested, given back as it came (the maintainer's decision of 2026-12-16).
                    return ClaudeCodeStream.AllowWithSuggested(_ask.Input, _ask.Suggested);
                case LastingKey when OffersSessionYes:
                    // The window's yes for the session (the maintainer's decision of 2026-12-18): Claude Code is told
                    // what Yes, once tells it, and nothing more; the window remembers the rest (GivesSessionYes).
                    return ClaudeCodeStream.AllowAnswer(_ask.Input);
                default:
                    return null;
            }
        }

        var asked = _ask.Questions[_at];
        if (WordsPrompt is not null)
        {
            var words = given.Trim();
            if (words.Length == 0)
            {
                return null;
            }

            WordsPrompt = null;
            return Next(asked, [.. _chosen, words]);
        }

        var keys = given.Split([' ', ','], StringSplitOptions.RemoveEmptyEntries);
        if (keys.Length == 0 || (keys.Length > 1 && !asked.Several))
        {
            return null;
        }

        var labels = new List<string>();
        var other = false;
        foreach (var key in keys)
        {
            if (!int.TryParse(key, NumberStyles.None, CultureInfo.InvariantCulture, out var number) || number < 1 || number > asked.Choices.Count + 1)
            {
                return null;
            }

            if (number == asked.Choices.Count + 1)
            {
                other = true;
            }
            else if (!labels.Contains(asked.Choices[number - 1].Label))
            {
                labels.Add(asked.Choices[number - 1].Label);
            }
        }

        if (other)
        {
            _chosen = labels;
            WordsPrompt = ClaudeCodeTexts.TextPromptFor(asked.Choices.Count + 1, ClaudeCodeTexts.OtherAnswer);
            return null;
        }

        return Next(asked, labels);
    }

    /// <summary>
    /// The line that stays in the conversation when the user chose the fourth answer (<see cref="LastingKey"/>),
    /// Claude Code's own lasting yes or the window's yes for the session, or null for every other answer: from then on
    /// the user is asked less, and without this line nothing in the window would say afterwards that such a word had
    /// been given, or where it is kept. Not while the user's own words are awaited: words that are exactly that key are
    /// words, the refusal goes with them, and the line would otherwise say the tool was allowed.
    /// </summary>
    public string? StandingWords(string given) =>
        !IsToolCall || WordsPrompt is not null || given.Trim() != LastingKey ? null
        : _lasting is not null ? $"You allowed {Who}'s use of {Shown(_ask.Tool)}, and gave Claude Code back its suggestion: {string.Join(", and ", LastingWhole)}."
        : !OffersSessionYes ? null
        : _ask.HookAsks ? $"You allowed {Who}'s use of {Shown(_ask.Tool)}, and axChatCloud allows it without asking you for the rest of this session whenever a hook asks {(_ask.Reason.Length == 0 ? "without a reason" : "with the same reason")} about any use of {Shown(_ask.Tool)}."
        : $"You allowed {Who}'s use of {Shown(_ask.Tool)}, and axChatCloud allows every use of {Shown(_ask.Tool)} without asking you for the rest of this session, unless a hook asks.";

    /// <summary>
    /// A plan's answer (SM-7.7; measured 2026-11-26 with Claude Code 2.1.332, the probe's cases plan-manual, plan-edits,
    /// plan-auto and plan-keep): a yes lets the call run and sets the mode the work goes on in, in the answer itself,
    /// which Claude Code follows (its next status names that mode); the no that keeps planning asks for the user's words
    /// first and sends the plan back with them, and Claude plans again and asks anew. Null while the words are awaited
    /// and for what is no answer here.
    /// </summary>
    private string? AnswerPlan(string given)
    {
        if (WordsPrompt is not null)
        {
            var words = given.Trim();
            if (words.Length == 0)
            {
                return null;
            }

            WordsPrompt = null;
            ToldWhy = words;
            return ClaudeCodeStream.DenyAnswer(ClaudeCodeStream.KeepPlanning(words));
        }

        switch (given.Trim())
        {
            case KeepPlanningKey:
                WordsPrompt = ClaudeCodeTexts.TextPromptFor(int.Parse(KeepPlanningKey, CultureInfo.InvariantCulture), KeepPlanningLabel);
                return null;
            case PlanManualKey:
                _planApproved = PlanManualKey;
                // The yes goes on in the mode named, by Claude Code's own name (measured: the answer's mode is the mode in force after it).
                return ClaudeCodeStream.AllowWithMode(_ask.Input, ClaudeCodeStream.ManualMode);
            case PlanAutoKey:
                _planApproved = PlanAutoKey;
                return ClaudeCodeStream.AllowWithMode(_ask.Input, ClaudeCodeStream.AutoMode);
            default:
                return null;
        }
    }

    /// <summary>A plan's question, an approval: who wrote it and what it asks in its title, the caution and then the plan in its text, and the no that keeps planning first.</summary>
    private Question Plan() =>
        new($"{Who} has a plan and asks to carry it out", [AiCaution.PlanAsked(Who), .. PlanLines().Where(line => line.Trim().Length > 0)],
        [
            new QuestionOption(KeepPlanningKey, KeepPlanningLabel) { AsksForWords = true },
            new QuestionOption(PlanManualKey, PlanManualLabel),
            new QuestionOption(PlanAutoKey, PlanAutoLabel),
            new QuestionOption(PlanReadKey, "Read the whole plan"),
        ])
        {
            ClaudeAsks = true,
            // Named and said as an approval, a kind of its own (Question.Heading, QuestionOpening; the maintainer, 2026-12-15).
            Kind = AskType.Approval,
        };

    /// <summary>
    /// Once Claude's own questions are answered as a whole: the record Claude Code's screen prints in their place,
    /// its label, then a row for each question with the answer given ("· Which colour? → Red"), so that the
    /// conversation keeps what was answered (<see cref="LineKind.AnswerRecord"/>). Empty
    /// for a tool call's question, before the last answer, and after a refusal, which answers nothing.
    /// </summary>
    public IReadOnlyList<string> AnswerRecord
    {
        get
        {
            if (_planApproved is { } approved)
            {
                // A plan approved: the plan stays in the conversation under the answer given, to be read again while
                // Claude carries it out (SM-7.7).
                return [$"You approved {Who}'s plan, {(approved == PlanAutoKey ? "with auto mode" : "and approve each edit yourself")}:", .. PlanLines()];
            }

            if (!_ask.IsQuestion || _at < _ask.Questions.Count)
            {
                return [];
            }

            List<string> rows = [ClaudeCodeTexts.AnsweredLabelText];
            for (var i = 0; i < _ask.Questions.Count && i < _given.Count; i++)
            {
                rows.Add(ClaudeCodeTexts.AnsweredRowStart + Shown(_ask.Questions[i].Text) + ClaudeCodeTexts.AnsweredArrow + Shown(_given[i]));
            }

            return rows;
        }
    }

    /// <summary>
    /// Escape. While the user's own words are awaited, back to the question's list, and null. Else no to the whole:
    /// the answer that refuses, also for Claude's own questions (SM-7.5).
    /// </summary>
    public string? Escape()
    {
        if (WordsPrompt is not null)
        {
            WordsPrompt = null;
            _chosen = [];
            return null;
        }

        return Refusal();
    }

    /// <summary>The answer that refuses, whatever is asked: for an interrupt, and for a question the window cannot ask.</summary>
    public static string Refusal() => ClaudeCodeStream.DenyAnswer(ClaudeCodeStream.RefusedWords);

    private string? Next(AskQuestion asked, IReadOnlyList<string> answer)
    {
        var joined = string.Join(", ", answer);
        _answers[asked.Text] = joined;
        _given.Add(joined);
        _chosen = [];
        _at++;
        if (_at < _ask.Questions.Count)
        {
            Current = Own(_at);
            return null;
        }

        return ClaudeCodeStream.QuestionAnswer(_ask.Input, _answers);
    }

    /// <summary>
    /// A tool call's question: who asks and for what in its title, the caution in its text, and no first. A hook's
    /// question says in its title that a hook asks, and holds the hook's reason, labelled as the hook's, after the
    /// caution (SM-7.4). The fourth answer is Claude Code's own lasting yes where it suggests one, and the window's yes
    /// for the session everywhere else, where the question is extra sensitive.
    /// </summary>
    private Question Permission()
    {
        var about = _folder.Length > 0 && _ask.About.StartsWith(_folder, StringComparison.OrdinalIgnoreCase) ? _ask.About[_folder.Length..] : _ask.About;
        // A command of several lines, or a long one, is named by its start alone: the title says that more follows,
        // since a yes runs all of it.
        var more = _ask.AboutCut ? MoreWords : string.Empty;
        // What the title names is shown with its hidden characters written out (a direction mark, a control
        // character), and Claude's own description of a call is said as Claude's, never as the action (rule 11).
        about = Shown(about);
        var tool = Shown(_ask.Tool);
        var named = _ask.HookAsks
            ? about.Length == 0 ? $"A hook asks before {Who} uses {tool}"
                : _ask.AboutDescribes ? $"A hook asks before {Who} uses {tool}, which {Who} describes as: {about}"
                : $"A hook asks before {Who} uses {tool}: {about}"
            : about.Length == 0 ? $"{Who} asks to use {tool}"
            : _ask.AboutDescribes ? $"{Who} asks to use {tool}, and describes it as: {about}"
            : $"{Who} asks to use {tool}: {about}";
        // The fourth answer: Claude Code's own lasting yes, or the window's yes for the session, which makes the
        // question extra sensitive (the maintainer's decision of 2026-12-18): its title starts with those words and
        // its text says, after the caution, that it needs extra care, every time it is read.
        // Security rule SR-41: Running is never where a question about an AI's command starts.
        List<QuestionOption> options =
        [
            new QuestionOption(RefuseKey, "No"),
            new QuestionOption(RefuseWhyKey, RefuseWhyLabel) { AsksForWords = true },
            new QuestionOption(OnceKey, "Yes, once"),
        ];
        // No fourth answer for the one kind of call the window never answers by itself (AlwaysAsked) when Claude Code
        // offers no lasting yes of its own; the explanation is the fourth answer then (ExplainKeyHere).
        if (_lasting is not null || OffersSessionYes)
        {
            options.Add(new QuestionOption(LastingKey, LastingLabel));
        }

        options.Add(new QuestionOption(ExplainKeyHere, $"Explain what {Who} asks to do"));
        List<string> text = [AiCaution.Asked(Who)];
        if (OffersSessionYes)
        {
            text.Add(AiCaution.ExtraCare);
        }

        if (_ask.HookAsks)
        {
            text.AddRange(ReasonLines(HookReasonStart, HookNoReason));
        }

        return new Question(
            (OffersSessionYes ? AiCaution.ExtraSensitive : string.Empty) + named + more,
            text,
            options)
        {
            // The tool and its target in a few words, on every answer's label (PermissionCore, SPEC.md D33); Claude's
            // own description of a call is no target, so then the tool alone. What the title names is the call's first
            // line alone (ClaudeCodeStream.Subject), so the mark that more follows comes from the question, which
            // knows (AboutCut): otherwise "git status" over "git push --force origin main" would be "Bash git status"
            // on every answer, a yes to both lines.
            Core = PermissionCore.Of(tool, _ask.AboutDescribes ? string.Empty : about, more: _ask.AboutCut, path: _ask.AboutIsPath),
            ClaudeAsks = true,
            // Named and said as a permission request (Question.Heading, QuestionOpening; the maintainer, 2026-12-15).
            Kind = AskType.Permission,
        };
    }

    /// <summary>One of Claude's own questions: its choices by number, each with Claude's word about it where that says more than its name, and Other last.</summary>
    private Question Own(int index)
    {
        var asked = _ask.Questions[index];
        var options = new List<QuestionOption>();
        for (var i = 0; i < asked.Choices.Count; i++)
        {
            var choice = asked.Choices[i];
            var says = choice.Description.Length > 0 && !string.Equals(choice.Description, choice.Label, StringComparison.OrdinalIgnoreCase);
            options.Add(new QuestionOption(Key(i + 1), Shown(says ? choice.Label + ClaudeCodeTexts.AnswerDash + choice.Description : choice.Label)));
        }

        options.Add(new QuestionOption(Key(asked.Choices.Count + 1), ClaudeCodeTexts.OtherAnswer) { AsksForWords = true });
        return new Question(Shown(asked.Text), [], options)
        {
            AllowsSeveral = asked.Several,
            Step = _ask.Questions.Count > 1 ? (index + 1, _ask.Questions.Count) : null,
            ClaudeAsks = true,
        };
    }

    private static string Key(int number) => number.ToString(CultureInfo.InvariantCulture);
}
