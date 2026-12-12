using System.Windows;
using System.Windows.Controls;
using DynamicIsland.Activities;

namespace DynamicIsland.Views;

/// <summary>How many items are on the shelf. The icon doesn't fit in the bubble: just the number goes there.</summary>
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
        // When cleared, it keeps the last number while it fades out.
        if (_shelf.IsActive)
            Count.Text = _shelf.Items.Count.ToString();
    }
}
