using System.Numerics;
using VirtualMarina.Core.Api;
using VirtualMarina.Core.Serialization;

namespace VirtualMarina.Designer.Common.Tests;

/// <summary>The designs opened or saved lately: the list, and opening one of them.</summary>
public sealed class RecentDesignsTests : IDisposable
{
    private static readonly RecentDesign Recent = new("old.marina.json", "/designs/old.marina.json", "/designs");

    private readonly string _root = Directory.CreateTempSubdirectory("vm-recent-").FullName;

    private string Store => Path.Combine(_root, "settings", "recent-files.txt");

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private string FileNamed(string name) => Path.Combine(_root, name);

    private static DesignerSession NewSession(out FakeDialogs dialogs, out MarinaVisualizer marina)
    {
        marina = new MarinaVisualizer();
        dialogs = new FakeDialogs();
        var session = new DesignerSession(marina, dialogs, "Designer tests 1.0", new ManualClock());
        Assert.True(session.NewAsync(askToSave: false).Result);
        return session;
    }

    private static void Change(MarinaVisualizer marina) =>
        Assert.NotNull(marina.Designer.CreatePier(new Vector2(0, 0), new Vector2(0, 60)));

    [Fact]
    public void The_last_ten_are_kept_between_runs_newest_first()
    {
        var files = new RecentFiles(Store);
        for (var i = 1; i <= 12; i++) files.Add(FileNamed($"Μαρίνα {i}.marina.json"));

        var items = new RecentFiles(Store).Items;

        Assert.Equal(Enumerable.Range(3, 10).Reverse().Select(i => $"Μαρίνα {i}.marina.json"), items.Select(item => item.Name));
        Assert.All(items, item => Assert.Equal(_root, item.Folder));
    }

    [Fact]
    public void A_file_used_again_moves_to_the_top_instead_of_appearing_twice()
    {
        var files = new RecentFiles(Store);
        files.Add(FileNamed("a.marina.json"));
        files.Add(FileNamed("b.marina.json"));
        files.Add(FileNamed("a.marina.json"));

        Assert.Equal(["a.marina.json", "b.marina.json"], files.Items.Select(item => item.Name));
    }

    [Fact]
    public void A_list_that_cannot_be_written_still_works_for_this_run()
    {
        Directory.CreateDirectory(Store);
        var files = new RecentFiles(Store);
        files.Add(FileNamed("a.marina.json"));
        files.Add(FileNamed("b.marina.json"));

        Assert.Equal(["b.marina.json", "a.marina.json"], files.Items.Select(item => item.Name));
    }

    [Fact]
    public async Task Opening_a_recent_design_with_nothing_unsaved_asks_nothing()
    {
        using var session = NewSession(out var dialogs, out _);

        Assert.True(await session.OpenRecentAsync(Recent));

        Assert.Empty(dialogs.Asked);
        Assert.Equal(Recent.Name, session.FileName);
        Assert.Equal(Recent.Location, session.FileLocation);
        Assert.Equal([Recent.Location], dialogs.Remembered);
    }

    [Fact]
    public async Task Cancelling_the_warning_about_unsaved_changes_keeps_the_design()
    {
        using var session = NewSession(out var dialogs, out var marina);
        Change(marina);
        dialogs.SaveChoices.Enqueue(SaveChangesChoice.Cancel);

        Assert.False(await session.OpenRecentAsync(Recent));

        Assert.Single(dialogs.Asked);
        Assert.Empty(dialogs.RecentOpened);
        Assert.True(session.IsDirty);
        Assert.Null(session.FileName);
    }

    [Fact]
    public async Task Saving_first_writes_the_changes_then_opens_the_recent_design()
    {
        using var session = NewSession(out var dialogs, out var marina);
        Change(marina);
        dialogs.SaveChoices.Enqueue(SaveChangesChoice.Save);
        dialogs.Saves.Enqueue(FakeDialogs.SavesAs("mine.marina.json", "/designs/mine.marina.json"));

        Assert.True(await session.OpenRecentAsync(Recent));

        Assert.Single(dialogs.SaveRequests);
        Assert.Equal(["/designs/mine.marina.json", Recent.Location], dialogs.Remembered);
        Assert.Equal(Recent.Name, session.FileName);
        Assert.False(session.IsDirty);
    }

    [Fact]
    public async Task A_save_that_is_cancelled_opens_nothing()
    {
        using var session = NewSession(out var dialogs, out var marina);
        Change(marina);
        dialogs.SaveChoices.Enqueue(SaveChangesChoice.Save);

        Assert.False(await session.OpenRecentAsync(Recent));

        Assert.Empty(dialogs.RecentOpened);
        Assert.True(session.IsDirty);
    }

    [Fact]
    public async Task A_recent_design_that_is_gone_is_reported_and_not_remembered_again()
    {
        using var session = NewSession(out var dialogs, out _);
        dialogs.ReadRecent = _ => throw new FileNotFoundException("gone");

        Assert.False(await session.OpenRecentAsync(Recent));

        Assert.Single(dialogs.Alerts);
        Assert.Empty(dialogs.Remembered);
        Assert.Null(session.FileName);
    }

    [Fact]
    public void The_menu_text_tells_files_of_the_same_name_apart_and_shortens_long_folders()
    {
        Assert.Equal("old.marina.json — /designs", DesignerText.RecentDesign(Recent));
        Assert.Equal("a.json", DesignerText.RecentDesign(new RecentDesign("a.json", "h1")));

        var shortened = DesignerText.RecentDesign(new RecentDesign("a.json", "x", new string('x', 100) + "end"));
        Assert.StartsWith("a.json — …x", shortened, StringComparison.Ordinal);
        Assert.EndsWith("xend", shortened, StringComparison.Ordinal);
        Assert.True(shortened.Length < 70);
    }
}
