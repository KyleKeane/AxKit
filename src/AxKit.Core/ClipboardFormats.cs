namespace AxKit.Core;

/// <summary>
/// The names of the clipboard formats that mark a copy private (security rule SR-83; axPass PW-5.4, axClipboard CP-3.1,
/// axTemplate TP-4.3), written once: password managers set them so that Windows' clipboard history, the cloud
/// clipboard and clipboard monitors keep no copy. <c>AxKit.Forms/PrivateClipboard</c> sets them on a copy and reads
/// them back; axClipboard's policy keeps a copy out by them. Tested in <c>PrivateClipboardTests</c>.
/// </summary>
public static class ClipboardFormats
{
    /// <summary>The formats whose presence alone marks a copy as private: no clipboard history or monitor keeps it.</summary>
    public static readonly IReadOnlyList<string> Excluding = ["ExcludeClipboardContentFromMonitorProcessing", "Clipboard Viewer Ignore"];

    /// <summary>The format whose value 0 keeps a copy out of clipboard history (Windows' own history honours it too).</summary>
    public const string History = "CanIncludeInClipboardHistory";

    /// <summary>The format whose value 0 keeps a copy off the cloud clipboard.</summary>
    public const string Cloud = "CanUploadToCloudClipboard";

    /// <summary>
    /// The rule of a private copy, pure, given what the clipboard carries: one of <see cref="Excluding"/>, or
    /// <see cref="History"/> or <see cref="Cloud"/> with the value 0 (null without the format; a value that is there and
    /// cannot be read is given as 0, the value that keeps a copy out). <c>AxKit.Forms/PrivateClipboard</c> and the
    /// window scripts' command line (<c>AxWorkflow.Core/ClipboardText</c>) both read it here.
    /// </summary>
    public static bool MarksPrivate(bool excludingFormat, int? history, int? cloud) => excludingFormat || history == 0 || cloud == 0;
}
