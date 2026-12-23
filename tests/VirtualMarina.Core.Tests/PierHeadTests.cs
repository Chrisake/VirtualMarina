using System.Numerics;
using VirtualMarina.Core.Api;
using VirtualMarina.Core.Camera;
using VirtualMarina.Core.Design;
using VirtualMarina.Core.Domain;
using VirtualMarina.Core.Input;
using VirtualMarina.Core.Mathematics;
using VirtualMarina.Core.Serialization;

namespace VirtualMarina.Core.Tests;

/// <summary>Berths across the head of a pier (<see cref="PierSide.Head"/>), beside the ones down its sides.</summary>
public class PierHeadTests
{
    /// <summary>
    /// Pier A runs south from z = -30 to z = 30 and is <paramref name="width"/> wide, so its head is at z = 30, its left corner to
    /// the east (+X). Berths are 5 by 12 m.
    /// </summary>
    private static MarinaVisualizer Marina(out MarinaDesigner designer, float width = 16f, PierSides sides = PierSides.All, float heading = 0f)
    {
        var marina = new MarinaVisualizer();
        marina.SetViewportSize(1000, 800);
        marina.Camera.SetPose(new CameraPose(Vector3.Zero, 0f, 89f, 120f), immediate: true);
        marina.AddPier(new Pier("A", "Pier A", MarinaMath.HeadingToDirection(heading) * -30f, heading, 60f, width) { BerthingSides = sides });
        designer = marina.Designer;
        designer.IsActive = true;
        designer.BerthWidth = 5f;
        designer.BerthLength = 12f;
        return marina;
    }

    private static void Near(Vector2 expected, Vector2 actual, float tolerance = 0.01f) =>
        Assert.True(Vector2.Distance(expected, actual) <= tolerance, $"expected {expected}, got {actual}");

    private static Vector2 Screen(MarinaVisualizer marina, Vector2 plan)
    {
        Assert.True(marina.TryProjectToScreen(MarinaMath.ToWorld(plan, 0f), out var screen));
        return screen;
    }

    private static void Click(MarinaVisualizer marina, Vector2 plan, InputModifiers modifiers = InputModifiers.None)
    {
        var at = Screen(marina, plan);
        marina.Input.PointerMove(at.X, at.Y, modifiers);
        marina.Input.PointerDown(at.X, at.Y, PointerButton.Left, modifiers);
        marina.Input.PointerUp(at.X, at.Y, PointerButton.Left, modifiers);
    }

    private static void Drag(MarinaVisualizer marina, Vector2 from, Vector2 by, InputModifiers modifiers)
    {
        var a = Screen(marina, from);
        var b = Screen(marina, from + by);
        marina.Input.PointerDown(a.X, a.Y, PointerButton.Left, modifiers);
        marina.Input.PointerMove(b.X, b.Y, modifiers);
        marina.Input.PointerUp(b.X, b.Y, PointerButton.Left, modifiers);
    }

    // ---- What Both means --------------------------------------------------------------------------------

    [Fact]
    public void Both_StillMeansLeftAndRight_AndIsTheDefault()
    {
        var pier = new Pier("A", "A", Vector2.Zero, 0f, 40f, 16f);
        Assert.Equal(PierSides.Both, pier.BerthingSides);
        Assert.Equal(3, (int)PierSides.Both);
        Assert.False(pier.HasBerthsOn(PierSide.Head));
        Assert.Throws<InvalidOperationException>(() => BerthGenerator.AtPier(pier, "X", PierSide.Head, 0f, 5f, 12f));

        Assert.True((pier with { BerthingSides = PierSides.All }).HasBerthsOn(PierSide.Head));
        Assert.False((pier with { BerthingSides = PierSides.Head }).HasBerthsOn(PierSide.Left));
        Assert.False((pier with { BerthingSides = PierSides.Head }).HasBerthsOn(PierSide.Right));
    }

    [Theory]
    [InlineData(PierSides.Left, "A-01", null, null)]
    [InlineData(PierSides.Both, "A-L01", "A-R01", null)]
    [InlineData(PierSides.All, "A-L01", "A-R01", "A-H01")]
    [InlineData(PierSides.LeftAndHead, "A-01", null, "A-H01")]
    [InlineData(PierSides.RightAndHead, null, "A-01", "A-H01")]
    [InlineData(PierSides.Head, null, null, "A-01")]
    public void AHead_LeavesTheNamesDownTheSidesAsTheyWere(PierSides sides, string? left, string? right, string? head)
    {
        Marina(out var designer, sides: sides);
        var pier = designer.Marina.GetPier("A")!;
        foreach (var (side, name) in new[] { (PierSide.Left, left), (PierSide.Right, right), (PierSide.Head, head) })
        {
            if (name is null) continue;
            Assert.Equal(name, BerthGenerator.AlongPier(pier, side, 1, 5f, 12f, 0f)[0].Id);
            Assert.Equal(name, Assert.Single(designer.CreateBerths("A", side, 1f, 1f)).Id);
        }
    }

    [Fact]
    public void AGuestBerthOffTheEnd_OfAPierWithoutAHead_KeepsTheNameItHad()
    {
        var marina = Marina(out var designer, sides: PierSides.Both);
        marina.AddBerth(new Berth("A-07", "A", new Vector2(-2f, 36f), 180f, 12f, 5f));
        Assert.Equal("A-R01", Assert.Single(designer.PlanBerthNames("A", "{pier}-{side}{number}").Renames).To);

        marina.UpdatePier(new PierUpdate("A") { BerthingSides = PierSides.All });
        Assert.Equal("A-H01", Assert.Single(designer.PlanBerthNames("A", "{pier}-{side}{number}").Renames).To);
    }

    // ---- Planning ---------------------------------------------------------------------------------------

    [Theory]
    [InlineData(0f)]
    [InlineData(37f)]
    [InlineData(180f)]
    public void ARowAcrossTheHead_FillsItsWidth_BowsToThePier(float heading)
    {
        var marina = Marina(out var designer, heading: heading);
        var pier = marina.GetPier("A")!;

        var berths = designer.CreateBerths("A", PierSide.Head, 0f, 16f);

        Assert.Equal(["A-H01", "A-H02", "A-H03"], berths.Select(berth => berth.Id));
        for (var i = 0; i < 3; i++)
        {
            // 16 m holds three of 5 m, with half a meter over at each end; from the left corner to the right.
            Near(pier.End + pier.Direction * 6f + pier.Right * (-5f + i * 5f), berths[i].Center);
            Near(-pier.Direction, berths[i].Forward);
        }

        Assert.True(marina.GetBerth("A-H02")!.ConnectedBerthIds.ToHashSet().SetEquals(["A-H01", "A-H03"]));
        Assert.True(designer.Undo());
        Assert.Empty(marina.GetBerths());
        Assert.True(designer.Redo());
        Assert.Equal(3, marina.GetBerths().Count);
    }

    [Fact]
    public void ARow_IsNumberedTheWayItIsDrawn_AndSkipsWhatIsTaken()
    {
        var marina = Marina(out var designer);
        designer.CreateBerths("A", PierSide.Head, 16f, 0f);
        Assert.True(marina.GetBerth("A-H01")!.Center.X < marina.GetBerth("A-H03")!.Center.X);

        Assert.Empty(designer.CreateBerths("A", PierSide.Head, 0f, 16f));
        marina.RemoveBerth("A-H02");
        Near(new Vector2(0f, 36f), Assert.Single(designer.CreateBerths("A", PierSide.Head, 0f, 16f)).Center);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void NoBerthHangsOverACorner_WhereverTheRowIsDrawn(bool align)
    {
        for (var width = 5f; width <= 17f; width += 0.7f)
        {
            for (var from = 0f; from <= 1f; from += 0.125f)
            {
                var marina = Marina(out var designer, width);
                designer.AlignBerthsToExisting = align;
                designer.BerthGap = 0.5f;
                var berths = designer.CreateBerths("A", PierSide.Head, from * width, width * 0.5f);
                Assert.NotEmpty(berths);
                Assert.All(berths, berth => Assert.True(MathF.Abs(berth.Center.X) + 2.5f <= width * 0.5f + 0.011f));
                Assert.Equal(berths.Count, marina.GetBerths().Count);
            }
        }
    }

    [Fact]
    public void APierTooNarrow_GetsNoBerthsAtItsHead()
    {
        var marina = Marina(out var designer, width: 4.9f);
        foreach (var align in new[] { true, false })
        {
            designer.AlignBerthsToExisting = align;
            Assert.Empty(designer.CreateBerths("A", PierSide.Head, 0f, 4.9f));
        }

        designer.Tool = DesignTool.AddBerths;
        Click(marina, new Vector2(0f, 36f));
        Click(marina, new Vector2(1f, 36f));
        Assert.Empty(marina.GetBerths());
        Assert.False(designer.CanUndo);
        Assert.NotEmpty(designer.CreateBerths("A", PierSide.Left, 0f, 10f));
    }

    [Fact]
    public void SideRowsAndHeadRows_KeepOutOfEachOther()
    {
        var marina = Marina(out var designer);
        designer.CreateBerths("A", PierSide.Left, 0f, 60f);
        designer.CreateBerths("A", PierSide.Right, 0f, 60f);
        designer.CreateBerths("A", PierSide.Head, 0f, 16f);
        var berths = marina.GetBerths();
        Assert.Equal(27, berths.Count);
        foreach (var a in berths)
        {
            foreach (var b in berths.Where(b => b.Id != a.Id))
            {
                var inner = a.Bounds with { Size = a.Bounds.Size - new Vector2(0.05f) };
                Assert.False(PolygonMath.ConvexOverlap(inner.GetCorners(), b.Bounds.GetCorners()), $"{a.Id} overlaps {b.Id}");
            }
        }
    }

    // ---- The tools --------------------------------------------------------------------------------------

    [Fact]
    public void TwoClicksOffTheHead_DrawARow_WithAPreview()
    {
        var marina = Marina(out var designer);
        designer.Tool = DesignTool.AddBerths;
        Click(marina, new Vector2(7f, 34f));
        Assert.True(designer.HasDraft);
        Click(marina, new Vector2(-7f, 34f));
        Assert.Equal(["A-H01", "A-H02", "A-H03"], marina.GetBerths().Select(berth => berth.Id).Order());
        Assert.True(marina.GetBerth("A-H01")!.Center.X > 0f);

        // Beside the pier it is still the side.
        Click(marina, new Vector2(12f, 0f));
        Click(marina, new Vector2(12f, 0f));
        Assert.Single(marina.GetBerths(), berth => berth.Id.StartsWith("A-L", StringComparison.Ordinal));
    }

    [Fact]
    public void ClickingOffAHeadThatTakesNoBoats_AddsNothing()
    {
        var marina = Marina(out var designer, sides: PierSides.Both);
        designer.Tool = DesignTool.AddBerths;
        Click(marina, new Vector2(0f, 34f));
        Assert.False(designer.HasDraft);
        var error = Assert.Throws<InvalidOperationException>(() => designer.CreateBerths("A", PierSide.Head, 0f, 16f));
        Assert.Contains("head", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AHeadThatTakesNoBoats_DoesNotGetInTheWayOfAnotherPier()
    {
        var marina = Marina(out var designer, sides: PierSides.Both);
        marina.AddPier(new Pier("B", "Pier B", new Vector2(-30f, 48f), 90f, 60f));
        designer.Tool = DesignTool.AddBerths;
        Click(marina, new Vector2(0f, 38f));
        Click(marina, new Vector2(0f, 38f));
        Assert.Equal("B", Assert.Single(marina.GetBerths()).PierId);
    }

    [Fact]
    public void Dividers_GoBetweenTheBerthsOfTheHead_AndComeOffAgain()
    {
        var marina = Marina(out var designer);
        designer.CreateBerths("A", PierSide.Head, 0f, 16f);
        designer.CreateBerths("A", PierSide.Left, 0f, 60f);
        designer.DividerInterval = 1;

        var added = designer.PlaceDividers("A", PierSide.Head, 0f, wholeRow: true);

        Assert.Equal(["A-H-D01", "A-H-D02", "A-H-D03", "A-H-D04"], added.Select(divider => divider.Id));
        Near(new Vector2(7.5f, 30f), added[0].Start);
        Assert.All(added, divider => Near(Vector2.UnitY, divider.Direction));
        Assert.Empty(marina.GetBerth("A-H02")!.ConnectedBerthIds);

        designer.Tool = DesignTool.PlaceDividers;
        Click(marina, new Vector2(2.5f, 36f));
        Assert.Equal(3, marina.GetDividers().Count);
        Assert.Equal(["A-H01"], marina.GetBerth("A-H02")!.ConnectedBerthIds);

        designer.Erase(marina.GetBerth("A-H03")!);
        Assert.DoesNotContain(marina.GetDividers(), divider => divider.Id == "A-H-D04");
        Assert.Equal(["A-H-D01", "A-H-D03"], designer.RemoveDividers("A", PierSide.Head, 0f, wholeRow: true).Select(divider => divider.Id).Order());
        Assert.Empty(marina.GetDividers());
    }

    [Fact]
    public void Pedestals_ChangeForTheWholeHead_AndNotTheSides()
    {
        var marina = Marina(out var designer);
        designer.CreateBerths("A", PierSide.Head, 0f, 16f);
        designer.CreateBerths("A", PierSide.Right, 0f, 60f);
        designer.BerthServices = PierServices.Power;
        Assert.Equal(["A-H01", "A-H02", "A-H03"], designer.SetBerthServices("A-H02", wholeSide: true).Select(berth => berth.Id).Order());
        Assert.Null(marina.GetBerth("A-R01")!.Services);
    }

    // ---- Moving -----------------------------------------------------------------------------------------

    [Fact]
    public void ABerthAtTheHead_MovesAcrossThePier_NotAlongIt()
    {
        var marina = Marina(out var designer);
        designer.CreateBerths("A", PierSide.Head, 8f, 8f);
        var before = marina.GetBerth("A-H01")!.Center;
        designer.Tool = DesignTool.MoveBerths;
        marina.SetSelection("A-H01");

        Drag(marina, before, new Vector2(3f, 6f), InputModifiers.Alt);

        Near(before + new Vector2(3f, 0f), marina.GetBerth("A-H01")!.Center, 0.1f);
        Assert.True(designer.Undo());
        Assert.Equal(before, marina.GetBerth("A-H01")!.Center);
    }

    [Fact]
    public void ABerthAtTheHead_CannotLeaveIt_OrPassItsCorner()
    {
        var marina = Marina(out var designer);
        designer.CreateBerths("A", PierSide.Head, 8f, 8f);
        Assert.Throws<InvalidOperationException>(() => designer.MoveBerths(["A-H01"], new Vector2(0f, 3f)));
        Assert.Throws<InvalidOperationException>(() => designer.MoveBerths(["A-H01"], new Vector2(6f, 0f)));
        Assert.Throws<InvalidOperationException>(() => designer.MoveBerths(["A-H01"], new Vector2(0f, -80f), leavePier: true));
        Assert.Single(designer.MoveBerths(["A-H01"], new Vector2(5.5f, 0f)));
        Assert.Single(designer.MoveBerths(["A-H01"], new Vector2(0f, 3f), leavePier: true));
        Assert.NotNull(marina.GetBerth("A-H01"));
    }

    [Fact]
    public void Dragging_SnapsToTheNextBerthOfTheHead()
    {
        var marina = Marina(out var designer);
        designer.CreateBerths("A", PierSide.Head, 0f, 16f);
        designer.CreateBerths("A", PierSide.Left, 0f, 60f);
        marina.RemoveBerth("A-H02");
        var before = marina.GetBerth("A-H03")!.Center;
        designer.Tool = DesignTool.MoveBerths;
        marina.SetSelection("A-H03");

        Drag(marina, before, new Vector2(4.7f, 0f), InputModifiers.None);

        Near(before + new Vector2(5f, 0f), marina.GetBerth("A-H03")!.Center);
    }

    [Fact]
    public void TheArrows_MoveABerthAcrossTheHead()
    {
        var marina = Marina(out var designer);
        designer.CreateBerths("A", PierSide.Head, 8f, 8f);
        var before = marina.GetBerth("A-H01")!.Center;
        designer.Tool = DesignTool.MoveBerths;
        marina.SetSelection("A-H01");
        marina.Input.KeyDown(MarinaKey.Up, InputModifiers.None);
        Assert.Equal(before, marina.GetBerth("A-H01")!.Center);
        marina.Input.KeyDown(MarinaKey.Right, InputModifiers.None);
        Near(before + new Vector2(0.1f, 0f), marina.GetBerth("A-H01")!.Center);
    }

    // ---- Naming -----------------------------------------------------------------------------------------

    [Fact]
    public void NamingFromScratch_CountsTheHeadOnItsOwn_UnlessThePatternDoesNotTellItApart()
    {
        Marina(out var designer);
        designer.CreateBerths("A", PierSide.Head, 16f, 0f);
        designer.CreateBerths("A", PierSide.Left, 0f, 10f);
        designer.CreateBerths("A", PierSide.Right, 0f, 10f);

        var apart = designer.PlanBerthNames("A", "{side}{number}");
        Assert.True(apart.IsClear);
        Assert.Equal(["L01", "L02", "R01", "R02", "H01", "H02", "H03"], apart.Renames.Select(rename => rename.To));
        Assert.Equal("A-H03", apart.Renames[4].From);

        var together = designer.PlanBerthNames("A", "{number}");
        Assert.Equal(["01", "02", "03", "04", "05", "06", "07"], together.Renames.Select(rename => rename.To));
    }

    [Fact]
    public void ThePatternOfAHeadBerth_IsReadBack()
    {
        var pier = new Pier("A", "Pier A", Vector2.Zero, 0f, 40f, 16f) { BerthingSides = PierSides.All };
        Assert.Equal(("{pier}-{side}{number}", 2), BerthNamingScheme.Default.Infer(pier, PierSide.Head, "A-H01"));
        Assert.Equal("A.head.3", new BerthNamingScheme { Pattern = "{pier}.{side}.{number}", HeadSide = "head", NumberDigits = 1 }.Format(pier, PierSide.Head, 3));
    }

    // ---- Which sides a pier takes boats on ---------------------------------------------------------------

    [Fact]
    public void AnExistingPier_CanBeGivenAHead_AndUndoTakesItBack()
    {
        var marina = Marina(out var designer, sides: PierSides.Left);
        designer.CreateBerths("A", PierSide.Left, 0f, 10f);

        Assert.Equal(PierSides.LeftAndHead, designer.SetPierBerthingSides("A", PierSides.LeftAndHead).BerthingSides);
        Assert.Equal(["A-01", "A-02"], marina.GetBerths().Select(berth => berth.Id));
        Assert.Equal("A-H01", designer.CreateBerths("A", PierSide.Head, 0f, 16f)[0].Id);

        var error = Assert.Throws<InvalidOperationException>(() => designer.SetPierBerthingSides("A", PierSides.Left));
        Assert.Contains("A-H01", error.Message, StringComparison.Ordinal);
        Assert.Throws<ArgumentOutOfRangeException>(() => designer.SetPierBerthingSides("A", 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => designer.SetPierBerthingSides("A", (PierSides)8));

        designer.Undo();
        designer.Undo();
        Assert.Equal(PierSides.Left, marina.GetPier("A")!.BerthingSides);
        designer.Redo();
        Assert.Equal(PierSides.LeftAndHead, marina.GetPier("A")!.BerthingSides);
    }

    [Theory]
    [InlineData(PierType.Concrete)]
    [InlineData(PierType.FloatingConcrete)]
    [InlineData(PierType.FloatingWooden)]
    public void ThePierIsDrawn_ReadyForBoatsAtItsHead(PierType type)
    {
        static int Objects(PierType type, PierSides sides)
        {
            var marina = new MarinaVisualizer();
            marina.AddPier(new Pier("A", "A", Vector2.Zero, 0f, 40f, 16f, type) { BerthingSides = sides });
            return marina.BuildRenderFrame().Objects.Count;
        }

        Assert.True(Objects(type, PierSides.All) > Objects(type, PierSides.Both));
    }

    // ---- The builder ------------------------------------------------------------------------------------

    [Fact]
    public void TheBuilder_GivesTheCornerADividerForEachSide()
    {
        var pier = new Pier("A", "Pier A", Vector2.Zero, 0f, 20f, 10f) { BerthingSides = PierSides.All };
        var layout = new MarinaLayoutBuilder("Head")
            .AddPier(pier, p => p
                .AddBerths(PierSide.Left, 4, 5f, 12f, startOffset: 0f, dividers: DividerType.Piles)
                .AddBerths(PierSide.Head, 1, 5f, 12f, startOffset: 0f, dividers: DividerType.Piles)
                .AddBerths(PierSide.Head, 1, 5f, 12f, dividers: DividerType.Piles))
            .Build();

        Assert.Empty(layout.Validate());
        Assert.Equal(["A-H01", "A-H02"], layout.Berths.Where(berth => berth.Id.Contains('H', StringComparison.Ordinal)).Select(berth => berth.Id));
        Assert.Equal(5, layout.Dividers.Count(divider => divider.Id.StartsWith("A-L-D", StringComparison.Ordinal)));
        Assert.Equal(3, layout.Dividers.Count(divider => divider.Id.StartsWith("A-H-D", StringComparison.Ordinal)));
    }

    // ---- The file ---------------------------------------------------------------------------------------

    [Fact]
    public void AMarinaWithBerthsAtAHead_ComesBackFromItsFile()
    {
        var marina = Marina(out var designer);
        designer.PierBerthingSides = PierSides.RightAndHead;
        designer.BerthNaming = new BerthNamingScheme { HeadSide = "T" };
        designer.CreateBerths("A", PierSide.Head, 0f, 16f);
        designer.PlaceDividers("A", PierSide.Head, 0f, wholeRow: true);

        var json = MarinaDocument.FromVisualizer(marina).ToJson();
        Assert.Contains("\"berthingSides\": \"All\"", json, StringComparison.Ordinal);
        var loaded = new MarinaVisualizer();
        MarinaDocument.Parse(json).ApplyTo(loaded);

        Assert.Equal(PierSides.All, loaded.GetPier("A")!.BerthingSides);
        Assert.Equal(3, loaded.GetBerths().Count);
        Assert.Equal(4, loaded.GetDividers().Count);
        Assert.All(marina.GetBerths(), berth =>
        {
            Near(berth.Center, loaded.GetBerth(berth.Id)!.Center);
            Near(berth.Forward, loaded.GetBerth(berth.Id)!.Forward);
        });
        Assert.All(marina.GetDividers(), divider => Near(divider.End, loaded.GetDivider(divider.Id)!.End));
        Assert.Equal(PierSides.RightAndHead, loaded.Designer.PierBerthingSides);
        Assert.Equal("T", loaded.Designer.BerthNaming.HeadSide);

        // The head is still known for one: what is taken there is not laid over.
        Assert.Empty(loaded.Designer.CreateBerths("A", PierSide.Head, 0f, 16f));
    }
}
