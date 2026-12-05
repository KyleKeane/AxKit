using System.Text;
using AxKit.Core.Transcript;
using static AxKit.TestShared.MirrorText;

namespace AxChatCloud.Tests;

/// <summary>
/// Reading breaks (FR-3.10) of the bundle's mirror fed by the stream's model with the recordings of Claude Code's
/// stream. The reading breaks' own tests, on lines made in the test, are ReadingBreakTests of AxKit.Tests.
/// </summary>
public class ReadingBreakTests
{
    public static IEnumerable<object[]> StreamCases() => StreamModelTests.Cases();

    /// <summary>The tests of AxKit.Tests' ReadingBreakTests, fed by the stream's model with the recordings of Claude Code's stream.</summary>
    [Theory]
    [MemberData(nameof(StreamCases))]
    public void Over_the_stream_marking_every_change_keeps_the_rendering_consistent_and_clearing_restores_the_plain_text(string name)
    {
        var mirror = new TranscriptMirror();
        var text = new StringBuilder();
        StreamReplay.Run(name, out var model, watched => watched.Changed += () =>
        {
            mirror.BreakAtEnd(0);
            Apply(text, mirror.Update(watched.Lines));
            Assert.Equal(mirror.Length, text.Length);
            for (var i = 0; i < mirror.LineCount; i++)
            {
                var rendered = text.ToString(mirror.StartAt(i), mirror.RenderedColumn(i, mirror.TextAt(i).Length));
                Assert.Equal(mirror.TextAt(i), rendered.Replace("\r\n", string.Empty));
            }
        });

        mirror.ClearBreaks();
        Apply(text, mirror.Update(model.Lines));
        Assert.Equal(TranscriptMirror.Render(model.Lines), text.ToString());
    }
}
