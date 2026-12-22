# STEP Viewer

Visualizzatore leggero per file **STEP / STP / IGES / IGS** (OpenCascade in WebAssembly + three.js, dentro WebView2).

- `app\StepViewer.exe [file]` — apre un modello (anche trascinandolo nella finestra o con *Apri…*).
- Anteprima nel riquadro di Esplora file (Alt+P) per .step .stp .iges .igs.
- Anteprima anche per **Fusion .f3d / .f3z**: solo l'immagine che Fusion salva nel file (`Previews/small.png`; per gli .f3z quella del progetto principale indicato in `Manifest.json`). La geometria Fusion è in formato chiuso, quindi niente 3D. Fusion resta il programma che li apre. Le voci interne compresse con Zstandard si leggono con ZstdSharp (MIT, in `lib\` con le sue dipendenze System.Memory & co.).
- Tasti: F/0 inquadra · 1 fronte · 7 alto · 3 destra · E spigoli · W wireframe · O apri.

## Installazione (dopo il clone)
Su Windows 10/11 con .NET Framework 4.8 e il runtime WebView2 (già presenti di serie), da PowerShell nella cartella del repo:

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
powershell -ExecutionPolicy Bypass -File .\install.ps1
```

Poi chiudi e riapri Esplora file. La cartella `app\` è generata dalla build e non è nel repo.

## Comandi
- `build.ps1` — ricompila in `app\` con il compilatore C# già presente in Windows (nessun SDK).
- `install.ps1` — registra anteprima e voce "Apri con" **solo per l'utente corrente** (HKCU, niente admin). Non cambia il programma predefinito.
- `uninstall.ps1` — toglie tutto quello che ha messo `install.ps1`.

Se sposti la cartella, rilancia `install.ps1` (la registrazione punta a `app\StepViewer.Core.dll`).

L'anteprima gira in un processo separato (`StepViewer.exe --preview`): se il viewer si pianta, Esplora file non ne risente. L'anteprima gira a integrità bassa (sandbox di Explorer): profilo WebView2 e log stanno in `%USERPROFILE%\AppData\LocalLow\StepViewer`.


