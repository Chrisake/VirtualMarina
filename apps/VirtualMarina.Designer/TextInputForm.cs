using VirtualMarina.Designer.Resources;

namespace VirtualMarina.Designer;

/// <summary>
/// A small dialog asking for one or more lines of text or choices: the marina's name, a new name, id and berth pattern
/// for something being renamed, or a berth's properties, with short fields side by side. It sizes itself to what it asks, so it reads the same at any display scaling.
/// </summary>
internal sealed class TextInputForm : Form
{
    private const int FullWidth = 368;
    private const int Gutter = 12;
    private const int HalfWidth = (FullWidth - Gutter) / 2;

    private readonly List<(Control Control, Func<string> Value)> _fields = [];

    /// <summary>Builds the dialog for a prompt.</summary>
    /// <param name="prompt">The title and the fields to ask for.</param>
    public TextInputForm(DesignerPrompt prompt)
    {
        ArgumentNullException.ThrowIfNull(prompt);
        AutoScaleDimensions = new SizeF(96f, 96f);
        AutoScaleMode = AutoScaleMode.Dpi;
        Text = prompt.Title;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimizeBox = false;
        MaximizeBox = false;
        ShowInTaskbar = false;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        BackColor = Theme.Surface;
        Font = Theme.Body;

        var content = new TableLayoutPanel
        {
            ColumnCount = 2,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Dock = DockStyle.Fill,
            Padding = new Padding(16, 16, 16, 8),
        };
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, HalfWidth + Gutter));
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, HalfWidth));

        var left = true;
        foreach (var field in prompt.Fields)
        {
            var cell = Field(field, first: _fields.Count == 0 || (_fields.Count == 1 && field.IsHalf && prompt.Fields[0].IsHalf));

            // The left one of a pair keeps clear of its neighbour.
            if (field.IsHalf && left) cell.Margin = cell.Margin with { Right = Gutter };
            content.Controls.Add(cell);
            if (!field.IsHalf) content.SetColumnSpan(cell, 2);
            left = !(field.IsHalf && left);
        }

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            FlowDirection = FlowDirection.RightToLeft,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(10, 6, 14, 10),
        };
        var ok = Theme.Action(Strings.DialogOk, (_, _) => Close(), primary: true);
        ok.DialogResult = DialogResult.OK;
        var cancel = Theme.Action(Strings.DialogCancel, (_, _) => Close());
        cancel.DialogResult = DialogResult.Cancel;
        buttons.Controls.Add(ok);
        buttons.Controls.Add(cancel);

        Controls.Add(content);
        Controls.Add(buttons);
        AcceptButton = ok;
        CancelButton = cancel;
    }

    /// <summary>What the fields hold, in the order they were asked.</summary>
    public IReadOnlyList<string> Values => _fields.Select(entry => entry.Value()).ToList();

    /// <summary>Starts with the first field's text selected, ready to be typed over.</summary>
    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (_fields.Count == 0) return;
        _fields[0].Control.Focus();
        if (_fields[0].Control is TextBox box) box.SelectAll();
    }

    /// <summary>One field in a cell of its own: its label, then the text box or list, then its hint.</summary>
    private TableLayoutPanel Field(DesignerPromptField field, bool first)
    {
        var width = field.IsHalf ? HalfWidth : FullWidth;
        var cell = new TableLayoutPanel
        {
            ColumnCount = 1,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Margin = new Padding(0, first ? 0 : 10, 0, 0),
        };
        cell.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, width));
        cell.Controls.Add(new Label
        {
            Text = field.Label,
            AutoSize = true,
            MaximumSize = new Size(width, 0),
            ForeColor = Theme.TextSoft,
            Margin = new Padding(0, 0, 0, 6),
        });

        Control input = field.Choices is { } choices ? List(field, choices) : Box(field);
        input.AccessibleName = field.Label;
        input.AccessibleDescription = field.Hint;
        input.Dock = DockStyle.Top;
        input.Margin = Padding.Empty;
        cell.Controls.Add(input);

        if (field.Hint is not null)
        {
            cell.Controls.Add(new Label
            {
                Text = field.Hint,
                AutoSize = true,
                MaximumSize = new Size(width, 0),
                ForeColor = Theme.TextSoft,
                Font = Theme.Small,
                Margin = new Padding(0, 4, 0, 0),
            });
        }

        return cell;
    }

    private TextBox Box(DesignerPromptField field)
    {
        var box = new TextBox { Text = field.Value, BorderStyle = BorderStyle.FixedSingle, ReadOnly = field.IsReadOnly, TabStop = !field.IsReadOnly };
        _fields.Add((box, () => box.Text));
        return box;
    }

    private ComboBox List(DesignerPromptField field, IReadOnlyList<DesignerPromptChoice> choices)
    {
        var list = Theme.Choice();
        list.DisplayMember = nameof(DesignerPromptChoice.Text);
        foreach (var choice in choices) list.Items.Add(choice);
        list.SelectedItem = choices.FirstOrDefault(choice => choice.Value == field.Value);
        list.Enabled = !field.IsReadOnly;
        _fields.Add((list, () => (list.SelectedItem as DesignerPromptChoice)?.Value ?? field.Value));
        return list;
    }
}
