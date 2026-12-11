using System.Windows;
using System.Windows.Controls;
using DynamicIsland.Activities;

namespace DynamicIsland.Views;

/// <summary>Cuántos elementos hay en la bandeja. En la burbuja no cabe el ícono: va solo el número.</summary>
public partial class ShelfCompactView : UserControl
{
    private readonly ShelfActivity _shelf;

    public ShelfCompactView(ShelfActivity shelf, bool isBubble)
    {
        InitializeComponent();

        if (isBubble)
        {
            Tray.Visibility = Visibility.Collapsed;
            Row.Margin = new Thickness();
            Row.HorizontalAlignment = HorizontalAlignment.Center;
        }

        _shelf = shelf;
        _shelf.Changed += (_, _) => Update();
        Update();
    }

    private void Update()
    {
        // Al vaciarse, conserva el último número mientras se desvanece.
        if (_shelf.IsActive)
            Count.Text = _shelf.Items.Count.ToString();
    }
}
