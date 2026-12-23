using System.Numerics;

namespace VirtualMarina.Core.Domain;

/// <summary>
/// One edge of a pier that boats berth along, as a line to measure along and a direction out over the water, so that rows
/// down the sides and across the head are laid out by the same code.
/// </summary>
/// <param name="Side">Which edge it is.</param>
/// <param name="Origin">Where distances along the edge are measured from, before stepping out by <paramref name="Depth"/>.</param>
/// <param name="Direction">Unit vector along the edge.</param>
/// <param name="Outward">Unit vector from the edge out over the water.</param>
/// <param name="Length">How long the edge is, in meters.</param>
/// <param name="Depth">How far out from <paramref name="Origin"/> the edge of the deck lies, in meters.</param>
/// <remarks>
/// A side is measured from the pier's start toward its end. The head is measured across the pier, from the corner it shares
/// with the left side to the one it shares with the right.
/// </remarks>
internal readonly record struct PierEdge(PierSide Side, Vector2 Origin, Vector2 Direction, Vector2 Outward, float Length, float Depth)
{
    /// <summary>How far past the end of its edge a berth may reach and still count as level with it, in meters.</summary>
    private const float Tolerance = 0.01f;

    public static PierEdge Of(Pier pier, PierSide side) => side == PierSide.Head
        ? new PierEdge(side, pier.End - pier.Right * (pier.Width * 0.5f), pier.Right, pier.Direction, pier.Width, 0f)
        : new PierEdge(side, pier.Start, pier.Direction, pier.SideNormal(side), pier.Length, pier.Width * 0.5f);

    /// <summary>The edge a berth of the pier lies along.</summary>
    public static PierEdge Of(Pier pier, Berth berth) => Of(pier, SideOf(pier, berth.Center));

    /// <summary>
    /// The side of the pier the middle of a berth lies on; the center line counts as the right. The head is only told apart on
    /// a pier that takes boats there: a guest berth placed by hand off the end of any other pier belongs to the side it is nearer.
    /// </summary>
    public static PierSide SideOf(Pier pier, Vector2 point)
    {
        var lateral = Vector2.Dot(point - pier.Center, pier.Right);
        if (pier.HasBerthsOn(PierSide.Head) && MathF.Abs(lateral) <= pier.Width * 0.5f + Tolerance &&
            Vector2.Dot(point - pier.End, pier.Direction) > 0f)
        {
            return PierSide.Head;
        }

        return lateral < 0f ? PierSide.Left : PierSide.Right;
    }

    /// <summary>The point <paramref name="along"/> meters along the edge and <paramref name="outward"/> meters out from the deck.</summary>
    public Vector2 At(float along, float outward = 0f) => Origin + Direction * along + Outward * (Depth + outward);

    /// <summary>How far along the edge a point lies; negative or past <see cref="Length"/> beyond its ends.</summary>
    public float Along(Vector2 point) => Vector2.Dot(point - Origin, Direction);

    /// <summary><see cref="Along"/>, kept within the edge.</summary>
    public float ClampedAlong(Vector2 point) => Math.Clamp(Along(point), 0f, Length);

    /// <summary>How far out from the deck a point lies; negative over it.</summary>
    public float Beyond(Vector2 point) => Vector2.Dot(point - Origin, Outward) - Depth;

    /// <summary>The stretch of the edge a berth takes up.</summary>
    public (float Min, float Max) Span(Berth berth)
    {
        var along = Along(berth.Center);
        var extent = MathF.Abs(Vector2.Dot(berth.Right, Direction)) * berth.Width * 0.5f +
            MathF.Abs(Vector2.Dot(berth.Forward, Direction)) * berth.Length * 0.5f;
        return (along - extent, along + extent);
    }

    /// <summary>
    /// True when a berth covering this stretch belongs on the edge. Down a side its middle has to be level with the pier. At the
    /// head all of it has to be: whatever hung over a corner would lie across the way into the berths down that side.
    /// </summary>
    public bool Holds(float min, float max)
    {
        if (Side == PierSide.Head) return min >= -Tolerance && max <= Length + Tolerance;
        var middle = (min + max) * 0.5f;
        return middle >= -Tolerance && middle <= Length + Tolerance;
    }
}
