<#
.SYNOPSIS
    Build + headless smoke test for the Survivors Godot project.
    Automates the two manual steps used to find and fix the last two issues:
    (1) does the C# project compile, and (2) does Godot boot the main scene
    headless for a few frames without printing any ERROR: lines.

.DESCRIPTION
    Run this after any code change instead of repeating "dotnet build" and the
    headless Godot check by hand. Exits with code 0 on success, 1 on failure,
    so it can also be wired into a scheduled/CI run later if wanted.

.EXAMPLE
    .\test-smoke.ps1

.EXAMPLE
    .\test-smoke.ps1 -GodotExe "D:\Tools\Godot_mono\Godot_v4.7.2-stable_mono_win64_console.exe"
#>

param(
    # The _console build is required: the plain .exe is a GUI program whose output
    # PowerShell can't reliably capture, which made this test pass without checking anything.
    [string]$GodotExe = "$PSScriptRoot\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe",
    # Godot has a known quirk where --quit-after 1 can fail to import resources correctly;
    # use a small-but-safe number of frames instead (see godotengine/godot#77508).
    [int]$QuitAfterFrames = 5
)

$ErrorActionPreference = "Stop"
$projectPath = $PSScriptRoot

Write-Host "== 1/2: dotnet build ==" -ForegroundColor Cyan
& dotnet build "$projectPath\Survivors.csproj"
if ($LASTEXITCODE -ne 0) {
    Write-Host "`nBUILD FAILED (exit $LASTEXITCODE)" -ForegroundColor Red
    exit 1
}
Write-Host "Build OK." -ForegroundColor Green

Write-Host "`n== 2/2: Godot headless smoke test ($QuitAfterFrames frames) ==" -ForegroundColor Cyan
if (-not (Test-Path $GodotExe)) {
    Write-Host "Godot .NET executable not found at: $GodotExe" -ForegroundColor Red
    Write-Host "Pass -GodotExe <path> if it's installed somewhere else." -ForegroundColor Yellow
    exit 1
}

# Windows PowerShell turns redirected stderr lines into error records, which would
# abort the script under "Stop" before the results below are reported.
$ErrorActionPreference = "Continue"
$godotOutput = @(& $GodotExe --path "$projectPath" --headless --quit-after $QuitAfterFrames 2>&1 | ForEach-Object { "$_" })
$godotExit = $LASTEXITCODE
$ErrorActionPreference = "Stop"
$godotOutput | ForEach-Object { Write-Host $_ }

# No version banner means we never saw Godot's output, so "no errors" would prove nothing.
if (-not ($godotOutput -match "Godot Engine v")) {
    Write-Host "`nSMOKE TEST FAILED -- no output captured from Godot (exit $godotExit)." -ForegroundColor Red
    Write-Host "If you passed -GodotExe, point it at the _console.exe build." -ForegroundColor Yellow
    exit 1
}

$errorLines = $godotOutput | Where-Object { $_ -match "ERROR:|SCRIPT ERROR:" }
if ($errorLines) {
    Write-Host "`nSMOKE TEST FAILED -- error(s) found:" -ForegroundColor Red
    $errorLines | ForEach-Object { Write-Host "  $_" -ForegroundColor Red }
    exit 1
}
if ($godotExit -ne 0) {
    Write-Host "`nSMOKE TEST FAILED -- Godot exited with code $godotExit." -ForegroundColor Red
    exit 1
}

Write-Host "`nSMOKE TEST PASSED -- built cleanly and ran $QuitAfterFrames frames headless with no errors." -ForegroundColor Green
exit 0
