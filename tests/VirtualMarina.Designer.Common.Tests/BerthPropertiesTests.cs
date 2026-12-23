using System.Globalization;
using System.Numerics;
using VirtualMarina.Core.Api;
using VirtualMarina.Core.Domain;
using VirtualMarina.Designer.Resources;

namespace VirtualMarina.Designer.Common.Tests;

/// <summary>Edit ▸ Properties: what it opens on, and what the berth dialog reads back.</summary>
public class BerthPropertiesTests
{
    private const int Id = 0, Name = 1, Length = 3, Width = 4, Draft = 5, CenterX = 7, Services = 9, Fingers = 10;

    private static DesignerSession Row(out FakeDialogs dialogs, out MarinaVisualizer marina)
    {
        marina = new MarinaVisualizer();
        marina.AddPier(new Pier("A", "Pier A", new Vector2(0, -30), 0f, 60f));
        marina.Designer.IsActive = true;
        marina.Designer.CreateBerths("A", PierSide.Left, 0f, 15f);
        dialogs = new FakeDialogs();
        return new DesignerSession(marina, dialogs, "tests", new ManualClock());
    }

    /// <summary>The dialog's own values for a berth, with some of them typed over.</summary>
    private static string[] Typed(MarinaVisualizer marina, string berthId, params (int Field, string Value)[] changes)
    {
        var values = BerthPropertiesPlanner.Prompt(marina, marina.GetBerth(berthId)!).Fields.Select(field => field.Value).ToArray();
        foreach (var (field, value) in changes) values[field] = value;
        return values;
    }

    [Fact]
    public async Task Properties_are_the_berths_when_one_is_selected_and_the_marinas_otherwise()
    {
        using var session = Row(out var dialogs, out var marina);

        await session.EditPropertiesAsync();
        marina.SetSelection("A-L02");
        await session.EditPropertiesAsync();
        marina.SetSelection("A-L01", "A-L02");
        await session.EditPropertiesAsync();

        Assert.Equal(
            new[] { Strings.MarinaNameTitle, Strings.Format(Strings.BerthPropertiesTitle, "A-L02"), Strings.MarinaNameTitle },
            dialogs.Prompts.Select(prompt => prompt.Title));
        Assert.False(session.IsDirty);
    }

    [Fact]
    public async Task Everything_typed_is_applied_as_one_step_and_the_berth_stays_selected()
    {
        using var session = Row(out var dialogs, out var marina);
        marina.SetSelection("A-L02");
        var before = marina.GetBerth("A-L02")!;
        dialogs.Answers.Enqueue(Typed(
            marina, "A-L02", (Id, " V2 "), (Name, "Visitors"), (Length, "14"), (Width, "4,5"), (Draft, "2.25"), (Services, nameof(PierServices.Water)), (Fingers, "yes")));

        Assert.True(await session.EditPropertiesAsync());

        var after = marina.GetBerth("V2")!;
        Assert.Equal(("Visitors", 14f, 4.5f, (float?)2.25f), (after.Label, after.Length, after.Width, after.MaxDraft));
        Assert.Equal(PierServices.Water, after.Services);
        Assert.True(after.HasFingerPiers);
        Assert.True(session.IsDirty);
        Assert.Equal("V2", Assert.Single(marina.SelectedBerths).Id);

        // It grew away from the pier: the end at the pier has not moved.
        var bowBefore = before.Center + before.Forward * (before.Length * 0.5f);
        Assert.True(Vector2.Distance(bowBefore, after.Center + after.Forward * 7f) < 0.001f);

        Assert.True(marina.Designer.Undo());
        Assert.Equal(before, marina.GetBerth("A-L02"));
    }

    [Theory]
    [InlineData("el-GR")]
    [InlineData("en-US")]
    public async Task Ok_without_typing_changes_nothing_however_the_numbers_round(string culture)
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
        try
        {
            using var session = Row(out var dialogs, out var marina);
            var odd = marina.GetBerth("A-L01")! with { Length = 12.3456f, HeadingDegrees = 33.3333f };
            marina.UpdateBerth(odd);
            var undoable = marina.Designer.UndoCount;
            dialogs.Answers.Enqueue(Typed(marina, "A-L01"));

            Assert.False(await session.EditBerthPropertiesAsync("A-L01"));

            Assert.Equal(12.3456f, marina.GetBerth("A-L01")!.Length);
            Assert.Equal(undoable, marina.Designer.UndoCount);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Theory]
    [InlineData(Id, "")]
    [InlineData(Id, "A-L02")]
    [InlineData(Length, "long")]
    [InlineData(Length, "")]
    [InlineData(Width, "0")]
    [InlineData(Draft, "-1")]
    [InlineData(CenterX, "NaN")]
    public async Task What_cannot_be_used_is_refused_and_asked_again_with_what_was_typed(int field, string value)
    {
        using var session = Row(out var dialogs, out var marina);
        var before = marina.GetBerth("A-L01");
        dialogs.Answers.Enqueue(Typed(marina, "A-L01", (field, value), (Name, "Kept")));

        Assert.False(await session.EditBerthPropertiesAsync("A-L01"));

        Assert.Single(dialogs.Alerts);
        Assert.Equal(2, dialogs.Prompts.Count);
        Assert.Equal((value, "Kept"), (dialogs.Prompts[1].Fields[field].Value, dialogs.Prompts[1].Fields[Name].Value));
        Assert.Equal(before, marina.GetBerth("A-L01"));
    }

    [Fact]
    public async Task An_empty_draft_is_unknown_and_an_empty_name_shows_the_id()
    {
        using var session = Row(out var dialogs, out var marina);
        marina.UpdateBerth(marina.GetBerth("A-L01")! with { Label = "Old" });
        dialogs.Answers.Enqueue(Typed(marina, "A-L01", (Draft, " "), (Name, "")));

        Assert.True(await session.EditBerthPropertiesAsync("A-L01"));

        var berth = marina.GetBerth("A-L01")!;
        Assert.Null(berth.MaxDraft);
        Assert.Equal("A-L01", berth.DisplayName);
    }

    [Fact]
    public async Task A_berth_ashore_has_no_pier_settings_and_grows_from_its_middle()
    {
        using var session = Row(out var dialogs, out var marina);
        marina.AddLandArea(new LandArea("yard", new[] { new Vector2(40, 0), new Vector2(80, 0), new Vector2(80, 40), new Vector2(40, 40) }, 1.5f, LandKind.Quay));
        marina.AddBerth(Berth.OnLand("Y-01", "yard", new Vector2(60, 20)));
        dialogs.Answers.Enqueue(Typed(marina, "Y-01", (Length, "20")));

        Assert.True(await session.EditBerthPropertiesAsync("Y-01"));

        Assert.Equal(Services, Assert.Single(dialogs.Prompts).Fields.Count);
        Assert.Equal((20f, new Vector2(60, 20)), (marina.GetBerth("Y-01")!.Length, marina.GetBerth("Y-01")!.Center));
    }
}
