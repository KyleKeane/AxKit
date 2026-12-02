using System.Text;
using AxChatLocal.Core;

namespace AxChatLocal.Tests;

/// <summary>Server-Sent Events read from bytes as they come (<see cref="StreamLines"/>, SPEC.md CH-3.1), from llama.cpp's recordings.</summary>
public sealed class StreamLinesTests
{
    private static List<StreamEvent> FeedAll(IEnumerable<byte[]> pieces, StreamLines lines) =>
        [.. pieces.SelectMany(piece => lines.Feed(piece))];

    [Fact]
    public void The_recorded_reply_gives_one_event_a_chunk_and_ends_with_done()
    {
        var lines = new StreamLines();
        var events = FeedAll(Recording.Read("reply-short").Pieces, lines);

        // The role's chunk, fourteen words, the finish, the usage; [DONE] is no event.
        Assert.Equal(17, events.Count);
        Assert.All(events, one => Assert.Equal(string.Empty, one.Name));
        Assert.StartsWith("{\"choices\":", events[0].Data, StringComparison.Ordinal);
        Assert.True(lines.Done);
    }

    [Fact]
    public void Byte_by_byte_gives_the_same_events_as_the_recorded_reads()
    {
        var recording = Recording.Read("reply-lines");
        var asRecorded = FeedAll(recording.Pieces, new StreamLines());
        var oneByOne = FeedAll(recording.Body.Select(b => new[] { b }), new StreamLines());

        Assert.True(recording.Pieces.Count > 100);
        Assert.Equal(asRecorded, oneByOne);
    }

    [Fact]
    public void A_character_of_several_bytes_split_across_reads_comes_whole()
    {
        var bytes = Encoding.UTF8.GetBytes("data: {\"t\":\"café — 😀\"}\n\n");
        var lines = new StreamLines();
        var events = FeedAll(bytes.Select(b => new[] { b }), lines);

        Assert.Equal("{\"t\":\"café — 😀\"}", Assert.Single(events).Data);
    }

    [Fact]
    public void Carriage_returns_comments_names_and_several_data_lines()
    {
        var lines = new StreamLines();
        var events = lines.Feed(Encoding.UTF8.GetBytes(": a comment\r\nevent: message_delta\r\ndata: one\r\ndata:two\r\n\r\ndata: [DONE]\n\n"));

        var one = Assert.Single(events);
        Assert.Equal("message_delta", one.Name);
        Assert.Equal("one\ntwo", one.Data);
        Assert.True(lines.Done);
    }

    [Fact]
    public void An_error_line_is_an_event_of_its_own_and_a_half_event_at_the_end_is_none()
    {
        var lines = new StreamLines();
        var events = lines.Feed(Encoding.UTF8.GetBytes("error: {\"message\":\"gone\"}\ndata: {\"half\":"));

        Assert.Equal(new StreamEvent("error", "{\"message\":\"gone\"}"), Assert.Single(events));
        Assert.False(lines.Done);
    }

    [Fact]
    public void The_stopped_reply_ends_without_done()
    {
        var lines = new StreamLines();
        var events = FeedAll(Recording.Read("reply-stopped").Pieces, lines);

        Assert.NotEmpty(events);
        Assert.False(lines.Done);
    }

    [Fact]
    public void A_carriage_return_alone_ends_a_line()
    {
        // The standard ends a line with CRLF, LF or CR alone; a CRLF split across two reads is one end.
        var lines = new StreamLines();
        Assert.Equal([new StreamEvent(string.Empty, "x"), new StreamEvent(string.Empty, "y")], lines.Feed(Encoding.UTF8.GetBytes("data: x\r\rdata: y\r\r")));

        var split = new StreamLines();
        var events = new List<StreamEvent>();
        events.AddRange(split.Feed(Encoding.UTF8.GetBytes("data: a\r")));
        events.AddRange(split.Feed(Encoding.UTF8.GetBytes("\ndata: b\r\n\r")));
        events.AddRange(split.Feed(Encoding.UTF8.GetBytes("\n")));
        Assert.Equal([new StreamEvent(string.Empty, "a\nb")], events);
    }

    [Fact]
    public void A_byte_order_mark_at_the_start_is_dropped()
    {
        var lines = new StreamLines();
        Assert.Equal([new StreamEvent(string.Empty, "x")], lines.Feed([0xEF, 0xBB, 0xBF, .. Encoding.UTF8.GetBytes("data: x\n\n")]));
    }

    [Fact]
    public void Nothing_after_done_is_an_event()
    {
        var lines = new StreamLines();
        Assert.Empty(lines.Feed(Encoding.UTF8.GetBytes("data: [DONE]\n\ndata: {\"choices\":[{\"delta\":{\"content\":\"late\"}}]}\n\n")));
        Assert.True(lines.Done);
    }
}
