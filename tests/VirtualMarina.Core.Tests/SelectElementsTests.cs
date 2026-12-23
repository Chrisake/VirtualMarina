using System.Numerics;
using VirtualMarina.Core.Api;
using VirtualMarina.Core.Camera;
using VirtualMarina.Core.Design;
using VirtualMarina.Core.Domain;
using VirtualMarina.Core.Input;
using VirtualMarina.Core.Mathematics;

namespace VirtualMarina.Core.Tests;

/// <summary>Selecting piers and land areas in the designer, and changing them: corners, place, length and properties.</summary>
public class SelectElementsTests
{
    private const string Quay = "quay";

    /// <summary>
    /// Pier A, 40 m long from (0,-20) running south, with berths 5 m wide on its left at 5-15 m; and a quay 20 m square from
    /// (20,-10) to (40,10).
    /// </summary>
    private static MarinaVisualizer Marina(out MarinaDesigner designer, DesignTool tool = DesignTool.SelectArea)
    {
        var marina = new MarinaVisualizer();
        marina.SetViewportSize(1000, 800);
        marina.Camera.SetPose(new CameraPose(Vector3.Zero, 0f, 89f, 120f), immediate: true);
        marina.AddPier(new Pier("A", "Pier A", new Vector2(0, -20), 0f, 40f));
        marina.AddLandArea(new LandArea(Quay, [new Vector2(20, -10), new Vector2(40, -10), new Vector2(40, 10), new Vector2(20, 10)], 1f));
        designer = marina.Designer;
        designer.IsActive = true;
        designer.CreateBerths("A", PierSide.Left, 5f, 15f);
        designer.Tool = tool;
        return marina;
    }

    private static Vector2 Screen(MarinaVisualizer marina, Vector2 plan)
    {
        var height = marina.GetLandArea(Quay) is { } land && plan.X > 15f ? land.Height : marina.GetPier("A")!.DeckHeight;
        Assert.True(marina.TryProjectToScreen(MarinaMath.ToWorld(plan, height), out var screen));
        return screen;
    }

    private static void Click(MarinaVisualizer marina, Vector2 plan, PointerButton button = PointerButton.Left)
    {
        var at = Screen(marina, plan);
        marina.Input.PointerMove(at.X, at.Y);
        marina.Input.PointerDown(at.X, at.Y, button);
        marina.Input.PointerUp(at.X, at.Y, button);
    }

    private static void Drag(MarinaVisualizer marina, Vector2 from, Vector2 to, InputModifiers modifiers = InputModifiers.Alt)
    {
        var (a, b) = (Screen(marina, from), Screen(marina, to));
        marina.Input.PointerMove(a.X, a.Y);
        marina.Input.PointerDown(a.X, a.Y, PointerButton.Left, modifiers);
        marina.Input.PointerMove(b.X, b.Y, modifiers);
        marina.Input.PointerUp(b.X, b.Y, PointerButton.Left, modifiers);
    }

    private static IReadOnlyList<Vector2> Outline(MarinaVisualizer marina) => marina.GetLandArea(Quay)!.Points;

    private static void Near(Vector2 expected, Vector2 actual, float tolerance = 0.15f) =>
        Assert.True(Vector2.Distance(expected, actual) <= tolerance, $"expected {expected}, got {actual}");

    [Fact]
    public void AClick_SelectsThePierOrLandAreaUnderIt_InPlaceOfWhateverWas()
    {
        var marina = Marina(out var designer);
        var berth = marina.GetBerths()[0];
        var changes = 0;
        designer.StateChanged += (_, _) => changes++;

        marina.SetSelection(berth.Id);
        Click(marina, new Vector2(0, 10));
        Assert.Equal("A", designer.SelectedPier?.Id);
        Assert.Empty(marina.SelectedBerths);
        Assert.True(changes > 0);

        Click(marina, new Vector2(30, 0));
        Assert.Null(designer.SelectedPier);
        Assert.Equal(Quay, designer.SelectedLandArea?.Id);

        Click(marina, berth.Center);
        Assert.Null(designer.SelectedLandArea);
        Assert.Equal(berth.Id, Assert.Single(marina.SelectedBerths).Id);

        designer.SelectPier("A");
        Click(marina, new Vector2(0, 30)); // open water
        Assert.Null(designer.SelectedPier);
    }

    [Fact]
    public void TheSelection_EndsWithTheElement_TheDesigner_AndEscape_AndFollowsANewId()
    {
        var marina = Marina(out var designer);

        designer.SelectLandArea(Quay);
        marina.RemoveLandArea(Quay);
        Assert.Null(designer.SelectedLandArea);
        Assert.False(designer.ClearElementSelection());

        designer.SelectPier("A");
        designer.ChangePierId("A", "B");
        Assert.Equal("B", designer.SelectedPier?.Id);
        designer.Undo();
        Assert.Equal("A", designer.SelectedPier?.Id);

        marina.Input.KeyDown(MarinaKey.Escape); // puts the tool down
        Assert.NotNull(designer.SelectedPier);
        marina.Input.KeyDown(MarinaKey.Escape);
        Assert.Null(designer.SelectedPier);

        designer.SelectPier("A");
        designer.IsActive = false;
        Assert.Null(designer.SelectedPier);
        Assert.False(designer.SelectPier("nowhere"));
    }

    [Fact]
    public void DraggingACorner_MovesIt_AsOneStep()
    {
        var marina = Marina(out var designer);
        var before = Outline(marina);
        designer.SelectLandArea(Quay);
        var steps = designer.UndoCount;

        Drag(marina, new Vector2(40, 10), new Vector2(45, 14));

        Assert.Equal(4, Outline(marina).Count);
        Near(new Vector2(45, 14), Outline(marina)[2]);
        Assert.Equal(steps + 1, designer.UndoCount);
        Assert.Equal(Quay, designer.SelectedLandArea?.Id);
        designer.Undo();
        Assert.Equal(before, Outline(marina));
        designer.Redo();
        Near(new Vector2(45, 14), Outline(marina)[2]);
    }

    [Fact]
    public void DraggingAnEdge_AddsACorner_WhichDeleteTakesOut()
    {
        var marina = Marina(out var designer);
        designer.SelectLandArea(Quay);

        Drag(marina, new Vector2(40, 2), new Vector2(46, 2));
        Assert.Equal(5, Outline(marina).Count);
        Near(new Vector2(46, 2), Outline(marina)[2]);

        Assert.True(marina.Input.KeyDown(MarinaKey.Delete));
        Assert.Equal(4, Outline(marina).Count);
        Assert.NotNull(marina.GetLandArea(Quay));
    }

    [Fact]
    public void TheLastEdge_TakesACornerToo()
    {
        var marina = Marina(out var designer);
        designer.SelectLandArea(Quay);

        Drag(marina, new Vector2(20, 0), new Vector2(17, 0));

        Assert.Equal(5, Outline(marina).Count);
        Near(new Vector2(17, 0), Outline(marina)[4]);
    }

    [Fact]
    public void ACorner_IsTakenOut_ByARightClick_OrAClickAndDelete_DownToThree()
    {
        var marina = Marina(out var designer);
        designer.SelectLandArea(Quay);
        var failures = 0;
        designer.ActionFailed += (_, _) => failures++;

        Click(marina, new Vector2(40, 10), PointerButton.Right);
        Assert.Equal(3, Outline(marina).Count);
        Click(marina, new Vector2(40, -10));
        marina.Input.KeyDown(MarinaKey.Delete);
        Assert.Equal(3, Outline(marina).Count);
        Assert.Equal(1, failures);

        designer.Undo();
        Click(marina, new Vector2(20, 10));
        marina.Input.KeyDown(MarinaKey.Delete);
        Assert.Equal(3, Outline(marina).Count);
    }

    [Fact]
    public void Delete_WithNoCornerPicked_NeverErasesTheLandAreaOrPier()
    {
        var marina = Marina(out var designer);
        Click(marina, new Vector2(30, 0));
        marina.Input.KeyDown(MarinaKey.Delete);
        Assert.NotNull(marina.GetLandArea(Quay));

        Click(marina, new Vector2(0, 10));
        marina.Input.KeyDown(MarinaKey.Delete);
        Assert.NotNull(marina.GetPier("A"));
        Assert.NotNull(designer.SelectedPier);
    }

    [Fact]
    public void TheCorners_AreForTheSelectedLandAreaOnly()
    {
        var marina = Marina(out _);
        var before = Outline(marina);

        Drag(marina, new Vector2(40, 10), new Vector2(45, 14));

        Assert.Equal(before, Outline(marina));
    }

    [Fact]
    public void ACornerThatWouldCrossTheOutline_StaysWhereItWas()
    {
        var marina = Marina(out var designer);
        var before = Outline(marina);
        designer.SelectLandArea(Quay);
        var failures = 0;
        designer.ActionFailed += (_, _) => failures++;

        Drag(marina, new Vector2(40, 10), new Vector2(30, -20));

        Assert.Equal(before, Outline(marina));
        Assert.Equal(1, failures);
    }

    [Fact]
    public void Escape_AbandonsTheDrag()
    {
        var marina = Marina(out var designer);
        var before = Outline(marina);
        designer.SelectLandArea(Quay);
        var (a, b) = (Screen(marina, new Vector2(40, 10)), Screen(marina, new Vector2(45, 14)));

        marina.Input.PointerDown(a.X, a.Y, PointerButton.Left);
        marina.Input.PointerMove(b.X, b.Y);
        marina.Input.KeyDown(MarinaKey.Escape);
        marina.Input.PointerUp(b.X, b.Y, PointerButton.Left);

        Assert.Equal(before, Outline(marina));
        Assert.NotNull(designer.SelectedLandArea);
    }

    [Fact]
    public void AnOutline_CannotLeaveABerthAshoreBehind_AndDropsTheTreesOutsideIt()
    {
        var marina = Marina(out var designer);
        var land = marina.GetLandArea(Quay)! with { Trees = [new LandTree(new Vector2(22, 8), 4f, 1f), new LandTree(new Vector2(38, -8), 4f, 1f)] };
        marina.UpdateLandArea(land);
        Vector2[] triangle = [new(20, -10), new(40, -10), new(40, 10)];

        var edited = designer.EditLandArea(Quay, land with { Points = triangle });
        Assert.Equal(new Vector2(38, -8), Assert.Single(edited.Trees).Position);
        designer.Undo();
        Assert.Equal(2, marina.GetLandArea(Quay)!.Trees.Count);

        marina.AddBerth(Berth.OnLand("D1", Quay, new Vector2(23, 7), 0f, 4f, 2f));
        var error = Assert.Throws<InvalidOperationException>(() => designer.EditLandArea(Quay, land with { Points = triangle }));
        Assert.Contains("D1", error.Message, StringComparison.Ordinal);
        Assert.Equal(4, Outline(marina).Count);
    }

    [Fact]
    public void EditLandArea_ChangesTheProperties_AsOneStep()
    {
        var marina = Marina(out var designer);
        var before = marina.GetLandArea(Quay)!;
        DesignElementEditedEventArgs? told = null;
        designer.ElementEdited += (_, e) => told = e;

        var edited = designer.EditLandArea(Quay, before with { Name = "North", Height = 2f, Kind = LandKind.Grass });
        Assert.Equal(("North", 2f, LandKind.Grass), (edited.Name, edited.Height, edited.Kind));
        Assert.Same(edited, told?.Element);

        designer.Undo();
        var back = marina.GetLandArea(Quay)!;
        Assert.Equal((before.Name, before.Height, before.Kind), (back.Name, back.Height, back.Kind));

        told = null;
        designer.EditLandArea(Quay, back with { Points = back.Points.ToArray() });
        Assert.Null(told);
    }

    [Fact]
    public void DraggingTheSelectedPier_TakesItsBerthsAlong_AndPutsTheToolDown()
    {
        var marina = Marina(out var designer, DesignTool.MoveBerths);
        var berths = marina.GetBerths().Select(berth => berth.Center).ToArray();
        Click(marina, new Vector2(0, 5));
        Assert.Equal("A", designer.SelectedPier?.Id);
        var steps = designer.UndoCount;

        Drag(marina, new Vector2(0, 5), new Vector2(-6, 9));

        var by = marina.GetPier("A")!.Start - new Vector2(0, -20);
        Near(new Vector2(-6, 4), by);
        Assert.All(marina.GetBerths().Zip(berths), pair => Near(pair.Second + by, pair.First.Center, 0.001f));
        Assert.Equal(DesignTool.SelectArea, designer.Tool);
        Assert.Equal("A", designer.SelectedPier?.Id);
        Assert.Equal(steps + 1, designer.UndoCount);

        designer.Undo();
        Assert.Equal(new Vector2(0, -20), marina.GetPier("A")!.Start);
        Assert.Equal(berths, marina.GetBerths().Select(berth => berth.Center));
    }

    [Fact]
    public void DraggingAnEnd_ChangesTheLength_AndLeavesTheBerths()
    {
        var marina = Marina(out var designer, DesignTool.MoveBerths);
        var berths = marina.GetBerths().Select(berth => berth.Center).ToArray();
        designer.SelectPier("A");

        Drag(marina, new Vector2(0, 20), new Vector2(3, 28));
        var longer = marina.GetPier("A")!;
        Assert.Equal(48f, longer.Length, 0.15f);
        Assert.Equal(new Vector2(0, -20), longer.Start);

        designer.Tool = DesignTool.MoveBerths;
        Drag(marina, new Vector2(0, -20), new Vector2(0, -17));
        var shorter = marina.GetPier("A")!;
        Near(new Vector2(0, -17), shorter.Start);
        Near(longer.End, shorter.End, 0.01f);
        Assert.Equal(berths, marina.GetBerths().Select(berth => berth.Center));
    }

    [Fact]
    public void AnEnd_SnapsLevelWithABerth_AndCannotLeaveOneBehind()
    {
        var marina = Marina(out var designer, DesignTool.MoveBerths);
        designer.SelectPier("A");

        Drag(marina, new Vector2(0, 20), new Vector2(0, -4.6f), InputModifiers.None);
        Assert.Equal(15f, marina.GetPier("A")!.Length, 0.01f);
        designer.Undo();

        designer.Tool = DesignTool.MoveBerths;
        var failures = new List<string>();
        designer.ActionFailed += (_, e) => failures.Add(e.Exception.Message);
        Drag(marina, new Vector2(0, 20), new Vector2(0, -12));
        Assert.Equal(40f, marina.GetPier("A")!.Length);
        Assert.Single(failures);
        Assert.Equal(DesignTool.MoveBerths, designer.Tool);
    }

    [Fact]
    public void APier_CannotBeMovedOntoAnother()
    {
        var marina = Marina(out var designer);
        marina.AddPier(new Pier("B", "Pier B", new Vector2(-25, -20), 0f, 40f));

        Assert.Throws<InvalidOperationException>(() => designer.MovePier("A", new Vector2(-25, 0)));
        Assert.Equal(new Vector2(0, -20), marina.GetPier("A")!.Start);
        Assert.Throws<ArgumentException>(() => designer.ResizePier("A", 0f));
        Assert.Throws<KeyNotFoundException>(() => designer.MovePier("C", Vector2.One));
    }

    [Fact]
    public void TheArrows_NudgeTheSelectedPier_AsOneStep()
    {
        var marina = Marina(out var designer, DesignTool.MoveBerths);
        designer.SelectPier("A");
        var steps = designer.UndoCount;

        marina.Input.KeyDown(MarinaKey.Left);
        marina.Input.KeyDown(MarinaKey.Left);
        marina.Input.KeyDown(MarinaKey.Left, InputModifiers.Shift);

        Assert.Equal(1.2f, Vector2.Distance(new Vector2(0, -20), marina.GetPier("A")!.Start), 0.001f);
        Assert.Equal(steps + 1, designer.UndoCount);
        designer.Undo();
        Assert.Equal(new Vector2(0, -20), marina.GetPier("A")!.Start);
    }

    [Fact]
    public void EditPier_TurnsAndWidensItWithItsBerths_RenamesIt_AndUndoesAsOneStep()
    {
        var marina = Marina(out var designer);
        var pier = marina.GetPier("A")!;
        var berths = marina.GetBerths().ToArray();
        var gap = Gap(pier, berths[0]);
        var steps = designer.UndoCount;

        var edited = designer.EditPier("A", pier with { Id = "B", HeadingDegrees = 90f, Width = pier.Width + 2f, Type = PierType.Concrete });

        Assert.Equal(("B", 90f, PierType.Concrete), (edited.Id, edited.HeadingDegrees, edited.Type));
        var moved = marina.GetBerthsByPier("B");
        Assert.Equal(berths.Length, moved.Count);
        Assert.Equal(gap, Gap(edited, moved[0]), 0.001f);
        Assert.Equal(steps + 1, designer.UndoCount);

        designer.Undo();
        Assert.Equal(pier, marina.GetPier("A"));
        Assert.Equal(berths.Select(berth => (berth.Id, berth.Center, berth.HeadingDegrees)), marina.GetBerths().Select(berth => (berth.Id, berth.Center, berth.HeadingDegrees)));

        static float Gap(Pier pier, Berth berth) => MathF.Abs(Vector2.Dot(berth.Center - pier.Start, pier.LocalX)) - pier.Width * 0.5f;
    }

    [Fact]
    public void EditPier_CannotTakeAwayASideWithBerths()
    {
        var marina = Marina(out var designer);
        var pier = marina.GetPier("A")!;

        Assert.Throws<InvalidOperationException>(() => designer.EditPier("A", pier with { BerthingSides = PierSides.Right }));
        Assert.Equal(PierSides.Left, designer.EditPier("A", pier with { BerthingSides = PierSides.Left }).BerthingSides);
    }

    [Fact]
    public void BerthsAtTheHead_GoWithTheFarEnd_AndNeedItsWidth()
    {
        var marina = Marina(out var designer);
        var pier = designer.EditPier("A", marina.GetPier("A")! with { Width = 12f, BerthingSides = PierSides.All });
        var side = marina.GetBerths().Select(berth => berth.Center).ToArray();
        designer.CreateBerths("A", PierSide.Head, 0f, 12f);
        var head = marina.GetBerths().Where(berth => berth.Center.Y > pier.End.Y).ToArray();
        Assert.NotEmpty(head);

        designer.ResizePier("A", 50f);
        Assert.All(head, berth => Near(berth.Center + new Vector2(0, 10), marina.GetBerth(berth.Id)!.Center, 0.001f));
        Assert.Equal(side, marina.GetBerths().Where(berth => head.All(other => other.Id != berth.Id)).Select(berth => berth.Center));

        designer.ResizePier("A", 45f, fromStart: true);
        Assert.All(head, berth => Near(berth.Center + new Vector2(0, 10), marina.GetBerth(berth.Id)!.Center, 0.001f));
        designer.Undo();
        designer.Undo();
        Assert.All(head, berth => Assert.Equal(berth.Center, marina.GetBerth(berth.Id)!.Center));

        var turned = designer.EditPier("A", pier with { HeadingDegrees = 90f });
        Assert.All(head, berth => Assert.Equal(PierSide.Head, PierEdge.SideOf(turned, marina.GetBerth(berth.Id)!.Center)));
        designer.Undo();

        Assert.Throws<InvalidOperationException>(() => designer.EditPier("A", pier with { Width = 3f }));
        Assert.Throws<InvalidOperationException>(() => designer.EditPier("A", pier with { BerthingSides = PierSides.Both }));
    }
}
