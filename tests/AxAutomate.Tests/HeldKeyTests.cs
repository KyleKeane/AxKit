using AxAutomate.Core;

namespace AxAutomate.Tests;

/// <summary>
/// The step <c>held</c>, a key held down (docs/axKit/automation.md section 2, "held"), read, worded and refused as the
/// other steps are, with the moments of its plan; and the sentence a failure gains with NVDA when the window took fewer
/// of a key step's keys than were sent (section 3, "A key that did not arrive"). What runs on a window (the real keys,
/// the channel) cannot run here: the paths out of the step that let the key go are read from the source.
/// </summary>
[Trait("Holds", "workflows")]
public sealed class HeldKeyTests
{
    [Fact]
    public void A_held_step_is_read_with_its_pace_its_repeats_its_key_and_the_keys_pressed_while_it_is_down()
    {
        var step = ScriptReader.Step("held 100 2 f1 escape", 7);
        Assert.Equal("held", step.Do);
        Assert.Equal("100", step.Value("ms"));
        Assert.Equal("2", step.Value("repeats"));
        Assert.Equal("f1", step.Value("key"));
        Assert.Equal("escape", step.Value("keys"));
        Assert.Equal("held 100 2 f1 escape", ScriptLines.Line(step));
        Assert.Equal("Hold down F1 while it repeats 2 times, one every 100 milliseconds, press Escape while it is down, then let it go", StepText.Sentence(step));
        Assert.Equal("Hold down Down while it repeats 4 times, one every 50 milliseconds, then let it go", StepText.Sentence(ScriptReader.Step("held 50 4 down", 1)));
        Assert.Equal("Hold down Down while it repeats once, 50 milliseconds after the press, then let it go", StepText.Sentence(ScriptReader.Step("held 50 1 down", 1)));
        Assert.Equal("Hold down F1, press Escape while it is down, then let it go", StepText.Sentence(ScriptReader.Step("held 100 0 f1 escape", 1)));

        // A person does it at the keyboard: an input step, which a goal may hold.
        Assert.True(ScriptReader.IsInput("held 50 4 down"));
        Assert.True(ScriptReader.IsInput("iffound held 50 4 down"));
        Assert.Contains("held", ScriptLines.Known);
        Assert.Equal(NvdaPath.RealKeyHeld, ScriptLines.WithNvda["held"].Send);
        Assert.Null(ScriptLines.BadNumber("held 50 4 down"));
        Assert.Null(ScriptLines.BadNumber("held 100 0 f1 escape ctrl+enter"));
        // The longest a step may hold its key, exactly: 100 key-downs 50 ms apart, let go at 5000 ms; and the longest pace.
        Assert.Null(ScriptLines.BadNumber("held 50 99 enter"));
        Assert.Equal(HeldPlan.MaxLengthMs, HeldPlan.Parse("50 99 enter")!.UpAt);
        Assert.Null(ScriptLines.BadNumber($"held {HeldPlan.MaxPace} 3 enter"));
    }

    [Fact]
    public void The_plan_says_when_each_key_down_each_press_and_the_let_go_come()
    {
        var plan = HeldPlan.Parse("50 3 F1 escape enter")!;
        Assert.Equal(50, plan.Pace);
        Assert.Equal(4, plan.Downs);
        Assert.Equal("f1", plan.Key);
        Assert.Equal(["escape", "enter"], plan.While);
        Assert.Equal([0L, 50, 100, 150], Enumerable.Range(0, plan.Downs).Select(plan.DownAt));
        Assert.Equal([200L, 250], Enumerable.Range(0, plan.While.Count).Select(plan.PressAt));
        Assert.Equal(300, plan.UpAt);

        var plain = HeldPlan.Parse("30 0 down")!;
        Assert.Equal(1, plain.Downs);
        Assert.Empty(plain.While);
        Assert.Equal(30, plain.UpAt);
    }

    [Fact]
    public void A_key_held_as_NVDA_passes_it_on_has_a_key_up_after_each_key_down_before_the_next_and_before_a_press()
    {
        // As measured of NVDA in a text (src/AxKit.Forms/notes/gotchas.md, 2026-12-22): every key-down unmarked, each
        // followed by its key-up a few milliseconds later, before the next key-down, and a key pressed while the key is
        // held comes after such a key-up.
        var step = ScriptReader.Step("held resent 100 2 enter escape", 3);
        Assert.Equal(HeldPlan.ResentWord, step.Value(HeldPlan.ResentWord));
        Assert.Equal("100", step.Value("ms"));
        Assert.Equal("2", step.Value("repeats"));
        Assert.Equal("enter", step.Value("key"));
        Assert.Equal("escape", step.Value("keys"));
        Assert.Equal("held resent 100 2 enter escape", ScriptLines.Line(step));
        Assert.Equal("Hold down Enter as NVDA passes it on in a text while it repeats 2 times, one every 100 milliseconds, press Escape while it is down, then let it go", StepText.Sentence(step));
        Assert.Null(ScriptLines.BadNumber("held resent 100 2 enter escape"));
        Assert.True(ScriptReader.IsInput("held resent 100 2 enter escape"));

        var plan = HeldPlan.Parse("resent 100 2 enter escape")!;
        Assert.True(plan.Resent);
        Assert.Equal([0L, 100, 200], Enumerable.Range(0, plan.Downs).Select(plan.DownAt));
        Assert.Equal([8L, 108, 208], Enumerable.Range(0, plan.Downs).Select(index => plan.ResentUpAt(index)!.Value));
        Assert.Equal(300, plan.PressAt(0));
        Assert.Equal(400, plan.UpAt);
        for (var index = 0; index < plan.Downs; index++)
        {
            var up = plan.ResentUpAt(index)!.Value;
            Assert.True(up > plan.DownAt(index), "each key-up comes after its key-down");
            Assert.True(index + 1 < plan.Downs ? up < plan.DownAt(index + 1) : up < plan.PressAt(0), "and before the next key-down, or the press");
        }

        // Held as a keyboard holds it: no key-up until the let-go.
        var keyboard = HeldPlan.Parse("100 2 enter escape")!;
        Assert.False(keyboard.Resent);
        Assert.All(Enumerable.Range(0, keyboard.Downs), index => Assert.Null(keyboard.ResentUpAt(index)));

        // The step's key-ups are the channel's, posted after each key-down on the run's own desktop alone.
        var source = Member(RunSource(), "private (bool, string?) KeyHeld(string rest)");
        Assert.Contains("if (!Nvda && plan.ResentUpAt(i) is { } upAt)", source, StringComparison.Ordinal);
        Assert.True(source.IndexOf("window.Send(\"up \" + plan.Key)", StringComparison.Ordinal) > source.IndexOf("window.Send(\"down \" + plan.Key)", StringComparison.Ordinal), "the key-up is sent after its key-down");
    }

    [Theory]
    [InlineData("held resent 8 2 enter")]
    [InlineData("held resent 100")]
    [InlineData("held resent")]
    [InlineData("held")]
    [InlineData("held 50")]
    [InlineData("held 50 4")]
    [InlineData("held fast 4 down")]
    [InlineData("held 0 4 down")]
    [InlineData("held 1001 4 down")]
    [InlineData("held 50 -1 down")]
    [InlineData("held 50 101 down")]
    [InlineData("held 50 many down")]
    [InlineData("held 50 4 shift+down")]
    [InlineData("held 50 4 nokey")]
    [InlineData("held 50 0 down nosuch")]
    [InlineData("held 50 0 down ctrl+nosuch")]
    [InlineData("held 50 0 down super+a")]
    [InlineData("held 50 100 enter")]
    [InlineData("held 1000 5 down")]
    [InlineData("held 1000 3 down escape escape")]
    public void A_held_step_without_its_numbers_its_one_plain_key_presses_the_scripts_know_or_five_seconds_at_most_is_refused_before_a_run(string line)
    {
        // The refusal names the line, before anything of the run starts.
        Assert.Contains($"\"{line}\"", ScriptLines.BadNumber(line), StringComparison.Ordinal);
        var workflow = ScriptReader.Parse(["start down", line], "w", @"C:\w.txt");
        Assert.NotNull(ScriptLines.CannotRun(workflow, nvda: false));
    }

    [Theory]
    [InlineData(1, 0, 132, "The window took none of the 1 key sent by line 132.")]
    [InlineData(3, 2, 40, "The window took 2 of the 3 keys sent by line 40.")]
    [InlineData(5, 0, 9, "The window took none of the 5 keys sent by line 9.")]
    public void A_key_that_did_not_arrive_is_one_sentence_with_the_count_and_the_line(int sent, int taken, int line, string sentence)
    {
        Assert.Equal(sentence, KeysTaken.Sentence(sent, taken, line));
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(3, 5)]
    [InlineData(0, 0)]
    [InlineData(2, -1)]
    public void Every_key_arrived_or_nothing_to_judge_adds_nothing(int sent, int taken)
    {
        // More taken than sent is a key of another source (the window's own Escape out of a menu); a count that went back
        // is a window begun again: neither says a key was lost.
        Assert.Null(KeysTaken.Sentence(sent, taken, 12));
    }

    [Theory]
    [InlineData("{\"taken\":17}", 17)]
    [InlineData("{\"taken\":0}", 0)]
    [InlineData("{\"error\":\"unknown command keydowns\"}", null)]
    [InlineData("{\"error\":\"the window closed\"}", null)]
    [InlineData("not json", null)]
    [InlineData("[1]", null)]
    public void The_count_is_read_from_the_channel_s_answer_alone(string answer, int? count)
    {
        Assert.Equal(count, KeysTaken.Count(answer));
    }

    [Fact]
    public void Every_path_out_of_the_held_step_lets_the_key_go()
    {
        var run = RunSource();
        var step = Member(run, "private (bool, string?) KeyHeld(string rest)");
        // The key-downs and the presses stand in one try whose finally lets the key go.
        var tried = step.IndexOf("        try\n", StringComparison.Ordinal);
        var released = step.IndexOf("        finally\n        {\n            LetGo();", StringComparison.Ordinal);
        Assert.True(tried >= 0 && released > tried, "KeyHeld lets the key go in the finally of the try that presses it");
        Assert.True(step.IndexOf("_down = (window, plan.Key);", StringComparison.Ordinal) < tried, "the key is noted as down before the first key-down");
        Assert.True(step.IndexOf("PressRealKeyDown(plan.Key)", StringComparison.Ordinal) > tried, "every real key-down is inside the try");
        Assert.DoesNotContain("Native.KeyDown(", step, StringComparison.Ordinal);
        Assert.True(step.IndexOf("\"down \"", StringComparison.Ordinal) > tried, "every posted key-down is inside the try");
        // And the run's end lets it go again, before any window is closed.
        var finish = Member(run, "public List<string> Finish()");
        Assert.True(finish.IndexOf("LetGo();", StringComparison.Ordinal) is var again and >= 0 && again < finish.IndexOf("window.Dispose();", StringComparison.Ordinal), "Finish lets a held key go before it closes the windows");
        // A real key-up goes whichever window is in front: the let-go never asks for the foreground.
        var letGo = Member(run, "private void LetGo()");
        Assert.Contains("Native.KeyUp(down.Key);", letGo, StringComparison.Ordinal);
        Assert.DoesNotContain("InFront", letGo, StringComparison.Ordinal);
        // While the key is down the foreground is looked at and never taken: taking it is an Alt key press.
        Assert.DoesNotContain("!InFront()", step[(tried + 1)..], StringComparison.Ordinal);
        Assert.Contains("!RunInFront()", step[(tried + 1)..], StringComparison.Ordinal);
        // A runner stopped during the step lets a real key go from its handlers of Ctrl+C and of the process's end. The note
        // and its key-down, and the clearing and its key-up, each stand whole under one lock, and once the runner is
        // stopping no real key goes down: a stop between a note and its key-down cannot leave a key down.
        var press = Member(run, "private static string? PressRealKeyDown(string key)");
        Assert.True(press.IndexOf("lock (s_realKeyGate)", StringComparison.Ordinal) is var locked and >= 0
            && locked < press.IndexOf("if (s_stopping)", StringComparison.Ordinal)
            && press.IndexOf("if (s_stopping)", StringComparison.Ordinal) < press.IndexOf("s_realKeyDown = key;", StringComparison.Ordinal)
            && press.IndexOf("s_realKeyDown = key;", StringComparison.Ordinal) < press.IndexOf("Native.KeyDown(key)", StringComparison.Ordinal), "the key-down is noted first, under the lock, and never once the runner is stopping");
        var stop = Member(run, "public static void LetGoHeldKey()");
        Assert.True(stop.IndexOf("lock (s_realKeyGate)", StringComparison.Ordinal) is var stopLocked and >= 0
            && stopLocked < stop.IndexOf("s_stopping = true;", StringComparison.Ordinal)
            && stop.IndexOf("s_stopping = true;", StringComparison.Ordinal) < stop.IndexOf("Native.KeyUp(key);", StringComparison.Ordinal), "the stop sets the flag and lets the key go under the lock");
        Assert.True(letGo.IndexOf("lock (s_realKeyGate)", StringComparison.Ordinal) is var letGoLocked and >= 0 && letGoLocked < letGo.IndexOf("Native.KeyUp(down.Key);", StringComparison.Ordinal), "the step's own let-go clears the note under the lock");
        Assert.Equal(3, run.Split("Native.KeyUp(", StringSplitOptions.None).Length - 1 + run.Split("Native.KeyDown(", StringSplitOptions.None).Length - 1);
        var program = File.ReadAllText(Path.Combine(Root(), "tools", "AxAutomate", "Program.cs")).ReplaceLineEndings("\n");
        Assert.Contains("Console.CancelKeyPress += (_, _) => Run.LetGoHeldKey();", program, StringComparison.Ordinal);
        Assert.Contains("AppDomain.CurrentDomain.ProcessExit += (_, _) => Run.LetGoHeldKey();", program, StringComparison.Ordinal);
    }

    [Fact]
    public void The_NVDA_tier_holds_Windows_answer_to_every_key_it_sends()
    {
        var native = File.ReadAllText(Path.Combine(Root(), "src", "AxAutomate.Core", "Native.cs")).ReplaceLineEndings("\n");
        // Every SendInput of a key step is compared with what it was given; only the foreground's Alt goes unchecked
        // (Send's answer there is the Alt's, and the step that follows checks its own keys).
        Assert.Contains("return taken == batch.Length;", native, StringComparison.Ordinal);
        Assert.Contains("public const string NotTaken = \"Windows did not take the key\";", native, StringComparison.Ordinal);
        var tap = Member(native, "public static long Tap(string press)");
        Assert.Contains("throw new InvalidOperationException($\"{NotTaken} {press}\")", tap, StringComparison.Ordinal);
        Assert.Contains("finally", tap, StringComparison.Ordinal);
        var keys = Member(native, "public static List<KeyPress> Keys(");
        Assert.Contains("throw new InvalidOperationException($\"{NotTaken} {press}\");", keys, StringComparison.Ordinal);
        Assert.True(keys.IndexOf("finally", StringComparison.Ordinal) < keys.IndexOf("throw new InvalidOperationException($\"{NotTaken}", StringComparison.Ordinal), "the key and its modifiers go up before the step fails");
    }

    private static string Root()
    {
        var root = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(root, "AxKit.sln")))
        {
            root = Path.GetDirectoryName(root) ?? throw new InvalidOperationException("No repository above the tests.");
        }

        return root;
    }

    private static string RunSource() => File.ReadAllText(Path.Combine(Root(), "src", "AxAutomate.Core", "Run.cs")).ReplaceLineEndings("\n");

    /// <summary>A member's source from its first line to its closing brace at the member's indent.</summary>
    private static string Member(string source, string start)
    {
        var member = source[source.IndexOf(start, StringComparison.Ordinal)..];
        return member[..member.IndexOf("\n    }\n", StringComparison.Ordinal)];
    }
}
