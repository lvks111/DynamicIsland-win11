using System.Runtime.CompilerServices;
using DynamicIsland.Services;

namespace DynamicIsland.Tests;

internal static class TestLanguage
{
    /// <summary>The tests expect English texts, whatever the language of the computer running them.</summary>
    [ModuleInitializer]
    internal static void Initialize() => Localizer.Current.SetLanguage(AppLanguage.English);
}
