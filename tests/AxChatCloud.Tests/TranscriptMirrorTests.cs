using System.Text;
using AxKit.Core.Transcript;
using static AxKit.TestShared.MirrorText;

namespace AxChatCloud.Tests;

/// <summary>
/// The bundle's mirror (<c>AxKit.Core.Transcript.TranscriptMirror</c>) fed by the stream's model with the recordings of
/// Claude Code's stream. The mirror's own tests, on lines made in the test, are TranscriptMirrorTests of AxKit.Tests.
/// </summary>
public class TranscriptMirrorTests
{
    public static IEnumerable<object[]> StreamCases() => StreamModelTests.Cases();

    /// <summary>Fed by the stream's model with the recordings of Claude Code's stream: every change gives the visible text, and the caret stays on its line.</summary>
    [Theory]
    [MemberData(nameof(StreamCases))]
    public void Over_the_stream_edits_reproduce_the_visible_text_and_keep_the_caret_on_its_line(string name)
    {
        var mirror = new TranscriptMirror();
        var text = new StringBuilder();
        var caret = 0;
        var changes = 0;
        StreamReplay.Run(name, out var model, watched => watched.Changed += () =>
        {
            changes++;
            Line? before = null;
            var column = 0;
            if (mirror.LineCount > 0)
            {
                var index = mirror.LineIndexAt(caret);
                before = mirror.LineAt(index);
                column = caret - mirror.StartAt(index);
            }

            var update = mirror.Update(watched.Lines);
            Apply(text, update);
            Assert.Equal(TranscriptMirror.Render(watched.Lines), text.ToString());
            caret = update.MapPosition(caret);
            if (before is not null && !before.Hidden && watched.Lines.Contains(before))
            {
                var index = mirror.LineIndexAt(caret);
                Assert.Same(before, mirror.LineAt(index));
                Assert.Equal(Math.Min(column, before.Text.Length), caret - mirror.StartAt(index));
            }

            if (mirror.LineCount > 0)
            {
                var last = mirror.LineCount - 1;
                caret = mirror.StartAt(last) + Math.Min(3, mirror.TextAt(last).Length);
            }
        });

        Assert.True(changes > 1, $"Only {changes} changes");
        Apply(text, mirror.Update(model.Lines));
        Assert.Equal(TranscriptMirror.Render(model.Lines), text.ToString());
    }

    /// <summary>
    /// The maintainer's hearing of 2026-12-21, "when i heard done i was moved up one row": a caret on a line in the middle
    /// of the conversation, as while a reply that arrives is read with the arrows, stays on that line and its column
    /// through every later change of each recording, the turn's end included, whether the view applies each change at
    /// once or several together after a hold (every third). The test above puts its caret on the last line each time.
    /// </summary>
    [Theory]
    [MemberData(nameof(StreamCases))]
    public void Over_the_stream_a_caret_in_the_middle_stays_on_its_line_through_the_turns_end(string name)
    {
        foreach (var every in new[] { 1, 3 })
        {
            var mirror = new TranscriptMirror();
            var text = new StringBuilder();
            var caret = 0;
            Line? held = null;
            var column = 0;
            var changes = 0;
            var kept = 0;
            StreamReplay.Run(name, out _, watched => watched.Changed += () =>
            {
                if (++changes % every != 0)
                {
                    return;
                }

                var update = mirror.Update(watched.Lines);
                Apply(text, update);
                if (mirror.LineCount == 0)
                {
                    held = null;
                    return;
                }

                if (held is not null && watched.Lines.Contains(held))
                {
                    caret = update.MapPosition(caret);
                    var index = mirror.LineIndexAt(caret);
                    Assert.True(ReferenceEquals(held, mirror.LineAt(index)), $"Every {every} changes, at change {changes}: the caret left its line");
                    Assert.Equal(Math.Min(column, held.Text.Length), caret - mirror.StartAt(index));
                    kept++;
                    return;
                }

                var middle = mirror.LineCount / 2;
                held = mirror.LineAt(middle);
                column = Math.Min(5, mirror.TextAt(middle).Length);
                caret = mirror.StartAt(middle) + column;
            });

            if (every == 1)
            {
                Assert.True(kept > 0, "The caret was never carried across a change");
            }
        }
    }

    [Theory]
    [MemberData(nameof(StreamCases))]
    public void Over_the_stream_a_view_that_held_its_output_back_still_gets_the_visible_text(string name)
    {
        foreach (var every in new[] { 2, 3, 7 })
        {
            var mirror = new TranscriptMirror();
            var text = new StringBuilder();
            var changes = 0;
            StreamReplay.Run(name, out var model, watched => watched.Changed += () =>
            {
                if (++changes % every == 0)
                {
                    Apply(text, mirror.Update(watched.Lines));
                    Assert.True(TranscriptMirror.Render(watched.Lines) == text.ToString(), $"Every {every} changes, at change {changes}: the text differs from the visible lines");
                }
            });

            Apply(text, mirror.Update(model.Lines));
            Assert.Equal(TranscriptMirror.Render(model.Lines), text.ToString());
        }
    }
}
