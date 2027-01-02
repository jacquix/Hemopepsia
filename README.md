# Hemopepsia

Hemopepsia is an independent **Meitou code mod** for Kenshi, targeting Meitou
**0.64.0** and code-mod API 11. The implementation described in `DESIGN.md` is
in place in code; build, unit tests and a headless load check are green.
Initial in-game feeding and Assault testing passed; continued in-game
verification and bugfixing are in progress. The daytime vampire sun-exposure
status effect, the creation note item and the Vampirism skill are implemented
and awaiting their in-game checks. The feeding state forces the existing
kneeling `medic` placeholder animation on the actor.

## Requirements

- Kenshi with MeitouClient **0.64.x**
- The shared per-user .NET 11 SDK and Meitou v0.64.0 tools described in
  `SETUP.md`

Meitou docs are cached per version in the shared Meitou folder; refresh them
with `scripts/sync-meitou-docs.ps1` after a Meitou update.

## Build, test, deploy

From the repository root, using `dotnet.exe` from the shared Meitou SDK:

```powershell
dotnet build Hemopepsia.sln
dotnet test Hemopepsia.sln
```

With Meitou closed, from the repository root in Git Bash:

```bash
./scripts/deploy.sh
```

Optional headless check from PowerShell:

```powershell
.\scripts\verify-release.ps1 -Version 0.64.0 -Saves [savegame] -Label postdeploy -Installed
```

The build copies the adapter and Core DLLs into `mod/Hemopepsia/`; deployment
copies that package to the default Meitou mod folder,
`[Kenshi installation folder]\mods\Hemopepsia`, preserving any existing logs
there.

## Installable archive

[`release/Hemopepsia-0.3.5.zip`](release/Hemopepsia-0.3.5.zip) is a ready-to-install
package. Extract it into `[Kenshi installation folder]\mods` (or the Meitou
mods root chosen for the install), then enable **Hemopepsia** in the launcher.
The archive contains one top-level `Hemopepsia/` folder with:

- `meitou.json`
- `Hemopepsia.mod`
- `Hemopepsia.Meitou.dll`
- `Hemopepsia.Core.dll`
- `witness_phrases.txt`

Regenerate the archive from the current source and manifest version with:

```powershell
pwsh ./scripts/package-release.ps1
```

## Current implementation

- `src/Hemopepsia.Core/` — pure feeding maths, race identity and target-policy
  sun-exposure and vampirism rules, with unit tests.
- `src/Hemopepsia.Meitou/VampireRaceCatalog.cs` — creates an organic playable
  clone for each available race in the late data pass and adds the vanilla
  Gas weather-immunity entry to every clone; vampires take no gas damage and
  need no air (Meitou has no separate breath meter).
- `src/Hemopepsia.Meitou/VampireEyeTintLook.cs` and
  `src/Hemopepsia.Core/VampireEyeTintRules.cs` — per-character red-eye
  `LookTint` extras for cloned vampire races, using a calibrated eye-atlas
  circle for each shipped head texture.
- `src/Hemopepsia.Meitou/VampireCreation.cs` — shared Yes/No vampire-start
  prompt, creation state and the clone-only creation filter.
- `src/Hemopepsia.Meitou/VampireSkinToneLock.cs` — clamps vampire looks to the
  brightest available skin-tone colour in drafts and final validation.
- `src/Hemopepsia.Meitou/VampireFoodLockout.cs` — blocks the food paths for
  vampire races.
- `src/Hemopepsia.Meitou/VampireFeedSystem.cs` — Feed task walk/approach
  (10-unit active radius), pickup-eligibility matching, Kidnap chance/failed
  reaction where applicable, absolute blood-to-hunger transfer (1 consumed
  target-blood point restores 1 HUD hunger point, drained at a fixed **5 blood
  points per second** for every pool size; larger pools take longer but restore
  more hunger), depletion, the feeding
  `medic` placeholder animation, native Stop cleanup, standard Assault
  reporting, lethal-drain kill credit, hidden one-shot Feed orders with a
  named HUD goal, a Fatal vampire bite message for validated lethal feeds
  (while keeping the native BloodLoss cause for game logic), and user-owned
  permanent Feed jobs added only by Shift+Feed. With several characters
  selected, Shift+Feed gives the job to every eligible selected vampire and
  skips non-vampires. A job-list Feed entry runs while any body part is below
  100% health, or Hunger is below 250 HUD; its own Blood level is not a
  permanent-feed trigger. If its bound target has vanished
  or is no longer feedable, the job retargets to the best available valid
  target using the same auto-feed chooser; the visible row is never removed
  by the mod. Inactive player-faction
  vampires with Hunger below 220 automatically feed on the viable
  consequence-free legal-loot target with the highest available blood pool
  within 100 units (ties prefer nearer, then lower slot), stopping at full
  Hunger or depletion; they do not trigger on Hold or selection and add no
  job row. Organic, non-friendly, non-player-owned prisoners in player-owned
  cages are valid manual and automatic blood-bag targets even while awake and
  conscious, always succeed without a
  Kidnap roll, and speak from `blood_bag_phrases.txt` while being fed.
  A dead non-vampire NPC placed inside a bed can be turned by a
  living player vampire within 10 units (including dead same-faction
  player-owned NPCs): the vampire walks to the target, plays the same Feed
  animation used by feeding while 50 HUD Hunger and 20 Blood drain gradually
  over 20 normal-speed seconds; interruption keeps the partial loss without
  turning. On completion the same character changes to
  its vampire clone race, is revived, joins the caster's squad and receives
  the normal vampire systems, after the strict race, Strength/Vampirism,
  Hunger/Blood and in-bed gates pass. A turned unique keeps its unique ledger
  entry in the Dead state for world-state validation even though the same
  character is now alive and player-owned.
- `src/Hemopepsia.Meitou/VampireTurningSystem.cs` — serial in-place Turn
  transaction on the original dead NPC, its saved-squad and unique dead-ledger
  cleanup, and the per-character validations.
- `src/Hemopepsia.Meitou/VampireFeedKillCreditPatch.cs` — death-report prefix
  that attributes a feeding kill to its player feeder before the game's native
  death observers run and tags the short-lived Fatal vampire bite presentation.
- `src/Hemopepsia.Meitou/VampireFatalBiteMessagePatch.cs` — presents the
  validated drain kill as a fatal vampire bite in the native death notice and
  the `death` line of `log.txt`, without replacing the native DeathCause enum
  value.
- `src/Hemopepsia.Meitou/VampireWitnessRemarks.cs` — ambient disgusted
  speech-bubble remarks from a visible nearby NPC when non-criminal feeding
  starts, using the editable phrase list.
- `src/Hemopepsia.Meitou/VampireBloodBagPhrases.cs` — random awake-prisoner
  remarks while feeding from a player-owned-cage blood bag, using the editable
  `blood_bag_phrases.txt` list.
- `src/Hemopepsia.Meitou/VampireUiExtension.cs` — right-click Feed and Turn
  rows plus the cached snapshot/menu data used by their eligibility checks,
  including Feed's native-context-menu success-chance column.
- `src/Hemopepsia.Meitou/SunExposureSystem.cs` — the `Sun Exposure` status
  effect and daytime direct-sky tick damage for player-owned Hemopepsia
  vampires, with cloud, rain and Deadlands protection. Also caches the live
  effective exposure percentage for the HUD State text.
- `src/Hemopepsia.Meitou/VampireStatusTextPatch.cs` — HUD State-text postfix:
  shows `Sun Exposure N%` (effective sunburn strength, not the timer) and
  `Vampirism 100%/50%/0%` from the current hunger tier, without the Vampirism
  description.
- `src/Hemopepsia.Meitou/HemopepsiaNote.cs` and
  `src/Hemopepsia.Meitou/VampireCreationNotePatch.cs` — the Wanted-style
  `Tech Hunter's Notes: Hemopepsia` item, whose description is embedded from
  `Tech Hunter's Notes Hemopepsia.txt`, and its once-per-creation grant.
- `src/Hemopepsia.Meitou/VampirismSystem.cs`,
  `src/Hemopepsia.Meitou/VampirismUiFilter.cs` and
  `src/Hemopepsia.Meitou/VampirismProfilePatch.cs` — the Vampirism skill,
  dynamic hunger-tiered attribute/skill modifiers, always-present status
  effect, per-feeder unique-victim XP ledger, non-vampire UI hiding, and
  whole-number per-profile bonus values in both stats windows; also the native
  healing-rate bonus while Hunger is full, `20 + (Vampirism skill / 3)`, and a
  progression curve in which three new victims take level 0 to level 1.
- `src/Hemopepsia.Meitou/HemopepsiaCommands.cs` — local verification commands
  `hemo-debug-race`, `hemo-debug-feed`, `hemo-debug-status`,
  `hemo-debug-hunger`, `hemo-debug-vampirism`, `hemo-debug-turn` and
  `hemo-debug-turn-info`; `hemo-debug-putinbed` and `hemo-debug-putincage` are
  local verification aids.
- `mod/Hemopepsia/meitou.json` — manifest (id `hemopepsia`, entry
  `Hemopepsia.Meitou.HemopepsiaMod`, API 11, game range `>=0.64.0 <0.65.0`).
- `mod/Hemopepsia/witness_phrases.txt` — user-editable lines spoken by those
  witnesses.
- `mod/Hemopepsia/blood_bag_phrases.txt` — user-editable lines spoken by
  awake prisoners in player-owned cages while being fed.
- `tests/Hemopepsia.Tests/` — identity, manifest, race-identity, target-policy,
  feeding-maths, sun-protection, note-identity and vampirism tests.

## Editing witness phrases

Edit `mod/Hemopepsia/witness_phrases.txt` in the repository, or the deployed
copy at `[Kenshi installation folder]\mods\Hemopepsia\witness_phrases.txt`.

- Each non-empty line is one phrase.
- Line breaks may be LF or CRLF. Leading/trailing whitespace is trimmed, and
  blank or whitespace-only lines are ignored.
- Add or remove lines freely; the phrase count adjusts automatically.
- The file is reread at the next non-criminal feeding start, so edits apply
  without restarting the game.
- If the file is deleted or unreadable, five built-in default phrases are
  used. If it exists but has no non-empty lines, witnesses stay silent.

## Editing blood-bag phrases

Edit `mod/Hemopepsia/blood_bag_phrases.txt` in the repository, or the deployed
copy at `[Kenshi installation folder]\mods\Hemopepsia\blood_bag_phrases.txt`.
The format is the same as the witness list: one non-empty phrase per line.
The five defaults are shipped, and a caged prisoner who is awake and conscious
speaks one randomly while being fed from. If the file is missing or unreadable,
the five defaults are used; an intentionally empty file keeps them silent.

## Design status

`DESIGN.md` records the feasibility findings, technical risks, working design
and staged implementation plan for `Hemo Wishlist.txt`. The code implements
those phases; the remaining work is the planned in-game verification and
bugfixing pass.

`DATA_SCHEMA.md` records Hemopepsia's custom `IModSaveData` ledger.

See `AGENTS.md` for workspace rules and `DEV_STATUS.md` for the current status.
