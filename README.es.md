[English](README.md) | **Español**

# DynamicIsland para Windows 11

[![CI](https://github.com/lvks111/DynamicIsland-win11/actions/workflows/ci.yml/badge.svg)](https://github.com/lvks111/DynamicIsland-win11/actions/workflows/ci.yml)
[![Última versión](https://img.shields.io/github/v/release/lvks111/DynamicIsland-win11?label=versi%C3%B3n)](https://github.com/lvks111/DynamicIsland-win11/releases/latest)
[![Licencia MIT](https://img.shields.io/badge/licencia-MIT-blue.svg)](LICENSE)

La Dynamic Island del iPhone, en la parte superior de tu monitor: una píldora negra que muestra lo que está pasando y se transforma con animaciones de resorte.

![Demo de DynamicIsland: música, cambio de canción, volumen, audífonos, temporizador en la burbuja, bandeja de archivos, y la música en pausa que da paso al clima, y el centro de control](docs/demo.es.gif)

## Funciones

- **Música**: carátula, título, artista, progreso y controles de cualquier app que use los controles multimedia de Windows (Spotify, YouTube en el navegador, etc.). Las barras se mueven con el audio real de esa app, no con una animación de relleno. Tras 5 minutos en pausa se aparta, y vuelve apenas suena otra vez (configurable).
- **Volumen con la rueda**: gira la rueda sobre la isla para cambiar el volumen; clic del medio para silenciar. Al usar las teclas de volumen aparece un aviso en la isla.
- **Batería de los audífonos**: al conectar unos audífonos Bluetooth aparece su nombre y un anillo con la batería; avisa al desconectarse y al bajar a 20 % y a 10 %. Con música, la batería también se ve junto a los controles. Con AirPods muestra cada auricular y el estuche, y si se están cargando. Si los audífonos no informan su batería, se muestran sin porcentaje.
- **Indicador de micrófono**: un punto naranja cuando una app usa el micrófono, con su nombre al pasar el mouse.
- **Cronómetro y temporizador**: se inician desde el centro de control (clic derecho) o desde la bandeja. Si hay música, se van a una burbuja al lado de la isla; al terminar el temporizador, la isla se expande, late y suena una alarma.
- **Burbuja interactiva**: pasa el mouse por la burbuja para ver su actividad en grande, o haz clic para dejarla fija.
- **Bandeja de archivos**: arrastra archivos, carpetas, texto, links o imágenes del navegador a la isla para dejarlos a mano (hasta 12), y arrástralos después a otra app. La lista sobrevive a los reinicios.
- **Clima**: con la isla vacía, pasa el mouse para ver la temperatura, la máxima y la mínima del día, y las próximas 4 horas. Avisa si va a llover en la próxima hora. La ciudad se elige en los ajustes.
- **Centro de control**: clic derecho en la isla para ver botones redondos, como en el iPhone: silenciar el micrófono, salida de audio, modo de energía, mantener despierto, modo oscuro, modo juego, cronómetro y temporizador. Elige cuáles aparecen y en qué orden.
- **Modo juego**: cuando un juego pasa a pantalla completa, cambia a mejor rendimiento y silencia los avisos que sobran; 10 segundos después de salir del juego, todo vuelve a como estaba.
- **Pantalla completa**: se oculta con juegos, videos y presentaciones en pantalla completa, y reaparece solo para las alertas (configurable).
- **Varios monitores**: en el principal, fija en uno, o siguiendo a la ventana activa. Se ve nítida en monitores con escalas distintas.
- **Inglés y español**: en el idioma de Windows, o en el que elijas.
- **Ajustes**: una ventana para elegir el tamaño de la isla, su animación, sus esperas y qué actividades usar, con cada cambio a la vista al instante.
- **Liviana**: no roba el foco a la ventana activa y no consume CPU cuando no hay nada que mostrar.

## Novedades de la 0.6.0

- **Centro de control**: el clic derecho ahora transforma la isla en una cuadrícula de botones redondos. Blanco es encendido y gris, apagado.
  - **Silenciar micrófono**: silencia el micrófono predeterminado. Mientras está silenciado, la isla muestra un pequeño micrófono tachado en rojo. Si lo silencias desde otra app, el botón lo refleja.
  - **Salida de audio**: muestra los parlantes, audífonos y monitores activos, y deja como predeterminado el que elijas.
  - **Energía**: alterna entre Mejor eficiencia, Equilibrado y Mejor rendimiento (o entre tus planes de energía, si el PC no tiene modos de energía).
  - **Mantener despierto**: mantiene la pantalla encendida y el PC sin suspenderse, sin límite o por 1, 2 o 4 horas (la flechita junto al botón). Una taza en la isla indica que está activo.
  - **Modo oscuro**: cambia Windows entre oscuro y claro.
  - **Modo juego**, **Cronómetro** y **Temporizador**.
- **Modo juego**: se activa solo cuando un juego pasa a pantalla completa (los navegadores, reproductores de video y PowerPoint no cuentan, y puedes editar esa lista). Cambia a mejor rendimiento y silencia los avisos de clima, lluvia, audífonos y canción; la alerta del temporizador y la batería baja se siguen mostrando. Se apaga 10 segundos después de salir del juego, para que un Alt+Tab no lo detenga, y vuelve al modo de energía anterior, aunque la isla se haya cerrado o caído entremedio.
- **Dos secciones nuevas en Ajustes**: **Centro de control**, para elegir los botones y su orden, y **Modo juego**. Los botones que desactives no consumen nada.

## Novedades de la 0.5.3

- **En el menú Inicio**: la primera vez que se abre, la isla agrega su acceso directo al menú Inicio, para encontrarla desde el buscador. Si mueves la app, el acceso directo la sigue al abrirla de nuevo. Para quitarlo, desactiva **Mostrar en el menú Inicio** en Ajustes → General.

## Novedades de la 0.5.2

- **La música en pausa se aparta**: tras un rato en pausa (5 minutos por defecto), la música deja la isla y vuelve a verse el clima. Reaparece al instante cuando vuelve a sonar, desde la app o el teclado, y mientras tanto la rueda sigue cambiando el volumen. Elige 1, 5 o 15 minutos, o nunca, en Ajustes → Comportamiento.

## Novedades de la 0.5.1

- **Buscador de ciudades**: después de elegir una ciudad, al hacer clic en el cuadro puedes escribir otra enseguida, en vez de insertar el texto en medio del nombre.
- **Los nombres de ciudad largos** se ven desde el principio.
- **Los lectores de pantalla** dicen el nombre de cada ciudad y monitor en las listas.

## Novedades de la 0.5.0

- **En inglés y español**: la isla, el menú de la bandeja, los ajustes, los avisos y el clima. Usa el idioma de Windows: español si está en español, e inglés en cualquier otro caso.
- **Ajuste de idioma**: en **General** puedes elegir Automático, English o Español. Se aplica al instante, sin reiniciar.
- **Horas y porcentajes en el formato de cada idioma**: "15:05" y "80 %" en español, "3:05 PM" y "80%" en inglés.

Los ajustes de las versiones anteriores se conservan.

![Ventana de ajustes, en la sección General](docs/settings.es.png)

## Descarga e instalación

1. Descarga una de las dos versiones del [último Release](https://github.com/lvks111/DynamicIsland-win11/releases/latest):
   - **Completa** (`DynamicIsland-<versión>-win-x64.zip`, ~71 MB): no necesita nada, .NET va incluido.
   - **Lite** (`DynamicIsland-<versión>-win-x64-lite.zip`, ~8 MB): requiere el [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0) (x64).
2. Descomprímelo en una carpeta, por ejemplo `C:\Programas\DynamicIsland`.
3. Abre `DynamicIsland.exe`.

> **Aviso de Windows SmartScreen.** El `.exe` no está firmado digitalmente, así que la primera vez Windows puede mostrar "Windows protegió su PC". Para abrirlo igual, haz clic en **Más información** → **Ejecutar de todas formas**. Si prefieres no hacerlo, puedes [compilarlo tú mismo](#compilar-desde-el-código).

Para que se abra al iniciar sesión, activa **Iniciar con Windows** en los ajustes o en el menú de la bandeja. Si después mueves la carpeta, la isla corrige sola la ruta al abrirla de nuevo.

La isla también agrega un acceso directo al menú Inicio. Antes de borrar la app, desactiva **Mostrar en el menú Inicio** e **Iniciar con Windows** en los ajustes para que no quede nada suelto.

## Uso

| Acción | Qué hace |
|---|---|
| Pasar el mouse | Expande la isla: controles de música, botones del cronómetro o del temporizador, o el clima si no hay nada más |
| Clic en la canción | Trae al frente la app que suena |
| Clic derecho | Abre el centro de control; otro clic derecho, o alejar el mouse, lo cierra. El botón del temporizador ofrece 1, 5, 10, 25 min o un tiempo personalizado con la rueda |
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
| General | Idioma, inicio con Windows, acceso directo en el menú Inicio, monitor y pantalla completa |
| Apariencia | Tamaño (80 a 130 %), separación del borde, rebote y velocidad. La isla se expande un momento para mostrar cada cambio |
| Comportamiento | Esperas para expandir y contraer, rueda y paso del volumen, si el clic abre la app que suena, y cuándo ocultar la música en pausa |
| Actividades | Música, volumen, micrófono, audífonos, cronómetro y temporizador, y bandeja de archivos. Las que desactives dejan de funcionar por completo, no solo se ocultan |
| Centro de control | Qué botones aparecen y en qué orden |
| Modo juego | Activar automáticamente, mejor rendimiento, silenciar avisos y las apps que no son juegos |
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
        Alert[Alerta y centro de control]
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

## Traducciones

Los textos están en `src/DynamicIsland/Resources`: `Strings.resx` (inglés) y `Strings.es.resx` (español). Un test comprueba que ambos archivos tengan las mismas claves.

## Grabar la demo

El GIF se graba solo, con datos falsos, las animaciones reales y los textos en el idioma de Windows. `--demo` reproduce una secuencia de 43,5 segundos sobre un fondo liso, sin usar la música, el volumen ni el micrófono del equipo; `--demo-loop` la repite hasta un clic o una tecla.

```powershell
dotnet run --project src/DynamicIsland -c Release -- --demo-loop

# En otra terminal, con ffmpeg y un monitor de 1920x1080 al 100 %:
ffmpeg -f gdigrab -framerate 30 -draw_mouse 0 -offset_x 600 -offset_y 0 -video_size 720x240 -t 90 -i desktop -c:v libx264rgb -qp 0 demo.mkv

# -ss: el segundo en que empieza una pasada completa.
ffmpeg -ss 44.8 -t 43.5 -i demo.mkv -filter_complex "fps=30,split[a][b];[a]palettegen[p];[b][p]paletteuse=dither=bayer:bayer_scale=4:diff_mode=rectangle" docs/demo.es.gif
```

## Licencia

[MIT](LICENSE) © 2026 Lukas Rojas

Los datos del clima son de [Open-Meteo.com](https://open-meteo.com/), con licencia [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). La isla los redondea y traduce sus códigos a íconos y descripciones. El buscador de ciudades usa datos de [GeoNames](https://www.geonames.org/).
