# Hemopepsia — Developer Status

> **Snapshot:** 2026-12-29
> **Phase:** full implementation plus daytime sun exposure, the creation note, Vampirism and the feeding animation in code; build, tests and headless load check green; in-game verification pending.

## Current state

- Local Git checkout on `main`; `origin` is the public GitHub repository
  `jacquix/Hemopepsia`.
- Code mod pinned to Meitou **0.58.0** (`Meitou.References` 0.58.0,
  `gameVersion >=0.58.0 <0.59.0`, `apiVersion` 11).
- Current mod release version: **0.1.4** (D37; see
  `release/Hemopepsia-0.1.4.zip`).
- The shared per-user SDK is `[Meitou shared folder]\dotnet\dotnet.exe`;
  the shared Meitou v0.58.0 docs snapshot (119 files) is at
  `[Meitou shared folder]\docs\v0.58.0\`.
- `HemopepsiaMod` implements `IMod` and `IModDataPhase`. The production code
  implements all planning phases: organic vampire race clones, the shared
  start prompt with a creation-only clone allowlist, skin-tone locking, food
  lockout, the full Feed task, and standard Assault reporting.
- The old Phase 0 probe classes and no-op `HemopepsiaSystem` were removed.
  Local verification commands are now `hemo-debug-race`, `hemo-debug-feed`
  and `hemo-debug-status`. The original probe transcripts remain under the
  git-ignored `artifacts/spikes/` folder.
- The user reported that initial in-game testing of the feeding mechanic and
  the Assault trigger when feeding succeeded worked well. Their follow-up
  requested pick-up-based Feed availability for down/asleep human NPCs
  (excluding friendly and player-faction characters), implemented in D8.
- D9 adds a separate daytime sun-exposure hazard for player-owned Hemopepsia
  vampires: a Bad status effect plus vanilla acid-rain part damage, scaled by
  cloud cover, rain and a Deadlands regional protection factor.
- D10 adds the `Tech Hunter's Notes: Hemopepsia` item and grants one to the
  main created player vampire when an explicit vampire start is confirmed.
  Its text is embedded from the root note file.
- D11 adds the custom Vampirism skill in the Thievery column, its
  hunger-tiered attribute/skill bonus, always-present status effect, unique
  victim feeding progression and a saved per-feeder victim ledger. The skill
  group is hidden for non-vampires in both stats-window UIs.
- D12 added a feeding animation through `CharacterCold.ModClip`; D13 replaced
  its `eat` clip with the kneeling `medic` clip after in-game feedback. The
  floating progress bar was not added. A bespoke feeding animation is a
  shelved future addition.
- `DESIGN.md` records the feasibility assessment and working design for
  `Hemo Wishlist.txt`; all product clarifications received in planning are
  recorded and no product questions remain open.
- Default install target: `[Kenshi installation folder]\mods\Hemopepsia` (not auto-enabled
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
and installed `meitou-tools` 0.51.0 `mod-check` on `[savegame]` passed. The
packaged and installed mod loaded as `hemopepsia` from `Hemopepsia`
(`Hemopepsia.Meitou`, `Hemopepsia.Core`). Deployed to
`[Kenshi installation folder]\mods\Hemopepsia`; it is not yet enabled in `mods.cfg` and no
in-game launch has been performed.

## D2 — Shared user-level SDK and docs cache

Both mod workspaces previously held duplicate 847.5 MB SDK copies and 7.3 MB
docs snapshots. The canonical copies moved to `[Meitou shared folder]\`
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
rules continue unchanged. (D30 later replaces the "no further vampire effect"
part with a x10 healing-rate benefit while the hunger bar is full.)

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
pass, `meitou-tools mod-check` on `[savegame]` for 120 ticks passes, and the
three headless game evidence runs completed without mod faults. The temporary
save was copied to the ignored local artifact folder and removed from the
user's save list. No other mod folder or persistent user save was reused.

## D7 — Full implementation in code

Replaced the Phase 0 probes with the production implementation:

- **Data and rules:** `VampireRaceCatalog` clones every available playable,
  organic (not `is robot`) race in `EditLateData`, keeps original records and
  adds each clone to its original race groups. Clone ids use the
  `hemopepsia.vampire.` prefix; names get the ` Vampire` suffix. Pure helpers
  cover identity, target policy and blood/hunger maths in `Hemopepsia.Core`.
- **Creation:** the title Yes/No prompt now sets a pending flag consumed only
  by a new-game creation world. It supplies the player faction's creation
  race allowlist with the clones and activates a visibility filter for that
  session. Outside explicit creation, clones are removed from the playable
  race list; the creation editor returns only clones. The state clears when
  creation ends or a save loads.
- **Skin tone:** vampire drafts clamp their `Skin Tone` colour control to the
  existing colour with the highest luminance, across creation and later
  editor edits. The lock is applied to the Set/Randomise/Reset/SetRace/
  SetFemale/Import paths, the live editor session and final sanitized looks.
- **Food:** Harmony gates `FeedSystem.CanEat`, the direct `Eat` path and
  `EatsLimbs` for vampire races, so food gives them no hunger.
- **Feed:** right-click `Feed` is a mod UI extension backed by a command and
  an owned task. It walks with the movement handler, applies the Kidnap
  chance/failed reaction where the offer needs it (availability was later
  widened by D8 to ordinary Pick Up targets), uses computed vanilla blood
  capacity for the 20-second
  full-to-lethal drain, adds the equal normalized hunger gain, continues at a
  full bar, stops at Stop/End or the lethal blood boundary, and keeps feeding
  state tied to task lifetime.
- **Crime:** feeding refreshes the standard pending Assault and invokes the
  normal Assault/witness route for living, animal and dead organic targets.

Removed the old spike classes and unused no-op system; renamed the local
verification commands to `hemo-debug-race`, `hemo-debug-feed` and
`hemo-debug-status`. No persisted state shape was added (active feeding is
transient; the cloned race id is the persistent vampire marker).

Verification: solution builds clean (0 warnings, 0 errors), **15/15 tests**
pass, and headless `meitou-tools mod-check` on `[savegame]` for 120 ticks passes.
Per the agreed sequencing, this round leaves full in-game verification and
bugfixing for the next pass.

## D8 — Pick-up-based Feed availability

The user's initial in-game test confirmed that feeding and the Assault trigger
work. The requested change makes Feed follow the ordinary Pick Up availability
for living human NPCs instead of requiring the Kidnap branch:

- A living organic NPC is feedable when down or asleep, not carried or
  imprisoned, and neither friendly to nor in the player's faction. Friendly and
  player-faction characters are excluded even though the game lets the player
  pick them up freely.
- When the game would offer Kidnap for that target, the kidnapping chance and
  failed-kidnap route still apply. When the game offers a plain Pick Up with no
  assassination skill roll, feeding succeeds unconditionally.
- Dead organic targets and K.O./dead animals keep their existing unconditional
  rules.

Updated the pure policy and tests, the snapshot UI eligibility (using the
canonical `KidnapOffered` gate only to decide whether a roll is needed), and
the live task validation (down/sleep, carried, prisoner, same-faction and
World.RegardsFriendly checks). The command now carries whether that Feed row
needs the Kidnap roll into the task.

Verification: build clean (0 warnings, 0 errors), **17/17 tests** pass,
headless `meitou-tools mod-check` on `[savegame]` for 120 ticks passes, and the
installed build is refreshed for the next in-game check.

## D9 — Daytime sun exposure for player vampires

Implemented the user's subsequent standalone request: while outside in
daytime, the player's vampire burns like unprotected acid rain. The final
decisions were confirmed after a planning-only pass:

- **Scope:** only loaded, living player-owned characters whose race id is a
  `hemopepsia.vampire.` clone. No NPC or non-vampire player character receives
  the effect or damage. No acid-rain racial immunity is copied, so Hiver
  vampires are affected. Armor is ignored.
- **Exposure:** require `World.Daytime`, `World.Sight.Outdoors(slot)`, and
  `World.Shelters.At(world, position) == Shelter.None` (direct sky, not a roof
  or enclosed structure).
- **Damage:** call `MedicalState.AcidRain(dt, protection, constants)` with the
  same DamageTaken time scaling as native weather, bracketed by
  `HealthObservers.Before/After(..., HealthChangeKind.Environment)`. This
  uses vanilla acid-rain part/blunt behaviour rather than a separate HP path.
- **Status effect:** registered `hemopepsia.sun_exposure` ("Sun Exposure"),
  Bad tone, Refresh with one stack, `derived` + `no-cure` tags, description
  and no stat modifiers. While exposed it is refreshed for 0.01 game hours;
  otherwise removed. It persists through vanilla STATS status-effect fields,
  so no new saved schema is introduced.
- **Protection:** `P` is passed through the acid-rain helper's existing
  `1 - P` multiplier, and the strongest applicable source wins:
  clouds `0.40 × clamp(CloudDensity,0,1)`, rain `0.40` when
  `WeatherState.Rain > 0`, and Deadlands `0.80`. The frame-side
  `ModFrame.Weather` state supplies clouds/rain; `RegionNameAt` supplies a
  per-player region with the weather region as fallback. Other reduced-sun
  regions can be added to the regional table; Deadlands is the named base
  case.

Added `SunExposureRules` in Core with tests for the exposure predicate and
protection math, `SunExposureSystem` plus a frame-side weather cache, the
status-effect registration, and sun diagnostics appended to `hemo-debug-status`.

Verification: clean build (0 warnings, 0 errors), **34/34 tests** pass, and
headless `meitou-tools mod-check` on `[savegame]` for 120 ticks passes. The
installed build is refreshed. In-game confirmation is still pending.

## D10 — Creation note item

Implemented the user's request for one readable note in the player inventory
when vampire character creation completes:

- **Item:** registered a new `hemopepsia.tech_hunters_notes` ITEM named
  `Tech Hunter's Notes: Hemopepsia` in late data. It is cloned from the
  shop-stocked Wanted note `56685-Dialogue.mod` (WANTED: Ells), with other
  Wanted-note items as fallbacks. That gives it the common 1×1 parchment/Letter
  icon, `item function` 13 (book), one-item stack and Wanted-note fields. Its
  `description` is replaced by the exact text of the repository root file
  `Tech Hunter's Notes Hemopepsia.txt`.
- **Text packaging:** the root text file is included as an embedded assembly
  resource (logical name `Hemopepsia.Meitou.TechHuntersNotes.txt`). A direct
  post-build check confirmed the embedded string is identical to the root
  file. The note is not added to any vendor list.
- **Grant timing:** a Harmony prefix on
  `PlayerSystem.FinishInitialCreation` captures `InitialCreationMembers` before
  vanilla clears them; the postfix runs only while
  `VampireCreation.Pending` is set (explicit vampire start). It chooses the
  first initial member that resolves to a player-owned Hemopepsia vampire clone,
  creates one quantity-1 note through `Population.Items.Create`, and inserts it
  with `Inventory.Add`. Loading a save does not call this path.
- **Diagnostics:** `HemopepsiaNote.Describe()` appends `note.lastGrant=...` to
  `hemo-debug-status`. `HemopepsiaNoteIdentity` in Core has stable id and title
  constants with tests.

The item has no new save fields; it is an ordinary saved inventory item. Added
the root text file to the repository as the source of the embedded content.

Verification: build clean (0 warnings, 0 errors), **36/36 tests** pass, and
headless `meitou-tools mod-check` on `[savegame]` for 120 ticks passes. The
installed build is refreshed. In-game confirmation of the note is pending.

## D11 — Vampirism skill

Implemented the user's skill design:

- **Skill registration/UI:** `AddSkill` adds `hemopepsia.vampirism`, label
  `Vampirism`, `SkillColumn.Thievery`, `Start = 0`, `Group = "Vampirism"`.
  Both stats-window implementations (faithful `StatsWindow.StatColumn.Add` and
  Meitou `MeitouStatsWindow.DrawSkillColumn`) are wrapped with a thread-local
  lead context; a `ModSkills.Listed` postfix removes the whole Vampirism group
  when that lead is absent or not a Hemopepsia vampire clone.
- **Bonus targets:** Strength, Toughness, Dexterity, Perception; Melee Attack,
  Melee Defence, Dodge, Martial Arts; Stealth, Assassination and Athletics.
  Ranged skills, weapon skills and every other skill are excluded.
- **Dynamic bonus:** every living Hemopepsia vampire (player or future NPC)
  gets a character modifier set under `world.Modifiers.ForCharacter(id)` with
  key `hemopepsia.vampirism`. Each of the 11 targets has one
  `ModifierOp.Scale` term with amount
  `skillLevel / 100 × tierFactor`: full factor 1 at Hunger ≥ 2.0 (HUD 200+),
  half factor 0.5 at 0.9 ≤ Hunger < 2.0 (HUD 90–199), none below 0.9. Scale is
  the engine's cumulative modifier operation, so other bonuses/penalties and
  injuries combine as usual. Terms are only rewritten when the desired scale
  changes; the cache is cleared on `IWorldReady`.
- **Status effect:** one Good-tone `StatusEffect` named `Vampirism`
  (`hemopepsia.vampirism`) is applied with infinite duration to every living
  vampire, including at skill 0 and any hunger tier, and removed when no
  longer a living vampire. It has no terms itself; the dynamic modifier terms
  carry the actual bonus. It is tagged `derived` and `no-cure`.
- **Progression:** `VampireFeedSystem.TryBeginFeeding` calls the vampirism
  system after a successful Kidnap roll / unconditional start and before the
  feeding phase. On a new victim the skill calls
  `ModSkill.Gain(stats, 0.2519f)`. On the cap-101 game curve four gains from 0
  cross level 1 (0.25 alone would reach only about 0.993). Every target type
  gives the same gain. The same feeder cannot gain twice from the same victim:
  the pair is stored as two `LastingId` values.
- **Persistence:** `VampirismSystem` implements `IModSaveData` under the system
  name `hemopepsia.vampirism`; it writes/reads a versioned, sorted binary
  ledger (documented in `DATA_SCHEMA.md`) and implements `IStateHashed`.
  `GetOrGive` creates lasting ids on the first successful feed; saving uses
  the stored ids and does not touch the world.

Added `VampirismRules` in Core with threshold/scale/XP-curve tests, the
vampirism system and UI filter, and `vampirism.*` diagnostics in
`hemo-debug-status`.

Verification: clean build (0 warnings, 0 errors), **51/51 tests** pass, and
headless `meitou-tools mod-check` on `[savegame]` for 120 ticks passes. The
installed build is refreshed. In-game confirmation of skill values, UI hiding
and the saved ledger is pending.

## D12 — Feeding animation

Added feeding-state animation after the user chose the existing `eat` clip and
declined the optional floating bar:

- During `VampireFeedSystem.UpdateFeeding`, after the validity/reach checks
  and before the blood drain, the actor receives
  `CharacterCold.ModClip = new ModClip("eat", world.Tick + 1)` on every
  feeding tick. `eat` is the existing whole-body looping `cannibaleating`
  animation record; approach still uses normal movement animations.
- `ActiveFeed.AppliedClip` records the exact clip value applied. `Finish`, the
  native `Ended` task callback and `RemoveWithoutEnding` call
  `ClearFeedingClip`, which clears `ModClip` only when it is still ours. The
  one-tick `Until` also lets the forced clip lapse if an unexpected path stops
  refreshing it.
- `RemoveWithoutEnding` now takes the `World` so it can clear this display
  state on actor-dead/task-no-longer-running paths.
- The animation is display-only: no position, reach, blood drain, save data or
  state shape changed. The target's Blood bar and actor's Hunger bar remain
  the numeric feedback.

Verification: clean build (0 warnings, 0 errors), **51/51 tests** pass, and
headless `meitou-tools mod-check` on `[savegame]` for 120 ticks passes. The
installed build is refreshed. In-game visual alignment is left to the user's
adjustment pass.

## D13 — Kneeling medic placeholder and shelved bespoke animation

The user confirmed that the `eat` animation starts and stops as intended, but
its standing pose is meant for a victim tied at prisoner-pole height and read
as feeding above a downed target. They chose the existing first-aid kneel for
now and asked for the bespoke animation to be recorded as a potential future
addition.

- Changed only `VampireFeedSystem.FeedingClipName` from `eat` to `medic`. The
  same `ModClip` set/refresh/cleanup path now forces the base game's looping
  whole-body `medic` kneel during the feeding phase.
- The `medic` clip is used by first aid while kneeling beside a downed patient.
  It replaces the standing `eat` pose and may read partly as treatment; visual
  confirmation is pending.
- Recorded in `DESIGN.md` under "Potential future additions" that a bespoke
  kneeling bite/drink animation is shelved. It would need a custom
  animation-only Ogre skeleton clip and `ANIMATION_FILE` links plus rig checks.
  The native pick-up/carry/drop alternative was investigated and is not planned
  now; the floating progress bar remains unnecessary.

Verification: clean build (0 warnings, 0 errors), **51/51 tests** pass, and
headless `meitou-tools mod-check` on `[savegame]` for 120 ticks passes. The
installed build is refreshed.

## D14 — Dossier text review and in-game description update

The user revised the root dossier text and asked for a spelling pass and for
the new content to be inserted into the in-game note. Accepted their revised
wording, including the new "Hereditary?" question and extinction conclusion.
Spelling/name corrections made:

- `Hemopepsis` → `Hemopepsia`
- `adaption` → `adaptation`
- `shlocky` → `schlocky`

Rebuilt the adapter so its embedded `TechHuntersNotes.txt` resource carries
the revised text. A direct post-build comparison confirmed the embedded
string and root file are identical. The item record still uses the existing
late-data clone path, so no code or save-shape change was needed beyond the
embedded content.

Verification: clean build (0 warnings, 0 errors), **51/51 tests** pass, and
headless `meitou-tools mod-check` on `[savegame]` for 120 ticks passes. The
installed build is refreshed.

## D15 — Feed row for non-selected pointed NPCs

The user reported that Feed only appeared when the target NPC was selected.
The cause is in the snapshot contract: `CharacterSnapshot.Hud` is a seat-only
detail, present for selected or inspected characters and null for a merely
pointed right-click target. `VampireUiExtension.CanFeed` required `Hud` for its
robot/blood checks, so it refused all non-selected NPCs before reaching the
public target fields.

- `CanFeed` now requires the public `Body` and `Appearance.Race` and rejects
  robot races from `race.GetBool("is robot")`.
- When `Hud` is present (selected/inspected target), its blood-remaining guard
  still runs. When it is null, the public body/race/down/asleep/animal/faction
  and carried/prison fields determine menu visibility.
- Exact blood remaining and other live state remain validated in the task
  start path; the menu no longer depends on the seat-only Hud detail.

Verification: clean build (0 warnings, 0 errors), **51/51 tests** pass, and
headless `meitou-tools mod-check` on `[savegame]` for 120 ticks passes. The
installed build is refreshed.

## D16 — Witness remarks for non-criminal feeding

Added ambient speech-bubble feedback from witnesses when feeding a permitted
assault victim and no Assault pending state is applied:

- `VampireFeedSystem.MarkAssault` now returns whether the feeder is criminal
  after the standard Assault/SetPending calls (also treating a pre-existing
  pending crime as criminal). Only its initial call in `TryBeginFeeding` is
  used to decide whether the non-criminal remark path runs; later Assault
  refreshes do not repeat it.
- New `VampireWitnessRemarks` mirrors the game's witness visibility gates:
  awake, not dead/incapacitated, free, not imprisoned, not asleep, non-animal,
  non-player, and seeing the actor with `SightRay.Sees` (with the native
  `AggroSystem.RangeOf` and sneaking/spot-meter checks). The target and actor
  are excluded. The nearest visible witness is chosen; if that NPC cannot speak
  right now, the next visible candidate is tried.
- One phrase is selected deterministically from the world/actor/tick hash from:
  `Ugh. Disgusting.`, `Damn cannibals.`, `I'd rather starve.`, `What in the
  wastes is wrong with you?`, `Keep that corpse muncher away from me.`
  `DialogueSystem.Say` uses `OnlyWhenFree` and turns the witness toward the
  feeder. One remark is attempted per non-criminal feeding start; it is
  display-only, with no new save or schema state.

Verification: clean build (0 warnings, 0 errors), **51/51 tests** pass, and
headless `meitou-tools mod-check` on `[savegame]` for 120 ticks passes. The
installed build is refreshed.

## D17 — User-editable witness phrase file

The fixed witness phrase list is now loaded from
`mod/Hemopepsia/witness_phrases.txt` (deployed as
`[Kenshi installation folder]\mods\Hemopepsia\witness_phrases.txt`):

- `WitnessPhraseRules.Parse` in Core trims each line, ignores blank or
  whitespace-only lines, and accepts any number of remaining phrases in file
  order. Both LF and CRLF are handled by `File.ReadAllLines`.
- `VampireWitnessRemarks.Initialize(ModContext)` remembers `context.Folder`
  and logs the initial line count. At each non-criminal feeding start,
  `CurrentLines` rereads the file, so edits apply on the next use without a
  restart. A missing or unreadable file falls back to the five built-in
  defaults; an existing file with no non-empty lines makes witnesses silent.
- The five shipping defaults are unchanged and live in the new tracked mod
  file. No persisted game-data shape was added.

Added six Core parse tests (blank-line filtering, trimming, variable counts,
and zero-line silence). Verification: clean build (0 warnings, 0 errors),
**57/57 tests** pass, headless `meitou-tools mod-check` on `[savegame]` for 120
ticks passes, and the installed copy contains the phrase file.

## D18 — Public repository security audit

Audited the tracked working tree and every commit in history before the first
push. No credentials, API keys, tokens, private keys, personal email addresses,
local user-profile paths, or secret-bearing files were found. The only
non-public workspace data (`Hemo Wishlist.txt`, `artifacts/`, save/log files,
build output and provider config) is untracked or git-ignored and was not
staged. No history rewrite or secret removal was necessary. Added the
`origin` remote as `https://github.com/jacquix/Hemopepsia.git` and pushed
`main`.

## D19 — Installable release archive

Added a directly downloadable, install-ready build to the repository:

- `release/Hemopepsia-0.1.4.zip` contains one top-level `Hemopepsia/` folder
  with the manifest, `.mod` stub, Release `Hemopepsia.Meitou.dll` and
  `Hemopepsia.Core.dll`, and `witness_phrases.txt` (five entries).
- Archive entries use portable forward-slash names. Extracting into a Meitou
  mods root (for the default install, `[Kenshi installation folder]\mods`) creates the
  ready `Hemopepsia/` folder.
- `scripts/package-release.ps1` builds the solution in Release, checks all
  five required files, and regenerates the version-named archive from the
  manifest version. After the D37 0.1.4 build the archive is 46,494 bytes;
  its SHA-256 is
  `4da07f17fa6314e2a15a3fc1e5ab921d3a83aebb45ae4e60077d4a25c9d19d69`.
- Verification extracted the archive into a clean temporary folder and ran
  `meitou-tools mod-check` against that extracted `Hemopepsia` folder for 120
  ticks: PASS. This checks the actual archive payload rather than only the
  working build folder.

README now documents the archive contents, extraction target and regeneration
command.

## D20 — README placeholder cleanup

Replaced the remaining personal savegame name in the README verification
example with `[savegame]`, and replaced the hardcoded Kenshi root
in the README installation paths with `[Kenshi installation folder]`.
Documentation only.

## D21 — Documentation path cleanup

Audited every tracked Markdown document for machine-specific path strings.
Removed the absolute Kenshi, project-checkout and Git executable paths and the
user-profile tool paths from README, AGENTS, SETUP and this status file.

- Repository files and scripts are now addressed from the repository root
  (`./scripts/deploy.sh`, `.\scripts\verify-release.ps1`,
  `scripts/sync-meitou-docs.ps1`).
- Machine-local locations use the documented placeholders
  `[Kenshi installation folder]`, `[Meitou shared folder]` and
  `[Meitou tools folder]`.
- Build examples run `dotnet` from the shared Meitou SDK from the repository
  root instead of spelling an absolute executable path.
- Remaining personal savegame examples in AGENTS, DESIGN and DEV_STATUS now
  use `[savegame]` too.
- Corrected SETUP's stale manifest `apiVersion` from 3 to 11.

## D22 — Red eyes for vampire clones via LookTint

Implemented the `LookTint` route after the feasibility pass:

- New Core `VampireEyeTintRules` stores calibrated normalized iris/eye circles
  for all 19 head textures used by the current six cloned races and resolves
  them by texture basename (either slash direction, case-insensitive) only for
  `hemopepsia.vampire.` race IDs.
- New adapter `VampireEyeTintLook.Extras` is registered with
  `ModContext.AddLookExtras` in `HemopepsiaMod.Initialize`. It returns one
  pure-red `LookTint(LookArea.Head, ...)` per look with `Strength` 1,
  `Softness` 0.2 and `MaxLightness` 1. Unknown or changed head textures get no
  tint. This is per-character look data, with no save schema or texture assets.
- Human and Shek circles target the iris; Hive circles cover the dark eye
  island. `LookTint` preserves brightness, so Hive eyes read as dark red.
- Added nine Core lookup tests (per-atlas calibration values, all 19 texture
  filenames with case/separator normalization, and non-vampire/unknown
  fallback).

Verification: clean Debug and Release builds, **66/66 tests** pass in both,
headless `mod-check` passes on the packaged folder, and a fresh extraction of
the rebuilt archive also passes. An offscreen test session loaded `[savegame]`
and spawned temporary Greenlander, Shek, Hive Worker Drone, Hive Soldier
Drone, Hive Prince and Scorchlander Vampire characters. Red eyes were visible
on Greenlander, Scorchlander, Hive Worker Drone and Hive Soldier Drone; Shek
and Hive Prince had no clean front view in the capture session and remain for
the user's in-game check. The rebuilt `release/Hemopepsia-0.1.0.zip` is 39,555
bytes, SHA-256
`cc518d9904ddf6150d02325406b14d3c2834e78f656d0ee209c70356360a44bf`.

## D23 — Witness wording: corpse muncher

Replaced the previous default witness wording with
`Keep that corpse muncher away from me.` The witnesses should react to the
apparent cannibalism without implying they noticed the specific act of blood
drinking. Updated the built-in fallback, the shipped phrase file, the tests and
the documentation; rebuilt the release archive. No logic or save shape
changed.

## D24 — Halve the feeding progression speed

At the user's request, changed the core feeding rate to half its previous
speed. `VampireFeedingRules.FullDrainSeconds` is now 40 seconds (was 20):
normalized blood drain falls from 5 to 2.5 percentage points per second, and
the equal normalized hunger gain falls from 0.15 to 0.075 hunger points per
second at the 3-point scale. A full pool to the lethal threshold now takes
about 40 seconds; the target's blood loss and the feeder's hunger fill slow
together. No API, save shape or UI change was needed.

Updated both feeding-rule tests to the 40-second expectations and the current
DESIGN summary, rate section and confirmed product details. Verified Debug and
Release **66/66 tests** and a clean extracted-archive headless `mod-check`.
Rebuilt the release archive: 39,555 bytes, SHA-256
`cc518d9904ddf6150d02325406b14d3c2834e78f656d0ee209c70356360a44bf`.

## D25 — Adopt Meitou 0.53.0

Updated the project and manifest to Meitou **0.53.0**:

- `Meitou.References` is now 0.53.0 and `gameVersion` is
  `>=0.53.0 <0.54.0`. The 0.53.0 manuals still report code-mod API 11, so
  `apiVersion` remains 11.
- Synced the 116-file v0.53.0 docs snapshot and updated current version pins,
  examples and documentation references (historical status entries remain
  records of their own checkpoints).
- No C# source change was required: the project builds clean against the
  0.53.0 references, all **66/66 tests** pass, the reflection target
  `ContextMenuWindow.KidnapOffered` is still present, and `Initialize` plus its
  Harmony patches run in the headless check.
- `meitou-tools` 0.53.0 `mod-check` on `[savegame]` (`Opportunix`) for 120
  ticks: PASS. Rebuilt the release archive: 39,552 bytes, SHA-256
  `d63886da3cc14e1d93adb93696b0243d913ba550878fec54f7e5aeabb02e2262`.

The headless smoke check proves loading and initialization, not every
in-game behaviour path; the existing in-game verification note still applies.

## D26 — Live Vampirism bonus breakdown in the character sheet

The Vampirism skill row was visible but its description only listed generic
groups of affected stats. It now shows the actual current percentage for each
target, recalculated whenever either stats window builds the profile details:

- `VampirismRules.CurrentBonusLine` formats `<stat> +X.XX%` in invariant
  culture from the same `BonusScale(level, Hunger)` used by the live modifier.
- `VampirismSystem.RefreshProfileAffects(CharacterSnapshot?)` reads the
  profile's own current `ModSkills` level for `hemopepsia.vampirism` and its
  current `Body.Hunger`, then fills the registered skill's mutable `Affects`
  list with all 11 target stats using the game's localized stat labels. It
  does not use the `_appliedScale` cache. Non-vampires, a missing profile or a
  missing skill index get the original three generic lines.
- Two Harmony prefixes call it with the exact profile being rendered:
  `StatsWindow.AddModSkillDescription` for the faithful UI and
  `MeitouStatsWindow.TryResolveSelectedStat` for the Meitou UI. Thus every
  description build/frame sees the selected character's live values.
- Added five inline formatting test cases; the suite is now **71/71**.
  Verification: clean build, tests pass in Debug and Release, and Meitou
  0.53.0 headless `mod-check` on `[savegame]` for 120 ticks passes. Rebuilt the
  release archive: 39,706 bytes, SHA-256
  `b96a1ba2bae1e0a3201c87607fd814c9611b548bdf0a5a7b631b8b73d5c561f0`.

## D27 — Feed success-chance indicator

The Feed context-menu row now carries the same chance column as Kidnap and
Stealth KO:

- `UiMenuVerb` has no chance field, so the Feed caption uses the game's own
  context-menu encoding: `Feed\t<N>`, where `N` is the integer 0-100 percentage
  produced with the same invariant rounding/clamping as the native
  `WithChance` captions. The menu's own `SplitChance` parser moves the number
  into its right-hand `%` column.
- `VampireFeedPolicy.SuccessChancePercent` uses the target's current
  `CharacterSnapshot.KidnapChance` when Feed requires a Kidnap roll, matching
  the native Kidnap row; dead, animal and plain Pick Up targets are
  unconditional and show 100. Missing chance falls back to 100 like Kidnap.
- Feed now operates on the selection's lead (the last selected character),
  because that is the actor against which `KidnapChance` is calculated and
  matches the native Kidnap/KO menu semantics. The target's snapshot is still
  used without the seat-only Hud requirement.
- Added six chance formatting/calculation cases; the suite is now **77/77**.
  Clean build, Debug/Release tests and Meitou 0.53.0 headless `mod-check` pass.
  Rebuilt the archive: 39,893 bytes, SHA-256
  `139dbc89dd80db58085b67c59a918305d4e51c2327617c4133e20212685c50c5`.

## D28 — Adopt Meitou 0.56.0

Updated the project and manifest to Meitou **0.56.0**:

- `Meitou.References` is now 0.56.0 and `gameVersion` is
  `>=0.56.0 <0.57.0`. The 0.56.0 manual still reports code-mod API 11, so
  `apiVersion` remains 11.
- Synced the 118-file v0.56.0 docs snapshot and updated current pins, examples
  and tool guidance; historical status entries remain historical records.
- No C# source change was required: the project builds clean against 0.56.0,
  all **77/77 tests** pass, the reflection targets
  `ContextMenuWindow.KidnapOffered` and `FrontendScreens.<player>P` still exist,
  and `Initialize` plus its Harmony patches run in the headless check.
- `meitou-tools` 0.56.0 `mod-check` on `[savegame]` (`Opportunix`) for 120
  ticks: PASS. Rebuilt the release archive: 39,905 bytes, SHA-256
  `baf6e42227f8e49102c66412873ed3bb425277d9f99f773de1df1dbf854743b8`.

The headless smoke check proves loading and initialization, not every in-game
behaviour path; existing in-game verification notes still apply.

## D29 — Lethal-drain killer attribution

Feeding a living target to death now gives the player feeder the native kill
credit instead of leaving the death uncredited (or credited to an earlier
melee defeater):

- The game's effective killer field is `CharacterCold.DefeatedBy`.
  `CombatSystem.Died` reads it (not the `CharacterDeath.Killer` observer
  payload) when `MedicalState.DeathCharged` is false: it applies
  `FactionDeeds.Died` (the `Killed` relation event and squad memory) and, for a
  player defeater, `UniqueCharacters.Died` with player responsibility.
- When a living feed target crosses the lethal blood boundary,
  `VampireFeedSystem` records a pending victim-to-feeder credit. A Harmony
  prefix on `DeathObservers.Report` claims that credit before any death
  observer runs, sets `DefeatedBy` to the player feeder, and passes the same
  feeder through the event's `Killer` argument (so `KillerFaction` is computed
  from them). `DeathCharged` is deliberately left false.
- Credit requires `DeathCause.BloodLoss`, an unreported death, no killer
  argument, no charged death, and a still-resolved player feeder. A real
  killing blow, a death of another cause, or feeding an already-dead corpse is
  left to the original path. Pending entries are dropped on any other report,
  when the blood is restored above the boundary, or after 300 ticks; they live
  only in memory and add no save field.
- `VampireFeedPolicy.ShouldCreditDrainKill` holds the pure living-target /
  lethal-boundary gate. Four tests were added; the suite is now **81/81**.
- Live headless check on `[savegame]`: a spawned Scorchlander Vampire player
  character fed a spawned K.O. Dust Bandit for 1,220 stepped ticks; the target
  reached `state=dead`, `completed=1`, `credited=1`, and the reported death was
  `cause=BloodLoss`, `killer=<the feeder>`, `killerFaction=<the player
  faction>`. The test faction's relation was already at its minimum, so the
  separate relation delta was not observable; the live run verifies the credit
  hook and killer payload, while the native `CombatSystem.Died` consumer path
  is verified statically against 0.56.0 (it reads the `DefeatedBy` this hook
  sets before dispatching observers).
- Verification: clean Debug/Release builds, **81/81 tests**, 0.56.0 headless
  `mod-check`, and the extracted archive. Rebuilt archive: 40,739 bytes,
  SHA-256
  `ae64036bafe6c07d16157328de63579e3f449d65e2b32086915546379c7aecdc`.

## D30 — 0.1.1: wider Feed reach and full-hunger healing

Two small gameplay changes, released as **0.1.1**:

- `FeedReach` rises from 3.0 to **4.0 distance units** for starting a feed;
  an active feed keeps its existing extra 1.0 tolerance. The PC can feed while
  standing next to the target rather than needing near-overlap.
- While a living Hemopepsia vampire's Hunger is full (**3.0** on the 0-3 bar),
  a character-scoped modifier multiplies `BodyNumber.HealRate` by **10**:
  key `hemopepsia.vampirism.full-hunger-heal`, `ModifierOp.Multiply`, amount
  `VampireFeedingRules.FullHungerHealMultiplier`. The native
  `MedicalState.HealRate` still reads `ctx.Race.HealRate`, so the ordinary
  native healing/part-treatment/stun/blood-recovery consumers receive the
  factor, and it composes with the game's Healing rate setting and other
  modifiers. The modifier is removed when Hunger drops below full or the
  character dies/leaves the vampire race. It is derived from live Hunger and
  re-applied after load; there is no new save field. The Hunger cap and the
  target's blood-drain rate are unchanged.
- `VampirismSystem` tracks the full-hunger modifier state separately from the
  skill-scale modifiers and clears both keys correctly. Its debug status now
  reports `vampirism.fullHeal=<count>`.
- Live headless check on `[savegame]` with a spawned full-hunger Scorchlander
  Vampire: after feeding started, `hemo-debug-status` reported
  `vampirism.applied=1;vampirism.fullHeal=1`; after the drain finished and the
  actor's Hunger naturally fell below full, it reported `fullHeal=0`, while
  the same run still reported `credited=1` for the lethal feed. This confirms
  the modifier is applied and removed at the Hunger boundary; the x10 numeric
  result follows from the `BodyNumber.HealRate` multiply read by
  `MedicalState.HealRate` in the 0.56.0 assembly.
- `VampireFeedingRules` now owns the full-Hunger threshold and factor; four
  boundary cases were added and the suite is **85/85**. No persisted shape was
  added.
- User rule recorded in `AGENTS.md`: every change, including small edits,
  bumps the patch version in both `ModIdentity.Version` and the manifest and
  rebuilds the versioned archive. `ModIdentity.Version` and
  `mod/Hemopepsia/meitou.json` are now **0.1.1**; the old 0.1.0 archive was
  removed.
- Verification: clean Debug/Release builds, **85/85 tests**, 0.56.0 headless
  `mod-check`, installed check and clean extracted-archive check. Rebuilt
  archive: 41,088 bytes, SHA-256
  `85386b8c526e0893b385335b88519828aa72d4988f7d0edefd82e5c862a6b141`.

## D31 — Local-only implementation delivery rule

The user set a new workflow rule, recorded in `AGENTS.md`: after new
implementations, update only files on this local computer — the workspace and
the deployed mod when applicable. Do not create a git commit or push to GitHub
unless the user explicitly requests it. Finished implementations are therefore
expected to remain as uncommitted local changes.

This was a process-only rule change. It did not alter mod source, the
manifest, the release version or the archive at that point; the release
remained **0.1.1** until D32.

## D32 — 0.1.2: Feed as a real mod job

**Superseded for manual Feed by D33:** D32 added the permanent job list row
for every right-click Feed. D33 keeps the job route only for Shift+right-click
permanent assignment and moves the normal one-shot action to the hidden
second-list order path.

The Feed action now uses the supported Meitou job route instead of a bare
task start with `TaskSource.Order` provenance:

- The right-click `StartFeedCommand` validates the target and stores a
  per-actor `FeedIntent` (target and Kidnap-roll flag). It inserts a
  `PermaJob.OfCharacter(Row, target)` for row 1000 at the front of the actor's
  `Jobs` list and requests a decision. The previous direct `TaskStart.Start`
  call is gone.
- `VampireFeedSystem` implements `IChooserOwner`. Its `Register` calls
  `ChooserRegistry.Jobs(Row, IJobSource)`. `CanRun` is a read-only eligibility
  check and returns `DecisionCheck.Runs` for the active Feed job; `Start`
  launches the approach/feeding task with `TaskSource.Job` and the current job
  index; `Stop` cancels. `AddJobType(Row, "Feed")` was already registered, so
  `AiSystem.ActivityText` now finds the name `Feed` through `ModJobText`.
- Both the approach `GoTo` and in-place `Idle` requests use `TaskSource.Job`
  and the current job index. Switching from GoTo to Idle also updates
  `RunningTask.Task`; without that sync the job source saw `Runs == false`,
  restarted Feed every decision, and logged many starts. The fixed live run
  recorded one `jobStarts`, `started=1` and `completed=1` after 1,220 stepped
  ticks.
- `TaskEnd.Replaced` drops only the active task/clip. The intent and Feed job
  remain so feed can resume after higher-priority combat/orders finish.
  `Done`, `Stopped`, actor/target loss, invalidity or removal of the job clear
  both. Job insertion/removal adjusts a running job provenance index.
- Manual Feed still requires the Jobs switch, as with any normal job. The
  background NPC hunger director and automatic NPC vampire feeding were
  discussed in planning only and are not implemented in this change; existing
  `IsPlayer` gates remain for the manual player action.
- `Ready` removes stale Feed jobs because active feed state and intents are
  transient and not saved. `hemo-debug-status` now reports `intents`,
  `jobChecks`, `jobStarts` and `selected.activity` for verification.
- Live headless check on `[savegame]`: after the right-click-equivalent debug
  command, `selected.activity` was `Feed`, `intents=1`, `jobChecks=2`,
  `jobStarts=1`; after the 1,220-step drain, the target was dead,
  `completed=1`, `credited=1`, `intents=0`, `jobChecks=164`, `jobStarts=1`,
  and the death remained `BloodLoss` attributed to the feeder. This verifies a
  stable single job run and the HUD label; a separate standard-job contender
  was not injected in the harness, so non-preemption by lower-priority jobs
  rests on the documented ordered job pass and the implementation.
- Verification: clean Debug/Release builds, **85/85 tests**, 0.56.0 headless
  `mod-check` (archive and installed), and live run above. Version is 0.1.2;
  the 0.1.1 archive was superseded. Per D31, this implementation is local
  only: no commit or push was made.

## D33 — 0.1.3: manual Feed is a hidden one-shot order, permanent Feed is user-owned

The user's 0.1.2 job-route behavior was corrected so the right-side jobs list
is not touched by an ordinary right-click Feed:

- **Manual (plain) Feed:** `StartFeedCommand` now creates a hidden one-shot
  `OrderEntry` owned by `VampireFeedSystem` in `CharacterCold.SecondList`,
  instead of adding a `PermaJob` to `CharacterCold.Jobs`. The second list is
  the engine's hidden order-like task source (the jobs panel shows only
  `Jobs`). `VampireFeedSystem` implements `IOrderOwner` and
  `IOrderSteps.Between`; `PlayerOrders.SecondCheck`/`StartSecond` scores and
  starts it through its owner. The task uses `TaskSource.Job` with `Job = -1`,
  so `AiSystem.ActivityText` shows `Feed` through the registered mod-row name
  without a job-list entry. `CanRun` yields while in combat, fleeing,
  imprisoned or gunning. The second-list entry and one-shot intent are removed
  on Done, Stopped, invalid target/actor, or when a new player order clears
  the second list. `TaskEnd.Replaced` keeps them if the entry still exists.
- **Permanent (Shift+right-click) Feed:** the UI reads `UiMenuContext.Shift`
  when the action is chosen. `QueuePermanentFeedJob` appends a `PermaJob` for
  row 1000 with the target to the end of the actor's `Jobs` list (duplicates
  for the same target are not added), enables Jobs, and records its intent.
  `IJobSource.CanRun`/`Start`/`Stop` run it through the ordinary job pass with
  its real job index. The mod never inserts another permanent row nor removes
  one: completion, Stop, target death or invalidity leave the visible `Feed`
  row for the user to remove/reorder. Removing the row in the UI drops the
  matching intent on the next slow tick (and cancels an active feed for it).
  The Jobs switch still gates permanent jobs, as for other jobs.
- **Persistence:** Meitou's mod-job save keys keep type/list position but drop
  a character target. `VampireFeedSystem` now implements `IModSaveData`,
  storing each permanent target and Kidnap-roll flag keyed by actor/target
  `LastingId`. `IWorldReady` reattaches the target to the still-existing saved
  Feed row and requests a decision; it never recreates a missing row. The
  one-shot second-list entry is intentionally not persisted (normal player
  orders/second-list entries are not saved either).
- **Provenance fix retained:** permanent jobs and the hidden one-shot both use
  the actual current job index (or -1 for no visible job) through approach and
  feeding. The GoTo→Idle transition still updates `RunningTask.Task` so the
  source reports `Runs` instead of restarting Feed on each decision.
- `hemo-debug-status` now additionally reports `oneShots` and
  `selected.feedJobs` (count of row-1000 rows in the selected snapshot's Jobs).
  `hemo-debug-feed <target> [permanent]` exercises both routes.
- Live headless checks on `[savegame]`:
  - Manual: `selected.activity=Feed`, `intents=0`, `oneShots=1`,
    `selected.feedJobs=0`, `jobChecks=0`, `jobStarts=0` at start; after 1,220
    stepped ticks `active=0`, `completed=1`, `credited=1`, `oneShots=0`,
    `selected.feedJobs=0`, death still `BloodLoss` credited to the feeder.
  - Shift/permanent: `selected.activity=Feed`, `intents=1`, `oneShots=0`,
    `selected.feedJobs=1`, `jobChecks=2`, `jobStarts=1` at start; after the
    same drain `completed=1`, `credited=1`, `selected.feedJobs=1`,
    `jobChecks=165`, `jobStarts=1` — the row remains in the user's list after
    completion, as required. The save/load sidecar path compiled and is in the
    archive but was not separately exercised in the live harness.
- Verification: clean Debug/Release builds, **85/85 tests**, 0.56.0 headless
  `mod-check` on the new archive and installed build, and the live checks
  above. Version is **0.1.3**; the 0.1.2 archive was superseded. Per D31 this
  is local only: no commit or push was made.

## D34 — Adopt Meitou 0.58.0 without changing the mod version

Updated the project and manifest to Meitou **0.58.0**:

- `Meitou.References` is now 0.58.0 and `gameVersion` is
  `>=0.58.0 <0.59.0`. The 0.58.0 manual still reports code-mod API 11, so
  `apiVersion` remains 11.
- Synced the 119-file v0.58.0 docs snapshot and updated current pins, examples
  and tool guidance; historical status records remain historical.
- No new source changes were required for 0.58.0 beyond the uncommitted D33
  Feed work already in the tree. The project builds clean against 0.58.0 and
  the D33 task/order/job/death/modifier paths still behave in the runtime.
- Verification: clean build, **85/85 tests**, `meitou-tools` 0.58.0 `mod-check`
  on `[savegame]` for 120 ticks PASS, and both D33 live Feed scenarios rerun on
  0.58.0: manual `Activity=Feed`, `oneShots=1→0`, `selected.feedJobs=0`,
  `completed=1`, `credited=1`; permanent `Activity=Feed`,
  `selected.feedJobs=1`, `intents=1`, `jobStarts=1`, `completed=1`,
  `credited=1`, with the job row still present after completion.
- **Mod version stays 0.1.3** under the user's new general rule: Meitou update
  adoptions do not increment the mod version. The no-bump rule is recorded in
  `AGENTS.md`; `ModIdentity.Version` and the manifest `version` were not
  changed by this adoption. The same-named release archive was rebuilt against
  0.58.0: 45,806 bytes, SHA-256
  `b9c7dbf620ace76f0691c951b57224018d30910dbdae825ac42138d0ee549e91`.
- Per the local-only rule, this adoption is not committed or pushed.

## D35 — Planning only: automatic feeding, multi-NPC and Turning roadmap

Added the next large implementation roadmap to `DESIGN.md` (after "Potential
future additions"), researched against Meitou 0.58.0 docs and runtime
assemblies. **No production code, manifest, mod version or archive changed;
the mod stays 0.1.3.**

- **Automatic feeding — feasible, medium.** Reuse D33's hidden second-list
  one-shot order; do not add a `PermaJob`. Hunger is 0..3 internally and the
  HUD is x100, so "below 220" is `Hunger < 2.2f`, full is `3.0f`, and 50 points
  is `0.5f`. Inactive can mean `!world.Players.Selects(id)`. Add an automatic
  origin, a throttled slow-world scanner, nearest legal target within a
  proposed 100-unit radius, per-target claims, cooldown/blacklist for failed
  walks, cancellation when selected or a real player order replaces the
  hidden entry, and an automatic-only finish when Hunger reaches full
  (manual feeding still continues at full). Existing crime/witness behavior
  still applies. Acceptance tests are listed in `DESIGN.md`.
- **Multiple player-owned NPCs — mostly already supported.** v0.58
  `CharacterCold.IsPlayer` means "of a human/player faction", not "the one
  active PC", so player-faction recruits already pass the Feed validation,
  Vampirism XP, drain credit, sun and heal gates, and feed state is
  per-character. Work is mainly an ownership/selection helper audit using
  `world.Players.SeatFor`/`PlayerState.Owns` and `world.Players.Selects`,
  plus multi-actor and save/load tests. This is the foundation for automation.
- **Turning — in-place first; literal spawn-copy deferred.** Menu entry,
  Strength < effective Vampirism gate, 50-point Hunger cost and choosing the
  corresponding clone race are feasible. Recommended v1 keeps the same dead
  character, swaps to the clone race/look with medical state kept, revives
  (`MedicalState.Resuscitate` via the internal path), then
  `PopulationSystem.JoinPlayerSquad` moves it into the player squad. That
  preserves exact stats/appearance/inventory without a clone rebuild and
  avoids despawn/unique/social cleanup. A true new-character copy is only
  partly supported: `SpawnIntoPlayerSquad` rolls a fresh actor, and while
  `CharacterStats.SaveValues/FromValues`, `CharacterAppearance.CopyFull`,
  `Inventory.Copy` and `CharacterTable.Remove` exist, rebuilding all bindings,
  items, unique claims and relationships is high risk. It is a later spike,
  not v1. Clones exist only for current eligible organic playable races;
  robots/animals/listed gaps and unique NPCs are excluded initially.
- **Furniture is a gameplay gate, not an engine requirement.** First use a
  completed player-owned vanilla bed as the bier near the corpse (no new
  assets); a custom buildable coffin/grave needs record/build-menu and art
  work, and a unique mesh is content work. Corpse carrying to the bier is a
  later errand feature.
- Suggested order: M0 multi-NPC/ownership fixtures and Turn revive/race-change
  spike, M1 automatic feeding MVP, M2 in-place Turn + existing-bed gate,
  M3 custom bier/presentation, M4 optional true copy. Open product choices
  and recommended defaults are recorded in `DESIGN.md`.

## D36 — Planning only: lethal-feed death cause ("Fatal vampire bite")

Researched the 0.58.0 `DeathCause` enum and its consumers in response to
wanting the game's lethal-drain entry to say "fatal vampire bite" rather than
`BloodLoss`. **No code, version or archive changed; the mod remains 0.1.3.**

- `DeathCause` is a closed enum: `None=0, VitalPart=1, BloodLoss=2,
  Starvation=3, Butchered=4, Eaten=5`. There is no runtime member registration
  or localization hook for a new named cause. .NET lets us store an undefined
  integer via a cast, but it is a sentinel, not a real game type.
- Native uses confirmed in the simulation assembly: `MedicalState.Die` stores
  the cause and emits the Died medical event; `Resuscitate` clears it;
  `BeingEaten` checks `Cause == Eaten`; `BodyHash.Add` hashes `(int)Cause`;
  `DownLog.Text` prints the enum name in the debug `death` log line;
  `DeathObservers.Report` copies it into `CharacterDeath.Cause`. No
  `DeathCause`/`CharacterDeath.Cause` reads were found in `MeitouClient.dll`,
  `Meitou.Data.dll` or `Meitou.Core.dll`.
- `SquadManagement.DeathMessage` does **not** read cause: it chooses the
  lower-centre death message from blood <= -capacity or hunger <= 0. Changing
  the enum alone therefore leaves "has died from blood loss." unless the
  message is also patched. The cause is also not persisted in the inspected
  `MedicalState.WriteSave`/`ReadSave` vitals, so it is transient across load
  (loaded dead are not re-reported).
- Killer attribution is separate (`DefeatedBy`/`CharacterDeath.Killer` and
  `CombatSystem.Died`); changing cause is not needed for credit. Our
  `ClaimDrainKillCredit` currently rejects any cause other than
  `DeathCause.BloodLoss`, so a sentinel must be set only after that check or
  the guard updated.
- **Recommendation:** keep `DeathCause.BloodLoss` for native logic and overlay
  a mod-owned "Fatal vampire bite" classification for our display/log
  (option 1). If the actual `CharacterDeath.Cause` payload must carry a
  custom cause, use a high mod-owned undefined enum integer, set it narrowly
  for a validated drain kill (ideally in a `MedicalState.Die` prefix so the
  medical event and hash agree; simpler Report-prefix alternative), and patch
  `DownLog.Text` plus `SquadManagement.DeathMessage`. The sentinel is
  version-pinned; verify hashing at 1/4 threads, all non-drain causes, credit
  still running once, display text, and save/load losing the cause.

Detailed evidence, options and test checklist are in `DESIGN.md` under
"Lethal-feed death cause: native enum versus a custom 'Fatal vampire bite'".

## D37 — 0.1.4: Fatal vampire bite presentation overlay (native Cause preserved)

Implemented D36's recommended option 1 with the patched death message. The
native `DeathCause.BloodLoss` is **not** replaced; no undefined enum value is
written.

- `VampireFeedSystem` now keeps a short-lived `_fatalBiteVictims` tag. It is
  added only in the already validated `ClaimDrainKillCredit` path after the
  death is confirmed as unreported, charged, `BloodLoss`, and killerless, and
  after the player-vampire actor is validated. Generic bleed-outs, corpse
  feeds, other causes and unattributed deaths are never tagged. The tag is
  pruned after 300 ticks or when the victim leaves the character table.
- `VampireFeedPolicy` in Core supplies the stable label `Fatal vampire bite`
  and message text `{name} has died from a fatal vampire bite.` with a unit
  test; the suite is now **86/86 tests**.
- New `VampireFatalBiteMessagePatch.cs` (auto-patched by `PatchAll`):
  - Prefix on `SquadManagement.DeathMessage`: a tagged victim's death notice
    is replaced with the custom message. Original message logic is unchanged
    for every untagged death.
  - Postfix on `DownLog.Text`: the debug `death` line in `log.txt` changes
    `died: BloodLoss` to `died: Fatal vampire bite` only for the tagged
    validated victim. All other death-log lines stay native.
- `VampireFeedSystem.Died`'s status event now shows the overlay label while
  also recording the untouched native enum:
  `last=[death:392.0;cause=Fatal vampire bite;nativeCause=BloodLoss;tick=1248;killer=391.0;killerFaction=12;reports=75;credited=1]`.
- Live headless 0.58.0 check after a lethal player-vampire drain: the status
  line above, `credited=1`, `killer=391.0`, and the game `log.txt` line
  `death ... Dust Bandit #392 [Bloodraiders] died: Fatal vampire bite`.
  Other logged deaths during the same run remained `VitalPart`/`Butchered`;
  no patching errors appeared.
- The tag is presentation state only, is not saved, and does not alter
  `CharacterDeath.Cause` or any native cause branch. Version bumped to
  **0.1.4** (non-Meitou-adoption change); archive is 46,494 bytes with SHA-256
  `4da07f17fa6314e2a15a3fc1e5ab921d3a83aebb45ae4e60077d4a25c9d19d69`.
- Verification: clean Debug/Release builds, 86/86 tests, 0.58.0 mod-check of
  the extracted 0.1.4 archive and installed build, and the live check above.
  Committed and pushed together with the pending D35/D36 planning notes and
  earlier local changes because the user requested an immediate commit/push
  for this turn.

## Changelog

| Date | Change |
| --- | --- |
| 2026-12-30 | **D37 — 0.1.4 Fatal vampire bite message overlay.** Validated player-vampire drain kills are tagged for presentation only; native `DeathCause.BloodLoss` is preserved. Patch `SquadManagement.DeathMessage` and `DownLog.Text` to show "Fatal vampire bite" for the tagged death, and show the label plus `nativeCause=BloodLoss` in our status line. Added a Core label/message test (86/86), rebuilt and verified the archive, live headless check. |
| 2026-12-30 | **D36 — planning only: custom Fatal vampire bite death cause.** Inspected the closed `DeathCause` enum and all runtime consumers; recommended keeping native `BloodLoss` and overlaying a mod label, with an optional high undefined-enum sentinel only for a validated drain kill plus print-message patches. No code/version/archive change. Local only. |
| 2026-12-30 | **D35 — planning-only roadmap for autonomous feeding, multi-NPC readiness and Turning.** Documented feasibility, runtime leads, restrictions, alternatives and acceptance tests in `DESIGN.md`; in-place Turn recommended over a high-risk spawn-copy, existing bed as first bier, auto feeding on the hidden second-list order path. No code/version/archive change. Local only. |
| 2026-12-29 | **D34 — Meitou 0.58.0 adoption.** Updated `Meitou.References` and manifest range to 0.58.x, synced the 119-file docs snapshot, verified clean build/tests, 0.58.0 mod-check and both Feed live routes. Per the user rule, the mod version remains 0.1.3; the same-named archive was rebuilt against 0.58.0. Local only. |
| 2026-12-29 | **D33 — 0.1.3 hidden one-shot Feed; user-owned permanent Feed.** Manual Feed now uses a hidden second-list one-shot order with `TaskSource.Job`/`Job=-1` for the `Feed` HUD label and adds no `PermaJob`; Shift+Feed appends a user-owned permanent job that the mod never removes. Permanent target/flag is kept in an IModSaveData sidecar keyed by lasting ids. Version 0.1.3, 85/85 tests, rebuilt archive, live checks of both routes. |
| 2026-12-29 | **D32 — 0.1.2 Feed as a real mod job.** Player Feed now queues a front-of-list Feed job with a persistent intent and an IJobSource contributor, uses `TaskSource.Job` throughout approach and feeding for the HUD's `Feed` goal, keeps the job/intent across task replacement so feeding resumes, and cleans it on completion/cancellation. Fixed the Idle transition to keep `RunningTask.Task` aligned. Bumped to 0.1.2, kept the 85-test suite green, rebuilt the archive and verified a live headless drain. Local only, not committed or pushed. |
| 2026-12-28 | **D30 — 0.1.1 reach and full-hunger healing.** Raised Feed start reach from 3.0 to 4.0 units. A full Hunger bar now multiplies native healing rate by 10 through a character `BodyNumber.HealRate` modifier; the buff follows the live full/not-full state. Bumped version to 0.1.1, recorded the version rule, added four tests (85/85), rebuilt and verified the new archive. |
| 2026-12-28 | **D29 — Lethal-drain killer attribution.** A living target fed to death now attributes the `BloodLoss` death to its player feeder before the native death observers run, setting `DefeatedBy` and the event's `Killer`; relations, squad memory and unique-kill state then follow the normal engine path. Verified live in headless play; four tests added (81/81) and the archive rebuilt. |
| 2026-12-28 | **D28 — Meitou 0.56.0.** Updated `Meitou.References` and manifest range to 0.56.x, synced the 118-file docs snapshot, verified clean build/tests, reflection targets and 0.56.0 mod-check, and rebuilt the release archive. |
| 2026-12-27 | **D27 — Feed success-chance indicator.** Feed's right-click row now uses the native chance-column encoding, showing the same live Kidnap percentage when a roll is required and 100% for unconditional starts. Feed uses the selection lead so the displayed chance matches its roll; added six tests and rebuilt the archive. |
| 2026-12-27 | **D26 — Live Vampirism bonus breakdown.** Both stats windows now rebuild the skill's Affects list from the selected profile's current level and Hunger: all 11 target stats show their current `+X.XX%` bonus. Added formatting tests and rebuilt the archive. |
| 2026-12-27 | **D25 — Meitou 0.53.0.** Updated `Meitou.References` and manifest range to 0.53.x, synced docs, updated current version pins, verified clean build, tests, reflection target and 0.53.0 mod-check, and rebuilt the release archive. |
| 2026-12-27 | **D24 — Slower feeding.** Halved both blood loss and normalized hunger gain: full-to-lethal is now 40 seconds (was 20); updated Core rules/tests and current design docs, rebuilt and verified the release archive. |
| 2026-12-27 | **D23 — Witness wording.** Replaced the default `bloodsucker` line with `Keep that corpse muncher away from me.` in the built-in fallback, shipped phrase file, tests and docs; rebuilt the release archive. |
| 2026-12-27 | **D22 — Red-eye LookTint.** Added per-vampire red `LookArea.Head` tints from a calibrated 19-texture eye-atlas table, registered through `AddLookExtras`; nine Core tests, clean builds, extracted-archive mod-check and offscreen red-eye captures on four clone races. Rebuilt the release archive. |
| 2026-12-27 | **D21 — Documentation path cleanup.** Replaced all remaining absolute machine paths and user-profile tool paths across Markdown docs with repository-relative commands and named placeholders; normalized remaining savegame examples and corrected SETUP's API version. |
| 2026-12-27 | **D20 — README placeholder cleanup.** Replaced the personal savegame name with `[savegame]` and the hardcoded Kenshi root with `[Kenshi installation folder]` in README examples and instructions. |
| 2026-12-27 | **D19 — Installable release archive.** Added `release/Hemopepsia-0.1.0.zip` with the five required mod files, a forward-slash portable archive layout, a reproducibly rebuilding `scripts/package-release.ps1`, and clean-extraction mod-check PASS. |
| 2026-12-27 | **D18 — Public repository audit and push.** Scanned tracked files and full Git history for credentials/personal data, confirmed untracked and ignored local data stays out of the repository, and pushed `main` to `jacquix/Hemopepsia`. |
| 2026-12-27 | **D17 — Editable witness phrases.** Moved witness lines into `mod/Hemopepsia/witness_phrases.txt`, parsed one phrase per non-blank line with dynamic count, reread on each use, with built-in fallback only for missing/unreadable files. Added Core parsing tests and README editing instructions. |
| 2026-12-27 | **D16 — Witness remarks for non-criminal feeding.** When standard Assault does not establish a pending crime, the nearest actual NPC witness says one random ambient line via the speech-bubble API (`OnlyWhenFree`, facing the feeder). Sight/stealth checks mirror the witness scan; one remark per feeding start. |
| 2026-12-27 | **D15 — Feed menu visibility for non-selected NPCs.** Removed the menu's Hud requirement; organic/robot checks now use public race/body snapshot data and Hud blood remains an extra guard when available. Live task validation still checks exact blood. |
| 2026-12-27 | **D14 — Dossier text review.** Accepted the user's revised dossier text; corrected Hemopepsis, adaption and shlocky; rebuilt so the note item's embedded description exactly matches the root file. |
| 2026-12-27 | **D13 — Kneeling feeding placeholder.** Switched the feeding `ModClip` from `eat` to the existing first-aid `medic` kneel after visual feedback; documented the bespoke animated bite as a shelved future addition. No task logic, tests, or progress-bar changes. |
| 2026-12-27 | **D12 — Feeding animation.** Extended the Feed task's feeding phase with `ModClip("eat", …)`, refreshes it each tick, and clears only our applied clip on finish, native task end or removal. No progress bar or new animation assets. Build, 51/51 tests and headless mod-check green. |
| 2026-12-27 | **D11 — Vampirism skill.** Registered the grouped Thievery-column skill with its full/half/no hunger tiers, 11 cumulative Scale targets, always-present status effect, successful-feed progression calibrated to four new victims for level one, lasting-id ledger for per-feeder victim deduplication, and non-vampire stats-UI hiding. Added persistence schema and 15 rule tests. |
| 2026-12-27 | **D10 — Creation note item.** Added the `Tech Hunter's Notes: Hemopepsia` item cloned from a Wanted note with its description embedded from the root text file, plus a finish-creation hook granting one note to the initial player vampire. Added identity tests and note diagnostics; build, 36/36 tests and headless mod-check green. |
| 2026-12-27 | **D9 — Daytime sun exposure for player vampires.** Registered the derived "Sun Exposure" status effect and added a sun-exposure tick system applying vanilla acid-rain part damage to player-owned Hemopepsia vampires only; clouds, rain and Deadlands protection use the agreed max-combination formula. Added pure rules/tests and status diagnostics. |
| 2026-12-27 | **D8 — Pick-up-based Feed availability.** Expanded living NPC Feed rows to down/asleep pick-up candidates outside the player's faction and non-friendly targets, rolling only where Kidnap is offered; plain Pick Up feeds with no roll. Updated policy, UI, live validation and tests. |
| 2026-12-26 | **D7 — Full implementation in code.** Added full race cloning/visibility and creation flow, skin-tone lock, food lockout, Feed task/menu/chance/blood-hunger/death/crime logic, pure rules and tests; removed spike probes. Build, 15/15 tests and headless mod-check green; in-game verification pending. |
| 2026-12-26 | **D6 — Phase 0 de-risking spikes.** Added one cloned race with editor/save-load evidence, a task-based blood-drain/death/Stop probe, and the shared title Yes/No prompt with both-mode creation observation; added pure feeding maths plus tests and raised the manifest to API 11. Temporary spike scaffolding, not the finished feature set. |
| 2026-12-26 | **D5 — Clone visibility and continued feeding clarifications.** `DESIGN.md` now restricts vampire clones to explicit vampire creation and allows feeding to continue at a full hunger bar with no further vampire effect and unchanged target blood loss. Closed the remaining planning questions. Documentation only. |
| 2026-12-26 | **D4 — Revised wishlist alignment.** Reconciled `DESIGN.md` with the manually edited wishlist: both-mode start prompt, skin-tone lock, organic/dead/animal feed rules, 20-second normalized drain and lethal depletion, failed-kidnap route, standard living/dead Assault reporting; narrowed open details to two choices. Documentation only. |
| 2026-12-26 | **D3 — Design and feasibility assessment.** Added `DESIGN.md` with wishlist feasibility, technical risks, provisional design, staged plan and open decisions; linked it from README and AGENTS and updated status/API wording. Documentation only; no gameplay implementation. |
| 2026-12-26 | **D2 — Shared user-level SDK and docs cache.** Moved the canonical SDK/docs to `[Meitou shared folder]`, removed verified-identical Hemopepsia duplicates (~855 MB saved), updated docs sync/README/AGENTS/SETUP to shared paths. Mod binaries unchanged. |
| 2026-12-26 | **D1 — Independent minimal Meitou code-mod skeleton.** Created solution, Core/adapter/tests projects, manifest, `.mod` stub, local SDK/docs snapshot and adapted helper scripts. No gameplay behavior yet. |
