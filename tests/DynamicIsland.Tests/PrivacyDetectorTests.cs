using DynamicIsland.Services;

namespace DynamicIsland.Tests;

public class PrivacyDetectorTests
{
    private const long SomeTime = 133_000_000_000_000_000;

    private static readonly ConsentEntry Discord = Desktop(@"C:\Apps\Discord\Discord.exe", stop: 0);
    private static readonly ConsentEntry Zoom = Desktop(@"C:\Apps\Zoom\Zoom.exe", stop: 0);
    private static readonly ConsentEntry IdleTeams = Desktop(@"C:\Apps\Teams.exe", stop: SomeTime);
    private static readonly ConsentEntry NeverUsed = new("Microsoft.ScreenSketch_8wekyb3d8bbwe", IsPackaged: true, null);

    [Fact]
    public void Sin_registros_no_hay_nada_en_uso()
    {
        PrivacyUsage usage = Detect([], []);

        Assert.Equal(PrivacyUsage.None, usage);
        Assert.False(usage.IsAny);
        Assert.Equal("", usage.Description);
    }

    [Fact]
    public void Las_apps_que_ya_terminaron_o_nunca_lo_usaron_no_cuentan()
    {
        Assert.Equal(PrivacyUsage.None, Detect([IdleTeams, NeverUsed], [IdleTeams, NeverUsed]));
    }

    [Fact]
    public void Detecta_el_microfono()
    {
        PrivacyUsage usage = Detect([IdleTeams, Discord, NeverUsed], []);

        Assert.True(usage.IsMicrophoneInUse);
        Assert.False(usage.IsCameraInUse);
        Assert.Equal("Micrófono en uso · Discord", usage.Description);
    }

    [Fact]
    public void Detecta_la_camara()
    {
        PrivacyUsage usage = Detect([], [Zoom]);

        Assert.False(usage.IsMicrophoneInUse);
        Assert.True(usage.IsCameraInUse);
        Assert.Equal("Cámara en uso · Zoom", usage.Description);
    }

    [Fact]
    public void La_misma_app_con_ambos_se_nombra_una_sola_vez()
    {
        Assert.Equal("Cámara y micrófono en uso · Zoom", Detect([Zoom], [Zoom]).Description);
    }

    [Fact]
    public void Varias_apps_se_nombran_todas()
    {
        Assert.Equal("Micrófono en uso · Discord, Zoom", Detect([Discord, Zoom], []).Description);
    }

    [Fact]
    public void Sin_nombre_de_app_muestra_solo_el_dispositivo()
    {
        PrivacyUsage usage = PrivacyDetector.Detect([Discord], [], _ => "");

        Assert.Equal("Micrófono en uso", usage.Description);
    }

    [Fact]
    public void Dos_lecturas_iguales_son_iguales()
    {
        // De esto depende que un aviso del registro sin cambios reales no actualice la píldora.
        Assert.Equal(Detect([Discord], [Zoom]), Detect([Discord], [Zoom]));
    }

    [Fact]
    public void Al_dejar_de_usarlo_cambia()
    {
        Assert.NotEqual(Detect([Discord], []), Detect([Discord with { LastUsedTimeStop = SomeTime }], []));
    }

    [Fact]
    public void Recupera_la_ruta_del_ejecutable()
    {
        Assert.Equal(@"C:\Apps\Discord\Discord.exe", PrivacyDetector.GetExecutablePath(Discord));
    }

    [Theory]
    [InlineData("C:#Apps#Discord#Discord.exe", false, "Discord")]
    [InlineData("Microsoft.WindowsSoundRecorder_8wekyb3d8bbwe", true, "WindowsSoundRecorder")]
    [InlineData("SpotifyAB.SpotifyMusic_zpdnekdrzrea0", true, "SpotifyMusic")]
    public void Deduce_un_nombre_de_la_subclave(string keyName, bool isPackaged, string expected)
    {
        Assert.Equal(expected, PrivacyDetector.GetFallbackName(new ConsentEntry(keyName, isPackaged, 0)));
    }

    [Fact]
    public void Si_el_registro_no_anota_el_uso_valen_los_procesos_que_graban()
    {
        List<ConsentEntry> merged = PrivacyDetector.MergeMicrophone([IdleTeams, NeverUsed], [@"C:\Apps\Grabadora.exe"]);

        Assert.Equal("Micrófono en uso · Grabadora", Detect([.. merged], []).Description);
    }

    [Fact]
    public void Si_el_registro_anota_el_uso_se_prefiere()
    {
        List<ConsentEntry> merged = PrivacyDetector.MergeMicrophone([Discord], [@"C:\Apps\Discord\otro.exe"]);

        Assert.Equal("Micrófono en uso · Discord", Detect([.. merged], []).Description);
    }

    [Fact]
    public void Un_proceso_sin_ruta_conocida_tambien_cuenta()
    {
        List<ConsentEntry> merged = PrivacyDetector.MergeMicrophone([], [""]);

        Assert.Equal("Micrófono en uso", Detect([.. merged], []).Description);
    }

    private static PrivacyUsage Detect(ConsentEntry[] microphone, ConsentEntry[] camera) =>
        PrivacyDetector.Detect(microphone, camera, PrivacyDetector.GetFallbackName);

    private static ConsentEntry Desktop(string path, long stop) =>
        new(path.Replace('\\', '#'), IsPackaged: false, stop);
}
