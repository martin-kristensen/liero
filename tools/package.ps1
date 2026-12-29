# Packages the game for Windows, so it runs on computers without Godot and .NET. Run from any folder:
#
#     pwsh tools/package.ps1
#
# Needs Godot's export templates once: in Godot, Editor > Manage Export Templates.
# The result is build/MayhemBelow-windows.zip.

param([string]$Godot = "C:\tools\godot\Godot_v4.8-stable_mono_win64\Godot_v4.8-stable_mono_win64_console.exe")

$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot
$folder = Join-Path $root "build\MayhemBelow"
$zip = Join-Path $root "build\MayhemBelow-windows.zip"

# Start empty, so files from an older version never come along.
if (Test-Path $folder) { Remove-Item $folder -Recurse }
New-Item $folder -ItemType Directory | Out-Null

# Otherwise the C# build leaves programs running for the next build, and Godot waits for them to close.
$env:UseSharedCompilation = "false"
$env:MSBUILDDISABLENODEREUSE = "1"

& $Godot --headless --path (Join-Path $root "game") --export-release "Windows" (Join-Path $folder "MayhemBelow.exe")

# Godot does not always say so in its exit code when the C# build fails, so look for the files too.
$parts = "MayhemBelow.exe", "MayhemBelow.pck", "data_Liero.Game_windows_x86_64\Liero.Game.dll"
$missing = $parts | Where-Object { -not (Test-Path (Join-Path $folder $_)) }
if ($LASTEXITCODE -ne 0 -or $missing) { throw "The export failed. Missing: $($missing -join ', ')" }

Compress-Archive $folder $zip -Force
"Made $zip ({0:N0} MB)" -f ((Get-Item $zip).Length / 1MB)
