# DynamicIsland para Windows 11

[![CI](https://github.com/lvks111/DynamicIsland-win11/actions/workflows/ci.yml/badge.svg)](https://github.com/lvks111/DynamicIsland-win11/actions/workflows/ci.yml)
[![Última versión](https://img.shields.io/github/v/release/lvks111/DynamicIsland-win11?label=versi%C3%B3n)](https://github.com/lvks111/DynamicIsland-win11/releases/latest)
[![Licencia MIT](https://img.shields.io/badge/licencia-MIT-blue.svg)](LICENSE)

La Dynamic Island del iPhone, en la parte superior de tu monitor: una píldora negra que muestra lo que está pasando y se transforma con animaciones de resorte.

![Demo de DynamicIsland: música, cambio de canción, volumen, audífonos, temporizador en la burbuja, bandeja de archivos y clima](docs/demo.gif)

## Funciones

- **Música**: carátula, título, artista, progreso y controles de cualquier app que use los controles multimedia de Windows (Spotify, YouTube en el navegador, etc.). Las barras se mueven con el audio real de esa app, no con una animación de relleno.
- **Volumen con la rueda**: gira la rueda sobre la isla para cambiar el volumen; clic del medio para silenciar. Al usar las teclas de volumen aparece un aviso en la isla.
- **Batería de los audífonos**: al conectar unos audífonos Bluetooth aparece su nombre y un anillo con la batería; avisa al desconectarse y al bajar a 20 % y a 10 %. Con música, la batería también se ve junto a los controles. Con AirPods muestra cada auricular y el estuche, y si se están cargando. Si los audífonos no informan su batería, se muestran sin porcentaje.
- **Indicador de micrófono**: un punto naranja cuando una app usa el micrófono, con su nombre al pasar el mouse.
- **Cronómetro y temporizador**: se inician desde la isla (clic derecho) o desde la bandeja. Si hay música, se van a una burbuja al lado de la isla; al terminar el temporizador, la isla se expande, late y suena una alarma.
- **Burbuja interactiva**: pasa el mouse por la burbuja para ver su actividad en grande, o haz clic para dejarla fija.
- **Bandeja de archivos**: arrastra archivos, carpetas, texto, links o imágenes del navegador a la isla para dejarlos a mano (hasta 12), y arrástralos después a otra app. La lista sobrevive a los reinicios.
- **Clima**: con la isla vacía, pasa el mouse para ver la temperatura, la máxima y la mínima del día, y las próximas 4 horas. Avisa si va a llover en la próxima hora. La ciudad se elige en los ajustes.
- **Pantalla completa**: se oculta con juegos, videos y presentaciones en pantalla completa, y reaparece solo para las alertas (configurable).
- **Varios monitores**: en el principal, fija en uno, o siguiendo a la ventana activa. Se ve nítida en monitores con escalas distintas.
- **Ajustes**: una ventana para elegir el tamaño de la isla, su animación, sus esperas y qué actividades usar, con cada cambio a la vista al instante.
- **Liviana**: no roba el foco a la ventana activa y no consume CPU cuando no hay nada que mostrar.

## Novedades de la 0.4.0

- **Clima en la isla vacía**: la temperatura y las próximas horas al pasar el mouse. Se actualiza cada 30 minutos; sin internet, muestra el último dato con su hora.
- **Aviso de lluvia**: "Lluvia en ~20 min", una sola vez cada vez que vaya a llover.
- **Sección Clima en los ajustes**: busca tu ciudad (al principio es Santiago, Chile), muestra la temperatura también sin pasar el mouse, o desactiva el clima. Los ajustes de la 0.3.0 se conservan.

![Ventana de ajustes, en la sección Clima](docs/ajustes.png)

## Descarga e instalación

1. Descarga una de las dos versiones del [último Release](https://github.com/lvks111/DynamicIsland-win11/releases/latest):
   - **Completa** (`DynamicIsland-<versión>-win-x64.zip`, ~71 MB): no necesita nada, .NET va incluido.
   - **Lite** (`DynamicIsland-<versión>-win-x64-lite.zip`, ~8 MB): requiere el [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0) (x64).
2. Descomprímelo en una carpeta, por ejemplo `C:\Programas\DynamicIsland`.
3. Abre `DynamicIsland.exe`.

> **Aviso de Windows SmartScreen.** El `.exe` no está firmado digitalmente, así que la primera vez Windows puede mostrar "Windows protegió su PC". Para abrirlo igual, haz clic en **Más información** → **Ejecutar de todas formas**. Si prefieres no hacerlo, puedes [compilarlo tú mismo](#compilar-desde-el-código).

Para que se abra al iniciar sesión, activa **Iniciar con Windows** en los ajustes o en el menú de la bandeja. Si después mueves la carpeta, la isla corrige sola la ruta al abrirla de nuevo.

## Uso

| Acción | Qué hace |
|---|---|
| Pasar el mouse | Expande la isla: controles de música, botones del cronómetro o del temporizador, o el clima si no hay nada más |
| Clic en la canción | Trae al frente la app que suena |
| Clic derecho | Abre el lanzador: cronómetro o temporizador (1, 5, 10, 25 min o personalizado con la rueda) |
| Rueda del mouse | Sube o baja el volumen |
| Clic del medio | Silencia o reactiva el sonido |
| Mouse sobre la burbuja | Muestra la actividad de la burbuja en grande; clic para dejarla fija |
| Soltar algo en la isla | Lo guarda en la bandeja de archivos |
| Arrastrar una miniatura afuera | Arrastrar afuera copia el archivo; con Shift lo mueve. Después se quita de la isla (al copiar, es configurable) |
| Clic en una miniatura | La abre; clic derecho para mostrarla en su carpeta o quitarla |
| Rueda sobre la bandeja de archivos | Desplaza la fila, sin cambiar el volumen |
| Ícono de la bandeja | Ajustes, cronómetro, temporizador, pantalla completa, monitor, bandeja de archivos, inicio con Windows y acerca de |

### Ajustes

| Sección | Qué se puede cambiar |
|---|---|
| General | Inicio con Windows, monitor y pantalla completa |
| Apariencia | Tamaño (80 a 130 %), separación del borde, rebote y velocidad. La isla se expande un momento para mostrar cada cambio |
| Comportamiento | Esperas para expandir y contraer, rueda y paso del volumen, y si el clic abre la app que suena |
| Actividades | Música, volumen, micrófono, audífonos, cronómetro y temporizador, y bandeja de archivos. Las que desactives dejan de funcionar por completo, no solo se ocultan |
| Clima | Mostrarlo o no, ciudad, aviso de lluvia y temperatura siempre a la vista |
| Acerca de | Versión, repositorio, carpeta de logs y restaurar los valores por defecto |

## Rendimiento

Medido en Windows 11, con un monitor de 1920x1080 y los `.exe` del Release:

| Situación | CPU (de un núcleo) |
|---|---|
| Sin nada que mostrar | 0 % |
| Música sonando, isla compacta | 0,8 – 2 % |
| Temporizador corriendo, compacta | ~1,6 % |
| Temporizador corriendo, expandida | ~0,4 % |
| Oculta por pantalla completa, con música | 0 % |

| Memoria en reposo | Completa | Lite |
|---|---|---|
| Memoria privada | ~68 MB | ~67 MB |
| Conjunto de trabajo | ~139 MB | ~137 MB |

Los temporizadores se calculan con un reloj de alta precisión y solo redibujan una vez por segundo; las animaciones usan resortes propios que se detienen al llegar a su destino, y la detección de pantalla completa reacciona a eventos de Windows en vez de consultar periódicamente.

## Arquitectura

```mermaid
flowchart LR
    subgraph Servicios
        Media["MediaService<br/>controles multimedia"]
        Audio["AudioMeter / VolumeService<br/>WASAPI"]
        Privacy["PrivacyService<br/>micrófono"]
        Bluetooth["BluetoothBatteryService<br/>audífonos"]
        Weather["WeatherService<br/>Open-Meteo"]
        Screen["ScreenCoordinator<br/>ventana activa y monitores"]
    end

    subgraph Actividades
        Music[Música]
        Volume[Volumen]
        Headphones[Audífonos]
        Timers[Cronómetro y temporizador]
        Alert[Alerta y lanzador]
        Shelf[Bandeja de archivos]
        Forecast[Clima y aviso de lluvia]
    end

    Media --> Music
    Audio --> Music
    Audio --> Volume
    Bluetooth --> Headphones
    Weather --> Forecast
    Music & Volume & Headphones & Timers & Alert & Shelf & Forecast --> Controller[IslandController<br/>prioridades]
    Controller --> Window[IslandWindow<br/>píldora y burbuja]
    Privacy --> Window
    Screen --> Window
```

Cada cosa que puede ocupar la isla es una **actividad** (`IIslandActivity`) con una prioridad. `IslandController` decide cuál va en la píldora y cuál en la burbuja, y `IslandWindow` solo anima la transición, sin saber de qué se trata. Agregar una actividad nueva no requiere tocar la ventana.

## Compilar desde el código

Requisitos: Windows 10 o 11 y el [SDK de .NET 8](https://dotnet.microsoft.com/download/dotnet/8.0) o posterior.

```powershell
git clone https://github.com/lvks111/DynamicIsland-win11.git
cd DynamicIsland-win11
dotnet build
dotnet test
dotnet run --project src/DynamicIsland
```

Para generar el mismo `.exe` que el Release:

```powershell
dotnet publish src/DynamicIsland -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none -o publish
```

La bandeja de archivos guarda solo la ruta de cada archivo, en `%AppData%\DynamicIsland\shelf.json`. Los textos e imágenes que no existían como archivo se crean en la carpeta `shelf` de al lado, y se borran al quitarlos.

El último clima se guarda en `%AppData%\DynamicIsland\weather.json`, para mostrarlo al instante al abrir la isla. El clima es lo único que usa internet: a Open-Meteo se le envían las coordenadas de la ciudad elegida y lo que escribas en el buscador de ciudades. Al desactivarlo, la isla no hace ninguna petición de red.

Cada tag `v*` publica un Release automáticamente con GitHub Actions. Los errores no controlados se registran en `%AppData%\DynamicIsland\logs`.

## Hoja de ruta

- Indicador de cámara más confiable en todas las versiones de Windows.
- Más actividades: batería y carga del equipo, llamadas, notificaciones y compartir archivos entre equipos.

## Grabar la demo

El GIF se graba solo, con datos falsos y las animaciones reales. `--demo` reproduce una secuencia de 34 segundos sobre un fondo liso, sin usar la música, el volumen ni el micrófono del equipo; `--demo-loop` la repite hasta un clic o una tecla.

```powershell
dotnet run --project src/DynamicIsland -c Release -- --demo-loop

# En otra terminal, con ffmpeg y un monitor de 1920x1080 al 100 %:
ffmpeg -f gdigrab -framerate 30 -draw_mouse 0 -offset_x 600 -offset_y 0 -video_size 720x240 -t 72 -i desktop -c:v libx264rgb -qp 0 demo.mkv

# -ss: el segundo en que empieza una pasada completa.
ffmpeg -ss 35.3 -t 34 -i demo.mkv -filter_complex "fps=30,split[a][b];[a]palettegen[p];[b][p]paletteuse=dither=bayer:bayer_scale=4:diff_mode=rectangle" docs/demo.gif
```

## Licencia

[MIT](LICENSE) © 2026 Lukas Rojas

Los datos del clima son de [Open-Meteo.com](https://open-meteo.com/), con licencia [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). La isla los redondea y traduce sus códigos a íconos y descripciones. El buscador de ciudades usa datos de [GeoNames](https://www.geonames.org/).

---

## English

**DynamicIsland for Windows 11** brings the iPhone's Dynamic Island to the top of your screen: a black pill that shows now-playing music with real audio-reactive bars, volume changes, Bluetooth headphone battery, microphone use, the weather with rain alerts, a stopwatch, a timer and a shelf for dragging files in and out, with a settings window to customize it, morphing with spring animations. It hides in full-screen apps, works across multiple monitors, never steals focus and uses no CPU when idle.

**Install:** download the zip from the [latest release](https://github.com/lvks111/DynamicIsland-win11/releases/latest), unzip it and run `DynamicIsland.exe`. The full zip includes .NET; the lite one needs the [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0). The executable isn't signed, so SmartScreen may warn you: click **More info** → **Run anyway**.

**Build:** `dotnet build`, `dotnet test`, `dotnet run --project src/DynamicIsland` (requires the .NET 8 SDK). Licensed under MIT. Weather data by [Open-Meteo.com](https://open-meteo.com/), [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/).
