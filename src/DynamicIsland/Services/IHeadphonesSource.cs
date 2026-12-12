using DynamicIsland.Models;

namespace DynamicIsland.Services;

/// <summary>Los audífonos conectados.</summary>
public interface IHeadphonesSource
{
    /// <summary>En orden de conexión.</summary>
    IReadOnlyList<Headphones> Connected { get; }

    /// <summary>Se lanza en el hilo de la interfaz, con Connected ya actualizado.</summary>
    event Action<HeadphonesChange, Headphones>? Changed;
}
