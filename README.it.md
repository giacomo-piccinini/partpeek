<div align="center">

# PartPeek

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
| Foto dell'iPhone (`.heic`, `.heif`) | La foto, con zoom, data e modello del telefono |

Fusion salva la geometria in un formato chiuso, quindi per quei file qui l'anteprima 3D non è possibile.

Le foto HEIC non sono file CAD, ma hanno lo stesso problema: Windows le mostra solo con un'estensione a pagamento. PartPeek le decodifica da solo.

## Installazione

1. Scarica `PartPeek-Setup-<versione>.exe` dall'[ultima release](https://github.com/giacomo-piccinini/partpeek/releases/latest) e avvialo.
2. Chiudi e riapri le finestre di Esplora file, poi premi <kbd>Alt</kbd>+<kbd>P</kbd> se il riquadro di anteprima è nascosto.
3. Seleziona un file STEP o IGES. Se non ne hai uno sottomano, prova [`bearing-housing.step`](examples/bearing-housing.step).

PartPeek si installa solo per il tuo utente, in `%LOCALAPPDATA%\Programs\PartPeek`. Per toglierlo, disinstallalo dalle impostazioni di Windows come qualsiasi altra app.

Il programma di installazione non ha una firma digitale, quindi Windows può mostrare il messaggio "PC protetto da Windows". Se l'hai scaricato da questa pagina, scegli *Ulteriori informazioni → Esegui comunque*. In alternativa puoi [compilarlo da te](README.md#building-from-source).

**Requisiti:** Windows 10 o 11 a 64 bit (x64), .NET Framework 4.8 e il [runtime WebView2](https://developer.microsoft.com/microsoft-edge/webview2/). Sui sistemi aggiornati di solito ci sono già entrambi, e l'installazione ti avvisa se manca qualcosa.

## Comandi

| Azione | Comando |
|---|---|
| Ruota / sposta / zoom | Trascina col sinistro / col destro / rotella |
| Inquadra, vista isometrica | <kbd>F</kbd> o <kbd>0</kbd> |
| Vista fronte / destra / alto | <kbd>1</kbd> / <kbd>3</kbd> / <kbd>7</kbd> |
| Spigoli, wireframe | <kbd>E</kbd>, <kbd>W</kbd> |

Per le foto: trascina per spostarti, rotella per lo zoom, doppio clic o <kbd>1</kbd> per le dimensioni reali, <kbd>F</kbd> per adattare. Nella finestra, <kbd>←</kbd> e <kbd>→</kbd> scorrono le foto HEIC della cartella.

Nel riquadro di anteprima, se i tasti non rispondono clicca prima sul modello o sulla foto.

## C'è anche la finestra

Quando il riquadro è troppo piccolo, clicca col destro su un file STEP, IGES o HEIC e scegli *Apri con → PartPeek*. Puoi anche avviare PartPeek dal menu Start e trascinarci dentro un file. La finestra apre anche i file BREP (`.brep`, `.brp`).

<div align="center">
<img src="docs/window.png" alt="Lo stesso modello nella finestra di PartPeek" width="640">
</div>

Il funzionamento interno, la compilazione e la risoluzione dei problemi sono descritti nel [README in inglese](README.md#how-it-works).

## Licenza

Distribuito con [licenza MIT](LICENSE). Le librerie incluse mantengono le proprie licenze, elencate in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

Autodesk e Fusion sono marchi di Autodesk, Inc. Il progetto non è affiliato ad Autodesk né approvato da Autodesk.
