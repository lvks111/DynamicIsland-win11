using DynamicIsland.Services;

namespace DynamicIsland.Tests;

public class SourceAppTests
{
    [Fact]
    public void Reconoce_una_app_de_la_tienda()
    {
        SourceApp app = SourceApp.Parse("SpotifyAB.SpotifyMusic_zpdnekdrzrea0!Spotify");

        Assert.Equal("SpotifyAB.SpotifyMusic_zpdnekdrzrea0", app.PackageFamily);
        Assert.Empty(app.ProcessNames);
    }

    [Theory]
    [InlineData("Spotify.exe", "Spotify")]
    [InlineData("Brave", "Brave")]
    [InlineData("MSEdge", "MSEdge")]
    [InlineData("Chrome.UserData.Profile1", "Chrome")]
    [InlineData("com.squirrel.Discord.Discord", "Discord")]
    [InlineData(@"{6D809377-6AF0-444B-8957-A3773F02200E}\VideoLAN\VLC\vlc.exe", "vlc")]
    [InlineData("308046B0AF4A39CB", "firefox")]
    public void Deduce_el_proceso_de_una_app_de_escritorio(string appId, string expected)
    {
        SourceApp app = SourceApp.Parse(appId);

        Assert.Null(app.PackageFamily);
        Assert.Contains(expected, app.ProcessNames);
    }

    [Fact]
    public void Reconoce_sus_propios_procesos()
    {
        using var current = System.Diagnostics.Process.GetCurrentProcess();

        Assert.True(SourceApp.Parse(current.ProcessName + ".exe").Owns(current.Id));
        Assert.False(SourceApp.Parse("otra-app.exe").Owns(current.Id));
        Assert.False(SourceApp.Parse("Otra.App_123!App").Owns(current.Id));
    }
}
