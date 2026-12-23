using System.Numerics;
using VirtualMarina.Core.Api;
using VirtualMarina.Core.Domain;
using VirtualMarina.Designer.Resources;

namespace VirtualMarina.Designer.Common.Tests;

/// <summary>What the session says when berths are moved.</summary>
public class MoveBerthsSessionTests
{
    [Fact]
    public void Moving_is_logged_once_and_a_divider_left_behind_is_a_notice()
    {
        var marina = new MarinaVisualizer();
        marina.AddPier(new Pier("A", "Pier A", new Vector2(0, -30), 0f, 60f));
        marina.Designer.IsActive = true;
        marina.Designer.CreateBerths("A", PierSide.Left, 0f, 15f);
        marina.Designer.PlaceDividers("A", PierSide.Left, 15f, wholeRow: false);
        using var session = new DesignerSession(marina, new FakeDialogs(), "tests", new ManualClock());
        var notices = new List<string>();
        session.Notice += (_, e) => notices.Add(e.Message);

        marina.Designer.MoveBerths(["A-L03"], new Vector2(0f, 0.1f));
        marina.Designer.MoveBerths(["A-L03"], new Vector2(0f, 0.1f));
        Assert.Empty(notices);
        Assert.Equal(1, session.Log.Count);
        Assert.True(session.IsDirty);

        marina.Designer.MoveBerths(["A-L03"], new Vector2(0f, 8f));
        Assert.Equal(Strings.Format(Strings.MoveDividersStayed, marina.GetDividers()[0].Id), Assert.Single(notices));
    }
}
