using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using DynamicIsland.Activities;
using DynamicIsland.Models;
using DynamicIsland.Native;
using DynamicIsland.Services;

namespace DynamicIsland.Views;

/// <summary>Miniatura de la bandeja: se abre con un clic y se puede arrastrar a otra app.</summary>
public partial class ShelfItemView : UserControl
{
    private const double MissingOpacity = 0.35;

    private readonly ShelfActivity _shelf;
    private Point? _pressedAt;
    private bool _isMissing;

    // Durante un arrastre: si se presionó Shift, y si hay que reiniciarlo porque eso cambió.
    private bool _isShiftDown;
    private bool _restartsDrag;

    public ShelfItemView(ShelfActivity shelf, ShelfItem item)
    {
        InitializeComponent();

        _shelf = shelf;
        Item = item;
        Caption.Text = item.Name;
        Icon.Text = item.Kind == ShelfItemKind.Link ? Glyphs.Link : Glyphs.Document;
    }

    public ShelfItem Item { get; }

    /// <summary>Comprueba si el archivo sigue ahí y carga su miniatura, sin trabar la interfaz.</summary>
    public async void Refresh()
    {
        if (Item.Kind == ShelfItemKind.Link)
            return;

        bool needsThumbnail = Thumbnail.Background is null;

        // Al doble: las miniaturas que no son cuadradas se recortan, y así no pierden nitidez.
        int pixelSize = (int)(IslandMetrics.ShelfThumbnailSize * 2 * VisualTreeHelper.GetDpi(this).DpiScaleX);

        (bool exists, BitmapSource? image) = await Task.Run(() =>
        {
            bool exists = Shelf.Exists(Item);
            return (exists, exists && needsThumbnail ? ShellThumbnail.Load(Item.Value, pixelSize) : null);
        });

        SetMissing(!exists);

        if (image is null)
            return;

        var brush = new ImageBrush(image) { Stretch = Stretch.UniformToFill };
        RenderOptions.SetBitmapScalingMode(brush, BitmapScalingMode.HighQuality);
        Thumbnail.Background = brush;
        Placeholder.Visibility = Visibility.Collapsed;
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        _pressedAt = e.GetPosition(this);
        CaptureMouse();
        e.Handled = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        if (_pressedAt is not { } start || _isMissing)
            return;

        Vector distance = e.GetPosition(this) - start;

        if (Math.Abs(distance.X) < SystemParameters.MinimumHorizontalDragDistance
            && Math.Abs(distance.Y) < SystemParameters.MinimumVerticalDragDistance)
            return;

        _pressedAt = null;
        ReleaseMouseCapture();
        DragOut();
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        bool isClick = _pressedAt is not null && new Rect(RenderSize).Contains(e.GetPosition(this));
        _pressedAt = null;
        ReleaseMouseCapture();
        e.Handled = true;

        if (!isClick)
            return;

        if (_isMissing)
            _shelf.Remove(Item);
        else
            ShelfActivity.Open(Item);
    }

    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);
        _pressedAt = null;
    }

    protected override void OnMouseRightButtonUp(MouseButtonEventArgs e)
    {
        // Aquí el clic derecho es de la miniatura: no abre el lanzador.
        e.Handled = true;

        var menu = new IslandMenu();

        if (Item.Kind != ShelfItemKind.Link && !_isMissing)
            menu.Add("Mostrar en carpeta", () => ShelfActivity.ShowInFolder(Item));

        menu.Add("Quitar", () => _shelf.Remove(Item));
        menu.Closed += (_, _) => _shelf.KeepsExpanded = false;

        _shelf.KeepsExpanded = true;
        menu.IsOpen = true;
    }

    private void DragOut()
    {
        DragDropEffects effect;
        _isShiftDown = false;

        try
        {
            DataObject data = ShelfData.Create(Item);

            do
            {
                _restartsDrag = false;

                // No vuelve hasta que se suelta o se cancela.
                effect = DragDrop.DoDragDrop(this, data, DragOutRules.GetAllowedEffects(Item.Kind, _isShiftDown));
            }
            while (_restartsDrag);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or COMException)
        {
            Debug.WriteLine($"No se pudo arrastrar: {ex.Message}");
            Refresh();
            return;
        }

        _shelf.OnDraggedOut(Item, effect);
    }

    /// <summary>
    /// Los efectos permitidos quedan fijos al empezar. Para que Shift valga en cualquier momento,
    /// se cancela el arrastre y se sigue con otro igual, sin que se note.
    /// </summary>
    protected override void OnQueryContinueDrag(QueryContinueDragEventArgs e)
    {
        base.OnQueryContinueDrag(e);

        bool isShiftDown = e.KeyStates.HasFlag(DragDropKeyStates.ShiftKey);
        bool isDragging = e.KeyStates.HasFlag(DragDropKeyStates.LeftMouseButton) && !e.EscapePressed;

        if (!isDragging || isShiftDown == _isShiftDown)
            return;

        _isShiftDown = isShiftDown;
        _restartsDrag = true;
        e.Action = DragAction.Cancel;
        e.Handled = true;
    }

    private void SetMissing(bool isMissing)
    {
        _isMissing = isMissing;
        Picture.Opacity = isMissing ? MissingOpacity : 1;
        Caption.Opacity = isMissing ? MissingOpacity : 1;
        Warning.Visibility = isMissing ? Visibility.Visible : Visibility.Collapsed;
    }
}
