using AxKit.Core.Events;

namespace AxKit.Core.Transcript;

/// <summary>
/// A list that arrived by itself and was left beside the reader (a conversation window's, <see cref="QuestionOpening.StaysWithReader"/>),
/// which the user has not visited yet: what its words were, so that the window says them again, or plays its sound
/// again (axChatCloud), each time it becomes
/// the active one while the list still shows there (the second reader's finding of 2026-12-22: said from a window behind,
/// where NVDA speaks nothing, they were never heard, and he came back to the conversation with no word that a question
/// waits). The focus is never moved for it. Pure; the window tells it each moment (<c>AxKit.Forms/ConversationForm</c>).
/// </summary>
public sealed class UnvisitedQuestion
{
    /// <summary>The words of the list left beside the reader and not visited since; null when none.</summary>
    private BesideReaderWords? _words;

    /// <summary>A list arrived by itself and was left beside the reader, its words said as <paramref name="words"/>.</summary>
    public void LeftBeside(BesideReaderWords words) => _words = words;

    /// <summary>The focus came into the area's list or field: it is visited, and nothing is said again for it.</summary>
    public void Visited() => _words = null;

    /// <summary>
    /// The window became the active one: the words to say again, or null. <paramref name="arrivedListShows"/>: a list
    /// that arrived by itself still shows in the area (the area's <c>Arrived</c>); when none does, the list went
    /// unvisited (answered elsewhere, taken back) and nothing is said for it again.
    /// </summary>
    public BesideReaderWords? AtActivation(bool arrivedListShows)
    {
        if (!arrivedListShows)
        {
            _words = null;
        }

        return _words;
    }
}

/// <summary>What the words of a list beside the reader are made of (<see cref="QuestionOpening.BesideReader"/>): the kind of event they are raised as, the kind of request, and whether a turn the program began by itself asked it.</summary>
public sealed record BesideReaderWords(EventKind Kind, AskType Type, bool Background);
