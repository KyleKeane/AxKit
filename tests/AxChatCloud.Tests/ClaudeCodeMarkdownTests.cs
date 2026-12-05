using System.Text.Json;
using AxChatCloud.Core.Streaming;

namespace AxChatCloud.Tests;

/// <summary>
/// A reply's Markdown made to read as Claude Code's screen shows it (docs/axChatCloud/stream-mode.md SM-4.5): the source
/// of a recorded reply (tests/fixtures/records/long-reply-entries.jsonl, the session file's entries of the timeline
/// fixture long-reply, kept when the timelines went on 2026-12-04) against the rows the screen showed for the same
/// reply (read with PtyCapture's dump of that fixture's recording, written out below), headings compared by their
/// text, since the stream's model keeps their marks for the view.
/// </summary>
public class ClaudeCodeMarkdownTests
{
    /// <summary>The screen's rows of the reply, as the timeline fixture long-reply recorded them (its pty.vt, gone with the timelines), blank rows left out.</summary>
    private static readonly string[] Screen =
    [
        "Lighthouses at a Glance",
        "Core Purposes",
        "- Guiding ships safely past hazards",
        "- Marking harbor entrances and channels",
        "- Warning of reefs, sandbars, and wrecks",
        "1. Fresnel lenses concentrated lamp light into powerful beams.",
        "2. Each lighthouse used a unique flash pattern for identification.",
        "3. Automation replaced most lightkeepers in the twentieth century.",
        "The lighthouse is a reliable beacon, and its light is steady while it keeps watch with flash_pattern = \"group\".",
        "lights = {\"Pharos\": \"fire\", \"Fastnet\": \"electric\"}",
        "for name, source in lights.items():",
        "    print(f\"{name} is powered by {source}.\")",
        "Notable Examples",
        "Lighthouse: Pharos of Alexandria. Location: Egypt.",
        "Lighthouse: Eddystone Lighthouse. Location: England.",
        "Lighthouse: Fastnet Rock. Location: Ireland.",
        "For more on maritime navigation history, see https://example.com.",
        "A lighthouse does not chase the ships that pass it; it simply keeps shining, and sailors learn to steer by its steady promise through the dark.",
    ];

    private static string[] Source()
    {
        var path = Path.Combine(Fixtures.Folder(), "records", "long-reply-entries.jsonl");
        foreach (var line in File.ReadLines(path))
        {
            using var document = JsonDocument.Parse(line);
            if (!document.RootElement.TryGetProperty("entry", out var entry) || entry.GetProperty("type").GetString() != "assistant"
                || !entry.TryGetProperty("message", out var message) || !message.TryGetProperty("content", out var content) || content.ValueKind != JsonValueKind.Array)
            {
                continue;
            }

            foreach (var part in content.EnumerateArray())
            {
                if (part.GetProperty("type").GetString() == "text" && part.GetProperty("text").GetString() is { } text && text.Contains("Lighthouses at a Glance"))
                {
                    return text.Replace("\r\n", "\n").Split('\n');
                }
            }
        }

        throw new InvalidOperationException("The long reply is not in the fixture.");
    }

    [Fact]
    public void The_long_reply_reads_as_the_screen_showed_it()
    {
        var plain = ClaudeCodeMarkdown.Plain(Source())
            .Where(line => line.Trim().Length > 0)
            .Select(line => line.StartsWith('#') ? line.TrimStart('#').TrimStart() : line)
            .Take(Screen.Length)
            .ToArray();
        Assert.Equal(Screen, plain);
    }

    /// <summary>The neutral rules moved to AxKit.Core's MarkdownPlain on 2026-11-30 (axChatLocal, root rule 4), tested there; Claude Code's rendering is them unchanged.</summary>
    [Fact]
    public void Claude_Codes_rendering_is_the_shared_rules() =>
        Assert.Equal(AxKit.Core.MarkdownPlain.Plain(Source()), ClaudeCodeMarkdown.Plain(Source()));
}
