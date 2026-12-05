using AxKit.Core.Audio;

namespace AxKit.Tests;

/// <summary>
/// The working music's one decision (<see cref="MusicSwitch"/>; axChatCloud FR-7.9, axTerminal AT-5.5): it plays while
/// the option is on, the program runs and works, and each change is one start or one stop.
/// </summary>
public sealed class MusicSwitchTests
{
    [Fact]
    public void The_option_stops_the_music_during_a_turn_and_starts_it_again()
    {
        var music = new MusicSwitch();

        Assert.False(music.Follow(option: true, running: true, working: false));
        Assert.True(music.Follow(option: true, running: true, working: true));
        Assert.True(music.On);

        // Off during the turn: one stop; asked again in the same state, nothing.
        Assert.True(music.Follow(option: false, running: true, working: true));
        Assert.False(music.On);
        Assert.False(music.Follow(option: false, running: true, working: true));

        // On again while the turn still runs: one start.
        Assert.True(music.Follow(option: true, running: true, working: true));
        Assert.True(music.On);

        // The turn ends: one stop.
        Assert.True(music.Follow(option: true, running: true, working: false));
        Assert.False(music.On);
    }

    [Fact]
    public void The_music_stays_off_while_the_program_does_not_run()
    {
        var music = new MusicSwitch();

        Assert.False(music.Follow(option: true, running: false, working: true));
        Assert.False(music.On);
    }
}
