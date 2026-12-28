# Copy the ithappy clips named in the woodland sound bank.
# Source packs stay in assets/sound. Unused Unity packages sit in assets offen/sound. Licensed wavs stay out of public repositories.
$ErrorActionPreference = 'Stop'
$python = Get-Command python -ErrorAction SilentlyContinue
if (!$python) { throw "Python is required to extract the sound bank." }
& python "$PSScriptRoot\soundbank.py" --extract
if ($LASTEXITCODE) { throw "Sound extract failed ($LASTEXITCODE)" }
