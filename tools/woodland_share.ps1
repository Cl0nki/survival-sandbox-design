param(
    [string]$OutDir = ''
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$game = Join-Path $root 'Game'
$base = Join-Path $game 'Builds\Woodland'
$client = Join-Path $base 'Client'
$server = Join-Path $base 'Server'
if (!$OutDir) { $OutDir = Join-Path $game 'Builds\NexusWoodland-Test' }
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'

if (!(Test-Path (Join-Path $client 'Woodland.exe')) -or !(Test-Path (Join-Path $server 'WoodlandServer.exe'))) {
    throw 'Zuerst Client und Server bauen: .\tools\woodland.ps1 -Build'
}
if (!(Test-Path $csc)) { throw "C#-Compiler fehlt: $csc" }

if (Test-Path $OutDir) { Remove-Item $OutDir -Recurse -Force }
New-Item -ItemType Directory -Path $OutDir | Out-Null

function Copy-Player($from, $to) {
    New-Item -ItemType Directory -Path $to | Out-Null
    Get-ChildItem $from | Where-Object { $_.Name -notlike '*BackUpThisFolder*' } | ForEach-Object {
        Copy-Item $_.FullName -Destination (Join-Path $to $_.Name) -Recurse -Force
    }
}

Copy-Player $client (Join-Path $OutDir 'Client')
Copy-Player $server (Join-Path $OutDir 'Server')

$startCs = Join-Path $PSScriptRoot 'woodland_share_start.cs'
$startExe = Join-Path $OutDir 'Start.exe'
& $csc /nologo /target:exe /out:$startExe $startCs
if ($LASTEXITCODE -or !(Test-Path $startExe)) { throw 'Start.exe konnte nicht erzeugt werden.' }

@'
Nexus Woodland – Testfassung

Start.exe öffnet das Spiel. Dort die Karte wählen: Waldwelt, Schießstand, Tierweide, Grasland oder Ebene. Unity ist dafür nicht nötig.
Esc schließt das Spiel. Der lokale Server beendet sich danach selbst.

Bauen verbraucht Material. Pläne setzt du mit B, zahlst mit F und brichst mit X ab.
WASD läuft, Tab öffnet das Inventar, F sammelt und benutzt.

Den ganzen Ordner weitergeben, nicht nur Start.exe.
'@ | Set-Content -Path (Join-Path $OutDir 'LIESMICH.txt') -Encoding UTF8

$zip = "$OutDir.zip"
if (Test-Path $zip) { Remove-Item $zip -Force }
Compress-Archive -Path $OutDir -DestinationPath $zip -CompressionLevel Optimal
Write-Output "Share folder: $OutDir"
Write-Output "Share zip: $zip"
