using System.Windows;
using DynamicIsland.Models;

namespace DynamicIsland.Services;

/// <summary>Qué puede hacer otra app con lo que se arrastra desde la bandeja de archivos.</summary>
public static class DragOutRules
{
    /// <summary>Copiar, salvo que se pida mover con Shift. Un link no se mueve: solo se copia o se enlaza.</summary>
    public static DragDropEffects GetAllowedEffects(ShelfItemKind kind, bool isShiftDown)
    {
        if (kind == ShelfItemKind.Link)
            return DragDropEffects.Copy | DragDropEffects.Link;

        // Con Shift también se permite copiar, para las apps que no saben mover.
        return isShiftDown ? DragDropEffects.Copy | DragDropEffects.Move : DragDropEffects.Copy;
    }

    /// <summary>Si el elemento sale de la bandeja después de soltarlo.</summary>
    /// <param name="exists">Al mover, el Explorador puede responder None aunque sí lo movió: el archivo ya no está.</param>
    public static bool ShouldRemove(DragDropEffects effect, bool exists, bool removeAfterDrag) =>
        effect.HasFlag(DragDropEffects.Move) || !exists || (effect != DragDropEffects.None && removeAfterDrag);
}
