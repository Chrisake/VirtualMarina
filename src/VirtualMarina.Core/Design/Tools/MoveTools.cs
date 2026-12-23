using System.Numerics;
using VirtualMarina.Core.Domain;
using VirtualMarina.Core.Input;
using VirtualMarina.Core.Mathematics;
using VirtualMarina.Core.Resources;

namespace VirtualMarina.Core.Design;

/// <summary>
/// <see cref="DesignTool.MoveBerths"/>: drag one of the selected berths to move them all. The berths stay where they are
/// until the button is let go; until then only their outlines move. A selected pier is moved, or made longer or shorter, the same
/// way (<see cref="PierMover"/>).
/// </summary>
internal sealed class MoveBerthsTool : BerthSelectionTool
{
    /// <summary>How far an arrow key moves the berths, and how far with Shift, in meters.</summary>
    private const float Step = 0.1f;
    private const float LongStep = 1f;

    /// <summary>How nearly along the pier an arrow must point on screen to move berths along it (the cosine of 60°).</summary>
    private const float ArrowReach = 0.5f;

    /// <summary>A shorter drag than this is a hand that shook, in meters.</summary>
    private const float SmallestMove = 0.01f;

    private string? _grabbed;
    private string[] _ids = [];
    private Vector2 _from;
    private Vector2? _to;
    private object? _lastNudge;
    private string? _nudged;
    private string? _nudgeRefused;
    private readonly PierMover _pier;

    public MoveBerthsTool(MarinaDesigner designer)
        : base(designer)
    {
        _pier = new PierMover(designer);
    }

    public override string Hint =>
        Designer.SelectedPier is not null ? Strings.HintMovePier
        : Marina.SelectedBerths.Count == 0 ? Strings.HintMoveBerthsNone
        : Strings.HintMoveBerths;

    public override bool IsDragging => _grabbed is not null || _pier.IsDragging;

    /// <summary>Only a drag that starts on a selected berth, or the selected pier, moves anything; any other is the camera's.</summary>
    public override bool CapturesDragAt(float x, float y) => SelectedUnder(x, y) is not null || _pier.IsOver(x, y);

    public override void OnHover(float x, float y) => _pier.Hover(x, y);

    public override void ClearHover() => _pier.ClearHover();

    /// <summary>The tooltip of the berth selected would lie over the berths beside it.</summary>
    public override void OnPickedUp() => Marina.ClosePopup();

    public override void OnClick(float x, float y, InputModifiers modifiers)
    {
        base.OnClick(x, y, modifiers);
        Marina.ClosePopup();
    }

    public override void BeginDrag(float x, float y)
    {
        CancelDrag();
        if (_pier.Begin(x, y)) return;
        if (SelectedUnder(x, y) is not { } berth || Picker.PlanPointAt(x, y, PadHeight(berth)) is not { } point) return;
        _grabbed = berth.Id;
        _ids = Marina.SelectedBerths.Select(selected => selected.Id).ToArray();
        _from = point;
    }

    public override void Drag(float x, float y)
    {
        if (_pier.IsDragging) _pier.Drag(x, y);
        if (_grabbed is null || Marina.GetBerth(_grabbed) is not { } berth) return;
        if (Picker.PlanPointAt(x, y, PadHeight(berth)) is { } point) _to = point;
        Designer.InvalidateOverlay();
    }

    public override void EndDrag()
    {
        if (_pier.IsDragging)
        {
            if (_pier.End()) Designer.Tool = DesignTool.SelectArea;
            return;
        }

        var offset = Offset();
        var ids = _ids;
        CancelDrag();
        if (offset is not { } by || by.Length() < SmallestMove) return;

        // Put down once it has done its work, so the next drag does not move them again by mistake.
        if (Designer.TryChange(() => Designer.MoveBerths(ids, by, Free), Strings.ToolMoveBerths, out _)) Designer.Tool = DesignTool.SelectArea;
    }

    /// <summary>A drag that was cut short was not finished by the user, so nothing moves.</summary>
    public override void LoseDrag() => CancelDrag();

    public override bool CancelDrag()
    {
        if (_pier.Cancel()) return true;
        if (_grabbed is null) return false;
        _grabbed = null;
        _ids = [];
        _to = null;
        Designer.InvalidateOverlay();
        return true;
    }

    public override bool ShowsModifiers(InputModifiers changed) => IsDragging && (changed & (InputModifiers.Alt | InputModifiers.Shift)) != 0;

    /// <summary>
    /// Moves the selected berths a step the way the arrow points on screen: along the pier for berths on one, so an arrow
    /// pointing across it does nothing. A selected pier moves along its own line or square to it. Presses that follow each
    /// other are one step to undo.
    /// </summary>
    public override bool OnArrow(MarinaKey key, InputModifiers modifiers)
    {
        var berths = Marina.SelectedBerths;
        if (berths.Count == 0 && Designer.SelectedPier is null) return false;
        if (IsDragging) return true;

        var direction = OnScreen(key);
        var step = (modifiers & InputModifiers.Shift) != 0 ? LongStep : Step;
        if (Designer.SelectedPier is { } moving)
        {
            var (along, across) = (Vector2.Dot(direction, moving.Direction), Vector2.Dot(direction, moving.LocalX));
            var way = MathF.Abs(along) >= MathF.Abs(across) ? moving.Direction * MathF.Sign(along) : moving.LocalX * MathF.Sign(across);
            Nudge(moving.Id, () => Designer.MovePier(moving.Id, way * step));
            return true;
        }

        if (berths.Select(EdgeOf).FirstOrDefault(edge => edge is not null) is { } edge)
        {
            var along = Vector2.Dot(direction, edge.Direction);
            if (MathF.Abs(along) < ArrowReach) return true;
            direction = edge.Direction * MathF.Sign(along);
        }

        var ids = berths.Select(berth => berth.Id).ToArray();
        Nudge(string.Join("\n", ids), () => Designer.MoveBerths(ids, direction * step));
        return true;
    }

    /// <summary>Makes a small move, as one step with the one before it when that moved the same things.</summary>
    private void Nudge(string what, Action move)
    {
        var previous = _nudged == what && _lastNudge is { } last && ReferenceEquals(last, Designer.LastStep) ? last : null;
        using (Designer.BeginUpdate())
        {
            if (!Designer.TryChange(move, Strings.ToolMoveBerths, out var refusal, _nudgeRefused))
            {
                // Said once, however long the key is held against what is in the way.
                _nudgeRefused = refusal;
                return;
            }

            _nudged = what;
            _nudgeRefused = null;
            if (previous is not null) Designer.JoinSteps(previous);
            _lastNudge = Designer.LastStep;
        }
    }

    public override void Reset()
    {
        base.Reset();
        _lastNudge = null;
        _nudged = null;
        _nudgeRefused = null;
    }

    public override void AppendOverlay(DesignOverlay overlay)
    {
        _pier.AppendOverlay(overlay);
        if (Offset() is not { } offset) return;
        var berths = Berths();
        var color = BerthMovePlanner.Problem(Marina, berths, offset, Free) is null ? OverlayColors.BerthPreview : OverlayColors.Invalid;
        foreach (var berth in berths)
        {
            var moved = berth with { Center = berth.Center + offset };
            var y = PadHeight(berth) + 0.04f;
            overlay.Pad(moved, y, color with { W = 0.45f });
            overlay.Outline(moved.Bounds.GetCorners(), y + 0.05f, color with { W = 0.95f });
        }

        if (Marina.GetBerth(_grabbed!) is not { } grabbed) return;
        var height = PadHeight(grabbed) + 0.12f;
        overlay.Line(grabbed.Center, grabbed.Center + offset, height, OverlayColors.Draft);
        overlay.Text(DesignOverlay.Meters(offset.Length()), grabbed.Center + offset, height, OverlayColors.Text);
    }

    private bool Free => (Designer.Modifiers & InputModifiers.Shift) != 0;

    private Berth? SelectedUnder(float x, float y) =>
        Marina.HitTest(x, y) is { } hit
            ? Marina.SelectedBerths.FirstOrDefault(berth => string.Equals(berth.Id, hit.BerthId, StringComparison.OrdinalIgnoreCase))
            : null;

    private Pier? PierOf(Berth berth) => berth.PierId is { } id ? Marina.GetPier(id) : null;

    /// <summary>The edge of its pier a berth moves along, or null for one ashore.</summary>
    private PierEdge? EdgeOf(Berth berth) => PierOf(berth) is { } pier ? PierEdge.Of(pier, berth) : null;

    private Berth[] Berths() => _ids.Select(Marina.GetBerth).OfType<Berth>().ToArray();

    /// <summary>How far the berths would move as the pointer stands; null without a drag.</summary>
    private Vector2? Offset()
    {
        if (_to is not { } to || _grabbed is null || Marina.GetBerth(_grabbed) is not { } grabbed) return null;
        var offset = to - _from;
        if (Free || PierOf(grabbed) is not { } pier) return offset;

        var edge = PierEdge.Of(pier, grabbed);
        var along = Vector2.Dot(offset, edge.Direction);
        if (Designer.SnapDistancePixels > 0f && (Designer.Modifiers & InputModifiers.Alt) == 0 &&
            BerthMovePlanner.NearestFit(Marina, pier, edge.Side, Berths(), along, Designer.BerthGap) is { } fit &&
            OnScreenDistance(grabbed, edge.Direction * along, edge.Direction * fit) <= Designer.SnapDistancePixels)
        {
            along = fit;
        }

        return edge.Direction * along;
    }

    /// <summary>How far apart two places for a berth are seen to be, in pixels.</summary>
    private float OnScreenDistance(Berth berth, Vector2 a, Vector2 b)
    {
        var height = PadHeight(berth);
        return Marina.TryProjectToScreen(MarinaMath.ToWorld(berth.Center + a, height), out var from) &&
            Marina.TryProjectToScreen(MarinaMath.ToWorld(berth.Center + b, height), out var to)
            ? Vector2.Distance(from, to)
            : float.MaxValue;
    }

    /// <summary>The plan direction an arrow key points in on screen.</summary>
    private Vector2 OnScreen(MarinaKey key)
    {
        var yaw = Marina.Camera.Pose.YawDegrees * MarinaMath.DegToRad;
        var up = new Vector2(-MathF.Sin(yaw), -MathF.Cos(yaw));
        var right = new Vector2(-up.Y, up.X);
        return key switch
        {
            MarinaKey.Up => up,
            MarinaKey.Down => -up,
            MarinaKey.Right => right,
            _ => -right,
        };
    }
}
