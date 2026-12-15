using System.Globalization;
using VirtualMarina.Core.Domain;
using VirtualMarina.Core.Rendering;
using VirtualMarina.TestHost.WinForms.Resources;

namespace VirtualMarina.TestHost.WinForms;

/// <summary>The Strings.TabAppearance tab: live controls for <c>marinaView.Style</c> (waves, reflections, opacities, colors, trees, ...).</summary>
public partial class MainForm
{
    private readonly List<Action> _refreshAppearance = [];
    private bool _updatingAppearance;

    private TabPage CreateAppearancePage()
    {
        var page = new TabPage(Strings.TabAppearance) { Padding = new Padding(3), AutoScroll = true };
        var table = new TableLayoutPanel { ColumnCount = 3, AutoSize = true, Dock = DockStyle.Top, Padding = new Padding(4) };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 48f));

        MarinaStyle Style() => marinaView.Style;

        Header(table, Strings.HeaderWater);
        Slider(table, Strings.WaveHeight, 0f, 0.4f, () => Style().Water.WaveAmplitude, v => Style().Water.WaveAmplitude = v);
        Slider(table, Strings.WaveFrequency, 0.2f, 3f, () => Style().Water.WaveFrequency, v => Style().Water.WaveFrequency = v);
        Slider(table, Strings.WaveSpeed, 0f, 3f, () => Style().Water.WaveSpeed, v => Style().Water.WaveSpeed = v);
        Slider(table, Strings.SkyReflections, 0f, 1f, () => Style().Water.SkyReflection, v => Style().Water.SkyReflection = v);
        Slider(table, Strings.Ripples, 0f, 2f, () => Style().Water.Ripples, v => Style().Water.Ripples = v);
        Slider(table, Strings.SunGlints, 0f, 2f, () => Style().Water.SunGlints, v => Style().Water.SunGlints = v);
        Slider(table, Strings.BoatMotion, 0f, 3f, () => Style().Water.BoatMotion, v => Style().Water.BoatMotion = v);
        Slider(table, Strings.Fog, 0f, 0.006f, () => Style().Lighting.FogDensity, v => Style().Lighting.FogDensity = v, "0.0000");

        Header(table, Strings.HeaderBerths);
        Slider(table, Strings.PadOpacity, 0f, 1f, () => Style().Status.PadOpacity, v => Style().Status.PadOpacity = v);
        Slider(table, Strings.OccupiedBoats, 0f, 1f, () => Style().Status.OccupiedBoatOpacity, v => Style().Status.OccupiedBoatOpacity = v);
        Slider(table, Strings.ReservedBoats, 0f, 1f, () => Style().Status.ReservedBoatOpacity, v => Style().Status.ReservedBoatOpacity = v);
        Slider(table, Strings.TemporarilyFreeBoats, 0f, 1f, () => Style().Status.TemporarilyFreeBoatOpacity, v => Style().Status.TemporarilyFreeBoatOpacity = v);
        Slider(table, Strings.MarkerSize, 0.2f, 3f, () => Style().Status.StatusMarkerScale, v => Style().Status.StatusMarkerScale = v);

        var colors = new FlowLayoutPanel { AutoSize = true, WrapContents = true, Dock = DockStyle.Fill };
        foreach (var status in Enum.GetValues<BerthStatus>()) colors.Controls.Add(ColorButton(status));
        FullRow(table, colors);

        var checks = new FlowLayoutPanel { AutoSize = true, WrapContents = true, Dock = DockStyle.Fill };
        checks.Controls.Add(Check(Strings.StatusBuoys, () => Style().Status.ShowStatusMarkers, v => Style().Status.ShowStatusMarkers = v));
        checks.Controls.Add(Check(Strings.SelectionMarker, () => Style().Selection.ShowMarker, v => Style().Selection.ShowMarker = v));
        checks.Controls.Add(Check(Strings.PulseSelection, () => Style().Selection.Pulse, v => Style().Selection.Pulse = v));
        checks.Controls.Add(Check(Strings.Trees, () => Style().Land.ShowTrees, v => Style().Land.ShowTrees = v));
        FullRow(table, checks);

        var buttons = new FlowLayoutPanel { AutoSize = true, WrapContents = true, Dock = DockStyle.Fill };
        buttons.Controls.Add(CreateButton(Strings.CalmWater, (_, _) =>
        {
            var water = Style().Water;
            water.WaveAmplitude = 0.02f;
            water.SkyReflection = 0.25f;
            water.Ripples = 0.3f;
            water.SunGlints = 0.3f;
            water.BoatMotion = 0.3f;
            RefreshAppearance();
        }));
        buttons.Controls.Add(CreateButton(Strings.ResetStyle, (_, _) =>
        {
            marinaView.Style = new MarinaStyle();
            RefreshAppearance();
        }));
        FullRow(table, buttons);

        page.Controls.Add(table);
        RefreshAppearance();
        return page;
    }

    private void RefreshAppearance()
    {
        _updatingAppearance = true;
        try
        {
            foreach (var refresh in _refreshAppearance) refresh();
        }
        finally
        {
            _updatingAppearance = false;
        }
    }

    private void Header(TableLayoutPanel table, string text)
    {
        var label = new Label { Text = text, AutoSize = true, Font = _headerFont, Margin = new Padding(0, 10, 0, 2) };
        FullRow(table, label);
    }

    private static void FullRow(TableLayoutPanel table, Control control)
    {
        var row = table.RowCount++;
        table.Controls.Add(control, 0, row);
        table.SetColumnSpan(control, 3);
    }

    private void Slider(TableLayoutPanel table, string caption, float min, float max, Func<float> get, Action<float> set, string format = "0.00")
    {
        const int steps = 100;
        var track = new TrackBar { Minimum = 0, Maximum = steps, TickStyle = TickStyle.None, AutoSize = false, Height = 26, Dock = DockStyle.Fill };
        var value = new Label { AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 6, 0, 0) };
        track.ValueChanged += (_, _) =>
        {
            var v = min + (max - min) * track.Value / steps;
            value.Text = v.ToString(format, CultureInfo.CurrentCulture);
            if (!_updatingAppearance) set(v);
        };
        _refreshAppearance.Add(() =>
        {
            track.Value = Math.Clamp((int)MathF.Round((get() - min) / (max - min) * steps), 0, steps);
            value.Text = get().ToString(format, CultureInfo.CurrentCulture);
        });

        var row = table.RowCount++;
        table.Controls.Add(new Label { Text = caption, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 6, 6, 0) }, 0, row);
        table.Controls.Add(track, 1, row);
        table.Controls.Add(value, 2, row);
    }

    private CheckBox Check(string caption, Func<bool> get, Action<bool> set)
    {
        var box = new CheckBox { Text = caption, AutoSize = true };
        box.CheckedChanged += (_, _) =>
        {
            if (!_updatingAppearance) set(box.Checked);
        };
        _refreshAppearance.Add(() => box.Checked = get());
        return box;
    }

    private Button ColorButton(BerthStatus status)
    {
        var button = new Button { Text = status.GetDisplayName(), AutoSize = true, FlatStyle = FlatStyle.Flat };
        void Paint()
        {
            button.FlatAppearance.BorderColor = ToColor(marinaView.Style.Status.Get(status));
            button.FlatAppearance.BorderSize = 3;
        }

        button.Click += (_, _) =>
        {
            using var dialog = new ColorDialog { Color = ToColor(marinaView.Style.Status.Get(status)), FullOpen = true };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            marinaView.Style.Status.Set(status, ColorRgba.FromBytes(dialog.Color.R, dialog.Color.G, dialog.Color.B));
            Paint();
        };
        _refreshAppearance.Add(Paint);
        return button;
    }

    /// <summary>
    /// A style colour as a GDI+ one. Style channels may run past 1 (a light brighter than white) or below 0, which
    /// Color.FromArgb refuses, so each channel is brought into the byte range first.
    /// </summary>
    private static Color ToColor(ColorRgba color) => Color.FromArgb(Channel(color.R), Channel(color.G), Channel(color.B));

    private static int Channel(float value) => float.IsFinite(value) ? Math.Clamp((int)MathF.Round(value * 255f), 0, 255) : 0;
}
