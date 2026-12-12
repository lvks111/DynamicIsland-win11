using DynamicIsland.Models;
using DynamicIsland.Services;

namespace DynamicIsland.Tests;

public class AppleProximityTests
{
    // After the first 11 bytes, everything is encrypted and isn't used.
    private const string Encrypted = "00000000000000000000000000000000";

    private const ulong Mine = 1;
    private const ulong Other = 2;

    private readonly AppleProximityTracker _tracker = new();

    [Fact]
    public void Reads_a_real_advertisement_with_both_charging_in_the_open_case()
    {
        AppleProximity? proximity = Parse("07190124203599B85200");

        Assert.Equal(new AirPodsBattery(new(90, true), new(90, true), new(80, false), IsCaseOpen: true), proximity?.Battery);
    }

    [Fact]
    public void Reads_a_real_advertisement_with_both_worn_and_the_case_far_away()
    {
        AppleProximity? proximity = Parse("07190124200BAA8F120005");

        Assert.Equal((ushort?)0x2024, proximity?.Model);
        Assert.Equal(new AirPodsBattery(new(100, false), new(100, false), Case: null, IsCaseOpen: null), proximity?.Battery);
    }

    [Theory]
    [InlineData("0719010E202B98F6000005", 80, 90)]
    [InlineData("0719010E200B98F6000005", 90, 80)]
    public void Depending_on_who_broadcasts_the_left_one_goes_first_or_second(string hex, int left, int right)
    {
        AirPodsBattery? battery = Parse(hex)?.Battery;

        Assert.Equal(left, battery?.Left?.Level);
        Assert.Equal(right, battery?.Right?.Level);
        Assert.Equal(Math.Min(left, right), battery?.Lowest);
    }

    [Theory]
    [InlineData("2B", "16", true, false, false)]
    [InlineData("0B", "16", false, true, false)]
    [InlineData("2B", "26", false, true, false)]
    [InlineData("2B", "46", false, false, true)]
    [InlineData("2B", "76", true, true, true)]
    [InlineData("2B", "86", false, false, false)]
    public void Tells_that_it_is_charging(string status, string box, bool left, bool right, bool inCase)
    {
        AirPodsBattery? battery = Parse($"0719010E20{status}98{box}000005")?.Battery;

        Assert.Equal(left, battery?.Left?.IsCharging);
        Assert.Equal(right, battery?.Right?.IsCharging);
        Assert.Equal(new BatteryPart(60, inCase), battery?.Case);
    }

    [Theory]
    [InlineData("06", "31", true)]
    [InlineData("06", "39", false)]
    [InlineData("0F", "31", null)]
    public void Knows_whether_the_case_is_open_only_if_it_is_in_sight(string box, string lid, bool? expected) =>
        Assert.Equal(expected, Parse($"0719010E202B98{box}{lid}0005")?.Battery.IsCaseOpen);

    [Fact]
    public void With_a_single_earbud_that_one_counts()
    {
        AirPodsBattery? battery = Parse("0719010E202BF70F000005")?.Battery;

        Assert.Equal(70, battery?.Left?.Level);
        Assert.Null(battery?.Right);
        Assert.Equal(70, battery?.Lowest);
    }

    [Theory]
    [InlineData("0719010E202BFF0F000005")]
    [InlineData("0719010E202BBC0F000005")]
    public void A_level_out_of_range_is_unknown(string hex) =>
        Assert.Null(Parse(hex)?.Battery.Lowest);

    [Theory]
    [InlineData("")]
    [InlineData("0719010E20")]
    [InlineData("1005031C2B4F6A0000000000")]
    [InlineData("0719000E202B98F6000005")]
    public void Ignores_what_is_not_a_battery_advertisement(string hex) =>
        Assert.Null(AppleProximity.Parse(Convert.FromHexString(hex)));

    [Theory]
    [InlineData(@"BTHENUM\{0000111e-0000-1000-8000-00805f9b34fb}_VID&0001004c_PID&2024\b&1&0&AABBCCDDEEFF_C00000000", 0x2024)]
    [InlineData(@"BTHENUM\{00001124-0000-1000-8000-00805f9b34fb}_VID&0002054c_PID&05c4\b&1&0&AABBCCDDEEFF_C00000000", null)]
    public void The_model_comes_from_the_node_only_if_it_is_from_apple(string id, int? expected) =>
        Assert.Equal((ushort?)expected, BluetoothAudio.GetAppleModel(id));

    [Theory]
    [InlineData("Ana's AirPods Pro  - Find My", "Ana's AirPods Pro")]
    [InlineData("Galaxy Buds", "Galaxy Buds")]
    public void The_name_does_not_show_find_my(string name, string expected) =>
        Assert.Equal(expected, BluetoothAudio.CleanName(name));

    [Fact]
    public void Ignores_someone_elses_airpods()
    {
        Assert.True(Hear(Mine, -50, 0));
        Assert.False(Hear(Other, -70, 1));
        Assert.True(Hear(Mine, -62, 2));
        Assert.False(Hear(Other, -60, 3));
    }

    [Fact]
    public void If_it_hears_someone_elses_first_the_closest_ones_replace_them()
    {
        Assert.True(Hear(Other, -72, 0));
        Assert.True(Hear(Mine, -50, 1));
        Assert.False(Hear(Other, -72, 2));
    }

    [Fact]
    public void When_the_address_changes_recognizes_them_once_the_previous_one_goes_silent()
    {
        const ulong renewed = 3;

        Assert.True(Hear(Mine, -50, 0));
        Assert.False(Hear(renewed, -52, 2));
        Assert.True(Hear(renewed, -52, 31));
    }

    private bool Hear(ulong address, double signal, double seconds) =>
        _tracker.IsOwn(address, signal, TimeSpan.FromSeconds(seconds));

    private static AppleProximity? Parse(string hex) => AppleProximity.Parse(Convert.FromHexString(hex + Encrypted));
}
