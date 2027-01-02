# Hemopepsia — Developer Status

> **Snapshot:** 2027-01-01
> **Phase:** full implementation plus daytime sun exposure, the creation note, Vampirism and the feeding animation in code; build, tests and headless load check green; in-game verification pending.

## Current state

- Local Git checkout on `main`; `origin` is the public GitHub repository
  `jacquix/Hemopepsia`.
- Code mod pinned to Meitou **0.64.0** (`Meitou.References` 0.64.0,
  `gameVersion >=0.64.0 <0.65.0`, `apiVersion` 11).
- Current mod release version: **0.3.5** (D53; see
  `release/Hemopepsia-0.3.5.zip`).
- The shared per-user SDK is `[Meitou shared folder]\dotnet\dotnet.exe`;
  the shared Meitou v0.64.0 docs snapshot (119 files) is at
  `[Meitou shared folder]\docs\v0.64.0\`.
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

- `release/Hemopepsia-0.3.5.zip` contains one top-level `Hemopepsia/` folder
  with the manifest, `.mod` stub, Release `Hemopepsia.Meitou.dll` and
  `Hemopepsia.Core.dll`, `witness_phrases.txt` (five entries) and
  `blood_bag_phrases.txt` (five entries).
- Archive entries use portable forward-slash names. Extracting into a Meitou
  mods root (for the default install, `[Kenshi installation folder]\mods`) creates the
  ready `Hemopepsia/` folder.
- `scripts/package-release.ps1` builds the solution in Release, checks all
  five required files, and regenerates the version-named archive from the
  manifest version. After the D53 0.3.5 build the archive is 66,409 bytes;
  its SHA-256 is
  `8fba68ea1abfb5099b52e78770b956809513a21e7ca726d1932cb3b281944782`.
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

## D38 — 0.1.5: Automatic feeding, legal-loot filter and Hold gate

Implemented item 1 of the roadmap for inactive player-owned vampire NPCs,
with the user's added conditions.

- **Scanner:** `UpdateAutomaticFeeding` runs every 15 ticks in `SlowWorld`.
  For a living, feed-capable, `IsPlayer` vampire with
  `VampireFeedPolicy.ShouldSeekAutomaticFeed(Hunger)` (HUD <220 = internal
  `<2.2`, threshold in Core), it skips selected actors
  (`world.Players.Selects`), `Orders.Holding(actor)`, queued real orders, a
  non-empty `SecondList`, active/queued feeds, permanent Feed jobs/intents,
  combat/flee/imprisoned/gunned/carried states, and a 300-tick retry cooldown.
- **Target selection:** loaded candidates within `AutomaticFeedSearchRadius`
  = 100 XZ units must pass the existing legal Feed eligibility, not already be
  claimed by our active/one-shot/permanent targets, and satisfy
  **`!CrimeSystem.IsLootTheft(world, actor, target)`** — the vanilla
  consequence-free looting check (same predicate `CrimeSystem.Loot` uses).
  Nearest squared distance wins, tie-break lower slot. This is automatic-only;
  manual and permanent Feed keep their existing eligibility.
- **Automatic feed order:** an automatic hidden `OrderEntry` goes into
  `SecondList` (no `PermaJob`, no job-list row) with an `Automatic` origin bit,
  and `needsKidnapRoll=false`; it still uses the D33 order route and the Feed
  goal. Automatic targeting skips `MarkAssault` on start and per feeding tick,
  rechecks `IsLootTheft` in pruning/CanRun/start/feed, and cancels rather than
  entering a crime path if the target stops qualifying. Normal witness remarks
  still play. Manual/permanent feeding retains its Assault behavior.
- **Stop rules:** after `AddHunger`, an automatic feed finishes with
  `hunger-full` as soon as `VampireFeedingRules.IsFullHunger` (internal 3.0)
  is reached, before the depletion check; target depletion still uses the
  existing `depleted` finish. Manual feed still continues at full Hunger.
- **Hold/selection:** the scanner and `IOrderOwner.CanRun` block automatic
  feeding while `Orders.Holding(actor)` is true; `PruneFeedIntents` cancels an
  automatic order/active feed on Hold, selection, or a queued player order.
  Clearing Hold and staying unselected lets the next scan retry.
- **Runtime cleanup/status:** failure finishes set a runtime-only 300-tick
  actor cooldown (no saved state); claims are derived from current
  active/one-shot/permanent targets. `Describe` now exposes `autoActive`,
  `autoOneShots`, `autoQueued`, `autoStarted`, `autoFullStops`, `autoRetry`
  and `autoLast`. `hemo-debug-hunger <0..3>` (a local verification command)
  sets the selected actor's Hunger; status also reports `selected.orders`.
- **Tests:** 91/91 pass (the new threshold Theory adds five cases), clean
  Debug/Release builds, 0.58.0 mod-check on the extracted archive and
  installed build both PASS.
- **Live 0.58.0 verification at the original base:** with the actor selected
  and Hold on, `hemo-debug-hunger 2.0`, then unselected for 60 ticks:
  `autoQueued=0; autoStarted=0` (selected orders showed `Hold, Ranged, Jobs`).
  After reselect/Hold off/Hunger reset/unselect, it queued exactly one target:
  the farther legal **Goat** (c:393.0), while the nearer illegal-loot
  **Holy Citizen** (c:392.0, NPC class Civilian) stayed at full Blood. Status
  at feeding showed `active=1; autoActive=1; autoOneShots=1; autoQueued=1;
  autoStarted=1; autoLast=[auto-feeding:...;pending=False]`; at stop
  `active=0; autoActive=0; autoOneShots=0; started=1; autoFullStops=1;
  autoLast=[auto-finished:...;why=hunger-full;pending=False]` with Goat Blood
  ~27.8 (from 80.0) and no job row. (A separate run confirmed a
  Bandit-class Starving Vagrant is allowed by LootAllowed, so choosing it
  over a farther Goat was correct.)

An earlier probe at the temporary `60000,-20000` location ended in
`target-out-of-reach`; that location was the known unsafe test spot (sun/
hostiles). The verified run above used the original base coordinates
`50267.2,-20116`. Remaining live coverage: concurrent auto feeders claiming
one victim, mid-feed Hold cancellation and a save/load after automatic stop.

## D39 — 0.1.6: Multi-vampire automatic feeding, per-character sun weather

Follow-up fixes from the multi-vampire readiness audit.

- **Automatic feed reach loss fixed:** `UpdateFeeding` used to end an
  automatic feed on any distance > `FeedReach + 1`. A two-vampire probe
  reproduced this: both feeds started (`autoActive=2`, `autoStarted=2`), then
  one ended at tick 176 with `why=target-out-of-reach` while the other
  completed. The automatic path now sets the feed back to `Approaching` and
  re-walks to the still-valid target instead of finishing. `UpdateApproach`'s
  early-return guard now checks both `Running.Task == CharacterTask.GoTo` and
  `Running.Row == Row`; before, an automatic feed's Idle phase satisfied the
  Row-only guard and could never re-walk. Manual/permanent feeds retain the
  old reach-loss behavior. Re-running the settled two-vampire probe now gets
  `autoQueued=2; autoStarted=2; autoFullStops=2; autoActive=0;
  autoOneShots=0`, with both at `why=hunger-full`. The re-approach's second
  start does not grant duplicate Vampirism XP (`duplicateVictims=1` in the
  diagnostic is the per-feeder unique-victim guard working).
- **Sun exposure made per-character/per-region:** `SunExposureSystem.Register`
  reads `WeatherDataReader.Read(context.Data)` and maps weather `StringId`s
  plus region names/ids. In `SlowWorld`, each exposed vampire's
  `RegionNameAt` region is matched against `world.Weather.Regions`
  (`WeatherRegionSnapshot.RegionId`); its current `WeatherId` resolves the
  `WeatherDef`. Cloud protection uses that weather's `CloudsDensity` target
  and rain protection uses `RainIntensity * snapshot.Strength > 0` (the
  same rain formula `WeatherWorld` publishes). The frame/camera `WeatherState`
  is kept only as a fallback when no region can be matched. The Deadlands
  region factor remains per the character's region name. Status now reports
  `sun_regional` and `sun_fallback`. Live 0.58.0 check: an exposed spawned
  vampire in The Eye reported `sun.exposed=1; sun_regional=1;
  sun_fallback=0; sun.protection=0.04`.
- **Same-victim credit rechecked:** no code change was needed. Multiple
  feeders on one victim run in the serial `SlowWorld`; the first crossing sets
  `_pendingKillCredit[victimId]`, and any later feeder hits the existing
  `targetMedical.Blood < -feed.Capacity` finish (`target-already-depleted`)
  before it can write again. The earlier audit concern about last-writer
  overwrite was a false positive. Manual selection remains lead-only by
  design.
- **Verification:** clean Debug/Release builds, **91/91 tests**, 0.58.0
  mod-check on the extracted 0.1.6 archive and installed build PASS.
  Version bumped to **0.1.6**; archive is 50,258 bytes with SHA-256
  `b25a488a59042f8d24793b971307db1a6fcc5aac4ec4050ba085b4e1baec102e`.
  Multi-vampire probe ran at the original base with a control showing one
  vampire alone succeeded before and after the fix.

## D40 — 0.1.7: in-place Turn of a dead NPC

Implemented the v1 turning mechanic on the **same runtime character**. The
spawn-copy/despawn approach was explicitly discarded by the user and has no
future implementation or fallback in the design.

- **Turn UI and command:** `VampireUiExtension` adds a right-click `Turn` row
  for a dead non-player target with a convertible, non-vampire race and a
  selected living player vampire. The row is greyed when snapshot data shows
  insufficient Hunger, insufficient Vampirism versus the target's Strength,
  or no nearby completed player-owned bed. `TurnCommand` is processed in the
  new `VampireTurningSystem` slow world so every gate is revalidated serially.
  Added `hemo-debug-turn <target>` and `hemo-debug-vampirism <0..100>` test
  helpers and `turning.turned/rejected/last`, `selected.vampSkill/strength/
  hunger` status fields.
- **Strict gates:** living player-owned vampire actor (not down, dead,
  unconscious, incapacitated or carried); dead ordinary non-player,
  non-animal NPC (not already a vampire, not decapitated, not carried,
  imprisoned or in furniture/bed); an actual matching clone race record;
  actor to target within 8 units; target `Stats.Strength` strictly lower than
  the actor's effective Vampirism level; at least 0.5 Hunger (50 HUD points);
  a **completed, player-faction-owned vanilla bed** (BUILDING_FUNCTIONALITY
  function 6 or 25) within 8 units of both target and actor as the v1 ritual
  bier; and caster-squad/faction capacity preflight. The new
  `Hemopepsia.Core.VampireTurningRules` owns the Hunger-cost and strict
  Strength boundary rules with equal-boundary tests.
- **Transaction:** on success the target changes to the matching
  `hemopepsia.vampire.<original>` clone through the engine's
  `ScriptCommandRules.SetRace` / `ApplyAppearance(keepMedical:true)` path,
  preserving the existing runtime character's stats, appearance, inventory,
  equipment and history. `MedicalBody.Of` supplies the context for
  `MedicalState.Resuscitate`; corpse fields (`DiedTick`, `DiedEarlierTicks`,
  `HasFlies`, `Burst`) are cleared, the body stands, unique record claims use
  `Uniques.Revive` where applicable, and `PopulationSystem.JoinPlayerSquad`
  joins the caster's player squad/faction. Hunger is subtracted only after
  that join succeeds. No new actor is spawned and no `CharacterTable.Remove`
  call exists.
- **Normal vampire logic:** after the join, `IsPlayer` is true and the regular
  SlowWorld loops immediately attach the Vampirism status/skill modifiers and
  sun exposure; the existing automatic feeder will also see the new
  player-owned vampire. No separate persistent "vampire" flag is required.
- **Live 0.58.0 verification:** spawned player Scorchlander Vampire
  `c:391.0` (Vampirism 80, Hunger 2.0) beside the completed owned Bed
  `b:174-zone43.27-INGAME`, and dead `Holy Citizen` `c:392.0`. The Turn
  reported `turning.turned=1;turning.rejected=0` with
  `race=hemopepsia.vampire.5276-chareditor.mod; squad=2; tick=39`. The same
  target id `c:392.0` was alive, player-owned and in Hell's Bells; actor Hunger
  fell exactly `2.000 -> 1.500`; next tick `sun.exposed=2` and
  `vampirism.applied=2`. The negative boundary probe with Vampirism 8 was
  rejected as `vampirism-not-higher-than-strength` and left Hunger at 2.000.
- **Verification:** clean Debug/Release builds, **101/101 tests**, 0.58.0
  mod-check on extracted and installed 0.1.7 builds PASS. Archive size
  55,202 bytes; SHA-256
  `bd696237b034b8c741e9438c97c9e9fbbc05fb1675e3a8b5cadef9fb896e365b`.

## D41 — 0.1.8: allow dead player-owned targets in Turn

Yes — the D40 Turn implementation excluded any `target.IsPlayer` target in
both `VampireTurningSystem` and the snapshot `Turn` row, and `CanJoinSquad`
preflight/`PopulationSystem.JoinPlayerSquad` would refuse one as well. The
exclusion has been lifted for **dead player-owned NPCs of the caster's player
faction**.

- **Same-faction player-owned targets accepted:** the target checks no longer
  reject `IsPlayer`; a living non-vampire player-owned target remains
  ineligible because it is not dead. A dead player-owned target from a
  different player faction is still refused. The UI Turn row uses the same
  lifted rule (and remains grey/refused for other-player-faction targets).
- **Player-owned revival path:** after the same in-place race switch and
  `Resuscitate` cleanup as D40, a player-owned victim is restored out of
  `__DEAD_SQUAD__` through `SquadManagement.RestoreFromDeadSquad`, then moved
  into the caster's current player squad using the engine's
  `SquadManagement.Move` + `MoveToSquadCommand` path. Preflight checks the
  same player faction, that the target is actually a member of its current
  squad, and squad capacity before mutation. Non-player targets continue to
  use `PopulationSystem.JoinPlayerSquad`; Hunger is still subtracted only
  after final squad placement is verified. All normal vampire systems then
  run on the next ticks.
- **Live 0.58.0 verification (real dead player-owned member):** spawned a
  living player-faction `Holy Citizen c:392.0`, killed it with the debug
  `kill --id` command (objective scene: `state=dead; player=true; faction=Hell's
  Bells`), then had player vampire `c:391.0` (Vampirism 80, Hunger 2.0) Turn it
  beside the completed owned bed. Result:
  `turning.turned=1; turning.rejected=0;
  turned:actor=391.0;target=392.0;race=hemopepsia.vampire.17-gamedata.quack;
  squad=2;tick=40`. The same target id became `alive; player=true` in Hell's
  Bells; selecting it showed `selected.squad=2`, `selected.hunger=3.000`,
  `selected.vampSkill=0.0`, `selected.strength=7.4`; the actor's Hunger went
  `2.000 -> 1.500`; the next tick reported `sun.exposed=2` and
  `vampirism.applied=2`.
- **Verification:** clean Debug/Release builds, **101/101 tests**, 0.58.0
  mod-check on the extracted and installed 0.1.8 archive PASS. Archive size
  55,546 bytes; SHA-256
  `453d0de888aff7fbec371c287962bb81c157e43a63c979e22ef20336bf382c55`.

## D42 — 0.1.9: Turn proximity gates corrected from the quicksave playtest

The user's `quicksave` was loaded headlessly (never saved over) to reproduce
the greyed Turn attempt. The skill, race and player-membership checks were
**not** blocking it. At load the selected caster was `Vladix c:12.0` at
`29334.5, -10671.9`; the dead `Cloud Ninja c:56.0` was at
`29375, -10741.3` and still an **unowned NPC** (Black Desert Ninjas), so D41
membership was not involved. Serially the D41 build passed actor/race/clone/
Strength/Hunger checks and rejected at `caster-too-far-from-target`.

- **Measured blockers:** caster-to-target distance was **80.3 units**, over
  the old 8-unit `TurnReach`. The nearest qualifying completed player-owned
  bed was **21.7 units** from the corpse in the published snapshot (21.9 in
  the world query), over the old 8-unit `BierReach`. The old UI demanded both
  corpse and caster within 8 of a bed, so `Turn` was correctly greyed under
  those old constants rather than from a failed skill check.
- **Fix:** the right-click action is an order, so its caster command range is
  now **100 units** (`VampireTurningSystem.TurnReach`) and the bed's ritual
  area is **30 units from the corpse** (`BierReach`). The caster no longer has
  to stand beside the bed; the corpse still must be beside a completed,
  player-faction-owned vanilla bed. Same race, dead-target, Hunger ≥0.5,
  strict Vampirism > Strength and squad gates are unchanged.
- **Clearer grey row:** the snapshot UI now evaluates the same distances and
  skill/Hunger checks and puts the current blocker in the unavailable row's
  caption (for example "Turn - place the corpse beside a completed owned
  bed"). Added `hemo-debug-turn-info <target>` which prints offered/available,
  block flags, Hunger, skill, target distance and nearest-bed distance.
- **Exact-quicksave live verification after the fix:** `hemo-debug-turn-info
  c:56.0` reported `offered=True;available=True;blocks=None;hunger=2.987;
  vampSkill=51.2;strength=-1.0;targetDistance=80.3;
  nearestBedDistance=21.7;turnReach=100;bierReach=30`. The queued Turn then
  returned `turning.turned=1;turning.rejected=0; target=56.0;
  race=hemopepsia.vampire.17-gamedata.quack; squad=2; tick=1`. The same
  `Cloud Ninja c:56.0` became `state=alive; player=true; faction=Nossie Crew`;
  actor Hunger fell `2.987 -> 2.487`; the next status showed
  `vampirism.applied=2` (sun exposure was 0 at this indoor/nighttime sample).
- **Feed remains a separate rule:** the grey Feed row on this corpse is
  expected because feeding still requires remaining blood, and the Cloud
  Ninja died from the fatal vampire bite with depleted blood. Turn requires a
  dead target and does not require remaining blood.
- **Verification:** clean Debug/Release builds, **101/101 tests**, 0.58.0
  mod-check on extracted and installed 0.1.9 archive PASS. Archive size
  57,290 bytes; SHA-256
  `b59153ac2ef1265d4d135d77ff15b9b4aa0f2fd30294831a065248a5c00f17bc`.

## D43 — 0.1.10: Turn becomes a 20-second walk-up feeding ritual

Implemented the user's five feeding/Turn refinements.

- **20-unit active range:** `VampireFeedSystem.FeedReach` is now 20 units
  (feeding start and continuation use it), and `VampireTurningSystem.TurnReach`
  is 20 units for the Turn command. The Turn order is only offered/valid when
  the selected vampire is within 20 of the dead target; once started, its
  approach path may route around a building and is not cancelled for leaving
  that radius before reaching the target.
- **Dead target must be in a bed:** serial validation requires
  `target.InSomething == HeldState.Bed`; the snapshot row requires
  `target.BedPosition` and greys with "Turn - place the corpse inside a bed"
  otherwise. Any bed allowed by the game's own put-in-bed levers is accepted.
  Removed the bed-owner check and the whole prior bed-record/owner/completion
  scan. Old `BierReach`, `BedRecordIds`/`IsBedRecordId`, `TryFindBier`, UI
  `NearestBierDistance`/`BedDistance`/`NoBed` and the old `SpendHunger`
  immediate-cost helper are gone.
- **Walk-up ritual with hard-linked Feed animation:**
  `VampireTurningSystem` is now an `ITaskOwner`/`IOrderOwner`/`IOrderSteps`
  using hidden one-shot Turn row 1001. Clicking valid Turn queues an order,
  walks the vampire to the target (approach contact 4 units), then plays the
  shared `VampireFeedSystem.ShowFeedingClip` (the existing "medic" Feed clip,
  expiry/refresh identical). Both Feed and Turn call the same helper and the
  same `ClearFeedingClip` helper, so replacing the Feed presentation in that
  helper carries Turn with it. Added `context.AddJobType(TurnRow, "Turn")`.
- **Gradual Hunger drain / penalty:** total cost stays `0.5` internal
  (50 HUD points), now drained continuously over `RitualSeconds = 20`
  normal-speed seconds using `world.TickSeconds` proportionally
  (`VampireTurningRules.HungerDrainPerSecond/PerTick`; the old immediate
  subtraction was removed). A task replacement/order loss, target leaving the
  bed or dying state, caster invalid/combat, lost reach >20 during draining,
  or insufficient remaining Hunger interrupts the ritual: the target is not
  turned and the already-drained Hunger is not refunded. Only after the full
  drain does the unchanged D40/D41 race+revive+player-squad commit run.
- **Live 0.58.0 quicksave verification (in-memory copy):** first
  `hemo-debug-putinbed c:56.0` placed the dead Cloud Ninja in the first free
  nearby bed (the nearest occupied bed was skipped). Snapshot then reported
  `offered=True; available=True; blocks=None; targetDistance=4.2; inBed=True;
  turnReach=20; ritualSeconds=20`. After the command, the caster approached,
  `turning.started=1` at tick 249 while Hunger was unchanged (`2.987`), then
  Hunger fell gradually (`2.862` at tick 390). The Turn completed at tick 849
  (600 ticks = 20 s), `turning.turned=1; turning.interrupted=0;
  race=hemopepsia.vampire.17-gamedata.quack; squad=2`; Cloud Ninja `c:56.0`
  became `state=alive; player=true; faction=Nossie Crew`, and caster Hunger
  was `2.483` (50 HUD points ritual drain plus normal ambient loss).
  An interrupted run (move order during the drain) reported
  `turning.interrupted=1; turning.turned=0`, target still `state=dead;
  faction=Black Desert Ninjas`, and Hunger remained at the partial value
  `2.862` (not refunded).
- **Verification:** clean Debug/Release builds, **101/101 tests** (including
  the new 20-second/600-tick drain test), 0.58.0 mod-check on extracted and
  installed 0.1.10 archive PASS. Archive size 60,363 bytes; SHA-256
  `081129bdd32a657269288ef84b55f2a7f9dfedb051b994a63101f274d0449685`.
  The `hemo-debug-putinbed` console helper is a local verification aid only.

## D44 — 0.1.11: greyed Turn explains itself through game messages

The Turn menu row is now always captioned exactly **"Turn"**. Failure
explanations moved off the action button and into the game's native message
feed, and are posted only when the greyed-out Turn row is clicked.

- **Clickable grey instead of swallowed unavailable:** snapshot-invalid Turn
  rows keep the grey visual but use `UiMenuVerb.Colour` (0.60 grey) while
  leaving `Unavailable` false. With the default "Greyed" menu setting,
  `Unavailable=true` makes a plain click do nothing, so it could never show an
  explanation. The row remains visibly grey and a click now reaches our
  action.
- **Snapshot reasons become native messages:** the Turn click closure chooses
  between `TurnCommand` (available) and the new
  `TurnFailureNoticeCommand(actor,target,message)`. Unavailable clicks combine
  all current snapshot blockers into a readable message, for example
  "Turn failed: Place the dead character inside a bed." or the Hunger/skill/
  distance equivalents. `VampireTurningSystem.Inputs` runs `world.Post` on the
  next inputs step (game messaging system); no ritual/order starts and
  `turning.turned/rejected` remain unchanged. Available Turn clicks still
  enqueue the normal `TurnCommand` with no message. The debug
  `hemo-debug-turn` command now mirrors this grey-click notice path when the
  snapshot row is unavailable.
- **Live 0.58.0 verification:** spawned a living player Scorchlander Vampire
  at the safe base and a dead Holy Citizen 2.8 units away, outside any bed;
  snapshot reported `offered=True;available=False;blocks=NotInBed;
  targetDistance=2.8;inBed=False`. The unavailable Turn path queued only a
  notice; status showed `turning.last=[notice:actor=391.0;target=392.0;
  text=Turn failed: Place the dead character inside a bed.]` while the target
  remained `state=dead` and `turned/rejected` were both 0. The game log
  recorded `relations Turn failed: Place the dead character inside a bed.`
- **Verification:** clean Debug/Release builds, **101/101 tests**, 0.58.0
  mod-check on extracted and installed 0.1.11 archive PASS. Archive size
  61,327 bytes; SHA-256
  `a4fd64f7588491369de6a89f93a76d5abdaa808b9dc586d79385d06d0dc3cee8`.

## D45 — 0.2.0: adopt Meitou 0.60.0

Adopted Meitou **0.60.0** and, at the user's explicit request, moved the mod
version from 0.1.11 to **0.2.0** (the explicit bump overrides the normal
no-version-bump rule for Meitou adoptions).

- **Pins:** `Meitou.References` in `Hemopepsia.Meitou.csproj` is 0.60.0;
  manifest `gameVersion` is `>=0.60.0 <0.61.0`. The v0.60.0 modding manual
  still reports code-mod API 11, so `apiVersion` remains 11.
  `ModIdentity.Version` and manifest `version` are now 0.2.0.
- **Docs:** synced 119 v0.60.0 docs files from the public
  `VlcekM/MeitouClient` tag `v0.60.0` (commit c088a37...) into the shared
  per-user cache. Updated current-version pins in README, SETUP, AGENTS and
  the DESIGN basis; historical 0.58.0 records remain historical.
- **Compatibility:** Debug and Release builds against the new reference
  assemblies are clean with no source API changes required. Updated the
  packaged-manifest test expectation to the new 0.60.x game range.
- **Verification:** **101/101 tests**; Release archive was rebuilt and
  `meitou-tools` 0.60.0 `mod-check` PASS for 120 ticks on both the extracted
  0.2.0 archive and the installed build. Archive size 61,325 bytes; SHA-256
  `afdb521fe08d8b882c8b2eef684734b0a65479cd9971a8f9360496fa92920f7f`.
- This commit also includes the previously local-only implementation work
  from D38 through D44 (automatic feeding, per-region sun weather, Turning
  and Turn messages), as explicitly requested for commit and push.

## D46 — 0.2.1: Additional items from the playtest wishlist

Implemented the seven notes under **Additional items** in `Hemo Wishlist.txt`
after the 0.2.0/Meitou 0.60.0 adoption.

- **10-unit active range:** `VampireFeedSystem.FeedReach` and
  `VampireTurningSystem.TurnReach` changed from 20 to **10 units**. Turn's
  approach/contact radius stays 4, and the automated feeding search radius
  remains 100.
- **Healing factor 20:** `VampireFeedingRules.FullHungerHealMultiplier` is now
  **20** (was 10). The existing full-Hunger modifier remains conditional on
  Hunger at the cap and is removed below it.
- **Blood-bag prisoners:**
  - `VampireFeedPolicy.IsEligibleTarget` gained `inPlayerOwnedCage`; an owned
    cage prisoner is eligible even when awake/conscious and friendly/player.
  - `VampireFeedSystem.IsPlayerOwnedCagePrisoner` checks
    `target.IsImprisoned` + `InWhat` fixture and `world.Players.IsPlayed(cage.Owner)`.
    Both manual `IsEligibleTarget` and automatic `IsAutomaticTargetAllowed`
    accept these targets; `TryBeginFeeding` skips the Kidnap roll for an
    owned-cage prisoner, so it is always a success (chance100, roll0 even from
    the debug Feed command). UI eligibility uses `PrisonView.CageOwner` in
    `WorldSnapshot.Players` and does not require a successful Kidnap check.
  - Added `VampireBloodBagPhrases` and editable
    `mod/Hemopepsia/blood_bag_phrases.txt` with the five requested defaults.
    The file is parsed/trimmed like the witness list, reread during play, and
    packaged in the archive. Once per active feed, an awake conscious prisoner
    in a player-owned cage gets a random native speech-bubble line (on the
    first feeding tick at/after the start; retried if the speaker is busy).
  - Live 0.60.0 checks (using the new local-only `hemo-debug-putincage` helper
    after placing a Prisoner Cage at the safe base): a conscious caged
    `Holy Citizen` was fed with `active=1, started=1, chance=100, roll=0`,
    `prisonerRemarks=1`, target blood falling from full to ~0.85; an
    unselected player vampire also auto-selected it
    (`autoQueued=1, autoStarted=1, prisonerRemarks=1`). The phrase counter is
    exposed by `hemo-debug-status`.
- **Turned unique death ledger:** the world-state validator reads
  `UniqueCharacters` state (1 alive / 0 dead / 2 imprisoned). Turn's commit no
  longer calls `Uniques.Revive`; for a bound unique it forces `UniqueState.Dead`
  if necessary, calls `Uniques.Left(targetId)` to unbind the now player-owned
  living body (so `RefreshUniques` cannot call `Freed` on the dead entry), and
  sets `CharacterCold.FormerUnique = true` (saved by the game's
  `FormerUniqueSave`). The ledger entry stays claimed and Dead for world-state
  validation. Live 0.60.0 check on a turned Bugmaster:
  `unique=51333-rebirth.mod; uniqueState=Dead; uniqueBound=False` while the
  same `c:392.0` was `alive; player=true; faction=Hell's Bells`.
- **Turn Blood cost:** `VampireTurningRules.BloodCost = 20` (absolute
  `MedicalState.Blood`/HUD Blood points; not the normalized 0..1
  `BodyStatus.Blood` ratio). Turn start requires at least 20 Blood in addition
  to 50 HUD Hunger; both drain gradually over the same 20-second ritual
  (`BloodDrainPerSecond = 1`, 600 normal ticks at 1/30 s). Blood exhaustion
  interrupts without a Turn, and partial Blood/Hunger losses remain. The grey
  Turn message now reports both resource shortages. Live 0.60.0 check: HUD
  Blood 150→131.586 and Hunger 2.000→1.497 over a completed ritual (the
  configured 20 Blood cost plus ongoing natural recovery explains the net
  blood reading); target became alive/player/Hell's Bells.
- **Vampirism sheet formatting:** `VampirismRules.CurrentBonusLine` now formats
  percentages as whole integers (`Strength +4%`, `Melee attack +3%`) with no
  fractional digits.
- **Progression tuned to three bites:** after the user's correction to the
  original factor-0.66 note, `VampirismRules.XpPerNewVictim` is **0.336** on
  the normal cap-101 curve. At level 0 two gains stay below level 1 and the
  third crosses it; the test documents both sides.

**Verification:** clean Debug/Release builds against Meitou 0.60.0, **111/111
tests** (new Blood/Hunger drain, blood-bag eligibility, default phrase file and
healing/progression/format tests), and 0.60.0 `mod-check` PASS for120 ticks on
the extracted and installed 0.2.1 builds. Archive contains six files
(including `blood_bag_phrases.txt`), size 63,856 bytes; SHA-256
`6c4c86142e58ddf4c5062283d62a1705862122eab8b8a5d5a4e169d81c6423cb`.

## D47 — 0.3.0: Additional Items #2

Implemented the four notes under **Additional Items #2** in `Hemo Wishlist.txt`
and moved the mod version to **0.3.0**. This commit also carries the previously
local-only 0.2.1/D46 work, which had not yet been committed.

- **Total Gas immunity:** `VampireRaceCatalog.AddGasImmunity` adds
  `weather immunity<N> = WeatherAffecting.Gas` to every cloned vampire race
  record after copying its original race data. `RaceData.From` reads that
  numbered int list into `RaceData.WeatherImmunity`, and the weather victim
  path skips gas for an immune race (it still takes other weather kinds).
  `hemo-debug-race` now reports `gasImmune`; live 0.60.0 output:
  `vampireClones=6;gasImmune=6`. Meitou 0.60/kenshi has no separate
  oxygen/breath meter or drowning damage system (verified against the v0.60
  docs and runtime types), so the gas immunity is the complete air/gas
  survival protection available to the mod.
- **HUD State text for Sun Exposure and Vampirism:** added
  `VampireStatusTextPatch`, a Harmony postfix on
  `Meitou.Game.Ui.HudPanels.StateLines`. It appends live percentages to the
  existing State value and rewrites the matching tooltip heading:
  `Sun Exposure N%` uses the effective sunburn strength
  `(1 - protection) * 100` (cached per character) and removes the running
  countdown; `Vampirism 100%/50%/0%` is computed from the current Hunger tier.
  The Vampirism status-effect description was cleared so it no longer appears
  in the State tooltip. A live 0.60.0 headless screenshot at the safe base
  with a newly spawned vampire showed the HUD line
  `State: Sun Exposure 96% +1` (protection 0.04) instead of a timer.
- **Absolute blood-to-Hunger conversion:** feeding still drains target blood at
  the same rate, but the vampire now gains one **HUD** Hunger point for every
  absolute blood point actually consumed (`VampireFeedingRules.HungerPerBloodPoint
  = 0.01` internal Hunger per blood point). `AddHungerForBlood` replaces the
  old normalized `HungerGainPerTick` path and still caps at 3.0 internal/300
  HUD. A target with a larger blood pool therefore drains more absolute blood
  per tick and fills more Hunger; this is covered by a Core unit test comparing
  capacities 50 and 250.

**Verification:** clean Debug/Release builds on Meitou 0.60.0, **112/112
tests**, `hemo-debug-race` reports all 6 vampire clones gas-immune, the HUD
screenshot shows the new percentage State text, and 0.60.0 `mod-check` PASS for
120 ticks on both the extracted archive and the installed 0.3.0 build. Archive
contains six files, size 64,849 bytes; SHA-256
`55d88fa18513e16e45ad1392da07c4fb8e5b5f87935d765abdad18b243219fe0`.

## D48 — 0.3.1: friendly/player/non-organic Feed targets are always invalid

Instituted the requested top-priority Feed exclusion rule.

- **Core rule order:** `VampireFeedPolicy.IsEligibleTarget` now rejects
  `!organic`, `friendlyOrPlayer`, or `!bloodRemaining` **before** checking
  `inPlayerOwnedCage`. A blood-bag prisoner can only reach the owned-cage
  allowance when organic, non-friendly, not player-owned and still has blood.
  This covers all manual and automatic Feed eligibility paths because both
  use the same helper; `IsAutomaticTargetAllowed` cannot re-allow an excluded
  character because `IsEligibleTarget` is checked first.
- **UI parity:** `VampireUiExtension.CanFeed` now rejects `target.IsPlayer`
  unconditionally (previously a player-owned prisoner in an owned cage was
  allowed), keeps the existing `is robot`/`hud.Robot` non-organic rejection,
  and passes the actor-relative `friendlyOrPlayer` predicate to the Core rule.
  Player-owned/friendly prisoners in player-owned cages therefore show no
  Feed action and cannot be fed serially; hostile organic prisoners remain
  valid always-success blood bags.
- **Tests:** updated the owned-cage theory so friendly/player cases are false
  while hostile awake/dead cases stay true, and added
  `TopPriorityExclusionsOverrideOwnedCageEligibility` covering non-organic,
  friendly, bloodless and combined exclusions inside a player-owned cage.
  Total **113/113 tests** pass.
- **Verification:** clean Debug/Release builds; 0.60.0 `mod-check` PASS for
  120 ticks on the extracted archive and installed build. Archive size 64,848
  bytes; SHA-256
  `9e3b20a58ac2507687380408aa93dec26f1efde1f7d930317a7afb56a492bef7`.

## D49 — 0.3.2: Additional Items #3 and Meitou 0.61.0

Adopted Meitou **0.61.0** and implemented the two notes under **Additional
Items #3** in `Hemo Wishlist.txt`.

### Meitou 0.61.0 adoption

- `Hemopepsia.Meitou.csproj` now references `Meitou.References` **0.61.0**;
  manifest `gameVersion` is `>=0.61.0 <0.62.0`, with `apiVersion` unchanged at
  11. Synced the 119-file v0.61.0 docs snapshot into the shared Meitou docs
  cache and updated how-to/status references in `AGENTS.md`, `SETUP.md`,
  `README.md`, `DESIGN.md` and this file.
- Updated the packaged-manifest test to the new range. The existing custom UI
  patches and runtime adapters build and run unchanged on 0.61.0; no
  compatibility code change was required.

### Additional Items #3

- **Auto-feeding chooses the highest blood pool.** `FindAutomaticFeedTarget`
  no longer picks the nearest viable target. It still scans every viable
  legal target within the 100-unit radius, including owned-cage blood bags,
  then ranks them by remaining blood available down to the lethal boundary:
  `medical.Blood + capacity` (positive for every eligible target).
  `VampireFeedPolicy.IsBetterAutomaticTarget` prefers the largest pool, with
  deterministic tie-breaks by nearest squared horizontal distance and then
  lower character slot. Removed the old best-distance early prune so a farther
  larger pool can win.
  - Live 0.61.0 check: near Goat wounded to normalized blood 0.77, farther full
    Goat at 1.0; auto-feeding selected the farther `c:115.0` (capacity 80.002)
    instead of the nearer wounded target. Core ranking tests cover a larger
    pool winning despite greater distance and both tie-breakers.
- **Fixed blood-drain rate.** Removed the capacity-proportional drain from
  `VampireFeedingRules`. `BloodPointsPerSecond = 5.0` is now the hard rate for
  every target; `BloodDrainPerTick(tickSeconds)` no longer takes capacity.
  This is exactly the old rate for a 100-pool target (200-point full-to-lethal
  span / 5 = 40 s); a 50-pool target now takes about 20 s and a 250-pool target
  about 100 s before ordinary medical effects. One absolute blood point still
  restores one HUD Hunger point, so with the fixed rate every target gives the
  same Hunger per second while blood lasts, and a larger pool gives more total
  Hunger over a longer drain.
  - Live 0.61.0 check during auto-feeding: consecutive 60-tick status samples
    measured target blood `71.4803 -> 61.6512` (9.8291 points, about 5/s at
    normal 30 Hz minus ordinary recovery), rather than the old scaled 4/s for
    its 80 capacity.
  - Updated feeding-rule tests to assert the same 5/s for any capacity, the
    reference 40 s / other-pool durations, and that a larger full pool still
    delivers more total Hunger.

**Verification:** clean Debug/Release builds against Meitou 0.61.0, **116/116
tests**, live 0.61.0 auto-target and drain checks above, and 0.61.0 `mod-check`
PASS for 120 ticks on both the extracted archive and the installed 0.3.2 build.
Archive contains six files, size 65,019 bytes; SHA-256
`9dd3c0d816f917d93070bf553715e045ee78d193c1667e922e0a1ed95b6750e0`.

## D50 — adopt Meitou 0.62.0 (mod version remains 0.3.2)

Adopted Meitou **0.62.0** without incrementing the mod version, as required for
a Meitou update adoption.

- **Pins:** `Hemopepsia.Meitou.csproj` references `Meitou.References` **0.62.0**;
  `mod/Hemopepsia/meitou.json` has `version` **0.3.2** and
  `gameVersion >=0.62.0 <0.63.0`; code-mod `apiVersion` remains **11**.
- **Docs:** synced 119 v0.62.0 docs files from `VlcekM/MeitouClient` tag
  `v0.62.0` (commit 7a39d317e61727b6fdf2691a9dbf5b6a6654b0cc) into the shared
  Meitou docs cache. Updated active pin/version references in `AGENTS.md`,
  `SETUP.md`, `README.md`, `DESIGN.md` and this file; the manifest test expects
  the new 0.62.x range.
- **Compatibility:** the existing 0.3.2 source builds against 0.62.0 with zero
  warnings/errors and needs no compatibility-code changes. No gameplay or
  persisted-shape changes are part of this adoption.
- **Archive:** regenerated `release/Hemopepsia-0.3.2.zip` under the unchanged
  mod version with the 0.62.0-targeted assemblies/manifest. It contains six
  files and is now 65,021 bytes; SHA-256
  `bb58b10bfa052ef5c29f4c7927998e6fbbcb2124726a115fa8532c80b20dbbb4`.

**Verification:** 116/116 tests pass; clean Debug/Release builds on Meitou
0.62.0; 0.62.0 `mod-check` PASS for 120 ticks on both the extracted 0.3.2
archive and the installed build. The installed copy was updated to the rebuilt
0.3.2 for Meitou 0.62.0.

## D51 — 0.3.3: Round 4 and Meitou 0.64.0

Adopted Meitou **0.64.0** and implemented the three **Round 4** Wishlist items.
This commit also carries the previously local-only 0.62.0 adoption (D50).

### Meitou 0.64.0 adoption

- `Hemopepsia.Meitou.csproj` references `Meitou.References` **0.64.0**;
  manifest `gameVersion` is `>=0.64.0 <0.65.0` with `apiVersion` 11 unchanged.
  Synced the 119 v0.64.0 docs files from `VlcekM/MeitouClient` tag `v0.64.0`
  (commit bdd8d1de275fdcff930f630a74c7ffb81e37ed9d) and updated active docs
  and the manifest-range test. The 0.3.3 source builds on 0.64.0 with zero
  compatibility-code changes needed for the runtime upgrade.

### Round 4 items

- **Multi-select Shift+Feed:** `VampireUiExtension.MenuVerbs` now collects
  feed-capable actors with `GetFeedActors`. For Shift (add-to-job-list),
  it walks every selected character in order, reuses `CanFeed` per actor
  (which excludes non-vampires, non-player-owned, down/unconscious and other
  invalid actors), deduplicates ids and queues one permanent `StartFeedCommand`
  per eligible selected vampire against the right-clicked target. Non-vampires
  are therefore skipped while every eligible selected vampire receives its job.
  A plain click still queues only the lead's one-shot Feed; Turn remains
  lead-based. The row's action re-evaluates the current selection at click.
- **Job-list Feed anytime conditions:** a permanent UI Feed job now runs only
  while its actor needs healing/feeding. `VampireFeedPolicy.ShouldRunPermanentFeed`
  and the runtime `NeedsPermanentFeed` check return true when **any body part
  has `HealthPart.Fraction < 1` (below 100% health), Blood is below 100% of
  its capacity, or internal Hunger is below 2.5 (HUD 250)**. `FeedJobCanRun`
  rejects the job otherwise and stops a running feed/approach with
  `no-longer-needs-feed` when the condition turns false; the visible job row
  remains user-owned. Manual one-shot and automatic feeding are not gated by
  this condition. The general "any part OR blood OR hunger" union was used so
  a damaged part alone still triggers the healing feed.
- **Skill-scaled full-Hunger healing:** `VampireFeedingRules.HealRateMultiplier`
  now takes the live Vampirism skill level and applies
  **`20 + (Vampirism skill / 3)`** while actual Hunger is full (3.0); below
  full it stays 1. At skill 0/30/100 the multiplier is 20/30/53.3333. Invalid
  or negative skill contributes zero extra. `VampirismSystem` now caches each
  character's applied heal multiplier in a dictionary and rewrites the
  `BodyNumber.HealRate` Multiply modifier whenever either Hunger or skill
  changes, removing it when no longer full. Tests cover the formula, skill
  changes' pure values and the permanent-job condition threshold/union.

**Verification:** clean Debug/Release builds on Meitou 0.64.0, **125/125
tests**, and 0.64.0 `mod-check` PASS for 120 ticks on both the extracted
archive and installed 0.3.3 build. Archive contains six files, size 65,790
bytes; SHA-256
`b388aedfdce5148f75d8d038bb60d68c3ac50cfc9ae7737c1b97041ae827b0eb`.

## D52 — 0.3.4: repair permanent Feed jobs with missing targets

Investigated the user's report that **Outlaw Heavy** had a job-list Feed row,
hunger below 250 and several available blood-bag prisoners, yet did not feed.
Reproduced with the supplied `quicksave` on Meitou 0.64.0 and the installed
0.3.3 build.

- **Root cause was not the Round 4 hunger/health gate.** Outlaw Heavy's
  `selected.hunger=2.297` and Blood 97.69% made the need condition true, but
  the visible Feed row had **no target and no intent**. `hemo-debug-status`
  after load showed `restore=[loaded=13;actors=13;targets=0;matched=0;intents=0]`
  and `selected.feedJobTargets=[none]`. Feeding rows with a valid Round 4
  condition therefore hit `no Feed intent` / `target not eligible`.
- **Why the target was missing:** decoding the quicksave's
  `meitou-mods/hemopepsia.dat` showed 13 saved permanent intents, all sharing
  target lasting ID `947467784042847332`. That ID was present in
  `character-ids.json` of autosave2 (record `1304-gamedata.base`) but absent
  from autosave0, autosave1 and quicksave's character-id table and binary save.
  The shared prisoner had disappeared before the quicksave; restoration
  correctly could not resolve it, leaving all 13 rows targetless. The
  explicit target is not inferable from the sidecar once it is gone.
- **Fix:** `VampireFeedSystem.FeedJobCanRun` now treats a permanent Feed row
  with no target/intent, or whose resolved target is no longer eligible, as a
  retarget event. `TryRetargetPermanentFeed` calls the existing
  `FindAutomaticFeedTarget` chooser (within 100 units, automatic-legal targets
  including owned-cage blood bags, ranked by remaining blood pool) and
  rewrites the visible `PermaJob.Character`, replaces the old `_jobIntents`
  entry with new actor/target `LastingId`s and `NeedsKidnapRoll=false` for the
  safe replacement target. The mod still never inserts or removes a visible
  permanent row; only its target binding changes. A running job whose target
  disappeared is finished as `missing-feed-target` on the next decision and
  then retargets. Manual one-shot and automatic feeds are unchanged.
- **Diagnostics retained:** Feed `Describe()` now appends
  `jobLast=[actor=...;reason;target=...]` and
  `restore=[loaded;actors;targets;matched;intents]`; `hemo-debug-status`
  appends `selected.feedJobTargets=[...]`. These made the missing-target cause
  visible without guessing among the health/hunger gates.

**Verification on the exact reported quicksave (Meitou 0.64.0):** before the
fix, 13 Feed rows remained targetless at `jobStarts=0`; after the retarget fix,
the first decision assigned them a replacement (`selected.feedJobTargets=[47.0]`),
`active` rose from 0 to 12 and `jobStarts` advanced. The replacement
`c:47.0` (`Salbabiel`, capacity 134.297) was reached and entered `Feeding`;
its blood fell during the run, confirming the job actually feeds again rather
than merely clearing the gate. Clean Debug/Release builds, **125/125 tests**,
and 0.64.0 `mod-check` PASS for both the extracted and installed 0.3.4 build.
Archive contains six files, size 66,452 bytes; SHA-256
`c78e68ae0403c1e414c9f05f6a31c11114894ffc72e7cbaa4faf9732e8bc3cc9`.

## D53 — 0.3.5: remove Blood trigger from permanent Feed jobs

Requested change: a job-list Feed entry must no longer trigger merely because
the vampire's own Blood pool is below 100%.

- `VampireFeedPolicy.ShouldRunPermanentFeed` now accepts only `hunger` and
  `anyBodyPartBelowFull`. It returns true when any body part's
  `HealthPart.Fraction < 1`, or internal Hunger is below 2.5 (HUD 250).
- `VampireFeedSystem.NeedsPermanentFeed` no longer reads actor Blood capacity
  or `MedicalState.Blood` and takes only the actor's `MedicalState`; all three
  call sites (running job, job start, in-feed continuation) were updated.
  Low Blood alone now leaves a permanent Feed job idle. Manual one-shot and
  automatic feeding are unchanged.
- Updated the policy theory to remove the Blood argument/case (now **124/124
  tests**), README, DESIGN and current status notes. Historical D51/D52 entries
  retain the earlier condition as history.

**Verification:** clean Debug/Release builds on Meitou 0.64.0; 0.64.0
`mod-check` PASS for 120 ticks on both extracted archive and installed 0.3.5.
Archive contains six files, size 66,409 bytes; SHA-256
`8fba68ea1abfb5099b52e78770b956809513a21e7ca726d1932cb3b281944782`.

## Changelog

| Date | Change |
| --- | --- |
| 2027-01-02 | **D53 — 0.3.5 remove actor Blood trigger from permanent Feed jobs.** `ShouldRunPermanentFeed` now only checks any body part below 100% or Hunger below 250 HUD; actor Blood is no longer read. Updated tests/docs; 124/124 tests, 0.64.0 archive/installed mod-check PASS. |
| 2027-01-02 | **D52 — 0.3.4 permanent Feed missing-target retarget fix.** Diagnosed the reported quicksave: the shared saved Feed target vanished before save, leaving 13 visible Feed rows with no target/intents while hunger was 2.297 and blood 97.69%. FeedJobCanRun now retargets missing/invalid permanent targets to the best available automatic-legal candidate (blood bags included), rewrites the row and intent, and keeps user-owned rows. Added job decision/restore/selected-target diagnostics. Verified on the exact quicksave: targetless rows now assign c:47.0 and enter Feeding; 125/125 tests and 0.64.0 archive/installed mod-check PASS. |
| 2027-01-02 | **D51 — 0.3.3 Round 4 + Meitou 0.64.0.** Adopted 0.64.0 references/range (API 11), synced docs; this commit also includes the prior local 0.62.0 adoption. Shift+Feed adds the permanent job to every eligible selected vampire (non-vampires skipped). Permanent job-list Feed now runs only while any body part or Blood is below 100%, or Hunger below 250 HUD, and stops when no longer needed. Full-Hunger heal multiplier is 20 + Vampirism skill/3 and updates with skill changes. 125/125 tests, 0.64.0 archive/installed mod-check PASS. |
| 2027-01-01 | **D50 — adopt Meitou 0.62.0.** Updated `Meitou.References` to 0.62.0, manifest `gameVersion >=0.62.0 <0.63.0` (API 11 unchanged), synced 119 v0.62.0 docs, updated pins/manifest test and current docs. Mod version remains 0.3.2 per adoption exception; no compatibility/gameplay code changes. Rebuilt/replaced 0.3.2 archive (65,021 bytes; SHA-256 `bb58b10b...`); 116/116 tests, 0.62.0 archive/installed mod-check PASS, deployed. |
| 2027-01-01 | **D49 — 0.3.2 Additional Items #3 + Meitou 0.61.0.** Adopted 0.61.0 references/manifest range `>=0.61.0 <0.62.0` (API 11), synced docs and pins. Auto-feeding now chooses the viable target with the highest remaining blood pool within range (ties nearer then lower slot; blood bags included). Feeding drains at a fixed 5 blood points/s, removing capacity scaling, while keeping 1 blood point = 1 HUD Hunger. 116/116 tests; live auto selection and rate checks; 0.61.0 archive/installed mod-check PASS. |
| 2026-12-31 | **D48 — 0.3.1 top-priority Feed exclusions.** Organic, non-friendly, non-player-owned is now the leading gate in `VampireFeedPolicy`; friendly/player/non-organic caged prisoners cannot be blood bags. UI unconditionally rejects `target.IsPlayer` and non-organics. Updated owned-cage tests plus new combined top-priority test (113/113); 0.60.0 archive/installed mod-check PASS. |
| 2026-12-31 | **D47 — 0.3.0 Additional Items #2.** Added Gas weather immunity to all six cloned vampire races (no separate air meter exists); patched HUD State text to show effective Sun Exposure percentage without timer and hunger-tiered Vampirism 100/50/0% without description; changed Feeding to absolute 1 target-blood point = 1 HUD Hunger point (larger pools restore more). 112/112 tests, HUD screenshot/race diagnostic verified, 0.60.0 archive/installed mod-check PASS. Commit also includes local 0.2.1/D46 changes. |
| 2026-12-31 | **D46 — 0.2.1 Additional items.** Feed/Turn range 20→10; full-Hunger heal multiplier 10→20; owned-cage prisoners become always-successful manual/auto blood bags with editable `blood_bag_phrases.txt` and awake-prisoner remarks; turned uniques keep a Dead/unbound unique ledger entry; Turn additionally drains 20 Blood alongside 50 Hunger over the same 20 seconds (start requires ≥20 Blood); Vampirism sheet percentages round to whole integers; XP curve retuned for three bites level 0→1. 111/111 tests, 0.60.0 archive/installed mod-check PASS. |
| 2026-12-30 | **D45 — 0.2.0 adopt Meitou 0.60.0.** Updated `Meitou.References` to 0.60.0, manifest `gameVersion >=0.60.0 <0.61.0` (API 11 unchanged), synced v0.60.0 docs, updated current pin docs and manifest test. User-requested mod bump to 0.2.0. 101/101 tests; Debug/Release; 0.60.0 mod-check on extracted archive and installed build PASS. |
| 2026-12-30 | **D44 — 0.1.11 Turn failure explanations via game messages.** Button label is always "Turn"; unavailable rows keep grey appearance via custom `Colour` and remain clickable (`Unavailable=false`). Click queues `TurnFailureNoticeCommand` with combined snapshot reasons; Inputs calls `world.Post`, starting no ritual. Available clicks still enqueue TurnCommand with no message. Live probe: outside-bed target → native "Turn failed: Place the dead character inside a bed." message logged, target remains dead, turned/rejected 0. 101/101 tests, 0.1.11 archive/installed PASS. |
| 2026-12-30 | **D43 — 0.1.10 Turn ritual refinements.** FeedReach/TurnReach = 20; Turn now requires the dead target inside any game-permitted bed (removed bed ownership/record scans). Valid Turn queues a hidden task: caster walks to target, shares Feed's `ShowFeedingClip`/`ClearFeedingClip` hard link, drains the existing 0.5 Hunger over 20 normal-speed seconds, then applies the same in-place race/revive/squad commit. Interruption before completion leaves target dead and keeps partial Hunger loss. Removed obsolete bed-distance and immediate-cost code; added 600-tick drain test (101/101). Live quicksave probe: started tick249, completed tick849, target alive/player/Nossie Crew; interrupted probe left target dead and Hunger 2.862. Archive 0.1.10, mod-check PASS. |
| 2026-12-30 | **D42 — 0.1.9 Turn proximity correction from quicksave.** Diagnosed user's greyed Turn: selected caster was 80.3 units from the dead Cloud Ninja and nearest qualifying bed 21.7 units from the corpse, exceeding old 8-unit actor/bed reach; skill/race/Hunger had passed. Widened order caster range to 100 units and bed area to 30 units from the target only (caster need not stand by bed); UI caption now states blockers and `hemo-debug-turn-info` added. Exact-quicksave headless Turn succeeded: c:56.0 alive/player/Nossie Crew in squad2, actor Hunger 2.987→2.487, vampirism.applied=2. Feed remains unavailable on the blood-depleted corpse by design. 101/101 tests, 0.1.9 archive/installed PASS. |
| 2026-12-30 | **D41 — 0.1.8 Turn accepts dead player-owned same-faction NPCs.** Removed the `target.IsPlayer` exclusion from serial validation, snapshot Turn row and squad preflight. A player-owned dead target is restored from `__DEAD_SQUAD__` and moved through `SquadManagement.Move`/`MoveToSquadCommand` into the caster's active player squad; non-player targets still use `JoinPlayerSquad`. Live 0.58.0 proof: killed player-faction `c:392.0` → Turned in place → alive/player/Hell's Bells in squad2, actor Hunger 2.000→1.500, vampire systems applied. 101/101 tests, archive/installed mod-check PASS, version 0.1.8. |
| 2026-12-30 | **D40 — 0.1.7 in-place Turn.** Added right-click Turn for a dead NPC using strict living-player-vampire, clone-race, strictly-higher Vampirism than target Strength, 0.5 Hunger, proximity and completed player-owned-bed gates. The same runtime character changes to the vampire clone race through ApplyAppearance/keepMedical, is revived with Resuscitate, has corpse/unique state cleaned, joins the caster's player squad, and then receives normal Vampirism/sun/auto-feed logic. Clone/spawn route discarded. Live 0.58.0 success and low-level rejection verified (Hunger 2.000→1.500 only on success); 101/101 tests, archive and installed mod-check PASS, version 0.1.7. |
| 2026-12-30 | **D39 — 0.1.6 multi-vampire automatic-feed reach fix and per-character sun weather.** Automatic feeds re-approach a displaced target instead of ending at target-out-of-reach (simultaneous two-vampire probe now ends autoFullStops=2). Sun exposure uses each character's region weather definition/strength for cloud/rain protection with camera sample fallback; same-victim credit rechecked (serial slow-world guard makes it safe, no change). 91/91 tests, archive/installed mod-check, local version 0.1.6. |
| 2026-12-30 | **D38 — 0.1.5 automatic feeding with vanilla no-crime target filter and Hold gate.** Inactive player-faction vampires below HUD Hunger 220 scan every 15 ticks for the nearest legal-loot target (`!CrimeSystem.IsLootTheft`) within 100 units, use hidden automatic second-list one-shots with no Assault marking and no job-list row, stop at full Hunger or depletion, and yield to Hold/selection/orders; a 300-tick runtime retry cooldown prevents failed-walk churn. Added threshold test (91/91), diagnostics/debug Hunger command, docs, archive 0.1.5 and live 0.58.0 checks (Hold blocks; closer illegal Holy Citizen skipped; farther legal Goat fed to full with pending=False). |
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
