using AxKit.Core;
using AxStart.Core;

namespace AxStart.Tests;

/// <summary>
/// Add a task's key (SPEC.md AS-4.4) is pressed in another program, where NVDA would not hear axStart's hidden window
/// (bundle AX-7.3e, the maintainer's decision of 2026-12-21): when axTask's form did not start, the sound of a failure
/// and then one fixed sentence through the door's words from behind (<c>EventDoor.SayOrNotify</c>, a Windows
/// notification from the hidden window), never the window's own Announce. Read from the window's source, since no test
/// can make Windows refuse a start.
/// </summary>
[Trait("Holds", "events")]
public sealed class AddTaskKeyTests
{
    [Fact]
    public void Add_a_task_that_did_not_start_is_a_failure_heard_from_behind_in_fixed_words()
    {
        var source = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxStart", "StartForm.cs")).ReplaceLineEndings("\n");
        var key = source[source.IndexOf("private void StartAddTask()", StringComparison.Ordinal)..];
        key = key[..key.IndexOf("\n    }\n", StringComparison.Ordinal)];
        var failed = key[key.IndexOf("if (started is null)", StringComparison.Ordinal)..];
        failed = failed[..failed.IndexOf("return;", StringComparison.Ordinal)];
        var sound = failed.IndexOf("EventDoor.Raise(EventKind.Failed);", StringComparison.Ordinal);
        var words = failed.IndexOf($"EventDoor.SayOrNotify(EventKind.Failed, this, {nameof(StartSettings)}.{nameof(StartSettings.AddTaskNotStarted)});", StringComparison.Ordinal);
        Assert.True(sound > 0 && words > sound, "the failure's sound, then the fixed sentence through the door");
        Assert.DoesNotContain("Announce(", failed, StringComparison.Ordinal);

        // The front is handed to axTask's process only when there is one.
        Assert.True(key.IndexOf("AllowSetForegroundWindow(started.Id);", StringComparison.Ordinal) > key.IndexOf("if (started is null)", StringComparison.Ordinal));

        // The sentence names the app that did not start by its own name.
        Assert.StartsWith(Dispatch.Of(Dispatch.AxTask).Name + " ", StartSettings.AddTaskNotStarted, StringComparison.Ordinal);
    }
}
