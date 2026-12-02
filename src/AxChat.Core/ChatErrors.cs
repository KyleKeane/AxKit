namespace AxChat.Core;

/// <summary>
/// What a failure says (SPEC.md CH-2.3, CH-4.6): in the server's own words where it gave some, with axChat's sentence
/// for the kinds a user must act on: a key refused, no chat API at the address, a limit of requests and how long the
/// server asks to wait, a server that cannot be reached or does not answer in time. One sentence, said and shown in
/// one notice. Pure.
/// </summary>
public static class ChatErrors
{
    public const string KeyRefused = "The key was not accepted";

    /// <summary>The words for an HTTP answer that is no success: <paramref name="serverWords"/> are the body's own (<see cref="OpenAiChat.ErrorWords"/>), <paramref name="waitSeconds"/> the server's Retry-After.</summary>
    public static string ForStatus(int status, string? serverWords, int? waitSeconds = null)
    {
        var said = serverWords is null ? string.Empty : $". The server said: {serverWords}";
        return status switch
        {
            401 or 403 => KeyRefused + said,
            404 => "No chat API answered at this address (404)" + said,
            429 => (waitSeconds is { } seconds ? $"The server limits requests and asks to wait {seconds} seconds" : "The server limits requests and asks to wait") + ". Nothing is sent again by itself" + said,
            _ => serverWords is null ? $"The server answered with the code {status}" : $"{serverWords} (the server's answer, code {status})",
        };
    }

    /// <summary>The server could not be reached: no connection, a refused one, a name not found.</summary>
    public static string Unreachable(string host, string why) => $"The server at {host} could not be reached: {why}";

    /// <summary>
    /// A connection whose secure handshake failed before any certificate was seen (the second look at 28cff993, C5c, M1):
    /// a server that speaks plain http at an https address. Said in place of <see cref="CertificateNotTrusted"/>, since
    /// there is no certificate to trust.
    /// </summary>
    public static string NoHttps(string host) => $"The server at {host} did not answer over https. axChat speaks only https; a server without it is not used.";

    /// <summary>Why a connection was stopped before anything was sent: the server's certificate was neither verified by Windows nor the one trusted for it (CH-7.2, C5).</summary>
    public const string CertificateNotTrusted = "its certificate is not trusted, so the connection was stopped before the request went out";

    /// <summary>Why a connection was stopped when the server's handshake gave no certificate at all (the second look at 3f36a19a, L6): there is none to trust or not.</summary>
    public const string NoCertificate = "the server gave no certificate, so the connection was stopped before the request went out";

    /// <summary>
    /// Why a connection failed whose certificate was taken (the second look at 1efae85d, L3): the secure handshake failed
    /// after it, the server asking for a certificate of the client's or ending the handshake with an alert.
    /// </summary>
    public const string SecureConnectionFailed = "the secure connection failed after its certificate was accepted, before the request went out";

    /// <summary>The model list did not come within its time (CH-2.2).</summary>
    public static string NoAnswerIn(int seconds) => $"The server did not answer within {seconds} seconds";

    /// <summary>The reply's stream broke off before its end, the user not having stopped it.</summary>
    public const string BrokeOff = "The server closed the reply before its end";

    /// <summary>The model list's answer broke off while it was read (CH-2.3).</summary>
    public const string AnswerBrokeOff = "The server closed its answer before its end";

    /// <summary>The model list was cancelled: the window closed before the server answered.</summary>
    public const string Cancelled = "Cancelled before the server answered";

    /// <summary>The answer could not be read at all: the last guard of a reply (CH-4.6), which always ends.</summary>
    public const string Unreadable = "The server's answer could not be read";

    /// <summary>Session, Models at a server without llama.cpp's model management (CH-10.3): its <c>/models</c> is not there or is no list.</summary>
    public const string NoRouter = "This server has no model management: only llama.cpp's server started without a model, as axChat starts it, has one";

    /// <summary>A load or an unload of a name the router does not have (CH-10.3, load-unknown.http).</summary>
    public const string NoSuchModel = "The server has no model of that name";
}
