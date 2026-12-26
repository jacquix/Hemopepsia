# Hemopepsia — Developer Status

> **Snapshot:** 2026-12-26
> **Phase:** Phase 0 de-risking spikes implemented and verified headlessly.

## Current state

- Workspace root: `C:\Projects\Hemopepsia`; local Git repository (`main`), no
  remote configured yet.
- Code mod pinned to Meitou **0.51.0** (`Meitou.References` 0.51.0,
  `gameVersion >=0.51.0 <0.52.0`, `apiVersion` 11 for the spike surfaces used).
- The shared per-user SDK is `%LOCALAPPDATA%\Meitou\shared\dotnet\dotnet.exe`;
  the shared Meitou v0.51.0 docs snapshot (116 files) is at
  `%LOCALAPPDATA%\Meitou\shared\docs\v0.51.0\`.
- `HemopepsiaMod` implements `IMod` and `IModDataPhase`. The current build
  contains the three Phase 0 spikes: one cloned race, a probe feeding task
  with vanilla blood drain, and a shared new-game vampire prompt with editor
  observation. These are temporary diagnostic scaffolding, not the finished
  feature set. The original no-op `HemopepsiaSystem` remains unused.
- Spike-only local console commands: `hemo-spike-race`, `hemo-spike-feed` and
  `hemo-spike-status`. Headless evidence transcripts are under the git-ignored
  local `artifacts/spikes/` folder.
- `DESIGN.md` records the feasibility assessment and working design for
  `Hemo Wishlist.txt`; all product clarifications received in planning are
  recorded and no product questions remain open.
- Default install target: `C:\Games\Kenshi\mods\Hemopepsia` (not auto-enabled
  in `mods.cfg`).

## D1 — Independent minimal skeleton

Created from scratch without sharing source, runtime state, save data or
install folders with another mod. `Hemopepsia.Core` holds only `ModIdentity`;
`Hemopepsia.Meitou` references Core and `Meitou.References` 0.51.0; the package
manifest uses id `hemopepsia` and entry `Hemopepsia.Meitou.HemopepsiaMod`.
Copied generic tooling was adapted to the new paths: docs sync, release
verification and the deploy script. The `.dotnet/` SDK and Meitou v0.51.0 docs
snapshot are independent local copies; secrets were not copied.

Verification: build clean (0 warnings, 0 errors), **2/2 tests** passed; local
and installed `meitou-tools` 0.51.0 `mod-check` on Opportunix passed. The
packaged and installed mod loaded as `hemopepsia` from `Hemopepsia`
(`Hemopepsia.Meitou`, `Hemopepsia.Core`). Deployed to
`C:\Games\Kenshi\mods\Hemopepsia`; it is not yet enabled in `mods.cfg` and no
in-game launch has been performed.

## D2 — Shared user-level SDK and docs cache

Both mod workspaces previously held duplicate 847.5 MB SDK copies and 7.3 MB
docs snapshots. The canonical copies moved to `%LOCALAPPDATA%\Meitou\shared\`
as `dotnet\dotnet.exe` and `docs\v0.51.0\`; Hemopepsia's local copies were
verified identical (5,480 SDK files, 116 docs files, matching `dotnet.exe`
hash) and then removed. The shared tree is 854.8 MB, saving roughly 855 MB on
`C:`. The two repos still share no source, runtime state, save data, logs or
install folders.

`scripts/sync-meitou-docs.ps1` now writes the versioned shared docs cache and
accepts `-SharedRoot` (or `MEITOU_SHARED_ROOT`). Workspace docs and build
commands point at the shared `dotnet.exe`. The skeleton still builds and tests
with the shared SDK; no mod code or installed package changed.

## D3 — Design and feasibility assessment

Recorded the planning findings for `Hemo Wishlist.txt` in `DESIGN.md`, based on
the pinned Meitou v0.51.0 documentation and static inspection of the installed
v0.51.0 runtime. All four wishlist areas are feasible, but the feature set is
substantial. The highest-risk points are the new-game/vampire-start
integration and vanilla-faithful blood-loss/death handling. The original
assessment's open rate, target and crime-policy questions were settled by the
revised wishlist recorded in D4. The document also contains the provisional
operating model and proposed implementation phases.

Added `DESIGN.md` to the README and AGENTS guide, and clarified that the
skeleton manifest declares API 3 while the v0.51.0 runtime's API level is 11.
No code, manifest or packaged binary changed.

Verification: documentation-only change; `git diff --check` clean and the
unchanged baseline still passes **2/2 tests**.

## D4 — Revised wishlist alignment

The manually revised `Hemo Wishlist.txt` resolves the previous open questions:
both UI modes must work; a Yes/No dialogue before scenario selection is an
accepted alternative to the in-window checkbox (the design now chooses that
route as likely cheaper, with the checkbox as fallback); vampire skin tone is
locked to the brightest allowed setting; only organic targets are eligible;
living organic NPCs use the Kidnap gate and a failed attempt follows the
failed-kidnapping route; dead organic NPCs always succeed; animals are offered
feeding only when K.O. or dead and always succeed; full-to-lethal draining
takes about 20 seconds with a one-to-one normalized hunger gain; depletion is
the vanilla lethal threshold; and feeding uses the standard Assault route for
both living and dead targets.

Updated `DESIGN.md` throughout: the provisional model, per-item findings,
feasibility summary, de-risking spikes, implementation phases and remaining
product details. The two product details left open are clone visibility in
non-vampire creation and whether feeding force-stops when the vampire's hunger
bar is already full; both were resolved by the user's clarifications in D5. No
code, manifest or packaged binary changed.
Documentation only; the unchanged baseline still passes **2/2 tests**.

## D5 — Clone visibility and continued feeding clarifications

Recorded the user's final planning clarifications. Vampire clone races are
offered only for explicit vampire creation and must be excluded from ordinary
creation, surgeon, recruit and every other race picker. Feeding continues when
the vampire's hunger bar is already full: the bar remains capped at 100% with
no further vampire effect, while the target's normal blood-loss drain and
rules continue unchanged.

Updated `DESIGN.md` throughout: the summary, provisional model, race-clone and
feeding findings, verification coverage, implementation phases and the final
product-details section. No product questions remain open from planning; the
remaining work is technical validation and implementation. Documentation only;
no code, manifest or packaged binary changed. The unchanged baseline still
passes **2/2 tests**.

## D6 — Phase 0 de-risking spikes

Implemented and verified the three spikes from `DESIGN.md`:

1. **Race clone and persistence.** `IModDataPhase.EditLateData` clones
   Greenlander (`17-gamedata.quack`) as
   `hemo-spike-greenlander-vampire` ("Greenlander Vampire"), copies the record
   and appends it to the original's race group. The live data grew from 55,154
   to 55,155 records; the original remained present; the editor's actual race
   list included the clone. A player character spawned with the clone race
   saved under a temporary `hemo-spike-0f8e44a` folder and, after loading that
   save in a fresh process, still reported `race=Greenlander Vampire` and
   `loadoutRace=Greenlander Vampire`.
2. **Feeding task, vanilla blood loss and native Stop.** The mod-owned task
   row 1000 uses `ITaskOwner`/`ITaskHandler` and drains the target's
   `MedicalState.Blood` by the normalized rule. On a full K.O. target with
   starting/capacity blood `79.6979`, blood was `0.2714` after 301 ticks and
   the task ended at `-79.9415` after 606 ticks (about 20.2 game seconds).
   The game produced one `BloodLoss` death event (no killer) on the following
   tick. Issuing the native `stop` command during another feed ended the task
   with `TaskEnd.Stopped`; blood stayed at `64.0764` over 65 further ticks.
3. **Both-mode start prompt and creation hand-off.** A Harmony prefix on the
   shared `FrontendScreens.TitleAction` shows `Start as a vampire?` through
   the game's shared confirmation flow. Headless `--ui faithful` and
   `--ui meitou` runs both showed the YES/NO message, returned to the title
   on NO, and opened scenario selection with the pending flag on YES. After
   Begin, the actual editor invoked the observed race-list path with
   `editor.sawPending=True` and `editor.sawClone=True` in both modes.

Added `VampireFeedingRules` in Core with unit tests for the 20-second
full-to-lethal drain and equal normalized hunger gain. The adapter now uses
API 11, reflecting the later hooks used by the spike. These spikes are narrow:
the feed path assumes a full starting pool as capacity and bypasses target
selection, the prompt flag is observation-only and not yet consumed by a real
filter, and no rendered-mode screenshot test was done.

Verification: solution builds clean (0 warnings, 0 errors), **4/4 tests**
pass, `meitou-tools mod-check` on Opportunix for 120 ticks passes, and the
three headless game evidence runs completed without mod faults. The temporary
save was copied to the ignored local artifact folder and removed from the
user's save list. No other mod folder or persistent user save was reused.

## Changelog

| Date | Change |
| --- | --- |
| 2026-12-26 | **D6 — Phase 0 de-risking spikes.** Added one cloned race with editor/save-load evidence, a task-based blood-drain/death/Stop probe, and the shared title Yes/No prompt with both-mode creation observation; added pure feeding maths plus tests and raised the manifest to API 11. Temporary spike scaffolding, not the finished feature set. |
| 2026-12-26 | **D5 — Clone visibility and continued feeding clarifications.** `DESIGN.md` now restricts vampire clones to explicit vampire creation and allows feeding to continue at a full hunger bar with no further vampire effect and unchanged target blood loss. Closed the remaining planning questions. Documentation only. |
| 2026-12-26 | **D4 — Revised wishlist alignment.** Reconciled `DESIGN.md` with the manually edited wishlist: both-mode start prompt, skin-tone lock, organic/dead/animal feed rules, 20-second normalized drain and lethal depletion, failed-kidnap route, standard living/dead Assault reporting; narrowed open details to two choices. Documentation only. |
| 2026-12-26 | **D3 — Design and feasibility assessment.** Added `DESIGN.md` with wishlist feasibility, technical risks, provisional design, staged plan and open decisions; linked it from README and AGENTS and updated status/API wording. Documentation only; no gameplay implementation. |
| 2026-12-26 | **D2 — Shared user-level SDK and docs cache.** Moved the canonical SDK/docs to `%LOCALAPPDATA%\Meitou\shared`, removed verified-identical Hemopepsia duplicates (~855 MB saved), updated docs sync/README/AGENTS/SETUP to shared paths. Mod binaries unchanged. |
| 2026-12-26 | **D1 — Independent minimal Meitou code-mod skeleton.** Created solution, Core/adapter/tests projects, manifest, `.mod` stub, local SDK/docs snapshot and adapted helper scripts. No gameplay behavior yet. |
