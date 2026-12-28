using System.Reflection;
using System.Windows.Forms;
using AxKit.Core;
using AxKit.Forms;

namespace AxKit.Tests;

/// <summary>
/// The question area's rules for a key that answers (<see cref="ControlArea"/>, <see cref="KeyHold"/>;
/// docs/axKit/SPEC.md AX-6.4), played with the key messages Windows sends (<see cref="KeyMessages"/>) to the area's
/// own control, which has a handle and no window on screen: a press and a repeat are told apart by the message's own
/// bit, the focus arrives by the message that says so, and the clock is the test's. <see cref="ControlAreaHoldTests"/>
/// holds the same rules on the key's event, with the callers' table. These play what would otherwise go wrong: the hold
/// ending at the very moment the window puts the focus on a question (rule 3 of <see cref="KeyHold"/>), a repeat of a
/// screen's own letter answering again, and a held list swallowing Shift with a letter and a punctuation mark
/// without a sound.
/// </summary>
[Trait("Holds", "answers")]
[Collection(nameof(ForegroundTaken))]
public sealed class ControlAreaKeyMessageTests
{
    /// <summary>A clock the test moves.</summary>
    private long _now = 100_000;

    /// <summary>How often a held key was heard.</summary>
    private int _heard;

    private ControlArea Area() => new(() => _now, () => _heard++);

    /// <summary>The control the area shows, with its handle made, so that it takes messages.</summary>
    private static Control Shown(ControlArea area)
    {
        var control = area.Current!;
        Assert.NotEqual(0, control.Handle);
        return control;
    }

    /// <summary>
    /// A question arrives while the focus is in the conversation; the window puts the focus on its list a second later,
    /// and were the hold counted only from the question's arrival, it would end at that very moment, and the Enter the
    /// user types in the conversation then would answer it. The hold counts again from when the focus arrives.
    /// </summary>
    [Fact]
    public void The_hold_counts_again_from_when_the_focus_arrives()
    {
        using var area = Area();
        var chosen = 0;
        var escaped = 0;
        area.ShowList("Create file beta.txt?", ["1. Yes", "2. No"], 0, null, focus: false, hold: true, byItself: true, (_, _) => chosen++, () => escaped++);
        var list = Shown(area);

        // A second after it was shown its first moment is over, and the window moves the focus onto it.
        _now += KeyHold.DefaultMs;
        Assert.False(area.Holding);
        KeyMessages.Focus(list);
        Assert.True(area.Holding);
        KeyMessages.Press(list, Keys.Enter);
        KeyMessages.Press(list, Keys.Escape);
        _now += KeyHold.DefaultMs - 1;
        KeyMessages.Press(list, Keys.Enter);
        Assert.Equal(0, chosen);
        Assert.Equal(0, escaped);
        Assert.Equal(3, _heard);

        // A second after the focus came, the key answers: Ctrl+Enter at once (a plain Enter would charge first).
        _now += 1;
        KeyMessages.Press(list, Keys.Control | Keys.Enter);
        Assert.Equal(1, chosen);
        Assert.Equal(3, _heard);
    }

    /// <summary>
    /// Whoever moves the focus: a notice that closes over the question, the window becoming the active one, the
    /// user's own focus key. Each arrival starts the moment again, and never shortens a hold that runs longer.
    /// </summary>
    [Fact]
    public void Every_arrival_of_the_focus_starts_the_moment_again_and_shortens_nothing()
    {
        using var area = Area();
        var entered = 0;
        area.ShowField("You chose Other. Your answer", focus: false, hold: true, _ => entered++, () => { });
        var field = Shown(area);
        _now += 60_000;
        KeyMessages.Focus(field);
        _now += 500;
        KeyMessages.Focus(field);
        _now += KeyHold.DefaultMs - 1;
        KeyMessages.Press(field, Keys.Enter);
        Assert.Equal(0, entered);
        _now += 1;
        KeyMessages.Press(field, Keys.Enter);
        Assert.Equal(1, entered);

        // The answer is on its way for three seconds; the focus coming back meanwhile leaves those three seconds.
        area.Hold(3_000);
        _now += 100;
        KeyMessages.Focus(field);
        _now += 2_899;
        KeyMessages.Press(field, Keys.Enter);
        Assert.Equal(1, entered);
        _now += 1;
        KeyMessages.Press(field, Keys.Enter);
        Assert.Equal(2, entered);
    }

    /// <summary>
    /// A control the user opened with a command of their own (Go to line, the recent commands) starts no hold when
    /// shown and none when the focus arrives: its first keys are meant for it, and ordinary use must not wait.
    /// </summary>
    [Fact]
    public void A_control_the_user_opened_starts_no_hold_when_the_focus_arrives_either()
    {
        using var area = Area();
        var chosen = 0;
        area.ShowList("Recent commands", ["dir", "git status"], 0, null, focus: false, hold: false, byItself: false, (_, _) => chosen++, () => { });
        var list = Shown(area);
        Assert.False(area.Arrived);
        KeyMessages.Focus(list);
        Assert.False(area.Holding);
        KeyMessages.Press(list, Keys.Enter);
        Assert.Equal(1, chosen);
        Assert.Equal(0, _heard);

        // Opened by a command run through axKit Tools, it counts as arrived by itself: held now, and again at the focus.
        area.HoldAsArrived();
        Assert.True(area.Arrived);
        _now += KeyHold.DefaultMs;
        Assert.False(area.Holding);
        KeyMessages.Focus(list);
        KeyMessages.Press(list, Keys.Enter);
        Assert.Equal(1, chosen);
        Assert.Equal(1, _heard);
        _now += KeyHold.DefaultMs;
        // An AI made it appear: its first Enter only charges, the next answers (AX-6.4).
        KeyMessages.Press(list, Keys.Enter);
        KeyMessages.Release(list, Keys.Enter);
        Assert.Equal(1, chosen);
        KeyMessages.Press(list, Keys.Enter);
        Assert.Equal(2, chosen);

        // Whether the control shown arrived by itself ends with it.
        area.Clear();
        Assert.False(area.Arrived);
    }

    /// <summary>
    /// A repeat is not a press, read off the message itself: Enter, Escape, Space, a screen's own letter and a digit
    /// that arrive with "the key was down already" do nothing, long after any hold, and say nothing; the same key let
    /// go and pressed again acts (a repeat of a screen's letter would otherwise send its key again).
    /// </summary>
    [Fact]
    public void A_repeat_of_any_key_that_answers_does_nothing_and_a_press_does()
    {
        using var area = Area();
        var chosen = 0;
        var escaped = 0;
        var letters = 0;
        area.ShowList("Status", ["Version 1", "Discard (d)"], 0, [], focus: false, hold: true, byItself: true, (_, _) => chosen++, () => escaped++,
            letter: key =>
            {
                letters++;
                return key == 'd';
            });
        var list = (CheckedListBox)Shown(area);
        _now += 60_000;
        for (var i = 0; i < 30; i++)
        {
            KeyMessages.Press(list, Keys.Enter, repeat: true);
            KeyMessages.Press(list, Keys.Escape, repeat: true);
            KeyMessages.Press(list, Keys.Space, repeat: true);
            KeyMessages.Press(list, Keys.D, repeat: true);
            KeyMessages.Press(list, Keys.D2, repeat: true);
            KeyMessages.Press(list, Keys.Shift | Keys.D, repeat: true);
            _now += 33;
        }

        Assert.Equal(0, chosen);
        Assert.Equal(0, escaped);
        Assert.Equal(0, letters);
        Assert.Empty(list.CheckedIndices);
        Assert.Equal(0, _heard);

        // The arrows repeat as they always did.
        KeyMessages.Press(list, Keys.Down, repeat: true);
        Assert.Equal(1, list.SelectedIndex);

        KeyMessages.Press(list, Keys.D);
        // A press of Space is let through, and its character ticks the answer (a repeat's key message is taken, so
        // that its character never comes).
        KeyMessages.Press(list, Keys.Space);
        KeyMessages.Type(list, ' ');
        KeyMessages.Press(list, Keys.Control | Keys.Enter);
        // Shift+Escape leaves at once (a plain Escape would charge leaving first: the tests of the charge below).
        KeyMessages.Press(list, Keys.Shift | Keys.Escape);
        Assert.Equal(1, letters);
        Assert.Single(list.CheckedIndices);
        Assert.Equal(1, chosen);
        Assert.Equal(1, escaped);
    }

    /// <summary>
    /// In a field a repeat of Enter or Escape does nothing either, and what is typed repeats as text does.
    /// </summary>
    [Fact]
    public void In_a_field_a_repeat_of_Enter_sends_nothing_and_typed_characters_repeat()
    {
        using var area = Area();
        var entered = new List<string>();
        area.ShowField("Search the rules", focus: false, hold: false, entered.Add, () => entered.Add("escape"));
        var field = (TextBox)Shown(area);
        KeyMessages.Type(field, 'a');
        KeyMessages.Type(field, 'a', repeat: true);
        KeyMessages.Press(field, Keys.Enter, repeat: true);
        KeyMessages.Press(field, Keys.Escape, repeat: true);
        Assert.Empty(entered);
        KeyMessages.Press(field, Keys.Enter);
        Assert.Equal(["aa"], entered);
    }

    /// <summary>
    /// One rule for what a held list takes: Enter, Escape, Space and everything typed, with Shift or without, a
    /// punctuation mark included, each heard at a press and silent as a repeat. The keys that only move are not held.
    /// (Were Shift with a letter and a punctuation mark not held, a question's list would swallow them in silence.)
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Whatever_a_held_list_takes_is_heard(bool readsTheQuestion)
    {
        using var area = Area();
        var typed = 0;
        area.ShowList("Create file beta.txt?", ["1. Yes", "2. No", "3. ? Other"], 0, null, focus: false, hold: true, byItself: true, (_, _) => typed += 100, () => typed += 100,
            typed: readsTheQuestion ? () => typed++ : null);
        var list = (ListBox)Shown(area);

        KeyMessages.Press(list, Keys.Enter);
        KeyMessages.Press(list, Keys.Escape);
        KeyMessages.Press(list, Keys.Space);
        KeyMessages.Press(list, Keys.Y);
        KeyMessages.Press(list, Keys.Shift | Keys.Y);
        KeyMessages.Press(list, Keys.D3);
        KeyMessages.Press(list, Keys.Shift | Keys.D3);
        Assert.Equal(7, _heard);
        // A punctuation mark is no key the key's own event knows: its character comes, and is held and heard there.
        KeyMessages.Press(list, Keys.OemQuestion);
        KeyMessages.Type(list, '?');
        Assert.Equal(8, _heard);
        // As a repeat it is silent, and still does nothing.
        KeyMessages.Type(list, '?', repeat: true);
        Assert.Equal(8, _heard);
        Assert.Equal(0, typed);
        Assert.Equal(0, list.SelectedIndex);

        // An arrow moves, held or not, and says nothing.
        KeyMessages.Press(list, Keys.Down);
        Assert.Equal(1, list.SelectedIndex);
        Assert.Equal(8, _heard);

        // After the moment a typed character reads the question again where the list has that, once for a press.
        _now += KeyHold.DefaultMs;
        KeyMessages.Press(list, Keys.OemQuestion);
        KeyMessages.Type(list, '?');
        KeyMessages.Type(list, '?', repeat: true);
        Assert.Equal(readsTheQuestion ? 1 : 0, typed);
        Assert.Equal(8, _heard);
    }

    /// <summary>
    /// A list that reads its question again at a typed character (<c>typed</c>, the act question of an AI's command,
    /// docs/axKit/mcp.md MC-7.3) moves to no answer at a digit after the hold, the number of an answer included, nor at a
    /// letter; a list without it jumps to the answer the digit numbers (ListKeys), which is what a 2 typed for another
    /// line would do to "2. Yes, run it".
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_list_that_reads_its_question_again_moves_at_no_typed_digit(bool readsTheQuestion)
    {
        using var area = Area();
        var typed = 0;
        var chosen = 0;
        area.ShowList("Claude asks to run Save", ["1. Explain this command", "2. Yes, run it", "3. No, do not run it"], 0, null, focus: false, hold: true, byItself: true, (_, _) => chosen++, () => chosen++,
            typed: readsTheQuestion ? () => typed++ : null);
        var list = (ListBox)Shown(area);
        _now += KeyHold.DefaultMs;
        KeyMessages.Press(list, Keys.D2);
        KeyMessages.Type(list, '2');
        KeyMessages.Press(list, Keys.NumPad2);
        KeyMessages.Type(list, '2');
        KeyMessages.Press(list, Keys.Y);
        KeyMessages.Type(list, 'y');
        Assert.Equal(0, chosen);
        if (readsTheQuestion)
        {
            Assert.Equal(0, list.SelectedIndex);
            Assert.Equal(3, typed);
        }
        else
        {
            Assert.NotEqual(0, list.SelectedIndex);
        }
    }

    /// <summary>
    /// The gate every answer passes after its key was read (<c>ControlArea.Takes</c>): held, it is heard and
    /// says no; it says no for a control that is no longer the one shown; otherwise yes. The reading of the keys
    /// holds them first, so no key reaches the gate held; it is there for the key path that was not thought of.
    /// </summary>
    [Fact]
    public void The_gate_of_an_answer_refuses_while_the_hold_runs_and_for_a_control_that_is_gone()
    {
        using var area = Area();
        area.ShowList("Create file beta.txt?", ["1. Yes", "2. No"], 0, null, focus: false, hold: true, byItself: true, (_, _) => { }, () => { });
        var first = area.Current!;
        var takes = typeof(ControlArea).GetMethod("Takes", BindingFlags.Instance | BindingFlags.NonPublic)!;
        Assert.False((bool)takes.Invoke(area, [first])!);
        Assert.Equal(1, _heard);
        _now += KeyHold.DefaultMs;
        Assert.True((bool)takes.Invoke(area, [first])!);
        Assert.Equal(1, _heard);

        // Another control takes its place while one is kept back for the test: the one before answers nothing.
        using var other = new ListBox();
        Assert.False((bool)takes.Invoke(area, [other])!);
        Assert.Equal(1, _heard);
    }

    /// <summary>
    /// Every callback the area hands an answer to stands behind that gate, read off the source, since a key cannot
    /// reach the gate held: the list's choice, its Escape, its letter, its typed character, and a field's Enter and
    /// Escape. <c>Fill</c>, which enters the text a run through axKit Tools carries into the field that run opened, is the
    /// one call that passes none, and says so.
    /// </summary>
    [Fact]
    public void Every_answer_of_the_area_is_handed_on_behind_the_gate()
    {
        var source = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxKit.Forms", "ControlArea.cs")).ReplaceLineEndings("\n");
        // The choice of an Enter, plain, with Shift or with Ctrl, behind the gate and then the charge of a question that
        // arrived by itself.
        var gate = source.IndexOf("if (list.SelectedIndex >= 0 && Takes(list) && EnterAnswers(list, plain: e.Modifiers == Keys.None))\n                {\n                    try\n                    {\n", StringComparison.Ordinal);
        Assert.True(gate >= 0 && source.IndexOf("choose(list.SelectedIndex", gate, StringComparison.Ordinal) - gate < 500,
            "the list's choice is called right behind the gate and the charge");
        // The list's Escape, plain or with Shift, behind the gate and then the charge of leaving.
        var escapeGate = source.IndexOf("if (Takes(list) && EscapeLeaves(plain: e.Modifiers == Keys.None))\n                {\n", StringComparison.Ordinal);
        Assert.True(escapeGate >= 0 && source.IndexOf("escape();", escapeGate, StringComparison.Ordinal) - escapeGate < 600,
            "the list's Escape is called right behind the gate and the charge of leaving");
        Assert.Contains("&& (!Takes(list) || letter(", source, StringComparison.Ordinal);
        Assert.Contains("if (!repeat && Takes(list))\n            {\n                typed();", source, StringComparison.Ordinal);
        Assert.Contains("if (Takes(field))\n                {\n                    enter(field.Text);", source, StringComparison.Ordinal);
        Assert.Contains("if (Takes(field))\n                {\n                    escape();", source, StringComparison.Ordinal);
        // No other place calls a callback: one call each of the list's four, and for a field its two and Fill's.
        Assert.Equal(1, source.Split("choose(list.SelectedIndex").Length - 1);
        Assert.Equal(2, source.Split("escape();").Length - 1);
        Assert.Equal(1, source.Split("letter((char)").Length - 1);
        Assert.Equal(1, source.Split("typed();").Length - 1);
        Assert.Equal(1, source.Split("enter(field.Text);").Length - 1);
        Assert.Equal(1, source.Split("enter(text);").Length - 1);
    }

    /// <summary>
    /// A list the user went from into a notice of their own (Explain, a help text) and comes back to is the same list,
    /// heard before; its hold is not started again by the focus that the closing notice hands back
    /// (<see cref="ControlArea.FocusReturned"/>). Any other arrival starts it. Were it started again, the user would
    /// wait a second at a list already heard, after every Explain (scripts 40, 59, mcp 03, 05).
    /// </summary>
    [Fact]
    public void The_focus_handed_back_by_a_notice_the_user_opened_starts_no_hold()
    {
        using var area = Area();
        var chosen = 0;
        area.ShowList("Claude asks to run git status", ["Explain", "Yes", "No"], 0, null, focus: false, hold: true, byItself: true, (_, _) => chosen++, () => { });
        var list = Shown(area);
        _now += 5_000;
        Assert.False(area.Holding);

        // The focus arrives by its message inside the call, as the window base's Select makes it arrive.
        area.FocusReturned(() => KeyMessages.Focus(list));
        Assert.False(area.Holding);
        KeyMessages.Press(list, Keys.Control | Keys.Enter);
        Assert.Equal(1, chosen);

        // Any other arrival starts the moment again.
        KeyMessages.Focus(list);
        Assert.True(area.Holding);

        // One caller: the window base, as the last notice of a chain closes, when no notice of the chain held its keys
        // and the focus goes back to the very control that had it. No other code may skip an arrival.
        var root = SourceTexts.RepositoryRoot();
        var callers = Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .SelectMany(file => File.ReadAllLines(file).Where(line => line.Contains(".FocusReturned(", StringComparison.Ordinal)).Select(line => (Path.GetFileName(file), line.Trim())))
            .ToList();
        Assert.Equal([("AxKitForm.Notices.cs", "area.FocusReturned(() => target.Select());")], callers);
        var notices = File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", "AxKitForm.Notices.cs")).ReplaceLineEndings("\n");
        Assert.Contains("if (!held && same && target.Parent is ControlArea area)", notices, StringComparison.Ordinal);
    }

    /// <summary>
    /// A tick is an answer of a list with check boxes, and inside the hold a click or UI Automation's Toggle, which
    /// pass no key, tick nothing and are heard, as Space is. The boxes the question showed ticked stay ticked, and
    /// after the hold a tick changes as always.
    /// </summary>
    [Fact]
    public void A_tick_inside_the_hold_is_set_back_and_heard()
    {
        using var area = Area();
        area.ShowList("Which fruits?", ["1. Apple", "2. Cherry"], 0, [1], focus: false, hold: true, byItself: true, (_, _) => { }, () => { });
        var boxes = (CheckedListBox)Shown(area);
        Assert.True(boxes.GetItemChecked(1));

        // As a click or Toggle changes it: through the control's own setter, which raises ItemCheck.
        boxes.SetItemChecked(0, true);
        boxes.SetItemChecked(1, false);
        Assert.False(boxes.GetItemChecked(0));
        Assert.True(boxes.GetItemChecked(1));
        Assert.Equal(2, _heard);

        _now += KeyHold.DefaultMs;
        boxes.SetItemChecked(0, true);
        Assert.True(boxes.GetItemChecked(0));
        Assert.Equal(2, _heard);
    }

    /// <summary>The steps of a charge the area made heard, in order (<see cref="ControlArea"/>'s summary, the last part).</summary>
    private readonly List<AxKit.Core.Events.EventKind> _steps = [];

    /// <summary>The refusals the choice raised, as the door counts them; a choice that refuses adds one (<see cref="_refuses"/>).</summary>
    private long _refused;

    /// <summary>Whether the next choice refuses the answer, as a window does when what was asked no longer waits.</summary>
    private bool _refuses;

    /// <summary>Whether the area said a charged answer was being sent at the last choice.</summary>
    private bool _sendingSeen;

    private ControlArea ChargingArea() => new(() => _now, () => _heard++, _steps.Add, () => _refused);

    /// <summary>A question, past its hold, with three answers, whose choices are counted by row; by itself unless the user opened it.</summary>
    private (ControlArea Area, ListBox List, List<int> Chosen) Question(bool hold = true, bool byItself = true, bool several = false)
    {
        var area = ChargingArea();
        var chosen = new List<int>();
        area.ShowList("Which colour?", ["1. Red", "2. Green", "3. Blue"], 0, several ? [] : null, focus: false, hold: hold, byItself: byItself,
            (index, _) =>
            {
                // The charged answer's sound comes only once the choice has taken it.
                Assert.NotEqual(AxKit.Core.Events.EventKind.ChargedAnswerSent, _steps.LastOrDefault());
                _sendingSeen = area.ChargedSending;
                if (_refuses)
                {
                    _refused++;
                    return;
                }

                chosen.Add(index);
            },
            () =>
            {
                // The leaving's sound, like the answer's, comes only once the caller has taken the Escape.
                Assert.NotEqual(AxKit.Core.Events.EventKind.ChargedLeave, _steps.LastOrDefault());
                if (_refuses)
                {
                    _refused++;
                    return;
                }

                chosen.Add(-1);
            });
        _now += KeyHold.DefaultMs;
        return (area, (ListBox)Shown(area), chosen);
    }

    /// <summary>
    /// AX-6.4, Enter charges and the next Enter answers: one Enter answers nothing and is heard as charged; the key let
    /// go and Enter again answers with the row in focus, however long after, heard as the charged answer sent, the
    /// caller told so while it takes the answer. For a list with check boxes alike.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void One_Enter_answers_nothing_and_Enter_again_answers(bool several)
    {
        var (area, list, chosen) = Question(several: several);
        using var owned = area;
        KeyMessages.Press(list, Keys.Enter);
        Assert.Empty(chosen);
        Assert.Equal([AxKit.Core.Events.EventKind.AnswerCharged], _steps);
        KeyMessages.Release(list, Keys.Enter);
        _now += 600_000;
        KeyMessages.Press(list, Keys.Enter);
        Assert.Equal([0], chosen);
        Assert.Equal([AxKit.Core.Events.EventKind.AnswerCharged, AxKit.Core.Events.EventKind.ChargedAnswerSent], _steps);
        Assert.True(_sendingSeen);
        Assert.False(area.ChargedSending);
        Assert.Equal(0, _heard);
    }

    /// <summary>The selection moved without a key (a click, a select through UI Automation) loses the charge: the next Enter charges anew and answers nothing.</summary>
    [Fact]
    public void A_selection_moved_without_a_key_loses_the_charge()
    {
        var (area, list, chosen) = Question();
        using var owned = area;
        KeyMessages.Press(list, Keys.Enter);
        KeyMessages.Release(list, Keys.Enter);
        list.SelectedIndex = 1;
        KeyMessages.Press(list, Keys.Enter);
        Assert.Empty(chosen);
        Assert.Equal([AxKit.Core.Events.EventKind.AnswerCharged, AxKit.Core.Events.EventKind.ChargeLost, AxKit.Core.Events.EventKind.AnswerCharged], _steps);
    }

    /// <summary>A tick changed without a key (a click, UI Automation's Toggle) loses the charge as Space does.</summary>
    [Fact]
    public void A_tick_changed_without_a_key_loses_the_charge()
    {
        var (area, list, chosen) = Question(several: true);
        using var owned = area;
        KeyMessages.Press(list, Keys.Enter);
        KeyMessages.Release(list, Keys.Enter);
        ((CheckedListBox)list).SetItemChecked(2, true);
        KeyMessages.Press(list, Keys.Enter);
        Assert.Empty(chosen);
        Assert.Equal([AxKit.Core.Events.EventKind.AnswerCharged, AxKit.Core.Events.EventKind.ChargeLost, AxKit.Core.Events.EventKind.AnswerCharged], _steps);
    }

    /// <summary>A charge on one list, another list shown in its place: the charge is lost with it, and one Enter on the new list only charges it.</summary>
    [Fact]
    public void A_list_shown_in_place_of_a_charged_one_takes_its_own_two_Enters()
    {
        var (area, list, chosen) = Question();
        using var owned = area;
        KeyMessages.Press(list, Keys.Enter);
        KeyMessages.Release(list, Keys.Enter);
        var chosenNext = 0;
        area.ShowList("Which size?", ["1. Small", "2. Large"], 0, null, focus: false, hold: true, byItself: true, (_, _) => chosenNext++, () => { });
        _now += KeyHold.DefaultMs;
        var next = Shown(area);
        KeyMessages.Press(next, Keys.Enter);
        Assert.Empty(chosen);
        Assert.Equal(0, chosenNext);
        Assert.Equal([AxKit.Core.Events.EventKind.AnswerCharged, AxKit.Core.Events.EventKind.ChargeLost, AxKit.Core.Events.EventKind.AnswerCharged], _steps);
    }

    /// <summary>Shift+Enter and Ctrl+Enter inside the list's hold are refused and heard exactly as a plain Enter is, and charge nothing.</summary>
    [Fact]
    public void Shift_or_Ctrl_with_Enter_inside_the_hold_is_heard_as_held()
    {
        using var area = ChargingArea();
        var chosen = 0;
        area.ShowList("Which colour?", ["1. Red", "2. Blue"], 0, null, focus: false, hold: true, byItself: true, (_, _) => chosen++, () => { });
        var list = Shown(area);
        KeyMessages.Press(list, Keys.Enter);
        KeyMessages.Release(list, Keys.Enter);
        Assert.Equal(1, _heard);
        KeyMessages.Press(list, Keys.Shift | Keys.Enter);
        KeyMessages.Release(list, Keys.Shift | Keys.Enter);
        Assert.Equal(2, _heard);
        KeyMessages.Press(list, Keys.Control | Keys.Enter);
        KeyMessages.Release(list, Keys.Control | Keys.Enter);
        Assert.Equal(3, _heard);
        Assert.Equal(0, chosen);
        Assert.Empty(_steps);
    }

    /// <summary>An Enter held down as the list arrives: its repeats do nothing and say nothing; let go, one fresh Enter only charges.</summary>
    [Fact]
    public void An_Enter_held_as_the_list_arrives_answers_nothing_and_the_next_only_charges()
    {
        using var area = ChargingArea();
        var chosen = 0;
        area.ShowList("Which colour?", ["1. Red", "2. Blue"], 0, null, focus: false, hold: true, byItself: true, (_, _) => chosen++, () => { });
        var list = Shown(area);
        for (var i = 0; i < 10; i++)
        {
            KeyMessages.Press(list, Keys.Enter, repeat: true);
            _now += 300;
        }

        KeyMessages.Release(list, Keys.Enter);
        KeyMessages.Press(list, Keys.Enter);
        Assert.Equal(0, chosen);
        Assert.Equal([AxKit.Core.Events.EventKind.AnswerCharged], _steps);
        Assert.Equal(0, _heard);
    }

    /// <summary>A second Enter whose choice is refused (what was asked no longer waits) is heard as the refusal alone: no sound of a charged answer sent.</summary>
    [Fact]
    public void A_refused_choice_plays_no_charged_answer_sound()
    {
        var (area, list, chosen) = Question();
        using var owned = area;
        _refuses = true;
        KeyMessages.Press(list, Keys.Enter);
        KeyMessages.Release(list, Keys.Enter);
        KeyMessages.Press(list, Keys.Enter);
        Assert.Empty(chosen);
        Assert.Equal(1, _refused);
        Assert.Equal([AxKit.Core.Events.EventKind.AnswerCharged], _steps);
        Assert.False(area.ChargedSending);
    }

    /// <summary>Shift+Enter and Ctrl+Enter answer at once, heard as the charged answer sent as the second Enter is, a charge held before spent with no sound of a loss; their repeats answer nothing.</summary>
    [Theory]
    [InlineData(Keys.Shift)]
    [InlineData(Keys.Control)]
    public void Shift_or_Ctrl_with_Enter_answers_at_once(Keys modifier)
    {
        var (area, list, chosen) = Question();
        using var owned = area;
        KeyMessages.Press(list, modifier | Keys.Enter, repeat: true);
        Assert.Empty(chosen);
        KeyMessages.Press(list, modifier | Keys.Enter);
        Assert.Equal([0], chosen);
        Assert.True(_sendingSeen);
        Assert.False(area.ChargedSending);
        Assert.Equal([AxKit.Core.Events.EventKind.ChargedAnswerSent], _steps);

        // Charged first, then the key with Shift or Ctrl: it answers, heard as the charged answer sent, and the charge is
        // gone without the sound of a loss.
        KeyMessages.Press(list, Keys.Down);
        KeyMessages.Press(list, Keys.Enter);
        KeyMessages.Press(list, modifier | Keys.Enter);
        Assert.Equal([0, 1], chosen);
        Assert.Equal([AxKit.Core.Events.EventKind.ChargedAnswerSent, AxKit.Core.Events.EventKind.AnswerCharged, AxKit.Core.Events.EventKind.ChargedAnswerSent], _steps);
        area.Clear();
        Assert.Equal(3, _steps.Count);
    }

    /// <summary>Shift+Enter and Ctrl+Enter whose choice is refused are heard as the refusal alone, as the second Enter is; so is one the caller says sent nothing.</summary>
    [Theory]
    [InlineData(Keys.Shift)]
    [InlineData(Keys.Control)]
    public void A_refused_choice_at_once_plays_no_charged_answer_sound(Keys modifier)
    {
        var (area, list, chosen) = Question();
        using var owned = area;
        _refuses = true;
        KeyMessages.Press(list, modifier | Keys.Enter);
        Assert.Empty(chosen);
        Assert.Equal(1, _refused);
        Assert.Empty(_steps);
        Assert.False(area.ChargedSending);
    }

    /// <summary>Enter, an arrow, Enter: the arrow loses the charge, heard once, and the second Enter charges anew and answers nothing.</summary>
    [Fact]
    public void Another_key_between_loses_the_charge_and_the_next_Enter_charges_anew()
    {
        var (area, list, chosen) = Question();
        using var owned = area;
        KeyMessages.Press(list, Keys.Enter);
        KeyMessages.Release(list, Keys.Enter);
        KeyMessages.Press(list, Keys.Down);
        KeyMessages.Press(list, Keys.Down);
        KeyMessages.Press(list, Keys.Enter);
        Assert.Empty(chosen);
        Assert.Equal([AxKit.Core.Events.EventKind.AnswerCharged, AxKit.Core.Events.EventKind.ChargeLost, AxKit.Core.Events.EventKind.AnswerCharged], _steps);

        // Shift, Ctrl and Alt pressed alone keep it: Ctrl stops the screen reader's speech.
        KeyMessages.Release(list, Keys.Enter);
        KeyMessages.Press(list, Keys.ControlKey | Keys.Control);
        KeyMessages.Press(list, Keys.ShiftKey | Keys.Shift);
        KeyMessages.Press(list, Keys.Enter);
        Assert.Equal([2], chosen);

        // A character that comes alone, with no key down of its own, loses the charge as its key would.
        _steps.Clear();
        KeyMessages.Press(list, Keys.Enter);
        KeyMessages.Release(list, Keys.Enter);
        KeyMessages.Type(list, 'x');
        KeyMessages.Press(list, Keys.Enter);
        Assert.Equal([2], chosen);
        Assert.Equal([AxKit.Core.Events.EventKind.AnswerCharged, AxKit.Core.Events.EventKind.ChargeLost, AxKit.Core.Events.EventKind.AnswerCharged], _steps);
    }

    /// <summary>A held Enter never counts as the second: its marked repeats do nothing, and an unmarked press with no key-up seen since the first is that same key.</summary>
    [Fact]
    public void A_held_Enter_never_answers()
    {
        var (area, list, chosen) = Question();
        using var owned = area;
        KeyMessages.Press(list, Keys.Enter);
        for (var i = 0; i < 30; i++)
        {
            KeyMessages.Press(list, Keys.Enter, repeat: true);
            _now += 33;
        }

        KeyMessages.Press(list, Keys.Enter);
        Assert.Empty(chosen);
        Assert.Equal([AxKit.Core.Events.EventKind.AnswerCharged], _steps);
        Assert.Equal(0, _heard);
    }

    /// <summary>An Enter the hold took charges nothing: it is heard as held, and the Enter after the hold is the first.</summary>
    [Fact]
    public void An_Enter_the_hold_took_charges_nothing()
    {
        using var area = ChargingArea();
        var chosen = 0;
        area.ShowList("Which colour?", ["1. Red", "2. Blue"], 0, null, focus: false, hold: true, byItself: true, (_, _) => chosen++, () => { });
        var list = Shown(area);
        KeyMessages.Press(list, Keys.Enter);
        KeyMessages.Release(list, Keys.Enter);
        Assert.Equal(1, _heard);
        Assert.Empty(_steps);
        _now += KeyHold.DefaultMs;
        KeyMessages.Press(list, Keys.Enter);
        Assert.Equal(0, chosen);
        Assert.Equal([AxKit.Core.Events.EventKind.AnswerCharged], _steps);
    }

    /// <summary>The focus leaving the list, and the question shown again in its place, lose the charge, heard once each.</summary>
    [Fact]
    public void The_focus_gone_or_the_question_shown_again_loses_the_charge()
    {
        var (area, list, chosen) = Question();
        using var owned = area;
        KeyMessages.Press(list, Keys.Enter);
        KeyMessages.Release(list, Keys.Enter);
        KeyMessages.Blur(list);
        KeyMessages.Blur(list);
        Assert.Equal([AxKit.Core.Events.EventKind.AnswerCharged, AxKit.Core.Events.EventKind.ChargeLost], _steps);
        // The focus back after a second: its hold first, then a fresh first Enter.
        KeyMessages.Focus(list);
        _now += KeyHold.DefaultMs;
        KeyMessages.Press(list, Keys.Enter);
        Assert.Empty(chosen);
        area.ShowList("Which colour?", ["1. Red", "2. Green", "3. Blue"], 0, null, focus: false, hold: true, byItself: true, (index, _) => chosen.Add(index), () => { });
        Assert.Equal([AxKit.Core.Events.EventKind.AnswerCharged, AxKit.Core.Events.EventKind.ChargeLost, AxKit.Core.Events.EventKind.AnswerCharged, AxKit.Core.Events.EventKind.ChargeLost], _steps);
        Assert.Empty(chosen);
    }

    /// <summary>
    /// A menu item picked while a question's list is charged (<see cref="ControlArea.MenuPicked"/>, from the window base's
    /// one place of every pick): the charge is lost, heard once, and the next Enter charges anew and answers nothing. The
    /// focus stays in the list through a menu and the menu's keys never reach it, so without this the one Enter after a
    /// menu command answered (measured by a window script, 2026-12-21). A pick with nothing charged is silent.
    /// </summary>
    [Fact]
    public void A_menu_pick_loses_the_charge_and_the_next_Enter_charges_anew()
    {
        var (area, list, chosen) = Question();
        using var owned = area;
        area.MenuPicked();
        Assert.Empty(_steps);
        KeyMessages.Press(list, Keys.Enter);
        KeyMessages.Release(list, Keys.Enter);
        area.MenuPicked();
        KeyMessages.Press(list, Keys.Enter);
        Assert.Empty(chosen);
        Assert.Equal([AxKit.Core.Events.EventKind.AnswerCharged, AxKit.Core.Events.EventKind.ChargeLost, AxKit.Core.Events.EventKind.AnswerCharged], _steps);
        KeyMessages.Release(list, Keys.Enter);
        KeyMessages.Press(list, Keys.Enter);
        Assert.Equal([0], chosen);

        // The window base's one place of every pick tells every area of the window, before the item's command runs.
        var window = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxKit.Forms", "AxKitForm.cs")).ReplaceLineEndings("\n");
        var pick = window.IndexOf("internal void WritePick(ToolStripMenuItem item)", StringComparison.Ordinal);
        Assert.True(pick >= 0 && window.IndexOf("LoseChargesOfAreas(this);", pick, StringComparison.Ordinal) - pick is > 0 and < 600,
            "WritePick loses the charge of every area of the window");
        // The menu bar opened without a pick (Alt, then Escape) loses it as well: its keys never reach the list either.
        Assert.Contains("bar.MenuActivate += (_, _) => LoseChargesOfAreas(this);", window, StringComparison.Ordinal);
    }

    /// <summary>
    /// The window becoming the active one again with a question's list still its focused control (another window
    /// closed with Escape, and the user's second Escape lands at once on the question; the maintainer's report of
    /// 2026-12-21): Windows takes the focus from the list as the window goes to the back and gives it back as it comes
    /// to the front, and that arrival starts the hold again (rule 3 of <see cref="KeyHold"/>), so that an Escape or an
    /// Enter pressed in the first moment after coming back is refused and heard; a charge held as the window went is
    /// lost. Two real windows of one thread, activated in turn on the tests' own desktop (test.ps1), where a window
    /// script's windows, each of its own process, never take the activation from one another.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_window_active_again_starts_the_hold_of_its_question_again(bool charged)
    {
        var escaped = 0;
        var chosen = 0;
        bool? focusedAfterReturn = null;
        bool? holdingAfterReturn = null;
        bool? lostWhileAway = null;
        string? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                using var window = new Form { ShowInTaskbar = false, Text = "The question's window", StartPosition = FormStartPosition.Manual, Bounds = new Rectangle(0, 0, 400, 300) };
                using var other = new Form { ShowInTaskbar = false, Text = "Another window", StartPosition = FormStartPosition.Manual, Bounds = new Rectangle(50, 50, 300, 200) };
                var area = ChargingArea();
                area.Dock = DockStyle.Fill;
                window.Controls.Add(area);
                ListBox? list = null;
                // One step a tick. A step is done when it returns true; a step that returns false is asked again at the next
                // tick, up to a hundred ticks (the focus moves as the messages of the activation are handled, and a loaded
                // computer handles them later than the tick that followed the activation: GitHub's builds of 2026-12-22
                // and 2026-12-28 read the focus once, too early). Past the hundred, the step is taken as it stands.
                var waited = 0;
                bool Ready(bool condition) => condition || ++waited > 100;
                var steps = new Queue<Func<bool>>(
                [
                    () =>
                    {
                        area.ShowList("Which colour?", ["1. Red", "2. Blue"], 0, null, focus: true, hold: true, byItself: true, (_, _) => chosen++, () => escaped++);
                        list = (ListBox)area.Current!;
                        return true;
                    },
                    () =>
                    {
                        // The hold of its arrival is long over.
                        _now += 60_000;
                        if (charged)
                        {
                            KeyMessages.Press(list!, Keys.Enter);
                            KeyMessages.Release(list!, Keys.Enter);
                        }

                        other.Show();
                        other.Activate();
                        return true;
                    },
                    () =>
                    {
                        // Waits for the focus to leave the list as the other window comes to the front.
                        if (!Ready(!list!.Focused))
                        {
                            return false;
                        }

                        waited = 0;
                        lostWhileAway = !list.Focused;
                        _now += 60_000;
                        window.Activate();
                        return true;
                    },
                    () =>
                    {
                        // Waits for the focus to come back into the list as the window does.
                        if (!Ready(list!.Focused && area.Holding))
                        {
                            return false;
                        }

                        focusedAfterReturn = list.Focused;
                        holdingAfterReturn = area.Holding;
                        KeyMessages.Press(list, Keys.Escape);
                        KeyMessages.Press(list, Keys.Enter);
                        return true;
                    },
                ]);
                using var timer = new System.Windows.Forms.Timer { Interval = 300 };
                timer.Tick += (_, _) =>
                {
                    if (steps.Count == 0)
                    {
                        timer.Stop();
                        area.Dispose();
                        Application.ExitThread();
                        return;
                    }

                    try
                    {
                        if (steps.Peek()())
                        {
                            steps.Dequeue();
                        }
                    }
                    catch (Exception ex)
                    {
                        failure ??= ex.ToString();
                    }
                };
                timer.Start();
                Application.Run(window);
            }
            catch (Exception ex)
            {
                failure ??= ex.ToString();
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(120)), "the windows' thread ended");
        Assert.True(failure is null, failure);
        Assert.True(lostWhileAway, "the list lost the focus as its window went to the back");
        Assert.True(focusedAfterReturn, "the list has the focus again as its window comes back");
        Assert.True(holdingAfterReturn, "the hold counts again from the window's return");
        Assert.Equal(0, escaped);
        Assert.Equal(0, chosen);
        Assert.Equal(2, _heard);
        // A charge held as the window went is lost, heard once; the Enter refused after the return charges nothing.
        Assert.Equal(charged ? [AxKit.Core.Events.EventKind.AnswerCharged, AxKit.Core.Events.EventKind.ChargeLost] : [], _steps);
    }

    /// <summary>
    /// A list the user opened himself (<c>byItself: false</c>) takes one Enter, as before, held or not (the hold is a
    /// value of its own), and nothing of the charge is heard; Shift+Enter there is no answer of its own.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_list_the_user_opened_answers_at_the_first_Enter(bool hold)
    {
        var (area, list, chosen) = Question(hold: hold, byItself: false);
        using var owned = area;
        KeyMessages.Press(list, Keys.Shift | Keys.Enter);
        Assert.Empty(chosen);
        KeyMessages.Press(list, Keys.Enter);
        Assert.Equal([0], chosen);
        KeyMessages.Press(list, Keys.Down);
        Assert.Empty(_steps);
        Assert.Equal(0, _heard);
    }

    /// <summary>A list the user's own command shows, opened by a command run through axKit Tools (<see cref="ControlArea.HoldAsArrived"/>): an AI made it appear, and its Enter is two steps.</summary>
    [Fact]
    public void A_list_a_run_through_axKit_Tools_opened_charges()
    {
        var (area, list, chosen) = Question(hold: false, byItself: false);
        using var owned = area;
        area.HoldAsArrived();
        _now += KeyHold.DefaultMs;
        KeyMessages.Press(list, Keys.Enter);
        Assert.Empty(chosen);
        Assert.Equal([AxKit.Core.Events.EventKind.AnswerCharged], _steps);
        KeyMessages.Release(list, Keys.Enter);
        KeyMessages.Press(list, Keys.Enter);
        Assert.Equal([0], chosen);
    }

    /// <summary>
    /// AX-6.4, Escape charges and the next Escape leaves (the maintainer's decision of 2026-12-24): one Escape leaves
    /// nothing and is heard as charged, with the same kind as the first Enter; the key let go and Escape again leaves,
    /// however long after, heard as the charged leaving once the caller has taken it. For a list with check boxes alike.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void One_Escape_leaves_nothing_and_Escape_again_leaves(bool several)
    {
        var (area, list, chosen) = Question(several: several);
        using var owned = area;
        KeyMessages.Press(list, Keys.Escape);
        Assert.Empty(chosen);
        Assert.Equal([AxKit.Core.Events.EventKind.AnswerCharged], _steps);
        KeyMessages.Release(list, Keys.Escape);
        _now += 600_000;
        KeyMessages.Press(list, Keys.Escape);
        Assert.Equal([-1], chosen);
        Assert.Equal([AxKit.Core.Events.EventKind.AnswerCharged, AxKit.Core.Events.EventKind.ChargedLeave], _steps);
        Assert.Equal(0, _heard);
    }

    /// <summary>A held Escape never counts as the second: its marked repeats do nothing, and an unmarked press with no key-up seen since the first is that same key; let go, the next press leaves.</summary>
    [Fact]
    public void A_held_Escape_never_leaves()
    {
        var (area, list, chosen) = Question();
        using var owned = area;
        KeyMessages.Press(list, Keys.Escape);
        for (var i = 0; i < 30; i++)
        {
            KeyMessages.Press(list, Keys.Escape, repeat: true);
            _now += 33;
        }

        KeyMessages.Press(list, Keys.Escape);
        Assert.Empty(chosen);
        Assert.Equal([AxKit.Core.Events.EventKind.AnswerCharged], _steps);
        Assert.Equal(0, _heard);
        KeyMessages.Release(list, Keys.Escape);
        KeyMessages.Press(list, Keys.Escape);
        Assert.Equal([-1], chosen);
    }

    /// <summary>An Escape held down as the list arrives: its repeats do nothing and say nothing; let go, one fresh Escape only charges leaving.</summary>
    [Fact]
    public void An_Escape_held_as_the_list_arrives_leaves_nothing_and_the_next_only_charges()
    {
        using var area = ChargingArea();
        var escaped = 0;
        area.ShowList("Which colour?", ["1. Red", "2. Blue"], 0, null, focus: false, hold: true, byItself: true, (_, _) => { }, () => escaped++, leaving: Leaving.Cancels);
        var list = Shown(area);
        for (var i = 0; i < 10; i++)
        {
            KeyMessages.Press(list, Keys.Escape, repeat: true);
            _now += 300;
        }

        KeyMessages.Release(list, Keys.Escape);
        KeyMessages.Press(list, Keys.Escape);
        Assert.Equal(0, escaped);
        Assert.Equal([AxKit.Core.Events.EventKind.AnswerCharged], _steps);
        Assert.Equal(0, _heard);
    }

    /// <summary>
    /// Shift+Escape leaves at once, the double Escape in one press, heard as the charged leaving; a charge of either key
    /// held before is spent with no sound of a loss; its repeats leave nothing; inside the hold it is refused and heard as
    /// a plain Escape is, and charges nothing.
    /// </summary>
    [Fact]
    public void Shift_Escape_leaves_at_once()
    {
        var (area, list, chosen) = Question();
        using var owned = area;
        KeyMessages.Press(list, Keys.Shift | Keys.Escape, repeat: true);
        Assert.Empty(chosen);
        KeyMessages.Press(list, Keys.Shift | Keys.Escape);
        Assert.Equal([-1], chosen);
        Assert.Equal([AxKit.Core.Events.EventKind.ChargedLeave], _steps);

        // The answer charged, then Shift+Escape: it leaves, and the charge is gone without the sound of a loss.
        KeyMessages.Press(list, Keys.Enter);
        KeyMessages.Release(list, Keys.Enter);
        KeyMessages.Press(list, Keys.Shift | Keys.Escape);
        Assert.Equal([-1, -1], chosen);
        // Leaving charged, then Shift+Escape: the same.
        KeyMessages.Press(list, Keys.Escape);
        KeyMessages.Press(list, Keys.Shift | Keys.Escape);
        Assert.Equal([-1, -1, -1], chosen);
        Assert.Equal(
            [AxKit.Core.Events.EventKind.ChargedLeave, AxKit.Core.Events.EventKind.AnswerCharged, AxKit.Core.Events.EventKind.ChargedLeave, AxKit.Core.Events.EventKind.AnswerCharged, AxKit.Core.Events.EventKind.ChargedLeave],
            _steps);
        area.Clear();
        Assert.Equal(5, _steps.Count);
    }

    /// <summary>Shift+Escape inside the list's hold is refused and heard exactly as a plain Escape is, and leaves nothing.</summary>
    [Fact]
    public void Shift_Escape_inside_the_hold_is_heard_as_held()
    {
        using var area = ChargingArea();
        var escaped = 0;
        area.ShowList("Which colour?", ["1. Red", "2. Blue"], 0, null, focus: false, hold: true, byItself: true, (_, _) => { }, () => escaped++, leaving: Leaving.Cancels);
        var list = Shown(area);
        KeyMessages.Press(list, Keys.Escape);
        KeyMessages.Release(list, Keys.Escape);
        KeyMessages.Press(list, Keys.Shift | Keys.Escape);
        KeyMessages.Release(list, Keys.Shift | Keys.Escape);
        Assert.Equal(2, _heard);
        Assert.Equal(0, escaped);
        Assert.Empty(_steps);
    }

    /// <summary>An Escape or a Shift+Escape whose leaving is refused (what was asked no longer waits) is heard as the refusal alone: no sound of a charged leaving.</summary>
    [Fact]
    public void A_refused_leaving_plays_no_charged_leaving_sound()
    {
        var (area, list, chosen) = Question();
        using var owned = area;
        _refuses = true;
        KeyMessages.Press(list, Keys.Escape);
        KeyMessages.Release(list, Keys.Escape);
        KeyMessages.Press(list, Keys.Escape);
        KeyMessages.Press(list, Keys.Shift | Keys.Escape);
        Assert.Empty(chosen);
        Assert.Equal(2, _refused);
        Assert.Equal([AxKit.Core.Events.EventKind.AnswerCharged], _steps);
    }

    /// <summary>Escape, an arrow, Escape: the arrow loses the charge of leaving, heard once, and the second Escape charges anew and leaves nothing.</summary>
    [Fact]
    public void Another_key_between_loses_the_leaving_and_the_next_Escape_charges_anew()
    {
        var (area, list, chosen) = Question();
        using var owned = area;
        KeyMessages.Press(list, Keys.Escape);
        KeyMessages.Release(list, Keys.Escape);
        KeyMessages.Press(list, Keys.Down);
        KeyMessages.Press(list, Keys.Escape);
        Assert.Empty(chosen);
        Assert.Equal([AxKit.Core.Events.EventKind.AnswerCharged, AxKit.Core.Events.EventKind.ChargeLost, AxKit.Core.Events.EventKind.AnswerCharged], _steps);

        // Shift, Ctrl and Alt pressed alone keep it.
        KeyMessages.Release(list, Keys.Escape);
        KeyMessages.Press(list, Keys.ControlKey | Keys.Control);
        KeyMessages.Press(list, Keys.ShiftKey | Keys.Shift);
        KeyMessages.Press(list, Keys.Escape);
        Assert.Equal([-1], chosen);
    }

    /// <summary>
    /// Enter, then Escape: the two charges exclude each other, and the Escape's whole step is to lose the charged answer
    /// (heard as the charge lost); leaving then takes two more Escapes. Nothing is answered and nothing left by that Escape.
    /// </summary>
    [Fact]
    public void Escape_on_a_charged_answer_only_loses_it()
    {
        var (area, list, chosen) = Question();
        using var owned = area;
        KeyMessages.Press(list, Keys.Enter);
        KeyMessages.Release(list, Keys.Enter);
        KeyMessages.Press(list, Keys.Escape);
        Assert.Empty(chosen);
        Assert.Equal([AxKit.Core.Events.EventKind.AnswerCharged, AxKit.Core.Events.EventKind.ChargeLost], _steps);
        KeyMessages.Release(list, Keys.Escape);
        KeyMessages.Press(list, Keys.Escape);
        Assert.Empty(chosen);
        KeyMessages.Release(list, Keys.Escape);
        KeyMessages.Press(list, Keys.Escape);
        Assert.Equal([-1], chosen);
        Assert.Equal(
            [AxKit.Core.Events.EventKind.AnswerCharged, AxKit.Core.Events.EventKind.ChargeLost, AxKit.Core.Events.EventKind.AnswerCharged, AxKit.Core.Events.EventKind.ChargedLeave],
            _steps);
    }

    /// <summary>Escape, then Enter: the Enter's whole step is to lose the charged leaving; answering then takes two more Enters.</summary>
    [Fact]
    public void Enter_on_a_charged_leaving_only_loses_it()
    {
        var (area, list, chosen) = Question();
        using var owned = area;
        KeyMessages.Press(list, Keys.Escape);
        KeyMessages.Release(list, Keys.Escape);
        KeyMessages.Press(list, Keys.Enter);
        Assert.Empty(chosen);
        Assert.Equal([AxKit.Core.Events.EventKind.AnswerCharged, AxKit.Core.Events.EventKind.ChargeLost], _steps);
        KeyMessages.Release(list, Keys.Enter);
        KeyMessages.Press(list, Keys.Enter);
        Assert.Empty(chosen);
        KeyMessages.Release(list, Keys.Enter);
        KeyMessages.Press(list, Keys.Enter);
        Assert.Equal([0], chosen);
        Assert.Equal(
            [AxKit.Core.Events.EventKind.AnswerCharged, AxKit.Core.Events.EventKind.ChargeLost, AxKit.Core.Events.EventKind.AnswerCharged, AxKit.Core.Events.EventKind.ChargedAnswerSent],
            _steps);
    }

    /// <summary>The key-up of Enter lets go of no charged leaving, nor the key-up of Escape of a charged answer: only the key that charged, let go, makes its next press the second.</summary>
    [Fact]
    public void Only_the_key_that_charged_lets_go()
    {
        var (area, list, chosen) = Question();
        using var owned = area;
        KeyMessages.Press(list, Keys.Escape);
        KeyMessages.Release(list, Keys.Enter);
        KeyMessages.Press(list, Keys.Escape);
        Assert.Empty(chosen);
        Assert.Equal([AxKit.Core.Events.EventKind.AnswerCharged], _steps);
    }

    /// <summary>A list the user opened himself (<c>byItself: false</c>) leaves at the first Escape, as before, and nothing of the charge is heard; Shift+Escape there is no leaving of its own.</summary>
    [Fact]
    public void A_list_the_user_opened_leaves_at_the_first_Escape()
    {
        var (area, list, chosen) = Question(hold: false, byItself: false);
        using var owned = area;
        KeyMessages.Press(list, Keys.Shift | Keys.Escape);
        Assert.Empty(chosen);
        KeyMessages.Press(list, Keys.Escape);
        Assert.Equal([-1], chosen);
        Assert.Empty(_steps);
        Assert.Equal(0, _heard);
    }

    /// <summary>A list the user's own command shows, opened by a command run through axKit Tools: an AI made it appear, and its Escape is two steps as its Enter is.</summary>
    [Fact]
    public void A_list_a_run_through_axKit_Tools_opened_charges_its_Escape()
    {
        var (area, list, chosen) = Question(hold: false, byItself: false);
        using var owned = area;
        area.HoldAsArrived();
        _now += KeyHold.DefaultMs;
        KeyMessages.Press(list, Keys.Escape);
        Assert.Empty(chosen);
        Assert.Equal([AxKit.Core.Events.EventKind.AnswerCharged], _steps);
        KeyMessages.Release(list, Keys.Escape);
        KeyMessages.Press(list, Keys.Escape);
        Assert.Equal([-1], chosen);
    }

    /// <summary>A field shown by itself keeps its one Escape, as its one Enter: the charge is a list's alone.</summary>
    [Fact]
    public void A_field_that_arrived_by_itself_still_takes_one_Escape()
    {
        using var area = ChargingArea();
        var escaped = 0;
        area.ShowField("Type your answer", focus: false, hold: true, _ => { }, () => escaped++);
        var field = Shown(area);
        _now += KeyHold.DefaultMs;
        KeyMessages.Press(field, Keys.Escape);
        Assert.Equal(1, escaped);
        Assert.Empty(_steps);
    }

    /// <summary>A field shown by itself keeps its one Enter: the charge is a list's alone.</summary>
    [Fact]
    public void A_field_that_arrived_by_itself_still_takes_one_Enter()
    {
        using var area = ChargingArea();
        var entered = 0;
        area.ShowField("Type your answer", focus: false, hold: true, _ => entered++, () => { });
        var field = Shown(area);
        _now += KeyHold.DefaultMs;
        KeyMessages.Press(field, Keys.Enter);
        Assert.Equal(1, entered);
        Assert.Empty(_steps);
    }
}

/// <summary>
/// Tests that show a window and hold where the focus is as it is activated: they take turns, since two windows
/// activated at the same moment take the foreground from each other (GitHub's build of 2026-12-21, where this class
/// and <see cref="NavigatorAddressTests"/> each lost the focus within four seconds of the other). A class whose source
/// shows a window activated or gives one the front is held to join it by <see cref="ForegroundTakenTests"/>, which
/// says what the sign is.
/// </summary>
[CollectionDefinition(nameof(ForegroundTaken))]
public sealed class ForegroundTaken;
