using AxKit.Core;

namespace AxKit.Forms;

/// <summary>
/// Actions, Insert template (docs/axTemplate/SPEC.md TP-5): the window's own templates, then the user's, axTemplate's
/// templates checked for this app or for every axKit app (<see cref="TemplateStore"/>), each a command, so that the
/// command palette lists them all. The user's are read from their folder off the UI thread as the window comes up and each time it is active again, and
/// listed from what that read gave; a template's file is read again when it is chosen. Where it is put in is the
/// window's: the editor shell puts it into its text as one undo step, a window with a field to write in names the
/// field (<see cref="TemplateField"/>) and the base puts it in there. The fields of notices are reached by axTemplate's
/// launcher instead (Ctrl+Shift+Right bracket), since the palette never opens over a notice.
/// </summary>
public abstract partial class AxKitForm
{
    /// <summary>The user's templates for this app as the last read gave them, in the order of their names.</summary>
    private IReadOnlyList<Template> _userTemplates = [];

    /// <summary>The latest read of the templates: an earlier one that ends later is dropped.</summary>
    private int _templateReads;

    /// <summary>
    /// The field a template goes into, in a window that has one to write in and no text of its own (the conversation
    /// windows' input field: axChatCloud's message, axTerminal's command, axCalc's expression): the bar's Actions menu
    /// then holds Insert template (<see cref="PlaceMenuBar"/>). Null, the default, for none; the editor shell makes
    /// its own menu.
    /// </summary>
    protected virtual AxKitTextBox? TemplateField => null;

    /// <summary>
    /// Actions, Insert template: <paramref name="own"/>, the window's own templates, then the user's, made again as
    /// the menu opens or the palette reads it. <paramref name="insert"/> puts a template in, given its name and its text.
    /// <paramref name="sentNext"/>, for a field the user sends next (<see cref="TemplateField"/>), gives what the field
    /// would hold with a template's text in it: each entry is then act and carries it (mcp.md MC-7.3a), so that a run
    /// through axKit Tools asks first and shows it; null for the editors, where a template is an edit Ctrl+Z undoes.
    /// </summary>
    protected ToolStripMenuItem CreateInsertTemplateMenu(IReadOnlyList<EditorTemplate> own, Action<string, string> insert, Func<string, AxKit.Core.Mcp.RunPayload>? sentNext = null)
    {
        var menu = new ToolStripMenuItem("Insert &template");
        foreach (var template in own)
        {
            void Put() => insert(MenuText.Plain(template.Label), template.Text);
            // The mark follows the field, not who wrote the template: a window's own template put into a field the user
            // sends next asks first as the user's own do.
            Add(menu, sentNext is null
                ? new Command(template.Label, Keys.None, Put) { Mark = CommandMark.Change }
                : new Command(template.Label, Keys.None, Put) { Mark = CommandMark.Act, Payload = () => sentNext(template.Text) });
        }

        var kept = menu.DropDownItems.Count;
        CommandPalette.RefreshedOnOpening(menu, () => FillUserTemplates(menu, kept, insert, sentNext));
        FillUserTemplates(menu, kept, insert, sentNext);
        Activated += (_, _) => ReadUserTemplates(() => FillUserTemplates(menu, kept, insert, sentNext));
        ReadUserTemplates(() => FillUserTemplates(menu, kept, insert, sentNext));
        return menu;
    }

    /// <summary>
    /// Whether the forms' fields get their menu of templates (TP-5.5), shown as Windows' own (NativeMenu), which the
    /// NVDA pass hears (tests/nvda-scripts/axTask-template-in-a-form.txt); false keeps Windows' menu, should a pass
    /// hear none.
    /// </summary>
    private static readonly bool FormTemplatesOn = true;

    /// <summary>
    /// A form's text fields, in an app whose templates have a check (<see cref="TemplateStore.AppsWithField"/>; TP-5.5,
    /// the maintainer's answer of 2026-11-24, "Insert template in forms too"): Shift+F10, the Applications key or a right
    /// click on one lists the templates checked for this app, numbered, and one chosen is put in at the field's caret as
    /// Insert template puts it in. The form is a notice, where no command of the bar is offered (AX-8.12), so the field's
    /// own context menu holds them in place of Windows' edit menu, whose commands are keys. A field that is only read or
    /// holds a password has none. The folder is read again, off the UI thread, as the form opens.
    /// </summary>
    private void OfferTemplatesInForm(FormControls controls)
    {
        if (!TemplateStore.AppsWithField.Contains(AppName, StringComparer.Ordinal))
        {
            return;
        }

        var boxes = TextFieldsOf(controls).ToList();
        if (boxes.Count == 0)
        {
            return;
        }

        ReadUserTemplates(() => { });
        foreach (var box in boxes)
        {
            var strip = new ContextMenuStrip { AccessibleName = "Templates" };
            // Filled now as well as at each opening: an empty strip never raises Opening.
            FillFieldTemplates(strip, box);
            strip.Opening += (_, _) => FillFieldTemplates(strip, box);
            // The keyboard's menu is a native one (AxKitForm.ShowFieldMenu, NativeMenu), which raises no Opening: it fills the strip through this.
            strip.Tag = (Action)(() => FillFieldTemplates(strip, box));
            box.ContextMenuStrip = strip;
            box.Disposed += (_, _) => strip.Dispose();
        }
    }

    private static IEnumerable<AxKitTextBox> TextFieldsOf(Control parent)
    {
        foreach (Control control in parent.Controls)
        {
            if (control is AxKitTextBox { ReadOnly: false, UseSystemPasswordChar: false, PasswordChar: '\0' } box)
            {
                yield return box;
            }

            foreach (var inner in TextFieldsOf(control))
            {
                yield return inner;
            }
        }
    }

    /// <summary>A form field's menu of templates: the user's for this app as the last read gave them, or one line that says there are none.</summary>
    private void FillFieldTemplates(ContextMenuStrip strip, AxKitTextBox box)
    {
        strip.Items.Clear();
        for (var i = 0; i < _userTemplates.Count; i++)
        {
            var template = _userTemplates[i];
            strip.Items.Add(CommandPalette.Marked(new ToolStripMenuItem(AxKitWindows.Label(i, template.Title), null, (_, _) => InsertUserTemplate(template, (name, text) => InsertInto(box, name, text))), CommandMark.Change));
        }

        if (_userTemplates.Count == 0)
        {
            strip.Items.Add(CommandPalette.Marked(new ToolStripMenuItem($"&No templates of your own for {AppName} yet: axTemplate makes them", null, (_, _) => Announce($"No templates of your own for {AppName} yet", true)), CommandMark.Read));
        }
    }

    /// <summary>The templates' folder read off the UI thread, then <paramref name="filled"/> run with what it gave.</summary>
    private void ReadUserTemplates(Action filled) => Do(async () =>
    {
        var read = ++_templateReads;
        var app = AppName;
        IReadOnlyList<Template> templates;
        try
        {
            templates = await Task.Run(() => TemplateStore.Read(AppPaths.TemplatesRoot).Templates.Where(template => template.ShowsInApp(app)).ToList());
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException or InvalidDataException)
        {
            // Every kind a read of a file throws is caught here: one that escaped would reach the window's own
            // handler, whose log line holds the exception's message, and that message names the file (TP-7.3).
            // TP-7.3: that it failed, never a name.
            Log.Error("The templates' folder could not be read: " + ex.GetType().Name);
            return;
        }

        if (read != _templateReads || IsDisposed)
        {
            return;
        }

        _userTemplates = templates;
        filled();
    });

    /// <summary>
    /// The user's templates after the window's own, numbered as the recent files are; one line that says so when there
    /// are none. With <paramref name="sentNext"/> (<see cref="CreateInsertTemplateMenu"/>) each is act and carries what
    /// the field would hold, and a run through axKit Tools puts in the text the question showed, never the file read again.
    /// </summary>
    private void FillUserTemplates(ToolStripMenuItem menu, int kept, Action<string, string> insert, Func<string, AxKit.Core.Mcp.RunPayload>? sentNext)
    {
        while (menu.DropDownItems.Count > kept)
        {
            menu.DropDownItems.RemoveAt(kept);
        }

        if (kept > 0)
        {
            menu.DropDownItems.Add(new ToolStripSeparator());
        }

        for (var i = 0; i < _userTemplates.Count; i++)
        {
            var template = _userTemplates[i];
            var label = AxKitWindows.Label(i, template.Title);
            menu.DropDownItems.Add(sentNext is null
                ? CommandPalette.Marked(new ToolStripMenuItem(label, null, (_, _) => InsertUserTemplate(template, insert)), CommandMark.Change)
                : CommandPalette.Carrying(CommandPalette.Marked(new ToolStripMenuItem(label, null, (_, _) => InsertSentNext(template, insert)), CommandMark.Act), () => sentNext(template.Text)));
        }

        if (_userTemplates.Count == 0)
        {
            // Says only that there are none: no entry for the palette or axKit Tools, which would run nothing.
            menu.DropDownItems.Add(CommandPalette.NoEntry(new ToolStripMenuItem($"&No templates of your own for {AppName} yet")));
        }
    }

    /// <summary>A template of the user's own: its file read again off the UI thread, so that a change made in axTemplate a moment ago is in, then put in.</summary>
    private void InsertUserTemplate(Template template, Action<string, string> insert) => Do(async () =>
    {
        var text = template.Text;
        try
        {
            text = await Task.Run(() =>
                Changes.ReadOrNull(template.Path) is { } now && TemplateStore.Parse(template.Path, now) is { } fresh ? fresh.Text : template.Text);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            // The text as the folder's read gave it.
        }

        insert(template.Title, text);
    });

    /// <summary>
    /// A template of the user's own put into the field the user sends next: by the user, as <see cref="InsertUserTemplate"/>
    /// puts it; in a run through axKit Tools, the text the question showed and compared (<see cref="TemplatePayload"/>),
    /// at once, its file never read again in between.
    /// </summary>
    private void InsertSentNext(Template template, Action<string, string> insert)
    {
        if (ToolScope.State == ToolRunState.Outside)
        {
            InsertUserTemplate(template, insert);
            return;
        }

        insert(template.Title, template.Text);
    }

    /// <summary>
    /// What a template would make of the field the user sends next (<see cref="TemplateField"/>; mcp.md MC-7.3a), for the
    /// question of a run through axKit Tools and its Yes: the field's whole text with the template put in at its
    /// selection, as <see cref="InsertInto"/> puts it in a run through axKit Tools, its place for the clipboard empty.
    /// </summary>
    private AxKit.Core.Mcp.RunPayload TemplatePayload(string template)
    {
        if (TemplateFieldNow() is not { } field)
        {
            return AxKit.Core.Mcp.McpRun.PutTemplateInField(null, clipboardLeftEmpty: false);
        }

        var whole = TextTemplate.Into(field.Text, field.SelectionStart, field.SelectionLength, Made(field, template, string.Empty).Text);
        return AxKit.Core.Mcp.McpRun.PutTemplateInField(whole, template.Contains(TextTemplate.ClipboardMark, StringComparison.Ordinal));
    }

    /// <summary>The field a template goes into now: <see cref="TemplateField"/> while it is there, shown, enabled and not read only; null when a question stands in its place. The question's payload and the insert ask the same.</summary>
    private AxKitTextBox? TemplateFieldNow() =>
        TemplateField is { IsDisposed: false, Visible: true, Enabled: true, ReadOnly: false } field ? field : null;

    /// <summary>
    /// A template put into <see cref="TemplateField"/> at its caret, in the place of its selection, with its marks
    /// filled (<see cref="TextTemplate"/>), the caret where the template says, the focus in the field, and "Thanks
    /// inserted" said. Never sent: the user reads it and sends it (TP-5.4). A field that is not there now (a question
    /// stands in its place) says so and nothing is put in. In a run through axKit Tools, asked or not, the clipboard is
    /// not read and its place stays empty, so that the field holds what the question showed (<see cref="TemplatePayload"/>).
    /// </summary>
    private void InsertIntoTemplateField(string name, string template)
    {
        if (TemplateFieldNow() is not { } field)
        {
            Announce("No field to put a template into now", true);
            return;
        }

        InsertInto(field, name, template, readClipboard: ToolScope.State == ToolRunState.Outside);
    }

    /// <summary>A template put into <paramref name="field"/> as <see cref="InsertIntoTemplateField"/> describes: a form's field too (TP-5.5).</summary>
    private void InsertInto(AxKitTextBox field, string name, string template, bool readClipboard = true)
    {
        if (field.IsDisposed)
        {
            return;
        }

        var clipboard = readClipboard && template.Contains(TextTemplate.ClipboardMark, StringComparison.Ordinal) ? TemplateClipboardText() : string.Empty;
        var (text, caret, oneLine) = Made(field, template, clipboard);
        var start = field.SelectionStart;
        field.Focus();
        field.SelectedText = text;
        field.PlaceCaret(Math.Min(start + caret, field.TextLength));
        Announce(oneLine ? $"{name} inserted on one line" : $"{name} inserted", true);
    }

    /// <summary>
    /// A template as it goes into <paramref name="field"/> in the place of its selection, with <paramref name="clipboard"/>
    /// for its clipboard mark: its text in the field's own line endings, the caret's place counted in them, and whether
    /// it was put on one line (TP-4.8: a field of one line says so itself, and gets the template on one line).
    /// </summary>
    private static (string Text, int Caret, bool OneLine) Made(AxKitTextBox field, string template, string clipboard)
    {
        var made = TextTemplate.Expand(template, field.SelectedText, clipboard);
        var oneLine = !field.Multiline && TextTemplate.HasLines(made);
        if (oneLine)
        {
            made = TextTemplate.OneLine(made);
        }

        return (made.Text.ReplaceLineEndings("\r\n"), made.Text[..made.Caret].ReplaceLineEndings("\r\n").Length, oneLine);
    }

    /// <summary>The clipboard's text, empty when it holds none or another program holds the clipboard at this moment.</summary>
    protected static string TemplateClipboardText()
    {
        try
        {
            return AxClipboard.ContainsText() ? AxClipboard.GetText() : string.Empty;
        }
        catch (System.Runtime.InteropServices.ExternalException)
        {
            return string.Empty;
        }
    }
}
