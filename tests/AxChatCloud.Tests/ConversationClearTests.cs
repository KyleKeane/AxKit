using AxChatCloud.Core.Streaming;

namespace AxChatCloud.Tests;

/// <summary>
/// Clear the conversation (SPEC.md FR-2.13): refused while Claude is stopped or something waits on the user, at once
/// while Claude is idle, and while a turn runs it waits for the turn's end and its Done, so that the turn's last text
/// is said before the cleared line.
/// </summary>
[Trait("Holds", "answers")]
public class ConversationClearTests
{
    [Fact]
    public void A_stopped_Claude_refuses_the_clear_whatever_else_holds()
    {
        Assert.Equal(ClearStep.Stopped, ConversationClear.At(running: false, asked: false, working: false));
        Assert.Equal(ClearStep.Stopped, ConversationClear.At(running: false, asked: true, working: true));
    }

    [Fact]
    public void A_question_that_waits_on_the_user_refuses_the_clear_also_in_a_turn()
    {
        Assert.Equal(ClearStep.Asked, ConversationClear.At(running: true, asked: true, working: false));
        Assert.Equal(ClearStep.Asked, ConversationClear.At(running: true, asked: true, working: true));
    }

    [Fact]
    public void An_idle_Claude_is_cleared_at_once_and_a_running_turn_makes_the_clear_wait()
    {
        Assert.Equal(ClearStep.Now, ConversationClear.At(running: true, asked: false, working: false));
        Assert.Equal(ClearStep.Waits, ConversationClear.At(running: true, asked: false, working: true));
    }

    [Theory]
    [InlineData(true, false, true, false)]
    [InlineData(true, false, false, true)]
    [InlineData(true, true, false, false)]
    [InlineData(false, false, false, false)]
    public void A_waiting_clear_does_not_go_while_the_turn_runs_its_Done_is_owed_a_question_waits_or_Claude_stopped(bool running, bool asked, bool working, bool doneOwed)
    {
        Assert.False(ConversationClear.Due(running, asked, working, doneOwed));
    }

    [Fact]
    public void A_waiting_clear_goes_once_the_turn_has_ended_and_its_Done_is_said()
    {
        Assert.True(ConversationClear.Due(running: true, asked: false, working: false, doneOwed: false));
    }

    /// <summary>
    /// A clear that waits never outlives what the user does next (the second reader's findings of 2026-12-20: a message
    /// sent while it waited kept the turn going, and the clear then took that message's exchange away with no word; an
    /// interrupt sent it at once, before the reply lines held back were said): the typed command takes its place, any
    /// other message, an interrupt and a stop drop it with a line that says why.
    /// </summary>
    [Fact]
    public void A_waiting_clear_is_dropped_by_the_users_next_message_an_interrupt_and_a_stop_each_said_with_why()
    {
        Assert.True(ConversationClear.TakesItsPlace("/clear"));
        Assert.True(ConversationClear.TakesItsPlace(" /clear "));
        Assert.False(ConversationClear.TakesItsPlace("/clear and then go on"));
        Assert.False(ConversationClear.TakesItsPlace("Go on"));
        Assert.Equal(
            "Clear the conversation waited for Claude to finish, and is dropped: you sent a message. Nothing was cleared.",
            ConversationClear.DroppedLine(ConversationClear.DroppedByMessage));
        var input = SourceTexts.Member("src/AxChatCloud/MainForm.Input.cs", "private void SendInput()");
        var dropped = input.IndexOf("DropWaitingClearFor(text);", StringComparison.Ordinal);
        Assert.True(dropped >= 0 && dropped < input.IndexOf("WriteMessage(text, said: true);", StringComparison.Ordinal), "A message drops the waiting clear before it is written.");
        Assert.Contains("ForgetWaitingClear(ConversationClear.DroppedByMessage);", SourceTexts.Member("src/AxChatCloud/MainForm.Input.cs", "private void DropWaitingClearFor(string message)"), StringComparison.Ordinal);
        var interrupt = SourceTexts.Member("src/AxChatCloud/MainForm.Input.cs", "private void Interrupt()");
        var atInterrupt = interrupt.IndexOf("ForgetWaitingClear(ConversationClear.DroppedByInterrupt);", StringComparison.Ordinal);
        Assert.True(atInterrupt >= 0 && atInterrupt < interrupt.IndexOf("StreamInterrupt();", StringComparison.Ordinal), "An interrupt drops the waiting clear before the turn ends.");
        Assert.Contains("ForgetWaitingClear(ConversationClear.DroppedStopped);", SourceTexts.Member("src/AxChatCloud/MainForm.Process.cs", "protected override void StopProcess(bool terminateAtOnce = false)"), StringComparison.Ordinal);
    }

    /// <summary>
    /// The command by the window asks the tools' question check first, as a message does, and goes by the typed
    /// command's own way: the stream's holds, then the one method that writes a message, which the field's Enter and
    /// the clear alone call.
    /// </summary>
    [Fact]
    public void The_clear_passes_the_question_check_and_the_streams_holds_and_a_message_is_written_by_two_callers_alone()
    {
        var clear = SourceTexts.Member("src/AxChatCloud/MainForm.Input.cs", "private void ClearConversation()").ReplaceLineEndings("\n");
        var check = clear.IndexOf("if (ProgramAsks && ToolDoor.QuestionCheck() is not null)\n        {\n            return;", StringComparison.Ordinal);
        Assert.True(check >= 0 && check < clear.IndexOf("ConversationClear.At(", StringComparison.Ordinal), "The question check comes first.");
        var send = SourceTexts.Member("src/AxChatCloud/MainForm.Input.cs", "private void SendClear(bool said)");
        Assert.True(send.IndexOf("StreamHolds(ConversationClear.Command)", StringComparison.Ordinal) is var holds and >= 0 && holds < send.IndexOf("WriteMessage(", StringComparison.Ordinal), "The stream's holds come before the write.");
        var calls = 0;
        foreach (var file in Directory.GetFiles(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxChatCloud"), "MainForm*.cs"))
        {
            calls += File.ReadAllText(file).Split("WriteMessage(").Length - 1;
        }

        // The declaration, SendInput's call and SendClear's.
        Assert.Equal(3, calls);
    }

    [Fact]
    public void The_command_is_Claude_Codes_clear_which_the_model_takes_as_a_command()
    {
        // The same text a typed /clear is, so that it goes by the typed command's way (stream-mode.md SM-5.5).
        Assert.Equal(TypedText.Command, new StreamModel().TypedTextOf(ConversationClear.Command));
    }

    [Fact]
    public void The_command_is_taken_from_the_clear_entry_of_the_slash_command_table_and_cannot_differ_from_it()
    {
        // Rule 12: what is sent to Claude Code comes from one place; the table is that place, the command its slash and name.
        var entry = Assert.Single(AxChatCloud.Core.Transcript.SlashCommands.All, command => command.Name == "clear");
        Assert.Equal("/" + entry.Name, ConversationClear.Command);
        Assert.Equal("/clear", ConversationClear.Command);
    }
}
