using System.Numerics;
using VirtualMarina.Core.Api;
using VirtualMarina.Core.Domain;
using VirtualMarina.Core.Geometry;
using VirtualMarina.Core.Mathematics;
using VirtualMarina.Core.Rendering;
using VirtualMarina.Core.Serialization;

namespace VirtualMarina.Core.Tests;

public class PierAndQuayLabelTests
{
    private const float QuayHeight = 1f;

    /// <summary>A pier named "Alpha" and a quay named "Main", with a lawn that is never labeled.</summary>
    private static MarinaVisualizer CreateMarina()
    {
        var marina = new MarinaVisualizer();
        marina.AddLandArea(new LandArea("Q", new OrientedRect(new Vector2(0, -20), new Vector2(100, 20), 0f), QuayHeight) { Name = "Main" });
        marina.AddLandArea(new LandArea("G", new OrientedRect(new Vector2(0, -60), new Vector2(100, 20), 0f), 1f, LandKind.Grass) { Name = "Lawn" });
        marina.AddPier(new Pier("A", "Alpha", new Vector2(0, -10), 0f, 40f, 3f));
        return marina;
    }

    private static List<RenderObject> Glyphs(MarinaVisualizer marina) =>
        marina.BuildRenderFrame().Objects.Where(o => o.MeshId >= MeshIds.GlyphBase && o.MeshId < MeshIds.Shoreline).ToList();

    private static Vector2 PlanOf(RenderObject glyph) => new(glyph.World.M41, glyph.World.M43);

    [Fact]
    public void Names_AreOffByDefault_AndEachModeShowsItsOwn()
    {
        var marina = CreateMarina();
        Assert.Equal(PierLabelMode.None, marina.PierLabelMode);
        Assert.Equal(QuayLabelMode.None, marina.QuayLabelMode);
        Assert.Empty(Glyphs(marina));

        marina.PierLabelMode = PierLabelMode.All;
        Assert.Equal("Alpha".Length, Glyphs(marina).Count);

        marina.QuayLabelMode = QuayLabelMode.All;
        Assert.Equal("Alpha".Length + "Main".Length, Glyphs(marina).Count);

        marina.PierLabelMode = PierLabelMode.None;
        Assert.Equal("Main".Length, Glyphs(marina).Count);
    }

    [Fact]
    public void UndefinedModes_AreRefused()
    {
        var marina = CreateMarina();
        Assert.Throws<ArgumentOutOfRangeException>(() => marina.PierLabelMode = (PierLabelMode)42);
        Assert.Throws<ArgumentOutOfRangeException>(() => marina.QuayLabelMode = (QuayLabelMode)42);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(90f)]
    [InlineData(180f)]
    [InlineData(215f)]
    public void PierName_LiesOnTheDeck_AndReadsUprightWithNorthUp(float heading)
    {
        var marina = new MarinaVisualizer();
        var pier = new Pier("A", "Alpha", Vector2.Zero, heading, 40f, 3f);
        marina.AddPier(pier);
        marina.PierLabelMode = PierLabelMode.All;

        var glyphs = Glyphs(marina);
        Assert.All(glyphs, glyph =>
        {
            Assert.True(pier.Bounds.Contains(PlanOf(glyph)));
            Assert.True(glyph.World.M42 > pier.DeckHeight);
            Assert.Equal(RenderAnimation.None, glyph.Animation);
        });

        // East is to the right; a name running due north and south reads northward.
        var reading = PlanOf(glyphs[^1]) - PlanOf(glyphs[0]);
        Assert.True(reading.X > 0.01f || (MathF.Abs(reading.X) <= 0.01f && reading.Y < 0f), $"reads along {reading}");
    }

    [Fact]
    public void QuayName_LiesInsideAnLShapedQuay()
    {
        var outline = new[]
        {
            new Vector2(0, 0), new Vector2(100, 0), new Vector2(100, 10), new Vector2(10, 10), new Vector2(10, 100), new Vector2(0, 100),
        };
        var marina = new MarinaVisualizer();
        marina.AddLandArea(new LandArea("Q", outline, QuayHeight) { Name = "Harbor front" });
        marina.QuayLabelMode = QuayLabelMode.All;

        var glyphs = Glyphs(marina);
        Assert.Equal("Harborfront".Length, glyphs.Count);
        Assert.All(glyphs, glyph =>
        {
            Assert.True(PolygonMath.Contains(outline, PlanOf(glyph)));
            Assert.True(glyph.World.M42 > QuayHeight);
        });
    }

    [Fact]
    public void QuayName_KeepsClearOfBerthsAshore_AndFollowsThem()
    {
        var marina = CreateMarina();
        marina.QuayLabelMode = QuayLabelMode.All;
        var before = Glyphs(marina).Select(PlanOf).ToList();

        var berth = Berth.OnLand("Y-01", "Q", new Vector2(0, -20), 0f, 14f, 30f);
        Assert.Contains(before, berth.Bounds.Contains);
        marina.AddBerth(berth);

        var after = Glyphs(marina);
        Assert.Equal("Main".Length, after.Count);
        Assert.DoesNotContain(after.Select(PlanOf), berth.Bounds.Contains);
    }

    [Fact]
    public void AQuayWithoutAName_ShowsItsId_AndRenamingAPierRedrawsIt()
    {
        var marina = new MarinaVisualizer();
        marina.AddLandArea(new LandArea("Q17", new OrientedRect(Vector2.Zero, new Vector2(40, 20), 0f), QuayHeight));
        marina.QuayLabelMode = QuayLabelMode.All;
        Assert.Equal(3, Glyphs(marina).Count);

        marina.QuayLabelMode = QuayLabelMode.None;
        marina.AddPier(new Pier("A", "Alpha", new Vector2(0, 10), 0f, 40f));
        marina.PierLabelMode = PierLabelMode.All;
        Assert.Equal(5, Glyphs(marina).Count);
        marina.Designer.RenamePier("A", "AB");
        Assert.Equal(2, Glyphs(marina).Count);
    }

    [Fact]
    public void ChangingTheLabelColor_RecolorsTheNames()
    {
        var marina = CreateMarina();
        marina.PierLabelMode = PierLabelMode.All;
        var before = Glyphs(marina)[0].Tint;

        marina.Style.Labels.AshoreColor = new ColorRgba(1f, 0f, 0f);

        Assert.NotEqual(before, Glyphs(marina)[0].Tint);
    }

    [Fact]
    public void Modes_AreSavedWithTheDesign_AndMissingOnesReadAsNone()
    {
        var marina = CreateMarina();
        marina.PierLabelMode = PierLabelMode.All;
        marina.QuayLabelMode = QuayLabelMode.All;

        var copy = new MarinaVisualizer();
        MarinaDocument.Parse(MarinaDocument.FromVisualizer(marina).ToJson()).ApplyTo(copy);
        Assert.Equal(PierLabelMode.All, copy.PierLabelMode);
        Assert.Equal(QuayLabelMode.All, copy.QuayLabelMode);

        var bare = MarinaDocument.Parse("""{ "format": "virtualmarina.marina", "formatVersion": "2.0", "presentation": { "berthLabels": "All" } }""");
        Assert.Equal(PierLabelMode.None, bare.PierLabels);
        Assert.Equal(QuayLabelMode.None, bare.QuayLabels);
    }
}
