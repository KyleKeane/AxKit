using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using AxChatLocal.Core;
using AxKit.Core;
using AxKit.TestShared;

namespace AxChatLocal.Tests;

/// <summary>
/// axChatLocal's download of the model (<see cref="ModelDownload"/>, SPEC.md CH-10.4a): every rule of the request, pure
/// and through the loop. The loop is driven by a stand-in handler of the test's own, which answers every request in
/// memory: nothing here reaches a host. The test's model is a few hundred bytes with a pin of its own, in a folder of
/// its own.
/// </summary>
public sealed class ModelDownloadTests : IDisposable
{
    private static readonly byte[] Model = [.. Enumerable.Range(0, 300).Select(i => (byte)(i * 7))];

    private static readonly ModelPin Pin = new("Test model", "A maker", "https://huggingface.co/maker/test-GGUF", "maker/test-GGUF", "0123abcd", "test-model.gguf",
        Model.Length, Convert.ToHexStringLower(SHA256.HashData(Model)), "Apache 2.0", "it must not be used to violate a third party's rights");

    private readonly TempFolder _temp = new("axChatLocal");

    public void Dispose() => _temp.Dispose();

    private string Target => Path.Combine(_temp.Path, Pin.File);

    private string Partial => Target + ModelDownload.PartialSuffix;

    private Task<DownloadResult> Run(StandIn standIn, ModelPin? pin = null, string? folder = null, bool make = false, IProgress<DownloadProgress>? progress = null, CancellationToken stop = default, TimeSpan? quiet = null) =>
        ModelDownload.RunAsync(new HttpClient(standIn), pin ?? Pin, folder ?? _temp.Path, make, progress, stop, quiet ?? TimeSpan.FromSeconds(30));

    // ---- the pin and the words ----

    [Fact]
    public void The_pin_is_the_maker_s_file_of_one_commit()
    {
        var pin = ModelDownload.Ministral;

        Assert.Equal("https://huggingface.co/mistralai/Ministral-3-3B-Instruct-2512-GGUF/resolve/eb599d408350ea2bb60452cb86be7c7b2fc28227/Ministral-3-3B-Instruct-2512-Q4_K_M.gguf", pin.Address.AbsoluteUri);
        Assert.Equal(2_147_023_008, pin.Length);
        Assert.Equal("9ed150d4367e68df0ac8e1540f6ddc65b42d0ee26378329d1ecbca60f93fc5f8", pin.Sha256);
        Assert.Equal("https://huggingface.co/mistralai/Ministral-3-3B-Instruct-2512-GGUF", pin.Page);
        Assert.Equal("2.1 GB", ModelDownload.Size(pin.Length));
    }

    [Fact]
    public void The_question_says_what_from_where_how_where_to_the_licence_and_the_check()
    {
        var text = ModelDownload.QuestionText(ModelDownload.Ministral, @"C:\models", makes: false);

        Assert.StartsWith("axChatLocal downloads one file: the model Ministral 3 3B, by Mistral AI, 2.1 GB.", text);
        foreach (var said in new[] { "huggingface.co", "hf.co", "HTTPS", "no sign-in", "Nothing of yours is sent but the request itself", @"C:\models", "Apache 2.0",
            "the model must not be used to violate a third party's rights", "checksum written into axKit", "It can take long", "Cancel stops it and keeps what came" })
        {
            Assert.Contains(said, text, StringComparison.Ordinal);
        }

        Assert.Contains("which axChatLocal makes for it", ModelDownload.QuestionText(ModelDownload.Ministral, @"C:\models", makes: true), StringComparison.Ordinal);
        Assert.Equal("Download the model Ministral 3 3B?", ModelDownload.QuestionTitle(ModelDownload.Ministral));
    }

    [Fact]
    public void Every_end_has_its_words_and_a_failure_names_the_page_for_a_download_by_hand()
    {
        foreach (var end in Enum.GetValues<DownloadEnd>())
        {
            var words = ModelDownload.Words(new DownloadResult(end, "detail"), Pin, @"C:\models");
            Assert.False(string.IsNullOrWhiteSpace(words), end.ToString());
            if (end is DownloadEnd.RedirectRefused or DownloadEnd.TooManyRedirects or DownloadEnd.Status or DownloadEnd.LengthRefused or DownloadEnd.TooLong or DownloadEnd.ChecksumWrong)
            {
                Assert.Contains(Pin.Page, words, StringComparison.Ordinal);
            }
        }

        Assert.Contains("Start the server and connect", ModelDownload.Words(new DownloadResult(DownloadEnd.Downloaded), Pin, @"C:\models"), StringComparison.Ordinal);
        Assert.Contains("What came is kept", ModelDownload.Words(new DownloadResult(DownloadEnd.Stopped), Pin, @"C:\models"), StringComparison.Ordinal);
    }

    // ---- rule 1: no credentials, no environment ----

    [Fact]
    public void The_download_reads_no_environment_and_sends_no_authorisation()
    {
        var root = SourceTexts.RepositoryRoot();
        foreach (var source in new[] { Path.Combine(root, "src", "AxChatLocal.Core", "ModelDownload.cs"), Path.Combine(root, "src", "AxKit.Core", "AxKitHttp.cs") })
        {
            var code = string.Join("\n", File.ReadAllLines(source).Where(line => !line.TrimStart().StartsWith("//", StringComparison.Ordinal)));
            Assert.DoesNotContain("Environment.", code, StringComparison.Ordinal);
            Assert.DoesNotContain("HF_TOKEN", code, StringComparison.Ordinal);
        }

        Assert.DoesNotContain("Authorization", File.ReadAllText(Path.Combine(root, "src", "AxChatLocal.Core", "ModelDownload.cs")), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task No_request_carries_a_header_of_authorisation_or_a_cookie()
    {
        var standIn = new StandIn(_ => Whole());

        await Run(standIn);

        var request = Assert.Single(standIn.Requests);
        Assert.False(request.Authorization);
        Assert.False(request.Cookie);
    }

    // ---- rule 2: https, the default port, Hugging Face's hosts ----

    [Theory]
    [InlineData("https://huggingface.co/a/b")]
    [InlineData("https://cdn-lfs.huggingface.co/a/b")]
    [InlineData("https://hf.co/a")]
    [InlineData("https://cas-bridge.xethub.hf.co/xet-bridge-us/abc?X-Amz-Signature=secret")]
    [InlineData("https://HF.CO/a")]
    [InlineData("https://hf.co:443/a")]
    public void Hugging_Face_s_hosts_over_https_are_taken(string address) =>
        Assert.True(ModelDownload.Taken(new Uri(address)));

    [Theory]
    [InlineData("http://hf.co/a")]
    [InlineData("http://huggingface.co/a")]
    [InlineData("https://hf.co.example.org/a")]
    [InlineData("https://nothf.co/a")]
    [InlineData("https://nothuggingface.co/a")]
    [InlineData("https://hf.co./a")]
    [InlineData("https://huggingface.co.evil.example/a")]
    [InlineData("https://18.244.28.7/a")]
    [InlineData("https://[2600:9000::1]/a")]
    // Built from parts, so that PrivacyTests' scan for an e-mail address does not take them for one.
    [InlineData("https://user" + "@hf.co/a")]
    [InlineData("https://user:password" + "@huggingface.co/a")]
    [InlineData("https://hf.co:8443/a")]
    [InlineData("https://hf.c\u043e/a")]
    [InlineData("ftp://hf.co/a")]
    public void Every_other_address_is_refused(string address) =>
        Assert.False(ModelDownload.Taken(new Uri(address)));

    [Fact]
    public async Task The_first_request_goes_to_huggingface_co_over_https_and_redirects_to_its_hosts_are_followed()
    {
        var standIn = new StandIn(request => request.RequestUri!.Host switch
        {
            "huggingface.co" => Redirect("https://cas-bridge.xethub.hf.co/xet/abc?X-Amz-Signature=secret"),
            _ => Whole(),
        });

        var result = await Run(standIn);

        Assert.Equal(DownloadEnd.Downloaded, result.End);
        Assert.Equal(Pin.Address, standIn.Requests[0].Uri);
        Assert.Equal("cas-bridge.xethub.hf.co", standIn.Requests[1].Uri.Host);
        Assert.Equal(2, standIn.Requests.Count);
    }

    [Fact]
    public async Task A_redirect_to_a_foreign_host_ends_the_download_naming_the_host_alone()
    {
        var standIn = new StandIn(request => request.RequestUri!.Host == "huggingface.co" ? Redirect("https://cdn.example.org/files/model?signature=secret") : Whole());

        var result = await Run(standIn);

        Assert.Equal(new DownloadResult(DownloadEnd.RedirectRefused, "cdn.example.org"), result);
        Assert.Single(standIn.Requests);
        Assert.False(File.Exists(Partial));
        var words = ModelDownload.Words(result, Pin, _temp.Path);
        Assert.Contains("cdn.example.org", words, StringComparison.Ordinal);
        Assert.DoesNotContain("secret", words, StringComparison.Ordinal);
        Assert.DoesNotContain("/files", words, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_redirect_to_plain_http_ends_the_download()
    {
        var standIn = new StandIn(_ => Redirect("http://hf.co/x"));

        var result = await Run(standIn);

        Assert.Equal(new DownloadResult(DownloadEnd.RedirectRefused, "hf.co"), result);
        Assert.Single(standIn.Requests);
    }

    [Fact]
    public async Task A_relative_redirect_stays_on_its_host()
    {
        var standIn = new StandIn(request => request.RequestUri!.AbsolutePath == "/elsewhere" ? Whole() : Redirect("/elsewhere", absolute: false));

        var result = await Run(standIn);

        Assert.Equal(DownloadEnd.Downloaded, result.End);
        Assert.Equal(new Uri("https://huggingface.co/elsewhere"), standIn.Requests[1].Uri);
    }

    [Fact]
    public async Task Five_redirects_are_followed_and_a_sixth_ends_the_download()
    {
        var count = 0;
        var five = new StandIn(_ => ++count <= 5 ? Redirect($"https://hf.co/r{count}") : Whole());
        Assert.Equal(DownloadEnd.Downloaded, (await Run(five)).End);
        Assert.Equal(6, five.Requests.Count);

        File.Delete(Target);
        var six = new StandIn(request => Redirect("https://hf.co/again"));
        Assert.Equal(DownloadEnd.TooManyRedirects, (await Run(six)).End);
        Assert.Equal(6, six.Requests.Count);
    }

    // ---- rule 3: the check over the whole file, the partial name until then ----

    [Fact]
    public async Task A_file_that_matches_is_given_the_model_s_name_and_the_partial_file_is_gone()
    {
        var result = await Run(new StandIn(_ => Whole()));

        Assert.Equal(new DownloadResult(DownloadEnd.Downloaded), result);
        Assert.Equal(Model, File.ReadAllBytes(Target));
        Assert.False(File.Exists(Partial));
    }

    [Fact]
    public async Task A_file_with_another_checksum_is_deleted_and_never_named()
    {
        var other = Model.ToArray();
        other[10] ^= 0xFF;

        var result = await Run(new StandIn(_ => Answer(HttpStatusCode.OK, other)));

        Assert.Equal(DownloadEnd.ChecksumWrong, result.End);
        Assert.False(File.Exists(Target));
        Assert.False(File.Exists(Partial));
    }

    [Fact]
    public async Task While_it_comes_the_file_has_the_partial_name_which_llama_server_never_lists()
    {
        var result = await Run(new StandIn(_ => Answer(HttpStatusCode.OK, Model[..100], length: Model.Length)));

        Assert.Equal(DownloadEnd.BrokeOff, result.End);
        Assert.Equal(Model[..100], File.ReadAllBytes(Partial));
        Assert.False(File.Exists(Target));
        Assert.EndsWith(".gguf.partial", Partial);
        Assert.Empty(ModelPreset.FilesIn(_temp.Path));
    }

    // ---- rule 4: never more than the length ----

    [Fact]
    public async Task An_answer_that_says_another_length_is_refused_before_a_byte_is_written()
    {
        var result = await Run(new StandIn(_ => Answer(HttpStatusCode.OK, Model, length: Model.Length + 1)));

        Assert.Equal(new DownloadResult(DownloadEnd.LengthRefused, "huggingface.co"), result);
        Assert.False(File.Exists(Partial));
    }

    [Fact]
    public async Task An_answer_that_says_no_length_is_refused_before_a_byte_is_written()
    {
        // A body that cannot say its length (no seek), and no Content-Length.
        var result = await Run(new StandIn(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StreamContent(new Stalling(Model)) }));

        Assert.Equal(DownloadEnd.LengthRefused, result.End);
        Assert.False(File.Exists(Partial));
    }

    [Fact]
    public async Task Bytes_beyond_the_length_end_the_download_and_delete_the_partial_file()
    {
        var result = await Run(new StandIn(_ => Answer(HttpStatusCode.OK, [.. Model, .. Model], length: Model.Length)));

        Assert.Equal(DownloadEnd.TooLong, result.End);
        Assert.False(File.Exists(Partial));
        Assert.False(File.Exists(Target));
    }

    // ---- rule 5: a file of the model's name ----

    [Fact]
    public async Task The_model_already_there_is_said_and_nothing_is_requested()
    {
        File.WriteAllBytes(Target, Model);
        var standIn = new StandIn(_ => Whole());

        var result = await Run(standIn);

        Assert.Equal(DownloadEnd.AlreadyThere, result.End);
        Assert.Empty(standIn.Requests);
    }

    [Fact]
    public async Task Another_file_of_the_model_s_name_is_kept_as_it_is_and_nothing_is_requested()
    {
        File.WriteAllText(Target, "a file of the user's");
        var standIn = new StandIn(_ => Whole());

        var result = await Run(standIn);

        Assert.Equal(DownloadEnd.ForeignFile, result.End);
        Assert.Equal("a file of the user's", File.ReadAllText(Target));
        Assert.Empty(standIn.Requests);
        Assert.False(File.Exists(Partial));
    }

    // ---- rule 6: going on ----

    [Fact]
    public async Task A_short_body_then_going_on_asks_for_the_rest_and_the_whole_file_is_checked()
    {
        var first = await Run(new StandIn(_ => Answer(HttpStatusCode.OK, Model[..120], length: Model.Length)));
        Assert.Equal(DownloadEnd.BrokeOff, first.End);

        var standIn = new StandIn(_ => Part(120, Model[120..]));
        var second = await Run(standIn);

        Assert.Equal(DownloadEnd.Downloaded, second.End);
        Assert.Equal("bytes=120-", Assert.Single(standIn.Requests).Range);
        Assert.Equal(Model, File.ReadAllBytes(Target));
    }

    [Fact]
    public async Task A_200_answering_a_range_starts_the_file_again_from_nothing()
    {
        File.WriteAllBytes(Partial, [9, 9, 9, 9, 9]);

        var result = await Run(new StandIn(_ => Whole()));

        Assert.Equal(DownloadEnd.Downloaded, result.End);
        Assert.Equal(Model, File.ReadAllBytes(Target));
    }

    [Fact]
    public async Task A_206_of_another_part_is_refused_and_the_partial_file_kept()
    {
        File.WriteAllBytes(Partial, Model[..50]);

        var result = await Run(new StandIn(_ => Part(40, Model[40..])));

        Assert.Equal(DownloadEnd.LengthRefused, result.End);
        Assert.Equal(Model[..50], File.ReadAllBytes(Partial));
    }

    [Fact]
    public async Task Any_other_answer_to_a_range_fails_with_its_status_and_keeps_the_partial_file()
    {
        File.WriteAllBytes(Partial, Model[..50]);

        var result = await Run(new StandIn(_ => new HttpResponseMessage(HttpStatusCode.RequestedRangeNotSatisfiable)));

        Assert.Equal(new DownloadResult(DownloadEnd.Status, "huggingface.co answered 416"), result);
        Assert.Equal(Model[..50], File.ReadAllBytes(Partial));
    }

    [Fact]
    public async Task A_partial_file_as_long_as_the_file_is_checked_without_a_request()
    {
        File.WriteAllBytes(Partial, Model);
        var standIn = new StandIn(_ => Whole());

        var result = await Run(standIn);

        Assert.Equal(DownloadEnd.Downloaded, result.End);
        Assert.Empty(standIn.Requests);
        Assert.Equal(Model, File.ReadAllBytes(Target));
    }

    [Fact]
    public async Task A_partial_file_longer_than_the_file_is_checked_and_deleted()
    {
        File.WriteAllBytes(Partial, [.. Model, 1]);
        var standIn = new StandIn(_ => Whole());

        var result = await Run(standIn);

        Assert.Equal(DownloadEnd.ChecksumWrong, result.End);
        Assert.Empty(standIn.Requests);
        Assert.False(File.Exists(Partial));
    }

    [Theory]
    [InlineData(0, 300, null)]
    [InlineData(120, 300, 120L)]
    [InlineData(300, 300, null)]
    public void The_plan_asks_a_range_only_after_a_shorter_partial_file(long had, long length, long? from) =>
        Assert.Equal(from, ModelDownload.RangeFrom(had, length));

    // ---- rule 7: the folder and the room ----

    [Fact]
    public async Task A_folder_that_is_not_there_ends_the_download_with_the_page_s_words_and_nothing_requested()
    {
        var standIn = new StandIn(_ => Whole());

        var result = await Run(standIn, folder: Path.Combine(_temp.Path, "not-there"));

        Assert.Equal(new DownloadResult(DownloadEnd.FolderProblem, "No folder is at the model folder's path"), result);
        Assert.Empty(standIn.Requests);
    }

    [Fact]
    public async Task A_folder_on_a_share_is_refused_and_nothing_is_made()
    {
        var standIn = new StandIn(_ => Whole());

        var result = await Run(standIn, folder: @"\\host\share\models", make: true);

        Assert.Equal(new DownloadResult(DownloadEnd.FolderProblem, LlamaServer.NotOnADrive), result);
        Assert.Empty(standIn.Requests);
    }

    [Fact]
    public async Task The_default_folder_is_made_when_the_page_named_none()
    {
        var folder = ModelDownload.DefaultFolder(Path.Combine(_temp.Path, "Documents", "axKit"));

        var result = await Run(new StandIn(_ => Whole()), folder: folder, make: true);

        Assert.Equal(DownloadEnd.Downloaded, result.End);
        Assert.True(File.Exists(Path.Combine(folder, Pin.File)));
        Assert.EndsWith(@"axKit\Models", folder);
    }

    [Fact]
    public async Task A_drive_without_room_for_what_is_still_to_come_is_said_with_what_is_missing()
    {
        var huge = Pin with { Length = long.MaxValue / 2 };
        var standIn = new StandIn(_ => Whole());

        var result = await Run(standIn, pin: huge);

        Assert.Equal(DownloadEnd.NoRoom, result.End);
        Assert.EndsWith(" GB", result.Detail);
        Assert.Empty(standIn.Requests);
        Assert.Equal(new DownloadResult(DownloadEnd.NoRoom, "45 MB"), ModelDownload.RoomProblem(5_000_000, 50_000_000));
        Assert.Null(ModelDownload.RoomProblem(50_000_000, 50_000_000));
    }

    // ---- rule 8: stopping ----

    [Fact]
    public async Task Cancel_stops_at_once_and_keeps_what_came()
    {
        using var stop = new CancellationTokenSource();
        var progress = new Steps(step => stop.Cancel());

        var result = await Run(new StandIn(_ => Answer(HttpStatusCode.OK, new Stalling(Model[..80]), Model.Length)), progress: progress, stop: stop.Token);

        Assert.Equal(DownloadEnd.Stopped, result.End);
        Assert.Equal(Model[..80], File.ReadAllBytes(Partial));
        Assert.False(File.Exists(Target));
    }

    [Fact]
    public async Task No_bytes_for_the_quiet_time_end_the_download_with_what_came_kept()
    {
        var result = await Run(new StandIn(_ => Answer(HttpStatusCode.OK, new Stalling(Model[..80]), Model.Length)), quiet: TimeSpan.FromMilliseconds(300));

        Assert.Equal(DownloadEnd.Quiet, result.End);
        Assert.Equal(Model[..80], File.ReadAllBytes(Partial));
    }

    [Fact]
    public async Task A_stop_before_the_answer_comes_requests_nothing_more()
    {
        using var stop = new CancellationTokenSource();
        await stop.CancelAsync();

        var result = await Run(new StandIn(_ => Whole()), stop: stop.Token);

        Assert.Equal(DownloadEnd.Stopped, result.End);
        Assert.False(File.Exists(Partial));
    }

    [Fact]
    public async Task A_run_through_axKit_Tools_the_user_was_not_asked_about_downloads_nothing()
    {
        var standIn = new StandIn(_ => Whole());

        var result = await ToolScope.Run(new ToolRun(ToolRunState.Unasked, "Claude", null), () => Run(standIn));

        Assert.Equal(new DownloadResult(DownloadEnd.DoorClosed, ToolDoor.Refusal(Door.Network)), result);
        Assert.Empty(standIn.Requests);
    }

    // ---- rule 9: off the window's thread ----

    [Fact]
    public void The_window_runs_the_download_off_its_thread_and_hears_its_progress_on_it()
    {
        var window = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxChatLocal", "ChatForm.Download.cs"));

        Assert.Contains("Task.Run(() => ModelDownload.RunAsync(", window, StringComparison.Ordinal);
        Assert.Contains("new Progress<DownloadProgress>(", window, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_progress_says_the_percentage_and_then_the_check()
    {
        var steps = new List<DownloadProgress>();

        await Run(new StandIn(_ => Whole()), progress: new Steps(steps.Add));

        Assert.Equal(new DownloadProgress(100, false), steps[^2]);
        Assert.Equal(new DownloadProgress(100, true), steps[^1]);
    }

    // ---- rule 10: the log ----

    [Fact]
    public async Task The_log_holds_fixed_words_and_the_host_of_a_refused_redirect_alone()
    {
        var refused = await Run(new StandIn(_ => Redirect("https://cdn.example.org/files/model?signature=secret")));

        var line = ModelDownload.LogWords(refused);

        Assert.Equal("axChatLocal: the download of the model ended: RedirectRefused, sent on to cdn.example.org", line);
        foreach (var end in Enum.GetValues<DownloadEnd>().Where(end => end != DownloadEnd.RedirectRefused))
        {
            Assert.Equal("axChatLocal: the download of the model ended: " + end, ModelDownload.LogWords(new DownloadResult(end, @"D:\private\models?query")));
        }
    }

    // ---- the stand-ins ----

    private static HttpResponseMessage Whole() => Answer(HttpStatusCode.OK, Model);

    private static HttpResponseMessage Redirect(string location, bool absolute = true)
    {
        var response = new HttpResponseMessage(HttpStatusCode.Found);
        response.Headers.Location = new Uri(location, absolute ? UriKind.Absolute : UriKind.Relative);
        return response;
    }

    private static HttpResponseMessage Answer(HttpStatusCode status, byte[] body, long? length = null) =>
        Answer(status, new MemoryStream(body), length ?? body.Length);

    private static HttpResponseMessage Answer(HttpStatusCode status, Stream body, long length)
    {
        var content = new StreamContent(body);
        content.Headers.ContentLength = length;
        return new HttpResponseMessage(status) { Content = content };
    }

    /// <summary>A 206 of the bytes from <paramref name="from"/> to the end of the test's model.</summary>
    private static HttpResponseMessage Part(long from, byte[] rest)
    {
        var response = Answer(HttpStatusCode.PartialContent, rest);
        response.Content.Headers.ContentRange = new ContentRangeHeaderValue(from, from + rest.Length - 1, Model.Length);
        return response;
    }

    /// <summary>What a request carried, as the stand-in saw it.</summary>
    private sealed record Seen(Uri Uri, string? Range, bool Authorization, bool Cookie);

    /// <summary>The stand-in of Hugging Face: every request answered in memory by <paramref name="answer"/>, and kept.</summary>
    private sealed class StandIn(Func<HttpRequestMessage, HttpResponseMessage> answer) : HttpMessageHandler
    {
        public List<Seen> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Requests.Add(new Seen(request.RequestUri!, request.Headers.Range?.ToString(), request.Headers.Authorization is not null, request.Headers.Contains("Cookie")));
            return Task.FromResult(answer(request));
        }
    }

    /// <summary>A body that gives its bytes, then nothing until the read is cancelled.</summary>
    private sealed class Stalling(byte[] first) : Stream
    {
        private bool _given;

        public override bool CanRead => true;

        public override bool CanSeek => false;

        public override bool CanWrite => false;

        public override long Length => throw new NotSupportedException();

        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            if (!_given)
            {
                _given = true;
                first.CopyTo(buffer);
                return first.Length;
            }

            await Task.Delay(Timeout.Infinite, cancellationToken);
            return 0;
        }

        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
            ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        public override void Flush()
        {
        }

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }

    /// <summary>Progress heard at once, on the loop's own thread.</summary>
    private sealed class Steps(Action<DownloadProgress> heard) : IProgress<DownloadProgress>
    {
        public void Report(DownloadProgress value) => heard(value);
    }
}
