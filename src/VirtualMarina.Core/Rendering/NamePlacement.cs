using System.Numerics;
using VirtualMarina.Core.Domain;
using VirtualMarina.Core.Mathematics;
using VirtualMarina.Core.Picking;

namespace VirtualMarina.Core.Rendering;

/// <summary>Where a line of text lies in plan.</summary>
/// <param name="Center">Center of the text.</param>
/// <param name="Height">Height of a capital, in meters.</param>
/// <param name="UpHeadingDegrees">Heading the top of the text points to.</param>
/// <param name="ReadingDirection">Unit vector the text reads along.</param>
internal readonly record struct TextPlacement(Vector2 Center, float Height, float UpHeadingDegrees, Vector2 ReadingDirection)
{
    public TextPlacement((Vector2 Center, float Height, float UpHeadingDegrees, Vector2 ReadingDirection) placement)
        : this(placement.Center, placement.Height, placement.UpHeadingDegrees, placement.ReadingDirection)
    {
    }
}

/// <summary>Finds the place and size of the names of piers and quays.</summary>
internal static class NamePlacement
{
    /// <summary>Tallest name written on a pier, in meters.</summary>
    public const float MaxPierNameHeight = 2.5f;

    /// <summary>Tallest name written on a quay, in meters.</summary>
    public const float MaxQuayNameHeight = 4f;

    /// <summary>How much of a pier's width the letters may take, clear of its kerbs, bollards and pedestals.</summary>
    public const float PierWidthFraction = 0.55f;

    /// <summary>How much of a pier's length a name may take.</summary>
    public const float PierLengthFraction = 0.8f;

    /// <summary>A quay name that would come out smaller than this between the berths ashore is written across them instead.</summary>
    private const float ReadableQuayNameHeight = 0.8f;

    /// <summary>Room a name needs on a quay, as a multiple of its own size along and across the line.</summary>
    private static readonly Vector2 QuayMargin = new(1.1f, 1.6f);

    /// <summary>Places tried along and across a quay; odd, so that the middle is one of them.</summary>
    private const int Samples = 21;

    /// <summary>Along the middle of the deck.</summary>
    /// <param name="pier">The pier.</param>
    /// <param name="textWidth">How wide the text runs, in multiples of its height.</param>
    public static TextPlacement? OnPier(Pier pier, float textWidth)
    {
        var fits = MathF.Min(pier.Width * PierWidthFraction, pier.Length * PierLengthFraction / MathF.Max(textWidth, 0.01f));
        return Along(pier.Center, pier.Direction, Math.Clamp(fits, BerthPlacement.MinLabelHeight, MaxPierNameHeight));
    }

    /// <summary>
    /// Inside the outline, along its longest edge or across it, where the name comes out largest; of several such places, the
    /// one nearest the middle. Null when the outline has no inside to write on.
    /// </summary>
    /// <param name="quay">The quay.</param>
    /// <param name="textWidth">How wide the text runs, in multiples of its height.</param>
    /// <param name="obstacles">Outlines to keep clear of, from <see cref="ObstaclesOn"/>.</param>
    public static TextPlacement? OnQuay(LandArea quay, float textWidth, IReadOnlyList<IReadOnlyList<Vector2>> obstacles)
    {
        if (quay.Points.Count < 3) return null;

        var best = LargestIn(quay.Points, textWidth, obstacles);
        if (best.Height < ReadableQuayNameHeight && obstacles.Count > 0) best = LargestIn(quay.Points, textWidth, []);
        return best.Height <= 0f ? null : Along(best.Center, best.Axis, MathF.Max(best.Height, BerthPlacement.MinLabelHeight));
    }

    /// <summary>What would cover a name on a quay: the berths on it, and buildings and higher ground standing over it.</summary>
    /// <param name="quay">The quay.</param>
    /// <param name="berths">Every berth.</param>
    /// <param name="land">Every land area.</param>
    public static IReadOnlyList<IReadOnlyList<Vector2>> ObstaclesOn(LandArea quay, IEnumerable<Berth> berths, IEnumerable<LandArea> land)
    {
        var obstacles = new List<IReadOnlyList<Vector2>>();
        obstacles.AddRange(berths
            .Where(berth => berth.IsVisible && string.Equals(berth.LandAreaId, quay.Id, StringComparison.OrdinalIgnoreCase))
            .Select(berth => berth.Bounds.GetCorners()));
        obstacles.AddRange(land
            .Where(other => other.Points.Count >= 3 && !string.Equals(other.Id, quay.Id, StringComparison.OrdinalIgnoreCase))
            .Where(other => other.Kind == LandKind.Building || other.Height > quay.Height)
            .Select(other => other.Points));
        return obstacles;
    }

    /// <summary>
    /// Text along <paramref name="axis"/>, read whichever way is upright on a map, as the top view shows the marina:
    /// left to right with north at the top, and bottom to top along a line running north and south.
    /// </summary>
    private static TextPlacement Along(Vector2 center, Vector2 axis, float height)
    {
        var heading = MarinaMath.DirectionToHeading(axis);
        var up = MarinaMath.HeadingToDirection(heading + 90f);
        var upHeading = up.X + (1.5f * up.Y) <= 0f ? heading + 90f : heading - 90f;

        // Glyph meshes read along their local -X.
        return new TextPlacement(center, height, upHeading, -MarinaMath.HeadingToRight(upHeading));
    }

    private static (Vector2 Center, Vector2 Axis, float Height) LargestIn(
        IReadOnlyList<Vector2> outline, float textWidth, IReadOnlyList<IReadOnlyList<Vector2>> obstacles)
    {
        var along = LongestEdge(outline);
        var best = (Center: Vector2.Zero, Axis: along, Height: 0f);
        var bestDistance = float.MaxValue;

        foreach (var axis in new[] { along, new Vector2(-along.Y, along.X) })
        {
            var across = new Vector2(-axis.Y, axis.X);
            var (min, max) = PolygonMath.GetBounds(outline.Select(point => new Vector2(Vector2.Dot(point, axis), Vector2.Dot(point, across))).ToArray());
            var middle = (min + max) * 0.5f;

            // Half the room a name one meter tall needs.
            var room = new Vector2(MathF.Max(textWidth, 0.01f), 1f) * QuayMargin * 0.5f;

            for (var i = 0; i < Samples * Samples; i++)
            {
                var step = new Vector2((i % Samples) + 0.5f, (i / Samples) + 0.5f) / Samples;
                var at = min + ((max - min) * step);
                var center = (axis * at.X) + (across * at.Y);
                var distance = Vector2.Distance(at, middle);

                // Clearly larger, or as good as the same and nearer the middle.
                var height = HeightAt(center, axis, room, outline, obstacles, best.Height * 0.99f);
                if (height <= best.Height * 1.01f && (height < best.Height * 0.99f || distance >= bestDistance)) continue;
                if (height <= 0f) continue;

                best = (center, axis, height);
                bestDistance = distance;
            }
        }

        return best;
    }

    /// <summary>How tall a name centered here can be, or 0 when that is less than <paramref name="atLeast"/>.</summary>
    private static float HeightAt(
        Vector2 center, Vector2 axis, Vector2 room, IReadOnlyList<Vector2> outline, IReadOnlyList<IReadOnlyList<Vector2>> obstacles, float atLeast)
    {
        if (!PolygonMath.Contains(outline, center)) return 0f;

        var height = MathF.Min(MaxQuayNameHeight, Clearance(center, axis, room, outline));
        foreach (var obstacle in obstacles)
        {
            if (height < atLeast) return 0f;
            if (PolygonMath.Contains(obstacle, center)) return 0f;
            height = MathF.Min(height, Clearance(center, axis, room, obstacle));
        }

        return height < atLeast ? 0f : height;
    }

    /// <summary>How far a box of half-size <paramref name="room"/> can be scaled about its center before it meets the outline.</summary>
    private static float Clearance(Vector2 center, Vector2 axis, Vector2 room, IReadOnlyList<Vector2> outline)
    {
        var across = new Vector2(-axis.Y, axis.X);
        var least = float.MaxValue;
        var previous = ToBox(outline[^1]);
        foreach (var point in outline)
        {
            var next = ToBox(point);
            least = MathF.Min(least, LeastExtent(previous, next));
            previous = next;
        }

        return least;

        // In units of the box, so the box itself is the square from -1 to 1.
        Vector2 ToBox(Vector2 point) => new Vector2(Vector2.Dot(point - center, axis), Vector2.Dot(point - center, across)) / room;
    }

    /// <summary>
    /// The smallest max(|x|, |y|) along a segment: the size of the square about the origin that first touches it. It lies at an
    /// end, or where the segment crosses an axis or a diagonal.
    /// </summary>
    private static float LeastExtent(Vector2 a, Vector2 b)
    {
        var least = MathF.Min(Extent(a), Extent(b));
        var d = b - a;
        Try(a.X, d.X);
        Try(a.Y, d.Y);
        Try(a.X - a.Y, d.X - d.Y);
        Try(a.X + a.Y, d.X + d.Y);
        return least;

        // Where start + t * change is zero.
        void Try(float start, float change)
        {
            if (MathF.Abs(change) < 1e-9f) return;
            var t = -start / change;
            if (t > 0f && t < 1f) least = MathF.Min(least, Extent(a + (d * t)));
        }

        static float Extent(Vector2 p) => MathF.Max(MathF.Abs(p.X), MathF.Abs(p.Y));
    }

    private static Vector2 LongestEdge(IReadOnlyList<Vector2> outline)
    {
        var longest = Vector2.Zero;
        for (var i = 0; i < outline.Count; i++)
        {
            var edge = outline[(i + 1) % outline.Count] - outline[i];

            // Only when clearly longer, so that rounding does not pick between the two long sides of a rectangle.
            if (edge.LengthSquared() > longest.LengthSquared() * 1.001f) longest = edge;
        }

        return longest.LengthSquared() > 0f ? Vector2.Normalize(longest) : Vector2.UnitX;
    }
}
