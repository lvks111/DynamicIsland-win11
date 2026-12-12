using DynamicIsland.Activities;
using DynamicIsland.Models;
using DynamicIsland.Services;
using Windows.Devices.Bluetooth;

namespace DynamicIsland.Tests;

public class HeadphonesTests
{
    private readonly FakeSource _source = new();
    private readonly HeadphonesActivity _activity;
    private int _notices;

    public HeadphonesTests()
    {
        _activity = new HeadphonesActivity(_source);
        _activity.Changed += (_, _) => _notices++;
    }

    [Theory]
    [InlineData(100, "#FF30D158")]
    [InlineData(21, "#FF30D158")]
    [InlineData(20, "#FFFFD60A")]
    [InlineData(10, "#FFFFD60A")]
    [InlineData(9, "#FFFF453A")]
    [InlineData(0, "#FFFF453A")]
    public void The_color_depends_on_the_level(int level, string expected) =>
        Assert.Equal(expected, BatteryLevels.GetColor(level).ToString());

    [Theory]
    [InlineData("30 21 20 19 15", "20")]
    [InlineData("30 20 11 10 9 1", "20 10")]
    [InlineData("25 5 4", "5")]
    [InlineData("21 20 21 20 22 19", "20")]
    [InlineData("21 20 80 20", "20 20")]
    [InlineData("11 10 11 10", "10")]
    [InlineData("15 14 12", "")]
    [InlineData("8 7", "")]
    [InlineData("10 60 20", "20")]
    public void Reports_once_per_crossing(string levels, string expectedWarnings)
    {
        var watch = new LowBatteryWatch();

        IEnumerable<string> warnings = levels.Split(' ').Where(level => watch.Update(int.Parse(level)));

        Assert.Equal(expectedWarnings, string.Join(' ', warnings));
    }

    [Fact]
    public void On_connection_notifies_for_four_seconds_without_a_pulse()
    {
        _source.Raise(HeadphonesChange.Connected, 76);

        Assert.Equal(1, _notices);
        Assert.True(_activity.IsActive);
        Assert.Equal(76, _activity.Device?.Battery);
        Assert.Equal(TimeSpan.FromSeconds(4), _activity.Duration);
        Assert.Equal(0, _activity.PulsesOnShow);
    }

    [Fact]
    public void On_disconnection_notifies_for_two_seconds()
    {
        _source.Raise(HeadphonesChange.Connected, 76);
        _source.Raise(HeadphonesChange.Disconnected, 76);

        Assert.Equal(2, _notices);
        Assert.True(_activity.IsDisconnected);
        Assert.Equal(TimeSpan.FromSeconds(2), _activity.Duration);
        Assert.Null(_activity.Current);
    }

    [Fact]
    public void Without_battery_it_still_shows_and_the_level_can_arrive_later()
    {
        _source.Raise(HeadphonesChange.Connected, null);
        Assert.Equal(1, _notices);
        Assert.Null(_activity.Device?.Battery);

        int updates = 0;
        _activity.Updated += (_, _) => updates++;
        _source.Raise(HeadphonesChange.Battery, 15);

        Assert.Equal(15, _activity.Device?.Battery);
        Assert.Equal(1, updates);
        Assert.Equal(1, _notices);
    }

    [Fact]
    public void Those_already_connected_do_not_notify_until_their_battery_is_low()
    {
        _source.Raise(HeadphonesChange.AlreadyConnected, 30);
        Assert.False(_activity.IsActive);
        Assert.Equal(30, _activity.Current?.Battery);

        _source.Raise(HeadphonesChange.Battery, 20);
        _source.Raise(HeadphonesChange.Battery, 19);

        Assert.Equal(1, _notices);
        Assert.Equal(1, _activity.PulsesOnShow);
        Assert.Equal(19, _activity.Device?.Battery);
    }

    [Fact]
    public void Reconnecting_with_low_battery_does_not_notify_twice()
    {
        _source.Raise(HeadphonesChange.Connected, 30);
        _source.Raise(HeadphonesChange.Disconnected, 30);
        _source.Raise(HeadphonesChange.Connected, 15);

        Assert.Equal(3, _notices);
        Assert.Equal(0, _activity.PulsesOnShow);
    }

    [Fact]
    public void Goes_between_the_volume_and_the_music()
    {
        Assert.InRange(_activity.Priority, 101, 999);
    }

    [Theory]
    [InlineData(BluetoothMajorClass.AudioVideo, BluetoothMinorClass.AudioVideoHeadphones, true)]
    [InlineData(BluetoothMajorClass.AudioVideo, BluetoothMinorClass.AudioVideoWearableHeadset, true)]
    [InlineData(BluetoothMajorClass.AudioVideo, BluetoothMinorClass.AudioVideoVideoDisplayAndLoudspeaker, false)]
    [InlineData(BluetoothMajorClass.Peripheral, BluetoothMinorClass.AudioVideoHandsFree, false)]
    [InlineData(BluetoothMajorClass.Phone, BluetoothMinorClass.Uncategorized, false)]
    public void Only_audio_devices_count(BluetoothMajorClass major, BluetoothMinorClass minor, bool expected) =>
        Assert.Equal(expected, BluetoothAudio.IsAudio(major, minor));

    [Theory]
    [InlineData(@"BTHENUM\{0000111E-0000-1000-8000-00805f9b34fb}_VID&00010075_PID&a013\b&1&0&aabbccddeeff_C00000000", "AABBCCDDEEFF")]
    [InlineData(@"BTHENUM\Dev_AABBCCDDEEFF\b&1&0&BluetoothDevice_AABBCCDDEEFF", "AABBCCDDEEFF")]
    [InlineData(@"BTH\MS_BTHBRB\A&19565C58&0&1", null)]
    public void Finds_the_address_in_the_node_id(string id, string? expected) =>
        Assert.Equal(expected, BluetoothAudio.GetAddress(id));

    [Fact]
    public void Stopping_the_source_removes_the_notice()
    {
        _source.Raise(HeadphonesChange.Connected, 80);
        Assert.True(_activity.IsActive);

        _activity.Clear();

        Assert.False(_activity.IsActive);
    }

    private sealed class FakeSource : IHeadphonesSource
    {
        private readonly List<Headphones> _connected = [];

        public IReadOnlyList<Headphones> Connected => _connected;

        public event Action<HeadphonesChange, Headphones>? Changed;

        public void Raise(HeadphonesChange change, int? battery)
        {
            var device = new Headphones("1", "Headphones", battery);
            _connected.Clear();

            if (change != HeadphonesChange.Disconnected)
                _connected.Add(device);

            Changed?.Invoke(change, device);
        }
    }
}
