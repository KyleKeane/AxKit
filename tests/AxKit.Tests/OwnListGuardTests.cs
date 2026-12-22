using System.Text.RegularExpressions;

namespace AxKit.Tests;

/// <summary>
/// A request is never emptied unanswered by a list of the window's own (docs/axKit/SPEC.md AX-6.4; axChatCloud D33,
/// Arrival; the second reader's finding of 2026-12-22): while what a program or an AI assistant asks shows in the
/// message field's place, a command that would put a list or a field of the window's own there (Recent commands, Open a
/// conversation, Choose the model) is refused with "Answer the question first" and the request stays. One guard,
/// <c>ConversationForm.OwnListRefused</c>, asked by every such caller; read off the sources, in the manner of
/// <see cref="ControlAreaHoldTests"/>: a call of an area's <c>ShowList</c> or <c>ShowField</c> whose member does not
/// ask the guard before it fails, unless the table below lists its file with its reason.
/// </summary>
[Trait("Holds", "answers")]
public sealed partial class OwnListGuardTests
{
    /// <summary>
    /// The callers that put a control into an area without asking the guard, by file, with how many calls and why: a
    /// request's own road (which marks what it shows a request), or an area that is not a conversation window's message
    /// field's place. Add a caller only when what it shows is a request, or cannot stand where a request waits.
    /// </summary>
    private static readonly IReadOnlyDictionary<string, (int Calls, string Why)> Unguarded = new Dictionary<string, (int, string)>(StringComparer.OrdinalIgnoreCase)
    {
        [Path.Combine("src", "AxKit.Forms", "AxKitForm.Mcp.cs")] = (2, "ShowOfferedRequestIn, the road of an AI assistant's request itself (marked a request by ConversationForm.ShowRequestInArea); and the door's question of a sensitive window, in an area of its own over the whole window, never the message field's place"),
        [Path.Combine("src", "AxChatCloud", "MainForm.Area.cs")] = (2, "AreaList and AreaField, axChatCloud's one funnel into its area: Claude Code's questions, the field of the user's own words to one and an AI assistant's request (each marked a request, MarkRequestShown); the window's own lists of a value ask the guard in StreamChoose (held below), and the conversation to resume is offered at a start, while nothing runs that could ask"),
        [Path.Combine("src", "AxChatLocal", "ChatForm.cs")] = (1, "Offer, the models of a connection that answered: they come of the server's answer, with no key of the user's, so no refusal is said for them; while a request shows they wait (OfferWait) and are offered when it is gone (held below)"),
        [Path.Combine("src", "AxKit.Forms", "TextEditorForm.cs")] = (2, "the text editor shell, not a conversation window: Go to line and an editor's offer, in the editor's own area"),
    };

    /// <summary>
    /// The members that call axChatCloud's helpers <c>AreaList</c> and <c>AreaField</c> (which the table above lets
    /// through) without asking the guard, each by file and member with its reason: every one of them shows a request.
    /// Any other caller of a helper asks the guard first, in the member's own flow.
    /// </summary>
    private static readonly IReadOnlyDictionary<string, string> HelperCallers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        [Path.Combine("src", "AxChatCloud", "MainForm.Area.cs") + "#ShowQuestionList"] = "Claude's question as a list, marked a request when Claude asks it; the window's own lists of a value come through it with a guard of their own in StreamChoose (held below)",
        [Path.Combine("src", "AxChatCloud", "MainForm.Area.cs") + "#ShowOwnAnswer"] = "the field of the user's own words to Claude's question: a request (marked)",
        [Path.Combine("src", "AxChatCloud", "MainForm.Mcp.cs") + "#AskOffer"] = "an AI assistant's request: a request (marked)",
    };

    /// <summary>
    /// Members whose guard stands inside a branch that returns, so that the call after the branch is reached only with
    /// no request showing (the depth rule below cannot see that), by file and member with why.
    /// </summary>
    private static readonly IReadOnlyDictionary<string, string> GuardInABranch = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        [Path.Combine("src", "AxChatLocal", "ChatForm.Connections.cs") + "#AskFill"] = "if (RequestShows) { the page comes back, OwnListRefused(); return; }: the page is put back before the refusal is said",
    };

    [GeneratedRegex(@"\.Show(?:List|Field)\(")]
    private static partial Regex Shows();

    /// <summary>A call of a helper the table lets through; its own declaration (a type before its name) is none.</summary>
    [GeneratedRegex(@"(?<!void )\bArea(?:List|Field)\(")]
    private static partial Regex HelperCalls();

    /// <summary>A method group of the area's show methods or of the helpers: a name not followed by its parenthesis.</summary>
    [GeneratedRegex(@"\.Show(?:List|Field)\b(?!\s*\()|(?<!void )\bArea(?:List|Field)\b(?!\s*\()")]
    private static partial Regex MethodGroups();

    /// <summary>A member's declaration: a line at the class's indentation that starts with an access word and opens its parameters.</summary>
    [GeneratedRegex(@"^    (?:private|protected|public|internal)\b[^\n]*\(", RegexOptions.Multiline)]
    private static partial Regex Member();

    private const string Guard = "OwnListRefused()";

    /// <summary>The member's name: the word before the first parenthesis of its declaration.</summary>
    private static string MemberName(string text, Match member)
    {
        var line = member.Value;
        var open = line.IndexOf('(');
        var end = open;
        while (end > 0 && line[end - 1] == ' ')
        {
            end--;
        }

        var start = end;
        while (start > 0 && (char.IsLetterOrDigit(line[start - 1]) || line[start - 1] == '_'))
        {
            start--;
        }

        return line[start..end];
    }

    /// <summary>
    /// Whether the guard at <paramref name="at"/> is asked in the form whose answer is used: in the condition of an
    /// <c>if</c> (alone or joined by <c>||</c>, never <c>&amp;&amp;</c>) whose branch returns, with or without braces. A bare
    /// statement <c>OwnListRefused();</c> refuses aloud and then goes on to replace the request.
    /// </summary>
    internal static bool AnswerIsUsed(string text, int at)
    {
        var lineStart = text.LastIndexOf('\n', at) + 1;
        var before = text[lineStart..at].TrimStart();
        if (!before.StartsWith("if (", StringComparison.Ordinal) || before.Contains("&&", StringComparison.Ordinal))
        {
            return false;
        }

        var after = text[at..Math.Min(text.Length, at + 160)];
        var close = after.IndexOf("\n", StringComparison.Ordinal);
        var rest = close < 0 ? after : after[close..];
        var branch = rest.TrimStart();
        if (branch.StartsWith('{'))
        {
            branch = branch[1..].TrimStart();
        }

        return branch.StartsWith("return", StringComparison.Ordinal) || after[..(close < 0 ? after.Length : close)].Contains("return", StringComparison.Ordinal);
    }

    /// <summary>
    /// Whether the guard is asked before the call, in a block that still holds at the call: a guard in a branch that has
    /// closed by then (another branch of the same member) does not count. Braces are counted from the member's declaration.
    /// </summary>
    private static bool AsksGuardFirst(string text, int memberStart, int call)
    {
        var depth = 0;
        var guards = new List<int>();
        for (var i = memberStart; i < call; i++)
        {
            switch (text[i])
            {
                case '{':
                    depth++;
                    break;
                case '}':
                    depth--;
                    guards.RemoveAll(at => at > depth);
                    break;
                default:
                    if (text[i] == Guard[0] && string.CompareOrdinal(text, i, Guard, 0, Guard.Length) == 0 && AnswerIsUsed(text, i))
                    {
                        guards.Add(depth);
                    }

                    break;
            }
        }

        return guards.Count > 0;
    }

    [Fact]
    public void A_guard_counts_only_where_its_answer_is_used()
    {
        const string Used = "    private void A()\n    {\n        if (OwnListRefused())\n        {\n            return;\n        }\n\n        _area.ShowList(";
        const string UsedJoined = "    private void A()\n    {\n        if (OwnListRefused() || _asking is not null)\n        {\n            return;\n        }\n\n        _area.ShowList(";
        const string Bare = "    private void A()\n    {\n        OwnListRefused();\n        _area.ShowList(";
        const string Unused = "    private void A()\n    {\n        if (OwnListRefused())\n        {\n            Log();\n        }\n\n        _area.ShowList(";
        Assert.True(AsksGuardFirst(Used, 0, Used.Length));
        Assert.True(AsksGuardFirst(UsedJoined, 0, UsedJoined.Length));
        Assert.False(AsksGuardFirst(Bare, 0, Bare.Length));
        Assert.False(AsksGuardFirst(Unused, 0, Unused.Length));
    }

    [Fact]
    public void Every_list_of_a_windows_own_asks_the_guard_before_it_takes_the_message_fields_place()
    {
        var root = SourceTexts.RepositoryRoot();
        var offenders = new List<string>();
        var unguarded = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var calledHelperCallers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var file in Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(root, file);
            if (relative.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                || relative.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                || relative.EndsWith(Path.Combine("AxKit.Forms", "ControlArea.cs"), StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var text = File.ReadAllText(file).ReplaceLineEndings("\n");
            var members = Member().Matches(text);
            foreach (Match call in Shows().Matches(text))
            {
                var lineStart = text.LastIndexOf('\n', call.Index) + 1;
                if (text[lineStart..call.Index].TrimStart().StartsWith("//", StringComparison.Ordinal))
                {
                    // A comment may name the method.
                    continue;
                }

                // The member the call stands in: the last declaration before it.
                var member = members.LastOrDefault(declaration => declaration.Index < call.Index);
                if (member is null || !(AsksGuardFirst(text, member.Index, call.Index) || GuardInABranch.ContainsKey(relative + "#" + MemberName(text, member))))
                {
                    unguarded[relative] = unguarded.GetValueOrDefault(relative) + 1;
                }
            }

            // The helpers the table lets through: each caller asks the guard first, or is listed with its reason.
            foreach (Match call in HelperCalls().Matches(text))
            {
                var lineStart = text.LastIndexOf('\n', call.Index) + 1;
                if (text[lineStart..call.Index].TrimStart().StartsWith("//", StringComparison.Ordinal))
                {
                    continue;
                }

                var member = members.LastOrDefault(declaration => declaration.Index < call.Index);
                var key = member is null ? "?" : relative + "#" + MemberName(text, member);
                if (member is null || !(AsksGuardFirst(text, member.Index, call.Index) || HelperCallers.ContainsKey(key) || GuardInABranch.ContainsKey(key)))
                {
                    offenders.Add($"{key} calls {call.Value.TrimEnd('(')} without asking {Guard} first, and the table of helper callers does not list it");
                }

                calledHelperCallers.Add(key);
            }

            // A method group of the area's show methods or the helpers is a call this test cannot follow.
            foreach (Match group in MethodGroups().Matches(text))
            {
                var lineStart = text.LastIndexOf('\n', group.Index) + 1;
                if (!text[lineStart..group.Index].TrimStart().StartsWith("//", StringComparison.Ordinal))
                {
                    offenders.Add($"{relative} names {group.Value.TrimStart('.')} as a method group: call it, so that the guard before it can be read");
                }
            }
        }

        foreach (var key in HelperCallers.Keys)
        {
            if (!calledHelperCallers.Contains(key))
            {
                offenders.Add($"{key} is listed as a caller of a helper and is none: take it off the list");
            }
        }

        foreach (var (file, calls) in unguarded)
        {
            if (!Unguarded.TryGetValue(file, out var allowed) || allowed.Calls != calls)
            {
                offenders.Add($"{file} puts {calls} controls into an area without asking {Guard} first, and the table allows {(Unguarded.TryGetValue(file, out var known) ? known.Calls : 0)}");
            }
        }

        foreach (var (file, allowed) in Unguarded)
        {
            if (!unguarded.ContainsKey(file))
            {
                offenders.Add($"{file} is listed for {allowed.Calls} unguarded calls and has none: take it off the list");
            }
        }

        Assert.True(offenders.Count == 0,
            "A list of the window's own never takes the place of a request that waits unanswered (SPEC AX-6.4): " + string.Join("; ", offenders));
    }

    /// <summary>
    /// The roads the table lets through, held where they stand: axChatCloud's lists of a value ask the guard; every
    /// request's road marks what it shows a request; Enter on a line of a console window asks it before it empties the
    /// area; and the guard decides by the request alone, never by the area's <c>Arrived</c>, which a list a run through
    /// axKit Tools opened also has, so that "Answer the question first" is never said where no question waits.
    /// </summary>
    [Fact]
    public void The_requests_roads_mark_a_request_and_the_guard_asks_for_a_request_alone()
    {
        var root = SourceTexts.RepositoryRoot();
        string Read(params string[] parts) => File.ReadAllText(Path.Combine([root, "src", .. parts])).ReplaceLineEndings("\n");

        var stream = Read("AxChatCloud", "MainForm.Stream.cs");
        var choose = stream[stream.IndexOf("private void StreamChoose(", StringComparison.Ordinal)..];
        Assert.Contains("if (OwnListRefused() || _asking is not null)", choose[..choose.IndexOf("model.Ask(choice.Question);", StringComparison.Ordinal)], StringComparison.Ordinal);

        var area = Read("AxChatCloud", "MainForm.Area.cs");
        Assert.Contains("if (question.ClaudeAsks)\n            {\n                // What Claude Code asks is a request; a list of the window's own is not (ConversationForm.OwnListRefused).\n                MarkRequestShown();", area, StringComparison.Ordinal);
        var own = area[area.IndexOf("private void ShowOwnAnswer(", StringComparison.Ordinal)..];
        Assert.Contains("MarkRequestShown();", own[..own.IndexOf("private void SendEscape()", StringComparison.Ordinal)], StringComparison.Ordinal);
        var offer = Read("AxChatCloud", "MainForm.Mcp.cs");
        offer = offer[offer.IndexOf("private void AskOffer(", StringComparison.Ordinal)..];
        Assert.Contains("MarkRequestShown();", offer[..offer.IndexOf("OfferedRequestShownIn(Area, request);", StringComparison.Ordinal)], StringComparison.Ordinal);
        var local = Read("AxChatLocal", "ChatForm.cs");
        var offerMember = local[local.IndexOf("private void Offer(", StringComparison.Ordinal)..];
        offerMember = offerMember[..offerMember.IndexOf("Area.ShowList(", StringComparison.Ordinal)];
        Assert.Contains("if (RequestShows)\n        {\n            _offerWait.Hold(origin);", offerMember, StringComparison.Ordinal);
        Assert.DoesNotContain("Refuse(", offerMember[offerMember.IndexOf("_offerWait.Hold(origin);", StringComparison.Ordinal)..], StringComparison.Ordinal);
        var requests = Read("AxKit.Forms", "ConversationForm.Requests.cs");
        Assert.Contains("if (shown)\n        {\n            MarkRequestShown();", requests, StringComparison.Ordinal);

        var field = Read("AxKit.Forms", "ConsoleForm.Field.cs");
        var take = field[field.IndexOf("private void TakeLine(", StringComparison.Ordinal)..];
        take = take[..take.IndexOf("CloseArea();", StringComparison.Ordinal)];
        Assert.Contains(Guard, take, StringComparison.Ordinal);

        var window = Read("AxKit.Forms", "ConversationForm.cs");
        var guard = window[window.IndexOf("protected bool OwnListRefused()", StringComparison.Ordinal)..];
        guard = guard[..guard.IndexOf("return true;", StringComparison.Ordinal)];
        Assert.Contains("if (!RequestShows)", guard, StringComparison.Ordinal);
        Assert.DoesNotContain("Arrived", guard, StringComparison.Ordinal);
        Assert.Contains("protected bool RequestShows => Area.Current is { } shown && ReferenceEquals(shown, _requestControl);", window, StringComparison.Ordinal);
        Assert.Equal(1, window.Split("_requestControl = ").Length - 1);
    }
}
