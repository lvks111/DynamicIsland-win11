# DynamicIsland

Gadget para Windows 11 inspirado en la Dynamic Island del iPhone. Muestra en la parte superior del monitor principal una píldora con la música que está sonando, y se expande al pasar el mouse.

## Requisitos

- Windows 11
- SDK de .NET 8 o superior
- .NET 8 Desktop Runtime (incluido en el SDK 8, aparte si usas un SDK posterior)

## Compilar y correr

```powershell
dotnet build
dotnet run --project src/DynamicIsland
```

Los ajustes y la salida están en el ícono de la bandeja del sistema.

## Tests

```powershell
dotnet test
```
