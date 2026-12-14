**English** | [Español](README.es.md)

# DynamicIsland for Windows 11

[![CI](https://github.com/lvks111/DynamicIsland-win11/actions/workflows/ci.yml/badge.svg)](https://github.com/lvks111/DynamicIsland-win11/actions/workflows/ci.yml)
[![Latest release](https://img.shields.io/github/v/release/lvks111/DynamicIsland-win11?label=release)](https://github.com/lvks111/DynamicIsland-win11/releases/latest)
[![MIT license](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)

The iPhone's Dynamic Island at the top of your monitor: a black pill that shows what is going on and changes shape with spring animations.

![DynamicIsland demo: music, song change, volume, headphones, timer in the bubble, file shelf, and paused music giving way to the weather, and the control center](docs/demo.gif)

## Features

- **Music**: cover, title, artist, progress and controls for any app that uses the Windows media controls (Spotify, YouTube in the browser, etc.). The bars move with the real audio of that app, not with a canned animation. After 5 minutes paused it steps aside, and it comes back as soon as it plays again (configurable).
- **Volume with the wheel**: turn the wheel over the island to change the volume; middle-click to mute. Using the volume keys shows a notice on the island.
- **Headphone battery**: when you connect Bluetooth headphones, their name appears with a battery ring; the island also tells you when they disconnect and when they drop to 20% and 10%. With music playing, the battery is shown next to the controls too. With AirPods it shows each earbud and the case, and whether they are charging. Headphones that don't report their battery are shown without a percentage.
- **Microphone indicator**: an orange dot when an app is using the microphone, with its name when you hover.
- **Stopwatch and timer**: start them from the control center (right-click) or from the system tray. If there is music, they go to a bubble next to the island; when the timer ends, the island expands, pulses and plays an alarm.
- **Interactive bubble**: hover over the bubble to see its activity in full, or click to pin it.
- **File shelf**: drag files, folders, text, links or browser images to the island to keep them at hand (up to 12), and drag them to another app later. The list survives restarts.
- **Weather**: when the island is empty, hover to see the temperature, the high and low of the day, and the next 4 hours. It warns you if it is going to rain within the hour. Choose your city in the settings.
- **Control center**: right-click the island for round buttons, like on the iPhone: mute the microphone, audio output, power mode, keep awake, dark mode, game mode, stopwatch and timer. Choose which ones appear and in what order.
- **Game mode**: when a game goes full screen, it switches to best performance and silences the notices you don't need; 10 seconds after you leave the game, everything goes back to how it was.
- **Full screen**: it hides during full-screen games, videos and presentations, and only comes back for alerts (configurable).
- **Multiple monitors**: on the primary one, pinned to one, or following the active window. It stays sharp on monitors with different scales.
- **English and Spanish**: in the language of Windows, or in the one you choose.
- **Settings**: a window to choose the size of the island, its animation, its delays and which activities to use, with every change visible right away.
- **Lightweight**: it doesn't take the focus from the active window, and it uses no CPU when there is nothing to show.

## What's new in 0.6.0

- **Control center**: right-click now turns the island into a grid of round buttons. White means on, gray means off.
  - **Mute microphone**: mutes the default microphone. While it is muted, the island shows a small red crossed-out microphone. If you mute it from another app, the button follows.
  - **Audio output**: lists the active speakers, headphones and monitors, and makes the one you choose the default.
  - **Power**: cycles through Best efficiency, Balanced and Best performance (or through your power plans, if the PC has no power modes).
  - **Keep awake**: keeps the screen on and the PC from sleeping, with no limit or for 1, 2 or 4 hours (the arrow next to the button). A cup on the island tells you it is on.
  - **Dark mode**: switches Windows between dark and light.
  - **Game mode**, **Stopwatch** and **Timer**.
- **Game mode**: it turns on by itself when a game goes full screen (browsers, video players and PowerPoint don't count, and you can edit that list). It switches to best performance and silences the weather, rain, headphone and song notices; the timer alert and low battery still show. It turns off 10 seconds after you leave the game, so an Alt+Tab doesn't stop it, and puts the previous power mode back, even if the island was closed or crashed in between.
- **Two new sections in Settings**: **Control center**, to choose the buttons and their order, and **Game mode**. The buttons you turn off use nothing.

## What's new in 0.5.3

- **In the Start menu**: the first time it opens, the island adds its shortcut to the Start menu, so you can find it by searching. If you move the app, the shortcut follows it the next time you open it. To remove it, turn off **Show in the Start menu** in Settings → General.

## What's new in 0.5.2

- **Paused music steps aside**: after a while paused (5 minutes by default), the music leaves the island and the weather shows again. It comes back right away when it plays again, from the app or the keyboard, and the wheel keeps changing the volume meanwhile. Choose 1, 5 or 15 minutes, or never, in Settings → Behavior.

## What's new in 0.5.1

- **City search**: after choosing a city, clicking the box lets you type another one right away, instead of inserting the text in the middle of the name.
- **Long city names** are shown from the beginning.
- **Screen readers** say the name of each city and monitor in the lists.

## What's new in 0.5.0

- **In English and Spanish**: the island, the tray menu, the settings, the notices and the weather. It uses the language of Windows: Spanish if Windows is in Spanish, and English in any other case.
- **Language setting**: choose Automatic, English or Español under **General**. It applies right away, without restarting.
- **Times and percentages in the format of each language**: "3:05 PM" and "80%" in English, "15:05" and "80 %" in Spanish.

Settings from previous versions are kept.

![Settings window, in the General section](docs/settings.png)

## Download and install

1. Download one of the two versions from the [latest release](https://github.com/lvks111/DynamicIsland-win11/releases/latest):
   - **Full** (`DynamicIsland-<version>-win-x64.zip`, ~71 MB): needs nothing else, .NET is included.
   - **Lite** (`DynamicIsland-<version>-win-x64-lite.zip`, ~8 MB): requires the [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0) (x64).
2. Unzip it into a folder, for example `C:\Programs\DynamicIsland`.
3. Open `DynamicIsland.exe`.

> **Windows SmartScreen warning.** The `.exe` isn't digitally signed, so the first time Windows may show "Windows protected your PC". To open it anyway, click **More info** → **Run anyway**. If you would rather not, you can [build it yourself](#build-from-source).

To open it when you sign in, turn on **Start with Windows** in the settings or in the tray menu. If you move the folder later, the island fixes the path by itself the next time you open it.

The island also adds a shortcut to the Start menu. Before deleting the app, turn off **Show in the Start menu** and **Start with Windows** in the settings so that nothing is left behind.

## Usage

| Action | What it does |
|---|---|
| Hover | Expands the island: music controls, stopwatch or timer buttons, or the weather if there is nothing else |
| Click the song | Brings the app that is playing to the front |
| Right-click | Opens the control center; right-click again, or move the mouse away, to close it. The timer button offers 1, 5, 10, 25 min, or a custom time with the wheel |
| Mouse wheel | Turns the volume up or down |
| Middle-click | Mutes or unmutes |
| Hover over the bubble | Shows the activity in the bubble in full; click to pin it |
| Drop something on the island | Keeps it on the file shelf |
| Drag a thumbnail out | Copies the file; with Shift, moves it. It is then removed from the island (when copying, this is configurable) |
| Click a thumbnail | Opens it; right-click to show it in its folder or remove it |
| Wheel over the file shelf | Scrolls the row, without changing the volume |
| Tray icon | Settings, stopwatch, timer, full screen, monitor, file shelf, start with Windows and about |

### Settings

| Section | What you can change |
|---|---|
| General | Language, start with Windows, shortcut in the Start menu, monitor and full screen |
| Appearance | Size (80 to 130%), distance from the edge, bounce and speed. The island expands for a moment to show each change |
| Behavior | Delays to expand and collapse, wheel and volume step, whether a click opens the app that is playing, and when to hide paused music |
| Activities | Music, volume, microphone, headphones, stopwatch and timer, and file shelf. The ones you turn off stop working completely, they aren't just hidden |
| Control center | Which buttons appear and in what order |
| Game mode | Turn on automatically, best performance, silence notices, and the apps that are not games |
| Weather | Whether to show it, city, rain warning and temperature always visible |
| About | Version, repository, log folder and restoring the defaults |

## Performance

Measured on Windows 11, with a 1920x1080 monitor and the `.exe` files from the release:

| Situation | CPU (of one core) |
|---|---|
| Nothing to show | 0% |
| Music playing, compact island | 0.8 – 2% |
| Timer running, compact | ~1.6% |
| Timer running, expanded | ~0.4% |
| Hidden by full screen, with music | 0% |

| Memory at rest | Full | Lite |
|---|---|---|
| Private memory | ~68 MB | ~67 MB |
| Working set | ~139 MB | ~137 MB |

Timers are computed with a high-precision clock and only redraw once per second; the animations use custom springs that stop when they reach their target, and full-screen detection reacts to Windows events instead of polling.

## Architecture

```mermaid
flowchart LR
    subgraph Services
        Media["MediaService<br/>media controls"]
        Audio["AudioMeter / VolumeService<br/>WASAPI"]
        Privacy["PrivacyService<br/>microphone"]
        Bluetooth["BluetoothBatteryService<br/>headphones"]
        Weather["WeatherService<br/>Open-Meteo"]
        Screen["ScreenCoordinator<br/>active window and monitors"]
    end

    subgraph Activities
        Music[Music]
        Volume[Volume]
        Headphones[Headphones]
        Timers[Stopwatch and timer]
        Alert[Alert and control center]
        Shelf[File shelf]
        Forecast[Weather and rain warning]
    end

    Media --> Music
    Audio --> Music
    Audio --> Volume
    Bluetooth --> Headphones
    Weather --> Forecast
    Music & Volume & Headphones & Timers & Alert & Shelf & Forecast --> Controller[IslandController<br/>priorities]
    Controller --> Window[IslandWindow<br/>pill and bubble]
    Privacy --> Window
    Screen --> Window
```

Anything that can take up the island is an **activity** (`IIslandActivity`) with a priority. `IslandController` decides which one goes in the pill and which one in the bubble, and `IslandWindow` only animates the transition, without knowing what it is about. Adding a new activity doesn't require touching the window.

## Build from source

Requirements: Windows 10 or 11 and the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) or later.

```powershell
git clone https://github.com/lvks111/DynamicIsland-win11.git
cd DynamicIsland-win11
dotnet build
dotnet test
dotnet run --project src/DynamicIsland
```

To produce the same `.exe` as the release:

```powershell
dotnet publish src/DynamicIsland -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none -o publish
```

The file shelf only stores the path of each file, in `%AppData%\DynamicIsland\shelf.json`. Text and images that didn't exist as a file are created in the `shelf` folder next to it, and deleted when you remove them.

The last weather is stored in `%AppData%\DynamicIsland\weather.json`, to show it right away when the island opens. The weather is the only thing that uses the internet: Open-Meteo receives the coordinates of the chosen city and whatever you type in the city search. When it is off, the island makes no network requests.

Each `v*` tag publishes a release automatically with GitHub Actions. Unhandled errors are logged in `%AppData%\DynamicIsland\logs`.

## Roadmap

- A more reliable camera indicator on every version of Windows.
- More activities: computer battery and charging, calls, notifications and sharing files between computers.

## Translations

The texts are in `src/DynamicIsland/Resources`: `Strings.resx` (English) and `Strings.es.resx` (Spanish). A test checks that both files have the same keys.

## Recording the demo

The GIF records itself, with fake data, the real animations and the texts in the language of Windows. `--demo` plays a 43.5-second sequence over a plain background, without using the computer's music, volume or microphone; `--demo-loop` repeats it until a click or a key press.

```powershell
dotnet run --project src/DynamicIsland -c Release -- --demo-loop

# In another terminal, with ffmpeg and a 1920x1080 monitor at 100%:
ffmpeg -f gdigrab -framerate 30 -draw_mouse 0 -offset_x 600 -offset_y 0 -video_size 720x240 -t 90 -i desktop -c:v libx264rgb -qp 0 demo.mkv

# -ss: the second when a full pass starts.
ffmpeg -ss 44.8 -t 43.5 -i demo.mkv -filter_complex "fps=30,split[a][b];[a]palettegen[p];[b][p]paletteuse=dither=bayer:bayer_scale=4:diff_mode=rectangle" docs/demo.gif
```

## License

[MIT](LICENSE) © 2026 Lukas Rojas

Weather data by [Open-Meteo.com](https://open-meteo.com/), licensed under [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). The island rounds it and translates its codes into icons and descriptions. The city search uses data from [GeoNames](https://www.geonames.org/).
