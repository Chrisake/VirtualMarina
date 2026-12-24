using System.Drawing.Drawing2D;
using VirtualMarina.Designer.Resources;

namespace VirtualMarina.Designer;

/// <summary>Help ▸ About: a picture across the top, then the name, the version and what the designer runs on.</summary>
internal sealed class AboutForm : Form
{
    private const int PictureWidth = 480;
    private const int PictureHeight = 190;
    private const int Side = 24;
    private const int TextWidth = PictureWidth - 2 * Side;
    private const int LabelWidth = 100;

    private readonly Bitmap _picture;

    /// <summary>Builds the dialog.</summary>
    /// <param name="about">What it says.</param>
    public AboutForm(AboutInfo about)
    {
        ArgumentNullException.ThrowIfNull(about);
        AutoScaleDimensions = new SizeF(96f, 96f);
        AutoScaleMode = AutoScaleMode.Dpi;
        Text = Strings.AboutTitle;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimizeBox = false;
        MaximizeBox = false;
        ShowInTaskbar = false;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        BackColor = Theme.Surface;
        ForeColor = Theme.Text;
        Font = Theme.Body;

        using (var stream = typeof(AboutForm).Assembly.GetManifestResourceStream("about.png")!)
        using (var image = Image.FromStream(stream))
        {
            _picture = new Bitmap(image);
        }

        var content = new TableLayoutPanel
        {
            ColumnCount = 1,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Dock = DockStyle.Fill,
        };
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, PictureWidth));
        content.Controls.Add(new SmoothPicture
        {
            Image = _picture,
            SizeMode = PictureBoxSizeMode.StretchImage,
            Size = new Size(PictureWidth, PictureHeight),
            Margin = Padding.Empty,
        });
        var name = Line(about.Name, Theme.Title, Theme.Text, top: 16);
        name.Margin = name.Margin with { Left = Side - 5 };   // larger letters start further inside their label
        content.Controls.Add(name);
        content.Controls.Add(Line(about.Version, Theme.Body, Theme.Accent, top: 0));
        content.Controls.Add(Line(about.Description, Theme.Body, Theme.Text, top: 10));
        content.Controls.Add(Rule(top: 14));
        content.Controls.Add(Details(about.Details));
        content.Controls.Add(Rule(top: 8));
        content.Controls.Add(Line(about.Copyright, Theme.Small, Theme.TextSoft, top: 10));

        var ok = Theme.Action(Strings.DialogOk, (_, _) => Close(), primary: true);
        ok.DialogResult = DialogResult.OK;
        ok.Anchor = AnchorStyles.Right;
        ok.Margin = new Padding(0, 4, Side, 16);
        content.Controls.Add(ok);

        Controls.Add(content);
        AcceptButton = ok;
        CancelButton = ok;
        ActiveControl = ok;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) _picture.Dispose();
    }

    private static Label Line(string text, Font font, Color color, int top) => new()
    {
        Text = text,
        Font = font,
        ForeColor = color,
        AutoSize = true,
        UseMnemonic = false,
        MaximumSize = new Size(TextWidth, 0),
        Margin = new Padding(Side - 3, top, Side, 0),
    };

    private static Panel Rule(int top) => new()
    {
        BackColor = Theme.Border,
        Size = new Size(TextWidth, 1),
        Margin = new Padding(Side, top, Side, 0),
    };

    private static TableLayoutPanel Details(IReadOnlyList<AboutDetail> details)
    {
        var table = new TableLayoutPanel
        {
            ColumnCount = 2,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Margin = new Padding(Side - 3, 8, Side, 0),
        };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, LabelWidth));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, TextWidth - LabelWidth));
        foreach (var detail in details)
        {
            table.Controls.Add(Cell(detail.Label, Theme.TextSoft, LabelWidth));
            table.Controls.Add(Cell(detail.Value, Theme.Text, TextWidth - LabelWidth));
        }

        return table;
    }

    private static Label Cell(string text, Color color, int width) => new()
    {
        Text = text,
        ForeColor = color,
        AutoSize = true,
        UseMnemonic = false,
        MaximumSize = new Size(width, 0),
        Margin = new Padding(0, 3, 0, 3),
    };

    /// <summary>A picture box that shrinks its image smoothly; the ordinary one leaves thin lines ragged.</summary>
    private sealed class SmoothPicture : PictureBox
    {
        protected override void OnPaint(PaintEventArgs pe)
        {
            pe.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            pe.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
            base.OnPaint(pe);
        }
    }
}
