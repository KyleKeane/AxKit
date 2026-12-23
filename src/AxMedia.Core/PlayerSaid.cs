using AxKit.Core;

namespace AxMedia.Core;

/// <summary>
/// What axMedia's window says of the player (SPEC.md AM-4, AM-6), each sentence made in one place beside the queue's
/// own (<see cref="PlayQueue.Information"/>, <see cref="PlayQueue.PlaceText"/>): the refusal with nothing playing,
/// the state with the position and the length for F7, the status bar and F8, and the words of an add, a play and a
/// file that cannot be played.
/// </summary>
public static class PlayerSaid
{
    /// <summary>The refusal of a command that needs a file playing or paused (F7, the seeks, Go to time, the moves in the queue).</summary>
    public const string NothingPlaying = "Nothing playing";

    /// <summary>The state's word: "Playing", "Paused", or "Opening" for a file still being opened.</summary>
    public static string State(PlayerState state) => state switch
    {
        PlayerState.Playing => "Playing",
        PlayerState.Paused => "Paused",
        _ => "Opening",
    };

    /// <summary>The position with the length, "0:12 of 3:40".</summary>
    public static string PositionOf(TimeSpan position, TimeSpan duration) => $"{MediaFiles.FormatTime(position)} of {MediaFiles.FormatTime(duration)}";

    /// <summary>F7 (AM-4.3): "Playing 03.mp3, 0:12 of 3:40, speed 1.25".</summary>
    public static string WhatIsPlaying(PlayerState state, string? name, TimeSpan position, TimeSpan duration, double speed) =>
        $"{State(state)} {name}, {PositionOf(position, duration)}, {MediaFiles.SpeedText(speed).ToLowerInvariant()}";

    /// <summary>The status bar's first part (AM-2.2): "Playing 03.mp3 0:12 / 3:40".</summary>
    public static string StatusState(PlayerState state, string? name, TimeSpan position, TimeSpan duration) =>
        $"{State(state)} {name} {MediaFiles.FormatTime(position)} / {MediaFiles.FormatTime(duration)}";

    /// <summary>What F8 adds to <see cref="PlayQueue.Information"/> for the file playing or paused: ", playing, 0:12 of 3:40".</summary>
    public static string InformationOfPlaying(PlayerState state, TimeSpan position, TimeSpan duration) =>
        $", {State(state).ToLowerInvariant()}, {PositionOf(position, duration)}";

    /// <summary>A file set playing (AM-4.1, AM-6): "Playing 03.mp3".</summary>
    public static string Playing(string? name) => $"Playing {name}";

    /// <summary>A file the player could not open or play (AM-4.1): "Cannot play 03.mp3: the reason".</summary>
    public static string CannotPlay(string? name, string reason) => $"Cannot play {name}: {reason}";

    /// <summary>Files appended to the queue (AM-3.2, AM-D3): "Added 3".</summary>
    public static string Added(int count) => $"Added {count}";
}
