using System.Globalization;
using System.Windows.Data;
using System.Windows.Markup;
using DynamicIsland.Services;

namespace DynamicIsland.Views;

/// <summary>A text in the current language: {views:Loc Cancel}. It updates when the language changes.</summary>
public sealed class LocExtension(string key) : MarkupExtension
{
    /// <summary>Replaces {0}, if the text has one.</summary>
    public string? Argument { get; set; }

    public override object ProvideValue(IServiceProvider serviceProvider) => new Binding($"[{key}]")
    {
        Source = Localizer.Current,
        Mode = BindingMode.OneWay,
        Converter = Argument is null ? null : new ArgumentConverter(),
        ConverterParameter = Argument,
    }.ProvideValue(serviceProvider);

    private sealed class ArgumentConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
            string.Format(CultureInfo.InvariantCulture, (string)value, parameter);

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
            throw new NotSupportedException();
    }
}
