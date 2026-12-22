using AxChatCloud.Core.Streaming;
using AxKit.Core.Audio;

namespace AxChatCloud.Tests;

/// <summary>
/// The working sound while a start of Claude Code or one of its questions waits on the consent file (SPEC.md FR-7.9;
/// the maintainer's answer of 2026-12-22): the waits the window counts, and the music's one decision over them, which
/// plays from the moment a wait begins until the last one ends, whether Claude Code runs or not, with no timer. No
/// window script can hold the file's lock for the length of a wait, so the decision is held here, pure; the windows'
/// two lines it stands for are read from the source by ConsentOffThreadTests (tests/AxKit.Tests).
/// </summary>
public sealed class ConsentWaitTests
{
    [Fact]
    public void The_window_waits_from_the_first_wait_begun_to_the_last_ended()
    {
        var waits = new ConsentWait();
        Assert.False(waits.Waiting);

        // A yes being written, and the start's read asked behind it before the yes's answer has been handled.
        var yes = waits.Begin();
        var read = waits.Begin();
        Assert.NotEqual(yes, read);
        Assert.True(waits.Waiting);

        Assert.True(waits.End(yes));
        Assert.True(waits.Waiting);
        Assert.True(waits.End(read));
        Assert.False(waits.Waiting);

        // An end that came already changes nothing.
        Assert.False(waits.End(read));
        Assert.False(waits.Waiting);
    }

    [Fact]
    public void Letting_go_of_Claude_Code_ends_every_wait_and_a_later_answer_changes_nothing()
    {
        var waits = new ConsentWait();
        var question = waits.Begin();
        waits.Begin();
        waits.Forget();
        Assert.False(waits.Waiting);

        // The read's answer comes after the stop: nothing more ends, and a wait begun later is a wait of its own.
        Assert.False(waits.End(question));
        var next = waits.Begin();
        Assert.NotEqual(question, next);
        Assert.True(waits.Waiting);
        Assert.False(waits.End(question));
        Assert.True(waits.Waiting);
    }

    [Fact]
    public void The_music_plays_while_a_wait_is_out_and_the_option_is_on_whether_Claude_Code_runs_or_not()
    {
        // The console window's answer for its source: the program at work, or a wait of the window's own (the source's
        // lines are held by ConsentOffThreadTests, so that this copy cannot drift from them).
        static bool Working(bool programWorks, ConsentWait waits) => programWorks || waits.Waiting;

        var waits = new ConsentWait();
        var music = new MusicSwitch();
        var wait = waits.Begin();
        Assert.True(music.Follow(option: true, Working(programWorks: false, waits)));
        Assert.True(music.On);

        // Claude Code starts working before the wait ends: the music goes on, unbroken.
        Assert.False(music.Follow(option: true, Working(programWorks: true, waits)));
        waits.End(wait);
        Assert.False(music.Follow(option: true, Working(programWorks: true, waits)));
        Assert.True(music.On);

        // With the program idle and nothing waiting, it stops.
        Assert.True(music.Follow(option: true, Working(programWorks: false, waits)));
        Assert.False(music.On);

        // Background music off (Ctrl+M): a wait plays nothing.
        waits.Begin();
        Assert.False(music.Follow(option: false, Working(programWorks: false, waits)));
        Assert.False(music.On);
    }
}
