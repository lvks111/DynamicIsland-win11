using System.Windows;

namespace DynamicIsland.Activities;

/// <summary>Algo que puede ocupar la isla: música, un aviso de volumen, un temporizador...</summary>
public interface IIslandActivity
{
    string Id { get; }

    /// <summary>Con varias activas, la de mayor valor ocupa la píldora.</summary>
    int Priority { get; }

    bool IsActive { get; }

    /// <summary>Si es temporal: ocupa la píldora durante Duration y se retira sola.</summary>
    bool IsTransient { get; }

    /// <summary>Solo se usa en las temporales.</summary>
    TimeSpan Duration { get; }

    /// <summary>Tamaño preferido y tope del radio de esquina en reposo.</summary>
    IslandShape CompactShape { get; }

    /// <summary>Tamaño preferido y tope del radio de esquina con el mouse encima.</summary>
    IslandShape ExpandedShape { get; }

    /// <summary>Solo se ve si no hay ninguna otra, aparte de las temporales. Nunca va en la burbuja.</summary>
    bool IsBackground => false;

    /// <summary>Se ve igual con o sin el mouse encima: solo usa la vista y la forma expandidas.</summary>
    bool IsAlwaysExpanded => false;

    /// <summary>Mientras sea true, la isla no se contrae aunque salga el mouse.</summary>
    bool KeepsExpanded => false;

    /// <summary>Con una app en pantalla completa, en el modo "Solo alertas", la isla reaparece para mostrarla.</summary>
    bool ShowsOverFullscreen => false;

    /// <summary>Cuántos pulsos da la isla al mostrarla.</summary>
    int PulsesOnShow => 0;

    // Cada vista se crea una sola vez y se reutiliza. Si implementa IIslandView, se le avisa cuándo está a la vista.
    FrameworkElement CreateCompactView();
    FrameworkElement CreateExpandedView();
    FrameworkElement CreateBubbleView();

    /// <summary>
    /// Solo para temporales: fila que se agrega a otra actividad si está expandida, en vez de reemplazarla.
    /// Con null, la reemplaza.
    /// </summary>
    FrameworkElement? CreateRowView() => null;

    /// <summary>
    /// Cambió IsActive o el contenido, siempre en el hilo de la interfaz.
    /// En una temporal activa, además reinicia su cuenta regresiva.
    /// </summary>
    event EventHandler? Changed;

    /// <summary>Pasó algo nuevo, como otra canción: pide volver a la píldora si el usuario dejó otra en su lugar.</summary>
    event EventHandler? Reclaimed
    {
        add { }
        remove { }
    }
}
