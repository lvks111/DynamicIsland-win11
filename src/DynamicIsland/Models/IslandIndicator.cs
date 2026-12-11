using System.Windows.Media;

namespace DynamicIsland.Models;

/// <summary>Aviso que se dibuja sobre cualquier actividad: un punto en la píldora compacta y un texto en la expandida.</summary>
public sealed record IslandIndicator(Color Color, string Text);
