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

    /// <summary>Fed by the stream's model with the recordings of Claude Code's stream: every change gives the visible text, and the caret stays on its line (the screen's recordings fed the same tests until 2026-12-04).</summary>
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
