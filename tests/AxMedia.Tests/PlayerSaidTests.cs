using AxMedia.Core;

namespace AxMedia.Tests;

/// <summary>What the window says of the player (docs/axMedia/SPEC.md AM-4, AM-6), each sentence from its one place.</summary>
public sealed class PlayerSaidTests
{
    private static readonly TimeSpan Position = TimeSpan.FromSeconds(12);
    private static readonly TimeSpan Length = TimeSpan.FromSeconds(220);

    [Fact]
    public void The_state_is_one_word_and_a_file_being_opened_is_opening()
    {
        Assert.Equal("Playing", PlayerSaid.State(PlayerState.Playing));
        Assert.Equal("Paused", PlayerSaid.State(PlayerState.Paused));
        Assert.Equal("Opening", PlayerSaid.State(PlayerState.Opening));
    }

    [Fact]
    public void F7_says_the_state_the_file_the_position_of_the_length_and_the_speed()
    {
        Assert.Equal("Playing 03.mp3, 0:12 of 3:40, speed 1.25", PlayerSaid.WhatIsPlaying(PlayerState.Playing, "03.mp3", Position, Length, 1.25));
        Assert.Equal("Paused 03.mp3, 0:12 of 3:40, speed 1", PlayerSaid.WhatIsPlaying(PlayerState.Paused, "03.mp3", Position, Length, 1));
    }

    [Fact]
    public void The_status_bar_shows_the_state_the_file_and_the_position_over_the_length()
    {
        Assert.Equal("Playing 03.mp3 0:12 / 3:40", PlayerSaid.StatusState(PlayerState.Playing, "03.mp3", Position, Length));
        Assert.Equal("Opening 03.mp3 0:00 / 0:00", PlayerSaid.StatusState(PlayerState.Opening, "03.mp3", TimeSpan.Zero, TimeSpan.Zero));
    }

    [Fact]
    public void F8_on_the_file_playing_adds_its_state_and_position_to_the_queue_s_information()
    {
        var queue = new PlayQueue();
        queue.Set([@"C:\m\01.mp3", @"C:\m\02.mp3", @"C:\m\03.mp3"], 2);
        Assert.Equal("03.mp3, 3 of 3, paused, 0:12 of 3:40", queue.Information(2) + PlayerSaid.InformationOfPlaying(PlayerState.Paused, Position, Length));
        Assert.Equal(", playing, 0:12 of 3:40", PlayerSaid.InformationOfPlaying(PlayerState.Playing, Position, Length));
    }

    [Fact]
    public void A_play_an_add_and_a_file_that_cannot_play_say_so()
    {
        Assert.Equal("Playing 03.mp3", PlayerSaid.Playing("03.mp3"));
        Assert.Equal("Cannot play 03.mp3: the file is damaged", PlayerSaid.CannotPlay("03.mp3", "the file is damaged"));
        Assert.Equal("Added 3", PlayerSaid.Added(3));
    }
}
