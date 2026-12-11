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
        _data = Path.Combine(_root, "datos");
        _ownFolder = Path.Combine(_data, "shelf");
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void Guarda_solo_la_ruta_de_un_archivo()
    {
        string file = CreateFile("informe.docx");
        var shelf = new Shelf(_data);

        ShelfAddResult result = shelf.Add(Files(file));

        Assert.Equal(new ShelfAddResult(1, IsFull: false), result);
        Assert.Equal(new ShelfItem(ShelfItemKind.File, file, "informe.docx"), Assert.Single(shelf.Items));
        Assert.False(Directory.Exists(_ownFolder));
    }

    [Fact]
    public void Acepta_carpetas()
    {
        var shelf = new Shelf(_data);

        shelf.Add(Files(_root + Path.DirectorySeparatorChar));

        Assert.Equal(Path.GetFileName(_root), Assert.Single(shelf.Items).Name);
        Assert.True(Shelf.Exists(shelf.Items[0]));
    }

    [Fact]
    public void Al_pasarse_del_maximo_entran_los_que_caben_y_avisa()
    {
        var shelf = new Shelf(_data);
        shelf.Add(Files(Enumerable.Range(1, 10).Select(i => $@"C:\a\{i}.txt").ToArray()));

        ShelfAddResult result = shelf.Add(Files(@"C:\b\1.txt", @"C:\b\2.txt", @"C:\b\3.txt"));

        Assert.Equal(new ShelfAddResult(2, IsFull: true), result);
        Assert.Equal(Shelf.MaxItems, shelf.Items.Count);
        Assert.Equal(12, Shelf.MaxItems);
    }

    [Fact]
    public void Con_justo_el_maximo_no_avisa()
    {
        var shelf = new Shelf(_data);

        Assert.False(Fill(shelf).IsFull);
    }

    [Fact]
    public void Llena_no_deja_archivos_sueltos()
    {
        var shelf = new Shelf(_data);
        Fill(shelf);

        ShelfAddResult result = shelf.Add(new DropContent.Text("hola"));

        Assert.Equal(new ShelfAddResult(0, IsFull: true), result);
        Assert.False(Directory.Exists(_ownFolder));
    }

    [Fact]
    public void Un_repetido_no_se_agrega_ni_cuenta_como_llena()
    {
        var shelf = new Shelf(_data);
        Fill(shelf);

        ShelfAddResult result = shelf.Add(Files(@"c:\LLENA\1.TXT"));

        Assert.Equal(new ShelfAddResult(0, IsFull: false), result);
    }

    [Fact]
    public void El_texto_se_guarda_en_un_txt_con_sus_primeras_palabras()
    {
        var shelf = new Shelf(_data);

        shelf.Add(new DropContent.Text("  Comprar: pan, leche\ny huevos para mañana temprano"));

        ShelfItem item = Assert.Single(shelf.Items);
        Assert.Equal(ShelfItemKind.Text, item.Kind);
        Assert.Equal("Comprar  pan, leche y huevos para.txt", item.Name);
        Assert.Equal("  Comprar: pan, leche\ny huevos para mañana temprano", File.ReadAllText(item.Value));
        Assert.Equal(_ownFolder, Path.GetDirectoryName(item.Value));
    }

    [Fact]
    public void Dos_textos_que_empiezan_igual_no_se_pisan()
    {
        var shelf = new Shelf(_data);

        shelf.Add(new DropContent.Text("hola"));
        shelf.Add(new DropContent.Text("hola"));

        Assert.Equal(["hola.txt", "hola (2).txt"], shelf.Items.Select(item => item.Name));
    }

    [Fact]
    public void Un_nombre_de_imagen_con_ruta_no_sale_de_su_carpeta()
    {
        var shelf = new Shelf(_data);

        shelf.Add(new DropContent.Image(@"..\..\fuera.png", [1, 2, 3]));

        Assert.Equal(_ownFolder, Path.GetDirectoryName(Assert.Single(shelf.Items).Value));
    }

    [Fact]
    public void Una_imagen_temporal_del_navegador_se_copia()
    {
        string temporary = CreateFile("foto.png");
        var shelf = new Shelf(_data);

        shelf.Add(Files(temporary));
        File.Delete(temporary);

        Assert.True(Assert.Single(shelf.Items).IsOwned);
        Assert.True(Shelf.Exists(shelf.Items[0]));
    }

    [Theory]
    [InlineData("Wikipedia", "Wikipedia")]
    [InlineData(null, "es.wikipedia.org")]
    public void Un_link_se_llama_como_la_pagina_o_el_sitio(string? title, string expected)
    {
        var shelf = new Shelf(_data);

        shelf.Add(new DropContent.Link("https://es.wikipedia.org/wiki/Isla", title));

        Assert.Equal(new ShelfItem(ShelfItemKind.Link, "https://es.wikipedia.org/wiki/Isla", expected), Assert.Single(shelf.Items));
    }

    [Fact]
    public void Sobrevive_a_un_reinicio()
    {
        var shelf = new Shelf(_data);
        shelf.Add(Files(CreateFile("a.txt")));
        shelf.Add(new DropContent.Text("una nota"));
        shelf.Add(new DropContent.Link("https://example.com", null));

        var reopened = new Shelf(_data);

        Assert.Equal(shelf.Items, reopened.Items);
        Assert.All(reopened.Items, item => Assert.True(Shelf.Exists(item)));
    }

    [Fact]
    public void Un_archivo_borrado_sigue_en_la_lista_pero_ya_no_existe()
    {
        string file = CreateFile("a.txt");
        new Shelf(_data).Add(Files(file));
        File.Delete(file);

        ShelfItem item = Assert.Single(new Shelf(_data).Items);

        Assert.False(Shelf.Exists(item));
    }

    [Fact]
    public void Al_quitar_borra_lo_propio_y_nunca_lo_ajeno()
    {
        string file = CreateFile("ajeno.txt");
        var shelf = new Shelf(_data);
        shelf.Add(Files(file));
        shelf.Add(new DropContent.Text("propio"));
        string owned = shelf.Items[1].Value;

        shelf.Remove(shelf.Items[1]);
        shelf.Remove(shelf.Items[0]);

        Assert.False(File.Exists(owned));
        Assert.True(File.Exists(file));
        Assert.Empty(new Shelf(_data).Items);
    }

    [Fact]
    public void Vaciar_borra_lo_propio_y_avisa_una_vez()
    {
        string file = CreateFile("ajeno.txt");
        var shelf = new Shelf(_data);
        shelf.Add(Files(file));
        shelf.Add(new DropContent.Text("uno"));
        shelf.Add(new DropContent.Image("dos.png", [1]));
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
    public void Una_lista_editada_a_mano_no_puede_borrar_archivos_ajenos()
    {
        string file = CreateFile("ajeno.txt");
        Directory.CreateDirectory(_data);
        File.WriteAllText(
            Path.Combine(_data, "shelf.json"),
            $$"""[{"Kind":"Text","Value":{{System.Text.Json.JsonSerializer.Serialize(file)}},"Name":"x","IsOwned":true}]""");

        new Shelf(_data).Clear();

        Assert.True(File.Exists(file));
    }

    [Fact]
    public void Lo_arrastrado_afuera_conserva_su_archivo_hasta_la_limpieza()
    {
        var shelf = new Shelf(_data);
        shelf.Add(new DropContent.Text("sale"));
        shelf.Add(new DropContent.Text("queda"));
        string dragged = shelf.Items[0].Value;

        shelf.Remove(shelf.Items[0], keepFile: true);
        Assert.True(File.Exists(dragged));

        shelf.DeleteOrphans();
        Assert.False(File.Exists(dragged));
        Assert.True(Shelf.Exists(Assert.Single(shelf.Items)));
    }

    [Fact]
    public void Con_la_lista_danada_parte_vacia_sin_borrar_nada()
    {
        Directory.CreateDirectory(_ownFolder);
        string note = Path.Combine(_ownFolder, "nota.txt");
        File.WriteAllText(note, "importante");
        File.WriteAllText(Path.Combine(_data, "shelf.json"), "{ esto no es una lista");

        Assert.Empty(new Shelf(_data).Items);
        Assert.True(File.Exists(note));
    }

    private static DropContent.Files Files(params string[] paths) => new(paths);

    private static ShelfAddResult Fill(Shelf shelf) =>
        shelf.Add(Files(Enumerable.Range(1, Shelf.MaxItems).Select(i => $@"C:\llena\{i}.txt").ToArray()));

    private string CreateFile(string name)
    {
        string path = Path.Combine(_root, name);
        File.WriteAllText(path, "contenido");
        return path;
    }
}
