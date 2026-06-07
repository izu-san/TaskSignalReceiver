# Job Signal Receiver

Job Signal Receiver is a shapez 2 mod that extends the Operator Signal Receiver with current job shape outputs.

![Job Signal Receiver preview](images/receiver-preview.png)

## Features

- Adds current job shape entries to the Operator Signal Receiver dropdown.
- Keeps existing random operator shape signal options.
- Optionally auto-completes affordable job tasks from the receiver side panel.
- Includes English and Japanese localization.

## Requirements

- shapez 2
- Shapez Shifter
- .NET SDK

The project references game DLLs from the shapez 2 managed folder and `MonoMod.RuntimeDetour.dll` from Shapez Shifter.

## Compatibility

This mod hooks shapez 2 internals and reads a small number of private fields. If a game update changes those internals, the mod may need an update before it can load cleanly again.

## Build

Set the required paths once:

```powershell
$env:SPZ2_PATH = "C:\Path\To\shapez 2\shapez 2_Data\Managed"
$env:SPZ2_SHIFTER_PATH = "C:\Path\To\shapez2-shifter"
```

Then build:

```powershell
.\scripts\build.ps1
```

The built mod is written to `bin\mods\JobSignalReceiver` by default.

## Install locally

```powershell
.\scripts\copy-mod.ps1
```

## Workshop publishing

Copy `workshop_job_signal_receiver.vdf.example` to `workshop_job_signal_receiver.vdf`, update the absolute paths, then run:

```powershell
$env:STEAMCMD_PATH = "C:\Path\To\steamcmd.exe"
.\scripts\publish-workshop.ps1 -SteamUser <your_steam_login>
```
