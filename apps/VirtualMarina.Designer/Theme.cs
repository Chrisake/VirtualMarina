using System.Drawing.Drawing2D;

namespace VirtualMarina.Designer;

/// <summary>Colors, fonts and the small building blocks the designer's panels are made of, so every screen looks the same.</summary>
internal static class Theme
{
    public static readonly Color Background = Color.FromArgb(0xF4, 0xF6, 0xF8);
    public static readonly Color Surface = Color.White;
    public static readonly Color Border = Color.FromArgb(0xDD, 0xE2, 0xE8);
    public static readonly Color Accent = Color.FromArgb(0x16, 0x5D, 0xC4);
    public static readonly Color AccentSoft = Color.FromArgb(0xE4, 0xEE, 0xFB);
    public static readonly Color Text = Color.FromArgb(0x1C, 0x25, 0x30);
    public static readonly Color TextSoft = Color.FromArgb(0x5C, 0x6B, 0x7A);
    public static readonly Color Danger = Color.FromArgb(0xC0, 0x39, 0x2B);

    // Every font the designer uses, made once. They live as long as the application, so they are never disposed.

    /// <summary>The heading of a side panel: the tool's name, "Look", "Cameras".</summary>
    public static readonly Font PanelTitle = new("Segoe UI Semibold", 13f);

    /// <summary>The application's name in the About box.</summary>
    public static readonly Font Title = new("Segoe UI Semibold", 16f);
    public static readonly Font Body = new("Segoe UI", 9f);
    public static readonly Font Small = new("Segoe UI", 8.25f);
    public static readonly Font Caption = new("Segoe UI Semibold", 8.25f);

    /// <summary>The toolbar's labels, a little larger than the body so the tools read at a glance.</summary>
    public static readonly Font Toolbar = new("Segoe UI", 9.5f);

    /// <summary>The activity log, where the columns line up.</summary>
    public static readonly Font Mono = new("Consolas", 8.5f);

    /// <summary>A titled white card: the panels of the inspector are all made of these.</summary>
    public static Panel Card(string title, out TableLayoutPanel content)
    {
        var card = new CardPanel
        {
            BackColor = Surface,
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(12, 10, 12, 12),
            Margin = new Padding(0, 0, 0, 10),
        };

        content = new TableLayoutPanel
        {
            ColumnCount = 2,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Dock = DockStyle.Top,
            Margin = Padding.Empty,
        };
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92f));
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

        var header = new Label
        {
            Text = Capitals(title),
            Font = Caption,
            ForeColor = TextSoft,
            AutoSize = true,
            Dock = DockStyle.Top,
            Margin = new Padding(0, 0, 0, 6),
            Padding = new Padding(0, 0, 0, 6),
        };

        card.Controls.Add(content);
        card.Controls.Add(header);
        return card;
    }

    /// <summary>Adds a labelled row to a card's table.</summary>
    public static T Row<T>(TableLayoutPanel table, string label, T control, string? tooltip = null)
        where T : Control
    {
        var row = table.RowCount++;
        var caption = new Label
        {
            Text = label,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            ForeColor = Text,
            Font = Body,
            Margin = new Padding(0, 7, 8, 4),
        };

        control.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        control.Margin = new Padding(0, 4, 0, 4);
        table.Controls.Add(caption, 0, row);
        table.Controls.Add(control, 1, row);
        if (tooltip is not null) Tips.SetToolTip(control, tooltip);
        return control;
    }

    /// <summary>Adds a control that spans both columns.</summary>
    public static T FullRow<T>(TableLayoutPanel table, T control)
        where T : Control
    {
        var row = table.RowCount++;
        control.Margin = new Padding(0, 4, 0, 4);
        table.Controls.Add(control, 0, row);
        table.SetColumnSpan(control, 2);
        return control;
    }

    /// <summary>
    /// Explanatory line inside a card. Docked, so the cell it sits in decides how wide it is and the text
    /// wraps to whatever width the panel has been dragged to.
    /// </summary>
    public static Label Hint(string text) => new()
    {
        Text = text,
        AutoSize = true,
        Dock = DockStyle.Fill,
        ForeColor = TextSoft,
        Font = Small,
        Margin = new Padding(0, 2, 0, 2),
    };

    /// <summary>A number field over one of the shared ranges, so both designers offer the same numbers. Its height follows its font.</summary>
    public static NumericUpDown Number(NumberRange range) => new()
    {
        Minimum = range.Min,
        Maximum = range.Max,
        Increment = range.Step,
        DecimalPlaces = range.Decimals,
        TextAlign = HorizontalAlignment.Right,
        Font = Body,
        BorderStyle = BorderStyle.FixedSingle,
    };

    /// <summary>A drop-down list; its height follows its font.</summary>
    public static ComboBox Choice() => new()
    {
        DropDownStyle = ComboBoxStyle.DropDownList,
        Font = Body,
        FlatStyle = FlatStyle.Flat,
    };

    /// <summary>A single-line text field, for names and patterns; its height follows its font.</summary>
    public static TextBox Field() => new()
    {
        Font = Body,
        BorderStyle = BorderStyle.FixedSingle,
    };

    /// <summary>Adds a heading that divides one card into sections, spanning both columns.</summary>
    public static Label Section(TableLayoutPanel table, string text)
    {
        var label = FullRow(table, new Label
        {
            Text = Capitals(text),
            AutoSize = true,
            Font = Caption,
            ForeColor = TextSoft,
        });

        label.Margin = new Padding(0, 14, 0, 2);
        return label;
    }

    /// <summary>
    /// The small round-arrow button that puts one setting back to its default. An icon rather than a word, because
    /// a panel of settings would otherwise carry the same label a dozen times over.
    /// </summary>
    /// <param name="onClick">What to put back.</param>
    public static Button Reset(EventHandler onClick)
    {
        var button = new Button
        {
            Text = Resources.Strings.ResetGlyph,
            Width = 24,
            Height = 22,
            FlatStyle = FlatStyle.Flat,
            Font = Body,
            BackColor = Surface,
            ForeColor = TextSoft,
            Margin = new Padding(6, 4, 0, 4),
            Cursor = Cursors.Hand,
            TabStop = false,
        };
        button.FlatAppearance.BorderColor = Border;
        button.Click += onClick;
        Tips.SetToolTip(button, Resources.Strings.ResetTip);
        return button;
    }

    /// <summary>Adds a labelled row with a reset button after the control.</summary>
    /// <param name="table">The card's table.</param>
    /// <param name="label">Row label.</param>
    /// <param name="control">The control itself.</param>
    /// <param name="onReset">What the reset button puts back.</param>
    /// <param name="tooltip">Optional explanation on the control.</param>
    public static T Row<T>(TableLayoutPanel table, string label, T control, EventHandler onReset, string? tooltip = null)
        where T : Control
    {
        var host = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Dock = DockStyle.Fill, Margin = Padding.Empty };
        host.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        host.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        control.Margin = new Padding(0, 4, 0, 4);
        control.Dock = DockStyle.Fill;
        host.Controls.Add(control, 0, 0);
        host.Controls.Add(Reset(onReset), 1, 0);

        Row(table, label, host, tooltip);
        return control;
    }

    /// <summary>
    /// A small square button carrying a glyph instead of a label, for rows where a worded button would push the
    /// line taller than the text beside it.
    /// </summary>
    /// <param name="glyph">The face: one character, not words.</param>
    /// <param name="tooltip">What it does, since the face alone does not say.</param>
    /// <param name="onClick">What it does when pressed.</param>
    /// <param name="danger">True to draw it as a destructive action.</param>
    public static Button Icon(string glyph, string tooltip, EventHandler onClick, bool danger = false)
    {
        var button = new Button
        {
            Text = glyph,
            Width = 24,
            Height = 22,
            FlatStyle = FlatStyle.Flat,
            Font = Body,
            BackColor = Surface,
            ForeColor = danger ? Danger : TextSoft,
            Margin = new Padding(3, 2, 3, 2),
            Cursor = Cursors.Hand,
            TabStop = false,
        };
        button.FlatAppearance.BorderColor = Border;
        button.Click += onClick;
        Tips.SetToolTip(button, tooltip);
        return button;
    }

    public static CheckBox Check(string text) => new()
    {
        Text = text,
        AutoSize = true,
        Font = Body,
        ForeColor = Text,
    };

    public static Button Action(string text, EventHandler onClick, bool primary = false)
    {
        var button = new Button
        {
            Text = text,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlatStyle = FlatStyle.Flat,
            Font = Body,
            Padding = new Padding(10, 5, 10, 5),
            Cursor = Cursors.Hand,
        };
        PaintButton(button, primary);
        button.Click += onClick;
        button.EnabledChanged += (_, _) => PaintButton(button, primary);
        return button;
    }

    /// <summary>The colours of an action button: the accent for the primary one, greyed out while it is disabled.</summary>
    private static void PaintButton(Button button, bool primary)
    {
        var enabled = button.Enabled;
        button.BackColor = !enabled ? Background : primary ? Accent : Surface;
        button.ForeColor = !enabled ? TextSoft : primary ? Color.White : Text;
        button.FlatAppearance.BorderColor = enabled && primary ? Accent : Border;
    }

    /// <summary>A slider with the value written beside it; <paramref name="format"/> turns the value into that text.</summary>
    public static Panel Slider(TrackBar bar, Label value, Func<int, string> format)
    {
        var host = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Dock = DockStyle.Top, Margin = Padding.Empty };
        host.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        host.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 60f));
        bar.Dock = DockStyle.Fill;
        bar.AutoSize = false;
        bar.Height = 26;
        // A percent column will shrink to nothing if the row runs out of width, and a track with no width left
        // cannot be dragged. This is the point below which the row scrolls sideways instead of swallowing it.
        bar.MinimumSize = new Size(120, 26);
        bar.TickStyle = TickStyle.None;
        value.AutoSize = false;
        value.Dock = DockStyle.Fill;
        value.TextAlign = ContentAlignment.MiddleRight;
        value.Font = Body;
        value.ForeColor = TextSoft;
        bar.ValueChanged += (_, _) => value.Text = format(bar.Value);
        value.Text = format(bar.Value);
        host.Controls.Add(bar, 0, 0);
        host.Controls.Add(value, 1, 0);
        return host;
    }

    public static readonly ToolTip Tips = new() { AutoPopDelay = 12000, InitialDelay = 350, ReshowDelay = 120 };

    /// <summary>
    /// A card's panel. It repaints whole when resized, so the border drawn round its edge moves with it instead of
    /// leaving a trail of old edges behind when the column is dragged wider or narrower.
    /// </summary>
    private sealed class CardPanel : Panel
    {
        private int _measuredWidth = -1;

        public CardPanel()
        {
            SetStyle(ControlStyles.ResizeRedraw | ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
        }

        /// <summary>The height the card's content needs at the width the card has.</summary>
        /// <remarks>
        /// An ordinary auto-sized panel asks its content how tall it is without saying how wide it may be. A hint that
        /// wraps, or a row of buttons that folds over, then counts for less than it takes, and the bottom of the card is
        /// cut off by the difference: the longer the language's words, the more of it.
        /// </remarks>
        public override Size GetPreferredSize(Size proposedSize)
        {
            // Asked without a width (0 or 1) or with more than there is, the card answers for the width it stands at.
            var width = proposedSize.Width > 1 && (Width <= 1 || proposedSize.Width < Width) ? proposedSize.Width : Width;
            var inner = new Size(Math.Max(1, width - Padding.Horizontal), 0);
            return new Size(width, Padding.Vertical + Controls.Cast<Control>().Sum(control => control.GetPreferredSize(inner).Height));
        }

        /// <summary>At another width the text wraps differently, so whatever holds the card has to ask it again.</summary>
        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            if (Width == _measuredWidth) return;
            _measuredWidth = Width;
            Parent?.PerformLayout(this, nameof(PreferredSize));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using var pen = new Pen(Border);
            e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        }
    }

    /// <summary>Flat, light look for the top toolbar with a clear "this tool is active" state.</summary>
    public sealed class ToolbarRenderer : ToolStripProfessionalRenderer
    {
        public ToolbarRenderer()
            : base(new Colors())
        {
            RoundedEdges = false;
        }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            e.Graphics.Clear(Surface);
            using var pen = new Pen(Border);
            e.Graphics.DrawLine(pen, 0, e.ToolStrip.Height - 1, e.ToolStrip.Width, e.ToolStrip.Height - 1);
        }

        protected override void OnRenderButtonBackground(ToolStripItemRenderEventArgs e)
        {
            if (e.Item is not ToolStripButton button)
            {
                base.OnRenderButtonBackground(e);
                return;
            }

            var bounds = new Rectangle(1, 1, e.Item.Width - 2, e.Item.Height - 2);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (button.Checked)
            {
                using var fill = new SolidBrush(Accent);
                g.FillRectangle(fill, bounds);
            }
            else if (button.Selected && button.Enabled)
            {
                using var fill = new SolidBrush(AccentSoft);
                g.FillRectangle(fill, bounds);
            }
        }

        private sealed class Colors : ProfessionalColorTable
        {
            public override Color ToolStripBorder => Border;

            public override Color SeparatorDark => Border;

            public override Color SeparatorLight => Border;
        }
    }

    /// <summary>
    /// A heading in capitals. Greek ones are written without the accents of the small letters, which ToUpper keeps.
    /// </summary>
    private static string Capitals(string text) => string.Concat(text.ToUpperInvariant().Select(letter => letter switch
    {
        'Ά' => 'Α',
        'Έ' => 'Ε',
        'Ή' => 'Η',
        'Ί' => 'Ι',
        'Ό' => 'Ο',
        'Ύ' => 'Υ',
        'Ώ' => 'Ω',
        _ => letter,
    }));
}
