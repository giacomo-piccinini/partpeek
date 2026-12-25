# Builds app\ with the .NET Framework compiler already in Windows (no SDK needed).
#   build.ps1              compile into app\
#   build.ps1 -Installer   also create dist\PartPeek-Setup-<version>.exe (needs Inno Setup 6)
param([string]$Out = 'app', [switch]$Installer)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$csc  = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$bin  = Join-Path $root $Out
New-Item -ItemType Directory -Force $bin | Out-Null

# A running preview (prevhost.exe) keeps PartPeek.Core.dll loaded: a loaded file can't be
# overwritten but can be renamed, so move locked files aside instead of failing.
Get-ChildItem -LiteralPath $bin -Filter '*.old-*' -File | ForEach-Object { Remove-Item -LiteralPath $_.FullName -ErrorAction SilentlyContinue }
$targets = @(Get-ChildItem "$root\lib" -File | ForEach-Object { $_.Name }) + 'PartPeek.Core.dll', 'PartPeek.exe'
foreach ($n in $targets) {
    $f = Join-Path $bin $n
    if (-not (Test-Path -LiteralPath $f)) { continue }
    try { Remove-Item -LiteralPath $f -Force -ErrorAction Stop }
    catch { Rename-Item -LiteralPath $f -NewName ("$n.old-" + (Get-Date -Format 'HHmmssfff')); "in uso, messo da parte: $n" }
}

Copy-Item "$root\lib\*" $bin -Force
$refs = @("/r:$bin\Microsoft.Web.WebView2.Core.dll", "/r:$bin\Microsoft.Web.WebView2.WinForms.dll",
          '/r:System.Windows.Forms.dll', '/r:System.Drawing.dll')

& $csc /nologo /target:library /optimize+ /out:"$bin\PartPeek.Core.dll" @refs "$root\src\StepView.cs" "$root\src\PreviewHandler.cs"
if ($LASTEXITCODE) { throw 'build dll failed' }
& $csc /nologo /target:winexe /optimize+ /out:"$bin\PartPeek.exe" @refs "/r:$bin\PartPeek.Core.dll" '/r:System.IO.Compression.dll' "/r:$bin\ZstdSharp.dll" "$root\src\App.cs"
if ($LASTEXITCODE) { throw 'build exe failed' }

if (Test-Path "$bin\web") { Remove-Item "$bin\web" -Recurse -Force }
Copy-Item "$root\web" "$bin\web" -Recurse
Remove-Item "$bin\web\_test*" -ErrorAction SilentlyContinue
Get-ChildItem $bin -Recurse -File | Unblock-File
"Build OK -> $bin"

if ($Installer) {
    $iscc = "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe", "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe" |
        Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
    if (-not $iscc) { throw 'Inno Setup 6 not found. Install it with: winget install JRSoftware.InnoSetup' }
    & $iscc /Q "/DBuild=$bin" "$root\installer\PartPeek.iss"
    if ($LASTEXITCODE) { throw 'installer build failed' }
    Get-ChildItem "$root\dist" -Filter *.exe | ForEach-Object { "Installer -> $($_.FullName)" }
}
