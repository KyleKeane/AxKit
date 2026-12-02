using System.Text.Json;
using AxClaude.Core.Streaming;

namespace AxClaude.Tests;

/// <summary>
/// A reply's Markdown made to read as Claude Code's screen shows it (docs/axClaude/stream-mode.md SM-4.5): the source
/// of the timeline fixture long-reply against the rows its recording shows for the same reply (read with
/// PtyCapture's dump), headings compared by their text, since the stream's model keeps their marks for the view.
/// </summary>
public class ClaudeCodeMarkdownTests
{
    /// <summary>The screen's rows of the reply, as recorded in tests/fixtures/timelines/long-reply/pty.vt, blank rows left out.</summary>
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
        var path = Path.Combine(Fixtures.Folder(), "timelines", "long-reply", "entries.jsonl");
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
