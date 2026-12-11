using System.IO;
using System.Text;
using System.Windows;
using DynamicIsland.Models;
using DynamicIsland.Native;
using DynamicIsland.Services;

namespace DynamicIsland.Tests;

public class ShelfDataTests
{
    [Fact]
    public void Lee_archivos_texto_y_links()
    {
        var files = new DataObject(DataFormats.FileDrop, new[] { @"C:\a.txt", @"C:\b" });
        Assert.Equal([@"C:\a.txt", @"C:\b"], Assert.IsType<DropContent.Files>(ShelfData.Read(files)).Paths);

        Assert.Equal(new DropContent.Text("hola mundo"), ShelfData.Read(new DataObject(DataFormats.UnicodeText, "hola mundo")));

        Assert.Equal(
            new DropContent.Link("https://example.com/x", null),
            ShelfData.Read(new DataObject(DataFormats.UnicodeText, " https://example.com/x\r\n")));
    }

    [Fact]
    public void El_link_de_un_navegador_usa_el_titulo_de_la_pagina()
    {
        var data = new DataObject();
        data.SetData("UniformResourceLocatorW", new MemoryStream(Encoding.Unicode.GetBytes("https://example.com/\0")));
        data.SetData(VirtualFile.DescriptorFormat, new MemoryStream(VirtualFile.CreateDescriptor("Una página.url")));
        data.SetData(DataFormats.UnicodeText, "https://example.com/");

        Assert.Equal(new DropContent.Link("https://example.com/", "Una página"), ShelfData.Read(data));
    }

    [Fact]
    public void Un_texto_en_blanco_no_se_guarda() =>
        Assert.Null(ShelfData.Read(new DataObject(DataFormats.UnicodeText, " \n ")));

    [Fact]
    public void Un_formato_desconocido_se_rechaza() =>
        Assert.False(ShelfData.CanRead(new DataObject("Formato raro", "x")));

    [Fact]
    public void Lo_que_sale_de_la_isla_no_vuelve_a_entrar()
    {
        DataObject data = ShelfData.Create(new ShelfItem(ShelfItemKind.File, @"C:\a.txt", "a.txt"));

        Assert.Equal([@"C:\a.txt"], (string[])data.GetData(DataFormats.FileDrop));
        Assert.False(ShelfData.CanRead(data));
    }

    [Fact]
    public void Un_link_sale_como_direccion_y_como_texto_pero_no_como_archivo()
    {
        DataObject data = ShelfData.Create(new ShelfItem(ShelfItemKind.Link, "https://example.com/", "Ejemplo"));

        Assert.Equal("https://example.com/", data.GetData(DataFormats.UnicodeText));
        Assert.True(data.GetDataPresent("UniformResourceLocatorW"));
        Assert.Equal("Ejemplo.url", VirtualFile.ReadName(data));
        Assert.False(data.GetDataPresent(DataFormats.FileDrop));
    }

    [Theory]
    [InlineData("https://example.com", true)]
    [InlineData("http://example.com/a?b=c", true)]
    [InlineData("mira https://example.com", false)]
    [InlineData("file:///C:/a.txt", false)]
    [InlineData("javascript:alert(1)", false)]
    [InlineData("hola", false)]
    [InlineData(null, false)]
    public void Distingue_links_de_texto(string? text, bool expected) =>
        Assert.Equal(expected, ShelfData.IsWebLink(text));
}
