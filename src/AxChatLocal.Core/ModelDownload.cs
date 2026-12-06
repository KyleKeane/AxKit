using System.Globalization;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using AxKit.Core;

namespace AxChatLocal.Core;

/// <summary>
/// The one model axChatLocal offers to download (SPEC.md CH-10.4a), pinned: its title, its maker, its page, the
/// repository, the commit and the file on Hugging Face, the file's exact length and SHA-256, its licence and the
/// sentence its maker's page adds. The real one is <see cref="ModelDownload.Ministral"/>; a test hands a pin of its own.
/// </summary>
public sealed record ModelPin(string Title, string Maker, string Page, string Repository, string Commit, string File, long Length, string Sha256, string Licence, string LicenceSentence)
{
    /// <summary>The address of the first request: <c>https://huggingface.co/&lt;repository&gt;/resolve/&lt;commit&gt;/&lt;file&gt;</c>.</summary>
    public Uri Address => new($"https://{ModelDownload.FirstHost}/{Repository}/resolve/{Commit}/{File}");
}

/// <summary>How a download ended: one of these, each with its words in <see cref="ModelDownload.Words"/>.</summary>
public enum DownloadEnd
{
    /// <summary>All of the file came, matched the pin and was given its name.</summary>
    Downloaded,

    /// <summary>The file of the model's name was in the folder already and matched the pin: nothing was asked.</summary>
    AlreadyThere,

    /// <summary>The user's Cancel, or the window's close: what came is kept.</summary>
    Stopped,

    /// <summary>A file of the model's name is in the folder and is not the one axKit offers: nothing asked or changed.</summary>
    ForeignFile,

    /// <summary>The folder is not there or not on a drive of this computer (the page's own words in the detail).</summary>
    FolderProblem,

    /// <summary>The drive has not the room for what is still to come (how much is missing in the detail).</summary>
    NoRoom,

    /// <summary>A redirect to an address the rule does not take (its host alone in the detail).</summary>
    RedirectRefused,

    /// <summary>More than <see cref="ModelDownload.MostRedirects"/> redirects.</summary>
    TooManyRedirects,

    /// <summary>An answer that is not the file (its status and host in the detail).</summary>
    Status,

    /// <summary>An answer that says another length or another part than the pin's, refused before a byte was written.</summary>
    LengthRefused,

    /// <summary>More bytes came than the file has: the partial file is deleted.</summary>
    TooLong,

    /// <summary>All of it came and does not match the pin: the partial file is deleted.</summary>
    ChecksumWrong,

    /// <summary>No byte for <see cref="ModelDownload.QuietTime"/>: what came is kept.</summary>
    Quiet,

    /// <summary>The answer ended before the file did: what came is kept.</summary>
    BrokeOff,

    /// <summary>The host could not be reached (its name in the detail).</summary>
    NotReached,

    /// <summary>A file of the folder could not be written, read, renamed or deleted (Windows' words in the detail).</summary>
    DiskProblem,

    /// <summary>A run through axKit Tools the user was not asked about: the door's words in the detail.</summary>
    DoorClosed,
}

/// <summary>A download's end, with the detail its words need (a host, a status, a size, Windows' words), never an address with its query.</summary>
public sealed record DownloadResult(DownloadEnd End, string Detail = "");

/// <summary>How far a download is: the percentage of the file on the disk, and whether all of it came and it is being checked.</summary>
public sealed record DownloadProgress(int Percent, bool Checking);

/// <summary>What the judgement of an answer reads: its status, its Content-Length and its Content-Range, each null when the answer says none.</summary>
public sealed record DownloadAnswer(int Status, long? Length, string? RangeUnit, long? RangeFrom, long? RangeTo, long? RangeTotal);

/// <summary>
/// axChatLocal's download of the model (SPEC.md CH-10.4a): the fourth place where axKit's own code reaches the
/// network, the one that is neither GitHub nor a server the user named. Pure: the pin, the rule of the redirects, the
/// plan of a request (a range or none), the judgement of an answer's status and lengths, and every word the user hears
/// of it. Beside them the loop that asks and writes (<see cref="RunAsync"/>), which takes the HTTP client and the folder
/// as parameters (the window hands <c>AxKitHttp.ForModelDownload</c>, a test a stand-in handler) and runs off the
/// window's thread. Nothing here logs: the window logs <see cref="LogWords"/>, fixed words and a host at most.
/// </summary>
public static class ModelDownload
{
    /// <summary>The host of the first request, exactly.</summary>
    public const string FirstHost = "huggingface.co";

    /// <summary>The ending of the file's name while it comes, in the same folder: llama-server lists <c>*.gguf</c> alone, so it never takes a file that has not been checked.</summary>
    public const string PartialSuffix = ".partial";

    /// <summary>The most redirects followed for one request.</summary>
    public const int MostRedirects = 5;

    /// <summary>How long a download waits for a byte before it ends as a failure, what came kept.</summary>
    public static readonly TimeSpan QuietTime = TimeSpan.FromSeconds(60);

    /// <summary>The model: Ministral 3 3B, by Mistral AI, its file of the commit read from the maker's repository on Hugging Face.</summary>
    public static readonly ModelPin Ministral = new(
        "Ministral 3 3B",
        "Mistral AI",
        "https://huggingface.co/mistralai/Ministral-3-3B-Instruct-2512-GGUF",
        "mistralai/Ministral-3-3B-Instruct-2512-GGUF",
        "eb599d408350ea2bb60452cb86be7c7b2fc28227",
        "Ministral-3-3B-Instruct-2512-Q4_K_M.gguf",
        2_147_023_008,
        "9ed150d4367e68df0ac8e1540f6ddc65b42d0ee26378329d1ecbca60f93fc5f8",
        "Apache 2.0",
        "the model must not be used to violate a third party's rights");

    /// <summary>The folder the download goes into when the page names no model folder: <c>Models</c> in the bundle's folder of the user's content (<c>Documents\axKit</c>, bundle AX-5.11).</summary>
    public static string DefaultFolder(string userFolder) => Path.Combine(userFolder, "Models");

    // ---- the rule of the request ----

    /// <summary>
    /// Whether an address may be asked: https, the default port, no user information, and a host that is
    /// <c>huggingface.co</c> or ends with <c>.huggingface.co</c>, or is <c>hf.co</c> or ends with <c>.hf.co</c>, compared
    /// as .NET gives it, in small letters and in its IDN form; never an IP address.
    /// </summary>
    public static bool Taken(Uri address)
    {
        if (!address.IsAbsoluteUri || address.Scheme != Uri.UriSchemeHttps || !address.IsDefaultPort || address.UserInfo.Length > 0
            || address.HostNameType != UriHostNameType.Dns)
        {
            return false;
        }

        var host = address.IdnHost.ToLowerInvariant();
        return host == "huggingface.co" || host.EndsWith(".huggingface.co", StringComparison.Ordinal)
            || host == "hf.co" || host.EndsWith(".hf.co", StringComparison.Ordinal);
    }

    /// <summary>Whether a status is a redirect the download follows by hand when it says where to (a Location).</summary>
    public static bool IsRedirect(int status) => status is 301 or 302 or 303 or 307 or 308;

    /// <summary>
    /// Where a redirect sends the download from <paramref name="current"/>, after <paramref name="followed"/> redirects:
    /// the next address, or the end: more than <see cref="MostRedirects"/>, or an address <see cref="Taken"/> refuses,
    /// named by its host alone (a delivery address carries a signed query).
    /// </summary>
    public static (Uri? Next, DownloadResult? Refused) Redirect(Uri current, Uri location, int followed)
    {
        if (followed >= MostRedirects)
        {
            return (null, new DownloadResult(DownloadEnd.TooManyRedirects));
        }

        var next = location.IsAbsoluteUri ? location : new Uri(current, location);
        return Taken(next) ? (next, null) : (null, new DownloadResult(DownloadEnd.RedirectRefused, HostOf(next)));
    }

    /// <summary>The host of an address for the words and the log, alone; "an address without a host" for none.</summary>
    public static string HostOf(Uri address) =>
        address.IsAbsoluteUri && address.IdnHost.Length > 0 ? address.IdnHost.ToLowerInvariant() : "an address without a host";

    /// <summary>The plan of a request: the first byte to ask for (<c>Range: bytes=&lt;it&gt;-</c>) when a partial file shorter than the file is there; null asks for the whole file.</summary>
    public static long? RangeFrom(long had, long length) => had > 0 && had < length ? had : null;

    /// <summary>
    /// The judgement of an answer that is no redirect: whether its bytes go after the <paramref name="had"/> bytes of the
    /// partial file, or start it again from nothing (the partial truncated), or why the download ends. With a range asked,
    /// only 206 with <c>Content-Range: bytes &lt;had&gt;-&lt;length - 1&gt;/&lt;length&gt;</c> goes on (its Content-Length,
    /// when said, the rest exactly), and a 200 starts again; without, a 200 alone. A 200 must say the file's whole length.
    /// Anything else ends it before a byte is written.
    /// </summary>
    public static (bool FromStart, DownloadResult? Failure) Judge(DownloadAnswer answer, long had, long length, string host)
    {
        var ranged = RangeFrom(had, length) is not null;
        if (answer.Status == 200)
        {
            return answer.Length == length ? (true, null) : (false, new DownloadResult(DownloadEnd.LengthRefused, host));
        }

        if (answer.Status == 206 && ranged)
        {
            var range = answer.RangeUnit == "bytes" && answer.RangeFrom == had && answer.RangeTo == length - 1 && answer.RangeTotal == length;
            var rest = answer.Length is null || answer.Length == length - had;
            return range && rest ? (false, null) : (false, new DownloadResult(DownloadEnd.LengthRefused, host));
        }

        return (false, new DownloadResult(DownloadEnd.Status, $"{host} answered {answer.Status}"));
    }

    /// <summary>What is missing on the drive for <paramref name="toCome"/> bytes with <paramref name="free"/> free, or null when there is room.</summary>
    public static DownloadResult? RoomProblem(long free, long toCome) =>
        free >= toCome ? null : new DownloadResult(DownloadEnd.NoRoom, Size(toCome - free));

    /// <summary>A size in words: "2.1 GB", "45 MB", "300 bytes".</summary>
    public static string Size(long bytes) =>
        bytes >= 1_000_000_000 ? (bytes / 1_000_000_000.0).ToString("0.0", CultureInfo.InvariantCulture) + " GB"
        : bytes >= 1_000_000 ? (bytes / 1_000_000.0).ToString("0", CultureInfo.InvariantCulture) + " MB"
        : bytes.ToString(CultureInfo.InvariantCulture) + " bytes";

    // ---- the words ----

    /// <summary>The question's title, asked every time before anything is sent.</summary>
    public static string QuestionTitle(ModelPin pin) => $"Download the model {pin.Title}?";

    /// <summary>
    /// The question's words: what, from where, how, where to, the licence, the check, the time and the stop, the most
    /// important first. <paramref name="makes"/>: the folder is not there yet and is made for it after the yes.
    /// </summary>
    public static string QuestionText(ModelPin pin, string folder, bool makes) =>
        $"axChatLocal downloads one file: the model {pin.Title}, by {pin.Maker}, {Size(pin.Length)}.\n" +
        $"It comes from its maker's page on Hugging Face, {pin.Page}: from huggingface.co and the Hugging Face download host it sends on to, under hf.co.\n" +
        "It comes over HTTPS, with no sign-in. Nothing of yours is sent but the request itself.\n" +
        $"It goes into the folder {folder}{(makes ? ", which axChatLocal makes for it" : string.Empty)}.\n" +
        $"Its licence is {pin.Licence}. {pin.Maker}'s page adds that {pin.LicenceSentence}.\n" +
        "axKit keeps the file only when it matches the checksum written into axKit; a file that does not is deleted.\n" +
        "It can take long. Cancel stops it and keeps what came; Download the model goes on from there.";

    /// <summary>The words when the question is left with nothing downloaded.</summary>
    public const string NotNowWords = "Not downloaded";

    /// <summary>The progress notice's title.</summary>
    public static string ComingTitle(ModelPin pin) => $"Downloading {pin.Title}";

    /// <summary>The progress notice's text while the bytes come.</summary>
    public static string ComingText(ModelPin pin, string folder) =>
        $"{pin.Title}, {Size(pin.Length)}, is coming from Hugging Face into {folder}; the progress bar shows how far it is. " +
        "Cancel stops it and keeps what came; Download the model goes on from there.";

    /// <summary>The progress notice's text once all of it came, while it is checked.</summary>
    public static string CheckingText(ModelPin pin) =>
        $"All of {pin.Title} came. axChatLocal is checking the file against the checksum written into axKit; this takes some seconds. " +
        "Cancel stops the check and keeps the file; Download the model checks it again.";

    /// <summary>What is said once, as the check starts.</summary>
    public const string CheckingWords = "All of it came. Checking the file";

    /// <summary>The title of the notice of a download that failed.</summary>
    public static string FailedTitle(ModelPin pin) => $"{pin.Title} not downloaded";

    /// <summary>
    /// The one table of the ends' words (CH-10.4a): what happened, with the folder named where it matters, and what the
    /// user can do. A failure names the maker's page for a download by hand, as text.
    /// </summary>
    public static string Words(DownloadResult result, ModelPin pin, string folder)
    {
        var kept = "What came is kept: Download the model goes on from there.";
        var byHand = $"Or download the file {pin.File} by hand from its page, {pin.Page}, into the model folder.";
        return result.End switch
        {
            DownloadEnd.Downloaded => $"{pin.Title} is downloaded and checked, in {folder}. The model folder's field holds that folder: Start the server and connect is the next step.",
            DownloadEnd.AlreadyThere => $"{pin.Title} is already in {folder}, and it matches the checksum written into axKit: nothing was downloaded. The model folder's field holds that folder.",
            DownloadEnd.Stopped => "The download is stopped. " + kept,
            DownloadEnd.ForeignFile => $"A file named {pin.File} is in {folder} already, and it is not the one axKit offers: nothing was downloaded or changed. Move or rename that file, or choose another model folder.",
            DownloadEnd.FolderProblem => $"{result.Detail}. Nothing was downloaded.",
            DownloadEnd.NoRoom => $"The drive of {folder} lacks {result.Detail} of the room the model needs. Make that much room, or choose a model folder on another drive. Nothing was downloaded.",
            DownloadEnd.RedirectRefused => $"Hugging Face sent the download on to {result.Detail}, an address axChatLocal does not take for it, so it stopped. {kept} {byHand}",
            DownloadEnd.TooManyRedirects => $"Hugging Face sent the download on more than {MostRedirects} times, so it stopped. {kept} {byHand}",
            DownloadEnd.Status => $"{result.Detail} instead of the file. Try again later. {kept} {byHand}",
            DownloadEnd.LengthRefused => $"{result.Detail} answered with another length or part of the file than the one axKit offers, so nothing of that answer was written. {kept} {byHand}",
            DownloadEnd.TooLong => $"More bytes came than the file has, so the download stopped and what came is deleted. Download the model starts again. {byHand}",
            DownloadEnd.ChecksumWrong => $"The file that came does not match the checksum written into axKit, so it is deleted. Download the model starts again. {byHand}",
            DownloadEnd.Quiet => $"No byte came for {QuietTime.TotalSeconds:0} seconds, so the download stopped. {kept}",
            DownloadEnd.BrokeOff => "The connection broke off before all of the file came. " + kept,
            DownloadEnd.NotReached => $"{result.Detail} could not be reached. Check the connection to the internet and try again. {kept}",
            DownloadEnd.DiskProblem => $"A file in {folder} could not be written, read or renamed: {result.Detail} {kept}",
            _ => result.Detail,
        };
    }

    /// <summary>The log's line of an end (CH-7.4): fixed words, and the host of a refused redirect alone; never a path, never an address.</summary>
    public static string LogWords(DownloadResult result) =>
        "axChatLocal: the download of the model ended: " + result.End
        + (result.End == DownloadEnd.RedirectRefused ? ", sent on to " + result.Detail : string.Empty);

    /// <summary>The log's line of a start.</summary>
    public const string StartedLogWords = "axChatLocal: the download of the model started";

    // ---- the loop ----

    /// <summary>
    /// The download of <paramref name="pin"/> into <paramref name="folder"/> through <paramref name="http"/>, off the
    /// window's thread; it never throws for the network or the disk, and every end is one <see cref="DownloadResult"/>.
    /// <paramref name="makeFolder"/>: the folder is made first (the page named none). In order: the folder there and on a
    /// drive; a file of the model's name judged and kept whatever it is; a partial file as long as the file or longer
    /// checked; the room for what is still to come; the request and its redirects; the bytes written to the partial
    /// file, never more than the length; then the check over the whole file as it lies on the disk, and the name given
    /// only after it, never over a file. <paramref name="stop"/> (the user's Cancel, the window's close) and
    /// <paramref name="quiet"/> without a byte end it with the partial file kept.
    /// </summary>
    public static async Task<DownloadResult> RunAsync(HttpClient http, ModelPin pin, string folder, bool makeFolder, IProgress<DownloadProgress>? progress, CancellationToken stop, TimeSpan quiet)
    {
        // A run through axKit Tools the user was not asked about reaches no network (ToolDoor): its words are the end.
        if (ToolDoor.Check(Door.Network) is { } refused)
        {
            return new DownloadResult(DownloadEnd.DoorClosed, refused);
        }

        var target = Path.Combine(folder, pin.File);
        var partial = target + PartialSuffix;
        try
        {
            if (makeFolder && LlamaServer.OnADrive(folder))
            {
                ToolDoor.WriteFile(folder);
                // Data written, the downloaded model: the folder Documents\axKit\Models, made after the user's yes when the page names no model folder.
                Directory.CreateDirectory(folder);
            }

            if (LlamaServer.FolderProblem(folder) is { } problem)
            {
                return new DownloadResult(DownloadEnd.FolderProblem, problem);
            }

            if (File.Exists(target))
            {
                return await MatchesAsync(target, pin, stop).ConfigureAwait(false) ? new DownloadResult(DownloadEnd.AlreadyThere) : new DownloadResult(DownloadEnd.ForeignFile);
            }

            ToolDoor.WriteFile(target, partial);
            var had = File.Exists(partial) ? new FileInfo(partial).Length : 0;
            if (had >= pin.Length)
            {
                return await CheckAsync(partial, target, pin, progress, stop).ConfigureAwait(false);
            }

            if (RoomProblem(new DriveInfo(Path.GetPathRoot(folder)!).AvailableFreeSpace, pin.Length - had) is { } noRoom)
            {
                return noRoom;
            }

            using var quietness = CancellationTokenSource.CreateLinkedTokenSource(stop);
            quietness.CancelAfter(quiet);
            var (response, fromStart, failure) = await AskAsync(http, pin, had, quietness.Token).ConfigureAwait(false);
            if (failure is not null)
            {
                return failure;
            }

            using (response)
            {
                if (await WriteAsync(response!, partial, fromStart ? 0 : had, pin, progress, quietness, quiet).ConfigureAwait(false) is { } ended)
                {
                    return ended;
                }
            }

            return await CheckAsync(partial, target, pin, progress, stop).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            return new DownloadResult(DownloadEnd.Stopped);
        }
        catch (OperationCanceledException)
        {
            return new DownloadResult(DownloadEnd.Quiet);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return new DownloadResult(DownloadEnd.DiskProblem, ex.Message);
        }
    }

    /// <summary>
    /// The request and its redirects, each followed by hand under <see cref="Redirect"/>'s rule: the answer that is the
    /// file, with whether it starts the partial file again, or the end. The range of the plan goes with every request.
    /// </summary>
    private static async Task<(HttpResponseMessage? Response, bool FromStart, DownloadResult? Failure)> AskAsync(HttpClient http, ModelPin pin, long had, CancellationToken token)
    {
        var address = pin.Address;
        for (var followed = 0; ; followed++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, address);
            if (RangeFrom(had, pin.Length) is { } from)
            {
                request.Headers.Range = new RangeHeaderValue(from, null);
            }

            HttpResponseMessage response;
            try
            {
                // A run through axKit Tools the user was not asked about reaches no network (ToolDoor).
                ToolDoor.Network();
                // Outside call, network, Hugging Face: the model's file from its maker's page on Hugging Face, or the Hugging Face host a redirect sends it on to, after the user's yes (CH-10.4a).
                response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(false);
            }
            catch (HttpRequestException)
            {
                return (null, false, new DownloadResult(DownloadEnd.NotReached, HostOf(address)));
            }

            var status = (int)response.StatusCode;
            if (IsRedirect(status) && response.Headers.Location is { } location)
            {
                response.Dispose();
                var (next, refused) = Redirect(address, location, followed);
                if (refused is not null)
                {
                    return (null, false, refused);
                }

                address = next!;
                continue;
            }

            var range = response.Content.Headers.ContentRange;
            var answer = new DownloadAnswer(status, response.Content.Headers.ContentLength, range?.Unit, range?.From, range?.To, range?.Length);
            var (fromStart, failure) = Judge(answer, had, pin.Length, HostOf(address));
            if (failure is not null)
            {
                response.Dispose();
                return (null, false, failure);
            }

            return (response, fromStart, null);
        }
    }

    /// <summary>
    /// The answer's bytes written to the partial file from <paramref name="from"/> (0 truncates it), each read with the
    /// quiet time started again; more than the length deletes the partial file and ends it; an answer that ends early
    /// ends it with the partial file kept. Null when all of the file is on the disk.
    /// </summary>
    private static async Task<DownloadResult?> WriteAsync(HttpResponseMessage response, string partial, long from, ModelPin pin, IProgress<DownloadProgress>? progress, CancellationTokenSource quietness, TimeSpan quiet)
    {
        var token = quietness.Token;
        // A run through axKit Tools the user was not asked about writes no file (ToolDoor).
        ToolDoor.WriteFile(partial);
        await using var body = await response.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
        // Data written, the downloaded model: the partial file, <file>.partial in the model folder, continued after what came or made afresh.
        var file = new FileStream(partial, from == 0 ? FileMode.Create : FileMode.Append, FileAccess.Write, FileShare.Read);
        await using (file.ConfigureAwait(false))
        {
            var buffer = new byte[64 * 1024];
            var done = from;
            var lastPercent = -1;
            while (true)
            {
                int read;
                try
                {
                    read = await body.ReadAsync(buffer, token).ConfigureAwait(false);
                }
                catch (IOException)
                {
                    // A read the cancellation broke off is a stop or the quiet time, not a broken connection.
                    token.ThrowIfCancellationRequested();
                    return new DownloadResult(DownloadEnd.BrokeOff);
                }

                if (read == 0)
                {
                    break;
                }

                quietness.CancelAfter(quiet);
                if (done + read > pin.Length)
                {
                    await file.DisposeAsync().ConfigureAwait(false);
                    // Data written, the downloaded model: the partial file deleted when more bytes came than the file has.
                    File.Delete(partial);
                    return new DownloadResult(DownloadEnd.TooLong);
                }

                await file.WriteAsync(buffer.AsMemory(0, read), token).ConfigureAwait(false);
                done += read;
                var percent = (int)(done * 100 / pin.Length);
                if (percent != lastPercent)
                {
                    lastPercent = percent;
                    progress?.Report(new DownloadProgress(percent, false));
                }
            }

            return done < pin.Length ? new DownloadResult(DownloadEnd.BrokeOff) : null;
        }
    }

    /// <summary>
    /// The check of the whole partial file as it lies on the disk, read with nothing else writing it: its length and its
    /// SHA-256 the pin's, it gets the model's name, never over a file; else it is deleted.
    /// </summary>
    private static async Task<DownloadResult> CheckAsync(string partial, string target, ModelPin pin, IProgress<DownloadProgress>? progress, CancellationToken stop)
    {
        progress?.Report(new DownloadProgress(100, true));
        // A run through axKit Tools the user was not asked about writes no file (ToolDoor).
        ToolDoor.WriteFile(partial, target);
        if (!await MatchesAsync(partial, pin, stop).ConfigureAwait(false))
        {
            // Data written, the downloaded model: the partial file deleted when it does not match the pin.
            File.Delete(partial);
            return new DownloadResult(DownloadEnd.ChecksumWrong);
        }

        // Data written, the downloaded model: the checked file given the model's name, never over a file of that name.
        File.Move(partial, target, overwrite: false);
        return new DownloadResult(DownloadEnd.Downloaded);
    }

    /// <summary>Whether the file at <paramref name="path"/> is the pinned one: its length, then its SHA-256 over the whole of it.</summary>
    private static async Task<bool> MatchesAsync(string path, ModelPin pin, CancellationToken stop)
    {
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        return stream.Length == pin.Length
            && string.Equals(Convert.ToHexStringLower(await SHA256.HashDataAsync(stream, stop).ConfigureAwait(false)), pin.Sha256, StringComparison.Ordinal);
    }
}
