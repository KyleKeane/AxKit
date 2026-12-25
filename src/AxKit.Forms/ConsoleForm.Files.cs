using System.Text;
using AxKit.Core;
using AxKit.Core.Pty;
using AxKit.Core.Transcript;

namespace AxKit.Forms;

public abstract partial class ConsoleForm
{
    // ---- export, recording (axChatCloud FR-3.8, FR-13.3; axTerminal AT-4.7, AT-8.2); find is the conversation window's (ConversationForm) ----

    private StreamRecorder? _recorder;

    /// <summary>
    /// The transcript as the reader sees it (hidden rows left out, the reading break the view adds left out) to a
    /// UTF-8 file chosen in the Windows save dialog: <paramref name="what"/> names it in the log and the error ("the
    /// conversation"), the rest is the dialog's title, filter, proposed name, extension and folder.
    /// </summary>
    protected void Export(string what, string title, string filter, string fileName, string extension, string folder)
    {
        using var dialog = new SaveFileDialog
        {
            Title = title,
            Filter = filter,
            FileName = fileName,
            AddExtension = true,
            DefaultExt = extension,
            InitialDirectory = folder,
        };
        if (ShowSystemDialog(dialog) != DialogResult.OK)
        {
            return;
        }

        try
        {
            ToolDoor.WriteFile(dialog.FileName);
            File.WriteAllText(dialog.FileName, TranscriptMirror.Render(Model.Lines), new UTF8Encoding(false)); // Data written, saved-as-text: the transcript saved where the user chose.
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Fail($"The {what} could not be exported: {ex.Message}");
            return;
        }

        Log.Info($"The {what} was exported to {LogNames.File(dialog.FileName)}");
        Announce("Exported", true);
    }

    /// <summary>Options → Developer → Record raw stream: the console stream to a .vt file in the PtyCapture format, for a fixture; the same item stops it.</summary>
    private void ToggleRecording()
    {
        if (_recorder is not null)
        {
            StopRecording(announce: true);
            return;
        }

        var (title, filter, extension) = RecordingFile;
        using var dialog = new SaveFileDialog
        {
            Title = title,
            Filter = filter,
            FileName = StreamRecorder.OfferedName(AppName, extension, DateTime.Now),
            AddExtension = true,
            DefaultExt = extension,
            // A recording holds everything on screen, account details and paths included: outside the project (axChatCloud
            // D34), and in the local profile rather than Documents, which OneDrive often syncs.
            InitialDirectory = RecordingsFolder(),
        };
        if (ShowSystemDialog(dialog) == DialogResult.OK)
        {
            StartRecording(dialog.FileName);
        }
    }

    /// <summary>
    /// The save dialog's title, filter and extension for a recording: the console's bytes as a <c>.vt</c> file. A window
    /// that is fed otherwise names its own (axChatCloud over Claude Code's stream: its lines, a <c>.jsonl</c> file).
    /// </summary>
    protected virtual (string Title, string Filter, string Extension) RecordingFile =>
        ("Record the raw console stream", "Console recording (*.vt)|*.vt|All files (*.*)|*.*", "vt");

    /// <summary>A recording runs: what a window fed otherwise asks before it makes the bytes to <see cref="Record"/>.</summary>
    protected bool Recording => _recorder is not null;

    /// <summary>
    /// What a window fed otherwise than by the pseudo console records, as it came, on the thread that read it: the
    /// same file, index and folder as the console's bytes. Nothing while no recording runs. A write that fails (a
    /// full disk, a locked file) never leaves here, as the console's own read loop never lets it out: the recording
    /// stops and the window says so. Let out to the caller's thread, it would end the reading of the program's output
    /// without a word.
    /// </summary>
    protected void Record(ReadOnlySpan<byte> data)
    {
        try
        {
            _recorder?.Write(data);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Post(() => RecordingFailed(ex.Message));
        }
    }

    /// <summary><see cref="AppPaths.RecordingsFolder"/>, %LOCALAPPDATA%\AxKit\recordings (a test run's own in a run), made when first asked for.</summary>
    private static string RecordingsFolder()
    {
        var folder = AppPaths.RecordingsFolder;
        // axKit's own folder in its local folder (ToolDoor.SkipsOwnFile).
        if (!ToolDoor.SkipsOwnFile(folder))
        {
            Directory.CreateDirectory(folder); // Data written, recordings: the folder of recordings.
        }

        return folder;
    }

    /// <summary>Records the raw stream to <paramref name="path"/> from now (the menu, or axChatCloud's --record).</summary>
    protected void StartRecording(string path)
    {
        try
        {
            _recorder = new StreamRecorder(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Fail("The recording could not be started: " + ex.Message);
            return;
        }

        RecordItem.Text = "Stop &recording";
        Log.Info("Recording raw stream to " + LogNames.File(path));
        Model.AddSystemLine("Recording to " + path);
        Announce("Recording started", false);
    }

    private void StopRecording(bool announce)
    {
        var recorder = _recorder;
        if (recorder is null)
        {
            return;
        }

        _recorder = null;
        recorder.Dispose();
        RecordItem.Text = RecordItemText;
        Log.Info($"Recording stopped: {recorder.Length} bytes in {LogNames.File(recorder.Path)}");
        if (announce)
        {
            Model.AddSystemLine($"Recording stopped: {recorder.Length} bytes in {recorder.Path}");
            Announce("Recording stopped", false);
        }
    }

    /// <summary>The recording file could not be written (reported from the reader thread): stop recording and say so.</summary>
    private void RecordingFailed(string reason)
    {
        if (_recorder is null)
        {
            return;
        }

        StopRecording(announce: false);
        Log.Error("Recording failed: " + reason);
        Model.AddSystemLine("Recording stopped, the file could not be written: " + reason);
        Announce("Recording stopped", false);
    }
}
