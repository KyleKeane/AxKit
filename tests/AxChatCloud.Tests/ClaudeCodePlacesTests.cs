namespace AxChatCloud.Tests;

/// <summary>
/// The field names of Claude Code's stream and its session file are written in two places, <c>ClaudeCodeStream</c>
/// and <c>ClaudeCodeTranscript</c> (root CLAUDE.md rule 12): when Claude Code renames a field, those two files are
/// adjusted and nothing else, and what the user hears stays as it was. Read off the sources: one of the words as a
/// whole word inside a string literal of any other C# file of axChatCloud's two source folders fails here. Comments are
/// not looked at, since they name Claude Code's fields to explain the code, and an identifier is no string. The reading
/// of the literals is the shared one (<see cref="SourceTexts"/>). Claude Code's option words and permission mode names
/// stand in <c>ClaudeCodeStream</c> alone in the same way.
/// </summary>
[Trait("Holds", "access-layer")]
public sealed class ClaudeCodePlacesTests
{
    private const string RecordPlace = "ClaudeCodeTranscript";

    /// <summary>The non-interactive stream, whose lines hold some of the same words (a tool's call and result, the session's id).</summary>
    private const string StreamPlace = "ClaudeCodeStream";

    /// <summary>The fields of the stream that only Claude Code names so.</summary>
    private static readonly string[] StreamFields =
    [
        "session_id", "tool_name",
        // A message's states told by its id (docs/axChatCloud/stream-mode.md SM-5.10).
        "command_lifecycle", "command_uuid", "user_message_uuids", "msg_lifecycle_v1", "still_queued", "cancel_queued",
        // A question on the stream itself, its suggestions and who asks, and a question taken back (SM-7.3, SM-7.4).
        "can_use_tool", "permission_suggestions", "decision_reason_type", "decision_reason_hook_event", "control_cancel_request",
    ];

    /// <summary>The types, fields and values of the session file that only Claude Code names so.</summary>
    private static readonly string[] RecordWords =
    [
        "queue-operation", "promptSource", "isMeta", "isCompactSummary", "isSidechain",
        "queueTranscriptOnly", "tool_use_id", "tool_use", "tool_result", "compact_boundary",
    ];

    /// <summary>
    /// Claude Code's option words, each an argument of its own: a literal that is the word whole stands in
    /// <c>ClaudeCodeStream</c> alone (New session's presets, the default arguments and the restart line name its
    /// constants). A sentence for people that names an option, as the usage text does, is no argument and is not looked at.
    /// </summary>
    private static readonly string[] OptionWords = ["--continue", "--resume", "--permission-mode"];

    /// <summary>The names of Claude Code's permission modes that are no ordinary word ("default", "plan" and "auto" are, and stand in the same constants).</summary>
    private static readonly string[] ModeNames = ["acceptEdits", "bypassPermissions"];

    [Fact]
    public void Claude_Codes_option_words_and_mode_names_stand_in_ClaudeCodeStream_alone()
    {
        var offenders = new List<string>();
        var inPlace = new HashSet<string>(StringComparer.Ordinal);
        foreach (var folder in new[] { "src/AxChatCloud.Core", "src/AxChatCloud" })
        {
            foreach (var literal in SourceTexts.LiteralsUnder(folder))
            {
                var place = Path.GetFileName(literal.File).StartsWith(StreamPlace, StringComparison.Ordinal);
                var found = OptionWords.Where(word => literal.Text == word).Concat(ModeNames.Where(word => HoldsWord(literal.Text, word)));
                foreach (var word in found)
                {
                    if (place)
                    {
                        inPlace.Add(word);
                    }
                    else
                    {
                        offenders.Add($"{literal}: {word}");
                    }
                }
            }
        }

        Assert.True(offenders.Count == 0, "An option word or a mode name of Claude Code's outside ClaudeCodeStream, where its constant is (rule 12): " + string.Join("; ", offenders));
        Assert.DoesNotContain(OptionWords.Concat(ModeNames), word => !inPlace.Contains(word));
    }

    /// <summary>
    /// The constants that set a run's permission mode, and the files of axChatCloud's two source folders allowed to name
    /// them (SM-7.2, security rule SR-43: a mode comes only from the user's own choice): <c>--permission-mode</c> in New
    /// session's presets alone, and the mode that asks nothing nowhere but its own place.
    /// </summary>
    private static readonly (string Name, string[] Files)[] ModeSetters =
    [
        ("PermissionModeOption", ["ClaudeCodeStream.cs", "MainForm.NewSession.cs"]),
        ("BypassPermissionsMode", ["ClaudeCodeStream.cs"]),
    ];

    [Fact]
    public void The_permission_mode_option_is_named_by_New_sessions_presets_alone_and_the_mode_that_asks_nothing_by_its_place_alone()
    {
        var root = SourceTexts.RepositoryRoot();
        foreach (var (name, allowed) in ModeSetters)
        {
            var naming = new[] { "src/AxChatCloud.Core", "src/AxChatCloud" }
                .SelectMany(folder => Directory.GetFiles(Path.Combine(root, folder.Replace('/', Path.DirectorySeparatorChar)), "*.cs", SearchOption.AllDirectories))
                .Where(file => HoldsWord(File.ReadAllText(file), name))
                .Select(file => Path.GetFileName(file))
                .Order(StringComparer.Ordinal)
                .ToList();
            Assert.Equal(allowed.Order(StringComparer.Ordinal).ToList(), naming);
        }
    }

    [Fact]
    public void Claude_Codes_stream_and_record_words_stand_in_their_two_places_alone()
    {
        var words = StreamFields.Concat(RecordWords).ToList();
        var offenders = new List<string>();
        var inPlace = new HashSet<string>(StringComparer.Ordinal);
        foreach (var folder in new[] { "src/AxChatCloud.Core", "src/AxChatCloud" })
        {
            foreach (var literal in SourceTexts.LiteralsUnder(folder))
            {
                // The two places, and files beside them of the same name should either ever be split.
                var file = Path.GetFileName(literal.File);
                var place = file.StartsWith(RecordPlace, StringComparison.Ordinal) || file.StartsWith(StreamPlace, StringComparison.Ordinal);
                foreach (var word in words)
                {
                    if (!HoldsWord(literal.Text, word))
                    {
                        continue;
                    }

                    if (place)
                    {
                        inPlace.Add(word);
                    }
                    else
                    {
                        offenders.Add($"{literal}: {word}");
                    }
                }
            }
        }

        Assert.True(offenders.Count == 0, "A word of Claude Code's session file or stream outside ClaudeCodeTranscript and ClaudeCodeStream, where it belongs (rule 12): " + string.Join("; ", offenders));

        // The list is no stale one: each word watched is written in one of the two places.
        Assert.DoesNotContain(words, word => !inPlace.Contains(word));
    }

    [Theory]
    [InlineData("SessionStart", "SessionStart", true)]
    [InlineData("on SessionStart, then", "SessionStart", true)]
    [InlineData("SessionStarted", "SessionStart", false)]
    [InlineData("PreSessionStart", "SessionStart", false)]
    [InlineData("the_transcript_path", "transcript_path", false)]
    [InlineData("\\\"transcript_path\\\":", "transcript_path", true)]
    [InlineData("type=queue-operation;", "queue-operation", true)]
    [InlineData("tool_use_id", "tool_use", false)]
    public void A_word_is_found_whole_only(string text, string word, bool found)
    {
        Assert.Equal(found, HoldsWord(text, word));
    }

    /// <summary>Whether the text holds the word with no letter, digit or underscore directly in front of it or behind it.</summary>
    private static bool HoldsWord(string text, string word)
    {
        for (var at = text.IndexOf(word, StringComparison.Ordinal); at >= 0; at = text.IndexOf(word, at + 1, StringComparison.Ordinal))
        {
            var before = at == 0 || !IsWordCharacter(text[at - 1]);
            var end = at + word.Length;
            var after = end == text.Length || !IsWordCharacter(text[end]);
            if (before && after)
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsWordCharacter(char c) => char.IsLetterOrDigit(c) || c == '_';
}
