using AxKit.Core.Audio;

namespace AxKit.Tests;

/// <summary>
/// The recorded voices axKit carries (docs/axStart/SPEC.md AS-4.4, <see cref="SpokenSounds"/>): each recording is in the
/// program, reads, and comes out in the one shape the sound devices play, with a length a short sentence has; a user's
/// file of the same name replaces it, so each name is one of the custom sounds' names (AX-7.12).
/// </summary>
public sealed class SpokenSoundsTests
{
    [Theory]
    [InlineData(SpokenSounds.AutomationSoonName)]
    public void Each_recording_reads_in_the_devices_shape(string name)
    {
        var wav = SpokenSounds.Read(name);
        // The bundle's header: 16-bit mono PCM at WaveTone's rate.
        Assert.Equal(1, BitConverter.ToInt16(wav, 20));
        Assert.Equal(1, BitConverter.ToInt16(wav, 22));
        Assert.Equal(WaveTone.SampleRate, BitConverter.ToInt32(wav, 24));
        Assert.Equal(16, BitConverter.ToInt16(wav, 34));
        // A short sentence: more than half a second, less than five.
        var seconds = (wav.Length - WaveTone.HeaderLength) / 2.0 / WaveTone.SampleRate;
        Assert.InRange(seconds, 0.5, 5);
        // Not silence.
        var loudest = Enumerable.Range(0, (wav.Length - WaveTone.HeaderLength) / 2).Max(i => Math.Abs((int)BitConverter.ToInt16(wav, WaveTone.HeaderLength + i * 2)));
        Assert.True(loudest > 1000, $"The recording {name} is nearly silent");
    }

    [Fact]
    public void The_recording_is_the_one_the_method_gives()
    {
        Assert.Equal(SpokenSounds.Read(SpokenSounds.AutomationSoonName), SpokenSounds.AutomationSoon());
    }

    [Fact]
    public void A_recording_that_is_not_in_the_program_is_a_fault()
    {
        Assert.Throws<InvalidOperationException>(() => SpokenSounds.Read("no-such-recording"));
    }

    /// <summary>The voice of adding a task went when Ctrl+Shift+Period got its work (axTask's SPEC TK-10): neither the recording nor its custom sound's name is left.</summary>
    [Fact]
    public void The_voice_of_adding_a_task_is_gone()
    {
        Assert.Throws<InvalidOperationException>(() => SpokenSounds.Read("add-task-soon"));
        Assert.DoesNotContain(CustomSounds.Names, entry => entry.Name == "add-task-soon");
    }

    [Fact]
    public void Each_name_is_a_custom_sounds_name()
    {
        Assert.Contains(CustomSounds.Names, entry => entry.Name == SpokenSounds.AutomationSoonName);
    }
}
