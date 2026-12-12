# DynamicIsland para Windows 11

## Reglas para trabajar en este PC

- **Mouse y teclado:** no simular entrada real (`SendInput`, mover el cursor, teclas) sin pedir permiso antes en el chat y esperar un "sí". Preferir siempre pruebas con ventanas fuera de pantalla o eventos simulados dentro de la app.
- **Pantalla completa:** si hay un juego o una app a pantalla completa en primer plano, no abrir ventanas ni robar el foco. Avisar y esperar.
- **Al terminar cualquier prueba:** cerrar lo que se abrió y dejar el volumen y los ajustes como estaban.
- **Isla en uso:** no cerrar la que está abierta en `C:\Apps\DynamicIsland` sin avisar.

## Proyecto

Gadget inspirado en la Dynamic Island del iPhone: música, volumen, micrófono, cronómetro, temporizador, bandeja de archivos, batería de audífonos Bluetooth y clima, con una ventana de ajustes.

- **Stack:** C#, .NET 8, WPF, sin frameworks MVVM. Paquetes: H.NotifyIcon.Wpf y NAudio.Wasapi. Tests con xUnit.
- **Idiomas:** Commits y comentarios en inglés de aquí en adelante; textos visibles siempre en los .resx de ambos idiomas.

Carpetas de `src/DynamicIsland`:

| Carpeta | Contenido |
|---|---|
| `Activities` | Lo que puede ocupar la isla (`IIslandActivity`) y `IslandController`, que decide qué se ve por prioridad |
| `Views` | `IslandWindow` (píldora y burbuja), las vistas de cada actividad y los menús |
| `Services` | Multimedia, audio, micrófono, Bluetooth, clima (Open-Meteo), monitores, ajustes y bandeja de archivos |
| `Animation` | Resortes propios |
| `Native` | Llamadas a Windows |
| `Models` | Datos que comparten las demás |
| `Resources` | Textos visibles: `Strings.resx` (inglés, por defecto) y `Strings.es.resx` (español) |
| `Demo` | Guion de `--demo`, para grabar el GIF del README |

`IslandHost.cs` conecta servicios, actividades y ventana, y les aplica los ajustes; `App.xaml.cs` solo lo inicia. Al agregar un ajuste: va en `AppSettings`, con su valor por defecto, y en `SettingsWindow`. Si cambia el formato de algo ya guardado, subir `SettingsFile.CurrentVersion` y agregar el paso de migración.

Un texto nuevo va con la misma clave en los dos `.resx`. Se usa con `{views:Loc Clave}` en XAML y con `Localizer.Current` en C#; así cambia al instante al elegir otro idioma. Las horas, fechas y porcentajes también se formatean con `Localizer`. Los tests fallan si falta o sobra una clave.

El clima es lo único que usa internet. Desactivado, no debe haber ninguna petición de red.

Los tamaños y tiempos están en `IslandMetrics.cs`. Los tests, en `tests/DynamicIsland.Tests`.

## Pendiente

- **Nivel del estuche de los AirPods:** a veces el aviso de conexión muestra "Estuche —". Los AirPods solo anuncian el estuche con un auricular adentro, y `AppleBatteryWatcher` toma una muestra cada 10 s en reposo para no gastar CPU. Al guardarlos pueden desconectarse en unos 5 s, y al desconectarse se deja de escuchar. En una prueba, la isla se enteró 11 s después de guardarlos. Opciones: bajar `SlowSampling` a unos 4 s, o seguir escuchando unos segundos tras la desconexión. Falta confirmar con AirPods reales que el nivel se recuerda al reconectar.

## Comandos

```powershell
dotnet build      # debe quedar sin advertencias
dotnet test
dotnet run --project src/DynamicIsland
```

La app admite una sola instancia: si la isla ya está abierta, otra se cierra sola (`--demo` no tiene ese límite).

**Publicar:** subir `Version` en `DynamicIsland.csproj`, actualizar `README.md` (inglés) y `README.es.md` (español) con el mismo contenido, commit y push a `main`. Con el CI en verde, crear y subir el tag `vX.Y.Z`: GitHub Actions compila y publica el Release con los dos zips (completa y lite).
