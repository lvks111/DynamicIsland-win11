using System.IO;
using DynamicIsland.Models;
using DynamicIsland.Services;

namespace DynamicIsland.Tests;

public sealed class ShelfTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
    private readonly string _data;
    private readonly string _ownFolder;

    public ShelfTests()
    {
        Directory.CreateDirectory(_root);
        _data = Path.Combine(_root, "data");
        _ownFolder = Path.Combine(_data, "shelf");
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void Stores_only_the_path_of_a_file()
    {
        string file = CreateFile("report.docx");
        var shelf = new Shelf(_data);

        ShelfAddResult result = shelf.Add(Files(file));

        Assert.Equal(new ShelfAddResult(1, IsFull: false), result);
        Assert.Equal(new ShelfItem(ShelfItemKind.File, file, "report.docx"), Assert.Single(shelf.Items));
        Assert.False(Directory.Exists(_ownFolder));
    }

    [Fact]
    public void Accepts_folders()
    {
        var shelf = new Shelf(_data);

        shelf.Add(Files(_root + Path.DirectorySeparatorChar));

        Assert.Equal(Path.GetFileName(_root), Assert.Single(shelf.Items).Name);
        Assert.True(Shelf.Exists(shelf.Items[0]));
    }

    [Fact]
    public void Going_over_the_maximum_lets_in_the_ones_that_fit_and_reports_it()
    {
        var shelf = new Shelf(_data);
        shelf.Add(Files(Enumerable.Range(1, 10).Select(i => $@"C:\a\{i}.txt").ToArray()));

        ShelfAddResult result = shelf.Add(Files(@"C:\b\1.txt", @"C:\b\2.txt", @"C:\b\3.txt"));

        Assert.Equal(new ShelfAddResult(2, IsFull: true), result);
        Assert.Equal(Shelf.MaxItems, shelf.Items.Count);
        Assert.Equal(12, Shelf.MaxItems);
    }

    [Fact]
    public void With_exactly_the_maximum_it_does_not_report_full()
    {
        var shelf = new Shelf(_data);

        Assert.False(Fill(shelf).IsFull);
    }

    [Fact]
    public void When_full_leaves_no_stray_files()
    {
        var shelf = new Shelf(_data);
        Fill(shelf);

        ShelfAddResult result = shelf.Add(new DropContent.Text("hello"));

        Assert.Equal(new ShelfAddResult(0, IsFull: true), result);
        Assert.False(Directory.Exists(_ownFolder));
    }

    [Fact]
    public void A_repeated_one_is_not_added_and_does_not_count_as_full()
    {
        var shelf = new Shelf(_data);
        Fill(shelf);

        ShelfAddResult result = shelf.Add(Files(@"c:\FULL\1.TXT"));

        Assert.Equal(new ShelfAddResult(0, IsFull: false), result);
    }

    [Fact]
    public void Text_is_stored_in_a_txt_with_its_first_words()
    {
        var shelf = new Shelf(_data);

        shelf.Add(new DropContent.Text("  To buy: bread, milk\nand eggs for early tomorrow"));

        ShelfItem item = Assert.Single(shelf.Items);
        Assert.Equal(ShelfItemKind.Text, item.Kind);
        Assert.Equal("To buy  bread, milk and eggs.txt", item.Name);
        Assert.Equal("  To buy: bread, milk\nand eggs for early tomorrow", File.ReadAllText(item.Value));
        Assert.Equal(_ownFolder, Path.GetDirectoryName(item.Value));
    }

    [Fact]
    public void Two_texts_that_start_the_same_do_not_overwrite_each_other()
    {
        var shelf = new Shelf(_data);

        shelf.Add(new DropContent.Text("hello"));
        shelf.Add(new DropContent.Text("hello"));

        Assert.Equal(["hello.txt", "hello (2).txt"], shelf.Items.Select(item => item.Name));
    }

    [Fact]
    public void An_image_name_with_a_path_does_not_leave_its_folder()
    {
        var shelf = new Shelf(_data);

        shelf.Add(new DropContent.Image(@"..\..\outside.png", [1, 2, 3]));

        Assert.Equal(_ownFolder, Path.GetDirectoryName(Assert.Single(shelf.Items).Value));
    }

    [Fact]
    public void A_temporary_browser_image_is_copied()
    {
        string temporary = CreateFile("photo.png");
        var shelf = new Shelf(_data);

        shelf.Add(Files(temporary));
        File.Delete(temporary);

        Assert.True(Assert.Single(shelf.Items).IsOwned);
        Assert.True(Shelf.Exists(shelf.Items[0]));
    }

    [Theory]
    [InlineData("Wikipedia", "Wikipedia")]
    [InlineData(null, "es.wikipedia.org")]
    public void A_link_is_named_after_the_page_or_the_site(string? title, string expected)
    {
        var shelf = new Shelf(_data);

        shelf.Add(new DropContent.Link("https://es.wikipedia.org/wiki/Isla", title));

        Assert.Equal(new ShelfItem(ShelfItemKind.Link, "https://es.wikipedia.org/wiki/Isla", expected), Assert.Single(shelf.Items));
    }

    [Fact]
    public void Survives_a_restart()
    {
        var shelf = new Shelf(_data);
        shelf.Add(Files(CreateFile("a.txt")));
        shelf.Add(new DropContent.Text("a note"));
        shelf.Add(new DropContent.Link("https://example.com", null));

        var reopened = new Shelf(_data);

        Assert.Equal(shelf.Items, reopened.Items);
        Assert.All(reopened.Items, item => Assert.True(Shelf.Exists(item)));
    }

    [Fact]
    public void A_deleted_file_stays_on_the_list_but_no_longer_exists()
    {
        string file = CreateFile("a.txt");
        new Shelf(_data).Add(Files(file));
        File.Delete(file);

        ShelfItem item = Assert.Single(new Shelf(_data).Items);

        Assert.False(Shelf.Exists(item));
    }

    [Fact]
    public void Removing_deletes_our_own_files_and_never_someone_elses()
    {
        string file = CreateFile("not-ours.txt");
        var shelf = new Shelf(_data);
        shelf.Add(Files(file));
        shelf.Add(new DropContent.Text("ours"));
        string owned = shelf.Items[1].Value;

        shelf.Remove(shelf.Items[1]);
        shelf.Remove(shelf.Items[0]);

        Assert.False(File.Exists(owned));
        Assert.True(File.Exists(file));
        Assert.Empty(new Shelf(_data).Items);
    }

    [Fact]
    public void Clearing_deletes_our_own_files_and_reports_once()
    {
        string file = CreateFile("not-ours.txt");
        var shelf = new Shelf(_data);
        shelf.Add(Files(file));
        shelf.Add(new DropContent.Text("one"));
        shelf.Add(new DropContent.Image("two.png", [1]));
        int changes = 0;
        shelf.Changed += (_, _) => changes++;

        shelf.Clear();
        shelf.Clear();

        Assert.Equal(1, changes);
        Assert.Empty(shelf.Items);
        Assert.Empty(Directory.GetFiles(_ownFolder));
        Assert.True(File.Exists(file));
    }

    [Fact]
    public void A_list_edited_by_hand_cannot_delete_someone_elses_files()
    {
        string file = CreateFile("not-ours.txt");
        Directory.CreateDirectory(_data);
        File.WriteAllText(
            Path.Combine(_data, "shelf.json"),
            $$"""[{"Kind":"Text","Value":{{System.Text.Json.JsonSerializer.Serialize(file)}},"Name":"x","IsOwned":true}]""");

        new Shelf(_data).Clear();

        Assert.True(File.Exists(file));
    }

    [Fact]
    public void What_was_dragged_out_keeps_its_file_until_the_cleanup()
    {
        var shelf = new Shelf(_data);
        shelf.Add(new DropContent.Text("leaves"));
        shelf.Add(new DropContent.Text("stays"));
        string dragged = shelf.Items[0].Value;

        shelf.Remove(shelf.Items[0], keepFile: true);
        Assert.True(File.Exists(dragged));

        shelf.DeleteOrphans();
        Assert.False(File.Exists(dragged));
        Assert.True(Shelf.Exists(Assert.Single(shelf.Items)));
    }

    [Fact]
    public void With_a_damaged_list_starts_empty_without_deleting_anything()
    {
        Directory.CreateDirectory(_ownFolder);
        string note = Path.Combine(_ownFolder, "note.txt");
        File.WriteAllText(note, "important");
        File.WriteAllText(Path.Combine(_data, "shelf.json"), "{ this is not a list");

        Assert.Empty(new Shelf(_data).Items);
        Assert.True(File.Exists(note));
    }

    private static DropContent.Files Files(params string[] paths) => new(paths);

    private static ShelfAddResult Fill(Shelf shelf) =>
        shelf.Add(Files(Enumerable.Range(1, Shelf.MaxItems).Select(i => $@"C:\full\{i}.txt").ToArray()));

    private string CreateFile(string name)
    {
        string path = Path.Combine(_root, name);
        File.WriteAllText(path, "content");
        return path;
    }
}
