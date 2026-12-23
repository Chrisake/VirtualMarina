using System.Numerics;
using VirtualMarina.Core.Api;
using VirtualMarina.Core.Camera;
using VirtualMarina.Core.Design;
using VirtualMarina.Core.Domain;
using VirtualMarina.Core.Input;
using VirtualMarina.Core.Mathematics;

namespace VirtualMarina.Core.Tests;

/// <summary><see cref="DesignTool.MoveBerths"/> and <see cref="MarinaDesigner.MoveBerths"/>.</summary>
public class MoveBerthsTests
{
    /// <summary>A pier 60 m long running south, with berths 5 m wide on its left side: L01 to L03 at 0-15 m and "far" at 30-35 m.</summary>
    private static MarinaVisualizer Marina(out MarinaDesigner designer, float yaw = 0f)
    {
        var marina = new MarinaVisualizer();
        marina.SetViewportSize(1000, 800);
        marina.Camera.SetPose(new CameraPose(Vector3.Zero, yaw, 89f, 120f), immediate: true);
        marina.AddPier(new Pier("A", "Pier A", new Vector2(0, -30), 0f, 60f));
        designer = marina.Designer;
        designer.IsActive = true;
        designer.CreateBerths("A", PierSide.Left, 0f, 15f);
        designer.CreateBerths("A", PierSide.Left, 30f, 35f);
        designer.Tool = DesignTool.MoveBerths;
        return marina;
    }

    private static Vector2 Screen(MarinaVisualizer marina, Vector2 plan)
    {
        Assert.True(marina.TryProjectToScreen(MarinaMath.ToWorld(plan, 0f), out var screen));
        return screen;
    }

    private static void Drag(MarinaVisualizer marina, Vector2 from, Vector2 by, InputModifiers modifiers = InputModifiers.None, bool release = true)
    {
        var a = Screen(marina, from);
        var b = Screen(marina, from + by);
        marina.Input.PointerDown(a.X, a.Y, PointerButton.Left, modifiers);
        marina.Input.PointerMove(b.X, b.Y, modifiers);
        if (release) marina.Input.PointerUp(b.X, b.Y, PointerButton.Left, modifiers);
    }

    private static Vector2 At(MarinaVisualizer marina, string id) => marina.GetBerth(id)!.Center;

    private static void Near(Vector2 expected, Vector2 actual, float tolerance = 0.1f) =>
        Assert.True(Vector2.Distance(expected, actual) <= tolerance, $"expected {expected}, got {actual}");

    [Fact]
    public void Dragging_ASelectedBerth_MovesItAlongThePierOnly_AsOneStep_AndPutsTheToolDown()
    {
        var marina = Marina(out var designer);
        var before = At(marina, "A-L03");
        var steps = designer.UndoCount;
        marina.SetSelection("A-L03");

        Drag(marina, before, new Vector2(3f, 8f), InputModifiers.Alt);

        Near(before + new Vector2(0f, 8f), At(marina, "A-L03"));
        Assert.Equal(before.X, At(marina, "A-L03").X, 3);
        Assert.Equal(DesignTool.SelectArea, designer.Tool);
        Assert.Equal("A-L03", Assert.Single(marina.SelectedBerths).Id);
        Assert.Equal(steps + 1, designer.UndoCount);

        Assert.True(designer.Undo());
        Assert.Equal(before, At(marina, "A-L03"));
        Assert.True(designer.Redo());
        Near(before + new Vector2(0f, 8f), At(marina, "A-L03"));
    }

    [Fact]
    public void AllTheSelectedBerths_MoveTogether()
    {
        var marina = Marina(out var designer);
        var (second, third) = (At(marina, "A-L02"), At(marina, "A-L03"));
        marina.SetSelection("A-L02", "A-L03");

        Drag(marina, second, new Vector2(0f, 6f), InputModifiers.Alt);

        var by = At(marina, "A-L02") - second;
        Near(new Vector2(0f, 6f), by);
        Near(third + by, At(marina, "A-L03"), 0.001f);
        designer.Undo();
        Assert.Equal((second, third), (At(marina, "A-L02"), At(marina, "A-L03")));
    }

    [Fact]
    public void ADragThatDoesNotStartOnASelectedBerth_MovesTheCamera_AndNoBerth()
    {
        var marina = Marina(out var designer);
        var centers = marina.GetBerths().Select(berth => berth.Center).ToArray();
        marina.SetSelection("A-L03");
        var target = marina.Camera.DesiredPose;

        Drag(marina, At(marina, "A-L01"), new Vector2(0f, 8f));

        Assert.Equal(centers, marina.GetBerths().Select(berth => berth.Center));
        Assert.NotEqual(target, marina.Camera.DesiredPose);
        Assert.Equal(DesignTool.MoveBerths, designer.Tool);
    }

    [Fact]
    public void NearANeighbour_TheEdgesMeet_UnlessAltIsHeld()
    {
        var marina = Marina(out var designer);
        var far = marina.GetBerths().Single(berth => berth.Center.Y > -5f);
        marina.SetSelection(far.Id);

        // L03 ends 15 m along the pier: letting go half a meter short of touching it closes the gap.
        Drag(marina, far.Center, new Vector2(0f, -14.5f));
        Near(far.Center + new Vector2(0f, -15f), At(marina, far.Id), 0.001f);

        designer.Undo();
        designer.Tool = DesignTool.MoveBerths;
        Drag(marina, far.Center, new Vector2(0f, -14.5f), InputModifiers.Alt);
        Near(far.Center + new Vector2(0f, -14.5f), At(marina, far.Id));
        Assert.True(Vector2.Distance(far.Center + new Vector2(0f, -15f), At(marina, far.Id)) > 0.3f);
    }

    [Theory]
    [InlineData(-8f)]   // onto L02
    [InlineData(55f)]   // past the end of the pier
    public void WhereABerthCannotGo_NothingMoves_TheHostIsTold_AndTheToolStays(float by)
    {
        var marina = Marina(out var designer);
        var before = At(marina, "A-L03");
        marina.SetSelection("A-L03");
        var failures = new List<string>();
        designer.ActionFailed += (_, e) => failures.Add(e.Exception.Message);

        Drag(marina, before, new Vector2(0f, by), InputModifiers.Alt);

        Assert.Equal(before, At(marina, "A-L03"));
        Assert.Contains("A-L03", Assert.Single(failures), StringComparison.Ordinal);
        Assert.Equal(DesignTool.MoveBerths, designer.Tool);
    }

    [Fact]
    public void Shift_MovesABerthAwayFromItsPier()
    {
        var marina = Marina(out _);
        var before = At(marina, "A-L03");
        marina.SetSelection("A-L03");

        Drag(marina, before, new Vector2(4f, 9f), InputModifiers.Shift);

        Near(before + new Vector2(4f, 9f), At(marina, "A-L03"));
    }

    [Fact]
    public void Escape_OrALostPointer_LeavesTheBerthsWhereTheyWere()
    {
        var marina = Marina(out var designer);
        var before = At(marina, "A-L03");
        marina.SetSelection("A-L03");

        Drag(marina, before, new Vector2(0f, 8f), release: false);
        Assert.True(marina.Input.KeyDown(MarinaKey.Escape));
        var end = Screen(marina, before + new Vector2(0f, 8f));
        marina.Input.PointerUp(end.X, end.Y, PointerButton.Left);
        Assert.Equal(before, At(marina, "A-L03"));
        Assert.Equal(DesignTool.MoveBerths, designer.Tool);

        Drag(marina, before, new Vector2(0f, 8f), release: false);
        marina.Input.PointerLeave();
        Assert.Equal(before, At(marina, "A-L03"));
    }

    [Fact]
    public void AClick_SelectsTheBerth_AndMovesNothing()
    {
        var marina = Marina(out _);
        var before = At(marina, "A-L03");

        Drag(marina, before, Vector2.Zero);

        Assert.Equal("A-L03", Assert.Single(marina.SelectedBerths).Id);
        Assert.Null(marina.ActivePopup);
        Assert.Equal(before, At(marina, "A-L03"));
    }

    [Theory]
    [InlineData(0f, MarinaKey.Down)]
    [InlineData(180f, MarinaKey.Up)]
    [InlineData(90f, MarinaKey.Left)]
    public void Arrows_MoveTheBerths_TheWayTheyPointOnScreen_AndAreUndoneTogether(float yaw, MarinaKey south)
    {
        var marina = Marina(out var designer, yaw);
        var before = At(marina, "A-L03");
        marina.SetSelection("A-L03");
        var steps = designer.UndoCount;
        var pose = marina.Camera.DesiredPose;

        Assert.True(marina.Input.KeyDown(south));
        Assert.True(marina.Input.KeyDown(south));
        Assert.True(marina.Input.KeyDown(south, InputModifiers.Shift));

        Near(before + new Vector2(0f, 1.2f), At(marina, "A-L03"), 0.001f);
        Assert.Equal(pose, marina.Camera.DesiredPose);
        Assert.Equal(DesignTool.MoveBerths, designer.Tool);
        Assert.Equal(steps + 1, designer.UndoCount);
        Assert.True(designer.Undo());
        Assert.Equal(before, At(marina, "A-L03"));

        // With nothing selected they are the camera's again.
        marina.ClearSelection();
        marina.Input.KeyDown(south);
        Assert.NotEqual(pose, marina.Camera.DesiredPose);
    }

    [Fact]
    public void AnArrowHeldAgainstANeighbour_SaysSoOnce_AndAnArrowAcrossThePierDoesNothing()
    {
        var marina = Marina(out var designer);
        var before = At(marina, "A-L03");
        marina.SetSelection("A-L03");
        var failures = 0;
        designer.ActionFailed += (_, _) => failures++;

        for (var i = 0; i < 5; i++) marina.Input.KeyDown(MarinaKey.Up);
        marina.Input.KeyDown(MarinaKey.Right);

        Assert.Equal(1, failures);
        Assert.Equal(before, At(marina, "A-L03"));
    }

    [Fact]
    public void Dividers_StayWhereTheyAre_AndTheOnesLeftBehindAreReported()
    {
        var marina = Marina(out var designer);
        designer.PlaceDividers("A", PierSide.Left, 15f, wholeRow: false);
        var divider = Assert.Single(marina.GetDividers());
        DesignBerthsMovedEventArgs? moved = null;
        designer.BerthsMoved += (_, e) => moved = e;

        designer.MoveBerths(["A-L03"], new Vector2(0f, 8f));

        Assert.Equal(divider, Assert.Single(marina.GetDividers()));
        Assert.Equal(divider.Id, Assert.Single(moved!.DividersLeft).Id);
        Assert.Equal("A-L03", Assert.Single(moved.Berths).Id);
    }

    [Fact]
    public void ABerthAshore_StaysOnItsLand()
    {
        var marina = Marina(out var designer);
        marina.AddLandArea(new LandArea("yard", new[] { new Vector2(40, 0), new Vector2(80, 0), new Vector2(80, 40), new Vector2(40, 40) }, 1.5f, LandKind.Quay));
        marina.AddBerth(Berth.OnLand("Y-01", "yard", new Vector2(60, 20)));

        designer.MoveBerths(["Y-01"], new Vector2(5f, -4f));
        Assert.Equal(new Vector2(65, 16), At(marina, "Y-01"));
        Assert.Throws<InvalidOperationException>(() => designer.MoveBerths(["Y-01"], new Vector2(20f, 0f)));
        Assert.Equal(new Vector2(65, 16), At(marina, "Y-01"));
    }

    [Fact]
    public void ABerthSharingABoat_MovesOnlyWithTheOthers()
    {
        var marina = Marina(out var designer);
        marina.MoorAlongside(["A-L02", "A-L03"], new Boat("B-1", "Aurora", BoatType.MotorYacht));
        var before = At(marina, "A-L03");

        Assert.Throws<InvalidOperationException>(() => designer.MoveBerths(["A-L03"], new Vector2(0f, 5f)));
        Assert.Equal(before, At(marina, "A-L03"));

        designer.MoveBerths(["A-L02", "A-L03"], new Vector2(0f, 5f));
        Assert.Equal(before + new Vector2(0f, 5f), At(marina, "A-L03"));
        Assert.NotNull(marina.GetMultiBerthFor("A-L03"));
    }

    [Fact]
    public void MoveBerths_RefusesWhatIsNotADistance_OrNotABerth_AndAWayOffThePier()
    {
        Marina(out var designer);
        Assert.Throws<ArgumentException>(() => designer.MoveBerths(["A-L03"], new Vector2(float.NaN, 0f)));
        Assert.Throws<KeyNotFoundException>(() => designer.MoveBerths(["nobody"], Vector2.One));
        Assert.Throws<InvalidOperationException>(() => designer.MoveBerths(["A-L03"], new Vector2(3f, 0f)));
        Assert.Throws<InvalidOperationException>(() => designer.MoveBerths(["A-L03"], new Vector2(-7f, 0f), leavePier: true));
        Assert.Empty(designer.MoveBerths(["A-L03"], Vector2.Zero));
        Assert.Single(designer.MoveBerths(["A-L03"], new Vector2(3f, 0f), leavePier: true));
    }
}
