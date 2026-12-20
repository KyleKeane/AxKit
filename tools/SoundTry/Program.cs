using System.Globalization;
using System.Runtime.InteropServices;
using AxKit.Core.Audio;

namespace SoundTry;

/// <summary>
/// Plays candidate sounds for the maintainer's ear (tools\sound-try.ps1). A file of candidates holds one per line,
/// "name; what it is in a few words; the call", where the call is one of WaveTone's makers with its numbers in the
/// maker's own order: "Notes 0.45 392:30 783.99:55". With the file alone it lists the candidates and plays nothing;
/// with numbers after it, it plays those candidates in that order, each to its end, half a second apart. The line of
/// the one he picks is what is built into the sounds' table, number for number.
/// </summary>
public static class Program
{
    private const uint SND_SYNC = 0x0000;
    private const uint SND_NODEFAULT = 0x0002;
    private const uint SND_MEMORY = 0x0004;

    private sealed record Candidate(string Name, string Words, string Call, byte[] Wav);

    public static int Main(string[] args)
    {
        if (args.Length == 0 || !File.Exists(args[0]))
        {
            Console.Error.WriteLine("Usage: SoundTry <file of candidates> [<number> ...]. With the file alone, the candidates are listed and none is played.");
            return 2;
        }

        var candidates = new List<Candidate>();
        var number = 0;
        foreach (var line in File.ReadAllLines(args[0]))
        {
            number++;
            var text = line.Trim();
            if (text.Length == 0 || text.StartsWith('#'))
            {
                continue;
            }

            var parts = text.Split(';', 3);
            if (parts.Length != 3)
            {
                Console.Error.WriteLine($"Line {number}: a candidate is \"name; words; call\".");
                return 2;
            }

            try
            {
                candidates.Add(new Candidate(parts[0].Trim(), parts[1].Trim(), parts[2].Trim(), Make(parts[2].Trim())));
            }
            catch (Exception ex) when (ex is FormatException or ArgumentException or IndexOutOfRangeException)
            {
                Console.Error.WriteLine($"Line {number}: {ex.Message}");
                return 2;
            }
        }

        if (args.Length == 1)
        {
            for (var i = 0; i < candidates.Count; i++)
            {
                Console.WriteLine($"{i + 1}: {candidates[i].Name}. {candidates[i].Words}. {Milliseconds(candidates[i].Wav)} ms.");
            }

            return 0;
        }

        var first = true;
        foreach (var arg in args.Skip(1))
        {
            if (!int.TryParse(arg, NumberStyles.None, CultureInfo.InvariantCulture, out var which) || which < 1 || which > candidates.Count)
            {
                Console.Error.WriteLine($"No candidate {arg}: the file holds {candidates.Count}.");
                return 2;
            }

            if (!first)
            {
                Thread.Sleep(500);
            }

            first = false;
            var candidate = candidates[which - 1];
            // The default output device through winmm: one candidate, played to its end before the next.
            PlaySound(candidate.Wav, 0, SND_MEMORY | SND_SYNC | SND_NODEFAULT);
            Console.WriteLine($"Played {which}: {candidate.Name}. {candidate.Call}");
        }

        return 0;
    }

    private static int Milliseconds(byte[] wav) => (wav.Length - WaveTone.HeaderLength) * 1000 / (WaveTone.SampleRate * 2);

    /// <summary>
    /// The call's sound. Several makers joined by " + " are one sound, each part's samples after the part before with
    /// nothing between ("Notes 0.5 523:25 659:25 + Notes 0.5 0:50 + Strikes 0.6 60 0.1 880 698": a mark, a breath, a
    /// struck figure; a note of 0 Hz is a pause), so that a composed sound is heard with each part in its own voice.
    /// </summary>
    private static byte[] Make(string call)
    {
        var parts = call.Split(" + ", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0)
        {
            throw new FormatException("A candidate needs a call.");
        }

        if (parts.Length == 1)
        {
            return MakeOne(parts[0]);
        }

        // One wav of the makers' one format: the first part's header, every part's samples, the two lengths set anew.
        var made = parts.Select(MakeOne).ToArray();
        var samples = made.Sum(wav => wav.Length - WaveTone.HeaderLength);
        var joined = new byte[WaveTone.HeaderLength + samples];
        Array.Copy(made[0], joined, WaveTone.HeaderLength);
        var at = WaveTone.HeaderLength;
        foreach (var wav in made)
        {
            Array.Copy(wav, WaveTone.HeaderLength, joined, at, wav.Length - WaveTone.HeaderLength);
            at += wav.Length - WaveTone.HeaderLength;
        }

        BitConverter.TryWriteBytes(joined.AsSpan(4, 4), joined.Length - 8);
        BitConverter.TryWriteBytes(joined.AsSpan(WaveTone.HeaderLength - 4, 4), samples);
        return joined;
    }

    /// <summary>One maker's sound: the maker's name, then its numbers in the maker's own order, the parts of a pair or a group joined by colons.</summary>
    private static byte[] MakeOne(string call)
    {
        var words = call.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var a = words.Skip(1).ToArray();
        switch (words[0])
        {
            case "Notes":
                return WaveTone.Notes(Number(a[0]), [.. a.Skip(1).Select(pair => (Numbers(pair, 2)[0], (int)Numbers(pair, 2)[1]))]);
            case "Pings":
                return WaveTone.Pings(Number(a[0]), Number(a[1]), [.. a.Skip(2).Select(group => { var n = Numbers(group, 4); return (n[0], n[1], n[2], n[3]); })]);
            case "Pop":
                Count(a, 5);
                return WaveTone.Pop(Number(a[0]), Number(a[1]), Number(a[2]), Number(a[3]), Number(a[4]));
            case "Tick":
                Count(a, 7);
                return WaveTone.Tick(Number(a[0]), Number(a[1]), Number(a[2]), Number(a[3]), (int)Number(a[4]), Number(a[5]), Number(a[6]));
            case "Knock":
                Count(a, 8);
                return WaveTone.Knock(Number(a[0]), Number(a[1]), Number(a[2]), Number(a[3]), Number(a[4]), Number(a[5]), Number(a[6]), (int)Number(a[7]));
            case "Flat":
                if (a.Length != 4 && !(a.Length == 5 && a[4] == "buzzy"))
                {
                    throw new FormatException("Flat takes peak, hertz, milliseconds, fade milliseconds and, for the buzzer's tone, the word buzzy.");
                }

                return WaveTone.Flat(Number(a[0]), Number(a[1]), (int)Number(a[2]), (int)Number(a[3]), a.Length == 5);
            case "Strikes":
                return WaveTone.Strikes(Number(a[0]), (int)Number(a[1]), Number(a[2]), [.. a.Skip(3).Select(Number)]);
            case "Swoops":
                Count(a, 5);
                return WaveTone.Swoops(Number(a[0]), Number(a[1]), Number(a[2]), (int)Number(a[3]), (int)Number(a[4]));
            default:
                throw new FormatException($"No maker \"{words[0]}\": Notes, Pings, Pop, Tick, Knock, Flat, Strikes or Swoops.");
        }
    }

    private static void Count(string[] numbers, int wanted)
    {
        if (numbers.Length != wanted)
        {
            throw new FormatException($"The maker takes {wanted} numbers and got {numbers.Length}.");
        }
    }

    private static double Number(string text) => double.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);

    private static double[] Numbers(string group, int wanted)
    {
        var parts = group.Split(':');
        if (parts.Length != wanted)
        {
            throw new FormatException($"\"{group}\" should be {wanted} numbers joined by colons.");
        }

        return [.. parts.Select(Number)];
    }

    [DllImport("winmm.dll", SetLastError = true)]
    private static extern bool PlaySound(byte[] sound, nint module, uint flags);
}
