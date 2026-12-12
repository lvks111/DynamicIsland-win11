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
    public void El_color_depende_del_nivel(int level, string expected) =>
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
    public void Avisa_una_sola_vez_por_cruce(string levels, string expectedWarnings)
    {
        var watch = new LowBatteryWatch();

        IEnumerable<string> warnings = levels.Split(' ').Where(level => watch.Update(int.Parse(level)));

        Assert.Equal(expectedWarnings, string.Join(' ', warnings));
    }

    [Fact]
    public void Al_conectar_avisa_cuatro_segundos_sin_pulso()
    {
        _source.Raise(HeadphonesChange.Connected, 76);

        Assert.Equal(1, _notices);
        Assert.True(_activity.IsActive);
        Assert.Equal(76, _activity.Device?.Battery);
        Assert.Equal(TimeSpan.FromSeconds(4), _activity.Duration);
        Assert.Equal(0, _activity.PulsesOnShow);
    }

    [Fact]
    public void Al_desconectar_avisa_dos_segundos()
    {
        _source.Raise(HeadphonesChange.Connected, 76);
        _source.Raise(HeadphonesChange.Disconnected, 76);

        Assert.Equal(2, _notices);
        Assert.True(_activity.IsDisconnected);
        Assert.Equal(TimeSpan.FromSeconds(2), _activity.Duration);
        Assert.Null(_activity.Current);
    }

    [Fact]
    public void Sin_bateria_igual_se_muestra_y_el_nivel_puede_llegar_despues()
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
    public void Los_que_ya_estaban_conectados_no_avisan_hasta_quedar_con_poca_bateria()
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
    public void Al_reconectar_con_poca_bateria_no_avisa_dos_veces()
    {
        _source.Raise(HeadphonesChange.Connected, 30);
        _source.Raise(HeadphonesChange.Disconnected, 30);
        _source.Raise(HeadphonesChange.Connected, 15);

        Assert.Equal(3, _notices);
        Assert.Equal(0, _activity.PulsesOnShow);
    }

    [Fact]
    public void Va_entre_el_volumen_y_la_musica()
    {
        Assert.InRange(_activity.Priority, 101, 999);
    }

    [Theory]
    [InlineData(BluetoothMajorClass.AudioVideo, BluetoothMinorClass.AudioVideoHeadphones, true)]
    [InlineData(BluetoothMajorClass.AudioVideo, BluetoothMinorClass.AudioVideoWearableHeadset, true)]
    [InlineData(BluetoothMajorClass.AudioVideo, BluetoothMinorClass.AudioVideoVideoDisplayAndLoudspeaker, false)]
    [InlineData(BluetoothMajorClass.Peripheral, BluetoothMinorClass.AudioVideoHandsFree, false)]
    [InlineData(BluetoothMajorClass.Phone, BluetoothMinorClass.Uncategorized, false)]
    public void Solo_cuentan_los_dispositivos_de_audio(BluetoothMajorClass major, BluetoothMinorClass minor, bool expected) =>
        Assert.Equal(expected, BluetoothAudio.IsAudio(major, minor));

    [Theory]
    [InlineData(@"BTHENUM\{0000111E-0000-1000-8000-00805f9b34fb}_VID&00010075_PID&a013\b&1&0&aabbccddeeff_C00000000", "AABBCCDDEEFF")]
    [InlineData(@"BTHENUM\Dev_AABBCCDDEEFF\b&1&0&BluetoothDevice_AABBCCDDEEFF", "AABBCCDDEEFF")]
    [InlineData(@"BTH\MS_BTHBRB\A&19565C58&0&1", null)]
    public void Encuentra_la_direccion_en_el_id_del_nodo(string id, string? expected) =>
        Assert.Equal(expected, BluetoothAudio.GetAddress(id));

    [Fact]
    public void Al_detener_la_fuente_se_quita_el_aviso()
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
            var device = new Headphones("1", "Audífonos", battery);
            _connected.Clear();

            if (change != HeadphonesChange.Disconnected)
                _connected.Add(device);

            Changed?.Invoke(change, device);
        }
    }
}
