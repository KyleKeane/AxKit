using AxKit.Core;
using AxKit.Core.Events;
using AxKit.Core.Transcript;

namespace AxKit.Tests;

/// <summary>
/// A list left beside the reader and not visited is said again each time the window becomes the active one while it
/// still shows (<see cref="UnvisitedQuestion"/>; the second reader's finding of 2026-12-22: words said from a window
/// behind are not heard).
/// </summary>
public sealed class UnvisitedQuestionTests
{
    private static readonly BesideReaderWords Permission = new(EventKind.ProgramAsks, AskType.Permission, Background: false);

    [Fact]
    public void Nothing_is_said_at_activation_when_no_list_was_left_beside_the_reader()
    {
        var unvisited = new UnvisitedQuestion();
        Assert.Null(unvisited.AtActivation(arrivedListShows: true));
    }

    [Fact]
    public void An_unvisited_list_is_said_again_at_every_activation_while_it_shows()
    {
        var unvisited = new UnvisitedQuestion();
        unvisited.LeftBeside(Permission);
        Assert.Equal(Permission, unvisited.AtActivation(arrivedListShows: true));
        Assert.Equal(Permission, unvisited.AtActivation(arrivedListShows: true));
    }

    [Fact]
    public void A_visited_list_is_not_said_again()
    {
        var unvisited = new UnvisitedQuestion();
        unvisited.LeftBeside(Permission);
        unvisited.Visited();
        Assert.Null(unvisited.AtActivation(arrivedListShows: true));
    }

    [Fact]
    public void A_list_gone_unvisited_is_forgotten_and_not_said_for_a_later_list()
    {
        var unvisited = new UnvisitedQuestion();
        unvisited.LeftBeside(Permission);
        Assert.Null(unvisited.AtActivation(arrivedListShows: false));
        // A list that later arrives and takes the focus says its own words; the old one's are not said for it.
        Assert.Null(unvisited.AtActivation(arrivedListShows: true));
    }
}
