using System.Numerics;
using VirtualMarina.Core.Domain;
using VirtualMarina.Core.Geometry;
using VirtualMarina.Core.Input;
using VirtualMarina.Core.Mathematics;
using VirtualMarina.Core.Picking;
using VirtualMarina.Core.Resources;

namespace VirtualMarina.Core.Design;

/// <summary>
/// The selected pier, for <see cref="MoveBerthsTool"/>: drag its deck to move it with its berths, or either end to make it
/// longer or shorter. The pier itself changes when the button is let go.
/// </summary>
internal sealed class PierMover
{
    /// <summary>How near the pointer must be to an end of the pier, in pixels; less on a pier seen from far away, so its deck can still be held.</summary>
    private const float EndReach = 14f;

    /// <summary>A shorter drag than this is a hand that shook, in meters.</summary>
    private const float SmallestMove = 0.01f;

    private readonly MarinaDesigner _designer;
    private Part? _hover;
    private Part? _grabbed;
    private Vector2 _from;
    private Vector2? _screen;

    public PierMover(MarinaDesigner designer) => _designer = designer;

    private enum Part
    {
        Deck,
        Start,
        End,
    }

    public bool IsDragging => _grabbed is not null;

    private DesignPicker Picker => _designer.Picker;

    /// <summary>True when a drag from this pixel would move the pier or one of its ends.</summary>
    public bool IsOver(float x, float y) => PartAt(x, y) is not null;

    public void Hover(float x, float y) => _hover = PartAt(x, y);

    public void ClearHover() => _hover = null;

    public bool Begin(float x, float y)
    {
        if (_designer.SelectedPier is not { } pier || PartAt(x, y) is not { } part || Picker.PlanPointAt(x, y, pier.DeckHeight) is not { } point) return false;
        _grabbed = part;
        _from = point;
        _screen = null;
        return true;
    }

    public void Drag(float x, float y)
    {
        _screen = new Vector2(x, y);
        _designer.InvalidateOverlay();
    }

    /// <summary>Makes the change dragged out. Returns true when there was one and it was made.</summary>
    public bool End()
    {
        var part = _grabbed;
        var change = Planned(out _);
        Cancel();
        if (part is null || change is null) return false;

        var (before, after) = (change.Before, change.After);
        if (part == Part.Deck)
        {
            var offset = after.Start - before.Start;
            return offset.Length() >= SmallestMove && _designer.TryChange(() => _designer.MovePier(before.Id, offset), Strings.ToolMoveBerths, out _);
        }

        return MathF.Abs(after.Length - before.Length) >= SmallestMove &&
            _designer.TryChange(() => _designer.ResizePier(before.Id, after.Length, fromStart: part == Part.Start), Strings.ToolMoveBerths, out _);
    }

    public bool Cancel()
    {
        if (_grabbed is null) return false;
        _grabbed = null;
        _screen = null;
        _designer.InvalidateOverlay();
        return true;
    }

    public void AppendOverlay(DesignOverlay overlay)
    {
        if (_designer.SelectedPier is not { } pier) return;
        var change = Planned(out var snapped);
        var shown = change?.After ?? pier;
        var y = shown.DeckHeight + 0.2f;

        if (change is not null) AppendChange(overlay, change, y);
        AppendEnd(overlay, shown.Start, Part.Start, y, snapped && _grabbed != Part.End);
        AppendEnd(overlay, shown.End, Part.End, y, snapped && _grabbed == Part.End);
    }

    /// <summary>The pier and its berths where they would go, and how far or how long that is.</summary>
    private void AppendChange(DesignOverlay overlay, PierChange change, float y)
    {
        var (pier, shown) = (change.Before, change.After);
        var color = PierChangePlanner.Problem(_designer.Marina, change) is null ? OverlayColors.BerthPreview : OverlayColors.Invalid;
        overlay.Box(shown.Center, shown.HeadingDegrees, new Vector3(shown.Width, 0.3f, shown.Length), shown.DeckHeight, color with { W = 0.55f });
        overlay.Outline(shown.Bounds.GetCorners(), y, color with { W = 0.95f });
        foreach (var (_, berth) in change.Berths) overlay.Pad(berth, BerthPlacement.PadHeight + 0.04f, color with { W = 0.45f });

        if (_grabbed == Part.Deck)
        {
            overlay.Line(pier.Center, shown.Center, y, OverlayColors.Draft);
            overlay.Text(DesignOverlay.Meters(Vector2.Distance(pier.Center, shown.Center)), shown.Center, y, OverlayColors.Text);
        }
        else
        {
            overlay.Text(DesignOverlay.Meters(shown.Length), _grabbed == Part.Start ? shown.Start : shown.End, y, OverlayColors.Text);
        }
    }

    private void AppendEnd(DesignOverlay overlay, Vector2 point, Part part, float y, bool onSnap)
    {
        if (onSnap) overlay.Dot(point, y, OverlayColors.Snap, 2.2f);
        else if ((_grabbed ?? _hover) == part) overlay.Dot(point, y, OverlayColors.Draft, 2.2f);
        else overlay.Dot(point, y, OverlayColors.Pointer, 1.6f);
    }

    /// <summary>The change as the pointer stands; null without a drag.</summary>
    private PierChange? Planned(out bool snapped)
    {
        snapped = false;
        if (_grabbed is not { } part || _screen is not { } screen || _designer.SelectedPier is not { } pier) return null;
        if (Picker.PlanPointAt(screen.X, screen.Y, pier.DeckHeight) is not { } point) return null;

        var offset = point - _from;
        if (part == Part.Deck)
        {
            var straight = (_designer.Modifiers & InputModifiers.Shift) != 0;
            var start = pier.Start + (straight ? Straight(pier, offset) : offset);
            if (!straight) start = Snapped(pier, start, out snapped);
            return PierChangePlanner.Carry(_designer.Marina, pier, pier with { Start = start });
        }

        var fromStart = part == Part.Start;
        var along = Vector2.Dot((fromStart ? pier.Start : pier.End) + offset - pier.Start, pier.Direction);
        along = SnappedAlong(pier, along, out snapped);
        var length = MathF.Max(fromStart ? pier.Length - along : along, MarinaDesigner.MinimumPierLength);
        return PierChangePlanner.Carry(_designer.Marina, pier, PierChangePlanner.Resized(pier, length, fromStart), sidesStay: true);
    }

    /// <summary>The offset kept to the line of the pier, or square to it, whichever it is nearer.</summary>
    private static Vector2 Straight(Pier pier, Vector2 offset)
    {
        var along = Vector2.Dot(offset, pier.Direction);
        var across = Vector2.Dot(offset, pier.LocalX);
        return MathF.Abs(along) >= MathF.Abs(across) ? pier.Direction * along : pier.LocalX * across;
    }

    /// <summary>A point of the pier snapped to the corners and edges near it, its own and its berths' aside.</summary>
    private Vector2 Snapped(Pier pier, Vector2 point, out bool snapped)
    {
        snapped = false;
        return Snapping && _designer.Marina.TryProjectToScreen(MarinaMath.ToWorld(point, pier.DeckHeight), out var screen)
            ? Picker.SnapPart(screen, point, _designer.SnapDistancePixels, pier.Id, out snapped)
            : point;
    }

    /// <summary>Where an end of the pier comes to rest: level with the edge of one of its berths, or with what else is near it.</summary>
    private float SnappedAlong(Pier pier, float along, out bool snapped)
    {
        snapped = false;
        if (!Snapping) return along;

        float? best = null;
        foreach (var berth in _designer.Marina.GetBerthsByPier(pier.Id))
        {
            // Those at the head go along with the end, so they are nothing to line it up with.
            var side = PierEdge.SideOf(pier, berth.Center);
            if (side == PierSide.Head) continue;
            var (min, max) = PierEdge.Of(pier, side).Span(berth);
            if (best is null || MathF.Abs(min - along) < MathF.Abs(best.Value - along)) best = min;
            if (MathF.Abs(max - along) < MathF.Abs(best.Value - along)) best = max;
        }

        if (best is { } edge && OnScreen(pier, along) is { } from && OnScreen(pier, edge) is { } to && Vector2.Distance(from, to) <= _designer.SnapDistancePixels)
        {
            snapped = true;
            return edge;
        }

        return Vector2.Dot(Snapped(pier, pier.Start + pier.Direction * along, out snapped) - pier.Start, pier.Direction);
    }

    private bool Snapping => _designer.SnapDistancePixels > 0f && (_designer.Modifiers & InputModifiers.Alt) == 0;

    private Vector2? OnScreen(Pier pier, float along) =>
        _designer.Marina.TryProjectToScreen(MarinaMath.ToWorld(pier.Start + pier.Direction * along, pier.DeckHeight), out var screen) ? screen : null;

    private Part? PartAt(float x, float y)
    {
        if (_designer.SelectedPier is not { } pier) return null;
        var pointer = new Vector2(x, y);
        if (OnScreen(pier, 0f) is { } start && OnScreen(pier, pier.Length) is { } end)
        {
            var reach = MathF.Min(EndReach, Vector2.Distance(start, end) * 0.25f);
            var (toStart, toEnd) = (Vector2.Distance(pointer, start), Vector2.Distance(pointer, end));
            if (MathF.Min(toStart, toEnd) <= reach) return toStart < toEnd ? Part.Start : Part.End;
        }

        return Picker.ElementUnder(x, y) is Pier under && string.Equals(under.Id, pier.Id, StringComparison.OrdinalIgnoreCase) ? Part.Deck : null;
    }
}
