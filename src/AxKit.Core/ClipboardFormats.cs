namespace AxKit.Core;

/// <summary>
/// The names of the clipboard formats that mark a copy private (security rule SR-83; axPass PW-5.4, axClip CP-3.1,
/// axTemplate TP-4.3), written once: password managers set them so that Windows' clipboard history, the cloud
/// clipboard and clipboard monitors keep no copy. <c>AxKit.Forms/PrivateClipboard</c> sets them on a copy and reads
/// them back; axClip's policy keeps a copy out by them. Tested in <c>PrivateClipboardTests</c>.
/// </summary>
public static class ClipboardFormats
{
    /// <summary>The formats whose presence alone marks a copy as private: no clipboard history or monitor keeps it.</summary>
    public static readonly IReadOnlyList<string> Excluding = ["ExcludeClipboardContentFromMonitorProcessing", "Clipboard Viewer Ignore"];

    /// <summary>The format whose value 0 keeps a copy out of clipboard history (Windows' own history honours it too).</summary>
    public const string History = "CanIncludeInClipboardHistory";

    /// <summary>The format whose value 0 keeps a copy off the cloud clipboard.</summary>
    public const string Cloud = "CanUploadToCloudClipboard";
}
