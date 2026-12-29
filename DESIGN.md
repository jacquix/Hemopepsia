# Hemopepsia — Design and Feasibility Notes

> **Status:** phases 1–6 and the 2026-12-27 sun-exposure, creation-note,
> Vampirism-skill, feeding-animation and red-eye features are implemented in
> code.
> Initial in-game feeding/Assault testing passed; bugfixing continues.
> **Requirements:** `Hemo Wishlist.txt`.
> **Basis:** the pinned Meitou v0.58.0 documentation and inspection of the
> installed v0.58.0 runtime assemblies, with the earlier v0.51.0, v0.53.0 and v0.56.0
> research revalidated for the upgrade. This is static investigation plus the noted
> headless checks, not a full in-game proof of behaviour.

## Summary

The four wishlist areas are feasible as a Meitou code mod, but the work is a
substantial feature set, not a small extension of the no-op skeleton.

The main risk is not adding content: it is making the new-game UI and the
feeding/health behaviour fit both Meitou's existing implementations and the
vanilla rules. The blood-loss, death and witness protocols must remain the
game's protocols; a private "vampire HP" or a second death path would be the
wrong shape.

## Implementation status

Phases 1–6 and the sun-exposure, creation-note, Vampirism-skill,
feeding-animation and red-eye features below are implemented in code. The production
classes replace the Phase 0 probe names. The verified state at this point is:
clean build, **85/85 unit tests**, and a headless `meitou-tools mod-check` on
`[savegame]` for 120 ticks. The user's initial in-game test confirmed feeding and
the Assault trigger work. The remaining work is the in-game verification and
bugfixing pass.

| Area | Feasibility | Main cost or risk |
| --- | --- | --- |
| Vampire-start choice | Feasible | Both UI modes must work; the pre-selection Yes/No prompt is the chosen cheaper route and needs a spike. |
| Race clones, creation filter and skin-tone lock | Feasible | Record cloning and clamping are supported; exposing clones only in explicit vampire creation and keeping the tone locked through every editor path need care. |
| Blood hunger and food lockout | Feasible | Race-level food gating; the effect on every eating path needs in-game tests. |
| Feed action, chance and cancellation | Feasible | Needs a real character task and alignment with the game's Kidnap eligibility; the rules are now specified. |
| Constant blood drain to vanilla death | Feasible with a spike | The current user-tuned rate takes about 40 s full-to-lethal; medical, KO and death integration is the hard part. |
| Criminal and witnessed behaviour | Feasible | Reuse the standard Assault and witness paths for living and dead targets; reactions still need integration. |
| Daytime sun exposure for vampire players | Feasible | Register a derived status effect and tick the vanilla acid-rain part damage against weather protection. |
| Red eyes for cloned vampire races | Feasible, implemented | Use Meitou `LookTint` head-area circles; each head texture needs its own eye-atlas calibration. |

## Provisional operating model

The following is the working interpretation for planning, incorporating all
product clarifications received so far.

- A vampire is a character whose race is one of Hemopepsia's cloned vampire
  races. That race identity is the persistent marker; there is no separate
  per-character vampire flag or saved shape in the proposed design.
- Vampires keep the normal hunger meter and starvation rules. The meter is
  restored only by feeding, not by food. A vampire's own blood pool remains
  the vanilla medical blood resource and is not renamed or reused as hunger.
- The Feed row belongs to the player's right-click menu. It acts through a
  character task, not through an immediate world edit made by a UI callback.
- Feeding uses the existing standard Assault crime and witness pipeline for
  living and dead targets rather than a new crime category.
- Active feeding is transient: it is not saved as a lasting state. A save and
  load may end an in-progress feed.
- The vampire-start choice is a short Yes/No dialogue before the starting
  scenario selection, serving both UI modes. The checkbox inside the scenario
  window remains an acceptable fallback if the prompt route is not cheaper in
  practice.
- Feed availability follows the ordinary Pick Up action. A living organic NPC
  must be down or asleep, un-carried and not imprisoned, and must be neither
  friendly to nor in the player's faction. If the game would offer Kidnap for
  that target, its chance and failed-kidnap route apply; if it would offer a
  plain Pick Up with no assassination roll, feeding succeeds unconditionally.
  Dead organic NPCs and incapacitated animals succeed unconditionally. Blood
  depletion means reaching the vanilla lethal threshold, below zero.
- Vampire clones are offered only for explicit vampire creation, never for
  ordinary creation, surgeons, recruits or other race pickers.
- Feeding continues when the vampire's hunger bar is already full. The bar
  stays capped at 100%, but a full bar gives the vampire a ×10 healing-rate
  bonus, while the target's normal blood-loss drain continues unchanged.

## Findings by wishlist item

### 1. Vampire-start choice in both UI modes

The revised wishlist accepts either a checkbox in the starting-scenario window
or a simple "Start as a vampire? [Yes/No]" dialogue before that window. Both
Meitou and Faithful modes must work, and the cheaper route is to be chosen.

**Chosen route: the Yes/No dialogue before scenario selection.** It avoids
placing and maintaining a new control inside two different scenario-picker
implementations. The shared front-end confirmation flow presents it in both
modes. Phase 0 verified that route headlessly in Meitou and Faithful modes, so
the checkbox fallback is not needed.

There is no general documented public hook for arbitrary title/new-game UI.
Key actions and mod frame callbacks do not run over the title screen, so they
are not a route to this prompt. Whichever presentation is chosen needs a
narrow internal integration at the shared title/new-game action or at both
mode-specific windows.

- **Meitou mode:** the new-game dialog is drawn natively on `KitCanvas`. The
  existing dialog's draw/input path is where a checkbox fallback would go.
- **Faithful mode:** faithful screen controls may be usable for a checkbox
  fallback, but the new-game screen's participation in that extension path
  first needs the same small spike.
- Prefer a prompt and continuation that share one implementation, such as the
  common front-end confirmation flow already used by the title. Avoid drawing
  and handling the question separately inside each scenario picker when a
  shared prompt is viable.
- The answer must become a session-local "vampire creation pending" flag and
  be consumed when the next creation world starts. Clear it on Cancel/No,
  returning to the title, loading, and after creation is confirmed. A stale
  flag must never turn a later ordinary new game into a vampire game.
- A scenario may restrict its starting characters to particular races. Map
  those restrictions to the matching vampire clones rather than ignoring them;
  if a restriction has no organic vampire equivalent, handle that start
  explicitly instead of silently dropping the restriction.

### 2. Vampire race clones and restricted character creation

The data phase can add copies of the loaded `RACE` records and update their
race groups. Doing the cloning in the late data pass allows earlier data mods'
races and changes to be seen, although that broader compatibility has not been
proven.

- Clone the eligible playable organic humanoid races available in the merged
  data. The base-game acceptance set is Greenlander, Scorchlander, Shek, Hive
  Prince, Hive Soldier Drone and Hive Worker Drone. Skeletons and other
  non-organic races are excluded, as the revised wishlist states explicitly.
- Each clone needs a new record id and display name, with the original's body,
  meshes, statistics, editor limits and gameplay references copied. The
  original record must remain untouched. A display convention such as
  "`<original name>` Vampire" avoids collapsing the three distinct Hive
  variants into one race.
- **Lock Skin Tone to the brightest available setting.** Enforce the maximum
  allowed skin-tone value for each vampire race and gender in the character
  draft whenever a vampire is edited (new-game creation and later character
  edits), and again in final validation. Disabling only the slider is
  insufficient: changing race or gender, RANDOMISE, RESET, IMPORT and defaults
  can rewrite appearance values. The lock also belongs in the list of
  creation facts checked before a vampire start is accepted.
- Character creation already has an allowlist. `PlayerFaction.CreationRaces`
  feeds the editor's race choices and its admission check. When the start
  choice is true, populate that allowlist with the vampire clones; the creation
  editor and validation then use the same choices.
- The runtime's filtered playable-race helper falls back to the whole playable
  list when the allowlist finds no match. Any integration must guard that case
  and fail closed (offer no vampire choices and report the problem) rather than
  unexpectedly offer every race.
- **Offer vampire clones only for explicit vampire creation.** Exclude them
  from ordinary creation, surgeon, recruit and every other race-picker path,
  and do not add them to NPC spawn pools. The explicit vampire creation
  allowlist is the only place they may be selected. Because the clones must
  still be present in an editor race group to be offered there, the general
  playable-race list needs an additional filter alongside that allowlist.
- The clone must be present in the race group(s) used by the character editor.
  It should not be added to faction, squad or NPC spawn pools unless NPC
  vampires are specifically wanted.
- Using the cloned race as the marker survives saves without a new schema.
  Changing a vampire's race can remove vampirism, and changing another
  character to a vampire clone makes them a vampire. Loading a save without
  Hemopepsia leaves the missing race to the game's normal fallback path.
- A cloned race is a new race id. Other data may still test for the original
  race id, so copying fields does not guarantee identical treatment by every
  base-game or third-party system. Modded organic races are still part of
  "available races", but each compatibility case should be covered separately
  after the base-game set works.

### 3. Blood in place of food

The existing hunger meter and starvation logic should stay. "Replace hunger
with blood" is read here as replacing food with blood as the way to refill
hunger, not as wiring the medical blood pool into the hunger display.

- The game already has a race-level food gate, used by automatic eating, food
  fetching and store-food paths. The planned adapter is a small race-aware
  patch around that gate so nobody wearing a vampire race can use food.
- That gate is not assumed to cover every route. Manual inventory use, being
  fed by a squadmate, and any other direct feeding path need explicit tests.
  Blocking food must not stop a vampire from losing hunger or starving.
- Player characters have no ordinary free-food floor in v0.58.0, so a player
  vampire should not silently hover at a nourished floor. Captivity and
  squadmate-care paths still deserve coverage.
- The display can remain the ordinary hunger bar. Feeding should raise its
  live value; the stomach-food buffer (`MedicalState.Fed`) must not be used as
  a substitute for the designed blood-to-hunger conversion.

### 4. The Feed action, chance, rate and limits

The revised wishlist now specifies the target classes, success rules, rate and
depletion point. The remaining implementation work is to make those rules
agree with the game's existing Kidnap and medical paths.

**Who sees Feed and how the attempt resolves**

- Only an organic target has a blood pool; skeletons and other non-organic
  life are excluded from both Feed targets and vampire clones.
- A living organic NPC: offer Feed when the target is a valid ordinary Pick Up
  target (down or asleep, not carried or imprisoned) and is neither friendly
  to nor in the player's faction. Friendly and player-faction characters are
  excluded even though the game lets the player pick them up freely. If the
  game would offer Kidnap for that target, use its kidnapping chance rather
  than rebuilding a formula from raw skills; a failed attempt follows the
  **"failed kidnapping" route**. If the game would offer only a plain Pick Up
  with no assassination skill roll, feeding succeeds unconditionally.
- A dead organic NPC: no Kidnap check. Feed is always successful.
- An animal: Feed is offered only when the animal is incapacitated (K.O.) or
  dead, and is always successful without a chance roll or Kidnap check. Use
  the game's actual incapacitated/K.O. condition, not merely any non-standing
  posture.
- Every case still requires the target's blood pool not to be depleted.
  Rechecking whether Kidnap is offered after feeding starts is not needed; the
  Pick Up/Kidnap distinction applies to offering and starting the action.

**Starting, moving and stopping**

- The right-click character menu has a documented extension point for adding
  rows. The menu verb enqueues a mod command; the system validates the actor
  and target, starts a walking-and-feeding task and keeps active feed state
  tied to that task. No world state is changed directly in the UI callback.
- `CharacterSnapshot.Hud` is a seat-only detail: it exists for selected or
  inspected characters but is null for a merely pointed right-click target.
  Do not use it as a requirement for the menu row. Use public snapshot data
  (`Body`, `Appearance.Race`, `Down`, `Asleep`, `Animal`, `CarriedBy`, `Prison`,
  faction and friendly data) for non-selected targets; when a Hud is available,
  its blood capacity/remaining blood is an additional guard. The live task
  validation remains authoritative for exact blood remaining.
- The Feed row shows its success chance in the native context-menu chance
  column. `UiMenuVerb` has no chance field, so the caption uses the menu's own
  tab separator and integer percentage format (`Feed\tNN`): the same encoding
  the game's Kidnap and Stealth KO captions use. A Kidnap-roll target reuses
  `CharacterSnapshot.KidnapChance` (the same value as the native Kidnap row);
  unconditional starts show 100. The actor is the selection's lead (last
  selected), whose snapshot computed that chance and whose feed performs the
  roll.
- A living target pushed across the lethal blood boundary by Feed is credited
  to that player feeder. `CharacterCold.DefeatedBy` is the game's effective
  killer field for non-killing-blow deaths: `CombatSystem.Died` reads it,
  applies the native `Killed` faction deed and squad memory, and marks a unique
  victim as player-killed. `CharacterDeath.Killer` is only the observer-event
  payload and is ignored by that built-in consumer, so both must be supplied.
  The system records a pending victim-to-feeder credit at the lethal drain,
  then a Harmony prefix on `DeathObservers.Report` sets `DefeatedBy` and the
  event's `Killer` before observers run. It requires a living target, the
  pending credit, a resolved player feeder, `BloodLoss`, no killer argument,
  and `DeathCharged == false`. Existing killing blows and corpse feeding are
  not credited. Pending entries are dropped on any other report, when blood is
  healed back above the boundary, or by an expiry limit.
- Feed starts at a proximity radius of 4.0 distance units (raised from 3.0;
  an active feed keeps its extra 1.0 tolerance). This keeps the PC beside the
  target instead of requiring near-overlap.
- **Feed follows Kenshi's one-shot versus permanent split.** Row 1000 is
  claimed with `AddJobType(Row, "Feed")`; `VampireFeedSystem` implements
  `IChooserOwner` and registers `ChooserRegistry.Jobs(Row, IJobSource)` for
  permanent jobs.
  - A plain right-click creates a hidden one-shot `OrderEntry` owned by
    `VampireFeedSystem` in `CharacterCold.SecondList`, not in `Jobs`. It is
    the engine's order-like second-list source, not shown by the jobs panel.
    `VampireFeedSystem` implements `IOrderOwner` and
    `IOrderSteps.Between`; `PlayerOrders.SecondCheck`/`StartSecond` starts it
    with `TaskSource.Job`, `Job = -1`, so `AiSystem.ActivityText` falls back
    from the invalid job index to the mod row's registered name **Feed**.
    The second-list entry and its one-shot intent are removed on Done,
    Stopped, target/actor invalidity or when a new order clears the second
    list. `TaskEnd.Replaced` keeps them so the order can restart if still
    present. `IOrderOwner.CanRun` yields while in combat, fleeing,
    imprisoned or gunning.
  - Shift+right-click (`UiMenuContext.Shift`) instead adds a `PermaJob` for
    row 1000 with the target at the end of the actor's `Jobs` list and turns
    Jobs on. `IJobSource.CanRun`/`Start`/`Stop` run it through the ordinary
    job pass with the actual job index. The mod never inserts or removes
    permanent Feed rows after that user action: completion, Stop, target
    death, or invalidity leave the visible row for the user to remove or
    reorder. Job-list insertion/removal is entirely user-driven.
  - Both routes carry `TaskSource.Job` through approach and feed. The
    transition from GoTo to Idle also updates `RunningTask.Task`; without it
    the job source saw `Runs == false` and restarted Feed every decision.
  - A permanent Feed row's character target is not kept by Meitou's mod-job
    save keys, so the mod stores `(actor lasting id, target lasting id,
    Kidnap-roll flag)` in its own `IModSaveData`; `IWorldReady` reattaches the
    target to the still-existing job row. A missing row is never recreated.
    One-shot second-list entries are intentionally transient.
- **Full-hunger healing:** while a living Hemopepsia vampire's actual Hunger
  is full (3.0 on the bar's 0-3 scale), its `BodyNumber.HealRate` is multiplied
  by 10 through the character-scoped modifier table
  (`hemopepsia.vampirism.full-hunger-heal`, `ModifierOp.Multiply`). The native
  `MedicalState.HealRate` reads that race value, so ordinary part healing,
  treatment recovery, stun recovery and blood recovery all receive the factor;
  it composes with the normal Healing rate setting and other modifiers. The
  factor is removed when Hunger drops below full, the vampire becomes dead or
  loses its vampire race, and is re-applied from the live Hunger value on load
  (derived state, no new save field). The bar stays capped and the target's
  blood drain is unchanged.
- The native `stop_movement` action (R by default) ends the running character
  task. Tie feeding to the task's `Start`/`End` lifecycle so this native stop
  ends the feed through the normal path. A manual one-shot's hidden second-list
  entry/intent is cleared; a user-owned permanent Feed row stays in the jobs
  list. Do not register a second default-R key action; R already belongs to
  the game action. Going down or losing the target ends the task the same way;
  task replacement keeps the source so Feed can resume.

**Rate, conversion and depletion**

- Let `C` be the target's vanilla blood capacity. Vanilla starts a full pool at
  `+C`; the wishlist's lethal boundary is the threshold at `-C`. That makes
  the usable pool span `2C`, not `C`. The normalized pool is therefore
  `(Blood + C) / (2C)`, with full at 1 and the lethal boundary at 0.
- **Slowed rate (2026-12-27):** the original design drained 5 percentage
  points of the normalized pool per second (20 seconds full-to-lethal). At the
  user's request that progression is halved: **2.5 percentage points per
  second**, so a full pool reaches the lethal threshold in about 40 seconds.
  In raw blood points the drain is `0.05 * C` per second (5 points/second at
  `C = 100`) before any ordinary medical changes. A partially drained target
  takes correspondingly less than 40 seconds.
- Fill the vampire's hunger bar at the same normalized rate: 1% of the target's
  pool restores 1% of the vampire's bar. With hunger on its 0-3 scale, 100%
  restoration is 3 hunger points, so the full-pool example is 0.075 hunger
  points per second over 40 seconds.
- **A full hunger bar does not stop feeding.** Cap the vampire's hunger at 100%
  (3 points). While the bar is full, the vampire's healing rate is multiplied
  by 10; below full it returns to normal. Keep draining the target at the same
  rate and under the same normal blood-loss rules until the vampire cancels
  with Stop or the target reaches the depleted threshold.
- **Depletion means the vanilla lethal threshold, not zero blood.** Zero is in
  the loss-of-consciousness region. Continue feeding a living target
  until it crosses the normal lethal threshold, then force-stop. For a target
  already dead, continue while its blood pool remains above the same depleted
  boundary, then force-stop. Do not stop at zero and do not invent a separate
  zero-blood boundary.
- The 40-second figure is the feed contribution from a full pool. Ordinary
  bleeding, healing or other medical processes may still run concurrently
  unless a later decision explicitly suspends them; an already-bleeding target
  may therefore reach the threshold sooner. The exact interaction needs a
  test and should not be hidden in the feed timer.

**Medical integration is the proof point**

Changing the blood property or using the script/debug blood setter alone does
not establish the full outcome. Vanilla needs to pass through unconsciousness,
the `BloodLoss` death report, notices, death observers and cleanup once, with
no double death and no orphaned feed state. A short spike must demonstrate
this path before the full task is built.

### 5. Crime, witnesses and aggression

The revised wishlist resolves the earlier policy question: feeding is criminal,
uses the **standard Assault route**, and witnessed feeding must be reported as
Assault for both living and dead target NPCs. There is no separate custom crime
code and no "all faction domains override". Use the game's existing Assault and
witness rules.

- Apply the standard `CrimeCode.Assault` pending state when feeding starts and
  keep it from lapsing while the act continues. The ordinary witness sweep then
  supplies the witnessed-assault response.
- Living targets can use the same combat-assault entry point as other hostile
  acts where its conditions fit. For dead organic targets the living combat
  helper will not fit by itself; set the same pending Assault through the crime
  system's standard pending-assault path and let the ordinary witness pass
  report it. The route stays "standard Assault", but the entry point may be
  lower-level for a corpse.
- The same criminal trigger belongs on every permitted feeding action,
  including the eligible animal targets. Treating an animal as an assault
  victim may need an explicit pending entry because the regular combat route
  was built around living people; the witness response should still be the
  game's normal Assault response.
- A pending crime is legal consequences, not a complete reaction. The victim's
  and witnesses' hostility or fleeing should come from the existing threat and
  witness systems. A silent legal flag alone would not make feeding feel like
  the aggressive act the wishlist describes.
- When the target is a permitted assault victim and the feeder had no pending
  crime, the feeding is non-criminal and the ordinary witness/crime reaction
  does not fire. For ambient feedback, at that feeding start the mod selects
  the nearest awake, free, non-player NPC (not the target) that actually sees
  the actor through the same `SightRay.Sees` test, including the stealth spot
  check for a sneaking actor. That witness says one randomly selected line
  from the user-editable `witness_phrases.txt` in the mod folder in an ambient
  speech bubble, with `OnlyWhenFree` set so existing dialogue is not
  interrupted. One witness remarks once per feeding start; the remark is
  display-only and changes no crime, relation or saved state.
- **Witness phrase file:** `mod/Hemopepsia/witness_phrases.txt` ships with five
  default lines (`Ugh. Disgusting.`, `Damn cannibals.`, `I'd rather starve.`,
  `What in the wastes is wrong with you?`, `Keep that corpse muncher away from
  me.`). Each line is one phrase; CRLF/LF line breaks are separators. Empty or
  whitespace-only lines are ignored and leading/trailing whitespace is
  trimmed, so the number of usable phrases can vary freely. The file is
  reread on each non-criminal feeding start, so edits apply without a
  restart. A missing or unreadable file uses the built-in five-line fallback;
  an existing empty file means witnesses say nothing.
- `Keep that corpse muncher away from me.` replaced the earlier
  "bloodsucker" line so witnesses react to cannibalistic feeding without
  implying they noticed the specific act of blood drinking.

## Sun exposure (added 2026-12-27)

A separate daytime hazard, unrelated to the original wishlist: the vampire
player's exposed body burns in sunlight like unprotected acid rain. The user
supplied the following decisions:

- **Scope:** only loaded, living, player-owned characters whose race is one of
  the `hemopepsia.vampire.` clone races. No NPC and no non-vampire player
  character receives the effect or damage. Do not copy acid-rain racial
  immunity, so a Hiver vampire burns too. Armor is ignored for now.
- **Exposure:** daytime (`world.Daytime`) plus direct sky exposure. Use the
  weather system's outdoor test and require `Shelter.None`, so roofs and
  enclosed structures protect without a geometry test of our own.
- **Damage:** call the vanilla `MedicalState.AcidRain(dt, protection,
  constants)` helper with the computed protection. This gives every eligible
  limb/body part the acid-rain touch-burn behaviour instead of inventing a
  separate health path. Apply the same DamageTaken time scale as the weather
  system and bracket the call with the environment health observers.
- **Status effect:** register `hemopepsia.sun_exposure`, name `Sun Exposure`,
  tone Bad, one stack with Refresh, tagged `derived` and `no-cure`. While
  exposed, refresh it with a short 0.01-game-hour duration; remove it when not
  exposed. The effect is the HUD/tooltip state; the tick system applies damage.
  It saves through the ordinary status-effect STATS fields, so no new
  persistence shape is needed.
- **Protection:** define `P` as acid-rain protection, where damage is multiplied
  by `1 - P`. Take the strongest applicable factor:
  - clouds: `0.40 * clamp(WeatherState.CloudDensity, 0, 1)`;
  - rain: `0.40` when the current weather state has `Rain > 0`;
  - Deadlands: `0.80` (a region table, matched case-insensitively).
  - No protection is `0`. The weather sample comes from the current frame's
    `WeatherState`; the region is cached per player from `RegionNameAt`, with
    the current weather region as fallback.

## Creation note (added 2026-12-27)

The user asked for one readable note in the player's inventory when vampire
character creation completes. Its title is `Tech Hunter's Notes: Hemopepsia` and
its readable text is the exact contents of
`Tech Hunter's Notes Hemopepsia.txt` in the repository root.

- **Item:** `hemopepsia.tech_hunters_notes`, copied in late data from a common
  shop-stocked Wanted note (`56685-Dialogue.mod`, WANTED: Ells) so it has the
  same 1×1 Letter-icon parchment, `item function` 13 (book), fields, and
  `[Book]` presentation. Other Wanted-note records with that function are
  fallbacks if the preferred template is absent. Its `description` is replaced
  with the note text, embedded from the root file at build time. It is not
  added to any vendor list.
- **Grant:** a Harmony prefix on `PlayerSystem.FinishInitialCreation` captures
  `PlayerFaction.InitialCreationMembers` before vanilla clears the field; its
  postfix, while `VampireCreation.Pending` is set for the explicit vampire
  start, creates one item through `Population.Items.Create` and calls
  `Inventory.Add` on the first initial member whose race is a Hemopepsia vampire
  clone. Save loads do not invoke this path, so existing saves do not receive
  a duplicate.
- No new saved state is needed: the granted note is an ordinary inventory item
  and the item definition comes from the mod's data.

## Vampirism skill (added 2026-12-27)

The user requested a custom **Vampirism** skill whose level is a direct
percentage bonus to attributes and selected skills, scaled by how well-fed the
vampire is and trained by successful feeding.

- **Registration and UI:** `AddSkill` registers
  `hemopepsia.vampirism` in `SkillColumn.Thievery`, `Start = 0`, with
  `Group = "Vampirism"` so it appears under its own group heading at the foot
  of the Thievery column. All characters have the skill at 0 unless trained.
  A pair of Harmony context patches wraps the faithful stats column builder and
  the Meitou stats window's skill-column renderer; a postfix on
  `ModSkills.Listed` removes the whole `Vampirism` group when the character
  being displayed is not a Hemopepsia vampire clone.
- **Fresh bonus breakdown:** before either stats window builds a mod-skill
  description, a prefix on `StatsWindow.AddModSkillDescription` (faithful) and
  `MeitouStatsWindow.TryResolveSelectedStat` (Meitou UI) calls
  `VampirismSystem.RefreshProfileAffects` with that profile's selected
  `CharacterSnapshot`. The shared `ModSkill.Affects` list is replaced with the
  11 affected stats, each as `<localized stat name> +X.XX%`. The percentage is
  recalculated on every call from the profile's current `ModSkills` level and
  `Body.Hunger` using the same `VampirismRules.BonusScale` formula as the live
  modifiers; it does not read the system's cached applied scale. Non-vampires
  and a missing profile get the original three generic lines.
- **Bonus targets:** Strength, Toughness, Dexterity, Perception; Melee Attack,
  Melee Defence, Dodge, Martial Arts; Stealth, Assassination, Athletics.
  Ranged skills and all other skills are excluded.
- **Bonus calculation:** every living Hemopepsia vampire (player or NPC) gets
  character-scoped `ModifierOp.Scale` terms under key
  `hemopepsia.vampirism`, one per target. The scale is
  `skillLevel / 100 × tierFactor`; full tier is 1 at Hunger 2.0 or more (HUD
  200+), half tier is 0.5 from 0.9 through less than 2.0 (HUD 90–199), and
  below 0.9 is zero. The official modifier table sums scale terms with racial
  and other effects, then applies its usual injury/hunger/etc. multipliers, so
  the bonus is cumulative rather than a replacement.
- **Status effect:** a single `hemopepsia.vampirism` effect, named
  `Vampirism`, is present on every living Hemopepsia vampire including at
  skill level 0 and at hunger below 90. It is a Good-tone display qualifier
  with no stat terms of its own; the dynamically calculated per-character
  Scale terms carry the actual tiered bonus. It is removed when the character
  is no longer a living vampire.
- **Progression:** the first successful feed-start after the Kidnap roll (or
  the unconditional start) on each new victim calls
  `ModSkill.Gain(stats, 0.2519f)`. That amount is calibrated against the
  normal cap-101 `CoreGain` curve so four gains from level 0 cross level 1
  (`0.25` alone stops just short). Any target type gives the same amount; the
  same feeder cannot earn XP from the same victim twice. The pair is kept as a
  lasting-id ledger in the mod's `IModSaveData` entry
  `hemopepsia.vampirism` (see `DATA_SCHEMA.md`), so reloading a save does not
  reset that progress. Failed rolls, approach cancellations and already
  credited victims give no gain.
- **Persistence:** skill level and status effects use the game's own saved
  fields. Character modifier sets are rebuilt on every loaded world from
  those fields and the current hunger tier. The reward ledger is the only new
  custom saved shape.

## Feeding animation (added 2026-12-27)

The user requested visual feedback for the feeding state. The `eat` clip was
tried first and triggered/stopped correctly, but its standing pose fits a
prisoner at pole height rather than a target on the ground. The current clip is
the base game's `medic` animation, the looping first-aid kneel; a bespoke
feeding animation is recorded below as a shelved future addition. The optional
floating progress bar was not added.

- During the feeding phase, `VampireFeedSystem.UpdateFeeding` sets the actor's
  `CharacterCold.ModClip` to `new ModClip("medic", world.Tick + 1)` on every
  tick while the feed is draining. `medic` is the base game's looping
  whole-body first-aid kneel used when treating a patient on the ground. It
  needs no new skeleton animation asset and may read as first aid as much as
  feeding, which is acceptable for the current placeholder.
- The forced clip starts with the first drain tick and loops while feeding
  continues; normal approach movement still uses its own animations.
- The active feed remembers the exact `ModClip` it applied. `Finish`,
  the native task-end handler and `RemoveWithoutEnding` clear that clip only if
  the actor still holds it; the short `until` also expires it naturally if a
  path stops running. A different mod's replacement clip is not cleared.
- `ModClip` affects the displayed pose only; it does not move the simulated
  character, change reach, or add save data. The actor's target stays at the
  normal feeding position, so the visual fit is left for in-game adjustment.

## Red eyes for vampire clones (added 2026-12-27)

The user asked for every vampire to have red eyes. RACE and HEAD records have
no eye-colour field: the eyes are painted in the head diffuse texture. Replacing
those textures directly would recolour every character sharing a base head, so
the implementation uses Meitou's per-character look extras instead.

- `VampireEyeTintRules` stores one normalized eye-atlas circle per shipped
  vampire-clone head texture (19 entries: human male/female variants, Shek
  male/female variants, and the three Hive heads). Positions differ by head:
  human and Shek circles cover the iris; Hive circles cover the dark eye island.
- `VampireEyeTintLook.Extras` is registered with `ModContext.AddLookExtras` in
  `HemopepsiaMod.Initialize`. It only answers for cloned vampire race IDs and
  resolves the head texture from `LookExtrasContext.Head`; unknown heads get no
  tint. It returns one pure-red `LookTint` with `LookArea.Head`, `Strength` 1,
  `Softness` 0.2 and `MaxLightness` 1.
- The tint is built into each character look (game world, editor previews and
  loaded saves), changes no save data and costs nothing per frame. It shares
  Meitou's four-tint-per-look budget with other mods.
- `LookTint` recolours while preserving brightness. The Hivers' black eye atlas
  therefore becomes dark red rather than bright red; a brighter/emissive eye
  would need a character-surface shader hook or replacement textures.

Verification so far: clean build, **66/66 tests**, extracted-archive headless
mod-check PASS. An offscreen game session spawned temporary clone-race
characters and visibly confirmed red eyes on Greenlander, Scorchlander, Hive
Worker Drone and Hive Soldier Drone Vampires. Shek and Hive Prince have table
entries but did not get a clean front-facing screenshot in that smoke session.

## Potential future additions (not implemented)

- **Bespoke feeding animation:** a custom kneeling bite/drink pose that clearly
  reads as vampiric feeding from a downed target. Shelved on 2026-12-27 after
  choosing the existing `medic` loop for now. It would require authoring an
  animation-only Ogre skeleton clip, an `ANIMATION_FILE` record linked to the
  applicable races, and skeleton/rig compatibility checks. The native
  pick-up/carry/drop sequence was investigated as an alternative but is not
  planned now.

## Cross-cutting constraints

- **API level:** the scaffolding manifest originally declared API 3. The
  Phase 0 spike build now uses later hooks (including `IModDataPhase`,
  `AddConsoleCommand` and `ITaskOwner`), so the manifest declares API 11 to
  match the v0.58.0 runtime. Keep the declaration aligned with the surface
  actually used.
- **Public surface versus runtime internals:** documented mod hooks are the
  first choice. Cloning/filtering, the native title dialog and some medical
  integration reach members beyond the documented mod extension surface
  (publicized runtime internals). Keep those behind narrow adapters and treat
  them as pinned to 0.58.x, not as a stable public contract.
- **Persistence:** with the race id as the marker, no new persisted shape is
  planned, so no `DATA_SCHEMA.md` bump is expected for this design. Active
  feeding is transient. If a future decision adds per-character vampire
  history, a schema and its migration behaviour are required.
- **Determinism:** rule calculations and active feed transitions belong in
  deterministic, testable code. No wall-clock, random or shared mutable test
  state. `Hemopepsia.Core` must stay free of `Meitou.*`; the Meitou types stay
  in the adapter.
- **Multiplayer:** not specified by the wishlist. It should be out of scope
  for the first implementation and revisited only with a deliberate command,
  authority and replication design.
- **Verification:** `mod-check` proves loading/declaration only. The new-game
  prompt in both UI modes, right-click row, cancellation, food lockout, skin
  tone lock (including reset/randomise/import and race or gender switches),
  clone absence outside explicit vampire creation, continued draining at full
  hunger, the 40-second drain, blood thresholds, death event and witness
  reaction need in-game checks, plus save/reload and mod-removal tests.

## Proposed implementation order

### Phase 0 — De-risking spikes (passed headlessly, 2026-12-26)

1. **Race clone: passed.** The late data pass added
   `hemo-spike-greenlander-vampire` ("Greenlander Vampire"), copied from
   `17-gamedata.quack`, and appended it to the original's race group. The
   live merged database grew by one record, the original remained present,
   and the actual creation editor returned the clone among its playable
   races. A player spawned with that race saved and, after loading the save in
   a fresh process, still reported `race=Greenlander Vampire` and
   `loadoutRace=Greenlander Vampire`.
2. **Feeding task: passed.** An owned task row (1000) lowered a full, K.O.
   target's vanilla blood from `79.6979` to `0.2714` over 301 ticks and to
   `-79.9415` over 606 ticks, ending at the lethal boundary. The game reported
   exactly one `BloodLoss` death, with no killer (before D29's credit hook),
   on the next tick. The native Stop command ended the same task with reason
   `Stopped`; after 65 further
   ticks the target's blood was still `64.0764`.
3. **Start prompt: passed in both UI modes.** In both `--ui faithful` and
   `--ui meitou`, clicking the title's New Game opened the shared message
   screen with the YES/NO buttons. NO returned to the title with no pending
   flag; YES opened scenario selection with the pending flag set. Clicking
   Begin reached the character editor and the probe observed both the pending
   flag and the cloned race in the editor's race list in both modes.

The spikes are deliberately narrow: the clone is one base race, the feed
spike assumes the target starts at full blood and bypasses the Kidnap/target
selection paths, and the prompt only carries an unconsumed probe flag. The
production classes now replace those probe names and scaffolding with the
general rules, creation-state lifecycle, filtering, skin-tone lock, menu row
and crime path described below. In-game verification outside the earlier
narrow probe runs is still pending.

### Phase 1 — Data and rules (implemented, unit-tested)

Add the clone-generation design, stable id/name rules, race-group membership,
skin-tone limit lookup and the pure eligibility/rate/conversion rules in Core.

### Phase 2 — Creation flow (implemented in code, in-game check pending)

Add the chosen vampire-start prompt, pending-start state, creation allowlist,
skin-tone lock and clean reset/cancel behaviour. Verify all eligible starting
humans become vampire races at the brightest allowed tone while starting
animals are not converted, and verify clones appear in no non-vampire race
picker.

### Phase 3 — Hunger replacement (implemented in code, in-game check pending)

Gate food for vampire races and verify every eating/care path while retaining
normal hunger drain and starvation.

### Phase 4 — Feed task (implemented in code, in-game check pending)

Add the menu row, command and task, walk-to-target, the per-target-class
chance/success rule and failed-kidnap route, the 40-second drain and equal
hunger conversion, continued draining at a full hunger bar, target validation,
all stop conditions and the normal R/Stop path.

### Phase 5 — Crime and reactions (implemented in code, in-game check pending)

Set/refresh the standard Assault for permitted feed actions, connect target and
witness reactions, and verify witness reporting for both living and dead
targets.

### Phase 6 — Hardening (in-game verification and bugfixing pending)

Cover base and modded organic races, mixed selections, saves, removed mods,
determinism, live play, both UI modes and the confirmed product details below.

## Confirmed product details

1. **Clone visibility:** offer vampire clones only for explicit vampire
   creation. They are excluded from ordinary creation, surgeon, recruit and
   every other race picker.
2. **Feeding at a full hunger bar:** allow feeding to continue. A full vampire
   can still drain a target; the hunger bar stays at 100% and the vampire's
   healing rate is multiplied by 10 while full, and the target's normal
   blood-loss logic applies unchanged.
3. **Pick Up eligibility (2026-12-27):** any non-friendly, non-player-faction
   living NPC that can be picked up while down or asleep can be fed from.
   Kidnap-offered targets keep the assassination roll and failed-kidnap route;
   plain Pick Up targets need no roll. Dead organic targets keep their existing
   unconditional availability, and friendly/player-faction characters are
   excluded.
4. **Sun exposure (2026-12-27):** only player-owned Hemopepsia vampires burn
   in direct daytime sunlight, using vanilla acid-rain part damage with no
   race immunity or armor. Reduce that damage by the strongest of cloud cover
   (`0.40 × cloud density`), rain (`0.40`), and the Deadlands (`0.80`), with
   no additive stacking. This is a separate addition, not retroactive vampire
   wishlist functionality.
5. **Creation note (2026-12-27):** a completed explicit vampire start gives
   one `Tech Hunter's Notes: Hemopepsia` note to the first initial player
   vampire's inventory. Its readable text is the repository's
   `Tech Hunter's Notes Hemopepsia.txt`; it uses the common Wanted-note item
   properties.
6. **Vampirism (2026-12-27):** the custom Vampirism skill sits in the
   Thievery column under its own Vampirism group and is hidden for
   non-vampires. Its level adds a percentage scale to all four attributes, the
   four Combat-group skills, and Stealth, Assassination and Athletics; Ranged
   skills are excluded. The bonus is full at Hunger 200+, half at 90–199, and
   none below 90, applies to NPC Hemopepsia vampires too, and is cumulative
   through the normal modifier table. The single tiered Vampirism status
   effect is shown on vampires even at level 0. One new victim gives the same
   game-curve gain, calibrated so four fresh level-0 victims reach level 1;
   repeated feeding on the same victim by the same feeder gives no further XP.
7. **Feeding animation (2026-12-27):** play the existing looping first-aid
   kneel (`medic`) on the feeding actor during the feeding phase, with no
   floating progress bar. The target's Blood bar and the actor's Hunger bar
   remain the numeric feedback. A bespoke feeding animation is a shelved
   future addition.
8. **Feeding speed (2026-12-27):** halve the progression speed relative to
   the original 20-second full-to-lethal design: both blood loss and the
   equivalent normalized hunger fill now take 40 seconds from a full pool.

The revised wishlist and these clarifications settle the earlier questions
about UI scope, clone visibility, feed rate, unit conversion, depletion,
full-hunger continuation, animal/dead handling, failed attempts and the
criminal route. The later pickup-eligibility clarification above is also
settled, as are sun exposure, the creation note and Vampirism. No product
questions remain open. The `medic` feeding-animation placeholder is implemented
and awaiting in-game visual confirmation; the bespoke animation is shelved.
