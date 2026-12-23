using System.Numerics;
using VirtualMarina.Core.Domain;
using VirtualMarina.Core.Input;
using VirtualMarina.Core.Mathematics;
using VirtualMarina.Core.Resources;

namespace VirtualMarina.Core.Design;

/// <summary>
/// The corners of the selected land area, for <see cref="SelectAreaTool"/>: drag one to move it, drag an edge to put a new one
/// there, click one and press Delete (or right-click it) to take it out. The land itself changes when the button is let go.
/// </summary>
internal sealed class LandCornerEditor
{
    /// <summary>How near the pointer must be to a corner, and to an edge, in pixels.</summary>
    private const float CornerReach = 10f;
    private const float EdgeReach = 8f;

    /// <summary>A shorter drag than this is a hand that shook, in meters.</summary>
    private const float SmallestMove = 0.01f;

    private readonly MarinaDesigner _designer;
    private Spot? _hover;
    private Spot? _grabbed;
    private Vector2 _from;
    private Vector2? _screen;
    private (LandArea Land, int Index)? _picked;

    public LandCornerEditor(MarinaDesigner designer) => _designer = designer;

    public bool IsDragging => _grabbed is not null;

    /// <summary>True when Delete would take a corner out.</summary>
    public bool HasCorner => CornerToDelete is not null;

    /// <summary>The corner clicked, or failing that the one under the pointer.</summary>
    private int? CornerToDelete => Picked ?? (Hovered is { IsCorner: true } spot ? spot.Index : null);

    /// <summary>The corner clicked, as long as the land is still the one it was clicked on.</summary>
    private int? Picked => _picked is { } picked && ReferenceEquals(picked.Land, _designer.SelectedLandArea) ? picked.Index : null;

    private Spot? Hovered => _hover is { } spot && ReferenceEquals(spot.Land, _designer.SelectedLandArea) ? spot : null;

    public void Hover(float x, float y) => _hover = At(x, y);

    public void ClearHover() => _hover = null;

    /// <summary>Takes hold of the corner or edge at a pixel. Returns false when there is none.</summary>
    public bool Begin(float x, float y)
    {
        if (At(x, y) is not { } spot || _designer.Picker.PlanPointAt(x, y, spot.Land.Height) is not { } point) return false;
        _hover = _grabbed = spot;
        _from = point;
        _screen = null;
        return true;
    }

    public void Drag(float x, float y)
    {
        _screen = new Vector2(x, y);
        _designer.InvalidateOverlay();
    }

    public void End()
    {
        var (spot, target) = (_grabbed, Target(out _));
        Cancel();
        if (spot is not { } grabbed || target is not { } to || Vector2.Distance(to, grabbed.Point) < SmallestMove) return;

        var index = grabbed.IsCorner ? grabbed.Index : grabbed.Index + 1;
        var description = Strings.Format(grabbed.IsCorner ? Strings.UndoMoveCorner : Strings.UndoAddCorner, grabbed.Land.DisplayName);

        // The corner just placed is the one Delete takes out.
        if (Reshape(grabbed.Land, OutlineWith(grabbed, to), description) is { } land) _picked = (land, index);
    }

    public bool Cancel()
    {
        if (_grabbed is null) return false;
        _grabbed = null;
        _screen = null;
        _hover = null;
        _designer.InvalidateOverlay();
        return true;
    }

    public void Reset()
    {
        Cancel();
        _hover = null;
        _picked = null;
    }

    /// <summary>A click on a corner picks it. Returns false when the click was not on the outline, and is about something else.</summary>
    public bool Click()
    {
        _picked = Hovered is { IsCorner: true } corner ? (corner.Land, corner.Index) : null;
        _designer.InvalidateOverlay();
        return Hovered is not null;
    }

    /// <summary>A right-click on a corner takes it out. Returns false when it was not on one.</summary>
    public bool RightClick()
    {
        if (Hovered is not { IsCorner: true } corner) return false;
        Remove(corner.Land, corner.Index);
        return true;
    }

    public bool Delete() => _designer.SelectedLandArea is { } land && CornerToDelete is { } index && Remove(land, index);

    public void AppendOverlay(DesignOverlay overlay)
    {
        if (_designer.SelectedLandArea is not { } land) return;
        var y = land.Height + 0.14f;

        if (_grabbed is { } grabbed && Target(out var snapped) is { } to) AppendDrag(overlay, grabbed, to, snapped, y);
        else AppendCorners(overlay, land, y);
    }

    /// <summary>The outline as it would become, with how long the two edges that meet at the dragged corner are.</summary>
    private void AppendDrag(DesignOverlay overlay, Spot grabbed, Vector2 to, bool snapped, float y)
    {
        var outline = OutlineWith(grabbed, to);
        var moved = grabbed.IsCorner ? grabbed.Index : grabbed.Index + 1;
        var color = LandOutlinePlanner.Problem(_designer.Marina, grabbed.Land, outline) is null ? OverlayColors.Draft : OverlayColors.Invalid;
        overlay.Outline(outline, y, color);
        for (var i = 0; i < outline.Length; i++)
        {
            if (i != moved) overlay.Dot(outline[i], y, OverlayColors.Pointer, 1.3f);
        }

        overlay.Dot(to, y, snapped ? OverlayColors.Snap : color, 2f);
        foreach (var next in new[] { outline[(moved + outline.Length - 1) % outline.Length], outline[(moved + 1) % outline.Length] })
        {
            overlay.Text(DesignOverlay.Meters(Vector2.Distance(to, next)), (to + next) * 0.5f, y, OverlayColors.Text);
        }
    }

    /// <summary>The corners as they are, and the corner a drag of the edge under the pointer would add.</summary>
    private void AppendCorners(DesignOverlay overlay, LandArea land, float y)
    {
        // With Shift or Ctrl a drag selects berths, so nothing offers itself to be dragged.
        var hovered = Adding ? null : Hovered;
        for (var i = 0; i < land.Points.Count; i++)
        {
            var under = hovered is { IsCorner: true } corner && corner.Index == i;
            if (Picked == i) overlay.Dot(land.Points[i], y, OverlayColors.Draft, 2f);
            else if (under) overlay.Dot(land.Points[i], y, OverlayColors.Snap, 2f);
            else overlay.Dot(land.Points[i], y, OverlayColors.Pointer, 1.3f);
        }

        if (hovered is { IsCorner: false } ghost) overlay.Dot(ghost.Point, y, OverlayColors.Snap with { W = 0.55f }, 1.7f);
    }

    private bool Adding => (_designer.Modifiers & (InputModifiers.Shift | InputModifiers.Control)) != 0;

    private bool Remove(LandArea land, int index)
    {
        _hover = null;
        _picked = null;
        return Reshape(land, land.Points.Where((_, i) => i != index).ToArray(), Strings.Format(Strings.UndoRemoveCorner, land.DisplayName)) is not null;
    }

    private LandArea? Reshape(LandArea land, Vector2[] outline, string description)
    {
        LandArea? reshaped = null;
        _designer.TryChange(() => reshaped = _designer.ReshapeLandArea(land.Id, land with { Points = outline }, description), description, out _);
        return reshaped;
    }

    private static Vector2[] OutlineWith(Spot spot, Vector2 point)
    {
        var points = spot.Land.Points.ToList();
        if (spot.IsCorner) points[spot.Index] = point;
        else points.Insert(spot.Index + 1, point);
        return [.. points];
    }

    /// <summary>Where the corner in hand is dragged to: snapped to what is near, unless Alt is held. Null before it has been dragged.</summary>
    private Vector2? Target(out bool snapped)
    {
        snapped = false;
        if (_grabbed is not { } grabbed || _screen is not { } screen) return null;
        if (_designer.Picker.PlanPointAt(screen.X, screen.Y, grabbed.Land.Height) is not { } point) return null;
        var target = grabbed.Point + (point - _from);
        return _designer.SnapDistancePixels > 0f && (_designer.Modifiers & InputModifiers.Alt) == 0
            ? _designer.Picker.SnapPart(screen, target, _designer.SnapDistancePixels, grabbed.Land.Id, out snapped)
            : target;
    }

    /// <summary>The corner of the selected land area near a pixel, or else the nearest point of an edge near it; null when neither is.</summary>
    private Spot? At(float x, float y)
    {
        if (Adding || _designer.SelectedLandArea is not { } land || _designer.Picker.PlanPointAt(x, y, land.Height) is not { } pointer) return null;

        var screen = new Vector2(x, y);
        var points = land.Points;
        Spot? best = null;
        var nearest = CornerReach;
        for (var i = 0; i < points.Count; i++) Consider(i, points[i], isCorner: true);
        if (best is not null) return best;

        nearest = EdgeReach;
        for (var i = 0; i < points.Count; i++) Consider(i, PolygonMath.ClosestPointOnSegment(pointer, points[i], points[(i + 1) % points.Count]), isCorner: false);
        return best;

        void Consider(int index, Vector2 point, bool isCorner)
        {
            if (!_designer.Marina.TryProjectToScreen(MarinaMath.ToWorld(point, land.Height), out var projected)) return;
            var distance = Vector2.Distance(projected, screen);
            if (distance > nearest) return;
            nearest = distance;
            best = new Spot(land, index, isCorner, point);
        }
    }

    /// <summary>A corner of a land area, or a point on the edge that follows a corner.</summary>
    private readonly record struct Spot(LandArea Land, int Index, bool IsCorner, Vector2 Point);
}
