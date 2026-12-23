namespace VirtualMarina.Designer.Common.Tests;

/// <summary>The folder the file dialogs start in, kept between runs.</summary>
public sealed class LastFolderTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("vm-last-folder-").FullName;

    private string Store => Path.Combine(_root, "settings", "last-folder.txt");

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void Nothing_is_remembered_at_first() => Assert.Null(new LastFolder(Store).Current);

    [Fact]
    public void The_next_run_starts_in_the_folder_of_the_last_file()
    {
        var first = Directory.CreateDirectory(Path.Combine(_root, "first")).FullName;
        var second = Directory.CreateDirectory(Path.Combine(_root, "Μαρίνες")).FullName;

        var folder = new LastFolder(Store);
        folder.Remember(Path.Combine(first, "a.marina.json"));
        folder.Remember(Path.Combine(second, "b.marina.json"));

        Assert.Equal(second, folder.Current);
        Assert.Equal(second, new LastFolder(Store).Current);
    }

    [Fact]
    public void A_folder_that_is_gone_is_not_offered()
    {
        var gone = Directory.CreateDirectory(Path.Combine(_root, "gone")).FullName;
        new LastFolder(Store).Remember(Path.Combine(gone, "a.marina.json"));
        Directory.Delete(gone);

        Assert.Null(new LastFolder(Store).Current);
    }

    [Fact]
    public void A_store_that_cannot_be_written_still_remembers_for_this_run()
    {
        // A folder where the file should be: reading and writing it both fail.
        Directory.CreateDirectory(Store);

        var folder = new LastFolder(Store);
        folder.Remember(Path.Combine(_root, "a.marina.json"));

        Assert.Equal(_root, folder.Current);
    }
}
