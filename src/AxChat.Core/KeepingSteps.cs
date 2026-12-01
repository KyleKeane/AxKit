namespace AxChat.Core;

/// <summary>
/// The steps of a window's keeping (SPEC.md CH-5.3): writes, removals and holds given back, each off the window's
/// thread after the one before, so that the last state is the one on disk and a removal never overtakes a write. A
/// step answers with why it failed, null when it did not; whatever it throws becomes its words, so the chain never
/// stays broken (the second look at C4, L4). <see cref="Settle"/> waits for the last step at the window's close (the
/// second look at C4b, M-c), for a bounded time. Called from one thread, the window's.
/// </summary>
public sealed class KeepingSteps
{
    /// <summary>How long the window's close waits for the last step (M-c).</summary>
    public static readonly TimeSpan CloseWait = TimeSpan.FromSeconds(2);

    /// <summary>The words the log gets when a step was still unfinished after <see cref="CloseWait"/>: fixed words alone (CH-7.4).</summary>
    public const string UnfinishedWords = "axChat: a kept conversation's write was still unfinished when the window closed";

    private Task<string?> _last = Task.FromResult<string?>(null);

    /// <summary>The last step asked for: it ends after every step before it.</summary>
    public Task<string?> Last => _last;

    /// <summary>A step after every step before it, off the caller's thread; its task answers with its words.</summary>
    public Task<string?> Then(Func<string?> step)
    {
        var before = _last;
        _last = Task.Run(async () =>
        {
            await before.ConfigureAwait(false);
            try
            {
                return step();
            }
            catch (Exception ex)
            {
                return ex.Message;
            }
        });
        return _last;
    }

    /// <summary>Waits at most <paramref name="most"/> for every step asked for to end; false when one is still running.</summary>
    public bool Settle(TimeSpan most)
    {
        try
        {
            return _last.Wait(most);
        }
        catch (AggregateException)
        {
            // A step never throws; a chain that did has ended all the same.
            return true;
        }
    }
}
