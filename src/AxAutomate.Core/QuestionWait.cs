namespace AxAutomate.Core;

/// <summary>
/// The wait of a run's thread on the answer to the question before the run (SPEC.md AU-D11): the window shows the
/// notice and completes <c>answer</c> from it, true for Run and false for Cancel, which is the notice's default, so
/// that Enter and Escape both give false; this thread waits here and plays nothing meanwhile. A stop asked with
/// Escape, or the window closed, while the notice waits is a Cancel: the run's thread never waits on a window that
/// is gone. Pure but for the waiting, and tested (<c>WorkflowSettingsQuestionTests</c>).
/// </summary>
public static class QuestionWait
{
    /// <summary>How often the wait looks whether the window is gone or a stop was asked, in milliseconds.</summary>
    public const int LookMs = 250;

    /// <summary>
    /// The answer once it is given; false, without waiting on, as soon as <paramref name="gone"/> says that a stop
    /// was asked or the window closed. Nothing but an answer of true lets a run start.
    /// </summary>
    public static bool Answered(Task<bool> answer, Func<bool> gone, int lookMs = LookMs)
    {
        while (!answer.Wait(lookMs))
        {
            if (gone())
            {
                return false;
            }
        }

        return answer.Result;
    }
}
