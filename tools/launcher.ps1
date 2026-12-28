$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$src = Join-Path $PSScriptRoot 'woodland_launcher.cs'
$exe = Join-Path $root 'Launcher.exe'
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'

if (!(Test-Path $csc)) { throw "C#-Compiler fehlt: $csc" }
$rebuild = !(Test-Path $exe) -or ((Get-Item $src).LastWriteTime -gt (Get-Item $exe).LastWriteTime)
if ($rebuild) {
    & $csc /nologo /target:winexe /optimize+ /out:$exe /r:System.Windows.Forms.dll /r:System.Drawing.dll $src
    if ($LASTEXITCODE -or !(Test-Path $exe)) { throw 'Launcher.exe konnte nicht erzeugt werden.' }
}
Start-Process $exe -WorkingDirectory $root
