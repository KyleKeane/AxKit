using System.Text;
using AxChatCloud.Core.Record;

namespace AxChatCloud.Tests;

/// <summary>
/// The reader of a session file, whole, in one look, <see cref="RecordTail"/> (docs/axChatCloud/stream-mode.md SM-14.3,
/// SM-14.6), over files a test writes with invented texts in the shapes of tests/fixtures/records, read through
/// Claude Code's own line reader.
/// </summary>
public sealed class RecordTailTests
{
    [Fact]
    public void Lines_are_returned_once_in_order_and_counted()
    {
        using var temp = new TempFolder("axchatcloud-tail");
        var path = temp.File("s.jsonl", Lines(Prompt("a1", "Name three colours."), Skipped(), Reply("a2", "Red, green and blue."), TurnEnd("a3"), Prompt("a1", "Name three colours.")));

        var read = RecordTail.ReadAll(path, ClaudeCodeTranscript.Parse);
        Assert.Equal(new[] { "a1", "a2", "a3" }, read.Entries.Select(e => e.Id));
        Assert.Equal(new[] { RecordKind.Prompt, RecordKind.ReplyText, RecordKind.TurnEnd }, read.Entries.Select(e => e.Kind));
        Assert.Equal("Red, green and blue.", read.Entries[1].Text);
        Assert.Equal((4, 1, 0, 0, 0, 1), (read.Read, read.Skipped, read.NotJson, read.TooLong, read.Unknown, read.Repeated));
        Assert.Equal(5, read.Lines);
    }

    [Fact]
    public void A_line_without_its_line_end_is_not_read()
    {
        using var temp = new TempFolder("axchatcloud-tail");
        var path = temp.File("s.jsonl", Lines(Prompt("a1", "One question.")) + Reply("a2", "Café au lait."));

        var read = RecordTail.ReadAll(path, ClaudeCodeTranscript.Parse);
        Assert.Equal("a1", Assert.Single(read.Entries).Id);
        Assert.Equal((1, 0), (read.Read, read.NotJson));
    }

    [Fact]
    public void A_line_over_4_MB_is_passed_over_and_counted()
    {
        using var temp = new TempFolder("axchatcloud-tail");
        var path = temp.File("s.jsonl", Lines(
            Prompt("a1", "Write a long story."),
            Reply("a2", new string('x', RecordTail.MaxLineBytes)),
            TurnEnd("a3"),
            Prompt("a4", "Café au lait, please.")));

        var read = RecordTail.ReadAll(path, ClaudeCodeTranscript.Parse);
        Assert.Equal(new[] { "a1", "a3", "a4" }, read.Entries.Select(e => e.Id));
        Assert.Equal("Café au lait, please.", read.Entries[2].Text);
        Assert.Equal((1, 0), (read.TooLong, read.NotJson));
    }

    [Fact]
    public void A_line_cut_between_two_reads_comes_back_whole()
    {
        using var temp = new TempFolder("axchatcloud-tail");

        // The first line is padded so that the first read of 64 KB ends between the two bytes of the "é" of the
        // second; then short lines, each with an "é", past 128 KB, so that more lines cross a read wherever they fall.
        var cut = Reply("b0", "Café au lait.");
        var before = Encoding.UTF8.GetByteCount(cut[..cut.IndexOf('é')]);
        var padding = 64 * 1024 - 1 - before - 1 - Encoding.UTF8.GetByteCount(Prompt("a0", string.Empty));
        var texts = Enumerable.Range(1, 1500).Select(i => $"Café number {i}.").ToList();
        var path = temp.File("s.jsonl", Lines(
            [
                Prompt("a0", new string('x', padding)),
                cut,
                .. texts.Select((text, i) => Reply("b" + (i + 1), text)),
            ]));

        var bytes = File.ReadAllBytes(path);
        Assert.True(bytes.Length > 128 * 1024);
        Assert.Equal(new byte[] { 0xC3, 0xA9 }, bytes[(64 * 1024 - 1)..(64 * 1024 + 1)]);

        var read = RecordTail.ReadAll(path, ClaudeCodeTranscript.Parse);
        Assert.Equal(1502, read.Entries.Count);
        Assert.Equal("Café au lait.", read.Entries[1].Text);
        Assert.Equal(texts, read.Entries.Skip(2).Select(e => e.Text));
        Assert.Equal((1502, 0, 0), (read.Read, read.NotJson, read.TooLong));
    }

    [Fact]
    public void Three_lines_that_are_no_json_stop_the_reader()
    {
        using var temp = new TempFolder("axchatcloud-tail");

        // Two, a line read, two: never three in a row. Then a third in a row, and nothing after it is read.
        var path = temp.File("s.jsonl", Lines("not json at all", """{"type":"user",""", Prompt("a1", "Still here."), "plain words", "more plain words", "a third in a row", Prompt("a2", "Never read.")));

        var read = RecordTail.ReadAll(path, ClaudeCodeTranscript.Parse);
        Assert.Equal("a1", Assert.Single(read.Entries).Id);
        Assert.Equal(5, read.NotJson);
    }

    [Fact]
    public void More_than_ten_of_fifty_entries_without_their_fields_stop_the_reader()
    {
        using var temp = new TempFolder("axchatcloud-tail");

        // Ten without their fields, then fifty whole: the ten leave the last fifty, and ten more are still not too many.
        var path = temp.File("s.jsonl", Lines(
            [
                .. Enumerable.Range(1, 10).Select(i => Shapeless("u" + i)),
                .. Enumerable.Range(1, 50).Select(i => TurnEnd("g" + i)),
                .. Enumerable.Range(11, 10).Select(i => Shapeless("u" + i)),
            ]));
        var read = RecordTail.ReadAll(path, ClaudeCodeTranscript.Parse);
        Assert.Equal(70, read.Entries.Count);
        Assert.Equal((50, 20), (read.Read, read.Unknown));

        // An eleventh among the last fifty: returned, and nothing after it.
        Append(path, Shapeless("u21"), TurnEnd("g51"));
        var stopped = RecordTail.ReadAll(path, ClaudeCodeTranscript.Parse);
        Assert.Equal(71, stopped.Entries.Count);
        Assert.Equal("u21", stopped.Entries[^1].Id);
    }

    [Fact]
    public void The_file_is_read_while_another_handle_writes_it()
    {
        using var temp = new TempFolder("axchatcloud-tail");
        var path = Path.Combine(temp.Path, "s.jsonl");

        // The writer shares reading only, as a program that appends may.
        using var writer = new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.Read);
        writer.Write(Encoding.UTF8.GetBytes(Lines(Prompt("a1", "Written while open."))));
        writer.Flush();
        Assert.Equal("a1", Assert.Single(RecordTail.ReadAll(path, ClaudeCodeTranscript.Parse).Entries).Id);
    }

    [Fact]
    public void A_file_that_cannot_be_opened_gives_nothing()
    {
        using var temp = new TempFolder("axchatcloud-tail");
        var path = temp.File("s.jsonl", Lines(Prompt("a1", "Locked away.")));
        using (new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            var held = RecordTail.ReadAll(path, ClaudeCodeTranscript.Parse);
            Assert.Empty(held.Entries);
            Assert.Equal(0, held.Lines);
        }

        Assert.Equal(0, RecordTail.ReadAll(Path.Combine(temp.Path, "no-such-file.jsonl"), ClaudeCodeTranscript.Parse).Lines);
    }

    [Fact]
    public void ReadAll_reads_a_whole_file()
    {
        var path = Path.Combine(Fixtures.Folder(), "records", "plain-turn.jsonl");
        var entries = RecordTail.ReadAll(path, ClaudeCodeTranscript.Parse).Entries;
        Assert.Equal(
            new[] { RecordKind.Prompt, RecordKind.ReplyText, RecordKind.Other, RecordKind.TurnEnd, RecordKind.Note, RecordKind.Note, RecordKind.Note },
            entries.Select(e => e.Kind));
        Assert.Equal("Name three colours of a rainbow.", entries[0].Text);

        Assert.Empty(RecordTail.ReadAll(Path.Combine(Fixtures.Folder(), "records", "no-such-file.jsonl"), ClaudeCodeTranscript.Parse).Entries);
    }

    [Fact]
    public void ReadAll_stops_at_the_end_given()
    {
        var path = Path.Combine(Fixtures.Folder(), "records", "plain-turn.jsonl");
        var bytes = File.ReadAllBytes(path);

        // The end after the tenth line, the reply: the prompt and the reply. An end inside the next line reads no more.
        var end = 0;
        for (var line = 0; line < 10; line++)
        {
            end = Array.IndexOf(bytes, (byte)'\n', end) + 1;
        }

        Assert.Equal(new[] { RecordKind.Prompt, RecordKind.ReplyText }, RecordTail.ReadAll(path, ClaudeCodeTranscript.Parse, end).Entries.Select(e => e.Kind));
        Assert.Equal(new[] { RecordKind.Prompt, RecordKind.ReplyText }, RecordTail.ReadAll(path, ClaudeCodeTranscript.Parse, end + 20).Entries.Select(e => e.Kind));
    }

    // ---- Lines in the shapes of Claude Code's session file (tests/fixtures/records), texts invented ----

    internal static string Prompt(string id, string text) =>
        $$"""{"type":"user","uuid":"{{id}}","promptId":"p-{{id}}","promptSource":"typed","message":{"role":"user","content":"{{text}}"},"timestamp":"2026-11-16T00:13:01.942Z"}""";

    internal static string Reply(string id, string text) =>
        $$$"""{"type":"assistant","uuid":"{{{id}}}","message":{"id":"msg_{{{id}}}","role":"assistant","content":[{"type":"text","text":"{{{text}}}"}],"stop_reason":"end_turn"}}""";

    internal static string TurnEnd(string id) =>
        $$"""{"type":"system","subtype":"turn_duration","durationMs":1200,"uuid":"{{id}}"}""";

    /// <summary>A line of a kind that is skipped at its type.</summary>
    internal static string Skipped() => """{"type":"ai-title","aiTitle":"An invented title"}""";

    /// <summary>An entry of a kind read that lacks what its kind needs: an assistant entry with no message.</summary>
    internal static string Shapeless(string id) => $$"""{"type":"assistant","uuid":"{{id}}"}""";

    internal static string Lines(params string[] lines) => string.Concat(lines.Select(line => line + "\n"));

    internal static void Append(string path, params string[] lines) => File.AppendAllText(path, Lines(lines));
}
