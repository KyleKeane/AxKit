using System.Text;
using AxChatCloud.Core.Hooks;
using AxChatCloud.Core.Streaming;

namespace AxChatCloud.Tests;

/// <summary>The frame of one message on a pipe of axKit's own and the variable that names the pipe (docs/axChatCloud/stream-mode.md SM-7.3).</summary>
public class HookFrameTests
{
    private const string Sid = "S-1-5-21-1111111111-2222222222-3333333333-1001";

    /// <summary>A stream whose every read fails, as a pipe does when the other end breaks it.</summary>
    private sealed class BrokenPipe : MemoryStream
    {
        public override int Read(byte[] buffer, int offset, int count) => throw new IOException("The pipe has been ended.");

        public override int Read(Span<byte> buffer) => throw new IOException("The pipe has been ended.");

        public override int ReadByte() => throw new IOException("The pipe has been ended.");
    }

    private static MemoryStream Stream(string text) => new(Encoding.UTF8.GetBytes(text));

    [Fact]
    public void A_frame_written_is_read_back()
    {
        var body = Encoding.UTF8.GetBytes("{\"event\":\"invented\",\"text\":\"caf\u00e9 \u2014 ok\"}");
        using var pipe = new MemoryStream();
        HookFrame.Write(pipe, body);
        // The length and the body, nothing before them: no secret travels with a frame (bundle AX-11.13).
        Assert.Equal(Encoding.ASCII.GetBytes(body.Length + "\n").Concat(body), pipe.ToArray());

        pipe.Position = 0;
        Assert.Equal(body, HookFrame.Read(pipe, out var fault));
        Assert.Equal(HookFrameFault.None, fault);

        // An empty body and one of the largest length both make the round trip.
        foreach (var size in new[] { 0, HookFrame.MaxBody })
        {
            using var other = new MemoryStream();
            var bytes = Enumerable.Repeat((byte)'x', size).ToArray();
            HookFrame.Write(other, bytes);
            other.Position = 0;
            Assert.Equal(bytes, HookFrame.Read(other, out fault));
            Assert.Equal(HookFrameFault.None, fault);
        }
    }

    [Fact]
    public void A_body_over_the_limit_is_refused()
    {
        foreach (var length in new[] { (HookFrame.MaxBody + 1).ToString(), "99999999", "123456789012345678901234567890" })
        {
            var header = length + "\n";
            using var pipe = Stream(header + "{}");
            Assert.Null(HookFrame.Read(pipe, out var fault));
            Assert.Equal(HookFrameFault.TooLong, fault);
            // Refused on its length: not a byte of the body is read.
            Assert.True(pipe.Position <= header.Length, $"read into the body for a length of {length}");
        }
    }

    [Fact]
    public void A_stream_that_ends_early_or_starts_with_no_length_is_broken_not_thrown()
    {
        // The last is a frame of before 2026-12-02, whose first line was a secret: no frame now.
        foreach (var text in new[] { string.Empty, "12", "5\nab", "\n{}", "-1\n", "1x\n{}", new string('a', 64) + "\n2\n{}" })
        {
            using var pipe = Stream(text);
            Assert.Null(HookFrame.Read(pipe, out var fault));
            Assert.Equal(HookFrameFault.Broken, fault);
        }

        using var broken = new BrokenPipe();
        Assert.Null(HookFrame.Read(broken, out var brokenFault));
        Assert.Equal(HookFrameFault.Broken, brokenFault);
    }

    // The one kind of pipe that carries frames since the hooks went (2026-12-04): the questions of a Claude Code run over its stream.
    private const string Prefix = AskRelay.PipePrefix;

    [Fact]
    public void The_variables_value_is_the_pipes_name()
    {
        var name = HookFrame.NewPipeName(Prefix, Sid);
        Assert.True(HookFrame.TryParseVariable(name, Prefix, out var pipeName));
        Assert.Equal(name, pipeName);
    }

    [Fact]
    public void A_missing_or_malformed_variable_is_refused()
    {
        var name = HookFrame.NewPipeName(Prefix, Sid);
        string?[] values =
        [
            null,
            string.Empty,
            Prefix,
            // The value of before 2026-12-02, the name and a secret after a semicolon.
            name + ";" + new string('a', 64),
            name + ";",
            "Other-pipe",
            "Other-" + name,
            Prefix + @"..\x",
            @"\\.\pipe\" + name,
            Prefix + "a b",
        ];
        foreach (var value in values)
        {
            Assert.False(HookFrame.TryParseVariable(value, Prefix, out var pipeName), $"took '{value}'");
            Assert.Equal(string.Empty, pipeName);
        }
    }

    [Fact]
    public void Pipe_names_differ_from_call_to_call()
    {
        var names = Enumerable.Range(0, 20).Select(_ => HookFrame.NewPipeName(Prefix, Sid)).ToList();
        Assert.Equal(names.Count, names.Distinct().Count());
        foreach (var name in names)
        {
            Assert.StartsWith(Prefix + Sid + "-", name, StringComparison.Ordinal);
            var random = name[(Prefix + Sid + "-").Length..];
            Assert.Equal(16, random.Length);
            Assert.True(random.All(char.IsAsciiHexDigitLower), name);
            Assert.True(HookFrame.TryParseVariable(name, Prefix, out _));
        }
    }
}
