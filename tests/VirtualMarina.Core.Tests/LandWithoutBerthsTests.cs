using System.Numerics;
using VirtualMarina.Core.Api;
using VirtualMarina.Core.Design;
using VirtualMarina.Core.Domain;
using VirtualMarina.Core.Geometry;
using VirtualMarina.Core.Input;
using VirtualMarina.Core.Rendering;
using VirtualMarina.Core.Serialization;

namespace VirtualMarina.Core.Tests;

/// <summary>Plain areas and buildings: land no berth can be placed on, and what a building looks like.</summary>
public class LandWithoutBerthsTests
{
    private static readonly Vector2[] Field = { new(-10, -6), new(10, -6), new(10, 6), new(-10, 6) };

    private static readonly Vector2[] LShape = { new(0, 0), new(40, 0), new(40, 10), new(10, 10), new(10, 30), new(0, 30) };

    private static LandArea Area(LandKind kind) => new("area", Field, 1f, kind);

    [Theory]
    [InlineData(LandKind.Quay, true)]
    [InlineData(LandKind.Grass, true)]
    [InlineData(LandKind.Breakwater, true)]
    [InlineData(LandKind.PlainArea, false)]
    [InlineData(LandKind.Building, false)]
    public void Berths_AreRefusedOnPlainAreasAndBuildings(LandKind kind, bool allowed)
    {
        var land = Area(kind);
        var berth = Berth.OnLand("Y-1", "AREA", Vector2.Zero);
        Assert.Equal(allowed, land.AllowsBerths);
        Assert.Equal(allowed, new MarinaLayout { LandAreas = new[] { land }, Berths = new[] { berth } }.Validate().Count == 0);

        var marina = new MarinaVisualizer();
        marina.AddLandArea(land);
        if (allowed)
        {
            marina.AddBerth(berth);
            Assert.NotNull(marina.Designer.CreateLandBerth("area", new Vector2(5, 0)));
        }
        else
        {
            Assert.Throws<MarinaLayoutException>(() => marina.AddBerth(berth));
            Assert.Throws<InvalidOperationException>(() => marina.Designer.CreateLandBerth("area", Vector2.Zero));
            Assert.Empty(marina.GetBerths());
        }
    }

    [Fact]
    public void LandWithBerths_CannotBecomeABuilding()
    {
        var marina = new MarinaVisualizer();
        marina.AddLandArea(Area(LandKind.Quay));
        marina.AddBerth(Berth.OnLand("Y-1", "area", Vector2.Zero));

        Assert.Throws<MarinaLayoutException>(() => marina.Designer.EditLandArea("area", Area(LandKind.Building)));
        Assert.Equal(LandKind.Quay, marina.GetLandArea("area")!.Kind);

        marina.RemoveBerth("Y-1");
        marina.Designer.EditLandArea("area", Area(LandKind.Building));
        Assert.Equal(LandKind.Building, marina.GetLandArea("area")!.Kind);
    }

    [Fact]
    public void ABuildingOnAQuay_KeepsBerthsOfTheQuayOffIt()
    {
        var marina = new MarinaVisualizer();
        marina.AddLandArea(new LandArea("quay", new[] { new Vector2(-50, -50), new Vector2(50, -50), new Vector2(50, 50), new Vector2(-50, 50) }, 1f));
        marina.AddLandArea(Area(LandKind.Building));

        Assert.Throws<InvalidOperationException>(() => marina.Designer.CreateLandBerth("quay", Vector2.Zero));
        var berth = marina.Designer.CreateLandBerth("quay", new Vector2(30, 0))!;
        Assert.Throws<InvalidOperationException>(() => marina.Designer.MoveBerths(new[] { berth.Id }, new Vector2(-30, 0)));
        Assert.Equal(new Vector2(30, 0), marina.GetBerth(berth.Id)!.Center);
    }

    [Fact]
    public void TheBerthTool_SaysWhyAPlainAreaIsRefused()
    {
        var marina = new MarinaVisualizer();
        marina.SetViewportSize(800, 600);
        marina.AddLandArea(Area(LandKind.PlainArea));
        marina.Designer.IsActive = true;
        marina.Designer.Tool = DesignTool.AddLandBerths;
        var failures = new List<string>();
        marina.Designer.ActionFailed += (_, e) => failures.Add(e.Exception.Message);

        Assert.True(marina.TryProjectToScreen(new Vector3(0, 1, 0), out var at));
        marina.Input.PointerMove(at.X, at.Y);
        marina.Input.PointerDown(at.X, at.Y, PointerButton.Left, InputModifiers.None);
        marina.Input.PointerUp(at.X, at.Y, PointerButton.Left, InputModifiers.None);

        Assert.Contains("area", Assert.Single(failures));
        Assert.False(marina.Designer.HasDraft);
        Assert.Empty(marina.GetBerths());
    }

    [Theory]
    [InlineData(LandKind.PlainArea, "plain-1", "Plain area 1")]
    [InlineData(LandKind.Building, "building-1", "Building 1")]
    public void NewKinds_AreDrawnNamedAndSaved(LandKind kind, string id, string name)
    {
        var marina = new MarinaVisualizer();
        marina.Designer.LandKind = kind;
        var land = marina.Designer.CreateLandArea(Field)!;
        Assert.Equal((id, name, kind), (land.Id, land.Name, land.Kind));

        var json = MarinaDocument.FromVisualizer(marina).ToJson();
        Assert.Contains($"\"{kind}\"", json);
        Assert.Equal(kind, Assert.Single(MarinaDocument.Parse(json).Layout.LandAreas).Kind);
    }

    [Fact]
    public void ABuilding_RisesFromItsOutline_WhateverTheShape()
    {
        foreach (var outline in new[] { Field, Field.Reverse().ToArray(), LShape, LShape.Reverse().ToArray() })
        {
            var ground = LandMeshFactory.CreateGround(1, new LandArea("b", outline, 1f));
            var building = LandMeshFactory.CreateGround(1, new LandArea("b", outline, 1f, LandKind.Building));
            Assert.Equal(1f, Top(ground), 3);
            Assert.InRange(Top(building), 5f, 20f);
            Assert.All(building.Vertices, value => Assert.True(float.IsFinite(value)));

            // Nothing hangs further out than the eaves.
            var (min, max) = new LandArea("b", outline, 1f).GetAxisAlignedBounds();
            for (var i = 0; i < building.Vertices.Length; i += MeshData.VertexStride)
            {
                Assert.InRange(building.Vertices[i], min.X - 0.6f, max.X + 0.6f);
                Assert.InRange(building.Vertices[i + 2], min.Y - 0.6f, max.Y + 0.6f);
            }
        }
    }

    [Fact]
    public void ABuilding_HidesTheTreesItsLandHad()
    {
        var lawn = Area(LandKind.Grass) with { Trees = new[] { new LandTree(Vector2.Zero, 6f, 2f) } };
        Assert.NotEmpty(LandMeshFactory.CreateSceneryInstances(lawn, new LandStyle()));
        Assert.Empty(LandMeshFactory.CreateSceneryInstances(lawn with { Kind = LandKind.Building }, new LandStyle()));
    }

    private static float Top(MeshData mesh) => Enumerable.Range(0, mesh.Vertices.Length / MeshData.VertexStride).Max(i => mesh.Vertices[i * MeshData.VertexStride + 1]);
}
