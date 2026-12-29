; PartPeek installer (Inno Setup 6). Built by: build.ps1 -Installer
; Installs for the current user only: no administrator rights, everything under HKCU.

#define AppName   "PartPeek"
#define AppUrl    "https://github.com/giacomo-piccinini/partpeek"
#ifndef Build
  #define Build   "..\app"
#endif
#define Version   GetVersionNumbersString(Build + "\PartPeek.Core.dll")
#define ShortVersion Copy(Version, 1, RPos(".", Version) - 1)
#define Clsid     "{{4b3d7c1e-9a52-4f0e-8d6b-2c5e7f1a9b30}"
#define Preview   "{{8895b1c6-b41f-4c1c-a562-0d564250836f}"
#define Classes   "Software\Classes"

[Setup]
AppId={{B0B6E0C5-3E0B-4B0F-9E39-6B1D0E6C7A52}
AppName={#AppName}
AppVersion={#ShortVersion}
AppVerName={#AppName} {#ShortVersion}
AppPublisher=Giacomo Piccinini
AppPublisherURL={#AppUrl}
AppSupportURL={#AppUrl}/issues
AppUpdatesURL={#AppUrl}/releases
VersionInfoVersion={#Version}
DefaultDirName={autopf}\{#AppName}
PrivilegesRequired=lowest
MinVersion=10.0
ArchitecturesAllowed=x64os
ArchitecturesInstallIn64BitMode=x64os
DisableProgramGroupPage=yes
OutputDir=..\dist
OutputBaseFilename={#AppName}-Setup-{#ShortVersion}
UninstallDisplayName={#AppName}
UninstallDisplayIcon={app}\PartPeek.exe
WizardStyle=modern
ShowLanguageDialog=auto
Compression=lzma2/max
SolidCompression=yes
ChangesAssociations=yes
CloseApplications=no

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "it"; MessagesFile: "compiler:Languages\Italian.isl"

[CustomMessages]
en.ModelType=3D model (STEP/IGES)
it.ModelType=Modello 3D STEP/IGES
en.PhotoType=HEIC photo
it.PhotoType=Foto HEIC
en.NeedDotNet=PartPeek needs .NET Framework 4.8 or later. Install it from Microsoft, then run this setup again.
it.NeedDotNet=PartPeek richiede .NET Framework 4.8 o successivo. Installalo dal sito Microsoft, poi riavvia questo programma.
en.NeedWebView=The Microsoft Edge WebView2 runtime was not found. PartPeek will be installed, but 3D previews need it. You can download it from:%n%nhttps://developer.microsoft.com/microsoft-edge/webview2/
it.NeedWebView=Il runtime Microsoft Edge WebView2 non è presente. PartPeek verrà installato, ma le anteprime 3D ne hanno bisogno. Puoi scaricarlo da:%n%nhttps://developer.microsoft.com/microsoft-edge/webview2/
en.HowTo=To see a model, select a STEP or IGES file in File Explorer. HEIC photos work the same way. If the preview pane is hidden, press Alt+P. Explorer windows that are already open must be closed and reopened.
it.HowTo=Per vedere un modello, seleziona un file STEP o IGES in Esplora file. Lo stesso vale per le foto HEIC. Se il riquadro di anteprima è nascosto, premi Alt+P. Le finestre di Esplora file già aperte vanno chiuse e riaperte.

[Files]
Source: "{#Build}\*"; DestDir: "{app}"; Excludes: "*.old-*"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "..\LICENSE"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\THIRD-PARTY-NOTICES.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\licenses\*"; DestDir: "{app}\licenses"; Flags: ignoreversion

[InstallDelete]
Type: filesandordirs; Name: "{app}\web"

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\PartPeek.exe"

[Registry]
; Preview handler: .NET COM class loaded by Explorer's prevhost.exe
Root: HKCU; Subkey: "{#Classes}\CLSID\{#Clsid}"; ValueType: string; ValueData: "PartPeek Preview Handler"; Flags: uninsdeletekey
Root: HKCU; Subkey: "{#Classes}\CLSID\{#Clsid}"; ValueType: string; ValueName: "AppID"; ValueData: "{{6d2b5079-2f0b-48dd-ab7f-97cec514d30b}"
Root: HKCU; Subkey: "{#Classes}\CLSID\{#Clsid}"; ValueType: dword; ValueName: "DisableLowILProcessIsolation"; ValueData: "1"
Root: HKCU; Subkey: "{#Classes}\CLSID\{#Clsid}\InprocServer32"; ValueType: string; ValueData: "mscoree.dll"
Root: HKCU; Subkey: "{#Classes}\CLSID\{#Clsid}\InprocServer32"; ValueType: string; ValueName: "ThreadingModel"; ValueData: "Apartment"
Root: HKCU; Subkey: "{#Classes}\CLSID\{#Clsid}\InprocServer32"; ValueType: string; ValueName: "Class"; ValueData: "PartPeek.StepPreviewHandler"
Root: HKCU; Subkey: "{#Classes}\CLSID\{#Clsid}\InprocServer32"; ValueType: string; ValueName: "Assembly"; ValueData: "PartPeek.Core, Version={#Version}, Culture=neutral, PublicKeyToken=null"
Root: HKCU; Subkey: "{#Classes}\CLSID\{#Clsid}\InprocServer32"; ValueType: string; ValueName: "RuntimeVersion"; ValueData: "v4.0.30319"
Root: HKCU; Subkey: "{#Classes}\CLSID\{#Clsid}\InprocServer32"; ValueType: string; ValueName: "CodeBase"; ValueData: "{code:CodeBase}"
Root: HKCU; Subkey: "{#Classes}\CLSID\{#Clsid}\ProgId"; ValueType: string; ValueData: "PartPeek.PreviewHandler"
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\PreviewHandlers"; ValueType: string; ValueName: "{#Clsid}"; ValueData: "PartPeek Preview Handler"; Flags: uninsdeletevalue

; "Open with > PartPeek": the default program is not changed
Root: HKCU; Subkey: "{#Classes}\Applications\PartPeek.exe"; ValueType: string; ValueName: "FriendlyAppName"; ValueData: "PartPeek"; Flags: uninsdeletekey
Root: HKCU; Subkey: "{#Classes}\Applications\PartPeek.exe\shell\open\command"; ValueType: string; ValueData: """{app}\PartPeek.exe"" ""%1"""
Root: HKCU; Subkey: "{#Classes}\PartPeek.Model"; ValueType: string; ValueData: "{cm:ModelType}"; Flags: uninsdeletekey
Root: HKCU; Subkey: "{#Classes}\PartPeek.Model\DefaultIcon"; ValueType: string; ValueData: """{app}\PartPeek.exe"",0"
Root: HKCU; Subkey: "{#Classes}\PartPeek.Model\shell\open\command"; ValueType: string; ValueData: """{app}\PartPeek.exe"" ""%1"""
Root: HKCU; Subkey: "{#Classes}\PartPeek.Model\shellex\{#Preview}"; ValueType: string; ValueData: "{#Clsid}"
Root: HKCU; Subkey: "{#Classes}\PartPeek.Photo"; ValueType: string; ValueData: "{cm:PhotoType}"; Flags: uninsdeletekey
Root: HKCU; Subkey: "{#Classes}\PartPeek.Photo\DefaultIcon"; ValueType: string; ValueData: "%SystemRoot%\System32\imageres.dll,-72"
Root: HKCU; Subkey: "{#Classes}\PartPeek.Photo\shell\open\command"; ValueType: string; ValueData: """{app}\PartPeek.exe"" ""%1"""
Root: HKCU; Subkey: "{#Classes}\PartPeek.Photo\shellex\{#Preview}"; ValueType: string; ValueData: "{#Clsid}"

; File types. The preview keys are removed in [Code], and only if they still point to PartPeek.
#dim Exts[8] {".step", ".stp", ".iges", ".igs", ".heic", ".heif", ".f3d", ".f3z"}
#define I
#sub PreviewKey
Root: HKCU; Subkey: "{#Classes}\{#Exts[I]}\shellex\{#Preview}"; ValueType: string; ValueData: "{#Clsid}"
#endsub
#sub OpenWithKey
Root: HKCU; Subkey: "{#Classes}\{#Exts[I]}\OpenWithProgids"; ValueType: string; ValueName: "{#I < 4 ? "PartPeek.Model" : "PartPeek.Photo"}"; ValueData: ""; Flags: uninsdeletevalue
#endsub
#for {I = 0; I < 8; I++} PreviewKey
; Fusion files (the last two) get the preview only: Fusion stays the program that opens them
#for {I = 0; I < 6; I++} OpenWithKey

[UninstallDelete]
; Browser cache and local log, created while the app runs
Type: filesandordirs; Name: "{localappdata}\PartPeek"
Type: filesandordirs; Name: "{%USERPROFILE}\AppData\LocalLow\PartPeek"

[Code]
const
  Clsid = '{4b3d7c1e-9a52-4f0e-8d6b-2c5e7f1a9b30}';
  Preview = '{8895b1c6-b41f-4c1c-a562-0d564250836f}';
  WebView2 = 'Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}';

{ .NET looks for the file exactly as written here: percent-encoding would break paths with spaces or accents. }
function CodeBase(Param: String): String;
begin
  Result := ExpandConstant('{app}\PartPeek.Core.dll');
  StringChangeEx(Result, '\', '/', True);
  Result := 'file:///' + Result;
end;

function HasWebView2: Boolean;
var
  V: String;
begin
  Result := (RegQueryStringValue(HKLM32, 'SOFTWARE\' + WebView2, 'pv', V)
          or RegQueryStringValue(HKCU, 'Software\' + WebView2, 'pv', V))
          and (V <> '') and (V <> '0.0.0.0');
end;

{ Explorer's preview host keeps the DLL loaded. Explorer starts a new one when it needs it. }
procedure StopPreviews;
var
  R: Integer;
begin
  Exec(ExpandConstant('{sys}\taskkill.exe'), '/F /IM PartPeek.exe', '', SW_HIDE, ewWaitUntilTerminated, R);
  Exec(ExpandConstant('{sys}\taskkill.exe'), '/F /IM prevhost.exe', '', SW_HIDE, ewWaitUntilTerminated, R);
  Sleep(500);
end;

function InitializeSetup: Boolean;
begin
  Result := IsDotNetInstalled(net48, 0);
  if not Result then
    SuppressibleMsgBox(CustomMessage('NeedDotNet'), mbError, MB_OK, IDOK)
  else if not HasWebView2 then
    SuppressibleMsgBox(CustomMessage('NeedWebView'), mbInformation, MB_OK, IDOK);
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  StopPreviews;
  Result := '';
end;

procedure CurPageChanged(CurPageID: Integer);
begin
  if CurPageID = wpFinished then
    WizardForm.FinishedLabel.Caption := CustomMessage('HowTo');
end;

procedure RemovePreviewKey(Ext: String);
var
  Shellex, V: String;
begin
  Shellex := 'Software\Classes\' + Ext + '\shellex';
  if RegQueryStringValue(HKCU, Shellex + '\' + Preview, '', V) and (CompareText(V, Clsid) = 0) then
    RegDeleteKeyIncludingSubkeys(HKCU, Shellex + '\' + Preview);
  RegDeleteKeyIfEmpty(HKCU, Shellex);
end;

procedure CurUninstallStepChanged(Step: TUninstallStep);
begin
  if Step = usUninstall then
  begin
    StopPreviews;
    RemovePreviewKey('.step');
    RemovePreviewKey('.stp');
    RemovePreviewKey('.iges');
    RemovePreviewKey('.igs');
    RemovePreviewKey('.heic');
    RemovePreviewKey('.heif');
    RemovePreviewKey('.f3d');
    RemovePreviewKey('.f3z');
  end;
end;
