using System.Numerics;
using VirtualMarina.Core.Domain;
using VirtualMarina.Core.Mathematics;
using VirtualMarina.Core.Picking;
using VirtualMarina.Core.Rendering;

namespace VirtualMarina.Core.Geometry;

/// <summary>The building on a <see cref="LandKind.Building"/> land area: walls along the outline, windows, a door and a roof.</summary>
internal static class BuildingMesh
{
    private const float StoreyHeight = 3.2f;
    private const float EavesThickness = 0.3f;

    /// <summary>How far windows and doors stand out of the wall, so they never fight it for the same pixels.</summary>
    private const float Relief = 0.08f;

    /// <summary>Most windows along one wall of one storey; a longer wall spaces them out.</summary>
    private const int MaxBays = 40;

    private static readonly Vector3 Glass = new(0.22f, 0.31f, 0.38f);

    /// <summary>World Y of the top of the walls: one storey for a hut, up to three for a large building.</summary>
    public static float WallTop(LandArea area) => area.Height + Storeys(area) * StoreyHeight;

    /// <summary>Adds the building to a mesh, standing on the land height.</summary>
    public static void Add(MeshBuilder b, LandArea area, LandStyle style)
    {
        var walls = style.BuildingColor.ToVector3();
        var roof = style.RoofColor.ToVector3();
        var top = WallTop(area);
        LandMeshFactory.AddPrism(b, area.Points, area.Height, top, walls, walls);
        AddOpenings(b, area, roof * 0.6f);

        var pitched = IsConvexQuad(area.Points);
        var eaves = Widened(area.Points, pitched ? 0.5f : 0.25f);
        LandMeshFactory.AddPrism(b, eaves, top, top + EavesThickness, roof, roof * 0.85f);
        if (pitched) AddHippedRoof(b, eaves, top + EavesThickness, roof);
    }

    /// <summary>Where a ray first meets the walls or the top of the building.</summary>
    public static bool Hit(Ray ray, LandArea area, out float distance)
    {
        var top = WallTop(area);
        distance = float.MaxValue;
        if (ray.IntersectHorizontalPlane(top, out var down) && area.Contains(MarinaMath.ToPlan(ray.GetPoint(down)))) distance = down;

        var origin = MarinaMath.ToPlan(ray.Origin);
        var direction = MarinaMath.ToPlan(ray.Direction);
        for (var i = 0; i < area.Points.Count; i++)
        {
            var from = area.Points[i];
            var edge = area.Points[(i + 1) % area.Points.Count] - from;
            var cross = Cross(direction, edge);
            if (MathF.Abs(cross) < 1e-9f) continue;
            var t = Cross(from - origin, edge) / cross;
            var along = Cross(from - origin, direction) / cross;
            if (t < 0f || t >= distance || along is < 0f or > 1f) continue;
            var y = ray.GetPoint(t).Y;
            if (y >= area.Height && y <= top) distance = t;
        }

        return distance < float.MaxValue;
    }

    private static int Storeys(LandArea area) => area.Area switch
    {
        < 80f => 1,
        < 600f => 2,
        _ => 3,
    };

    /// <summary>A row of windows per storey on every wall, and a door in the middle of the longest one.</summary>
    private static void AddOpenings(MeshBuilder b, LandArea area, Vector3 doorColor)
    {
        var points = area.Points;
        var sign = PolygonMath.SignedArea(points) >= 0f ? 1f : -1f;
        var longest = Enumerable.Range(0, points.Count).MaxBy(i => Vector2.DistanceSquared(points[i], points[(i + 1) % points.Count]));
        for (var i = 0; i < points.Count; i++)
        {
            var edge = points[(i + 1) % points.Count] - points[i];
            var length = edge.Length();
            if (length < 2.4f) continue;
            var along = edge / length;
            var wall = new Wall(points[i], along, new Vector2(along.Y, -along.X) * sign);

            // The wall with the door has an odd number of bays, so one of them is in the middle.
            var bays = Math.Clamp((int)(length / 3.4f), 1, MaxBays);
            var door = i == longest;
            if (door && bays % 2 == 0) bays--;
            for (var opening = 0; opening < bays * Storeys(area); opening++)
            {
                var (storey, bay) = (opening / bays, opening % bays);
                var floor = area.Height + storey * StoreyHeight;
                var center = length * (bay + 0.5f) / bays;
                if (door && opening == bays / 2) AddPanel(b, wall, center, new Vector2(1.6f, 2.3f), floor, doorColor);
                else AddPanel(b, wall, center, new Vector2(1.4f, 1.4f), floor + 1f, Glass);
            }
        }
    }

    /// <summary>One wall in plan: where it starts, which way it runs and which way it faces.</summary>
    private readonly record struct Wall(Vector2 Start, Vector2 Along, Vector2 Facing);

    /// <summary>An upright rectangle just outside a wall, facing away from it, centered this far along it.</summary>
    private static void AddPanel(MeshBuilder b, Wall wall, float center, Vector2 size, float bottom, Vector3 color)
    {
        var middle = wall.Start + wall.Along * center + wall.Facing * Relief;
        var half = wall.Along * (size.X * 0.5f);
        var top = bottom + size.Y;
        b.AddFace(
            new[] { MarinaMath.ToWorld(middle - half, bottom), MarinaMath.ToWorld(middle + half, bottom), MarinaMath.ToWorld(middle + half, top), MarinaMath.ToWorld(middle - half, top) },
            color,
            MarinaMath.ToWorld(middle - wall.Facing, (bottom + top) * 0.5f));
    }

    /// <summary>Four slopes meeting in a ridge along the longer way of a four-cornered building.</summary>
    private static void AddHippedRoof(MeshBuilder b, IReadOnlyList<Vector2> eaves, float bottom, Vector3 color)
    {
        var turn = Vector2.Distance(eaves[0], eaves[1]) + Vector2.Distance(eaves[2], eaves[3]) <=
                   Vector2.Distance(eaves[1], eaves[2]) + Vector2.Distance(eaves[3], eaves[0]) ? 0 : 1;
        var (p0, p1, p2, p3) = (eaves[turn], eaves[turn + 1], eaves[turn + 2], eaves[(turn + 3) % 4]);
        var (start, end) = ((p0 + p1) * 0.5f, (p2 + p3) * 0.5f);
        var width = (Vector2.Distance(p0, p1) + Vector2.Distance(p2, p3)) * 0.5f;
        var inset = MathF.Min(0.5f, width * 0.5f / MathF.Max(Vector2.Distance(start, end), 0.01f));
        var rise = Math.Clamp(width * 0.22f, 0.6f, 5f);

        var interior = MarinaMath.ToWorld((start + end) * 0.5f, bottom - 1f);
        var (ridgeStart, ridgeEnd) = (MarinaMath.ToWorld(Vector2.Lerp(start, end, inset), bottom + rise), MarinaMath.ToWorld(Vector2.Lerp(end, start, inset), bottom + rise));
        var (c0, c1, c2, c3) = (MarinaMath.ToWorld(p0, bottom), MarinaMath.ToWorld(p1, bottom), MarinaMath.ToWorld(p2, bottom), MarinaMath.ToWorld(p3, bottom));
        b.AddFace(new[] { c0, c1, ridgeStart }, color, interior);
        b.AddFace(new[] { c1, c2, ridgeEnd, ridgeStart }, color, interior);
        b.AddFace(new[] { c2, c3, ridgeEnd }, color, interior);
        b.AddFace(new[] { c3, c0, ridgeStart, ridgeEnd }, color, interior);
    }

    /// <summary>The outline moved outward all round, or as it is when that would make it cross itself.</summary>
    private static IReadOnlyList<Vector2> Widened(IReadOnlyList<Vector2> points, float by)
    {
        var sign = PolygonMath.SignedArea(points) >= 0f ? 1f : -1f;
        var widened = new Vector2[points.Count];
        for (var i = 0; i < points.Count; i++)
        {
            var before = Outward(points[(i + points.Count - 1) % points.Count], points[i]) * sign;
            var after = Outward(points[i], points[(i + 1) % points.Count]) * sign;

            // The corner of the two moved edges; held back at sharp corners, where it would run far out.
            widened[i] = points[i] + (before + after) * (by / MathF.Max(1f + Vector2.Dot(before, after), 0.4f));
        }

        return PolygonMath.IsSimple(widened) ? widened : points;
    }

    private static Vector2 Outward(Vector2 from, Vector2 to)
    {
        var edge = to - from;
        return edge.LengthSquared() < 1e-8f ? Vector2.Zero : Vector2.Normalize(new Vector2(edge.Y, -edge.X));
    }

    private static bool IsConvexQuad(IReadOnlyList<Vector2> points)
    {
        if (points.Count != 4) return false;
        var sign = MathF.Sign(PolygonMath.SignedArea(points));
        return Enumerable.Range(0, 4).All(i => Cross(points[(i + 1) % 4] - points[i], points[(i + 2) % 4] - points[(i + 1) % 4]) * sign > 1e-3f);
    }

    private static float Cross(Vector2 a, Vector2 b) => a.X * b.Y - a.Y * b.X;
}
