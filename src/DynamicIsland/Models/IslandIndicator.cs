using System.Windows.Media;

namespace DynamicIsland.Models;

/// <summary>Notice drawn over any activity: a dot on the compact pill and a text on the expanded one.</summary>
public sealed record IslandIndicator(Color Color, string Text);
