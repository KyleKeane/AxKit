namespace AxKit.Core.Audio;

/// <summary>
/// The recorded voices axKit carries (docs/axStart/SPEC.md AS-4.4; the maintainer's ask of 2026-12-20, "can you just
/// play a synthesized speech wav file on those keypresses? i just want something to help us remember what will be
/// there and break my axhelp muscle memory"): Windows' own voice saying one short sentence, for a key whose work is
/// not built yet, since NVDA does not speak a program that is not in front. Each is a WAV file made once by
/// <c>tools/spoken-sound.ps1</c>, embedded by AxKit.Core.csproj, and given here in the one shape the sound devices
/// play (<see cref="CustomSounds.Convert"/>), so that a user's own file of the same name replaces it as any sound's
/// does (AX-7.12). Tested in <c>SpokenSoundsTests</c>.
/// </summary>
public static class SpokenSounds
{
    /// <summary>The sound's name: its file in src/AxKit.Core/Audio/Spoken and in the user's sounds folder, without ".wav".</summary>
    public const string AddTaskSoonName = "add-task-soon";

    /// <summary>The sound's name: its file in src/AxKit.Core/Audio/Spoken and in the user's sounds folder, without ".wav".</summary>
    public const string AutomationSoonName = "automation-soon";

    /// <summary>"This will soon add a task": Ctrl+Shift+Period, the key of adding a task from anywhere.</summary>
    public static byte[] AddTaskSoon() => Read(AddTaskSoonName);

    /// <summary>"This will soon run an automation": Ctrl+Shift+Slash, the key of running an automation from anywhere.</summary>
    public static byte[] AutomationSoon() => Read(AutomationSoonName);

    /// <summary>The embedded recording <paramref name="name"/> in the devices' shape; a recording that is missing or does not read is a build's fault, thrown.</summary>
    public static byte[] Read(string name)
    {
        using var stream = typeof(SpokenSounds).Assembly.GetManifestResourceStream($"Spoken.{name}.wav")
            ?? throw new InvalidOperationException($"The recording {name}.wav is not in the program");
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        return CustomSounds.Convert(memory.ToArray(), out var problem)
            ?? throw new InvalidDataException($"The recording {name}.wav does not read: {problem}");
    }
}
