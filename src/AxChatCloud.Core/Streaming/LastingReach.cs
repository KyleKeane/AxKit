using AxKit.Core;

namespace AxChatCloud.Core.Streaming;

/// <summary>
/// How far Claude Code's own lasting yes reaches, in one plain sentence of the explanation (docs/axChatCloud/stream-mode.md
/// SM-7.4; the maintainer's answer of 2026-12-22, "Yes, in the Explain text"): a yes that holds only one exact command,
/// the edits of files, or one folder, leaves the next call that differs asked again, and without this sentence that
/// next question reads as a yes that did not hold. The one table of these words, by the kind of each suggestion and,
/// for a rule, the reach Claude Code's own syntax gives it (<see cref="ClaudeCodeStream.ReachOf"/>); a kind or a rule
/// whose reach is not known here says so, and that Claude may ask again, never a guess. axChatCloud's own words:
/// nothing of Claude Code's text but the tool, the command, the site and the folder it suggested, each with its hidden
/// characters written out.
/// </summary>
public static class LastingReach
{
    /// <summary>How the sentence starts.</summary>
    public const string Start = "What answer " + StreamAsking.LastingKey + " covers: ";

    /// <summary>A rule without content, before the tool's name.</summary>
    public const string EveryUse = "every use of ";

    /// <summary>A command rule for one command: before the tool, then <see cref="CommandWord"/> and the command.</summary>
    public const string ExactStart = "only the exact ";

    /// <summary>Between the tool and the command of <see cref="ExactStart"/>.</summary>
    public const string CommandWord = " command ";

    /// <summary>A command rule for every command with the same start: before the tool, then <see cref="StartsWith"/> and the start.</summary>
    public const string PrefixStart = "every ";

    /// <summary>Between the tool and the start of <see cref="PrefixStart"/>.</summary>
    public const string StartsWith = " command that starts with ";

    /// <summary>A rule for one site: after <see cref="EveryUse"/> and the tool, before the site.</summary>
    public const string OnSite = " on ";

    /// <summary>A rule whose reach is not known here, before the rule as Claude Code writes it.</summary>
    public const string RuleNotKnown = "the rule ";

    /// <summary>
    /// The mode that allows the edits of files without asking and, by Claude Code's own description of it, common file
    /// commands in the working folders too; nothing of axKit's measured how far, so the sentence ends with
    /// <see cref="NotKnownEnd"/> and never says that anything else is asked.
    /// </summary>
    public const string Edits = "the edits and new files in the folders Claude works in and, by Claude Code's own description of that mode, common file commands there such as making, moving, copying and deleting files";

    /// <summary>Any other mode offered (manual, plan), before its words: the mode allows nothing more by itself.</summary>
    public const string ModeAlone = "nothing beyond this call: it only turns ";

    /// <summary>Folders to work in, before them, joined by <see cref="And"/>; <see cref="FoldersEnd"/> after.</summary>
    public const string Folders = "Claude's work in ";

    /// <summary>After the folders of <see cref="Folders"/>.</summary>
    public const string FoldersEnd = ", as in its own folder";

    /// <summary>A kind of suggestion not known here.</summary>
    public const string KindNotKnown = "something axKit cannot describe";

    /// <summary>Between two folders, or two rules of one suggestion.</summary>
    public const string And = " and ";

    /// <summary>Between two suggestions.</summary>
    public const string Between = "; and ";

    /// <summary>The end of a sentence whose every part is known.</summary>
    public const string Known = "; anything else is asked as before.";

    /// <summary>The end of a sentence with a part whose reach is not known or not measured: it may reach further than said, and less far than hoped.</summary>
    public const string NotKnownEnd = "; axKit cannot tell exactly how far that reaches, so it may cover more than these words say, and Claude may still ask again for a call you expect it to cover.";

    /// <summary>How long what a suggestion allows lasts and where, after what it allows.</summary>
    public static string Where(SuggestionPlace place) => place switch
    {
        SuggestionPlace.Session => ", for this session",
        SuggestionPlace.LocalSettings => ", in this folder from now on",
        SuggestionPlace.ProjectSettings => ", for this project from now on",
        SuggestionPlace.UserSettings => ", in every folder from now on",
        _ => string.Empty,
    };

    /// <summary>The sentence for what Claude Code suggested, all of it, in its order: what each part covers, then the end that says whether every part is known.</summary>
    public static string Sentence(IReadOnlyList<AskSuggestion> suggestions)
    {
        var parts = suggestions.Select(Part).ToList();
        return Start + string.Join(Between, parts.Select(part => part.Words)) + (parts.All(part => part.Known) ? Known : NotKnownEnd);
    }

    /// <summary>What one suggestion covers, and whether its reach is known here.</summary>
    public static (string Words, bool Known) Part(AskSuggestion suggestion)
    {
        var where = Where(suggestion.Place);
        switch (suggestion.Kind)
        {
            case SuggestionKind.AddRules:
                var rules = suggestion.Rules.Select(Rule).ToList();
                return (string.Join(And, rules.Select(rule => rule.Words)) + where, rules.All(rule => rule.Known));
            case SuggestionKind.SetMode when suggestion.Mode == ClaudeCodeStream.AcceptEditsMode:
                // Never said as known: its reach is Claude Code's description, not measured here.
                return (Edits + where, false);
            case SuggestionKind.SetMode when ClaudeCodeStream.ModeWords(suggestion.Mode) is { } mode:
                return (ModeAlone + mode + where, true);
            case SuggestionKind.AddDirectories:
                return (Folders + string.Join(And, suggestion.Directories.Select(Shown)) + FoldersEnd + where, true);
            default:
                return (KindNotKnown + where, false);
        }
    }

    /// <summary>What one rule covers, by the reach Claude Code's syntax gives it.</summary>
    private static (string Words, bool Known) Rule(AskRule rule)
    {
        var tool = Shown(rule.Tool);
        var (reach, subject) = ClaudeCodeStream.ReachOf(rule);
        return reach switch
        {
            RuleReach.EveryUse => (EveryUse + tool, true),
            RuleReach.ExactCommand => (ExactStart + tool + CommandWord + Shown(subject), true),
            RuleReach.CommandsStartingWith => (PrefixStart + tool + StartsWith + Shown(subject), true),
            RuleReach.Site => (EveryUse + tool + OnSite + Shown(subject), true),
            _ => (RuleNotKnown + Shown(ClaudeCodeStream.RuleText(rule)), false),
        };
    }

    /// <summary>A text Claude Code suggested as it is shown: every hidden character written out, whole.</summary>
    private static string Shown(string text) => DisplayText.VisibleCommand(text);
}
