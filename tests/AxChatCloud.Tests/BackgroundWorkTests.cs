using AxChatCloud.Core;
using AxChatCloud.Core.Streaming;
using AxChatCloud.Core.Transcript;

namespace AxChatCloud.Tests;

/// <summary>
/// The rules of the signals for work in the background (SPEC.md FR-7.10): the one number from the words of what runs
/// and the agents named, the status bar's words, the sound of a change, the lines said when asked for, and the
/// answer on demand.
/// </summary>
public class BackgroundWorkTests
{
    private static readonly BackgroundAgent Callers = new("general-purpose", "Checking callers");
    private static readonly BackgroundAgent Spec = new("Explore", "Reading the spec");
    private static readonly BackgroundAgent Bare = new("Plan", string.Empty);

    [Theory]
    // Nothing anywhere.
    [InlineData(null, 0, 0, 0, 0)]
    // Shells are counted by the words alone.
    [InlineData("1 shell", 0, 1, 0, 0)]
    [InlineData("3 shells", 0, 3, 0, 0)]
    // Agents named, the words counting nothing.
    [InlineData("work to manage", 2, 0, 2, 0)]
    [InlineData(null, 2, 0, 2, 0)]
    // A shell and agents: added.
    [InlineData("1 shell", 2, 1, 2, 0)]
    // The words count the agents themselves: the same agents as those named, never added to them.
    [InlineData("1 shell, 2 agents", 2, 1, 2, 0)]
    [InlineData("1 shell, 2 agents", 0, 1, 2, 0)]
    [InlineData("1 shell, 2 agents", 3, 1, 3, 0)]
    [InlineData("2 local agents", 1, 0, 2, 0)]
    // A kind under another word is its own.
    [InlineData("1 shell, 1 monitor", 1, 1, 1, 1)]
    // Words without a number count nothing.
    [InlineData("work to manage", 0, 0, 0, 0)]
    public void The_one_number_adds_shells_to_agents_and_never_counts_an_agent_twice(string? counts, int shown, int shells, int agents, int other)
    {
        var count = BackgroundWork.Count(counts, shown);
        Assert.Equal(new BackgroundCount(shells, agents, other), count);
        Assert.Equal(shells + agents + other, count.Total);
    }

    [Fact]
    public void Nothing_running_is_the_same_object_so_a_frame_costs_nothing()
    {
        Assert.Same(BackgroundCount.None, BackgroundWork.Count(null, 0));
    }

    [Fact]
    public void The_status_bar_says_the_number_in_plain_words()
    {
        Assert.Null(BackgroundWork.Status(BackgroundCount.None));
        Assert.Equal("1 shell in the background", BackgroundWork.Status(new BackgroundCount(1, 0)));
        Assert.Equal("2 shells in the background", BackgroundWork.Status(new BackgroundCount(2, 0)));
        Assert.Equal("1 agent in the background", BackgroundWork.Status(new BackgroundCount(0, 1)));
        Assert.Equal("2 in the background: 1 shell, 1 agent", BackgroundWork.Status(new BackgroundCount(1, 1)));
        Assert.Equal("4 in the background: 1 shell, 2 agents, 1 other task", BackgroundWork.Status(new BackgroundCount(1, 2, 1)));
        Assert.Equal("2 other tasks in the background", BackgroundWork.Status(new BackgroundCount(0, 0, 2)));
        Assert.Equal("1 other task in the background", BackgroundWork.Status(new BackgroundCount(0, 0, 1)));
    }

    [Fact]
    public void A_rise_is_the_start_sound_a_fall_the_finish_sound_and_a_redraw_none()
    {
        var none = BackgroundAgentChanges.None;
        Assert.Equal(BackgroundSound.None, BackgroundWork.Sound(BackgroundCount.None, BackgroundCount.None, none));
        Assert.Equal(BackgroundSound.None, BackgroundWork.Sound(new BackgroundCount(1, 2), new BackgroundCount(1, 2), none));
        Assert.Equal(BackgroundSound.Start, BackgroundWork.Sound(BackgroundCount.None, new BackgroundCount(1, 0), none));
        Assert.Equal(BackgroundSound.Finish, BackgroundWork.Sound(new BackgroundCount(1, 0), BackgroundCount.None, none));
        // One sound even when the number changes by two.
        Assert.Equal(BackgroundSound.Start, BackgroundWork.Sound(new BackgroundCount(1, 0), new BackgroundCount(1, 2), new BackgroundAgentChanges([Callers, Spec], [])));
        Assert.Equal(BackgroundSound.Finish, BackgroundWork.Sound(new BackgroundCount(1, 2), new BackgroundCount(1, 0), new BackgroundAgentChanges([], [Callers, Spec])));
        // The number stays and one agent took another's place: something arrived.
        Assert.Equal(BackgroundSound.Start, BackgroundWork.Sound(new BackgroundCount(0, 1), new BackgroundCount(0, 1), new BackgroundAgentChanges([Spec], [Callers])));
        // A shell ended as an agent started: the number stays, an agent arrived.
        Assert.Equal(BackgroundSound.Start, BackgroundWork.Sound(new BackgroundCount(1, 0), new BackgroundCount(0, 1), new BackgroundAgentChanges([Spec], [])));
    }

    [Fact]
    public void The_lines_of_a_change_name_each_agent_and_count_the_rest()
    {
        Assert.Empty(BackgroundWork.ChangeLines(new BackgroundCount(1, 1), new BackgroundCount(1, 1), BackgroundAgentChanges.None));
        Assert.Equal(["general-purpose started: Checking callers"],
            BackgroundWork.ChangeLines(BackgroundCount.None, new BackgroundCount(0, 1), new BackgroundAgentChanges([Callers], [])));
        Assert.Equal(["Checking callers finished"],
            BackgroundWork.ChangeLines(new BackgroundCount(0, 1), BackgroundCount.None, new BackgroundAgentChanges([], [Callers])));
        // An agent without a description is named by its type.
        Assert.Equal(["Plan started"], BackgroundWork.ChangeLines(BackgroundCount.None, new BackgroundCount(0, 1), new BackgroundAgentChanges([Bare], [])));
        Assert.Equal(["Plan finished"], BackgroundWork.ChangeLines(new BackgroundCount(0, 1), BackgroundCount.None, new BackgroundAgentChanges([], [Bare])));
        Assert.Equal(["1 shell started"], BackgroundWork.ChangeLines(BackgroundCount.None, new BackgroundCount(1, 0), BackgroundAgentChanges.None));
        Assert.Equal(["2 shells finished"], BackgroundWork.ChangeLines(new BackgroundCount(3, 0), new BackgroundCount(1, 0), BackgroundAgentChanges.None));
        Assert.Equal(["Explore started: Reading the spec", "Checking callers finished", "1 shell started"],
            BackgroundWork.ChangeLines(new BackgroundCount(0, 1), new BackgroundCount(1, 1), new BackgroundAgentChanges([Spec], [Callers])));
        // The waiting row counted two agents and the panel named one: the other is counted.
        Assert.Equal(["general-purpose started: Checking callers", "1 agent started"],
            BackgroundWork.ChangeLines(BackgroundCount.None, new BackgroundCount(0, 2), new BackgroundAgentChanges([Callers], [])));
        Assert.Equal(["1 other task started"], BackgroundWork.ChangeLines(BackgroundCount.None, new BackgroundCount(0, 0, 1), BackgroundAgentChanges.None));
    }

    [Fact]
    public void The_words_of_a_change_say_background_once_at_their_head()
    {
        // The maintainer's direction of 2026-12-14: what is said of work in the background says background.
        Assert.Null(BackgroundWork.ChangeSaid([]));
        Assert.Equal(BackgroundWork.ChangeHead + "1 shell started",
            BackgroundWork.ChangeSaid(BackgroundWork.ChangeLines(BackgroundCount.None, new BackgroundCount(1, 0), BackgroundAgentChanges.None)));
        Assert.Equal(BackgroundWork.ChangeHead + "Explore started: Reading the spec. Checking callers finished. 1 shell started",
            BackgroundWork.ChangeSaid(BackgroundWork.ChangeLines(new BackgroundCount(0, 1), new BackgroundCount(1, 1), new BackgroundAgentChanges([Spec], [Callers]))));
    }

    [Fact]
    public void On_demand_the_number_then_each_shell_then_each_agent()
    {
        Assert.Equal("Nothing runs in the background", BackgroundWork.Said(BackgroundCount.None, [], []));
        Assert.Equal("1 shell in the background. shell: Run ping in background", BackgroundWork.Said(new BackgroundCount(1, 0), [], ["Run ping in background"]));
        // A shell Claude Code lists without a description is counted and not named.
        Assert.Equal("1 shell in the background", BackgroundWork.Said(new BackgroundCount(1, 0), [], [""]));
        Assert.Equal("3 in the background: 1 shell, 2 agents. shell: Run ping in background. general-purpose: Checking callers. Explore: Reading the spec",
            BackgroundWork.Said(new BackgroundCount(1, 2), [Callers, Spec], ["Run ping in background"]));
        Assert.Equal("1 agent in the background. Plan", BackgroundWork.Said(new BackgroundCount(0, 1), [Bare], []));
        Assert.Equal("2 agents in the background. general-purpose: Checking callers. 1 more agent, not named", BackgroundWork.Said(new BackgroundCount(0, 2), [Callers], []));
        Assert.Equal("2 agents in the background", BackgroundWork.Said(new BackgroundCount(0, 2), [], []));
    }

    [Fact]
    public void Descriptions_are_said_with_every_hidden_character_written_and_a_long_one_cut()
    {
        // Claude wrote them: a character neither seen nor heard is written as its code, a shell's and an agent's alike.
        Assert.Equal("1 shell in the background. shell: Run ‹U+200B›ping",
            BackgroundWork.Said(new BackgroundCount(1, 0), [], ["Run ​ping"]));
        Assert.Equal("1 agent in the background. general-purpose: Check‹U+202E›ing",
            BackgroundWork.Said(new BackgroundCount(0, 1), [new BackgroundAgent("general-purpose", "Check‮ing")], []));
        // A description longer than the limit is cut there, with an ellipsis.
        var longText = new string('a', BackgroundWork.DescriptionLimit + 50);
        Assert.Equal($"1 shell in the background. shell: {new string('a', BackgroundWork.DescriptionLimit)}…",
            BackgroundWork.Said(new BackgroundCount(1, 0), [], [longText]));
        Assert.Equal($"1 agent in the background. Explore: {new string('a', BackgroundWork.DescriptionLimit)}…",
            BackgroundWork.Said(new BackgroundCount(0, 1), [new BackgroundAgent("Explore", longText)], []));
    }

    [Fact]
    public void The_lines_of_a_change_say_descriptions_as_the_answer_on_demand_does()
    {
        // The words spoken as work starts and ends are the stream's text too: the same hidden characters written as
        // their codes and the same cut as "What runs in the background".
        var hidden = new BackgroundAgent("general​-purpose", "Check‮ing");
        Assert.Equal(["general‹U+200B›-purpose started: Check‹U+202E›ing"],
            BackgroundWork.ChangeLines(BackgroundCount.None, new BackgroundCount(0, 1), new BackgroundAgentChanges([hidden], [])));
        Assert.Equal(["Check‹U+202E›ing finished"],
            BackgroundWork.ChangeLines(new BackgroundCount(0, 1), BackgroundCount.None, new BackgroundAgentChanges([], [hidden])));
        Assert.Equal(["general‹U+200B›-purpose finished"],
            BackgroundWork.ChangeLines(new BackgroundCount(0, 1), BackgroundCount.None, new BackgroundAgentChanges([], [new BackgroundAgent("general​-purpose", string.Empty)])));
        var longText = new string('a', BackgroundWork.DescriptionLimit + 50);
        Assert.Equal([$"Explore started: {new string('a', BackgroundWork.DescriptionLimit)}…"],
            BackgroundWork.ChangeLines(BackgroundCount.None, new BackgroundCount(0, 1), new BackgroundAgentChanges([new BackgroundAgent("Explore", longText)], [])));
        Assert.Equal([$"{new string('a', BackgroundWork.DescriptionLimit)}… finished"],
            BackgroundWork.ChangeLines(new BackgroundCount(0, 1), BackgroundCount.None, new BackgroundAgentChanges([], [new BackgroundAgent("Explore", longText)])));
    }

    [Fact]
    public void The_model_keeps_each_shells_description_from_the_streams_list()
    {
        // Claude Code's list of the work in the background names a shell's description (the recordings background and
        // background-mid-turn); the model keeps it beside the count, and an empty list leaves none.
        var model = new StreamModel();
        model.Take(ClaudeCodeStream.Read("""{"type":"system","subtype":"background_tasks_changed","tasks":[{"task_type":"local_bash","description":"Run ping in background","id":"task-1","tool_use_id":null},{"task_type":"local_agent","subagent_type":"Explore","description":"Reading the spec","id":"task-2","tool_use_id":null}]}"""));
        Assert.Equal("1 shell, 1 agent", model.Background);
        Assert.Equal(["Run ping in background"], model.BackgroundShells);
        Assert.Equal("2 in the background: 1 shell, 1 agent. shell: Run ping in background. Explore: Reading the spec",
            BackgroundWork.Said(BackgroundWork.Count(model.Background, model.BackgroundAgents.Count), model.BackgroundAgents, model.BackgroundShells));

        model.Take(ClaudeCodeStream.Read("""{"type":"system","subtype":"background_tasks_changed","tasks":[]}"""));
        Assert.Empty(model.BackgroundShells);
    }

    /// <summary>Random numbers from a list, in turn, as the schedule asks for them; the bound each was asked under is kept.</summary>
    private sealed class Dice(params int[] rolls)
    {
        private int _next;

        public List<int> Bounds { get; } = [];

        public int Roll(int bound)
        {
            Bounds.Add(bound);
            return rolls[_next++ % rolls.Length];
        }
    }

    [Fact]
    public void A_chord_then_its_length_and_the_pause_then_the_next()
    {
        var chords = new BackgroundChords(4, new Dice(2, 0, 0).Roll);

        // The first chord at once, for the things running then.
        Assert.Equal(new BackgroundChord(2, 1), chords.Next(1000, 1, 2, false));

        // Nothing while it sounds (4.6 s) and while the pause lasts (2 s).
        Assert.Null(chords.Next(1001, 1, 2, false));
        Assert.Null(chords.Next(1000 + 4600, 1, 2, false));
        Assert.Null(chords.Next(1000 + 4600 + 1999, 1, 2, false));

        // Then the next, another chord: 0 among the others than 2 is 3.
        Assert.Equal(new BackgroundChord(3, 1), chords.Next(1000 + 4600 + 2000, 1, 2, false));

        // With a pause of 20 s the third waits 20 s after the second's end; 0 among the others than 3 is 0.
        Assert.Null(chords.Next(7600 + 4600 + 19_999, 1, 20, false));
        Assert.Equal(new BackgroundChord(0, 1), chords.Next(7600 + 4600 + 20_000, 1, 20, false));
        Assert.Equal(4600, BackgroundChords.ChordMilliseconds);
        Assert.Equal(AxKit.Core.Audio.AmbientSounds.ChordSeconds * 1000, BackgroundChords.ChordMilliseconds);
    }

    [Fact]
    public void The_same_chord_never_comes_twice_running_and_every_other_can_come()
    {
        var dice = new Dice(0, 0, 1, 2, 2, 1, 0, 2, 1, 0);
        var chords = new BackgroundChords(4, dice.Roll);
        var played = new List<int>();
        for (var n = 0; n < 10; n++)
        {
            played.Add(chords.Next(n * 10_000L, 1, 2, false)!.Chord);
        }

        // The first is chosen among all four, each later one among the three others.
        Assert.Equal(4, dice.Bounds[0]);
        Assert.All(dice.Bounds.Skip(1), bound => Assert.Equal(3, bound));
        for (var n = 1; n < played.Count; n++)
        {
            Assert.NotEqual(played[n - 1], played[n]);
        }

        Assert.Equal([0, 1, 3, 2, 1, 3, 0, 3, 1, 2], played);

        // With the real random numbers, a long run never repeats a chord and plays all four.
        var real = new BackgroundChords(4, new Random(7).Next);
        var seen = new List<int>();
        for (var n = 0; n < 400; n++)
        {
            seen.Add(real.Next(n * 10_000L, 1, 2, false)!.Chord);
        }

        Assert.All(seen.Zip(seen.Skip(1)), pair => Assert.NotEqual(pair.First, pair.Second));
        Assert.Equal([0, 1, 2, 3], seen.Distinct().Order());
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(3, 3)]
    [InlineData(5, 5)]
    [InlineData(9, 5)]
    public void A_chord_has_a_tone_more_for_each_thing_running_five_at_most(int total, int things)
    {
        Assert.Equal(things, BackgroundChords.Things(total));
        Assert.Equal(things, new BackgroundChords(4, _ => 0).Next(0, total, 2, false)!.Things);
    }

    [Fact]
    public void A_thing_that_starts_during_a_chord_is_heard_in_the_next_and_none_starts_at_zero()
    {
        var chords = new BackgroundChords(4, _ => 0);
        Assert.Equal(1, chords.Next(0, 1, 2, false)!.Things);

        // Two more start while the chord sounds and in the pause: no chord is cut or added; the next has three.
        Assert.Null(chords.Next(2000, 3, 2, false));
        Assert.Null(chords.Next(5000, 3, 2, false));
        Assert.Equal(3, chords.Next(6600, 3, 2, false)!.Things);

        // Nothing runs any more: no chord starts, however long it is.
        Assert.Null(chords.Next(60_000, 0, 2, false));
        Assert.Null(chords.Next(600_000, 0, 2, false));

        // Work starts again long after: a chord at once.
        Assert.Equal(2, chords.Next(700_000, 2, 2, false)!.Things);
    }

    [Fact]
    public void A_chord_waits_while_a_reply_is_read_and_comes_as_soon_as_it_is_not()
    {
        var chords = new BackgroundChords(4, _ => 1);
        Assert.Null(chords.Next(0, 1, 2, true));
        Assert.Null(chords.Next(3000, 1, 2, true));
        Assert.Equal(new BackgroundChord(1, 1), chords.Next(3250, 1, 2, false));
        Assert.Equal(1, chords.Last);
    }

    [Fact]
    public void The_settings_start_with_both_sounds_on_the_words_off_and_a_pause_of_two_seconds()
    {
        var settings = new AppSettings();
        Assert.True(settings.SoundOnBackgroundWork);
        Assert.True(settings.BackgroundPulse);
        Assert.False(settings.SayBackgroundWork);
        Assert.Equal(2, settings.BackgroundChordPauseSeconds);
        Assert.Equal([2, 5, 10, 20], BackgroundChords.PauseSeconds);
        Assert.Equal(5, BackgroundChords.SanitizePauseSeconds(5));
        Assert.Equal(20, BackgroundChords.SanitizePauseSeconds(20));
        Assert.Equal(2, BackgroundChords.SanitizePauseSeconds(0));
        Assert.Equal(2, BackgroundChords.SanitizePauseSeconds(30));
    }

    /// <summary>A file that holds a pause keeps it; one with an invalid pause gets 2.</summary>
    [Theory]
    [InlineData("{ \"backgroundChordPauseSeconds\": 10 }", 10)]
    [InlineData("{ \"backgroundChordPauseSeconds\": 7 }", 2)]
    public void A_settings_file_that_holds_a_pause_keeps_a_valid_one(string json, int pause)
    {
        var path = Path.Combine(Path.GetTempPath(), "axchatcloud-tests", Guid.NewGuid().ToString("N"), "settings.json");
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, json);
            var settings = AppSettings.Load(path, out var error);
            Assert.Null(error);
            Assert.Equal(pause, settings.BackgroundChordPauseSeconds);
        }
        finally
        {
            Directory.Delete(Path.GetDirectoryName(path)!, true);
        }
    }

    /// <summary>
    /// A file of the first recurring sound, the breath, holds how often it came (<c>backgroundPulseSeconds</c>): read
    /// without an error, not carried over, so the pause is 2; the switch, <c>backgroundPulse</c>, keeps its name and its value.
    /// </summary>
    [Fact]
    public void A_settings_file_of_the_breath_is_read_without_error_and_gets_a_pause_of_two_seconds()
    {
        var path = Path.Combine(Path.GetTempPath(), "axchatcloud-tests", Guid.NewGuid().ToString("N"), "settings.json");
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, "{ \"backgroundPulse\": false, \"backgroundPulseSeconds\": 20 }");
            var settings = AppSettings.Load(path, out var error);
            Assert.Null(error);
            Assert.False(settings.BackgroundPulse);
            Assert.Equal(2, settings.BackgroundChordPauseSeconds);

            // At the next change, of anything, the old key is gone and the new one is written.
            Assert.True(settings.Change(path, _ => { }));
            var text = File.ReadAllText(path);
            Assert.DoesNotContain("backgroundPulseSeconds", text, StringComparison.Ordinal);
            Assert.Contains("\"backgroundChordPauseSeconds\": 2", text, StringComparison.Ordinal);
        }
        finally
        {
            Directory.Delete(Path.GetDirectoryName(path)!, true);
        }
    }

    /// <summary>A settings file written before these settings existed: both sounds are on, the words off.</summary>
    [Fact]
    public void A_settings_file_from_before_the_background_sounds_has_both_on()
    {
        var path = Path.Combine(Path.GetTempPath(), "axchatcloud-tests", Guid.NewGuid().ToString("N"), "settings.json");
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, "{ \"ptyColumns\": 200, \"soundOnBell\": false, \"workingMusic\": true }");
            var settings = AppSettings.Load(path, out var error);
            Assert.Null(error);
            Assert.Equal(200, settings.PtyColumns);
            Assert.True(settings.SoundOnBackgroundWork);
            Assert.True(settings.BackgroundPulse);
            Assert.False(settings.SayBackgroundWork);
            Assert.Equal(2, settings.BackgroundChordPauseSeconds);
        }
        finally
        {
            Directory.Delete(Path.GetDirectoryName(path)!, true);
        }
    }
}
