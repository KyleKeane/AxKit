using System.Text;

namespace AxChat.Core;

/// <summary>One event of a Server-Sent Events stream: its name (empty for the plain <c>data:</c> event; "error" for llama.cpp's <c>error:</c> line) and its data, the data lines joined with a line break.</summary>
public sealed record StreamEvent(string Name, string Data);

/// <summary>
/// A Server-Sent Events stream read from its bytes as they come (SPEC.md CH-3.1; the stream's form, the WHATWG
/// "server-sent events" section): bytes in as each read gives them, whole events out. A line may be split across
/// reads, and a character of several bytes too; lines end with a line feed, a carriage return before it dropped;
/// <c>data:</c> lines gather until a blank line ends the event; a line that starts with a colon is a comment and goes;
/// <c>event:</c> names the event. <c>data: [DONE]</c>, the OpenAI-compatible end, sets <see cref="Done"/> and is no
/// event. A line <c>error: ...</c> (llama.cpp's form of an error inside a stream) is an event of its own named "error".
/// What is left without its blank line when the stream ends is no event, as the standard says. Pure; one per response.
/// </summary>
public sealed class StreamLines
{
    /// <summary>The data that ends an OpenAI-compatible stream.</summary>
    public const string DoneData = "[DONE]";

    private readonly Decoder _decoder = new UTF8Encoding(false).GetDecoder();
    private readonly StringBuilder _line = new();
    private readonly StringBuilder _data = new();
    private bool _hasData;
    private string _name = string.Empty;

    /// <summary>The stream said <c>data: [DONE]</c>.</summary>
    public bool Done { get; private set; }

    /// <summary>The events the bytes completed, in order; an empty list when they ended none.</summary>
    public IReadOnlyList<StreamEvent> Feed(ReadOnlySpan<byte> bytes)
    {
        var chars = new char[_decoder.GetCharCount(bytes, flush: false)];
        _decoder.GetChars(bytes, chars, flush: false);
        var events = new List<StreamEvent>();
        foreach (var c in chars)
        {
            if (c != '\n')
            {
                _line.Append(c);
                continue;
            }

            if (_line.Length > 0 && _line[^1] == '\r')
            {
                _line.Length--;
            }

            Take(_line.ToString(), events);
            _line.Clear();
        }

        return events;
    }

    private void Take(string line, List<StreamEvent> events)
    {
        if (line.Length == 0)
        {
            // A blank line ends the event.
            if (_hasData)
            {
                var data = _data.ToString();
                if (_name.Length == 0 && data == DoneData)
                {
                    Done = true;
                }
                else
                {
                    events.Add(new StreamEvent(_name, data));
                }
            }

            _data.Clear();
            _hasData = false;
            _name = string.Empty;
            return;
        }

        if (line[0] == ':')
        {
            return;
        }

        var colon = line.IndexOf(':');
        var field = colon < 0 ? line : line[..colon];
        var value = colon < 0 ? string.Empty : line[(colon + 1)..];
        if (value.StartsWith(' '))
        {
            value = value[1..];
        }

        switch (field)
        {
            case "data":
                if (_hasData)
                {
                    _data.Append('\n');
                }

                _data.Append(value);
                _hasData = true;
                break;
            case "event":
                _name = value;
                break;
            case "error":
                events.Add(new StreamEvent("error", value));
                break;
        }
    }
}
