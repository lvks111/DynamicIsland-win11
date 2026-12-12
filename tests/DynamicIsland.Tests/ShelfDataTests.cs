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
    public void Reads_files_text_and_links()
    {
        var files = new DataObject(DataFormats.FileDrop, new[] { @"C:\a.txt", @"C:\b" });
        Assert.Equal([@"C:\a.txt", @"C:\b"], Assert.IsType<DropContent.Files>(ShelfData.Read(files)).Paths);

        Assert.Equal(new DropContent.Text("hello world"), ShelfData.Read(new DataObject(DataFormats.UnicodeText, "hello world")));

        Assert.Equal(
            new DropContent.Link("https://example.com/x", null),
            ShelfData.Read(new DataObject(DataFormats.UnicodeText, " https://example.com/x\r\n")));
    }

    [Fact]
    public void The_link_of_a_browser_uses_the_page_title()
    {
        var data = new DataObject();
        data.SetData("UniformResourceLocatorW", new MemoryStream(Encoding.Unicode.GetBytes("https://example.com/\0")));
        data.SetData(VirtualFile.DescriptorFormat, new MemoryStream(VirtualFile.CreateDescriptor("A page.url")));
        data.SetData(DataFormats.UnicodeText, "https://example.com/");

        Assert.Equal(new DropContent.Link("https://example.com/", "A page"), ShelfData.Read(data));
    }

    [Fact]
    public void Blank_text_is_not_stored() =>
        Assert.Null(ShelfData.Read(new DataObject(DataFormats.UnicodeText, " \n ")));

    [Fact]
    public void An_unknown_format_is_rejected() =>
        Assert.False(ShelfData.CanRead(new DataObject("Odd format", "x")));

    [Fact]
    public void What_comes_out_of_the_island_does_not_go_back_in()
    {
        DataObject data = ShelfData.Create(new ShelfItem(ShelfItemKind.File, @"C:\a.txt", "a.txt"));

        Assert.Equal([@"C:\a.txt"], (string[])data.GetData(DataFormats.FileDrop));
        Assert.False(ShelfData.CanRead(data));
    }

    [Fact]
    public void A_link_comes_out_as_an_address_and_as_text_but_not_as_a_file()
    {
        DataObject data = ShelfData.Create(new ShelfItem(ShelfItemKind.Link, "https://example.com/", "Example"));

        Assert.Equal("https://example.com/", data.GetData(DataFormats.UnicodeText));
        Assert.True(data.GetDataPresent("UniformResourceLocatorW"));
        Assert.Equal("Example.url", VirtualFile.ReadName(data));
        Assert.False(data.GetDataPresent(DataFormats.FileDrop));
    }

    [Theory]
    [InlineData("https://example.com", true)]
    [InlineData("http://example.com/a?b=c", true)]
    [InlineData("look https://example.com", false)]
    [InlineData("file:///C:/a.txt", false)]
    [InlineData("javascript:alert(1)", false)]
    [InlineData("hello", false)]
    [InlineData(null, false)]
    public void Tells_links_from_text(string? text, bool expected) =>
        Assert.Equal(expected, ShelfData.IsWebLink(text));
}
