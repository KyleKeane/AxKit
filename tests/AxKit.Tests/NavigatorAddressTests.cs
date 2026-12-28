using AxKit.Core;
using AxKit.Forms;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// The navigator with a field above its list (axFile's address, docs/axKit/framework.md FW-4.7; docs/axFile/SPEC.md
/// AF-2.1, AF-3.3), on a window of the test's own (<see cref="ProbeNavigator"/>) on the tests' own desktop (test.ps1),
/// so that no window of it reaches the user's. Two things the maintainer's round of 2026-12-21 asked for: the window
/// opens in the list even when Windows activates it as it shows (before the mend the activation gave the focus to the
/// field, the first in the order of Tab, and NVDA heard the field first); and the address field's keys stand over the
/// list (<see cref="KeyHint"/>) while the field has the focus and the app gives lines, and never take the focus.
/// </summary>
[Collection(nameof(ForegroundTaken))]
public sealed class NavigatorAddressTests
{
    /// <summary>The probe's place, the field's text while nothing was typed.</summary>
    private const string Place = @"C:\probe-place";

    [Fact]
    public void The_window_opens_in_the_list_when_it_is_activated_as_it_shows()
    {
        var focus = new List<string>();
        var listFocused = false;
        Run(
            window => focus.AddRange(window.FocusTrace),
            window => window.TraceFocus(),
            [window => listFocused = window.ListFocused]);

        // The window's own OnShown, which selects the list, is left out (ProbeNavigator.OnShown): what is held here is
        // where the activation itself puts the focus.
        Assert.True(listFocused, "after the first showing the list has the focus: " + string.Join(", ", focus));
        Assert.DoesNotContain("field", focus);
    }

    [Fact]
    public void A_window_that_starts_in_the_field_opens_there_when_it_is_activated_as_it_shows()
    {
        // axFile's Start in, the address field (docs/axFile/SPEC.md AF-2.1a, the maintainer's ask of 2026-12-22): the
        // activation as the window shows gives the focus to the field and never to the list first.
        var focus = new List<string>();
        var fieldFocused = false;
        Run(
            window => focus.AddRange(window.FocusTrace),
            window => window.TraceFocus(),
            [window => fieldFocused = window.FieldFocused],
            startsInAddress: true);

        Assert.True(fieldFocused, "after the first showing the field has the focus: " + string.Join(", ", focus));
        Assert.DoesNotContain("list", focus);
    }

    [Fact]
    public void The_address_keys_show_over_the_list_while_the_field_is_typed_in_and_take_no_focus()
    {
        var seen = new List<string>();
        KeyHint? hint = null;
        Run(
            _ => { },
            _ => { },
            [
                window =>
                {
                    hint = window.Hint;
                    window.FocusTheField();
                },
                window => seen.Add("field, place unchanged: " + Shown(window.Hint)),
                window => window.TypeInTheField(@"C:\somewhere-else"),
                window => seen.Add("field, typed: " + Shown(window.Hint) + ", field focused " + window.FieldFocused),
                window => window.SelectTheList(),
                window => seen.Add("list: " + Shown(window.Hint)),
                window => window.FocusTheField(),
                window => seen.Add("field again, typed: " + Shown(window.Hint)),
                window => window.OpenANotice(),
                window => seen.Add("notice: " + Shown(window.Hint)),
            ],
            // The focus goes to the field only in an active window (Windows ignores it in one not yet active), and the
            // reads of the field's focus come after it has arrived: both waited for, not looked at once a tick later
            // (GitHub's build of 2026-12-22 read "field focused False" 400 ms after the first showing).
            ready: (window, step) => step switch
            {
                0 => ReferenceEquals(Form.ActiveForm, window),
                3 or 7 => window.FieldFocused,
                _ => true,
            });

        Assert.Equal(
        [
            "field, place unchanged: none",
            "field, typed: " + string.Join(" ", ProbeNavigator.KeyLines) + ", field focused True",
            "list: none",
            "field again, typed: " + string.Join(" ", ProbeNavigator.KeyLines),
            "notice: none",
        ], seen);
        Assert.NotNull(hint);
        Assert.False(hint.CanSelect, "the key lines are never a place for the focus");
        Assert.False(hint.TabStop, "the key lines are no stop for Tab");
        Assert.Equal(string.Join(" ", ProbeNavigator.KeyLines), hint.AccessibleName);
    }

    [Fact]
    public void The_veil_is_the_lists_background_moved_a_little_toward_its_text()
    {
        Assert.Equal(Color.FromArgb(255, 255, 255), ThemePainter.Blend(Color.White, Color.Black, 0));
        Assert.Equal(Color.FromArgb(0, 0, 0), ThemePainter.Blend(Color.White, Color.Black, 1));
        Assert.Equal(Color.FromArgb(128, 128, 128), ThemePainter.Blend(Color.White, Color.Black, 0.5));
        Assert.Equal(Color.FromArgb(36, 36, 36), ThemePainter.Blend(Color.FromArgb(0, 0, 0), Color.FromArgb(255, 255, 255), 0.14));
    }

    private static string Shown(KeyHint? hint) => hint is { Visible: true } ? string.Join(" ", hint.Lines) : "none";

    /// <summary>
    /// The probe made and shown as a window's first showing is, activated by Windows as it shows (another window of the
    /// thread in front before it), then <paramref name="steps"/> one a tick, each after the messages of the one before.
    /// </summary>
    private static void Run(Action<ProbeNavigator> after, Action<ProbeNavigator> made, IReadOnlyList<Action<ProbeNavigator>> steps, bool startsInAddress = false, Func<ProbeNavigator, int, bool>? ready = null)
    {
        using var folder = new TempFolder("navigator-address");
        string? failure = null;
        // The window's sounds (the entry sounds) are not played from a test process.
        var muted = EventDoor.Muted;
        EventDoor.Muted = true;
        try
        {
            var thread = new Thread(() =>
            {
                try
                {
                    using var behind = new Form { ShowInTaskbar = false, Text = "The program in front", StartPosition = FormStartPosition.Manual, Bounds = new Rectangle(0, 0, 300, 200) };
                    behind.Show();
                    using var window = new ProbeNavigator(Path.Combine(folder.Path, "axFile.json"), startsInAddress);
                    made(window);
                    var queue = new Queue<Action<ProbeNavigator>>(steps);
                    var index = 0;
                    var waited = 0;
                    using var timer = new System.Windows.Forms.Timer { Interval = 400 };
                    timer.Tick += (_, _) =>
                    {
                        if (queue.Count == 0)
                        {
                            timer.Stop();
                            after(window);
                            Application.ExitThread();
                            return;
                        }

                        try
                        {
                            // A step whose ready is not yet true waits for the next tick, fifty ticks at most; then it is taken as it stands.
                            if (ready is not null && !ready(window, index) && ++waited <= 50)
                            {
                                return;
                            }

                            waited = 0;
                            index++;
                            queue.Dequeue()(window);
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
            Assert.True(thread.Join(TimeSpan.FromSeconds(120)), "the window's thread ended");
        }
        finally
        {
            EventDoor.Muted = muted;
        }

        Assert.True(failure is null, failure);
    }

    /// <summary>A navigator of the test's own with the field above its list and two rows; its key lines while the field's text is not its place.</summary>
    private sealed class ProbeNavigator : ItemForm
    {
        public static readonly IReadOnlyList<string> KeyLines = ["Enter, go there.", "Escape, put it back."];

        private readonly MenuStrip _menu = new();

        private readonly bool _startsInAddress;

        public ProbeNavigator(string settingsPath, bool startsInAddress)
            // An app of Dispatch.Apps by name, as the window base asks (axFile: not sensitive).
            : base("axFile", new ProbeSettings(), settingsPath, null)
        {
            _startsInAddress = startsInAddress;
            PlaceControls(_menu);
            AddressField.Text = Place;
            Fill(select: null);
        }

        public List<string> FocusTrace { get; } = [];

        public void TraceFocus()
        {
            AddressField.GotFocus += (_, _) => FocusTrace.Add("field");
            Navigator.GotFocus += (_, _) => FocusTrace.Add("list");
        }

        public bool ListFocused => Navigator.Focused;

        public bool FieldFocused => AddressField.Focused;

        public KeyHint? Hint => Find(this);

        public void FocusTheField() => FocusAddress();

        public void TypeInTheField(string text) => AddressField.Text = text;

        public void SelectTheList() => Navigator.Select();

        public void OpenANotice() => ShowNotice(Notice.Plain("Probe", "A notice over the window."));

        private static KeyHint? Find(Control control)
        {
            foreach (Control child in control.Controls)
            {
                if (child is KeyHint hint)
                {
                    return hint;
                }

                if (Find(child) is { } found)
                {
                    return found;
                }
            }

            return null;
        }

        protected override string? AddressName => "Probe address";

        protected override SecondPane Pane => SecondPane.None;

        protected override bool StartsInAddress => _startsInAddress;

        protected override IReadOnlyList<string> AddressKeyLines() => AddressField.Text == Place ? [] : KeyLines;

        protected override (IReadOnlyList<ItemRow> Rows, string Name, Opened? Title, string Place) ReadLevel() =>
            ([new ItemRow(false, "a", "a", "a"), new ItemRow(false, "b", "b", "b")], "2 items", null, Place);

        protected override void DeleteRow(ItemRow row)
        {
        }

        protected override string Shortcuts => string.Empty;

        /// <summary>
        /// Neither the window base's first showing (the pipe of axKit Tools, the update check: a test process does
        /// neither) nor the navigator's selection of its list there: the focus at the activation is what is held.
        /// </summary>
        protected override void OnShown(EventArgs e)
        {
        }

        protected override string? PathInHand => null;

        protected override bool SavesWindowPlace => false;
    }

    /// <summary>The probe's settings: nothing is written.</summary>
    private sealed class ProbeSettings : WindowSettings
    {
        public override bool Change(string path, Action<WindowSettings> change) => false;
    }
}
