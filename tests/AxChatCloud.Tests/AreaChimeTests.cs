using AxChatCloud.Core.Transcript;

namespace AxChatCloud.Tests;

/// <summary>The chime of what the control area shows (FR-7.3): the notice chime gives way to the louder alert in the background; an offer's chime (an AI assistant's request to run a command) never does.</summary>
public class AreaChimeTests
{
    [Theory]
    // A question of Claude's: the notice chime, unless the alert takes its place in the background.
    [InlineData(true, true, false, true, false, true)]
    [InlineData(true, true, false, false, false, true)]
    [InlineData(true, true, true, true, false, true)]
    [InlineData(true, true, true, false, false, false)]
    // An offer: its own chime wherever the window is, the alert on or off.
    [InlineData(true, true, false, true, true, true)]
    [InlineData(true, true, false, false, true, true)]
    [InlineData(true, true, true, true, true, true)]
    [InlineData(true, true, true, false, true, true)]
    // Never for what the user caused, and never with the chimes off.
    [InlineData(false, true, false, true, false, false)]
    [InlineData(false, true, true, false, true, false)]
    [InlineData(true, false, false, true, false, false)]
    [InlineData(true, false, true, false, true, false)]
    public void The_chime_plays_as_the_rule_says(bool unprompted, bool chimesOn, bool backgroundAlert, bool windowHasFocus, bool offer, bool plays) =>
        Assert.Equal(plays, AreaChime.Plays(unprompted, besideReader: false, chimesOn, backgroundAlert, windowHasFocus, offer));

    /// <summary>
    /// What stays beside the reader plays its chime even when the user acted a moment ago, since its sound is all that
    /// is heard of it (SPEC.md D33, Arrival; the maintainer's decision of 2026-12-23); never with the chimes off.
    /// </summary>
    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public void A_question_beside_the_reader_plays_its_chime_though_the_user_acted_a_moment_ago(bool chimesOn, bool plays) =>
        Assert.Equal(plays, AreaChime.Plays(unprompted: false, besideReader: true, chimesOn, backgroundAlert: false, windowHasFocus: true, offer: false));
}
