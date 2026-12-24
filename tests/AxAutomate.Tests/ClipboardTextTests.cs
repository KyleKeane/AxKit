using System.Text.RegularExpressions;
using AxAutomate.Core;
using AxKit.Core;

namespace AxAutomate.Tests;

/// <summary>
/// The clipboard kept around a run of the window scripts' command line (<see cref="ClipboardText"/>; docs/axKit/automation.md,
/// "The user's clipboard kept"): a private copy, marked by a password manager (<see cref="ClipboardFormats"/>), at the
/// start or at the end of a run, and a clipboard that could not be opened, are never read and never written back. Only
/// the rule is tested: the clipboard is the user's while the tests run.
/// </summary>
[Trait("Holds", "secrets")]
public sealed class ClipboardTextTests
{
    private static ClipboardSeen Seen(string? text, uint sequence) => new(text, false, true, sequence);

    private static ClipboardSeen PrivateCopy(uint sequence) => new(null, true, true, sequence);

    private static ClipboardSeen Untold(uint sequence) => new(null, true, false, sequence);

    [Fact]
    public void Not_private_before_nor_now_puts_the_text_of_before_back_and_takes_a_text_after_none_off()
    {
        var text = Seen("the user's text", 7);
        Assert.Equal(PutBackStep.Leave, ClipboardText.StepOf(text, Seen("the user's text", 7)));
        Assert.Equal(PutBackStep.Leave, ClipboardText.StepOf(text, Seen("the user's text", 9)));
        Assert.Equal(ClipboardText.TextLeft, ClipboardText.Said(text, Seen("the user's text", 9), PutBackStep.Leave, true));
        Assert.Equal(PutBackStep.Write, ClipboardText.StepOf(text, Seen("a script's text", 9)));
        Assert.Equal(PutBackStep.Write, ClipboardText.StepOf(text, Seen(null, 9)));
        Assert.Equal(ClipboardText.TextBack, ClipboardText.Said(text, Seen(null, 9), PutBackStep.Write, true));
        Assert.Equal(ClipboardText.TextNotBack, ClipboardText.Said(text, Seen(null, 9), PutBackStep.Write, false));

        var none = Seen(null, 7);
        Assert.Equal(PutBackStep.Leave, ClipboardText.StepOf(none, Seen(null, 9)));
        Assert.Equal(ClipboardText.NoTextLeft, ClipboardText.Said(none, Seen(null, 9), PutBackStep.Leave, true));
        Assert.Equal(PutBackStep.TakeOff, ClipboardText.StepOf(none, Seen("a text", 9)));
        Assert.Equal(ClipboardText.NoTextTakenOff, ClipboardText.Said(none, Seen("a text", 9), PutBackStep.TakeOff, true));
        Assert.Equal(ClipboardText.NoTextNotTakenOff, ClipboardText.Said(none, Seen("a text", 9), PutBackStep.TakeOff, false));
    }

    [Fact]
    public void A_private_copy_of_before_that_nothing_changed_is_left()
    {
        var before = PrivateCopy(40);
        Assert.Equal(PutBackStep.Leave, ClipboardText.StepOf(before, PrivateCopy(40)));
        Assert.Equal(ClipboardText.PrivateLeft, ClipboardText.Said(before, PrivateCopy(40), PutBackStep.Leave, true));
    }

    [Fact]
    public void A_private_copy_of_before_is_never_written_back_and_what_is_there_at_the_end_is_taken_off()
    {
        var before = PrivateCopy(40);
        Assert.Equal(PutBackStep.TakeOff, ClipboardText.StepOf(before, Seen(null, 41)));
        Assert.Equal(PutBackStep.TakeOff, ClipboardText.StepOf(before, Seen("a text", 41)));
        Assert.Equal(PutBackStep.TakeOff, ClipboardText.StepOf(before, PrivateCopy(41)));
        Assert.Equal(PutBackStep.TakeOff, ClipboardText.StepOf(before, Untold(41)));
        Assert.Equal(ClipboardText.PrivateTakenOff, ClipboardText.Said(before, Seen("a text", 41), PutBackStep.TakeOff, true));
        Assert.Equal(ClipboardText.PrivateNotTakenOff, ClipboardText.Said(before, Seen("a text", 41), PutBackStep.TakeOff, false));
    }

    [Fact]
    public void A_copy_private_at_the_end_is_taken_off_unread_and_nothing_written_in_its_place()
    {
        // Read gives no text of a private copy, so the step is decided without it: neither the text of before written
        // over it nor the copy left there.
        foreach (var before in new[] { Seen("the user's text", 7), Seen(null, 7) })
        {
            Assert.Equal(PutBackStep.TakeOff, ClipboardText.StepOf(before, PrivateCopy(9)));
            Assert.Equal(ClipboardText.PrivateNowTakenOff, ClipboardText.Said(before, PrivateCopy(9), PutBackStep.TakeOff, true));
            Assert.Equal(ClipboardText.PrivateNowNotTakenOff, ClipboardText.Said(before, PrivateCopy(9), PutBackStep.TakeOff, false));

            // A clipboard that could not be opened at the end is taken as private, unless nothing changed it.
            Assert.Equal(PutBackStep.TakeOff, ClipboardText.StepOf(before, Untold(9)));
            Assert.Equal(ClipboardText.UntoldNowTakenOff, ClipboardText.Said(before, Untold(9), PutBackStep.TakeOff, true));
            Assert.Equal(ClipboardText.UntoldNowNotTakenOff, ClipboardText.Said(before, Untold(9), PutBackStep.TakeOff, false));
            Assert.Equal(PutBackStep.Leave, ClipboardText.StepOf(before, Untold(7)));
        }
    }

    [Fact]
    public void A_clipboard_that_could_not_be_told_before_is_taken_as_private()
    {
        var before = Untold(40);
        Assert.Equal(PutBackStep.Leave, ClipboardText.StepOf(before, Seen("a text", 40)));
        Assert.Equal(ClipboardText.UntoldLeft, ClipboardText.Said(before, Seen("a text", 40), PutBackStep.Leave, true));
        Assert.Equal(PutBackStep.TakeOff, ClipboardText.StepOf(before, Seen("a text", 41)));
        Assert.Equal(PutBackStep.TakeOff, ClipboardText.StepOf(before, Seen(null, 41)));
        Assert.Equal(PutBackStep.TakeOff, ClipboardText.StepOf(before, PrivateCopy(41)));
        Assert.Equal(ClipboardText.UntoldTakenOff, ClipboardText.Said(before, Seen("a text", 41), PutBackStep.TakeOff, true));
        Assert.Equal(ClipboardText.UntoldNotTakenOff, ClipboardText.Said(before, Seen("a text", 41), PutBackStep.TakeOff, false));
    }

    [Fact]
    public void A_copy_is_private_by_an_excluding_format_or_a_value_of_zero()
    {
        Assert.False(ClipboardFormats.MarksPrivate(excludingFormat: false, history: null, cloud: null));
        Assert.True(ClipboardFormats.MarksPrivate(excludingFormat: true, history: null, cloud: null));
        Assert.True(ClipboardFormats.MarksPrivate(excludingFormat: false, history: 0, cloud: null));
        Assert.True(ClipboardFormats.MarksPrivate(excludingFormat: false, history: null, cloud: 0));
        Assert.False(ClipboardFormats.MarksPrivate(excludingFormat: false, history: 1, cloud: 1));
    }

    [Fact]
    public void Read_takes_no_text_of_a_private_copy_at_either_end()
    {
        // Read off the source, comments taken out: the marks are asked through the bundle's one rule before any text is
        // read, a private copy and a clipboard that could not be opened give no text, PutBack reads the clipboard of
        // the end through the same Read and nowhere else, and a value that is there and cannot be read is 0, the value
        // that keeps a copy out.
        var read = Code("public static ClipboardSeen Read()");
        var marks = read.IndexOf("ClipboardFormats.MarksPrivate(", StringComparison.Ordinal);
        Assert.True(marks > 0);
        Assert.Equal(1, Count(read, "TextOfOpen()"));
        Assert.True(read.IndexOf("TextOfOpen()", StringComparison.Ordinal) > marks);
        Assert.Contains("return new ClipboardSeen(null, true, true, sequence);", read, StringComparison.Ordinal);
        Assert.Contains("return new ClipboardSeen(null, true, false, GetClipboardSequenceNumber());", read, StringComparison.Ordinal);

        var putBack = Code("public static string PutBack(ClipboardSeen before)");
        Assert.Contains("var now = Read();", putBack, StringComparison.Ordinal);
        Assert.Contains("StepOf(before, now)", putBack, StringComparison.Ordinal);
        Assert.DoesNotContain("TextOfOpen", putBack, StringComparison.Ordinal);
        Assert.DoesNotContain("GetClipboardSequenceNumber", putBack, StringComparison.Ordinal);

        // The text is read in Read alone.
        var file = Regex.Replace(File.ReadAllText(SourcePath).ReplaceLineEndings("\n"), "//.*$", string.Empty, RegexOptions.Multiline);
        Assert.Equal(2, Count(file, "TextOfOpen()"));
        Assert.Contains("if (pointer == 0)\n        {\n            return 0;\n        }", Code("private static int? FlagValue(string format)"), StringComparison.Ordinal);
    }

    private static readonly string SourcePath = Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxAutomate.Core", "ClipboardText.cs");

    /// <summary>A member's text of ClipboardText.cs with every line comment and doc comment taken out, so that a word in a comment counts for nothing.</summary>
    private static string Code(string signature) =>
        Regex.Replace(SourceTexts.Member("src/AxAutomate.Core/ClipboardText.cs", signature), "//.*$", string.Empty, RegexOptions.Multiline).ReplaceLineEndings("\n");

    private static int Count(string text, string part) => Regex.Matches(text, Regex.Escape(part)).Count;
}
