# Removes everything install.ps1 added (current user only).
$clsid = '{4b3d7c1e-9a52-4f0e-8d6b-2c5e7f1a9b30}'
$iprev = '{8895b1c6-b41f-4c1c-a562-0d564250836f}'
$C     = 'HKCU:\Software\Classes'
foreach ($e in '.step', '.stp', '.iges', '.igs') {
    $k = "$C\$e\shellex\$iprev"
    if ((Test-Path -LiteralPath $k) -and (Get-Item -LiteralPath $k).GetValue('') -eq $clsid) { Remove-Item -LiteralPath $k -Force }
    Remove-ItemProperty -LiteralPath "$C\$e\OpenWithProgids" -Name 'StepViewer.Model' -ErrorAction SilentlyContinue
}
foreach ($e in '.f3d', '.f3z') {   # only our preview key: Fusion's own thumbnail handler stays
    $k = "$C\$e\shellex\$iprev"
    if ((Test-Path -LiteralPath $k) -and (Get-Item -LiteralPath $k).GetValue('') -eq $clsid) { Remove-Item -LiteralPath $k -Force }
}
Remove-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\PreviewHandlers' -Name $clsid -ErrorAction SilentlyContinue
foreach ($k in "$C\CLSID\$clsid", "$C\StepViewer.Model", "$C\Applications\StepViewer.exe") {
    if (Test-Path -LiteralPath $k) { Remove-Item -LiteralPath $k -Recurse -Force }
}
Get-Process prevhost -ErrorAction SilentlyContinue | Stop-Process -Force
"Disinstallato."
