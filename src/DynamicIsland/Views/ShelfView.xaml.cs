using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using DynamicIsland.Activities;
using DynamicIsland.Animation;
using DynamicIsland.Models;

namespace DynamicIsland.Views;

/// <summary>Fila de miniaturas de la bandeja. Si no caben, se desplaza con la rueda.</summary>
public partial class ShelfView : UserControl, IIslandView
{
    private const double WheelNotch = 120;

    private readonly ShelfActivity _shelf;
    private readonly Spring _offset = new(0, response: 0.3, dampingRatio: 1);
    private readonly SpringRunner _runner;
    private bool _isShown;

    public ShelfView(ShelfActivity shelf)
    {
        InitializeComponent();

        _runner = new SpringRunner(() => RowOffset.X = _offset.Value, _offset);
        _shelf = shelf;
        _shelf.Changed += (_, _) => UpdateItems();
    }

    public bool IsShown
    {
        set
        {
            if (value == _isShown)
                return;

            _isShown = value;
            UpdateItems();

            if (!_isShown)
                return;

            // Pudieron mover o borrar archivos mientras no se veía.
            foreach (ShelfItemView view in Row.Children)
                view.Refresh();
        }
    }

    private void UpdateItems()
    {
        // Al vaciarse, conserva las miniaturas mientras se desvanece.
        if (!_isShown || !_shelf.IsActive)
            return;

        // Se reutilizan las vistas para no volver a generar las miniaturas.
        Dictionary<ShelfItem, ShelfItemView> existing = Row.Children.Cast<ShelfItemView>().ToDictionary(view => view.Item);

        for (int i = 0; i < _shelf.Items.Count; i++)
        {
            ShelfItem item = _shelf.Items[i];

            if (existing.Remove(item, out ShelfItemView? view))
                continue;

            view = new ShelfItemView(_shelf, item);
            view.Refresh();
            Row.Children.Insert(i, view);
        }

        foreach (ShelfItemView removed in existing.Values)
            Row.Children.Remove(removed);

        ScrollTo(_offset.Target);
    }

    private void OnMouseWheel(object sender, MouseWheelEventArgs e)
    {
        // Aquí la rueda desplaza la fila, no cambia el volumen, aunque todo quepa.
        e.Handled = true;
        ScrollTo(_offset.Target + e.Delta / WheelNotch * IslandMetrics.ShelfItemWidth);
    }

    private void Viewport_SizeChanged(object sender, SizeChangedEventArgs e) => ScrollTo(_offset.Target);

    private void ScrollTo(double offset)
    {
        double overflow = Math.Max(0, _shelf.Items.Count * IslandMetrics.ShelfItemWidth - Viewport.ActualWidth);
        offset = Math.Clamp(offset, -overflow, 0);

        if (offset == _offset.Target)
            return;

        _offset.Target = offset;
        _runner.Start();
    }

    private void ClearButton_Click(object sender, RoutedEventArgs e) => _shelf.Clear();
}
