using System.Globalization;

namespace KeyProbe;

/// <summary>
/// What the lines say of one held key (Backspace or Enter): the key-downs the text got and how many carried bit 30;
/// the key-ups before the last; whether GetAsyncKeyState read the key up between the first key-down and the last
/// key-up, and in how many of the gaps between a key-up and the next key-down; the raw makes and breaks, and how many
/// raw breaks came before the real release.
/// </summary>
public sealed record HeldKey(
    string Name,
    int KeyDowns,
    int WithBit30,
    int Sent,
    int WithProbeMark,
    int KeyUpsBeforeLast,
    bool AsyncEverUp,
    int Gaps,
    int GapsAsyncUp,
    int RawMakes,
    int RawBreaks,
    int DeviceMakes,
    int DeviceBreaks,
    int BreaksBeforeRelease);

/// <summary>Escape's key-downs, and at how many of them Enter was down by raw input, by the async state and by the messages.</summary>
public sealed record EscapeDuringEnter(int KeyDowns, int EnterDownByRaw, int EnterDownByAsync, int EnterDownByMessages);

/// <summary>
/// The summary at the end of the probe's file, worked out from its lines alone (<see cref="ProbeLines"/>): one sentence
/// for each finding, for the coordinator to read. Pure code, compiled into tests/AxKit.Tests as well.
/// </summary>
public static class ProbeSummary
{
    /// <summary>The summary's sentences, one line each, from the lines of the file.</summary>
    public static IReadOnlyList<string> Sentences(IEnumerable<string> lines)
    {
        var read = ProbeLines.Read(lines);
        var backspace = Held(read, ProbeLines.VkBackspace, "Backspace");
        var enter = Held(read, ProbeLines.VkEnter, "Enter");
        return
        [
            .. HeldSentences(backspace),
            .. HeldSentences(enter),
            EscapeSentence(Escape(read)),
        ];
    }

    /// <summary>The findings of one held key.</summary>
    public static HeldKey Held(IReadOnlyList<ProbeLine> lines, int vk, string name)
    {
        var messages = lines.Where(line => line.Vk == vk && (line.IsKeyDown || line.IsKeyUp)).ToList();
        var downs = messages.Where(line => line.IsKeyDown).ToList();
        var ups = messages.Where(line => line.IsKeyUp).ToList();
        var sent = lines.Count(line => line.Kind == ProbeLines.SentKind && line.Vk == vk && line.Words.Contains("down"));
        var withBit30 = downs.Count(line => line.Long("bit30") == 1);
        var withMark = downs.Count(line => line.Long("extra") == ProbeLines.ProbeMark);

        // The gaps: from each key-up but the last to the key-down after it.
        var readings = AsyncReadings(lines, vk);
        var gaps = 0;
        var gapsUp = 0;
        for (var i = 0; i < ups.Count - 1; i++)
        {
            var next = downs.FirstOrDefault(down => down.Ms >= ups[i].Ms);
            if (next is null)
            {
                continue;
            }

            gaps++;
            if (UpWithin(readings, ups[i].Ms, next.Ms))
            {
                gapsUp++;
            }
        }

        var everUp = gapsUp > 0;
        if (!everUp && downs.Count > 0 && ups.Count > 0)
        {
            // An up reading followed by a down reading, both before the last key-up: the key read up inside the hold.
            // An up reading with no down after it is the release itself, which the sampler can see before the message.
            var first = downs[0].Ms;
            var last = ups[^1].Ms;
            var inside = readings.Where(reading => reading.Ms >= first && reading.Ms < last).ToList();
            for (var i = 0; i < inside.Count && !everUp; i++)
            {
                everUp = !inside[i].Down && inside.Skip(i + 1).Any(later => later.Down);
            }
        }

        var raw = lines.Where(line => line.Kind == ProbeLines.RawKind && line.Vk == vk).ToList();
        var makes = raw.Where(line => line.Words.Contains("make")).ToList();
        var breaks = raw.Where(line => line.Words.Contains("break")).ToList();
        var fromDevice = raw.Where(FromDevice).ToList();
        var releases = fromDevice.Count > 0 ? breaks.Where(FromDevice).ToList() : breaks;
        var beforeRelease = 0;
        if (releases.Count > 0 && makes.Count > 0)
        {
            var release = releases[^1].Ms;
            var firstMake = makes[0].Ms;
            beforeRelease = breaks.Count(line => line.Ms > firstMake && line.Ms < release);
        }

        return new HeldKey(
            name,
            downs.Count,
            withBit30,
            sent,
            withMark,
            Math.Max(ups.Count - 1, 0),
            everUp,
            gaps,
            gapsUp,
            makes.Count,
            breaks.Count,
            makes.Count(FromDevice),
            breaks.Count(FromDevice),
            beforeRelease);
    }

    /// <summary>Escape's key-downs and the state of Enter at each, by raw input, by the async state and by the messages.</summary>
    public static EscapeDuringEnter Escape(IReadOnlyList<ProbeLine> lines)
    {
        var escapes = lines.Where(line => line.Vk == ProbeLines.VkEscape && line.IsKeyDown).ToList();
        var enterMessages = lines.Where(line => line.Vk == ProbeLines.VkEnter && (line.IsKeyDown || line.IsKeyUp)).ToList();
        var enterReadings = AsyncReadings(lines, ProbeLines.VkEnter);
        var enterRaw = lines.Where(line => line.Kind == ProbeLines.RawKind && line.Vk == ProbeLines.VkEnter).ToList();
        if (enterRaw.Any(FromDevice))
        {
            // The keyboard's own Enter, when the keyboard is heard: what a program sent between does not count.
            enterRaw = [.. enterRaw.Where(FromDevice)];
        }

        var escapeMakes = lines.Where(line => line.Kind == ProbeLines.RawKind && line.Vk == ProbeLines.VkEscape && line.Words.Contains("make")).ToList();
        int byRaw = 0, byAsync = 0, byMessages = 0;
        foreach (var escape in escapes)
        {
            var lastMessage = enterMessages.LastOrDefault(line => line.Ms <= escape.Ms);
            if (lastMessage is { IsKeyDown: true })
            {
                byMessages++;
            }

            var lastReading = enterReadings.LastOrDefault(reading => reading.Ms <= escape.Ms);
            if (lastReading is { Down: true })
            {
                byAsync++;
            }

            // Raw input comes before the message: Enter's state at Escape's own raw make, the last at or before the key-down.
            var at = escapeMakes.LastOrDefault(line => line.Ms <= escape.Ms)?.Ms ?? escape.Ms;
            var lastRaw = enterRaw.LastOrDefault(line => line.Ms <= at);
            if (lastRaw is not null && lastRaw.Words.Contains("make"))
            {
                byRaw++;
            }
        }

        return new EscapeDuringEnter(escapes.Count, byRaw, byAsync, byMessages);
    }

    /// <summary>The sentences of one held key: the messages, the async state, the raw input.</summary>
    public static IReadOnlyList<string> HeldSentences(HeldKey key)
    {
        var invariant = CultureInfo.InvariantCulture;
        if (key.KeyDowns == 0 && key.RawMakes == 0)
        {
            return [$"{key.Name}: no key-down came to the text and raw input heard no make."];
        }

        var sent = key.Sent > 0
            ? string.Create(invariant, $" (the probe sent {key.Sent}; {key.WithProbeMark} came with the probe's mark)")
            : "";
        var messages = string.Create(invariant,
            $"{key.Name}, messages: {key.KeyDowns} key-downs came to the text, {key.WithBit30} of them with bit 30{sent}; {key.KeyUpsBeforeLast} key-ups came before the last.");

        var gaps = key.Gaps == 0
            ? "there was no gap between a key-up and a key-down"
            : string.Create(invariant, $"up in {key.GapsAsyncUp} of the {key.Gaps} gaps between a key-up and the next key-down");
        var async = $"{key.Name}, async state: read up between the first key-down and the last key-up: {YesNo(key.AsyncEverUp)}; {gaps}.";

        var release = key.RawBreaks == 0
            ? "no break came"
            : key.BreaksBeforeRelease == 0
                ? "a break came before the real release: no"
                : string.Create(invariant, $"a break came before the real release: yes, {key.BreaksBeforeRelease}");
        var raw = string.Create(invariant,
            $"{key.Name}, raw input: {key.RawMakes} makes and {key.RawBreaks} breaks, {key.DeviceMakes} makes and {key.DeviceBreaks} breaks of them from a device (the rest with none, sent by a program); {release}.");
        return [messages, async, raw];
    }

    /// <summary>The sentence of Escape pressed while Enter is held.</summary>
    public static string EscapeSentence(EscapeDuringEnter escape) => escape.KeyDowns == 0
        ? "Escape: no key-down came to the text."
        : string.Create(CultureInfo.InvariantCulture,
            $"Escape: {escape.KeyDowns} key-downs came to the text; Enter was down at them by raw input in {escape.EnterDownByRaw}, by the async state in {escape.EnterDownByAsync}, by the messages in {escape.EnterDownByMessages}.");

    private readonly record struct Reading(double Ms, bool Down);

    /// <summary>
    /// Every reading of the key's async state in time order: the sampler's changes, and the reading at each message of
    /// the key (its "async" field, the high bit set while down).
    /// </summary>
    private static List<Reading> AsyncReadings(IReadOnlyList<ProbeLine> lines, int vk)
    {
        var readings = new List<Reading>();
        foreach (var line in lines.Where(line => line.Vk == vk))
        {
            if (line.Kind == ProbeLines.AsyncKind)
            {
                readings.Add(new Reading(line.Ms, line.Words.Contains("down")));
            }
            else if ((line.IsKeyDown || line.IsKeyUp) && line.Long("async") is var state and >= 0)
            {
                readings.Add(new Reading(line.Ms, (state & 0x8000) != 0));
            }
        }

        return [.. readings.OrderBy(reading => reading.Ms)];
    }

    /// <summary>True when the state was up at <paramref name="from"/> or read up at any moment up to <paramref name="to"/>.</summary>
    private static bool UpWithin(List<Reading> readings, double from, double to)
    {
        var atStart = readings.LastOrDefault(reading => reading.Ms <= from);
        if (readings.Any(reading => reading.Ms <= from) && !atStart.Down)
        {
            return true;
        }

        return readings.Any(reading => reading.Ms > from && reading.Ms <= to && !reading.Down);
    }

    private static bool FromDevice(ProbeLine line) => line.Long("device") > 0;

    private static string YesNo(bool value) => value ? "yes" : "no";
}
