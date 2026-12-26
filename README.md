# Hemopepsia

Hemopepsia is an independent **Meitou code mod** for Kenshi, targeting Meitou
**0.51.0** and code-mod API 11. The repository currently contains the three
Phase 0 feasibility spikes from `DESIGN.md`; it is not yet the finished mod.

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

## Current spike build

- `src/Hemopepsia.Core/VampireFeedingRules.cs` — pure normalized blood/hunger
  rate maths with unit tests.
- `src/Hemopepsia.Meitou/VampireRaceSpike.cs` — late data phase clone of
  Greenlander as the temporary `Greenlander Vampire` race.
- `src/Hemopepsia.Meitou/FeedSpikeSystem.cs` — mod-owned task and direct blood
  drain used to prove the medical death and native Stop paths.
- `src/Hemopepsia.Meitou/VampireStartPromptSpike.cs` — Harmony prompt on the
  shared title action plus editor race-list observation.
- `src/Hemopepsia.Meitou/SpikeCommands.cs` — local console commands
  `hemo-spike-race`, `hemo-spike-feed` and `hemo-spike-status` for evidence.
- `mod/Hemopepsia/meitou.json` — manifest (id `hemopepsia`, entry
  `Hemopepsia.Meitou.HemopepsiaMod`, API 11, game range `>=0.51.0 <0.52.0`).
- `src/Hemopepsia.Meitou/HemopepsiaSystem.cs` is the original unused no-op
  skeleton hook.
- `tests/Hemopepsia.Tests/` — identity, manifest and feeding-maths tests.

## Design status

`DESIGN.md` records the feasibility findings, technical risks, provisional
operating model and staged implementation plan for `Hemo Wishlist.txt`. It is a
working planning record, not an approved behaviour specification, and no
gameplay behaviour is implemented yet.

See `AGENTS.md` for workspace rules and `DEV_STATUS.md` for the current status.
