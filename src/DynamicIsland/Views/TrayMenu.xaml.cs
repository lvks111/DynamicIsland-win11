using System.Windows;
using System.Windows.Controls;
using DynamicIsland.Services;

namespace DynamicIsland.Views;

/// <summary>Menú de la bandeja del sistema.</summary>
public partial class TrayMenu : ContextMenu
{
    private readonly SettingsService _settings;

    public TrayMenu(SettingsService settings)
    {
        InitializeComponent();

        _settings = settings;
        StartupItem.IsChecked = settings.Current.StartWithWindows;
    }

    /// <summary>Agrega una opción con check antes de "Salir".</summary>
    public void AddToggle(string header, Action<bool> onToggled)
    {
        var item = new MenuItem { Header = header, IsCheckable = true };
        item.Click += (_, _) => onToggled(item.IsChecked);
        Items.Insert(Items.Count - 1, item);
    }

    private void StartupItem_Click(object sender, RoutedEventArgs e)
    {
        bool enabled = StartupItem.IsChecked;

        if (!WindowsStartup.TrySetEnabled(enabled))
        {
            StartupItem.IsChecked = !enabled;
            return;
        }

        _settings.Current.StartWithWindows = enabled;
        _settings.Save();
    }

    private void ExitItem_Click(object sender, RoutedEventArgs e) => Application.Current.Shutdown();
}
