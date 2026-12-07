namespace AxKit.Core.Transcript;

/// <summary>
/// How much of a reply is spoken as it arrives: nothing, the first line of each message, or every line (axChatCloud
/// FR-7.4, axChatLocal CH-4.4). The settings keep it under the name <c>replySpeech</c> in both apps.
/// </summary>
public enum ReplySpeechMode
{
    None,

    /// <summary>The first row of each message: axChatCloud's <c>claude:</c> row, where Claude says what it is doing or what it found, an <c>error:</c> row and a <c>thinking:</c> row; axChatLocal's <c>ai:</c> row, the reply's first line.</summary>
    FirstLines,

    /// <summary>The first row and its unlabelled continuation rows; axChatCloud's tool output never.</summary>
    All,
}
