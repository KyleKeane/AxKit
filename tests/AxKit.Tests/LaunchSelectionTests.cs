using AxKit.Core;
using AxKit.Forms;

namespace AxKit.Tests;

/// <summary>
/// The two rules of the launch sequence's take that need no window (docs/axKit/framework.md FW-6.5; security record
/// SR-104): the window in front is taken from only when it is no window of this process and, in a test run, only when
/// its process carries the run's mark and runs this very program file (<c>LaunchSelection.Takes</c> over
/// <c>ThisProgram.SameFile</c>); and the
/// focused element is read only when its top-level window is the window judged (<c>FocusedText.InWindow</c>).
/// <c>LaunchSequenceSourceTests</c> holds the code to these functions.
/// </summary>
[Trait("Holds", "user-privacy")]
public sealed class LaunchSelectionTests
{
    private const string Program = @"C:\Work\axkit\program\AxKit.exe";

    [Fact]
    public void Outside_a_test_run_any_window_but_one_of_this_process_is_taken_from()
    {
        Assert.True(LaunchSelection.Takes(ofThisProcess: false, testRun: false, frontOfRun: false, frontProgram: null, thisProgram: Program));
        Assert.True(LaunchSelection.Takes(ofThisProcess: false, testRun: false, frontOfRun: false, frontProgram: @"C:\Other\Editor.exe", thisProgram: Program));
        Assert.False(LaunchSelection.Takes(ofThisProcess: true, testRun: false, frontOfRun: false, frontProgram: Program, thisProgram: Program));
    }

    [Fact]
    public void In_a_test_run_only_a_window_of_the_run_s_own_program_file_is_taken_from()
    {
        // The run's own: its process carries the run's mark and runs the run's program file.
        Assert.True(LaunchSelection.Takes(ofThisProcess: false, testRun: true, frontOfRun: true, frontProgram: Program, thisProgram: Program));
        // Capitals aside, as Windows names a file.
        Assert.True(LaunchSelection.Takes(ofThisProcess: false, testRun: true, frontOfRun: true, frontProgram: Program.ToUpperInvariant(), thisProgram: Program));

        // The same program file in a process that is not the run's: the user's own axKit run from the same file.
        Assert.False(LaunchSelection.Takes(ofThisProcess: false, testRun: true, frontOfRun: false, frontProgram: Program, thisProgram: Program));

        // Another program, the user's own axKit in another folder among them, and a program that cannot be asked.
        Assert.False(LaunchSelection.Takes(ofThisProcess: false, testRun: true, frontOfRun: true, frontProgram: @"C:\Other\Editor.exe", thisProgram: Program));
        Assert.False(LaunchSelection.Takes(ofThisProcess: false, testRun: true, frontOfRun: true, frontProgram: @"D:\Apps\AxKit\AxKit.exe", thisProgram: Program));
        Assert.False(LaunchSelection.Takes(ofThisProcess: false, testRun: true, frontOfRun: true, frontProgram: null, thisProgram: Program));
        Assert.False(LaunchSelection.Takes(ofThisProcess: false, testRun: true, frontOfRun: true, frontProgram: Program, thisProgram: null));
        Assert.False(LaunchSelection.Takes(ofThisProcess: true, testRun: true, frontOfRun: true, frontProgram: Program, thisProgram: Program));
    }

    [Fact]
    public void The_same_program_file_is_the_same_full_path_ordinal_capitals_aside()
    {
        Assert.True(ThisProgram.SameFile(Program, @"c:\work\AXKIT\program\axkit.exe"));
        Assert.False(ThisProgram.SameFile(Program, @"C:\Work\axkit\program2\AxKit.exe"));
        Assert.False(ThisProgram.SameFile(Program, Program + " "));
        Assert.False(ThisProgram.SameFile(null, null));
        Assert.False(ThisProgram.SameFile(string.Empty, string.Empty));
        Assert.False(ThisProgram.SameFile(Program, null));
    }

    [Fact]
    public void The_focused_element_is_read_only_in_the_window_judged()
    {
        Assert.True(FocusedText.InWindow(elementRoot: 0x1234, window: 0x1234));
        Assert.False(FocusedText.InWindow(elementRoot: 0x5678, window: 0x1234));
        // No window judged, or an element in no window: nothing read.
        Assert.False(FocusedText.InWindow(elementRoot: 0, window: 0));
        Assert.False(FocusedText.InWindow(elementRoot: 0, window: 0x1234));
    }
}
