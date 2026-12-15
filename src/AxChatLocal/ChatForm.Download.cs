using AxChatLocal.Core;
using AxKit.Core;
using AxKit.Core.Events;
using AxKit.Forms;

namespace AxChatLocal;

/// <summary>
/// The page of llama.cpp's Download the model (SPEC.md CH-10.4a): one pinned model file from its maker's page on Hugging
/// Face, pressed by the user alone, asked every time, into the page's model folder or, with none, Documents\axKit\Models.
/// The rules of the request, the check and every word are <see cref="ModelDownload"/>'s; the window asks, shows the
/// progress, says the end and brings the page back.
/// </summary>
public sealed partial class ChatForm
{
    /// <summary>The download that runs, off the window's thread; null or done while none does. The window's close waits for it a moment (<see cref="OnFormClosed"/>).</summary>
    private Task<DownloadResult>? _download;

    /// <summary>
    /// The page's Download the model (CH-10.4a): the folder of the page's field, judged without the disk and then found
    /// on it off the window's thread, or with an empty field <see cref="ModelDownload.DefaultFolder"/>; then the page
    /// closes, with what was typed kept, for the question.
    /// </summary>
    private void DownloadModel(FormControls controls, AxKitTextBox folderField, Func<KeptConnection> typed, PageMode mode, string? failure)
    {
        if (_download is { IsCompleted: false })
        {
            Refuse(DownloadRunsWords);
            return;
        }

        var empty = LlamaServer.TypedPath(folderField.Text).Length == 0;
        if (!empty && LlamaServer.FolderTypedProblem(folderField.Text) is { } typedProblem)
        {
            Refuse(typedProblem);
            folderField.Select();
            return;
        }

        var folder = empty ? ModelDownload.DefaultFolder(AppPaths.UserFolder) : LlamaServer.SavedPath(folderField.Text);
        Do(async () =>
        {
            // The page's own words for a missing folder; the default folder is made after the yes, said by the question.
            var (problem, makes) = await Task.Run(() => empty ? ((string?)null, !Directory.Exists(folder)) : (LlamaServer.FolderProblem(folder), false));
            // The page left meanwhile: nothing is asked over another view.
            if (IsDisposed || !NoticeOpen || !ReferenceEquals(Overlay.Shown?.Custom, controls))
            {
                return;
            }

            if (problem is not null)
            {
                Refuse(problem);
                folderField.Select();
                return;
            }

            var values = typed();
            CloseNotice(() => AskDownload(values, mode, failure, folder, empty, makes));
        });
    }

    /// <summary>The words when a second download is asked for while one runs.</summary>
    private const string DownloadRunsWords = "The model is being downloaded already";

    /// <summary>
    /// The question before the download (CH-10.4a), every time: its words say what, from where, how, where to, the
    /// licence and the check; its cancelling answer, Not now, comes first and is Enter's, and brings the page back as it
    /// was typed, on the button. Download starts it.
    /// </summary>
    private void AskDownload(KeptConnection values, PageMode mode, string? failure, string folder, bool makeFolder, bool makes)
    {
        var pin = ModelDownload.Ministral;
        ShowNotice(new Notice(ModelDownload.QuestionTitle(pin), ModelDownload.QuestionText(pin, folder, makes),
        [
            new OverlayChoice("&Not now", () => BackFromDownload(values, mode, failure, EventKind.Cancelled, ModelDownload.NotNowWords), IsDefault: true, IsCancel: true),
            new OverlayChoice("&Download", () => StartDownload(values, mode, failure, folder, makeFolder)),
        ])
        {
            // Every notice of this window gives its fixed words to the recent actions (Notice.Recorded).
            Recorded = "Download the model?",
        });
    }

    /// <summary>
    /// The download itself (CH-10.4a): a notice with the progress bar NVDA reports by its own settings and Cancel, which
    /// stops it at once and keeps what came; the loop off the window's thread, its progress marshalled to it; once all
    /// of it came, the notice's text says it is being checked; then the end (<see cref="DownloadEnded"/>). The window's
    /// close stops it the same way.
    /// </summary>
    private void StartDownload(KeptConnection values, PageMode mode, string? failure, string folder, bool makeFolder)
    {
        if (_download is { IsCompleted: false })
        {
            Refuse(DownloadRunsWords);
            return;
        }

        var pin = ModelDownload.Ministral;
        var cancel = CancellationTokenSource.CreateLinkedTokenSource(_closing.Token);
        var ended = false;
        var progress = new Notice(ModelDownload.ComingTitle(pin), ModelDownload.ComingText(pin, folder),
        [
            new OverlayChoice("&Cancel", () =>
            {
                if (!ended)
                {
                    cancel.Cancel();
                }
            }, IsDefault: true, IsCancel: true, StaysOpen: true),
        ])
        {
            Progress = true,
            Recorded = "Downloading the model",
            // Covered by another notice, it comes back when that one is answered, unless the download ended meanwhile.
            StillWanted = () => !ended,
        };
        ShowNotice(progress);
        // The notice as it shows now: the check's text replaces it with a copy, which is then the one to look for.
        Notice? mine = Overlay.Shown;
        var checking = false;
        var reports = new Progress<DownloadProgress>(step =>
        {
            if (IsDisposed || !NoticeOpen)
            {
                return;
            }

            // Covered by another notice: its bar goes on standing where the download stands, for when it comes back.
            if (ReferenceEquals(Overlay.Covered, mine))
            {
                Overlay.SetProgress(step.Percent);
                return;
            }

            if (!ReferenceEquals(Overlay.Shown, mine))
            {
                return;
            }

            Overlay.SetProgress(step.Percent);
            if (step.Checking && !checking)
            {
                checking = true;
                Overlay.SetBody(ModelDownload.CheckingText(pin));
                mine = Overlay.Shown;
                Announce(EventKind.Busy, ModelDownload.CheckingWords, false);
            }
        });
        Log.Info(ModelDownload.StartedLogWords);
        var http = AxKitHttp.ForModelDownload;
        var running = Task.Run(() => ModelDownload.RunAsync(http, pin, folder, makeFolder, reports, cancel.Token, ModelDownload.QuietTime));
        _download = running;
        Do(async () =>
        {
            DownloadResult result;
            try
            {
                result = await running;
            }
            finally
            {
                ended = true;
                cancel.Dispose();
            }

            // CH-7.4: fixed words, and the host of a refused redirect alone.
            Log.Info(ModelDownload.LogWords(result));
            if (!IsDisposed)
            {
                DownloadEnded(result, mine, values, mode, failure, folder);
            }
        });
    }

    /// <summary>
    /// A download's end (CH-10.4a), one message each, from <see cref="ModelDownload.Words"/>: downloaded, already there
    /// or stopped, the page back on the button with the folder in its field and the words said; a failure in a notice,
    /// whose Close brings the page back as it was typed. While the user is in another notice, the words are said alone.
    /// </summary>
    private void DownloadEnded(DownloadResult result, Notice? mine, KeptConnection values, PageMode mode, string? failure, string folder)
    {
        var pin = ModelDownload.Ministral;
        var words = ModelDownload.Words(result, pin, folder);
        var good = result.End is DownloadEnd.Downloaded or DownloadEnd.AlreadyThere;
        var kind = good ? EventKind.Done : result.End == DownloadEnd.Stopped ? EventKind.Cancelled : EventKind.Failed;
        if (NoticeOpen && !ReferenceEquals(Overlay.Shown, mine))
        {
            Announce(kind, words, true);
            return;
        }

        if (good || result.End == DownloadEnd.Stopped)
        {
            // The model's folder, or the partial file's, is the page's folder from now on.
            var shown = values.Duplicate();
            shown.ModelsFolder = folder;
            BackFromDownload(shown, mode, failure, kind, words);
            return;
        }

        ShowNotice(new Notice(ModelDownload.FailedTitle(pin), words,
            [OverlayChoice.Close with { Action = () => ShowLlamaPage(values, mode, failure, backFromDownload: true) }]).ByItself() with { Kind = EventKind.Failed, Recorded = "The model not downloaded" });
    }

    /// <summary>The page of llama.cpp again on Download the model, its words said after the form's own, never over them.</summary>
    private void BackFromDownload(KeptConnection values, PageMode mode, string? failure, EventKind kind, string words)
    {
        ShowLlamaPage(values, mode, failure, backFromDownload: true);
        BeginInvoke(() => Announce(kind, words, false));
    }
}
