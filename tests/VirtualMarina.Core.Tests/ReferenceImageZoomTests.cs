using System.Numerics;
using VirtualMarina.Core.Api;
using VirtualMarina.Core.Camera;
using VirtualMarina.Core.Design;
using VirtualMarina.Core.Domain;
using VirtualMarina.Core.Input;
using VirtualMarina.Core.Mathematics;
using Xunit;

namespace VirtualMarina.Core.Tests;

/// <summary>Zooming the design with its reference image, and without it to fit the image to a design already drawn.</summary>
public class ReferenceImageZoomTests
{
    private static MarinaVisualizer WithImage(bool zoomsWithDesign, float pitch = 89f, float yaw = 0f)
    {
        var marina = new MarinaVisualizer();
        marina.SetViewportSize(1000, 800);
        marina.AddPier(new Pier("A", "Pier A", new Vector2(0, -30), 0f, 60f));
        marina.Camera.SetPose(new CameraPose(Vector3.Zero, yaw, pitch, 150f), immediate: true);
        marina.Designer.IsActive = true;
        marina.Designer.SetReferenceImage(ReferenceImage.FromEncoded([1, 2, 3], 200, 100), 0.5f, new Vector2(5f, -8f));
        marina.Designer.ReferenceImageZoomsWithDesign = zoomsWithDesign;
        return marina;
    }

    private static Vector2 Screen(MarinaVisualizer marina, Vector2 plan, float height = 0f)
    {
        Assert.True(marina.TryProjectToScreen(MarinaMath.ToWorld(plan, height), out var screen));
        return screen;
    }

    private static Vector2[] ImageOnScreen(MarinaVisualizer marina)
    {
        var bounds = marina.Designer.ReferenceImageBounds!.Value;
        var height = marina.Designer.ImageDrawHeight();
        return [Screen(marina, bounds.Min, height), Screen(marina, bounds.Max, height)];
    }

    private static float PierOnScreen(MarinaVisualizer marina) =>
        Vector2.Distance(Screen(marina, new Vector2(0, -30)), Screen(marina, new Vector2(0, 30)));

    private static void AssertNear(Vector2 expected, Vector2 actual, float tolerance = 0.5f) =>
        Assert.True(Vector2.Distance(expected, actual) < tolerance, $"expected {expected}, got {actual}");

    [Fact]
    public void ByDefault_TheImageStaysOnTheSamePlaceOfTheDesign()
    {
        var marina = WithImage(zoomsWithDesign: true);
        var before = ImageOnScreen(marina);

        marina.Input.Wheel(3f, 300f, 200f);
        marina.Camera.SetPose(marina.Camera.DesiredPose, immediate: true);

        Assert.Equal(0.5f, marina.Designer.ReferenceImageMetersPerPixel);
        Assert.Equal(new Vector2(5f, -8f), marina.Designer.ReferenceImageCenter);
        Assert.True(Vector2.Distance(before[0], ImageOnScreen(marina)[0]) > 20f);
    }

    [Theory]
    [InlineData(3f, 89f, 0f)]
    [InlineData(-3f, 89f, 0f)]
    [InlineData(2f, 40f, 30f)]
    [InlineData(-2f, 40f, 30f)]
    public void ZoomingTheDesignAlone_LeavesTheImageStillOnTheScreen(float notches, float pitch, float yaw)
    {
        var marina = WithImage(zoomsWithDesign: false, pitch, yaw);
        var before = ImageOnScreen(marina);
        var pier = PierOnScreen(marina);

        marina.Input.Wheel(notches, 300f, 300f);

        var after = ImageOnScreen(marina);
        AssertNear(before[0], after[0]);
        AssertNear(before[1], after[1]);
        if (notches > 0f) Assert.True(PierOnScreen(marina) > pier * 1.1f);
        else Assert.True(PierOnScreen(marina) < pier / 1.1f);
        Assert.Equal(60f, marina.GetPier("A")!.Length);
    }

    [Fact]
    public void TheZoomKeys_DoTheSame()
    {
        var marina = WithImage(zoomsWithDesign: false);
        var before = ImageOnScreen(marina);

        Assert.True(marina.Input.KeyDown(MarinaKey.ZoomIn));

        Assert.True(marina.Designer.ReferenceImageMetersPerPixel < 0.5f);
        AssertNear(before[0], ImageOnScreen(marina)[0]);
    }

    [Fact]
    public void OnceTheyAreTogetherAgain_ZoomingLeavesTheImageOnTheDesign()
    {
        var marina = WithImage(zoomsWithDesign: false);
        marina.Input.Wheel(2f, 500f, 400f);
        marina.Designer.ReferenceImageZoomsWithDesign = true;
        var bounds = marina.Designer.ReferenceImageBounds;

        marina.Input.Wheel(-4f, 500f, 400f);

        Assert.Equal(bounds, marina.Designer.ReferenceImageBounds);
    }

    [Fact]
    public void ZoomingOutForGood_StopsWhereTheDesignAloneSaysSo()
    {
        var marina = WithImage(zoomsWithDesign: false);

        for (var i = 0; i < 100; i++) marina.Input.Wheel(-1f, 500f, 400f);

        Assert.InRange(marina.Camera.Pose.Distance, marina.LayoutMaxDistance() * 0.99f, marina.LayoutMaxDistance() * 1.01f);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void WithTheImageHiddenOrTheDesignerOff_TheImageIsLeftAlone(bool hidden)
    {
        var marina = WithImage(zoomsWithDesign: false);
        if (hidden) marina.Designer.ReferenceImageVisible = false;
        else marina.Designer.IsActive = false;

        marina.Input.Wheel(2f, 500f, 400f);

        Assert.Equal(0.5f, marina.Designer.ReferenceImageMetersPerPixel);
    }

    [Fact]
    public void AScaleLineBeingDrawn_StaysOnTheImage()
    {
        var marina = WithImage(zoomsWithDesign: false);
        marina.Designer.Tool = DesignTool.MeasureScale;
        marina.Input.PointerMove(400f, 350f);
        marina.Input.PointerDown(400f, 350f, PointerButton.Left);
        marina.Input.PointerUp(400f, 350f, PointerButton.Left);

        marina.Input.Wheel(3f, 600f, 500f);

        var point = Assert.Single(marina.Designer.DraftPoints);
        AssertNear(new Vector2(400f, 350f), Screen(marina, point, marina.Designer.ImageDrawHeight()));
    }

    [Fact]
    public void ZoomingInTheMiddleOfADrag_KeepsTheImageUnderThePointer()
    {
        var marina = WithImage(zoomsWithDesign: false);
        marina.Designer.Tool = DesignTool.MoveReferenceImage;
        var before = ImageOnScreen(marina)[0];
        marina.Input.PointerDown(400f, 350f, PointerButton.Left);
        marina.Input.PointerMove(430f, 350f);

        marina.Input.Wheel(3f, 430f, 350f);
        marina.Input.PointerMove(450f, 350f);
        marina.Input.PointerUp(450f, 350f, PointerButton.Left);

        AssertNear(before + new Vector2(50f, 0f), ImageOnScreen(marina)[0], 1.5f);
    }

    [Fact]
    public void EveryNewImage_StartsZoomingWithTheDesign()
    {
        var marina = WithImage(zoomsWithDesign: false);

        marina.Designer.ClearReferenceImage();
        Assert.True(marina.Designer.ReferenceImageZoomsWithDesign);

        marina.Designer.ReferenceImageZoomsWithDesign = false;
        marina.Designer.SetReferenceImage(ReferenceImage.FromEncoded([4, 5, 6], 10, 10));
        Assert.True(marina.Designer.ReferenceImageZoomsWithDesign);
    }

    [Fact]
    public void ChangingTheSetting_IsAChangeOfStateButNotOfTheImage()
    {
        var marina = WithImage(zoomsWithDesign: true);
        var (states, images) = (0, 0);
        marina.Designer.StateChanged += (_, _) => states++;
        marina.Designer.ReferenceImageChanged += (_, _) => images++;

        marina.Designer.ReferenceImageZoomsWithDesign = false;
        marina.Designer.ReferenceImageZoomsWithDesign = false;

        Assert.Equal((1, 0), (states, images));
    }
}
