param(
    [string]$Configuration = "Release",
    [string]$ShapezManagedPath = $env:SPZ2_PATH,
    [string]$ShapezShifterPath = $env:SPZ2_SHIFTER_PATH,
    [string]$OutputRoot = $env:SPZ2_PERSISTENT
)

$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot
if ([string]::IsNullOrWhiteSpace($OutputRoot)) {
    $OutputRoot = Join-Path $repoRoot "bin"
}

if ([string]::IsNullOrWhiteSpace($ShapezManagedPath)) {
    throw "Shapez managed DLL folder is required. Pass -ShapezManagedPath or set SPZ2_PATH."
}

if ([string]::IsNullOrWhiteSpace($ShapezShifterPath)) {
    throw "Shapez Shifter folder is required. Pass -ShapezShifterPath or set SPZ2_SHIFTER_PATH."
}

if (-not (Test-Path -LiteralPath $ShapezManagedPath)) {
    throw "Shapez managed DLL folder was not found: $ShapezManagedPath"
}

if (-not (Test-Path -LiteralPath (Join-Path $ShapezShifterPath "MonoMod.RuntimeDetour\MonoMod.RuntimeDetour.dll"))) {
    throw "Shapez Shifter dependency folder was not found: $ShapezShifterPath"
}

$env:SPZ2_PATH = $ShapezManagedPath
$env:SPZ2_SHIFTER_PATH = $ShapezShifterPath
$env:SPZ2_PERSISTENT = $OutputRoot

dotnet build (Join-Path $repoRoot "JobSignalReceiver.csproj") -c $Configuration
