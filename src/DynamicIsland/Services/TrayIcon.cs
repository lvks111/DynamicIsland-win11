using System.Drawing;
using System.Windows;
using System.Windows.Controls;
using DynamicIsland.Native;
using H.NotifyIcon;

namespace DynamicIsland.Services;

/// <summary>Ícono de la bandeja del sistema.</summary>
public sealed class TrayIcon : IDisposable
{
    private static readonly Uri IconUri = new("pack://application:,,,/DynamicIsland;component/Assets/DynamicIsland.ico");

    private readonly TaskbarIcon _icon;

    public TrayIcon(ContextMenu menu)
    {
        _icon = new TaskbarIcon
        {
            Icon = LoadIcon(),
            ToolTipText = "DynamicIsland",
            ContextMenu = menu,
        };

        // El modo de eficiencia de Windows ralentizaría las animaciones.
        _icon.ForceCreate(enablesEfficiencyMode: false);
    }

    public void Dispose() => _icon.Dispose();

    private static Icon LoadIcon()
    {
        using var stream = Application.GetResourceStream(IconUri).Stream;
        int size = Win32.GetSystemMetrics(Win32.SM_CXSMICON);
        return new Icon(stream, size, size);
    }
}
