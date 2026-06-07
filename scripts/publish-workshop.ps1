param(
    [string]$SteamCmdPath = $env:STEAMCMD_PATH,
    [string]$SteamUser = "",
    [string]$VdfPath = "",
    [switch]$SkipBuild
)

$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot
if ([string]::IsNullOrWhiteSpace($VdfPath)) {
    $VdfPath = Join-Path $repoRoot "workshop_job_signal_receiver.vdf"
}

$previewPath = Join-Path $repoRoot "images\thumbs.png"
$contentPath = Join-Path $repoRoot "bin\mods\JobSignalReceiver"

if (-not (Test-Path -LiteralPath $previewPath)) {
    throw "Workshop preview image was not found: $previewPath"
}

if ([string]::IsNullOrWhiteSpace($SteamCmdPath)) {
    throw "SteamCMD path is required. Pass -SteamCmdPath or set STEAMCMD_PATH."
}

if (-not (Test-Path -LiteralPath $SteamCmdPath)) {
    throw "SteamCMD was not found: $SteamCmdPath"
}

if (-not $SkipBuild) {
    & (Join-Path $PSScriptRoot "build.ps1")
}

if (-not (Test-Path -LiteralPath $contentPath)) {
    throw "Built mod folder was not found: $contentPath"
}

if (-not (Test-Path -LiteralPath $VdfPath)) {
    throw "Workshop VDF was not found: $VdfPath"
}

if ([string]::IsNullOrWhiteSpace($SteamUser)) {
    throw "Steam user is required. Run: .\scripts\publish-workshop.ps1 -SteamUser <your_steam_login>"
}

& $SteamCmdPath +login $SteamUser +workshop_build_item $VdfPath +quit
