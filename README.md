<div align="center">

# PartPeek

**Click a STEP file in File Explorer and see it in 3D, right there in the preview pane.**

![Platform: Windows 10 and 11](https://img.shields.io/badge/platform-Windows%2010%20%7C%2011-0078D4)
![.NET Framework 4.8](https://img.shields.io/badge/.NET%20Framework-4.8-512BD4)
[![License: MIT](https://img.shields.io/badge/license-MIT-2ea44f)](LICENSE)

[Install](#installation) · [How it works](#how-it-works) · [Leggi in italiano](README.it.md)

![A STEP file selected in File Explorer, with its 3D model in the preview pane](docs/explorer-preview.png)

</div>

## Why

There are plenty of 3D viewers. What I missed was a quick look at a model **without opening anything**: Windows previews images and PDFs in File Explorer, but not STEP files. With a folder full of parts, finding the right one meant opening them one by one.

So I made this for my own work: select a file, see the part, move on to the next. If it is handy for you too, all the better.

## What you get

- **A real 3D preview, not a thumbnail.** Orbit, pan and zoom inside the preview pane.
- **The basics at a glance.** Overall dimensions, number of bodies, part colors, edges, wireframe and standard views.
- **Explorer stays safe.** The preview runs in its own process, so a heavy or broken file does not take Explorer down with it.
- **Your setup stays as it is.** No admin rights, and your default CAD program does not change.
- **Your files stay on your PC.** Models are read locally and are not uploaded anywhere.

| Format | In the preview pane |
|---|---|
| STEP (`.step`, `.stp`) | Interactive 3D |
| IGES (`.iges`, `.igs`) | Interactive 3D |
| Autodesk Fusion (`.f3d`, `.f3z`) | The picture Fusion saved in the file |
| iPhone photos (`.heic`, `.heif`) | The photo, with zoom, date and phone model |

Fusion keeps its geometry in a closed format, so a 3D preview of those files is not possible here.

HEIC photos are not CAD files, but they have the same problem: Windows shows them only with a paid extension. PartPeek decodes them on its own.

## Installation

1. Download `PartPeek-Setup-<version>.exe` from the [latest release](https://github.com/giacomo-piccinini/partpeek/releases/latest) and run it.
2. Close and reopen any File Explorer window, then press <kbd>Alt</kbd>+<kbd>P</kbd> if the preview pane is hidden.
3. Select a STEP or IGES file. If you have none at hand, try [`bearing-housing.step`](examples/bearing-housing.step).

PartPeek is installed for your user only, in `%LOCALAPPDATA%\Programs\PartPeek`. To remove it, uninstall it from the Windows settings like any other app.

The setup is not digitally signed, so Windows may show a "Windows protected your PC" message. If you downloaded it from this page, choose *More info → Run anyway*. You can also [build it yourself](#building-from-source).

**Requirements:** 64-bit (x64) Windows 10 or 11, .NET Framework 4.8 and the [WebView2 runtime](https://developer.microsoft.com/microsoft-edge/webview2/). Up-to-date systems normally have both already, and the setup tells you if something is missing.

## Controls

| Action | Input |
|---|---|
| Orbit / pan / zoom | Left drag / right drag / wheel |
| Fit, isometric view | <kbd>F</kbd> or <kbd>0</kbd> |
| Front / right / top view | <kbd>1</kbd> / <kbd>3</kbd> / <kbd>7</kbd> |
| Edges, wireframe | <kbd>E</kbd>, <kbd>W</kbd> |

For photos: drag to pan, wheel to zoom, double click or <kbd>1</kbd> for actual size, <kbd>F</kbd> to fit. In the window, <kbd>←</kbd> and <kbd>→</kbd> go through the HEIC photos in the folder.

In the preview pane, click the model or the photo first if the keys do not respond. The buttons are currently in Italian only.

## There is a window too

When the preview pane is too small, right-click a STEP, IGES or HEIC file and choose *Open with → PartPeek*. You can also start PartPeek from the Start menu and drag a file into it. The window opens BREP files (`.brep`, `.brp`) as well.

<div align="center">
<img src="docs/window.png" alt="The same model in the PartPeek window" width="640">
</div>

## How it works

```mermaid
flowchart LR
    A["File Explorer"] --> B["Preview handler<br>PartPeek.Core.dll"]
    B -->|starts| C["PartPeek.exe<br>--preview"]
    C -->|STEP, IGES| D["WebView2<br>OpenCascade + three.js"]
    C -->|HEIC| F["WebView2<br>libheif"]
    C -->|Fusion| E["Picture saved<br>in the file"]
```

The preview handler that Explorer loads is deliberately tiny. It only starts `PartPeek.exe`, which draws inside the preview pane from a separate process and closes when the pane goes away.

[OpenCascade](https://github.com/Open-Cascade-SAS/OCCT), compiled to WebAssembly by [occt-import-js](https://github.com/kovacsv/occt-import-js), converts the model to triangles. [three.js](https://threejs.org) draws them. Photos are decoded by [libheif](https://github.com/strukturag/libheif), also in WebAssembly.

| Path | Contents |
|---|---|
| `src/` | C# source: preview handler, application and WebView2 host |
| `web/` | The 3D view and the photo view, with its libraries in `web/vendor/` |
| `lib/` | .NET libraries used by the build |
| `examples/` | Sample model, made for this project |
| `installer/` | Setup definition for Inno Setup, including the registry entries |
| `build.ps1` | Compiles the app and creates the setup |

## Building from source

The app needs no SDK: `build.ps1` uses the C# compiler included in Windows. The setup is created with [Inno Setup 6](https://jrsoftware.org/isinfo.php), which you can get with `winget install JRSoftware.InnoSetup`.

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1 -Installer
```

The app is compiled into `app/` and the setup is saved in `dist/`. Without `-Installer`, only the app is compiled.

## Troubleshooting

- **No preview appears.** Close every Explorer window and try again. If that is not enough, sign out of Windows and back in.
- **The preview shows an error.** Look at `%USERPROFILE%\AppData\LocalLow\PartPeek\logs\preview.log`. The log stays on your PC, but it contains the paths of the files you previewed, so check it before sharing it.

## License

Released under the [MIT License](LICENSE). The bundled libraries keep their own licenses, listed in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

Autodesk and Fusion are trademarks of Autodesk, Inc. This project is not affiliated with or endorsed by Autodesk.
