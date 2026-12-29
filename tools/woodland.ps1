param(
    [switch]$Build,
    [switch]$BuildPreview,
    [switch]$BuildClient,
    [switch]$BuildPreviewClient,
    [switch]$Test,
    [switch]$Check,
    [switch]$StreamCheck,
    [switch]$Play,
    [ValidateRange(1,2)][int]$Clients = 1,
    [int]$Seed = 2031,
    [ValidateRange(1000,4000)][int]$Size = 2000,
    [ValidateRange(1024,65535)][int]$Port = 7777,
    [string]$Unity = $(if (Test-Path 'D:\Unity\6000.7.1f1\Editor\Unity.exe') { 'D:\Unity\6000.7.1f1\Editor\Unity.exe' } else { 'C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe' })
)
$ErrorActionPreference = 'Stop'
$game = Join-Path (Split-Path -Parent $PSScriptRoot) 'Game'
$base = "$game\Builds\Woodland"

if ($Test) {
    $results = "$game\Builds\WoodlandTests.xml"
    New-Item -ItemType Directory -Force "$game\Builds" | Out-Null
    & $Unity -batchmode -nographics -projectPath $game -runTests -testPlatform EditMode -testFilter WoodlandTests -testResults $results -logFile "$game\WoodlandTests.log" | Out-Null
    if ($LASTEXITCODE -or ([xml](Get-Content -Raw $results)).'test-run'.result -ne 'Passed') {
        throw "Woodland tests failed: see $game\WoodlandTests.log"
    }
    Write-Output "EditMode tests passed: $results"
}
if ($Build -or $BuildPreview -or $BuildClient -or $BuildPreviewClient) {
    # Visual-only rebuilds can leave a standard client and preview server running together.
    $targets = if ($Build -and $BuildPreviewClient) { 'Server','PreviewClient' }
        elseif ($BuildPreview -and $BuildClient) { 'PreviewServer','Client' }
        elseif ($Build) { 'Server','Client' }
        elseif ($BuildPreview) { 'PreviewServer','PreviewClient' }
        elseif ($BuildClient) { 'Client' }
        else { 'PreviewClient' }
    foreach ($target in $targets) {
        $subtarget = if ($target -like '*Server') { 'Server' } else { 'Player' }
        $log = "$game\Woodland$target.log"
        & $Unity -batchmode -nographics -quit -projectPath $game -buildTarget Win64 -standaloneBuildSubtarget $subtarget -executeMethod "WoodlandBuild.$target" -logFile $log | Out-Null
        if ($LASTEXITCODE) { throw "$target build failed: see $log" }
    }
    # Activate both sides only once both builds have succeeded. A visual-only
    # rebuild keeps the server with the most recent collision layout.
    if ($Build -or $BuildPreview) { Set-Content "$base\active-server.txt" $targets[0] }
    Set-Content "$base\active-client.txt" $target
}

$server = "$base\Server\WoodlandServer.exe"
if ((Test-Path "$base\active-server.txt") -and (Get-Content "$base\active-server.txt") -eq 'PreviewServer') {
    $server = "$base\PreviewServer\WoodlandServer.exe"
}
$clientFolder = 'Client'
if ((Test-Path "$base\active-client.txt") -and (Get-Content "$base\active-client.txt") -eq 'PreviewClient') {
    $clientFolder = 'PreviewClient'
}
$client = "$base\$clientFolder\Woodland.exe"

function Assert-Run($process, $log) {
    if (!$process.WaitForExit(320000)) { throw "Timeout: $log" }
    if ($process.ExitCode -ne 0 -or (Select-String -Path $log -Pattern 'Exception:|Shader error|Failed to load|Unexpected private|probe count mismatch|Off test clearing|\[Netcode\] \[Error\]')) {
        throw "Runtime error: $log"
    }
}

function Start-Woodland([bool]$automated) {
    $run = "$base\Runs\$(Get-Date -Format 'yyyyMMdd-HHmmss-fff')"
    New-Item -ItemType Directory -Path $run | Out-Null
    $save = if ($automated) { "$run\World" } else { "$base\Worlds\$Seed-$Size" }
    $count = if ($automated) { 2 } else { $Clients }
    $mode = if ($automated) { '-woodlandCheck' } else { '' }
    $common = "-batchmode -nographics -woodlandSave `"$save`" -woodlandSeed $Seed -woodlandSize $Size -woodlandPort $Port"
    $log = "$run\server.log"
    Write-Output "Session logs: $run"
    $jobsStarted = @()
    $keep = $false
    try {
        $hostProcess = Start-Process $server -ArgumentList "$common -localSession $mode -logFile `"$log`"" -PassThru
        $jobsStarted += $hostProcess
        $limit = (Get-Date).AddSeconds(40)
        do {
            if ($hostProcess.WaitForExit(200) -or (Get-Date) -gt $limit) { throw "Server startup failed: $log" }
        } until ((Test-Path $log) -and (Select-String -Path $log -Pattern '^LAYOUT '))
        $players = @()
        foreach ($i in 1..$count) {
            $token = if ($automated) { "check-$($i-1)" } else { "local-$($i-1)" }
            $options = "-screen-fullscreen 0 -screen-width 1280 -screen-height 720 -woodlandPort $Port -woodlandToken $token -logFile `"$run\$i.log`""
            if ($automated) { $options += " -woodlandCheck -woodlandShot `"$run\$i.png`"" }
            $p = Start-Process $client -ArgumentList $options -PassThru
            $players += $p
            $jobsStarted += $p
            # Slot 0 is the first connection. Start the second automated client only after that join.
            if ($automated -and $i -lt $count) {
                $joinLimit = (Get-Date).AddSeconds(40)
                do {
                    if ($p.HasExited -or (Get-Date) -gt $joinLimit) { throw "Client $i failed to join: $run\$i.log" }
                    Start-Sleep -Milliseconds 200
                } until ((Test-Path "$run\$i.log") -and (Select-String -Path "$run\$i.log" -Pattern '^JOIN '))
            }
        }
        if (!$automated) {
            $keep = $true
            Write-Output "Local woodland running. Esc opens the menu. Quit from the menu closes a client. The server saves the world and exits after the last client leaves."
            return
        }
        foreach ($i in 1..2) {
            Assert-Run $players[$i-1] "$run\$i.log"
            if (!(Test-Path "$run\$i.png")) { throw "Missing capture for client $i" }
        }
        Assert-Run $hostProcess $log
        $match = Select-String -Path $log -Pattern "^LISTEN (seed=$Seed size=$Size terrain=\d+)"
        if (!$match -or !(Select-String -Path $log -Pattern '^LAYOUT created')) { throw "Missing new woodland: $log" }
        $layout = $match.Matches[0].Groups[1].Value
        $reports = Get-Content "$run\1.log","$run\2.log"
        if (!($reports -match '^TOOLS moving=1 stone=1 wood=6 tools=3$') -or !($reports -match '^ROOT -\d+ wood=1$') -or
            !($reports -match '^SAPLING -\d+ fibre=2 branch=2$')) {
            throw "Moving craft or harvest check failed: $run"
        }
        if (!($reports -match '^HOUSE slot=0 denied=door$') -or !($reports -match '^HOUSE slot=1 wood=22 roof=free door=passed$')) {
            throw "Roof, door permissions or cabin entry check failed: $run"
        }
        if (!($reports -match '^WALL place=1 replace=1 inserts=3$') -or !($reports -match '^WALL guest=glass\+bars remove=denied$')) {
            throw "Wall opening, inserts, repair or replication check failed: $run"
        }
        if (!($reports -match '^STAIRS up=1 down=1 upperWall=1$')) {
            throw "Staircase or upper wall check failed: $run"
        }
        if (!($reports -match '^COVER flag=clear$')) {
            throw "Foundation cover check failed: $run"
        }
        if (!($reports -match '^HEARTH fuel=1 lit=1$')) {
            throw "Campfire fuel or ignition check failed: $run"
        }
        if (!($reports -match '^NIGHT slot=0 night=1 ') -or !($reports -match '^NIGHT slot=1 night=1 .* torch=1$')) {
            throw "Night visibility or torch check failed: $run"
        }
        if (!(Test-Path "$run\1.png.night.png") -or !(Test-Path "$run\2.png.torch.png")) {
            throw "Missing night or torch capture: $run"
        }
        if (!($reports -match '^CHEST guest=looted door=blocked revoked=1$') -or !($reports -match '^CHEST owner=synced bed=respawned$')) {
            throw "Shared chest, door access or bedroll respawn check failed: $run"
        }
        $dropId = $null
        $lootId = $null
        foreach ($slot in 0..1) {
            if (!($reports -match "^CAMP slot=$slot flag=1 fire=3$")) {
                throw "Slot $slot failed shared camp check: $run"
            }
            $expected = if ($slot -eq 0) { 12 } else { 0 }
            if (!($reports -match "^JOIN slot=$slot $layout") -or !($reports -match "^CHECK slot=$slot moved=both private=$expected$")) {
                throw "Slot $slot failed network check: $run"
            }
            $supply = $reports | Select-String "^SUPPLIES slot=$slot collected=4 drop=(\d+) equipped=branch$"
            if (!$supply -or ($dropId -and $dropId -ne $supply.Matches[0].Groups[1].Value)) {
                throw "Slot $slot failed inventory handoff: $run"
            }
            $dropId = $supply.Matches[0].Groups[1].Value
            $survival = $reports | Select-String "^SURVIVAL slot=$slot loot=(\d+) sprinted=True$"
            if (!$survival -or ($lootId -and $lootId -ne $survival.Matches[0].Groups[1].Value)) {
                throw "Slot $slot failed survival check: $run"
            }
            $lootId = $survival.Matches[0].Groups[1].Value
        }
        $restart = Start-Process $server -ArgumentList "$common -restartCheck -logFile `"$run\restart.log`"" -PassThru
        $jobsStarted += $restart
        Assert-Run $restart "$run\restart.log"
        if (!(Select-String -Path "$run\restart.log" -Pattern "^LISTEN $layout") -or !(Select-String -Path "$run\restart.log" -Pattern '^LAYOUT loaded')) {
            throw "Restart did not restore the same woodland: $run"
        }
        if (!(Select-String -Path $log -Pattern '^SAVE created') -or !(Select-String -Path "$run\restart.log" -Pattern '^SAVE loaded')) {
            throw "Restart did not restore the saved world: $run"
        }
        $saved = Get-Content "$save\world.json" -Raw | ConvertFrom-Json
        if (!$saved.Sites -or @($saved.Sites).Count -lt 1 -or !$saved.Players -or @($saved.Players).Count -lt 2) {
            throw "Saved world is missing buildings or players: $save"
        }
        $rejoinLog = "$run\rejoin-server.log"
        $rejoin = Start-Process $server -ArgumentList "$common -localSession -logFile `"$rejoinLog`"" -PassThru
        $jobsStarted += $rejoin
        $limit = (Get-Date).AddSeconds(40)
        do {
            if ($rejoin.WaitForExit(200) -or (Get-Date) -gt $limit) { throw "Rejoin server startup failed: $rejoinLog" }
        } until ((Test-Path $rejoinLog) -and (Select-String -Path $rejoinLog -Pattern '^SAVE loaded'))
        $rejoins = @()
        foreach ($i in 1..2) {
            $token = "check-$($i-1)"
            $options = "-batchmode -nographics -woodlandPort $Port -woodlandToken $token -logFile `"$run\rejoin-$i.log`""
            $p = Start-Process $client -ArgumentList $options -PassThru
            $rejoins += $p
            $jobsStarted += $p
            $joinLimit = (Get-Date).AddSeconds(40)
            do {
                if ($p.HasExited -or (Get-Date) -gt $joinLimit) { throw "Client $i failed to rejoin: $run\rejoin-$i.log" }
                Start-Sleep -Milliseconds 200
            } until ((Test-Path "$run\rejoin-$i.log") -and (Select-String -Path "$run\rejoin-$i.log" -Pattern "^JOIN slot=$($i-1) "))
        }
        foreach ($p in $rejoins) { if (!$p.HasExited) { $p.Kill() } }
        if (!$rejoin.WaitForExit(20000)) { $rejoin.Kill() }
        elseif ($rejoin.ExitCode -ne 0) { throw "Rejoin server failed: $rejoinLog" }
        $after = Get-Content "$save\world.json" -Raw | ConvertFrom-Json
        if (@($after.Sites).Count -lt 1 -or @($after.Players).Count -lt 2) {
            throw "Rejoin did not keep the saved buildings and players: $save"
        }
        Write-Output "PASS: $layout; drop $dropId; survival and shared loot bag $lootId; moving craft, mining, felling; flag foundation, partial payment, campfire, roof, door permissions and entry; night visibility and torch; movement, private updates 12/0 and restart matched."
    } finally {
        if (!$keep) {
            foreach ($proc in $jobsStarted) { if (!$proc.HasExited) { $proc.Kill() } }
        }
    }
}
if ($StreamCheck) {
    $log = "$game\WoodlandStream.log"
    $proc = Start-Process $client -ArgumentList "-screen-fullscreen 0 -screen-width 1280 -screen-height 720 -woodlandStreamCheck -logFile `"$log`"" -PassThru
    try {
        Assert-Run $proc $log
        $result = Select-String -Path $log -Pattern '^STREAM frames='
        if (!$result) { throw "No streaming measurement: $log" }
        Write-Output $result.Line
    } finally {
        if (!$proc.HasExited) { $proc.Kill() }
    }
}
if ($Check) { Start-Woodland $true }
if ($Play) { Start-Woodland $false }
