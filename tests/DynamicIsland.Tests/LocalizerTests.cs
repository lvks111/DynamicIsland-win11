using System.Collections;
using System.Globalization;
using System.IO;
using System.Resources;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using DynamicIsland.Services;

namespace DynamicIsland.Tests;

public partial class LocalizerTests
{
    private static readonly string SourceFolder = Path.Combine(GetTestsFolder(), "..", "..", "src", "DynamicIsland");
    private static readonly Dictionary<string, string> English = ReadTexts("Strings.resx");
    private static readonly Dictionary<string, string> Spanish = ReadTexts("Strings.es.resx");

    [Fact]
    public void Both_languages_have_exactly_the_same_keys()
    {
        Assert.NotEmpty(English);
        Assert.Empty(English.Keys.Except(Spanish.Keys));
        Assert.Empty(Spanish.Keys.Except(English.Keys));
    }

    [Fact]
    public void No_text_is_empty_and_both_languages_use_the_same_arguments()
    {
        foreach ((string key, string text) in English)
        {
            Assert.False(string.IsNullOrWhiteSpace(text), key);
            Assert.False(string.IsNullOrWhiteSpace(Spanish[key]), key);
            Assert.Equal((key, GetArguments(text)), (key, GetArguments(Spanish[key])));
        }
    }

    [Fact]
    public void Every_key_used_in_the_code_exists_and_every_key_is_used()
    {
        string code = string.Join('\n', SourceFiles("*.cs").Concat(SourceFiles("*.xaml")).Select(File.ReadAllText));
        HashSet<string> used = UsedKey().Matches(code).Select(match => match.Groups[1].Value).ToHashSet();

        Assert.Empty(used.Except(English.Keys));

        // Some keys are chosen first and looked up later, so any quoted mention counts here.
        Assert.DoesNotContain(English.Keys, key => !used.Contains(key) && !code.Contains($"\"{key}\""));
    }

    [Fact]
    public void Views_have_no_text_outside_the_resources()
    {
        foreach (string file in SourceFiles("*.xaml"))
        {
            IEnumerable<string> texts = XDocument.Load(file).Descendants()
                .SelectMany(element => element.Attributes())
                .Where(attribute => attribute.Name.LocalName is "Text" or "Content" or "Header" or "Title" or "Description" or "ToolTip" or "AutomationProperties.Name")
                .Select(attribute => attribute.Value)
                .Where(value => !value.StartsWith('{') && value != AppInfo.Name && value.Any(c => char.IsLetter(c)));

            Assert.Equal((Path.GetFileName(file), ""), (Path.GetFileName(file), string.Join(" | ", texts)));
        }
    }

    [Theory]
    [InlineData("es-CL", "es")]
    [InlineData("es-MX", "es")]
    [InlineData("es", "es")]
    [InlineData("en-GB", "en")]
    [InlineData("pt-BR", "en")]
    [InlineData("", "en")]
    public void Automatic_is_Spanish_for_any_Spanish_and_English_for_the_rest(string windows, string expected) =>
        Assert.Equal(expected, CreateLocalizer(windows).Culture.TwoLetterISOLanguageName);

    [Fact]
    public void A_chosen_language_wins_over_the_one_of_Windows_until_automatic_is_back()
    {
        Localizer localizer = CreateLocalizer("es-CL");
        int changes = 0;
        localizer.PropertyChanged += (_, _) => changes++;

        Assert.True(localizer.SetLanguage(AppLanguage.English));
        Assert.Equal("Settings…", localizer["SettingsMenu"]);

        Assert.True(localizer.SetLanguage(AppLanguage.Automatic));
        Assert.Equal("Ajustes…", localizer["SettingsMenu"]);

        Assert.False(localizer.SetLanguage(AppLanguage.Spanish));
        Assert.Equal(2, changes);
    }

    [Fact]
    public void Times_dates_and_percentages_follow_the_language()
    {
        var time = new DateTimeOffset(2026, 12, 9, 15, 5, 0, TimeSpan.Zero);
        Localizer english = CreateLocalizer("en-US");
        Localizer spanish = CreateLocalizer("es-CL");

        Assert.Equal(["3:05 PM", "3 PM", "Dec 9", "80%"], [english.FormatTime(time), english.FormatHour(time), english.FormatDate(time), english.FormatPercent(80)]);
        Assert.Equal(["15:05", "15:05", "9/12", "80 %"], [spanish.FormatTime(time), spanish.FormatHour(time), spanish.FormatDate(time), spanish.FormatPercent(80)]);
    }

    [Fact]
    public void Spanish_texts_come_from_the_satellite_assembly()
    {
        var resources = new ResourceManager("DynamicIsland.Resources.Strings", typeof(Localizer).Assembly);
        ResourceSet? set = resources.GetResourceSet(CultureInfo.GetCultureInfo("es"), createIfNotExists: true, tryParents: false);

        Assert.Equal(Spanish.Count, set!.Cast<DictionaryEntry>().Count());
    }

    [Fact]
    public void A_missing_key_is_shown_as_it_is() => Assert.Equal("Nope", CreateLocalizer("en")["Nope"]);

    private static Localizer CreateLocalizer(string windowsLanguage) => new(CultureInfo.GetCultureInfo(windowsLanguage));

    private static string GetArguments(string text) =>
        string.Join(',', Argument().Matches(text).Select(match => match.Value).Distinct().Order());

    private static Dictionary<string, string> ReadTexts(string file) =>
        XDocument.Load(Path.Combine(SourceFolder, "Resources", file)).Root!.Elements("data")
            .ToDictionary(data => data.Attribute("name")!.Value, data => data.Element("value")!.Value);

    private static IEnumerable<string> SourceFiles(string pattern) =>
        Directory.EnumerateFiles(SourceFolder, pattern, SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"));

    private static string GetTestsFolder([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;

    [GeneratedRegex("""(?:\{views:Loc |\b(?:Get|Format|FormatWith)\(")(\w+)""")]
    private static partial Regex UsedKey();

    [GeneratedRegex(@"\{\d+\}")]
    private static partial Regex Argument();
}
