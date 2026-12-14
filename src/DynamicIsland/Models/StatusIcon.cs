using System.Windows.Media;

namespace DynamicIsland.Models;

/// <summary>A small icon on the compact pill, for something that stays on.</summary>
/// <param name="Glyph">Of Segoe Fluent Icons.</param>
/// <param name="Name">For screen readers.</param>
public sealed record StatusIcon(string Glyph, Color Color, string Name);
