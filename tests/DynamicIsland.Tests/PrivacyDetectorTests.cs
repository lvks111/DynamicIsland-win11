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
    public void Without_records_nothing_is_in_use()
    {
        PrivacyUsage usage = Detect([], []);

        Assert.Equal(PrivacyUsage.None, usage);
        Assert.False(usage.IsAny);
        Assert.Equal("", usage.Description);
    }

    [Fact]
    public void Apps_that_already_finished_or_never_used_it_do_not_count()
    {
        Assert.Equal(PrivacyUsage.None, Detect([IdleTeams, NeverUsed], [IdleTeams, NeverUsed]));
    }

    [Fact]
    public void Detects_the_microphone()
    {
        PrivacyUsage usage = Detect([IdleTeams, Discord, NeverUsed], []);

        Assert.True(usage.IsMicrophoneInUse);
        Assert.False(usage.IsCameraInUse);
        Assert.Equal("Microphone in use · Discord", usage.Description);
    }

    [Fact]
    public void Detects_the_camera()
    {
        PrivacyUsage usage = Detect([], [Zoom]);

        Assert.False(usage.IsMicrophoneInUse);
        Assert.True(usage.IsCameraInUse);
        Assert.Equal("Camera in use · Zoom", usage.Description);
    }

    [Fact]
    public void The_same_app_with_both_is_named_only_once()
    {
        Assert.Equal("Camera and microphone in use · Zoom", Detect([Zoom], [Zoom]).Description);
    }

    [Fact]
    public void Several_apps_are_all_named()
    {
        Assert.Equal("Microphone in use · Discord, Zoom", Detect([Discord, Zoom], []).Description);
    }

    [Fact]
    public void Without_an_app_name_shows_only_the_device()
    {
        PrivacyUsage usage = PrivacyDetector.Detect([Discord], [], _ => "");

        Assert.Equal("Microphone in use", usage.Description);
    }

    [Fact]
    public void Two_equal_readings_are_equal()
    {
        // This is what keeps a registry notification without real changes from updating the pill.
        Assert.Equal(Detect([Discord], [Zoom]), Detect([Discord], [Zoom]));
    }

    [Fact]
    public void Changes_when_it_stops_being_used()
    {
        Assert.NotEqual(Detect([Discord], []), Detect([Discord with { LastUsedTimeStop = SomeTime }], []));
    }

    [Fact]
    public void Gets_the_executable_path_back()
    {
        Assert.Equal(@"C:\Apps\Discord\Discord.exe", PrivacyDetector.GetExecutablePath(Discord));
    }

    [Theory]
    [InlineData("C:#Apps#Discord#Discord.exe", false, "Discord")]
    [InlineData("Microsoft.WindowsSoundRecorder_8wekyb3d8bbwe", true, "WindowsSoundRecorder")]
    [InlineData("SpotifyAB.SpotifyMusic_zpdnekdrzrea0", true, "SpotifyMusic")]
    public void Deduces_a_name_from_the_subkey(string keyName, bool isPackaged, string expected)
    {
        Assert.Equal(expected, PrivacyDetector.GetFallbackName(new ConsentEntry(keyName, isPackaged, 0)));
    }

    [Fact]
    public void If_the_registry_does_not_record_the_usage_the_recording_processes_count()
    {
        List<ConsentEntry> merged = PrivacyDetector.MergeMicrophone([IdleTeams, NeverUsed], [@"C:\Apps\Recorder.exe"]);

        Assert.Equal("Microphone in use · Recorder", Detect([.. merged], []).Description);
    }

    [Fact]
    public void If_the_registry_records_the_usage_it_is_preferred()
    {
        List<ConsentEntry> merged = PrivacyDetector.MergeMicrophone([Discord], [@"C:\Apps\Discord\other.exe"]);

        Assert.Equal("Microphone in use · Discord", Detect([.. merged], []).Description);
    }

    [Fact]
    public void A_process_without_a_known_path_also_counts()
    {
        List<ConsentEntry> merged = PrivacyDetector.MergeMicrophone([], [""]);

        Assert.Equal("Microphone in use", Detect([.. merged], []).Description);
    }

    private static PrivacyUsage Detect(ConsentEntry[] microphone, ConsentEntry[] camera) =>
        PrivacyDetector.Detect(microphone, camera, PrivacyDetector.GetFallbackName);

    private static ConsentEntry Desktop(string path, long stop) =>
        new(path.Replace('\\', '#'), IsPackaged: false, stop);
}
