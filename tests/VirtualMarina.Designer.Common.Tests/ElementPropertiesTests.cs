using System.Numerics;
using VirtualMarina.Core.Api;
using VirtualMarina.Core.Design;
using VirtualMarina.Core.Domain;
using VirtualMarina.Designer.Resources;

namespace VirtualMarina.Designer.Common.Tests;

/// <summary>Edit ▸ Properties on a selected pier or land area, and what the session makes of the designer's changes to them.</summary>
public class ElementPropertiesTests
{
    private const int Id = 0, Name = 1, Length = 2, Width = 3, Deck = 5, Construction = 8;
    private const int Surface = 2, Height = 3;

    private static DesignerSession Harbour(out FakeDialogs dialogs, out MarinaVisualizer marina)
    {
        marina = new MarinaVisualizer();
        marina.AddPier(new Pier("A", "Pier A", new Vector2(0, -30), 0f, 60f));
        marina.AddLandArea(new LandArea("quay", [new(20, -10), new(40, -10), new(40, 10), new(20, 10)], 1f));
        marina.Designer.IsActive = true;
        marina.Designer.CreateBerths("A", PierSide.Left, 0f, 15f);
        dialogs = new FakeDialogs();
        return new DesignerSession(marina, dialogs, "tests", new ManualClock());
    }

    private static string[] Typed(DesignerPrompt prompt, params (int Field, string Value)[] changes)
    {
        var values = prompt.Fields.Select(field => field.Value).ToArray();
        foreach (var (field, value) in changes) values[field] = value;
        return values;
    }

    [Fact]
    public async Task Properties_are_those_of_the_selected_pier_or_land_area()
    {
        using var session = Harbour(out var dialogs, out var marina);

        marina.Designer.SelectPier("A");
        await session.EditPropertiesAsync();
        marina.Designer.SelectLandArea("quay");
        await session.EditPropertiesAsync();

        Assert.Equal(
            new[] { Strings.Format(Strings.PierPropertiesTitle, "A"), Strings.Format(Strings.LandPropertiesTitle, marina.GetLandArea("quay")!.DisplayName) },
            dialogs.Prompts.Select(prompt => prompt.Title));
        Assert.False(session.IsDirty);
    }

    [Fact]
    public async Task What_is_typed_for_a_pier_is_applied_as_one_step()
    {
        using var session = Harbour(out var dialogs, out var marina);
        marina.Designer.SelectPier("A");
        var before = marina.GetPier("A")!;
        var steps = marina.Designer.UndoCount;
        dialogs.Answers.Enqueue(Typed(PierPropertiesPlanner.Prompt(before), (Id, "K"), (Name, "North"), (Length, "42,5"), (Width, "3"), (Construction, nameof(PierType.Concrete))));

        Assert.True(await session.EditPropertiesAsync());

        var after = marina.GetPier("K")!;
        Assert.Equal(("North", 42.5f, 3f, PierType.Concrete), (after.Name, after.Length, after.Width, after.Type));
        Assert.Equal(Pier.GetDefaultDeckHeight(PierType.Concrete), after.DeckHeight);
        Assert.Equal("K", marina.Designer.SelectedPier?.Id);
        Assert.Equal(steps + 1, marina.Designer.UndoCount);
        Assert.True(session.IsDirty);

        marina.Designer.Undo();
        Assert.Equal(before, marina.GetPier("A"));
    }

    [Fact]
    public async Task A_pier_that_cannot_be_so_is_asked_for_again_with_what_was_typed()
    {
        using var session = Harbour(out var dialogs, out var marina);
        var pier = marina.GetPier("A")!;
        dialogs.Answers.Enqueue(Typed(PierPropertiesPlanner.Prompt(pier), (Length, "long")));
        dialogs.Answers.Enqueue(Typed(PierPropertiesPlanner.Prompt(pier), (Length, "4"))); // leaves berths behind

        Assert.False(await session.EditPierPropertiesAsync("A"));

        Assert.Equal(3, dialogs.Prompts.Count);
        Assert.Equal("4", dialogs.Prompts[2].Fields[Length].Value);
        Assert.Equal(pier, marina.GetPier("A"));
        Assert.False(session.IsDirty);
    }

    [Fact]
    public void Nothing_typed_is_nothing_changed_and_a_taken_id_or_a_deck_out_of_range_is_refused()
    {
        using var session = Harbour(out _, out var marina);
        marina.AddPier(new Pier("B", "Pier B", new Vector2(-60, -30), 12.3456f, 60f));
        var pier = marina.GetPier("B")!;

        Assert.Equal(pier, PierPropertiesPlanner.Read(marina.Designer, pier, Typed(PierPropertiesPlanner.Prompt(pier))).Pier);
        Assert.NotNull(PierPropertiesPlanner.Read(marina.Designer, pier, Typed(PierPropertiesPlanner.Prompt(pier), (Id, "A"))).Problem);
        Assert.NotNull(PierPropertiesPlanner.Read(marina.Designer, pier, Typed(PierPropertiesPlanner.Prompt(pier), (Id, " "))).Problem);
        Assert.NotNull(PierPropertiesPlanner.Read(marina.Designer, pier, Typed(PierPropertiesPlanner.Prompt(pier), (Deck, "9"))).Problem);
    }

    [Fact]
    public async Task A_land_areas_name_surface_and_height_change_and_its_corners_stay()
    {
        using var session = Harbour(out var dialogs, out var marina);
        marina.Designer.SelectLandArea("quay");
        var before = marina.GetLandArea("quay")!;
        dialogs.Answers.Enqueue(Typed(LandPropertiesPlanner.Prompt(before), (Name, "Lawn"), (Surface, nameof(LandKind.Grass)), (Height, "1.5")));

        Assert.True(await session.EditPropertiesAsync());

        var after = marina.GetLandArea("quay")!;
        Assert.Equal(("Lawn", LandKind.Grass, 1.5f), (after.Name, after.Kind, after.Height));
        Assert.Equal(before.Points, after.Points);
        Assert.Equal("400", LandPropertiesPlanner.Prompt(after).Fields[^1].Value);
        Assert.Equal(after, LandPropertiesPlanner.Read(after, Typed(LandPropertiesPlanner.Prompt(after))).Land);
    }

    [Fact]
    public void Changes_made_in_the_view_make_the_design_dirty_and_are_logged_once_in_a_row()
    {
        using var session = Harbour(out _, out var marina);
        var lines = session.Log.Entries.Count;

        marina.Designer.MovePier("A", new Vector2(1, 0));
        marina.Designer.MovePier("A", new Vector2(1, 0));

        Assert.True(session.IsDirty);
        Assert.Equal(lines + 1, session.Log.Entries.Count);
    }

    [Fact]
    public void The_panel_says_what_is_selected()
    {
        using var session = Harbour(out _, out var marina);
        marina.Designer.SelectPier("A");
        Assert.Equal(Strings.Format(Strings.SelectedPier, "Pier A", "60"), DesignerText.SelectionText(marina));
        marina.Designer.SelectLandArea("quay");
        Assert.Equal(Strings.Format(Strings.SelectedLandArea, marina.GetLandArea("quay")!.DisplayName, 4), DesignerText.SelectionText(marina));
        marina.SetSelection("A-L01");
        Assert.Equal(Strings.Format(Strings.SelectCount, 1), DesignerText.SelectionText(marina));
    }
}
