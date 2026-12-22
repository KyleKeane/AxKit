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
        [Path.Combine("src", "AxKit.Forms", "TextEditorForm.cs")] = (2, "the text editor shell, not a conversation window: Go to line and an editor's offer, in the editor's own area"),
    };

    [GeneratedRegex(@"\.Show(?:List|Field)\(")]
    private static partial Regex Shows();

    /// <summary>A member's declaration: a line at the class's indentation that starts with an access word and opens its parameters.</summary>
    [GeneratedRegex(@"^    (?:private|protected|public|internal)\b[^\n]*\(", RegexOptions.Multiline)]
    private static partial Regex Member();

    private const string Guard = "OwnListRefused()";

    [Fact]
    public void Every_list_of_a_windows_own_asks_the_guard_before_it_takes_the_message_fields_place()
    {
        var root = SourceTexts.RepositoryRoot();
        var offenders = new List<string>();
        var unguarded = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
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
                if (member is null || !text[member.Index..call.Index].Contains(Guard, StringComparison.Ordinal))
                {
                    unguarded[relative] = unguarded.GetValueOrDefault(relative) + 1;
                }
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
