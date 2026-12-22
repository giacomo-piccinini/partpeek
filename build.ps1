# Builds bin\ with the .NET Framework compiler already in Windows (no SDK needed).
param([string]$Out = 'app')
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$csc  = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$bin  = Join-Path $root $Out
New-Item -ItemType Directory -Force $bin | Out-Null

# A running preview (prevhost.exe) keeps StepViewer.Core.dll loaded: a loaded file can't be
# overwritten but can be renamed, so move locked files aside instead of failing.
Get-ChildItem -LiteralPath $bin -Filter '*.old-*' -File | ForEach-Object { Remove-Item -LiteralPath $_.FullName -ErrorAction SilentlyContinue }
$targets = @(Get-ChildItem "$root\lib" -File | ForEach-Object { $_.Name }) + 'StepViewer.Core.dll', 'StepViewer.exe'
foreach ($n in $targets) {
    $f = Join-Path $bin $n
    if (-not (Test-Path -LiteralPath $f)) { continue }
    try { Remove-Item -LiteralPath $f -Force -ErrorAction Stop }
    catch { Rename-Item -LiteralPath $f -NewName ("$n.old-" + (Get-Date -Format 'HHmmssfff')); "in uso, messo da parte: $n" }
}

Copy-Item "$root\lib\*" $bin -Force
$refs = @("/r:$bin\Microsoft.Web.WebView2.Core.dll", "/r:$bin\Microsoft.Web.WebView2.WinForms.dll",
          '/r:System.Windows.Forms.dll', '/r:System.Drawing.dll')

& $csc /nologo /target:library /optimize+ /out:"$bin\StepViewer.Core.dll" @refs "$root\src\StepView.cs" "$root\src\PreviewHandler.cs"
if ($LASTEXITCODE) { throw 'build dll failed' }
& $csc /nologo /target:winexe /optimize+ /out:"$bin\StepViewer.exe" @refs "/r:$bin\StepViewer.Core.dll" '/r:System.IO.Compression.dll' "/r:$bin\ZstdSharp.dll" "$root\src\App.cs"
if ($LASTEXITCODE) { throw 'build exe failed' }

if (Test-Path "$bin\web") { Remove-Item "$bin\web" -Recurse -Force }
Copy-Item "$root\web" "$bin\web" -Recurse
Remove-Item "$bin\web\_test*" -ErrorAction SilentlyContinue
Get-ChildItem $bin -Recurse -File | Unblock-File
"Build OK -> $bin"



