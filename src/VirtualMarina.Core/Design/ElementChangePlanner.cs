using System.Numerics;
using VirtualMarina.Core.Api;
using VirtualMarina.Core.Domain;
using VirtualMarina.Core.Mathematics;
using VirtualMarina.Core.Resources;

namespace VirtualMarina.Core.Design;

/// <summary>A pier as it is and as it should be, with the berths and dividers that go along with it.</summary>
internal sealed record PierChange(
    Pier Before, Pier After, IReadOnlyList<(Berth Before, Berth After)> Berths, IReadOnlyList<(Divider Before, Divider After)> Dividers);

/// <summary>Works out what a change to a pier takes along, and what stands in its way.</summary>
internal static class PierChangePlanner
{
    /// <summary>
    /// The pier changed with everything that lies along it: berths and dividers down its sides keep their place along it from its
    /// start and their distance from the edge of the deck, and those at its head keep theirs from its end. What stays put is left out.
    /// </summary>
    /// <param name="marina">The marina.</param>
    /// <param name="before">The pier as it is.</param>
    /// <param name="after">The pier as it should be.</param>
    /// <param name="sidesStay">True when only an end moves: what is down the sides stays, wherever the start goes.</param>
    public static PierChange Carry(MarinaVisualizer marina, Pier before, Pier after, bool sidesStay = false)
    {
        var turn = after.HeadingDegrees - before.HeadingDegrees;

        // The start pulled along the pier leaves the end where it was, but for rounding.
        var endMoves = turn != 0f || Vector2.Distance(before.End, after.End) > 0.001f;
        var berths = marina.GetBerthsByPier(before.Id);

        // Dividers of no pier that separate its berths go along with them, as they do when the pier is erased.
        var strays = marina.GetDividers().Where(divider => divider.PierId is null && berths.Any(berth => BerthPlanner.Separates(divider, berth)));
        return new PierChange(
            before,
            after,
            berths.Select(berth => (Before: berth, After: berth with { Center = Follow(berth.Center, berth.Center), HeadingDegrees = Turn(berth.HeadingDegrees) }))
                .Where(entry => entry.Before.Center != entry.After.Center || turn != 0f)
                .ToArray(),
            marina.GetDividersByPier(before.Id).Concat(strays)
                .Select(divider => (Before: divider, After: divider with { Start = Follow(divider.Start, divider.Center), HeadingDegrees = Turn(divider.HeadingDegrees) }))
                .Where(entry => entry.Before.Start != entry.After.Start || turn != 0f)
                .ToArray());

        float Turn(float heading) => turn == 0f ? heading : MarinaMath.DeltaAngle(0f, heading + turn);

        Vector2 Follow(Vector2 point, Vector2 middle) =>
            PierEdge.SideOf(before, middle) != PierSide.Head ? (sidesStay ? point : FollowSide(before, after, point, middle))
            : endMoves ? Carried(before, after, point - before.End, after.End)
            : point;
    }

    /// <summary>
    /// Where a point of something beside the pier goes. Its middle says which side it is on; what lies across the pier is on
    /// neither, and does not step out when the pier is made wider.
    /// </summary>
    private static Vector2 FollowSide(Pier before, Pier after, Vector2 point, Vector2 middle)
    {
        // Left exactly where it is, not where rounding would put it.
        if (before.Start == after.Start && before.HeadingDegrees == after.HeadingDegrees && before.Width == after.Width) return point;

        var side = Vector2.Dot(middle - before.Start, before.LocalX);
        var outward = MathF.Abs(side) < before.Width * 0.5f ? 0f : MathF.Sign(side) * (after.Width - before.Width) * 0.5f;
        return Carried(before, after, point - before.Start + before.LocalX * outward, after.Start);
    }

    /// <summary>A distance from a point of the pier, measured from where that point is now and turned as the pier was.</summary>
    private static Vector2 Carried(Pier before, Pier after, Vector2 offset, Vector2 from) => before.HeadingDegrees == after.HeadingDegrees
        ? from + offset
        : from + after.Direction * Vector2.Dot(offset, before.Direction) + after.LocalX * Vector2.Dot(offset, before.LocalX);

    /// <summary>The pier with its far end (or its start) moved along it, so it becomes <paramref name="length"/> long.</summary>
    public static Pier Resized(Pier pier, float length, bool fromStart) =>
        fromStart ? pier with { Start = pier.End - pier.Direction * length, Length = length } : pier with { Length = length };

    /// <summary>
    /// Why the change cannot be made, or null when it can. What was already so before it — a berth past the end of the pier,
    /// two piers crossing — does not hold it back.
    /// </summary>
    public static string? Problem(MarinaVisualizer marina, PierChange change)
    {
        var (before, after) = (change.Before, change.After);
        var own = marina.GetBerthsByPier(before.Id);
        var moved = change.Berths.ToDictionary(entry => entry.Before.Id, entry => entry.After, StringComparer.OrdinalIgnoreCase);
        var others = marina.GetBerths().Where(berth => !berth.IsOnLand && !Same(berth.PierId, before.Id)).ToArray();
        var piers = marina.GetPiers().Where(pier => !Same(pier.Id, before.Id)).ToArray();

        foreach (var berth in own)
        {
            var now = moved.GetValueOrDefault(berth.Id, berth);
            var problem = ProblemBeside(before, after, berth, now) ?? (ReferenceEquals(now, berth) ? null : ProblemCarrying(marina, berth, now, others, piers));
            if (problem is not null) return problem;
        }

        foreach (var other in others)
        {
            if (Meets(after.Bounds, other.Bounds, before.Bounds, other.Bounds)) return Strings.Format(Strings.ErrorPierOnto, before.Id, Strings.Format(Strings.ElementBerth, other.Id));
        }

        foreach (var pier in piers)
        {
            if (Meets(after.Bounds, pier.Bounds, before.Bounds, pier.Bounds)) return Strings.Format(Strings.ErrorPierOnto, before.Id, Strings.Format(Strings.ElementPier, pier.Name));
        }

        return null;
    }

    /// <summary>What is wrong between the pier and one of its own berths.</summary>
    private static string? ProblemBeside(Pier before, Pier after, Berth berth, Berth now)
    {
        var side = PierEdge.SideOf(before, berth.Center);
        if (before.HasBerthsOn(side) && !after.HasBerthsOn(side)) return Strings.Format(Strings.ErrorPierSidesInUse, before.Id, berth.Id);
        if (BerthMovePlanner.IsBeside(PierEdge.Of(before, side), berth) && !BerthMovePlanner.IsBeside(PierEdge.Of(after, side), now))
        {
            return Strings.Format(side == PierSide.Head ? Strings.ErrorMoveOffPier : Strings.ErrorPierLeavesBerth, berth.Id);
        }

        return Meets(after.Bounds, now.Bounds, before.Bounds, berth.Bounds) ? Strings.Format(Strings.ErrorMoveOnto, berth.Id, before.Name) : null;
    }

    /// <summary>What is in the way of a berth that goes along with its pier.</summary>
    private static string? ProblemCarrying(MarinaVisualizer marina, Berth berth, Berth now, Berth[] others, Pier[] piers)
    {
        if (marina.GetMultiBerthFor(berth.Id) is { } group &&
            group.BerthIds.Where(id => !Same(marina.GetBerth(id)?.PierId, berth.PierId)).ToArray() is { Length: > 0 } elsewhere)
        {
            return Strings.Format(Strings.ErrorPierMultiBerth, berth.Id, string.Join(", ", elsewhere));
        }

        foreach (var other in others)
        {
            if (Meets(now.Bounds, other.Bounds, berth.Bounds, other.Bounds)) return Strings.Format(Strings.ErrorMoveOverlaps, berth.Id, other.Id);
        }

        foreach (var pier in piers)
        {
            if (Meets(now.Bounds, pier.Bounds, berth.Bounds, pier.Bounds)) return Strings.Format(Strings.ErrorMoveOnto, berth.Id, pier.Name);
        }

        foreach (var land in marina.GetLandAreas())
        {
            if (land.Contains(now.Center) && !land.Contains(berth.Center)) return Strings.Format(Strings.ErrorMoveOnto, berth.Id, land.DisplayName);
        }

        return null;
    }

    /// <summary>True when two rectangles overlap that did not before.</summary>
    private static bool Meets(OrientedRect a, OrientedRect b, OrientedRect aBefore, OrientedRect bBefore) =>
        BerthMovePlanner.Overlap(a, b) && !BerthMovePlanner.Overlap(aBefore, bBefore);

    private static bool Same(string? a, string? b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
}

/// <summary>Works out whether a land area can take another outline.</summary>
internal static class LandOutlinePlanner
{
    /// <summary>
    /// Why the land area cannot have this outline, or null when it can: too few corners, edges that cross, a berth ashore left
    /// outside it, or one afloat that would end up on it.
    /// </summary>
    public static string? Problem(MarinaVisualizer marina, LandArea land, IReadOnlyList<Vector2> outline)
    {
        if (outline.Count < 3) return Strings.Format(Strings.ErrorLandTooFewPoints, land.Id);
        if (!PolygonMath.IsSimple(outline)) return Strings.Format(Strings.ErrorLandCrossesItself, land.Id);

        foreach (var berth in marina.GetBerths())
        {
            var (was, now) = (land.Contains(berth.Center), PolygonMath.Contains(outline, berth.Center));
            if (was == now) continue;
            if (berth.IsOnLand)
            {
                if (was && string.Equals(berth.LandAreaId, land.Id, StringComparison.OrdinalIgnoreCase)) return Strings.Format(Strings.ErrorMoveOffLand, berth.Id);
            }
            else if (now)
            {
                return Strings.Format(Strings.ErrorMoveOnto, berth.Id, land.DisplayName);
            }
        }

        return null;
    }
}
