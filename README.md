# Hemopepsia

Hemopepsia is an independent **Meitou code mod** for Kenshi, targeting Meitou
**0.51.0**. This repository is a minimal, ready-to-use skeleton: the code mod
loads, registers one per-world system and packages itself into
`mod/Hemopepsia`. Its manifest currently declares code-mod API 3 for that
minimal surface; the v0.51.0 runtime exposes API 11.

## Requirements

- Kenshi with MeitouClient **0.51.x**
- The shared per-user .NET 11 SDK at `%LOCALAPPDATA%\Meitou\shared\dotnet\dotnet.exe`
- The Meitou v0.51.0 tools at `%LOCALAPPDATA%\Meitou\versions\0.51.0`

Meitou docs are cached per version under `%LOCALAPPDATA%\Meitou\shared\docs\`;
refresh them with `scripts/sync-meitou-docs.ps1` after a Meitou update.

## Build, test, deploy

```powershell
"$env:LOCALAPPDATA\Meitou\shared\dotnet\dotnet.exe" build Hemopepsia.sln
"$env:LOCALAPPDATA\Meitou\shared\dotnet\dotnet.exe" test Hemopepsia.sln

# Close Meitou first.
& 'C:\Program Files\Git\bin\bash.exe' -lc 'cd /c/Projects/Hemopepsia && ./scripts/deploy.sh'

# Optional headless check against the installed copy.
.\scripts\verify-release.ps1 -Version 0.51.0 -Saves Opportunix -Label postdeploy -Installed
```

The build copies the adapter and Core DLLs into `mod/Hemopepsia/`; deployment
copies that package to the default Meitou mod folder,
`C:\Games\Kenshi\mods\Hemopepsia`, preserving any existing logs there.

## Shape of the skeleton

- `src/Hemopepsia.Core/ModIdentity.cs` — stable id, name and version.
- `src/Hemopepsia.Meitou/HemopepsiaMod.cs` — `IMod.Initialize`, which registers
  the system.
- `src/Hemopepsia.Meitou/HemopepsiaSystem.cs` — no-op `IWorldReady` hook for the
  first gameplay feature.
- `mod/Hemopepsia/meitou.json` — manifest (id `hemopepsia`, entry
  `Hemopepsia.Meitou.HemopepsiaMod`, API 3 for the minimal surface, game range
  `>=0.51.0 <0.52.0`).
- `tests/Hemopepsia.Tests/` — identity and manifest tests.

## Design status

`DESIGN.md` records the feasibility findings, technical risks, provisional
operating model and staged implementation plan for `Hemo Wishlist.txt`. It is a
working planning record, not an approved behaviour specification, and no
gameplay behaviour is implemented yet.

See `AGENTS.md` for workspace rules and `DEV_STATUS.md` for the current status.
