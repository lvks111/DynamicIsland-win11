namespace DynamicIsland.Models;

public enum ShelfItemKind
{
    /// <summary>Archivo o carpeta: solo se guarda la ruta.</summary>
    File,

    /// <summary>Texto, guardado en un .txt propio.</summary>
    Text,
    Link,
}

/// <summary>Un elemento de la bandeja de archivos.</summary>
/// <param name="Value">La ruta, o la dirección si es un link.</param>
/// <param name="Name">Lo que se muestra debajo de la miniatura.</param>
/// <param name="IsOwned">El archivo lo creó la isla: se borra al quitar el elemento.</param>
public sealed record ShelfItem(ShelfItemKind Kind, string Value, string Name, bool IsOwned = false);

/// <summary>Lo que se soltó en la isla, ya leído.</summary>
public abstract record DropContent
{
    public sealed record Files(IReadOnlyList<string> Paths) : DropContent;

    /// <summary>Imagen que el navegador entrega sin que exista como archivo.</summary>
    public sealed record Image(string FileName, byte[] Bytes) : DropContent;

    public sealed record Link(string Url, string? Title) : DropContent;

    public sealed record Text(string Value) : DropContent;
}
