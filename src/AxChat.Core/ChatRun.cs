using System.Net.Http.Headers;
using System.Text;

namespace AxChat.Core;

/// <summary>What the model list gave (SPEC.md CH-2.2): the ids, or the failure's words; the HTTP status for the log (0 when no answer came).</summary>
public sealed record ModelsAnswer(IReadOnlyList<string>? Models, string? Failure, int Status);

/// <summary>
/// The requests of axChat, made through the HTTP client handed in (the window hands <c>AxKit.Core/AxKitHttp</c>'s,
/// the tests one that plays a recording): the model list with its ten seconds (CH-2.2), and a reply read as it comes
/// (CH-4.4), each event handed on at once, on the thread the request runs on. The words of the protocol are
/// <see cref="OpenAiChat"/>'s; this class knows HTTP alone: the key as <c>Authorization: Bearer</c> when there is one,
/// the status of the answer, its stream. A reply always ends with exactly one <see cref="ChatEventKind.Finished"/> or
/// <see cref="ChatEventKind.Failed"/>: the server's, <see cref="FinishReason.Stopped"/> when the user's cancellation
/// came, or a failure when the stream broke off. Nothing here logs: the window logs numbers and fixed words (CH-7.4).
/// </summary>
public static class ChatRun
{
    /// <summary>How long the model list may take (CH-2.2).</summary>
    public const int ModelsSeconds = 10;

    /// <summary>The most of an error's body read for its words.</summary>
    private const int ErrorBodyLimit = 64 * 1024;

    /// <summary>GET the model list, within <see cref="ModelsSeconds"/>.</summary>
    public static async Task<ModelsAnswer> ModelsAsync(HttpClient http, Uri address, string? key, CancellationToken stop)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(stop);
        limit.CancelAfter(TimeSpan.FromSeconds(ModelsSeconds));
        using var request = Request(HttpMethod.Get, AddressRule.Join(address, OpenAiChat.ModelsPath), key);
        try
        {
            // Outside call, network, Chat servers: the model list of the server at the address the user gave, after Go (CH-2.2).
            using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, limit.Token).ConfigureAwait(false);
            var body = await ReadLimited(response, limit.Token).ConfigureAwait(false);
            var status = (int)response.StatusCode;
            if (!response.IsSuccessStatusCode)
            {
                return new ModelsAnswer(null, ChatErrors.ForStatus(status, OpenAiChat.ErrorWords(body), WaitSeconds(response)), status);
            }

            return new ModelsAnswer(OpenAiChat.Models(body) ?? [], null, status);
        }
        catch (OperationCanceledException) when (!stop.IsCancellationRequested)
        {
            return new ModelsAnswer(null, ChatErrors.NoAnswerIn(ModelsSeconds), 0);
        }
        catch (OperationCanceledException)
        {
            // The window closing (its cancellation): an answer of its own, never an exception out of the request.
            return new ModelsAnswer(null, ChatErrors.Cancelled, 0);
        }
        catch (HttpRequestException ex)
        {
            return new ModelsAnswer(null, Unreachable(address, ex, request), 0);
        }
        catch (IOException)
        {
            // The connection broke while the answer's body was read.
            return new ModelsAnswer(null, ChatErrors.AnswerBrokeOff, 0);
        }
    }

    /// <summary>
    /// POST the conversation's request (<paramref name="body"/>, from <see cref="OpenAiChat.RequestBody"/>) and read the
    /// reply as it comes, each event handed to <paramref name="take"/>; <paramref name="stop"/> is the user's stop key.
    /// Returns the HTTP status for the log (0 when no answer came).
    /// </summary>
    public static async Task<int> ReplyAsync(HttpClient http, Uri address, string? key, string body, Action<ChatEvent> take, CancellationToken stop)
    {
        using var request = Request(HttpMethod.Post, AddressRule.Join(address, OpenAiChat.ChatPath), key);
        request.Content = new StringContent(body, new UTF8Encoding(false), "application/json");
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));
        var status = 0;
        try
        {
            // Outside call, network, Chat servers: the conversation sent to the server at the address the user gave, on the user's Enter, the reply read as it comes (CH-4).
            using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, stop).ConfigureAwait(false);
            status = (int)response.StatusCode;
            if (!response.IsSuccessStatusCode)
            {
                var error = await ReadLimited(response, stop).ConfigureAwait(false);
                // CH-5.2: a conversation longer than the model takes is a failure that carries the server's numbers.
                take(ChatEvent.Failure(ChatErrors.ForStatus(status, OpenAiChat.ErrorWords(error), WaitSeconds(response)), OpenAiChat.Overflow(error)));
                return status;
            }

            if (response.Content.Headers.ContentType?.MediaType != "text/event-stream")
            {
                // A server that answered with the whole reply at once.
                var whole = await ReadLimited(response, stop, limit: 16 * 1024 * 1024).ConfigureAwait(false);
                var ended = false;
                foreach (var one in OpenAiChat.ReadWhole(whole))
                {
                    ended |= one.Kind is ChatEventKind.Finished or ChatEventKind.Failed;
                    take(one);
                }

                if (!ended)
                {
                    take(ChatEvent.Ended(FinishReason.Ended));
                }

                return status;
            }

            await using var stream = await response.Content.ReadAsStreamAsync(stop).ConfigureAwait(false);
            await ReadStream(stream, take, stop).ConfigureAwait(false);
            return status;
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            take(ChatEvent.Ended(FinishReason.Stopped));
            return status;
        }
        catch (OperationCanceledException)
        {
            // The HTTP client's own time limit for the answer's start, not the user's stop.
            take(ChatEvent.Failure(ChatErrors.NoAnswerIn((int)http.Timeout.TotalSeconds)));
            return status;
        }
        catch (HttpRequestException ex) when (status == 0)
        {
            take(ChatEvent.Failure(Unreachable(address, ex, request)));
            return status;
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException)
        {
            if (stop.IsCancellationRequested)
            {
                take(ChatEvent.Ended(FinishReason.Stopped));
                return status;
            }

            take(ChatEvent.Failure(ChatErrors.BrokeOff));
            return status;
        }
        catch (Exception)
        {
            // The last guard (the second look at C1, M1): whatever else the answer threw, the reply still gets its one
            // end, so the window never waits for it. Only the kind is handed on, never the exception's words.
            take(ChatEvent.Failure(ChatErrors.Unreadable));
            return status;
        }
    }

    /// <summary>
    /// A reply's stream read to its end: its events in order, then the end the server gave; a stream that ended with
    /// no finish and no <c>[DONE]</c> broke off. After a finish the usage that follows is still taken; the end goes
    /// out once, after it, also when the connection drops after the finish and before <c>[DONE]</c>. Public for the
    /// tests, which feed a recording in its recorded pieces.
    /// </summary>
    public static async Task ReadStream(Stream stream, Action<ChatEvent> take, CancellationToken stop)
    {
        var lines = new StreamLines();
        var buffer = new byte[8192];
        ChatEvent? end = null;
        while (true)
        {
            int read;
            try
            {
                read = await stream.ReadAsync(buffer, stop).ConfigureAwait(false);
            }
            catch (Exception ex) when ((ex is IOException or HttpRequestException) && end is not null && !stop.IsCancellationRequested)
            {
                // The server's finish was read and the connection dropped before its [DONE] (the second look at C1,
                // M3): the reply is whole, and it ends as the server said.
                break;
            }

            if (read == 0)
            {
                break;
            }

            foreach (var streamEvent in lines.Feed(buffer.AsSpan(0, read)))
            {
                foreach (var one in OpenAiChat.Read(streamEvent))
                {
                    if (one.Kind == ChatEventKind.Failed)
                    {
                        take(one);
                        return;
                    }

                    if (one.Kind == ChatEventKind.Finished)
                    {
                        end ??= one;
                        continue;
                    }

                    take(one);
                }
            }

            if (lines.Done)
            {
                break;
            }
        }

        take(end ?? (lines.Done ? ChatEvent.Ended(FinishReason.Ended) : ChatEvent.Failure(ChatErrors.BrokeOff)));
    }

    internal static HttpRequestMessage Request(HttpMethod method, Uri uri, string? key)
    {
        var request = new HttpRequestMessage(method, uri);
        if (!string.IsNullOrEmpty(key))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
        }

        return request;
    }

    /// <summary>The body of an answer, at most <paramref name="limit"/> bytes, as text.</summary>
    internal static async Task<string> ReadLimited(HttpResponseMessage response, CancellationToken stop, int limit = ErrorBodyLimit)
    {
        await using var stream = await response.Content.ReadAsStreamAsync(stop).ConfigureAwait(false);
        var bytes = new byte[limit];
        var total = 0;
        while (total < limit)
        {
            var read = await stream.ReadAsync(bytes.AsMemory(total, limit - total), stop).ConfigureAwait(false);
            if (read == 0)
            {
                break;
            }

            total += read;
        }

        return Encoding.UTF8.GetString(bytes, 0, total);
    }

    /// <summary>The seconds of a Retry-After header, when the server gave them.</summary>
    internal static int? WaitSeconds(HttpResponseMessage response) =>
        response.Headers.RetryAfter?.Delta is { } delta ? (int)Math.Ceiling(delta.TotalSeconds) : null;

    /// <summary>
    /// The words of a connection that failed, in the socket's words when there are some; a certificate refused in
    /// axChat's (<see cref="ChatErrors.CertificateNotTrusted"/>, C5); a secure handshake that failed before the trust
    /// check saw a certificate (<see cref="ServerTrust.Checked"/>) as a server that does not answer over https
    /// (<see cref="ChatErrors.NoHttps"/>, the second look at 28cff993, C5c, M1); and one that failed after the check took
    /// the certificate as a secure connection that failed (<see cref="ChatErrors.SecureConnectionFailed"/>, the second
    /// look at 1efae85d, L3): the certificate's words only when the check refused it, and a check given no certificate
    /// as that (<see cref="ChatErrors.NoCertificate"/>, the second look at 3f36a19a, L6).
    /// </summary>
    public static string Unreachable(Uri address, HttpRequestException ex, HttpRequestMessage request) =>
        ex.InnerException is not System.Security.Authentication.AuthenticationException
            ? ChatErrors.Unreachable(address.Host, (ex.InnerException?.Message ?? ex.Message).TrimEnd('.'))
            : ServerTrust.GaveNoCertificate(request)
                ? ChatErrors.Unreachable(address.Host, ChatErrors.NoCertificate)
                : ServerTrust.RefusedFor(request)
                    ? ChatErrors.Unreachable(address.Host, ChatErrors.CertificateNotTrusted)
                    : ServerTrust.Checked(request)
                        ? ChatErrors.Unreachable(address.Host, ChatErrors.SecureConnectionFailed)
                        : ChatErrors.NoHttps(address.Host);
}
