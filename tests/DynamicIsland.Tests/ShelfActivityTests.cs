using System.IO;
using System.Windows;
using DynamicIsland.Activities;
using DynamicIsland.Models;
using DynamicIsland.Services;

namespace DynamicIsland.Tests;

public sealed class ShelfActivityTests : IDisposable
{
    private readonly string _data = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
    private readonly FakeClock _clock = new();
    private readonly AppSettings _settings = new();
    private readonly Shelf _shelf;
    private readonly ShelfActivity _activity;

    public ShelfActivityTests()
    {
        _shelf = new Shelf(_data);
        _activity = new ShelfActivity(_shelf, _settings, _clock.Schedule);
    }

    public void Dispose() => Directory.Delete(_data, recursive: true);

    [Fact]
    public void Only_appears_with_items()
    {
        Assert.False(_activity.IsActive);

        _shelf.Add(new DropContent.Text("hello"));
        Assert.True(_activity.IsActive);

        _activity.Clear();
        Assert.False(_activity.IsActive);
    }

    [Fact]
    public void Turned_off_it_hides_without_losing_what_it_holds()
    {
        _shelf.Add(new DropContent.Text("hello"));

        _activity.IsEnabled = false;
        Assert.False(_activity.IsActive);

        _activity.IsEnabled = true;
        Assert.True(_activity.IsActive);
        Assert.Single(_shelf.Items);
    }

    [Fact]
    public void Dropping_it_outside_removes_it_and_deletes_its_file_later()
    {
        _shelf.Add(new DropContent.Text("hello"));
        ShelfItem item = _shelf.Items[0];

        Assert.True(_settings.ShelfRemoveAfterDrag);

        _activity.OnDraggedOut(item, DragDropEffects.Copy);

        Assert.Empty(_shelf.Items);
        Assert.True(File.Exists(item.Value));

        _clock.Advance(60);
        Assert.False(File.Exists(item.Value));
    }

    [Fact]
    public void With_the_setting_off_it_stays()
    {
        _settings.ShelfRemoveAfterDrag = false;
        _shelf.Add(new DropContent.Text("hello"));

        _activity.OnDraggedOut(_shelf.Items[0], DragDropEffects.Copy);

        Assert.Single(_shelf.Items);
    }

    [Fact]
    public void A_cancelled_drag_does_not_remove_it()
    {
        _shelf.Add(new DropContent.Text("hello"));

        _activity.OnDraggedOut(_shelf.Items[0], DragDropEffects.None);

        Assert.Single(_shelf.Items);
    }
}
