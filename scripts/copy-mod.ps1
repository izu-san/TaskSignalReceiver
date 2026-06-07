param(
    [string]$SourceDir = "",
    [string]$TargetDir = "$env:USERPROFILE\AppData\LocalLow\tobspr Games\shapez 2\mods\JobSignalReceiver"
)

$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot
if ([string]::IsNullOrWhiteSpace($SourceDir)) {
    $SourceDir = Join-Path $repoRoot "bin\mods\JobSignalReceiver"
}

if (-not (Test-Path -LiteralPath $SourceDir)) {
    throw "Built mod folder was not found: $SourceDir"
}

New-Item -ItemType Directory -Path $TargetDir -Force | Out-Null

$files = @(
    "manifest.json",
    "translations.json",
    "JobSignalReceiver.deps.json",
    "JobSignalReceiver.dll",
    "JobSignalReceiver.pdb"
)

foreach ($file in $files) {
    $source = Join-Path $SourceDir $file
    if (Test-Path -LiteralPath $source) {
        try {
            Copy-Item -LiteralPath $source -Destination $TargetDir -Force
        }
        catch {
            throw "Failed to copy '$file' to '$TargetDir'. If shapez 2 is running, close it and run this script again. Original error: $($_.Exception.Message)"
        }
    }
}

Get-ChildItem -LiteralPath $TargetDir -Force |
    Where-Object { $files -contains $_.Name } |
    Select-Object Name, Length, LastWriteTime
