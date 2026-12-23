using System.Numerics;
using VirtualMarina.Core.Api;
using VirtualMarina.Core.Domain;
using VirtualMarina.Core.Mathematics;
using VirtualMarina.Core.Resources;

namespace VirtualMarina.Core.Design;

/// <summary>Works out where berths can be moved to: what stands in the way, and the neighbours they line up with.</summary>
internal static class BerthMovePlanner
{
    /// <summary>How far berths may run into each other and still only touch, in meters.</summary>
    private const float TouchTolerance = 0.02f;

    /// <summary>How far off the line of its pier a berth may drift and still count as moving along it, in meters.</summary>
    private const float LineTolerance = 0.01f;

    /// <summary>
    /// Why the berths cannot all move by <paramref name="offset"/>, or null when they can. What was already so before the
    /// move — two berths drawn overlapping, one past the end of its pier — does not hold them back.
    /// </summary>
    /// <param name="marina">The marina.</param>
    /// <param name="moving">The berths to move, as they stand.</param>
    /// <param name="offset">How far, in plan coordinates.</param>
    /// <param name="leavePier">True to let a berth move away from the pier it lies along, not only along it.</param>
    public static string? Problem(MarinaVisualizer marina, IReadOnlyList<Berth> moving, Vector2 offset, bool leavePier)
    {
        var ids = new HashSet<string>(moving.Select(berth => berth.Id), StringComparer.OrdinalIgnoreCase);
        var others = marina.GetBerths().Where(berth => !ids.Contains(berth.Id)).ToArray();
        foreach (var berth in moving)
        {
            // One boat lies across all of them, so they move together or not at all.
            if (marina.GetMultiBerthFor(berth.Id) is { } group && group.BerthIds.Where(id => !ids.Contains(id)).ToArray() is { Length: > 0 } left)
            {
                return Strings.Format(Strings.ErrorMoveMultiBerth, berth.Id, string.Join(", ", left));
            }

            var moved = berth with { Center = berth.Center + offset };
            var problem = berth.IsOnLand ? ProblemAshore(marina, berth, moved) : ProblemAfloat(marina, berth, moved, leavePier);
            if (problem is not null) return problem;

            foreach (var other in others)
            {
                if (other.IsOnLand == berth.IsOnLand && Overlap(moved.Bounds, other.Bounds) && !Overlap(berth.Bounds, other.Bounds))
                {
                    return Strings.Format(Strings.ErrorMoveOverlaps, berth.Id, other.Id);
                }
            }
        }

        return null;
    }

    /// <summary>
    /// The distance along the pier nearest <paramref name="along"/> that brings the edge of a moving berth to the edge of one
    /// staying put on the same side, or <paramref name="gap"/> away from it; null when there is none.
    /// </summary>
    /// <param name="marina">The marina.</param>
    /// <param name="pier">The pier they move along.</param>
    /// <param name="moving">The berths being moved; those of other piers are passed over.</param>
    /// <param name="along">How far the pointer has taken them.</param>
    /// <param name="gap">The water left between the berths of a row.</param>
    public static float? NearestFit(MarinaVisualizer marina, Pier pier, IReadOnlyList<Berth> moving, float along, float gap)
    {
        var ids = new HashSet<string>(moving.Select(berth => berth.Id), StringComparer.OrdinalIgnoreCase);
        var row = marina.GetBerthsByPier(pier.Id)
            .Select(berth => (Moves: ids.Contains(berth.Id), Side: PierGeometry.SideOf(pier, berth.Center), Span: Span(pier, berth)))
            .ToArray();
        float? best = null;
        foreach (var mover in row.Where(entry => entry.Moves))
        {
            foreach (var other in row.Where(entry => !entry.Moves && entry.Side == mover.Side))
            {
                Consider(other.Span.Min - mover.Span.Max);
                Consider(other.Span.Max - mover.Span.Min);
                if (gap <= 0f) continue;
                Consider(other.Span.Min - gap - mover.Span.Max);
                Consider(other.Span.Max + gap - mover.Span.Min);
            }
        }

        return best;

        void Consider(float candidate)
        {
            if (best is not { } nearest || MathF.Abs(candidate - along) < MathF.Abs(nearest - along)) best = candidate;
        }
    }

    /// <summary>The dividers that stood along one of the berths before it moved and no longer do.</summary>
    public static Divider[] DividersLeft(MarinaVisualizer marina, IReadOnlyList<Berth> before, IReadOnlyList<Berth> after) =>
        marina.GetDividers()
            .Where(divider => before.Where((berth, i) => BerthPlanner.Separates(divider, berth) && !BerthPlanner.Separates(divider, after[i])).Any())
            .ToArray();

    private static string? ProblemAshore(MarinaVisualizer marina, Berth berth, Berth moved) =>
        marina.GetLandArea(berth.LandAreaId!) is { } land && land.Contains(berth.Center) && !land.Contains(moved.Center)
            ? Strings.Format(Strings.ErrorMoveOffLand, berth.Id)
            : null;

    private static string? ProblemAfloat(MarinaVisualizer marina, Berth berth, Berth moved, bool leavePier)
    {
        if (berth.PierId is { } pierId && marina.GetPier(pierId) is { } own)
        {
            var offset = moved.Center - berth.Center;
            var sideways = MathF.Abs(Vector2.Dot(offset, own.Right));
            if ((!leavePier && sideways > LineTolerance) || (IsBeside(own, berth) && !IsBeside(own, moved)))
            {
                return Strings.Format(Strings.ErrorMoveOffPier, berth.Id);
            }
        }

        foreach (var pier in marina.GetPiers())
        {
            var deck = new OrientedRect(pier.Center, new Vector2(pier.Width, pier.Length), pier.HeadingDegrees);
            if (Overlap(moved.Bounds, deck) && !Overlap(berth.Bounds, deck)) return Strings.Format(Strings.ErrorMoveOnto, berth.Id, pier.Name);
        }

        foreach (var land in marina.GetLandAreas())
        {
            if (land.Contains(moved.Center) && !land.Contains(berth.Center)) return Strings.Format(Strings.ErrorMoveOnto, berth.Id, land.DisplayName);
        }

        return null;
    }

    /// <summary>True when the middle of the berth is level with the pier, not past either end: the rule rows are drawn by.</summary>
    private static bool IsBeside(Pier pier, Berth berth)
    {
        var along = Vector2.Dot(berth.Center - pier.Start, pier.Direction);
        return along >= -LineTolerance && along <= pier.Length + LineTolerance;
    }

    /// <summary>The stretch of the pier a berth takes up, from the pier's start.</summary>
    private static (float Min, float Max) Span(Pier pier, Berth berth)
    {
        var along = Vector2.Dot(berth.Center - pier.Start, pier.Direction);
        var extent = MathF.Abs(Vector2.Dot(berth.Right, pier.Direction)) * berth.Width * 0.5f +
            MathF.Abs(Vector2.Dot(berth.Forward, pier.Direction)) * berth.Length * 0.5f;
        return (along - extent, along + extent);
    }

    /// <summary>True when the rectangles share more than an edge.</summary>
    private static bool Overlap(OrientedRect a, OrientedRect b)
    {
        // Most are nowhere near each other, which is cheaper to tell than whether they meet.
        if (Vector2.Distance(a.Center, b.Center) > (a.Size.Length() + b.Size.Length()) * 0.5f) return false;
        var inner = a with { Size = Vector2.Max(a.Size - new Vector2(TouchTolerance * 2f), new Vector2(0.001f)) };
        return PolygonMath.ConvexOverlap(inner.GetCorners(), b.GetCorners());
    }
}
