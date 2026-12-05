using System.Text;
using AxKit.Core.Transcript;

namespace AxChatCloud.Tests;

/// <summary>What the mirror tests share: their lines and the edits applied as the view applies them. The screen's fixtures, feeding and replays went with the screen on 2026-12-04.</summary>
internal static class TestHelpers
{
    /// <summary>A plain line for the mirror tests.</summary>
    public static Line L(string text) => new(0, LineKind.Plain, text);

    /// <summary>A line that continues the row before it (FR-3.2a).</summary>
    public static Line Joined(string text) => new(0, LineKind.Plain, text) { JoinedToPrevious = true };

    /// <summary>Applies a mirror update to a text the way the view applies it to the edit control.</summary>
    public static StringBuilder Apply(StringBuilder text, MirrorUpdate update)
    {
        foreach (var edit in update.Edits)
        {
            text.Remove(edit.Start, edit.OldLength).Insert(edit.Start, edit.Text);
        }

        return text;
    }
}
