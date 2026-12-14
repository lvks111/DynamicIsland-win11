using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using DynamicIsland.Activities;
using DynamicIsland.Services;

namespace DynamicIsland.Views;

/// <summary>The buttons of the control center, and the pages some of them open in the same panel.</summary>
public sealed class ControlCenterView : Grid, IIslandView
{
    private const int WheelNotch = 120;
    private const int MinMinutes = 1;
    private const int MaxMinutes = 180;
    private const double CellWidth = 86;

    private static readonly Brush OffFill = Frozen(Color.FromRgb(0x2C, 0x2C, 0x2E));
    private static readonly Brush CaptionBrush = Frozen(Color.FromRgb(0x8E, 0x8E, 0x93));
    private static readonly Brush Accent = Frozen(Color.FromRgb(0xFF, 0x9F, 0x0A));

    private readonly ControlCenterActivity _activity;
    private readonly ResourceDictionary _styles = new() { Source = new Uri("/DynamicIsland;component/Views/ControlStyles.xaml", UriKind.Relative) };
    private readonly WrapPanel _grid = new() { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    private readonly Dictionary<ControlCenterButton, ControlCell> _cells = [];
    private readonly Dictionary<ControlCenterPage, FrameworkElement> _pages = [];
    private readonly StackPanel _outputList = new();
    private readonly SpringButton _customButton;
    private int _customMinutes = 15;
    private int _pendingWheel;
    private ControlCenterPage _shownPage = ControlCenterPage.Buttons;
    private bool _isShown;

    public ControlCenterView(ControlCenterActivity activity)
    {
        _activity = activity;
        Resources.MergedDictionaries.Add(_styles);

        // Transparent and not null: the wheel works on the whole panel.
        Background = Brushes.Transparent;
        MouseWheel += OnMouseWheel;

        _customButton = new SpringButton
        {
            Style = (Style)_styles["SmallRoundButton"],
            Background = Accent,
            Foreground = Brushes.Black,
            Content = _customMinutes,
        };
        _customButton.Click += (_, _) => _activity.StartTimer(_customMinutes);

        AddPage(ControlCenterPage.Buttons, _grid);
        AddPage(ControlCenterPage.Timer, CreateTimerPage());
        AddPage(ControlCenterPage.Outputs, CreateOutputsPage());
        AddPage(ControlCenterPage.KeepAwake, CreateKeepAwakePage());

        _activity.Updated += (_, _) => Refresh();
        Localizer.Current.PropertyChanged += (_, _) => Refresh();
        Refresh();
    }

    public bool IsShown
    {
        set
        {
            _isShown = value;

            if (value)
                Refresh();
        }
    }

    private void AddPage(ControlCenterPage page, FrameworkElement content)
    {
        content.Opacity = page == ControlCenterPage.Buttons ? 1 : 0;
        content.IsHitTestVisible = page == ControlCenterPage.Buttons;
        _pages[page] = content;
        Children.Add(content);
    }

    private void Refresh()
    {
        RebuildGrid();

        foreach ((ControlCenterButton button, ControlCell cell) in _cells)
            cell.Update(_activity.IsOn(button), _activity.Caption(button));

        if (_activity.Page == ControlCenterPage.Outputs)
            FillOutputs();

        if (_activity.Page != _shownPage)
        {
            // Without fading while it isn't visible: it opens on the right page right away.
            TimeSpan fade = _isShown ? IslandMetrics.CrossfadeDuration : TimeSpan.Zero;
            Fade(_pages[_shownPage], false, fade);
            Fade(_pages[_activity.Page], true, fade);
            _shownPage = _activity.Page;
        }
    }

    private static void Fade(FrameworkElement page, bool isVisible, TimeSpan duration)
    {
        page.IsHitTestVisible = isVisible;
        page.BeginAnimation(OpacityProperty, new DoubleAnimation(isVisible ? 1 : 0, duration));
    }

    private void RebuildGrid()
    {
        if (_grid.Children.Count == _activity.Buttons.Count
            && _activity.Buttons.Select((button, i) => _grid.Children[i] == _cells.GetValueOrDefault(button)).All(same => same))
            return;

        _grid.Children.Clear();
        _grid.Width = CellWidth * Math.Min(ControlCenterActivity.ButtonsPerRow, Math.Max(1, _activity.Buttons.Count));

        foreach (ControlCenterButton button in _activity.Buttons)
        {
            if (!_cells.TryGetValue(button, out ControlCell? cell))
                _cells[button] = cell = new ControlCell(this, button);

            _grid.Children.Add(cell);
        }
    }

    private FrameworkElement CreateTimerPage()
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };

        foreach (int minutes in new[] { 1, 5, 10, 25 })
        {
            var button = new SpringButton { Style = (Style)_styles["SmallRoundButton"], Content = minutes };
            button.Click += (_, _) => _activity.StartTimer(minutes);
            row.Children.Add(Captioned(button, Localizer.Current.Get("Minute"), 50));
        }

        row.Children.Add(Captioned(_customButton, Localizer.Current.Get("ScrollToSet"), 62));
        return WithBack(row, "Timer");
    }

    private FrameworkElement CreateOutputsPage()
    {
        var scroller = new ScrollViewer
        {
            Content = _outputList,
            VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
            Focusable = false,
            MaxHeight = IslandMetrics.ControlCenter.Height - 60,
            Width = 300,
        };

        // Here the wheel scrolls the list, not the volume.
        scroller.PreviewMouseWheel += (_, e) => e.Handled = true;
        scroller.MouseWheel += (_, e) =>
        {
            scroller.ScrollToVerticalOffset(scroller.VerticalOffset - e.Delta / 3.0);
            e.Handled = true;
        };

        return WithBack(scroller, "AudioOutput");
    }

    private void FillOutputs()
    {
        _outputList.Children.Clear();

        foreach (AudioOutput output in _activity.Outputs)
        {
            var row = new Button
            {
                Focusable = false,
                Cursor = Cursors.Hand,
                Template = RowTemplate(),
                Content = new DockPanel
                {
                    Children =
                    {
                        Glyph(output.Kind switch
                        {
                            AudioOutputKind.Headphones => "\uE7F6",
                            AudioOutputKind.Display => "\uE7F4",
                            _ => "\uE7F5",
                        }, 14, output.IsDefault ? Brushes.White : CaptionBrush),
                        new TextBlock
                        {
                            Text = output.Name,
                            FontSize = 12,
                            Margin = new Thickness(10, 0, 0, 0),
                            Foreground = output.IsDefault ? Brushes.White : CaptionBrush,
                            FontWeight = output.IsDefault ? FontWeights.SemiBold : FontWeights.Normal,
                            TextTrimming = TextTrimming.CharacterEllipsis,
                            VerticalAlignment = VerticalAlignment.Center,
                        },
                    },
                },
            };
            AutomationPropertiesHelper.SetName(row, output.Name);

            if (output.IsDefault)
            {
                var check = Glyph("\uE73E", 12, Brushes.White);
                DockPanel.SetDock(check, Dock.Right);
                ((DockPanel)row.Content).Children.Insert(0, check);
            }

            row.Click += (_, _) => _activity.ChooseOutput(output);
            _outputList.Children.Add(row);
        }

        if (_activity.Outputs.Count == 0)
            _outputList.Children.Add(new TextBlock { Text = Localizer.Current.Get("NoOutputs"), Foreground = CaptionBrush, FontSize = 12, HorizontalAlignment = HorizontalAlignment.Center });
    }

    private FrameworkElement CreateKeepAwakePage()
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };

        foreach (TimeSpan duration in KeepAwake.Durations)
        {
            var button = new SpringButton { Style = (Style)_styles["SmallRoundButton"], Content = (int)duration.TotalHours };
            button.Click += (_, _) => _activity.KeepAwakeFor(duration);
            row.Children.Add(Captioned(button, Localizer.Current.Get("HourShort"), 56));
        }

        var always = new SpringButton { Style = (Style)_styles["SmallRoundButton"], Background = Accent, Foreground = Brushes.Black, Content = "\u221E" };
        always.Click += (_, _) => _activity.KeepAwakeFor(null);
        row.Children.Add(Captioned(always, Localizer.Current.Get("KeepAwakeIndefinite"), 76));

        return WithBack(row, "KeepAwake");
    }

    /// <summary>A page with its title and a button to go back to the grid.</summary>
    private Grid WithBack(FrameworkElement content, string titleKey)
    {
        var back = new SpringButton
        {
            Style = (Style)_styles["SmallRoundButton"],
            Content = Glyph("\uE72B", 12, Brushes.White),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(18, 14, 0, 0),
        };
        AutomationPropertiesHelper.SetName(back, Localizer.Current.Get("Back"));
        back.Click += (_, _) => _activity.ShowPage(ControlCenterPage.Buttons);

        var title = new TextBlock
        {
            Text = Localizer.Current.Get(titleKey),
            FontSize = 13,
            FontWeight = FontWeights.SemiBold,
            Foreground = Brushes.White,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0, 19, 0, 0),
        };
        content.VerticalAlignment = VerticalAlignment.Center;
        content.Margin = new Thickness(0, 34, 0, 8);

        return new Grid { Children = { title, back, content } };
    }

    private void OnMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (_activity.Page != ControlCenterPage.Timer)
            return;

        // Here the wheel adjusts the minutes, not the volume.
        e.Handled = true;

        _pendingWheel += e.Delta;
        int notches = _pendingWheel / WheelNotch;
        _pendingWheel -= notches * WheelNotch;

        _customMinutes = Math.Clamp(_customMinutes + notches, MinMinutes, MaxMinutes);
        _customButton.Content = _customMinutes;
    }

    private static StackPanel Captioned(FrameworkElement control, string caption, double width) => new()
    {
        Width = width,
        Children =
        {
            control,
            new TextBlock { Text = caption, FontSize = 10, Foreground = CaptionBrush, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 2, 0, 0) },
        },
    };

    private static TextBlock Glyph(string glyph, double size, Brush brush) => new()
    {
        Text = glyph,
        FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"),
        FontSize = size,
        Foreground = brush,
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center,
    };

    private static ControlTemplate RowTemplate()
    {
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));
        border.SetValue(Border.PaddingProperty, new Thickness(10, 6, 10, 6));
        border.SetValue(Border.BackgroundProperty, Brushes.Transparent);
        border.AppendChild(new FrameworkElementFactory(typeof(ContentPresenter)));

        var hover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        hover.Setters.Add(new Setter(Border.BackgroundProperty, OffFill, "Row"));
        border.Name = "Row";

        var template = new ControlTemplate(typeof(Button)) { VisualTree = border };
        template.Triggers.Add(hover);
        return template;
    }

    private static SolidColorBrush Frozen(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    /// <summary>A round button with its glyph, and its caption below.</summary>
    private sealed class ControlCell : StackPanel
    {
        private readonly SpringButton _button;
        private readonly TextBlock _glyph;
        private readonly TextBlock _caption;
        private readonly ControlCenterButton _kind;

        public ControlCell(ControlCenterView owner, ControlCenterButton kind)
        {
            _kind = kind;
            Width = CellWidth;
            Margin = new Thickness(0, 4, 0, 4);

            _glyph = Glyph(GlyphOf(kind, isOn: false), IslandMetrics.ControlGlyphSize, Brushes.White);
            _button = new SpringButton
            {
                Style = (Style)owner._styles["RoundButton"],
                Width = IslandMetrics.ControlButtonSize,
                Height = IslandMetrics.ControlButtonSize,
                PressedPercent = IslandMetrics.ControlPressedPercent,
                Content = _glyph,
            };
            AutomationPropertiesHelper.SetName(_button, ControlCenterActivity.Name(kind));
            _button.Click += (_, _) => owner._activity.Press(kind);

            var circle = new Grid { Width = IslandMetrics.ControlButtonSize, Height = IslandMetrics.ControlButtonSize, Children = { _button } };

            // Keep awake also lets you choose for how long.
            if (kind == ControlCenterButton.KeepAwake)
            {
                var more = new SpringButton
                {
                    Style = (Style)owner._styles["SmallRoundButton"],
                    Width = 20,
                    Height = 20,
                    Background = Brushes.Black,
                    Content = Glyph("\uE70D", 9, Brushes.White),
                    HorizontalAlignment = HorizontalAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Bottom,
                    Margin = new Thickness(0, 0, -6, -4),
                };
                AutomationPropertiesHelper.SetName(more, Localizer.Current.Get("KeepAwakeFor"));
                more.Click += (_, _) => owner._activity.ShowPage(ControlCenterPage.KeepAwake);
                circle.Children.Add(more);
            }

            _caption = new TextBlock
            {
                FontSize = IslandMetrics.ControlCaptionSize,
                Foreground = CaptionBrush,
                HorizontalAlignment = HorizontalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis,
                MaxWidth = CellWidth - 4,
                Margin = new Thickness(0, 4, 0, 0),
            };

            Children.Add(circle);
            Children.Add(_caption);
        }

        /// <summary>Off: gray circle and white glyph. On: white circle and black glyph.</summary>
        public void Update(bool isOn, string caption)
        {
            _button.Background = isOn ? Brushes.White : OffFill;
            _glyph.Foreground = isOn ? Brushes.Black : Brushes.White;
            _glyph.Text = GlyphOf(_kind, isOn);
            _caption.Text = caption;
            AutomationPropertiesHelper.SetStatus(_button, isOn);
        }

        private static string GlyphOf(ControlCenterButton kind, bool isOn) => kind switch
        {
            ControlCenterButton.MuteMicrophone => isOn ? "\uF781" : "\uE720",
            ControlCenterButton.AudioOutput => "\uE767",
            ControlCenterButton.Power => "\uEC4A",
            ControlCenterButton.KeepAwake => "\uEC32",
            ControlCenterButton.DarkMode => "\uE793",
            ControlCenterButton.GameMode => "\uE7FC",
            ControlCenterButton.Stopwatch => "\uE916",
            _ => "\uE823",
        };
    }
}

/// <summary>What a screen reader says of a control.</summary>
internal static class AutomationPropertiesHelper
{
    public static void SetName(DependencyObject element, string name) =>
        System.Windows.Automation.AutomationProperties.SetName(element, name);

    public static void SetStatus(DependencyObject element, bool isOn) =>
        System.Windows.Automation.AutomationProperties.SetItemStatus(element, Localizer.Current.Get(isOn ? "On" : "Off"));
}
