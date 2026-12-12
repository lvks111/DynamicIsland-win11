using System.ComponentModel;
using System.Globalization;
using System.Resources;
using System.Windows.Data;

namespace DynamicIsland.Services;

/// <summary>The language of the interface.</summary>
public enum AppLanguage
{
    /// <summary>The Windows display language: Spanish for any "es-*", English for the rest.</summary>
    Automatic,
    English,
    Spanish,
}

/// <summary>Visible texts, from Strings.resx (English) and Strings.es.resx (Spanish).</summary>
public sealed class Localizer : INotifyPropertyChanged
{
    private static readonly CultureInfo English = CultureInfo.GetCultureInfo("en-US");
    private static readonly CultureInfo Spanish = CultureInfo.GetCultureInfo("es");

    private static readonly ResourceManager Strings = new("DynamicIsland.Resources.Strings", typeof(Localizer).Assembly);

    private readonly CultureInfo _windowsCulture;

    /// <param name="windowsCulture">The Windows display language.</param>
    public Localizer(CultureInfo windowsCulture)
    {
        _windowsCulture = windowsCulture;
        Culture = Resolve(AppLanguage.Automatic);
    }

    /// <summary>The one the whole app uses.</summary>
    public static Localizer Current { get; } = new(CultureInfo.CurrentUICulture);

    public CultureInfo Culture { get; private set; }

    /// <summary>Lets XAML bind to a text, so that it updates when the language changes. See LocExtension.</summary>
    public string this[string key] => Get(key);

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <returns>Whether the texts changed.</returns>
    public bool SetLanguage(AppLanguage language)
    {
        CultureInfo culture = Resolve(language);

        if (culture == Culture)
            return false;

        Culture = culture;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(Binding.IndexerName));
        return true;
    }

    /// <summary>The key itself if it doesn't exist, so that the mistake is visible.</summary>
    public string Get(string key) => Strings.GetString(key, Culture) ?? key;

    public string Format(string key, params object[] arguments) => string.Format(Culture, Get(key), arguments);

    /// <summary>"80%" or "80 %".</summary>
    public string FormatPercent(int value) => Format("FormatPercent", value);

    /// <summary>"3:05 PM" or "15:05".</summary>
    public string FormatTime(DateTimeOffset time) => FormatWith("FormatTime", time);

    /// <summary>For narrow columns: "3 PM" or "15:00".</summary>
    public string FormatHour(DateTimeOffset time) => FormatWith("FormatHourOfDay", time);

    /// <summary>"Dec 9" or "9/12".</summary>
    public string FormatDate(DateTimeOffset time) => FormatWith("FormatDate", time);

    private string FormatWith(string key, DateTimeOffset time) => time.ToString(Get(key), CultureInfo.InvariantCulture);

    private CultureInfo Resolve(AppLanguage language) => language switch
    {
        AppLanguage.English => English,
        AppLanguage.Spanish => Spanish,
        _ => _windowsCulture.TwoLetterISOLanguageName == "es" ? Spanish : English,
    };
}
