# Open the local sound bank: pick ithappy clips, tune them, apply them to woodland actions.
$ErrorActionPreference = 'Stop'
$python = Get-Command python -ErrorAction SilentlyContinue
if (!$python) { throw "Python is required for the sound bank." }
& python "$PSScriptRoot\soundbank.py" @args
if ($LASTEXITCODE) { throw "Sound bank failed ($LASTEXITCODE)" }
