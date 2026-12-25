# Registers PartPeek for the current user only (HKCU, no admin):
#  - Explorer preview pane handler for .step .stp .iges .igs (3D) and .f3d .f3z (Fusion picture)
#  - "Apri con > PartPeek" entry (the default program is NOT changed)
# Undo with uninstall.ps1.
$ErrorActionPreference = 'Stop'
$bin   = Join-Path $PSScriptRoot 'app'
$dll   = Join-Path $bin 'PartPeek.Core.dll'
$exe   = Join-Path $bin 'PartPeek.exe'
$clsid = '{4b3d7c1e-9a52-4f0e-8d6b-2c5e7f1a9b30}'
$iprev = '{8895b1c6-b41f-4c1c-a562-0d564250836f}'
$exts  = '.step', '.stp', '.iges', '.igs'
$previewOnly = '.f3d', '.f3z'
$C     = 'HKCU:\Software\Classes'

function Set-Key($path, $default, $values) {
    if (-not (Test-Path -LiteralPath $path)) { New-Item -Path $path -Force | Out-Null }
    if ($null -ne $default) { Set-Item -LiteralPath $path -Value $default }
    if ($values) { foreach ($k in $values.Keys) { New-ItemProperty -LiteralPath $path -Name $k -Value $values[$k] -PropertyType $(if ($values[$k] -is [int]) {'DWord'} else {'String'}) -Force | Out-Null } }
}

$asm = [Reflection.AssemblyName]::GetAssemblyName($dll).FullName

# COM class (in-proc .NET via mscoree), run by prevhost.exe
Set-Key "$C\CLSID\$clsid" 'PartPeek Preview Handler' @{ AppID = '{6d2b5079-2f0b-48dd-ab7f-97cec514d30b}'; DisableLowILProcessIsolation = 1 }
Set-Key "$C\CLSID\$clsid\InprocServer32" 'mscoree.dll' @{
    ThreadingModel = 'Apartment'; Class = 'PartPeek.StepPreviewHandler'; Assembly = $asm
    RuntimeVersion = 'v4.0.30319'; CodeBase = ([Uri]$dll).AbsoluteUri }
Set-Key "$C\CLSID\$clsid\ProgId" 'PartPeek.PreviewHandler' $null
Set-Key 'HKCU:\Software\Microsoft\Windows\CurrentVersion\PreviewHandlers' $null @{ $clsid = 'PartPeek Preview Handler' }

# App entry for "Apri con"
Set-Key "$C\Applications\PartPeek.exe" $null @{ FriendlyAppName = 'PartPeek' }
Set-Key "$C\Applications\PartPeek.exe\shell\open\command" "`"$exe`" `"%1`"" $null
Set-Key "$C\PartPeek.Model" 'Modello 3D STEP/IGES' $null
Set-Key "$C\PartPeek.Model\DefaultIcon" "`"$exe`",0" $null
Set-Key "$C\PartPeek.Model\shell\open\command" "`"$exe`" `"%1`"" $null
Set-Key "$C\PartPeek.Model\shellex\$iprev" $clsid $null

foreach ($e in $exts) {
    Set-Key "$C\$e\shellex\$iprev" $clsid $null
    Set-Key "$C\$e\OpenWithProgids" $null @{ 'PartPeek.Model' = '' }
}
# Fusion (.f3d .f3z): preview pane only (shows the picture saved in the file); Fusion stays the app
foreach ($e in $previewOnly) { Set-Key "$C\$e\shellex\$iprev" $clsid $null }

# Tell Explorer that associations changed
Add-Type -Namespace W -Name S -MemberDefinition '[DllImport("shell32.dll")] public static extern void SHChangeNotify(int e, int f, System.IntPtr a, System.IntPtr b);'
[W.S]::SHChangeNotify(0x08000000, 0, [IntPtr]::Zero, [IntPtr]::Zero)
"Installato per l'utente $env:USERNAME. Chiudi e riapri le finestre di Esplora file."

