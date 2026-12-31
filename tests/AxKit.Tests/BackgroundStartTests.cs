using System.Diagnostics;
using AxKit.Core;

namespace AxKit.Tests;

/// <summary>A background app that does not answer (docs/axKit/SPEC.md AX-1.9): what a second start does, and which processes are the app's copy.</summary>
public sealed class BackgroundStartTests
{
    [Fact]
    public void A_copy_that_answered_ends_the_second_start_and_one_that_did_not_is_asked_about()
    {
        // The window found and answered: nothing to ask.
        Assert.Equal(SecondStart.End, BackgroundStart.Decide(windowFound: true, answered: true, hidden: false, testRun: false));
        // Found and silent: the copy hangs.
        Assert.Equal(SecondStart.Ask, BackgroundStart.Decide(windowFound: true, answered: false, hidden: false, testRun: false));
        // Not found, yet this start is the second, so the mutex is held: a copy without its window.
        Assert.Equal(SecondStart.Ask, BackgroundStart.Decide(windowFound: false, answered: false, hidden: false, testRun: false));
    }

    [Fact]
    public void A_start_in_a_test_run_that_the_user_could_have_made_never_asks_and_ends()
    {
        Assert.Equal(SecondStart.End, BackgroundStart.Decide(windowFound: true, answered: true, hidden: false, testRun: true));
        Assert.Equal(SecondStart.End, BackgroundStart.Decide(windowFound: true, answered: false, hidden: false, testRun: true));
        Assert.Equal(SecondStart.End, BackgroundStart.Decide(windowFound: false, answered: false, hidden: false, testRun: true));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_hidden_start_ends_when_the_copy_answered_and_waits_for_the_mutex_when_it_did_not(bool testRun)
    {
        Assert.Equal(SecondStart.End, BackgroundStart.Decide(windowFound: true, answered: true, hidden: true, testRun: testRun));
        // AX-13.4c: the old version still ending after an update, or another copy of axKit, holds the mutex without a window that answers.
        Assert.Equal(SecondStart.Wait, BackgroundStart.Decide(windowFound: true, answered: false, hidden: true, testRun: testRun));
        Assert.Equal(SecondStart.Wait, BackgroundStart.Decide(windowFound: false, answered: false, hidden: true, testRun: testRun));
    }

    [Fact]
    public void A_mutex_nobody_holds_is_taken_at_once()
    {
        using var mutex = new Mutex(initiallyOwned: false, OwnName());
        Assert.True(BackgroundStart.TakeWhenLetGo(mutex, TimeSpan.Zero));
        mutex.ReleaseMutex();
    }

    [Fact]
    public void A_mutex_let_go_within_the_wait_is_taken()
    {
        var name = OwnName();
        using var holding = new ManualResetEventSlim();
        // The holder lets go after a moment by itself, as an old copy that is ending.
        var holder = new Thread(() =>
        {
            using var held = new Mutex(initiallyOwned: true, name);
            holding.Set();
            Thread.Sleep(300);
            held.ReleaseMutex();
        });
        holder.Start();
        holding.Wait();

        using var mutex = new Mutex(initiallyOwned: false, name);
        var clock = Stopwatch.StartNew();
        Assert.True(BackgroundStart.TakeWhenLetGo(mutex, TimeSpan.FromSeconds(10)));
        Assert.True(clock.Elapsed < TimeSpan.FromSeconds(10));
        mutex.ReleaseMutex();
        holder.Join();
    }

    [Fact]
    public void A_mutex_whose_holder_ended_without_letting_go_is_taken()
    {
        // The mutex really is abandoned: a bare wait on it throws (and takes it, so a second one is made for the wait under test).
        using (var probe = AbandonedMutex())
        {
            Assert.Throws<AbandonedMutexException>(() => probe.WaitOne(0));
            probe.ReleaseMutex();
        }

        using var mutex = AbandonedMutex();
        Assert.True(BackgroundStart.TakeWhenLetGo(mutex, TimeSpan.FromSeconds(10)));
        mutex.ReleaseMutex();
    }

    /// <summary>
    /// A handle on a mutex of the test's own whose holder's thread made it, owning it, and ended without letting go, as
    /// a process Windows ends for an update. The holder makes it first (a request to own a named mutex that exists
    /// already is ignored), and the handle is opened while the holder still lives, so that the mutex outlasts it.
    /// </summary>
    private static Mutex AbandonedMutex()
    {
        var name = OwnName();
        var created = false;
        using var holding = new ManualResetEventSlim();
        using var opened = new ManualResetEventSlim();
        var holder = new Thread(() =>
        {
            var held = new Mutex(initiallyOwned: true, name, out created);
            holding.Set();
            opened.Wait();
            // The handle closed and never let go: the ownership stays the thread's until it ends, and then is abandoned.
            held.Dispose();
        });
        holder.Start();
        holding.Wait();
        Assert.True(created);
        var mutex = new Mutex(initiallyOwned: false, name);
        opened.Set();
        holder.Join();
        return mutex;
    }

    [Fact]
    public void A_mutex_held_past_the_wait_is_not_taken_and_the_wait_ends_at_its_bound()
    {
        var name = OwnName();
        using var holding = new ManualResetEventSlim();
        using var letGo = new ManualResetEventSlim();
        var holder = new Thread(() =>
        {
            using var held = new Mutex(initiallyOwned: true, name);
            holding.Set();
            letGo.Wait();
            held.ReleaseMutex();
        });
        holder.Start();
        holding.Wait();

        using var mutex = new Mutex(initiallyOwned: false, name);
        var clock = Stopwatch.StartNew();
        Assert.False(BackgroundStart.TakeWhenLetGo(mutex, TimeSpan.FromMilliseconds(300)));
        Assert.True(clock.Elapsed >= TimeSpan.FromMilliseconds(250));
        Assert.True(clock.Elapsed < TimeSpan.FromSeconds(5));
        letGo.Set();
        holder.Join();
    }

    [Fact]
    public void The_wait_is_bounded()
    {
        Assert.True(BackgroundStart.LetGoWait > TimeSpan.Zero);
        Assert.True(BackgroundStart.LetGoWait <= TimeSpan.FromSeconds(30));
    }

    [Fact]
    public void Only_a_command_line_with_the_apps_verb_is_the_apps_copy()
    {
        Assert.True(BackgroundStart.IsCopyOf(@"""C:\Program Files\AxKit\AxKit.exe"" clipboard --hidden", Dispatch.AxClipboard));
        Assert.True(BackgroundStart.IsCopyOf(@"C:\Tools\AxKit.exe CLIPBOARD", Dispatch.AxClipboard));
        Assert.True(BackgroundStart.IsCopyOf(@"AxKit.exe  ""open""", Dispatch.AxOpen));
        // Another app of the same program file, a path that holds the verb, the program alone, a verb that only comes later, nothing at all.
        Assert.False(BackgroundStart.IsCopyOf(@"""C:\Program Files\AxKit\AxKit.exe"" open --hidden", Dispatch.AxClipboard));
        Assert.False(BackgroundStart.IsCopyOf(@"""C:\Program Files\AxKit\AxKit.exe"" file C:\clipboard", Dispatch.AxClipboard));
        Assert.False(BackgroundStart.IsCopyOf(@"""C:\clipboard\AxKit.exe""", Dispatch.AxClipboard));
        Assert.False(BackgroundStart.IsCopyOf(@"""C:\Program Files\AxKit\AxKit.exe"" chatcloud clipboard", Dispatch.AxClipboard));
        // A verb an app had before is no copy of it (AX-1.1a).
        Assert.False(BackgroundStart.IsCopyOf(@"""C:\Program Files\AxKit\AxKit.exe"" clip --hidden", Dispatch.AxClipboard));
        Assert.False(BackgroundStart.IsCopyOf(null, Dispatch.AxClipboard));
        Assert.False(BackgroundStart.IsCopyOf("  ", Dispatch.AxClipboard));
    }

    [Fact]
    public void The_question_and_the_failure_name_the_app()
    {
        Assert.StartsWith("axClipboard is running", BackgroundStart.Question("axClipboard"));
        Assert.EndsWith("?", BackgroundStart.Question("axClipboard"));
        Assert.StartsWith("axHelp could not be ended", BackgroundStart.NotEnded("axHelp"));
    }

    /// <summary>A mutex of the test's own, never an app's: a test run takes no app's place.</summary>
    private static string OwnName() => $@"Local\AxKit.Tests.BackgroundStart.{Guid.NewGuid():N}";
}
