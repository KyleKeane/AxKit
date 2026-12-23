using AxKit.Core;
using AxKit.Core.Events;
using AxKit.Forms;
using AxMedia.Core;

namespace AxMedia;

/// <summary>axMedia's window, playing (AM-4): the engine started on the queue's file, the transport, the position and the engine's events.</summary>
public sealed partial class MediaForm
{
    // ---- playing (AM-4) ----

    /// <summary>The engine, made on first use with the video area's handle and the remembered speed.</summary>
    private MediaPlayer Player()
    {
        if (_player is null)
        {
            _player = new MediaPlayer(_video.Handle, action =>
            {
                if (!IsDisposed)
                {
                    BeginInvoke(action);
                }
            });
            _player.Started += OnStarted;
            _player.Ended += OnEnded;
            _player.Failed += OnFailed;
            _player.SetRate(_settings.Speed);
        }

        return _player;
    }

    /// <summary>Opens the file at the queue's index; a file that cannot be opened is said and the next one is tried (AM-4.1).</summary>
    private void PlayCurrent(bool prompted)
    {
        if (_queue.PlayingPath is not { } path)
        {
            return;
        }

        _prompted = prompted;
        var name = _queue.PlayingName ?? string.Empty;
        try
        {
            Player().Play(path);
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or System.Runtime.InteropServices.COMException)
        {
            // The exception's type and Windows' reason (MediaPlayer's message, made from the HRESULT alone), never
            // the exception whole: the log holds no names of files (AM-7.2).
            Log.Error($"The file could not be played ({ex.GetType().Name}: {ex.Message})");
            Announce(PlayerSaid.CannotPlay(name, ex.Message), true);
            MoveOn();
            return;
        }

        UpdateTitle();
        UpdateStatusBar();
    }

    private void OnStarted()
    {
        FitVideo();
        _clock.Start();
        UpdateTitle();
        UpdateStatusBar();
        FillList();
        if (_prompted)
        {
            Announce(PlayerSaid.Playing(_queue.PlayingName), true);
        }
        else if (_settings.SayEachFile)
        {
            // The one unprompted announcement (G5): the next file of the queue the user set playing.
            Announce(PlayerSaid.Playing(_queue.PlayingName), false);
        }
    }

    /// <summary>The file ended (AM-3.3): the next file of the queue, or "End of queue" with the done chime.</summary>
    private void OnEnded() => MoveOn();

    private void OnFailed(string reason)
    {
        Log.Error($"The player failed: {reason}");
        Announce(PlayerSaid.CannotPlay(_queue.PlayingName, reason), true);
        MoveOn();
    }

    private void MoveOn()
    {
        if (_queue.MoveOn())
        {
            PlayCurrent(prompted: false);
            return;
        }

        StopPlayback();
        EventDoor.Raise(EventKind.TurnDone);
        Announce("End of queue", false);
    }

    /// <summary>Playing stopped (the end of the queue, Clear queue, the playing file taken out): the clock, the engine, the video area, the title, the status bar and the list's mark.</summary>
    private void StopPlayback()
    {
        _clock.Stop();
        _player?.Stop();
        FitVideo();
        UpdateTitle();
        UpdateStatusBar();
        FillList();
    }

    /// <summary>
    /// Ctrl+Enter anywhere, Actions → Play, pause or resume (AM-4.3): what plays is paused, what is paused goes
    /// on, and with nothing playing the file you are on plays (the maintainer, 2026-11-22: "axMedia should also
    /// use ctrl+enter to play, pause, or resume; presently it did not play even though there were files in the
    /// queue"). An empty queue says so; a file that is being opened is left to open.
    /// </summary>
    private void PlayPauseResume()
    {
        switch (_player?.State)
        {
            case PlayerState.Playing:
                _player.Pause();
                _clock.Stop();
                UpdateStatusBar();
                Announce($"Paused at {MediaFiles.FormatTime(_player.Position)}", true);
                break;
            case PlayerState.Paused:
                _player.Resume();
                _clock.Start();
                UpdateStatusBar();
                Announce("Playing", true);
                break;
            case PlayerState.Opening:
                break;
            default:
                // The file you are on; the first of the queue when you are on no file's row (a filter nothing passes).
                if (!_queue.Select(QueueIndex() >= 0 ? QueueIndex() : 0))
                {
                    // Refused, as every command with nothing to act on in the list windows (bundle AX-7.3c).
                    Refuse(PlayQueue.EmptyText);
                    break;
                }

                PlayCurrent(prompted: true);
                break;
        }
    }

    /// <summary>Ctrl+Right and Ctrl+Left: <paramref name="seconds"/> forward or back, the position reached said (the file's end at most, AM-4.3).</summary>
    private void Seek(int seconds)
    {
        if (PlayingPlayer() is not { } player)
        {
            return;
        }

        var reached = player.Seek(player.Position + TimeSpan.FromSeconds(seconds));
        UpdateStatusBar();
        Announce(MediaFiles.FormatTime(reached), true);
    }

    /// <summary>Ctrl+Shift+Right and Ctrl+Shift+Left: the next or the previous file of the queue; "First file" and "End of queue" at the ends.</summary>
    private void MoveInQueue(int direction)
    {
        // Not the guard of a file playing (PlayingPlayer): after End of queue, or while a file opens, the queue's
        // index still names a file, and the moves go on from it.
        if (_queue.Playing < 0 || _player is null)
        {
            Refuse(PlayerSaid.NothingPlaying);
            return;
        }

        var index = _queue.Playing + direction;
        if (index < 0)
        {
            Announce("First file", true);
            return;
        }

        if (index >= _queue.Count)
        {
            Announce("End of queue", true);
            return;
        }

        _queue.Select(index);
        PlayCurrent(prompted: true);
    }

    /// <summary>Play → Faster, Slower, Normal speed: the rate for this file and the next ones, kept in the settings (AM-4.3).</summary>
    private void ChangeSpeed(double speed)
    {
        bool accepted;
        try
        {
            accepted = Player().SetRate(speed);
        }
        catch (InvalidOperationException ex)
        {
            // The engine could not be made (AM-4.2): a notice, not a crash.
            Log.Error($"The media player could not be created ({ex.GetType().Name}: {ex.Message})");
            Fail(ex.Message);
            return;
        }

        if (!accepted)
        {
            Announce($"{MediaFiles.SpeedText(speed)} is not supported here", true);
            return;
        }

        ChangeSettings<MediaSettings>(settings => settings.Speed = speed);
        UpdateStatusBar();
        Announce(MediaFiles.SpeedText(speed), true);
    }

    /// <summary>Play → Go to time… (F12): a time in a notice, "12:40" when it is done.</summary>
    private void GoToTime()
    {
        if (PlayingPlayer() is null)
        {
            return;
        }

        // A text that is no time keeps the notice for another try.
        AskText("Go to time", "Minutes and seconds, 12:40; with hours, 1:02:10; or seconds alone, 750.", "Time:", "Time", string.Empty, "&Go", typed =>
        {
            if (_player is { } player && MediaFiles.ParseTime(typed) is { } time)
            {
                var reached = player.Seek(time);
                UpdateStatusBar();
                Announce(MediaFiles.FormatTime(reached), true);
            }
        }, refused: typed => MediaFiles.ParseTime(typed) is null ? "Not a time" : null, emptyMessage: "Type a time", byUser: true);
    }

    /// <summary>F7: what plays, where it is and how fast; "Nothing playing" otherwise.</summary>
    private void SayWhatIsPlaying()
    {
        if (PlayingPlayer() is { } player)
        {
            Announce(PlayerSaid.WhatIsPlaying(player.State, _queue.PlayingName, player.Position, player.Duration, Speed), true);
        }
    }

    /// <summary>The player while a file plays or is paused; null, and refused with "Nothing playing", otherwise (the guard of F7, the seeks and Go to time, as <see cref="CurrentFile"/> is a file's).</summary>
    private MediaPlayer? PlayingPlayer()
    {
        if (_player is { State: PlayerState.Playing or PlayerState.Paused } player)
        {
            return player;
        }

        Refuse(PlayerSaid.NothingPlaying);
        return null;
    }

    /// <summary>The title (AM-2.3): "<name>, axMedia, <full path>" while a file plays or is paused, "axMedia" otherwise; the Window menu names the window by it.</summary>
    private void UpdateTitle()
    {
        // From the first file on, the title is the file playing, not the start's.
        _startTitle = null;
        SetTitle(TitleNow());
    }

    /// <summary>What the title names now: the file playing or paused, the start's file before anything has played, nothing otherwise.</summary>
    private Opened? TitleNow() => PlayerActive && _queue.PlayingPath is { } path ? Opened.At(path) : _startTitle;

    /// <summary>The status bar (AM-2.2): the state, the file and the time on the left while something plays; the place and the speed on the right.</summary>
    private void UpdateStatusBar()
    {
        SetPlace(PlaceNow());
        ShowStatus();
    }

    /// <summary>The status bar's first part, in place of the level's name (the item window's StatusState): "Playing 03.mp3 0:12 / 3:40" while something plays, nothing otherwise; ", 3 selected" follows it.</summary>
    protected override string? StatusState
    {
        get
        {
            if (!PlayerActive || _player is not { } player)
            {
                return string.Empty;
            }

            return PlayerSaid.StatusState(player.State, _queue.PlayingName, player.Position, player.Duration);
        }
    }

    /// <summary>The status bar's second part: "3 of 12, speed 1.25" while something plays, nothing otherwise.</summary>
    private string PlaceNow() => PlayerActive ? _queue.PlaceText(Speed) : string.Empty;

    /// <summary>The video area (AM-2.4): two fifths of the window while a video plays or is paused, hidden otherwise.</summary>
    private void FitVideo()
    {
        var show = !NoticeOpen && _player is { HasVideo: true, State: PlayerState.Playing or PlayerState.Paused or PlayerState.Opening };
        _video.Height = show ? Math.Max(60, ClientSize.Height * 2 / 5) : 0;
        _video.Visible = show;
        _player?.UpdateVideo();
    }

    private void StopPlayer()
    {
        _clock.Stop();
        if (_player is { } player)
        {
            _player = null;
            player.Dispose();
        }
    }
}
