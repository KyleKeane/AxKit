using AxChatCloud.Core.Transcript;

namespace AxChatCloud.Tests;

/// <summary>
/// What changed between two readings of the agents in the background (<see cref="AgentPanel.Changes"/>), so that a
/// window can say so on a change and never on a redraw. The tests that read the agents off Claude Code's screen went
/// with the screen on 2026-12-04.
/// </summary>
public class BackgroundAgentsTests
{
    private static readonly BackgroundAgent Flipping = new("general-purpose", "Flipping a default in a settings file");
    private static readonly BackgroundAgent Inspect = new("general-purpose", "Inspect the transcript for garbling");

    [Fact]
    public void Changes_are_the_agents_newly_shown_and_those_no_longer_shown()
    {
        BackgroundAgent[] none = [];
        Assert.Same(BackgroundAgentChanges.None, AgentPanel.Changes(none, none));
        Assert.Same(BackgroundAgentChanges.None, AgentPanel.Changes([Flipping, Inspect], [Inspect, Flipping]));

        var started = AgentPanel.Changes(none, [Flipping, Inspect]);
        Assert.True(started.Any);
        Assert.Equal([Flipping, Inspect], started.Started);
        Assert.Empty(started.Finished);

        var finished = AgentPanel.Changes([Flipping, Inspect], none);
        Assert.Empty(finished.Started);
        Assert.Equal([Flipping, Inspect], finished.Finished);

        var both = AgentPanel.Changes([Flipping], [Inspect]);
        Assert.Equal([Inspect], both.Started);
        Assert.Equal([Flipping], both.Finished);

        // Two agents with the same words are two: one of them leaving is one finished.
        Assert.Equal([Flipping], AgentPanel.Changes([Flipping, Flipping], [Flipping]).Finished);
        Assert.Equal([Flipping], AgentPanel.Changes([Flipping], [Flipping, Flipping]).Started);
    }
}
