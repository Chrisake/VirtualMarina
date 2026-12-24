using System.Drawing.Drawing2D;
using VirtualMarina.Designer.Resources;

namespace VirtualMarina.Designer;

/// <summary>Help ▸ Shortcuts: a narrow, scrolling column with a card for each group of keys.</summary>
internal sealed class ShortcutsForm : Form
{
    private const int KeysWidth = 156;

    private readonly Panel _scroller = new() { AutoScroll = true, Dock = DockStyle.Fill, BackColor = Theme.Background };

    /// <summary>Builds the dialog.</summary>
    /// <param name="sections">What it lists.</param>
    public ShortcutsForm(IReadOnlyList<ShortcutSection> sections)
    {
        ArgumentNullException.ThrowIfNull(sections);
        SuspendLayout();
        AutoScaleDimensions = new SizeF(96f, 96f);
        AutoScaleMode = AutoScaleMode.Dpi;
        Text = Strings.ShortcutsTitle;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimizeBox = false;
        MaximizeBox = false;
        ShowInTaskbar = false;
        BackColor = Theme.Surface;
        ForeColor = Theme.Text;
        Font = Theme.Body;
        ClientSize = new Size(540, 620);

        var stack = new TableLayoutPanel
        {
            ColumnCount = 1,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Dock = DockStyle.Top,
            Padding = new Padding(12, 12, 12, 2),
        };
        stack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        foreach (var section in sections) stack.Controls.Add(Card(section));
        _scroller.Controls.Add(stack);

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            FlowDirection = FlowDirection.RightToLeft,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(10, 6, 10, 8),
        };
        var ok = Theme.Action(Strings.DialogOk, (_, _) => Close(), primary: true);
        ok.DialogResult = DialogResult.OK;
        buttons.Controls.Add(ok);

        Controls.Add(_scroller);
        Controls.Add(buttons);
        AcceptButton = ok;
        CancelButton = ok;
        ActiveControl = ok;
        ResumeLayout(performLayout: true);
    }

    /// <summary>Keeps the dialog on a screen too short for it.</summary>
    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        var screen = Screen.FromControl(Owner ?? this).WorkingArea;
        if (Height <= screen.Height) return;
        Height = screen.Height;
        Top = screen.Top;
    }

    /// <summary>The arrows and paging keys scroll the list, which has nothing of its own to take the focus.</summary>
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        var page = _scroller.ClientSize.Height * 9 / 10;
        var line = LogicalToDeviceUnits(40);
        int? step = keyData switch
        {
            Keys.Down => line,
            Keys.Up => -line,
            Keys.PageDown => page,
            Keys.PageUp => -page,
            Keys.Home => -_scroller.DisplayRectangle.Height,
            Keys.End => _scroller.DisplayRectangle.Height,
            _ => null,
        };
        if (step is null) return base.ProcessCmdKey(ref msg, keyData);

        _scroller.AutoScrollPosition = new Point(0, Math.Max(0, step.Value - _scroller.AutoScrollPosition.Y));
        return true;
    }

    private static Panel Card(ShortcutSection section)
    {
        var card = Theme.Card(section.Title, out var table);
        table.ColumnStyles[0].Width = KeysWidth;
        if (section.Note is not null) Theme.FullRow(table, Theme.Hint(section.Note));

        foreach (var shortcut in section.Rows)
        {
            var row = table.RowCount++;
            var keys = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                MaximumSize = new Size(KeysWidth, 0),
                Margin = new Padding(0, 1, 0, 1),
            };
            foreach (var key in shortcut.Keys) keys.Controls.Add(new KeyCap(key));
            table.Controls.Add(keys, 0, row);
            table.Controls.Add(
                new Label
                {
                    Text = shortcut.Description,
                    AutoSize = true,
                    UseMnemonic = false,
                    Dock = DockStyle.Fill,
                    Margin = new Padding(0, 5, 0, 4),
                },
                1,
                row);
        }

        return card;
    }

    /// <summary>A key, or something done with the mouse, drawn as a key cap.</summary>
    private sealed class KeyCap : Label
    {
        public KeyCap(string text)
        {
            Text = text;
            Font = Theme.Small;
            AutoSize = true;
            UseMnemonic = false;
            Padding = new Padding(4, 3, 4, 3);
            Margin = new Padding(0, 2, 4, 2);
        }

        protected override void OnPaintBackground(PaintEventArgs pevent)
        {
            base.OnPaintBackground(pevent);
            var g = pevent.Graphics;
            var corner = LogicalToDeviceUnits(6);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using var cap = new GraphicsPath();
            cap.AddArc(0, 0, corner, corner, 180, 90);
            cap.AddArc(Width - 1 - corner, 0, corner, corner, 270, 90);
            cap.AddArc(Width - 1 - corner, Height - 1 - corner, corner, corner, 0, 90);
            cap.AddArc(0, Height - 1 - corner, corner, corner, 90, 90);
            cap.CloseFigure();
            using var fill = new SolidBrush(Theme.Background);
            using var edge = new Pen(Theme.Border);
            g.FillPath(fill, cap);
            g.DrawPath(edge, cap);
        }
    }
}
