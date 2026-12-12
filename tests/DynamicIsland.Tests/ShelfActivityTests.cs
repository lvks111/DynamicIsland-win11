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
    public void Solo_aparece_con_elementos()
    {
        Assert.False(_activity.IsActive);

        _shelf.Add(new DropContent.Text("hola"));
        Assert.True(_activity.IsActive);

        _activity.Clear();
        Assert.False(_activity.IsActive);
    }

    [Fact]
    public void Desactivada_se_oculta_sin_perder_lo_que_tiene()
    {
        _shelf.Add(new DropContent.Text("hola"));

        _activity.IsEnabled = false;
        Assert.False(_activity.IsActive);

        _activity.IsEnabled = true;
        Assert.True(_activity.IsActive);
        Assert.Single(_shelf.Items);
    }

    [Fact]
    public void Al_soltarlo_afuera_se_quita_y_su_archivo_se_borra_mas_tarde()
    {
        _shelf.Add(new DropContent.Text("hola"));
        ShelfItem item = _shelf.Items[0];

        Assert.True(_settings.ShelfRemoveAfterDrag);

        _activity.OnDraggedOut(item, DragDropEffects.Copy);

        Assert.Empty(_shelf.Items);
        Assert.True(File.Exists(item.Value));

        _clock.Advance(60);
        Assert.False(File.Exists(item.Value));
    }

    [Fact]
    public void Con_el_ajuste_apagado_se_queda()
    {
        _settings.ShelfRemoveAfterDrag = false;
        _shelf.Add(new DropContent.Text("hola"));

        _activity.OnDraggedOut(_shelf.Items[0], DragDropEffects.Copy);

        Assert.Single(_shelf.Items);
    }

    [Fact]
    public void Un_arrastre_cancelado_no_lo_quita()
    {
        _shelf.Add(new DropContent.Text("hola"));

        _activity.OnDraggedOut(_shelf.Items[0], DragDropEffects.None);

        Assert.Single(_shelf.Items);
    }
}
