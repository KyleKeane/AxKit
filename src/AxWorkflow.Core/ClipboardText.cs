using System.Runtime.InteropServices;
using AxKit.Core;

namespace AxWorkflow.Core;

/// <summary>
/// What the clipboard held at one moment, before a run or at its end, as <see cref="ClipboardText.Read"/> found it under
/// one open of the clipboard: its text, null when it held no text and always null when <see cref="Private"/>; whether
/// it is taken as private, because it carried the marks of a private copy (<see cref="ClipboardFormats.MarksPrivate"/>)
/// or because it could not be opened (<see cref="Told"/> false), as <c>AxKit.Forms/PrivateClipboard.HoldsPrivateCopy</c>
/// takes a clipboard it cannot tell; whether it could be opened and told at all; and its sequence number, which changes
/// with every change of the clipboard.
/// </summary>
public sealed record ClipboardSeen(string? Text, bool Private, bool Told, uint Sequence);

/// <summary>What <see cref="ClipboardText.PutBack"/> does after a run: leaves the clipboard, takes what is on it off, or writes the text of before back.</summary>
public enum PutBackStep
{
    Leave,
    TakeOff,
    Write,
}

/// <summary>
/// The clipboard's text, read and written through Windows itself (docs/axKit/automation.md, tier 2). The run's desktop
/// shares the clipboard with the user's, and some scripts write it on purpose (axClipboard's), so the command line reads the
/// text before its first script and puts it back after its last. A clipboard that held no text before the run has a
/// script's text taken off it again, so that a test text is not what the user pastes next; a picture or files it held
/// before cannot be kept, since a script's text replaced them. A private copy (a password manager's marks,
/// <see cref="ClipboardFormats"/>), at the start or at the end of the run, and a clipboard that could not be opened, are
/// never read and never written back: a clipboard nothing changed is left as it is, and otherwise what is on it at the
/// end is taken off.
/// </summary>
public static class ClipboardText
{
    private const uint CF_UNICODETEXT = 13;
    private const uint GMEM_MOVEABLE = 0x0002;

    [DllImport("user32.dll")]
    private static extern uint GetClipboardSequenceNumber();

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern uint RegisterClipboardFormat(string name);

    [DllImport("kernel32.dll")]
    private static extern nuint GlobalSize(nint memory);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool OpenClipboard(nint owner);

    [DllImport("user32.dll")]
    private static extern bool CloseClipboard();

    [DllImport("user32.dll")]
    private static extern bool EmptyClipboard();

    [DllImport("user32.dll")]
    private static extern bool IsClipboardFormatAvailable(uint format);

    [DllImport("user32.dll")]
    private static extern nint GetClipboardData(uint format);

    [DllImport("user32.dll")]
    private static extern nint SetClipboardData(uint format, nint memory);

    [DllImport("kernel32.dll")]
    private static extern nint GlobalAlloc(uint flags, nuint bytes);

    [DllImport("kernel32.dll")]
    private static extern nint GlobalFree(nint memory);

    [DllImport("kernel32.dll")]
    private static extern nint GlobalLock(nint memory);

    [DllImport("kernel32.dll")]
    private static extern bool GlobalUnlock(nint memory);

    /// <summary>
    /// What the clipboard holds now, before a run and at its end alike, under one open of the clipboard: the marks of a
    /// private copy are asked first, and the text is read only when it carries none. A clipboard that could not be
    /// opened is taken as private and nothing of it is read; its sequence number is then read after the tries.
    /// </summary>
    public static ClipboardSeen Read()
    {
        if (!Open())
        {
            return new ClipboardSeen(null, true, false, GetClipboardSequenceNumber());
        }

        try
        {
            var sequence = GetClipboardSequenceNumber();
            var excluding = ClipboardFormats.Excluding.Any(name => IsClipboardFormatAvailable(RegisterClipboardFormat(name)));
            // Security rule SR-123: The window scripts' command line reads no text of a copy marked private.
            if (ClipboardFormats.MarksPrivate(excluding, FlagValue(ClipboardFormats.History), FlagValue(ClipboardFormats.Cloud)))
            {
                return new ClipboardSeen(null, true, true, sequence);
            }

            return new ClipboardSeen(TextOfOpen(), false, true, sequence);
        }
        finally
        {
            CloseClipboard();
        }
    }

    /// <summary>The text of the clipboard this process holds open, or null without text.</summary>
    private static string? TextOfOpen()
    {
        if (!IsClipboardFormatAvailable(CF_UNICODETEXT))
        {
            return null;
        }

        var memory = GetClipboardData(CF_UNICODETEXT);
        var pointer = memory == 0 ? 0 : GlobalLock(memory);
        if (pointer == 0)
        {
            return null;
        }

        try
        {
            return Marshal.PtrToStringUni(pointer);
        }
        finally
        {
            GlobalUnlock(memory);
        }
    }

    /// <summary>
    /// The value of a format that holds a number in its first four bytes, of the clipboard this process holds open; null
    /// without the format, and 0 for a value that is there and cannot be read, the value that keeps a copy out (as
    /// <c>AxKit.Forms/PrivateClipboard.FlagValue</c> reads it).
    /// </summary>
    private static int? FlagValue(string format)
    {
        var id = RegisterClipboardFormat(format);
        if (!IsClipboardFormatAvailable(id))
        {
            return null;
        }

        var data = GetClipboardData(id);
        var pointer = data == 0 ? 0 : GlobalLock(data);
        if (pointer == 0)
        {
            return 0;
        }

        try
        {
            return GlobalSize(data) >= sizeof(int) ? Marshal.ReadInt32(pointer) : 0;
        }
        finally
        {
            GlobalUnlock(data);
        }
    }

    /// <summary>Puts the text on the clipboard in place of what is there; false when the clipboard could not be opened or written.</summary>
    public static bool Write(string text)
    {
        if (!Open())
        {
            return false;
        }

        try
        {
            var bytes = (text.Length + 1) * 2;
            var memory = GlobalAlloc(GMEM_MOVEABLE, (nuint)bytes);
            var pointer = memory == 0 ? 0 : GlobalLock(memory);
            if (pointer == 0)
            {
                return false;
            }

            Marshal.Copy(text.ToCharArray(), 0, pointer, text.Length);
            Marshal.WriteInt16(pointer, text.Length * 2, 0);
            GlobalUnlock(memory);
            EmptyClipboard();
            if (SetClipboardData(CF_UNICODETEXT, memory) == 0)
            {
                // The memory is Windows' only once it took it.
                GlobalFree(memory);
                return false;
            }

            return true;
        }
        finally
        {
            CloseClipboard();
        }
    }

    /// <summary>
    /// Puts back the text <see cref="Read"/> gave before the run, when the clipboard no longer holds it, by
    /// <see cref="StepOf"/>: the clipboard of now is read by the same <see cref="Read"/>, so that a copy private now is
    /// not read either, and a private copy is never written back. Returns what it did, one line for the console
    /// (<see cref="Said"/>).
    /// </summary>
    public static string PutBack(ClipboardSeen before)
    {
        var now = Read();
        var step = StepOf(before, now);
        var done = step switch
        {
            PutBackStep.TakeOff => Clear(),
            PutBackStep.Write => Write(before.Text!),
            _ => true,
        };
        return Said(before, now, step, done);
    }

    /// <summary>
    /// What <see cref="PutBack"/> does, pure: nothing when the clipboard's sequence number is the one of before (nothing
    /// changed it during the run, so what is there is what was there); else, when the clipboard was taken as private
    /// before or is now (a private copy, or one that could not be opened), what is on it is taken off unread and nothing
    /// of before is written back, since a script's test secret and the user's own copy cannot be told apart and leaving
    /// a secret on the clipboard is the worse error; after no text, a text now is taken off; after a text, it is written
    /// back unless the clipboard holds it still.
    /// </summary>
    public static PutBackStep StepOf(ClipboardSeen before, ClipboardSeen now)
    {
        if (now.Sequence == before.Sequence)
        {
            return PutBackStep.Leave;
        }

        // Security rule SR-123: The window scripts' command line reads no text of a copy marked private.
        if (before.Private || now.Private)
        {
            return PutBackStep.TakeOff;
        }

        if (before.Text is null)
        {
            // What was there before, if anything (a picture, files), the script replaced and is gone.
            return now.Text is null ? PutBackStep.Leave : PutBackStep.TakeOff;
        }

        return now.Text == before.Text ? PutBackStep.Leave : PutBackStep.Write;
    }

    /// <summary>
    /// The console's line of what <see cref="PutBack"/> did: the step taken, whether taking off or writing back worked,
    /// and why, in words true whoever changed the clipboard during the run.
    /// </summary>
    public static string Said(ClipboardSeen before, ClipboardSeen now, PutBackStep step, bool done)
    {
        if (step == PutBackStep.Write)
        {
            return done ? TextBack : TextNotBack;
        }

        if (step == PutBackStep.Leave)
        {
            if (!before.Told)
            {
                return UntoldLeft;
            }

            if (before.Private)
            {
                return PrivateLeft;
            }

            return before.Text is null ? NoTextLeft : TextLeft;
        }

        if (!before.Told)
        {
            return done ? UntoldTakenOff : UntoldNotTakenOff;
        }

        if (before.Private)
        {
            return done ? PrivateTakenOff : PrivateNotTakenOff;
        }

        if (!now.Told)
        {
            return done ? UntoldNowTakenOff : UntoldNowNotTakenOff;
        }

        if (now.Private)
        {
            return done ? PrivateNowTakenOff : PrivateNowNotTakenOff;
        }

        return done ? NoTextTakenOff : NoTextNotTakenOff;
    }

    /// <summary>The line after a text of before that the clipboard still holds.</summary>
    public const string TextLeft = "The clipboard's text is as it was before the run.";

    /// <summary>The line after a text of before written back.</summary>
    public const string TextBack = "The clipboard's text of before the run is back.";

    /// <summary>The line after a text of before that could not be written back.</summary>
    public const string TextNotBack = "The clipboard's text of before the run could not be put back.";

    /// <summary>The line after no text before and none now.</summary>
    public const string NoTextLeft = "The clipboard held no text before the run and holds none now.";

    /// <summary>The line after no text before, when the text on the clipboard at the end was taken off.</summary>
    public const string NoTextTakenOff = "The clipboard held no text before the run: the text on it at the end was taken off.";

    /// <summary>The line after no text before, when the text on the clipboard at the end could not be taken off.</summary>
    public const string NoTextNotTakenOff = "The clipboard held no text before the run; the text on it at the end could not be taken off.";

    /// <summary>The line after a private copy that nothing changed during the run.</summary>
    public const string PrivateLeft = "The clipboard held a private copy before the run and nothing changed it: it is left as it is.";

    /// <summary>The line after a private copy of before, when what was on the clipboard at the end was taken off.</summary>
    public const string PrivateTakenOff = "The clipboard held a private copy before the run, which is never put back: what was on the clipboard at the end was taken off.";

    /// <summary>The line after a private copy of before, when what was on the clipboard at the end could not be taken off.</summary>
    public const string PrivateNotTakenOff = "The clipboard held a private copy before the run, which is never put back; what was on the clipboard at the end could not be taken off.";

    /// <summary>The line after a clipboard that could not be opened before the run and that nothing changed.</summary>
    public const string UntoldLeft = "The clipboard could not be opened before the run, so it was taken as private, and nothing changed it: it is left as it is.";

    /// <summary>The line after a clipboard that could not be opened before the run, when what was on it at the end was taken off.</summary>
    public const string UntoldTakenOff = "The clipboard could not be opened before the run, so it was taken as private and nothing of it is put back: what was on the clipboard at the end was taken off.";

    /// <summary>The line after a clipboard that could not be opened before the run, when what was on it at the end could not be taken off.</summary>
    public const string UntoldNotTakenOff = "The clipboard could not be opened before the run, so it was taken as private and nothing of it is put back; what was on the clipboard at the end could not be taken off.";

    /// <summary>The line after a private copy found at the end of the run, taken off unread.</summary>
    public const string PrivateNowTakenOff = "The clipboard held a private copy at the end of the run, which was not read: it was taken off, and nothing was put back in its place.";

    /// <summary>The line after a private copy found at the end of the run that could not be taken off.</summary>
    public const string PrivateNowNotTakenOff = "The clipboard held a private copy at the end of the run, which was not read; it could not be taken off.";

    /// <summary>The line after a clipboard that could not be opened at the end of the run, taken off unread.</summary>
    public const string UntoldNowTakenOff = "The clipboard could not be opened at the end of the run, so it was taken as private and not read: what was on it was taken off, and nothing was put back in its place.";

    /// <summary>The line after a clipboard that could not be opened at the end of the run and could not be taken off.</summary>
    public const string UntoldNowNotTakenOff = "The clipboard could not be opened at the end of the run, so it was taken as private and not read; it could not be taken off.";

    /// <summary>Empties the clipboard; false when it could not be opened.</summary>
    public static bool Clear()
    {
        if (!Open())
        {
            return false;
        }

        try
        {
            return EmptyClipboard();
        }
        finally
        {
            CloseClipboard();
        }
    }

    /// <summary>Another program may hold the clipboard for a moment: ten tries, 50 ms apart.</summary>
    private static bool Open()
    {
        for (var attempt = 0; attempt < 10; attempt++)
        {
            if (OpenClipboard(0))
            {
                return true;
            }

            Thread.Sleep(50);
        }

        return false;
    }
}
