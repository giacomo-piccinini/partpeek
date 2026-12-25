<div align="center">

# STEP Viewer

**Clicchi un file STEP in Esplora file e lo vedi in 3D, direttamente nel riquadro di anteprima.**

![Piattaforma: Windows 10 e 11](https://img.shields.io/badge/piattaforma-Windows%2010%20%7C%2011-0078D4)
![.NET Framework 4.8](https://img.shields.io/badge/.NET%20Framework-4.8-512BD4)
[![Licenza: MIT](https://img.shields.io/badge/licenza-MIT-2ea44f)](LICENSE)

[Installazione](#installazione) · [Comandi](#comandi) · [Read in English](README.md)

![Un file STEP selezionato in Esplora file, con il modello 3D nel riquadro di anteprima](docs/explorer-preview.png)

</div>

## Perché

Di visualizzatori 3D ce ne sono tantissimi. A me mancava un'occhiata veloce al modello **senza aprire niente**: Esplora file mostra l'anteprima di immagini e PDF, ma non dei file STEP. Con una cartella piena di pezzi, trovare quello giusto voleva dire aprirli uno per uno.

Così me lo sono fatto, per il mio lavoro: selezioni un file, vedi il pezzo, passi al successivo. Se è comodo anche a qualcun altro, tanto meglio.

## Cosa fa

- **Un'anteprima 3D vera, non una miniatura.** Ruoti, sposti e ingrandisci il modello dentro il riquadro.
- **L'essenziale a colpo d'occhio.** Ingombri, numero di corpi, colori delle parti, spigoli, wireframe e viste standard.
- **Esplora file resta al sicuro.** L'anteprima gira in un processo separato: un file pesante o rovinato non blocca Esplora file.
- **Il PC resta configurato com'era.** Non servono diritti di amministratore e il CAD predefinito non cambia.
- **I file restano sul tuo PC.** I modelli vengono letti in locale e non vengono caricati da nessuna parte.

| Formato | Nel riquadro di anteprima |
|---|---|
| STEP (`.step`, `.stp`) | 3D interattivo |
| IGES (`.iges`, `.igs`) | 3D interattivo |
| Autodesk Fusion (`.f3d`, `.f3z`) | L'immagine che Fusion ha salvato nel file |

Fusion salva la geometria in un formato chiuso, quindi per quei file qui l'anteprima 3D non è possibile.

## Installazione

Servono Windows 10 o 11 a 64 bit, .NET Framework 4.8 e il [runtime WebView2](https://developer.microsoft.com/microsoft-edge/webview2/). Sui sistemi aggiornati di solito ci sono già entrambi. Non c'è nessun SDK da installare: la build usa il compilatore C# incluso in Windows.

1. Clona il repository, oppure scarica lo ZIP ed estrailo. Scegli una cartella definitiva, perché Esplora file carica l'anteprima da lì.
2. Apri PowerShell in quella cartella ed esegui:

   ```powershell
   powershell -ExecutionPolicy Bypass -File .\build.ps1
   powershell -ExecutionPolicy Bypass -File .\install.ps1
   ```

3. Chiudi e riapri Esplora file, poi premi <kbd>Alt</kbd>+<kbd>P</kbd> per mostrare il riquadro di anteprima.

Per provarlo, seleziona [`examples/bearing-housing.step`](examples/bearing-housing.step). Se poi sposti la cartella, riesegui `install.ps1` dalla nuova posizione.

<details>
<summary><b>Disinstallazione</b></summary>

```powershell
powershell -ExecutionPolicy Bypass -File .\uninstall.ps1
```

Lo script toglie le voci di registro e chiude le anteprime aperte. Poi puoi eliminare la cartella del progetto e quelle di cache e log: `%LOCALAPPDATA%\StepViewer` e `%USERPROFILE%\AppData\LocalLow\StepViewer`.

</details>

## Comandi

| Azione | Comando |
|---|---|
| Ruota / sposta / zoom | Trascina col sinistro / col destro / rotella |
| Inquadra, vista isometrica | <kbd>F</kbd> o <kbd>0</kbd> |
| Vista fronte / destra / alto | <kbd>1</kbd> / <kbd>3</kbd> / <kbd>7</kbd> |
| Spigoli, wireframe | <kbd>E</kbd>, <kbd>W</kbd> |

Nel riquadro di anteprima, se i tasti non rispondono clicca prima sul modello.

## C'è anche la finestra

Quando il riquadro è troppo piccolo, clicca col destro su un file STEP o IGES e scegli *Apri con → STEP Viewer*. Puoi anche avviare `app\StepViewer.exe` e trascinarci dentro un file. La finestra apre anche i file BREP (`.brep`, `.brp`).

<div align="center">
<img src="docs/window.png" alt="Lo stesso modello nella finestra di STEP Viewer" width="640">
</div>

Il funzionamento interno e la risoluzione dei problemi sono descritti nel [README in inglese](README.md#how-it-works).

## Licenza

Distribuito con [licenza MIT](LICENSE). Le librerie incluse mantengono le proprie licenze, elencate in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

Autodesk e Fusion sono marchi di Autodesk, Inc. Il progetto non è affiliato ad Autodesk né approvato da Autodesk.
