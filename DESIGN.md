# Hemopepsia — Design and Feasibility Notes

> **Status:** phases 1–6 and the 2026-12-27 sun-exposure, creation-note,
> Vampirism-skill, feeding-animation and red-eye features are implemented in
> code.
> Initial in-game feeding/Assault testing passed; bugfixing continues.
> **Requirements:** `Hemo Wishlist.txt`.
> **Basis:** the pinned Meitou v0.64.0 documentation and inspection of the
> installed v0.64.0 runtime assemblies, with the earlier v0.51.0, v0.53.0, v0.56.0, v0.58.0, v0.60.0, v0.61.0 and v0.62.0
> research revalidated for the upgrade. This is static investigation plus the noted
> headless checks, not a full in-game proof of behaviour.
> **Next roadmap (updated by 0.3.2, D49):** item 1, automatic feeding, and
> item 3, in-place Turning, are implemented. Turn is now an in-bed walk-up
> feeding ritual with the shared Feed animation and gradual 20-second Hunger
> plus Blood drain. Feed/Turn active range is 10 units; organic hostile
> owned-cage prisoners are blood bags; turned uniques keep a dead unique-ledger entry. The
> new-character clone route is discarded. The multi-NPC readiness
> notes remain as guidance for ongoing verification. **D47:** all vampire
> clone races gain Gas weather immunity (and therefore need no air; Meitou
> 0.60 has no separate breath meter); vampire Hunger now gains 1 HUD point per
> absolute blood point consumed; the HUD State text shows live Sun Exposure
> and hunger-tiered Vampirism percentages instead of their timer/description.
> **D48:** friendly characters, player-owned characters and non-organic
> characters (skeletons/machines) are top-priority exclusions from every Feed
> target path, including owned-cage blood bags.
> **D49 / Meitou 0.61.0 (pin superseded by D50):** the mod targeted Meitou 0.61.0/API 11. Feeding
> drains at a fixed 5 blood points per second regardless of target capacity
> (the rate a 100-pool target already used); automatic feeding ranks viable
> targets by remaining blood down to the lethal boundary, including blood bags.
> **D50 / Meitou 0.62.0 (pin superseded by D51):** adopted Meitou 0.62.0/API 11, rebuilds unchanged
> with no compatibility code changes; mod version remains 0.3.2.
> **D51 / Meitou 0.64.0 + Round 4:** adopted Meitou 0.64.0/API 11 and
> version 0.3.3. Shift+Feed now assigns the permanent job to every eligible
> selected vampire (non-vampires excluded). A permanent Feed job runs only
> while any body part is below 100%, or HUD Hunger is below 250.
> Full-Hunger healing is `20 + (Vampirism skill / 3)` and refreshes when skill
> or Hunger changes.
> **D53 / 0.3.5:** removed the vampire's own Blood-below-100% condition from
> permanent job-list feeding; only body-part health and Hunger below 250 remain.
> **Death-cause note (implemented 0.1.4, D37):** see "Lethal-feed death
> cause: native enum versus a custom 'Fatal vampire bite'" below. The game's
> `DeathCause` is a closed enum; the implemented overlay keeps the native
> `BloodLoss` value and presents validated drain kills with the mod's label.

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
clean build, **91/91 unit tests**, and a headless `meitou-tools mod-check` on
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
    reorder. Job-list insertion/removal is entirely user-driven. With several
    selected characters, Shift+Feed appends the job to every selected
    eligible player-owned Hemopepsia vampire; non-vampires and other invalid
    selected characters are skipped. `CanFeed` is re-evaluated per actor.
  - A permanent Feed job runs only while its vampire needs it: **any body part
    is below 100% health, or its HUD Hunger is below 250** (internal 2.5).
    The vampire's own Blood level is not a permanent-feed trigger (removed in
    0.3.5). It starts when any condition is true and
    stops with `no-longer-needs-feed` once all are false; the visible row stays
    for the user. Manual one-shot and automatic feeding are not gated by this
    condition.
  - Both routes carry `TaskSource.Job` through approach and feed. The
    transition from GoTo to Idle also updates `RunningTask.Task`; without it
    the job source saw `Runs == false` and restarted Feed every decision.
  - A permanent Feed row's character target is not kept by Meitou's mod-job
    save keys, so the mod stores `(actor lasting id, target lasting id,
    Kidnap-roll flag)` in its own `IModSaveData`; `IWorldReady` reattaches the
    target to the still-existing job row. A missing row is never recreated.
    One-shot second-list entries are intentionally transient.
  - A permanent row whose saved target no longer resolves (or whose resolved
    target is no longer feedable) is **retargeted** instead of becoming an
    inert row: `FeedJobCanRun` calls the same highest-blood-pool auto target
    chooser (within 100 units, legal/owned-cage targets included), rewrites the
    row's Character target and replaces its intent (Kidnap roll false for the
    safe auto-allowed replacement). Existing job rows are still never removed
    by the mod. This was added in 0.3.4 after the reported quicksave showed 13
    permanent Feed rows whose shared target had disappeared between
    autosaves: restoration resolved all 13 actors but zero targets/intents.
    After the fix those rows rebounded to an available prisoner and began
    feeding.
- **Full-hunger healing:** while a living Hemopepsia vampire's actual Hunger
  is full (3.0 on the bar's 0-3 scale), its `BodyNumber.HealRate` is multiplied
  by **`20 + (Vampirism skill / 3)`** through the character-scoped modifier table
  (`hemopepsia.vampirism.full-hunger-heal`, `ModifierOp.Multiply`). The native
  `MedicalState.HealRate` reads that race value, so ordinary part healing,
  treatment recovery, stun recovery and blood recovery all receive the factor;
  it composes with the normal Healing rate setting and other modifiers. The
  factor is 20 at skill 0, 30 at skill 30, and 53.333 at skill 100. It is
  refreshed when the Vampirism skill or Hunger changes, removed when Hunger
  drops below full, the vampire becomes dead or loses its vampire race, and
  re-applied from the live values on load (derived state, no new save field).
  The bar stays capped and the target's blood drain is unchanged.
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
- **Fixed absolute rate (0.3.2, D49):** the drain is a hard **5 blood points
  per second** for every target, regardless of `C`. This is the rate the former
  scaled rule gave a 100-pool target (`0.05 * 100`); the scaling multiplier is
  removed. A full-to-lethal pool spans `2C`, so a 100-pool target takes about
  40 seconds, a 50-pool target 20 seconds and a 250-pool target 100 seconds
  before ordinary medical changes.
- **Absolute conversion (0.3.0, D47):** each consumed target-blood point
  restores one HUD hunger point; internal Hunger is HUD/100, so one blood
  point adds 0.01 internal Hunger (`AddHungerForBlood`). With the fixed rate,
  every target gives the same Hunger per second while blood remains; a larger
  blood pool lasts longer and therefore restores more Hunger over its full
  drain, still capped at the full 3.0 internal/300 HUD bar.
- **A full hunger bar does not stop feeding.** Cap the vampire's hunger at 100%
  (3 points). While the bar is full, the vampire's healing rate is multiplied
  by `20 + (Vampirism skill / 3)`; below full it returns to normal. Keep draining the target at the same
  rate and under the same normal blood-loss rules until the vampire cancels
  with Stop or the target reaches the depleted threshold.
- **Depletion means the vanilla lethal threshold, not zero blood.** Zero is in
  the loss-of-consciousness region. Continue feeding a living target
  until it crosses the normal lethal threshold, then force-stop. For a target
  already dead, continue while its blood pool remains above the same depleted
  boundary, then force-stop. Do not stop at zero and do not invent a separate
  zero-blood boundary.
- The 40-second figure is the feed contribution from a full 100-blood-pool
  reference target (other `C` scale as `2C / 5` seconds). Ordinary bleeding,
  healing or other medical processes may still run concurrently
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
  persistence shape is needed. Since 0.3.0 the HUD State postfix shows the
  effective sunburn percentage `(1 - P) * 100` (for example `Sun Exposure 96%`)
  and replaces the countdown text with that percentage; it is kept in a
  per-character runtime cache.
- **Protection:** define `P` as acid-rain protection, where damage is multiplied
  by `1 - P`. Take the strongest applicable factor:
  - clouds: `0.40 * clamp(WeatherState.CloudDensity, 0, 1)`;
  - rain: `0.40` when the current weather state has `Rain > 0`;
  - Deadlands: `0.80` (a region table, matched case-insensitively).
  - No protection is `0`. The region is cached per player from
    `RegionNameAt`; since 0.1.6 each character's cloud/rain values come from
    `world.Weather.Regions` (the region's current `WeatherId` + `Strength`)
    resolved through the loaded `WeatherData` — cloud density is the
    weather's density target and rain is `RainIntensity * Strength`. The
    frame/camera `WeatherState` remains only a fallback when a region cannot
    be matched, so vampires in different weather regions are independent.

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
  is no longer a living vampire. Since 0.3.0 its HUD State text is
  `Vampirism 100%/50%/0%` from the current Hunger tier and its old paragraph
  description is removed.
- **Progression:** the first successful feed-start after the Kidnap roll (or
  the unconditional start) on each new victim calls
  `ModSkill.Gain(stats, 0.336f)`. That amount is calibrated against the
  normal cap-101 `CoreGain` curve so three gains from level 0 cross level 1
  (two stay below). Any target type gives the same amount; the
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

## Next large implementation roadmap — autonomous feeding, multiple NPCs and Turning (planning only)

> **Status: planning only, 2026-12-30.** No production code, manifest, version
> or archive was changed for this section. The runtime facts below were checked
> against the pinned Meitou 0.58.0 docs and assemblies; the engine calls are
> leads for spikes, not yet proven end-to-end.

### Verdict at a glance

| Feature | Feasibility | Recommended route | Main risk |
| --- | --- | --- | --- |
| Automatic feeding for inactive vampires | Feasible, medium | Reuse the hidden second-list one-shot order already built for manual Feed; add an automatic origin and a scanner | Deciding precedence against orders/jobs and handling failed walks without loops |
| Multiple player-owned vampire NPCs | Mostly already supported; low risk | Treat `IsPlayer` as player-faction membership, not "the one PC"; add per-seat ownership and multi-actor tests | Selection and ownership assumptions in UI and command paths |
| Turn dead NPC - menu, skill gate, hunger cost, race change | Implemented in 0.1.7 (D40); dead player-owned targets restored in 0.1.8 (D41) | Right-click Turn with serial revalidation; same runtime character; strict Strength/Vampirism and Hunger checks | Correct strength/skill comparison and exact Hunger units (now covered by Core rules and live probes) |
| "Create an identical new character, despawn the dead one" | **Discarded by user** | Do not implement, do not keep as a fallback or future spike | No atomic clone-character API; identity/lifecycle side effects |
| Player-built coffin/grave as a requirement | Implemented bed gate; custom art remains optional | A completed player-owned bed within 30 units of the corpse is the v1 bier; a custom buildable is optional content work only | A new buildable needs a building record, recipe/build-menu hooks and model/icon art |

### Shared facts and rules for the next work

- **Hunger units.** `MedicalState.Hunger` is 0..3 internally; the HUD shows
  `(int)(Hunger * 100)`. "Below 220" therefore means `Hunger < 2.2f`, "full"
  means `>= 3.0f` (`VampireFeedingRules.MaxHunger`), and a 50-point cost is
  `0.5f`. `VampirismRules.FullHunger = 2.0f` is the *skill-bonus* tier and must
  not be reused as the automatic-feed threshold.
- **What "player-owned" means in Meitou.** `CharacterCold.IsPlayer` means "of
  a human/player faction", not "the selected hero" (v0.58 `simulation.md`,
  "Who the player is"). In a normal game it is true for every player-owned
  recruit, so the existing `.IsPlayer` gates in Feed validation, Vampirism XP,
  drain-kill credit, sun exposure and healing already include player-owned
  NPCs. In multiplayer it includes every human faction, so ownership work must
  use the seat/faction (`world.Players.SeatFor`, `PlayerState.Owns`) instead
  of treating `IsPlayer` as "mine".
- **What "active" means.** `world.Players.Selects(characterId)` is the
  simulation-side "is this character selected by any seat" query; `PlayerState`
  also exposes `Selection` per seat. In single-player the negative of
  `Selects` matches "not the active character". Automation must be checked
  against the current selection each slow tick; do not hard-code the UI's
  "last selected is lead" rule (that rule belongs to right-click actions).
- **No automatic permanent jobs.** The user's rule from D33 stands: only
  Shift+right-click may add a permanent Feed row, and the user removes it.
  Automatic feeding must not add a `PermaJob`; the existing hidden
  `OrderEntry` in `CharacterCold.SecondList` is the natural carrier. It is not
  shown in the jobs panel.
- **Phases and state.** UI menu sources read snapshots on the host thread and
  must stay cheap/read-only. All validation that mutates the world, target
  selection, spawning, race changes and Hunger spending happen in a serial
  system phase (`Inputs`/command handling or the slow world). Anything that
  survives a save needs an explicit `IModSaveData`/hashed state; transient
  automatic orders can be reevaluated after a load.

### 1. Automatic feeding for inactive vampires

> **Implemented in 0.1.5 (D38)** with the user's additions: automatic targets
> must pass the vanilla no-crime looting predicate
> `!CrimeSystem.IsLootTheft(world, actor, target)`, and automatic feeding does
> not start or continue while `Orders.Holding(actor)` is true. Live 0.58.0
> verification is recorded in D38.
> **0.1.6 (D39) multi-feeder fix:** when a legal target is nudged just outside
> the feed reach while another vampire is feeding nearby, an automatic feed
> now returns to `Approaching` and re-walks to the displaced target instead of
> abandoning it with `target-out-of-reach`. Manual feeds still end on reach
> loss. The GoTo retry guard now only suppresses a re-walk while the running
> Row-1000 task is actually `GoTo`; the old Row-only check treated the
> feeding-phase `Idle` as walking and could never re-approach.

**Assessment: feasible and comparatively small, because the hard task routing
already exists.** D33's manual one-shot path starts a hidden
`OrderEntry(Row, this)` in `SecondList`, drives it through
`IOrderOwner`/`IOrderSteps`, and shows `Activity = Feed`. The automatic
version should create the same kind of entry itself instead of waiting for a
right-click.

#### Proposed controller loop

1. Run a bounded scanner in `SlowWorld` (for example every 15 ticks). For each
   loaded player-side actor that is a living, feed-capable vampire:
   skip if `world.Players.Selects(id)`, `Orders.Holding(actor)`, already
   feeding (active or queued), a real order is queued, the second-list is not
   empty, in combat, fleeing, imprisoned, gunned, carried,
   dead/unconscious, or holding a permanent Feed row; skip while a real
   player order is queued (`cold.OrderQueue` non-empty).
2. If `actor.Medical.Hunger >= 2.2f`, do nothing. The start threshold is
   deliberately below full: once feeding starts it continues until full or
   depletion. There is hysteresis (2.2 start, 3.0 stop), so it cannot thrash at
   the boundary.
3. Search loaded candidates within a configurable vicinity radius. There is no
   engine definition of "vicinity"; a proposed default is **100 world units**
   (horizontal XZ), with the constant and the radius in Core. Use the existing
   `VampireFeedPolicy.IsEligibleTarget` / `VampireFeedSystem.IsEligibleTarget`
   rules (organic, not friendly/player, blood remaining, valid dead/down/asleep
   state), plus the no-crime condition `!CrimeSystem.IsLootTheft(world, actor,
   target)` and an automatic-only reservation check so two vampires cannot
   claim the same victim. Rank every viable candidate, blood bags included, by
   its remaining blood pool `Blood + C` (the blood available down to the lethal
   boundary): choose the highest. Break equal-pool ties by nearest squared
   horizontal distance, then lower character slot, deterministically. Do not require line of sight
   for v1. A walk failure must not immediately re-pick the same target in a
   tight loop.
4. Reserve the target, create an automatic one-shot (`OrderEntry` in
   `SecondList`) and request a decision. Do not touch `Jobs`, do not add a
   `PermaJob`, and do not use `StartFeedCommand` from an automatic path.
   This means the feed competes as an order-like second-list source, not as a
   visible job; `AiSystem.ActivityText` still shows `Feed` through the
   existing row-name fallback.
5. Existing `IOrderOwner.CanRun` yields while in combat/fleeing/imprisoned/
   gunning; `PruneFeedIntents` already removes an order when its entry is
   cleared, target/actor is invalid, or a new order clears `SecondList`.
   Add: **if the actor becomes selected while its active feed is automatic,
   cancel that automatic order and feed** so the player gets immediate control.
   A user-issued order replaces the hidden entry; automation waits until the
   real order queue is empty before trying again.
6. During `UpdateFeeding`, after `VampireFeedingRules.AddHunger`:
   if this feed is automatic and `IsFullHunger(actorMedical.Hunger)`, finish
   with a dedicated reason ("hunger-full") **before** the normal depletion
   check. Manual feeds keep their current "continue at full hunger" behaviour.
   If the target depletes first, the existing `depleted` finish applies.
   Cleanup releases the target claim and the hidden entry/intent.

#### State and integration changes this implies

- One-shots carry an `Automatic` bit on `OneShotFeed`; `Started` copies it to
  `ActiveFeed`. The TaskRequest's `Detail` remains the Kidnap-roll flag, and
  auto orders pass `needsKidnapRoll: false` (the legal-loot target is fed
  without a Kidnap attempt/roll).
- There is no extra claim map: each scan derives `claimedTargets` from the
  current `_active` targets, `_oneShots` targets and permanent `_jobIntents`
  targets. Adding an automatic order immediately adds its target to that
  scan's claimed set. Manual one-shots and permanent jobs win because the
  scanner skips an actor with either.
- Per-actor throttle: the scanner runs every 15 ticks, and a non-exhaustion
  automatic finish imposes a 300-tick actor retry cooldown (runtime-only, no
  blacklist map). A dead-end target therefore cannot respawn an order every
  scan. After a save/load, reevaluate from Hunger and the current world.
- An "auto target" is otherwise the same legal target definition as
  right-click Feed: dead organic NPCs, living Down/asleep pick-ups, and
  valid animals are currently legal. If the user wants only living unconscious
  victims, add that as an explicit automatic-only filter; do not silently
  change manual Feed eligibility.
- Automatic feeding is consequence-free by design: candidates must pass
  `CrimeSystem.IsLootTheft(...) == false`, and the automatic path skips every
  `MarkAssault` call (start and per-tick). Manual one-shots and permanent jobs
  keep their existing Assault/witness behaviour. Witness remarks still run
  for the legal automatic feed. `IsLootTheft` is also rechecked each feeding
  tick and in order pruning; if the target ceases to qualify, the automatic
  feed finishes/cancels rather than entering a crime path.
- Debug/status additions for verification: `autoActive`, `autoOneShots`,
  `autoQueued`, `autoStarted`, `autoFullStops`, `autoRetry`, and a short
  `autoLast` transition line (including `pending=False` at start/finish).
  `hemo-debug-hunger <0..3>` sets the first selected character's Hunger for
  verification; `hemo-debug-status` also reports `selected.orders`.

#### Acceptance tests

- One selected active vampire and two inactive player-faction vampires with
  different Hunger: only the inactive ones start; selecting one cancels its
  automatic feed.
- Hunger 2.21 does nothing; 2.19 starts; after starting, feeding stops at 3.0
  with a still-living partially drained target; a depleted target also stops
  and cleans up. Manual feed still continues at full Hunger.
- Two automatic vampires near one victim: one claims it; the other chooses a
  different legal or no target. Removing a claim lets it retry.
- No row-1000 `PermaJob` is added/removed by the automatic path; automatic
  intent/claim counts return to zero after completion/cancel.
- A right-click move order clears the automatic order and automation does not
  fight the player's order queue. Combat/flee/carry/knockout also yield.
- Invalid target, unreachable target, target unload/death and save/reload:
  no stale active task, no repeated order churn, and automatic behavior
  resumes from the reloaded Hunger without requiring new saved state.
- Multi-target/crime check: a closer illegal-loot civilian must be skipped
  while a farther legal-loot target is fed with `pending=False` and no
  Assault pending; manual feeding keeps its existing crime path.

**0.1.5 verification so far:** live 0.58.0 probe at the original base:
`Orders.Holding` on for 60 ticks left `autoQueued=0`, `autoStarted=0` despite
Hunger 2.0 and two nearby targets; releasing Hold and leaving the actor
unselected queued exactly one automatic order on the farther **Goat** (393)
and skipped the nearer illegal **Holy Citizen** (392). The auto feed began
with `pending=False`, drove Goat's Blood from 80.0012 to ~27.8, hit
`autoFullStops=1` at `hunger-full` before depletion, and cleaned up
`autoActive=0`, `autoOneShots=0`. Unit tests are 91/91.

**0.1.6 multi-vampire verification:** two player-faction vampires spawned
near the original base were both put at Hunger 2.0, held until the spawned
characters' medical treatment settled, then released and unselected together.
The scanner queued and started both (`autoQueued=2`, `autoStarted=2`); the
first run ended one feed at tick 176 with `target-out-of-reach`. After the
re-approach fix, the same two-vampire probe ended with `autoFullStops=2`,
`autoActive=0`, `autoOneShots=0`, both at `why=hunger-full` (the duplicate
feed start after re-approach correctly did not grant duplicate Vampirism XP).
The exact two-feeder same-victim credit and mid-feed Hold/save-load cases
remain to be separately exercised, but the simultaneous-feeding regression
is fixed.

### 2. Priming the vampire systems for multiple player-owned NPCs

**Assessment: largely ready; this is a test/refactor milestone, not a new
simulation feature.** `VampireFeedSystem` already keeps per-actor active
feeds, per-actor one-shot orders, per-actor/per-target permanent intents,
pending kill credits keyed by victim, and its sidecar records actor and
target `LastingId`s. `VampirismSystem`'s skill/XP accounting, the sun system,
full-hunger healing and witness remarks already execute per character; the
`.IsPlayer` gates include player-faction NPCs as explained above.

The main audit points:

- Do not use `IsPlayer` as a synonym for "the active hero". Keep the raw
  predicate where "player-side human faction" is intended, and add clearly
  named helpers for ownership/selection:
  `IsPlayerOwned(world, slot)` (seat/faction ownership; in single-player this
  agrees with `IsPlayer`) and `IsSelected(world, id)` (`world.Players.Selects`).
- Right-click actions are intentionally based on the selection lead. For Turn
  and any new action, define which selected actor is the caster (simplest:
  exactly one eligible living player-side vampire) rather than assuming seat
  zero or one global PC. Feed/Turn command validation should carry/verify the
  actor's faction/seat.
- Run down the few player-specific checks: Feed command validation
  (`VampireFeedSystem.QueueFeedJob`), drain-credit and Vampirism award gates,
  `VampireUiExtension` lead selection, witness remarks, sun/heal systems. The
  expected result is no behaviour change in single-player, only added tests
  and explicit multi-seat ownership.
- Add fixtures with at least three same-faction vampire characters and two
  targets: simultaneous feeding, independent Hunger/Blood/Hunger-growth,
  XP/ledger attribution to the correct feeder, no cross-actor cooldown or
  claim leaks, and save/load of multiple permanent Feed intents.
- Verify that `SpawnIntoPlayerSquad`-created / recruited vampire NPCs get the
  Vampirism skill, the skill's stat modifiers, red-eye look and feed UI just
  as the starting PC does. (`IsPlayer` already covers them; this is a test,
  not an assumption.)

This is the foundation for the automation layer: automatic feeding should be
just another per-character intent while all existing player-command rules
keep working for any player-owned actor.

### 3. Turning dead NPCs into vampires

> **Implemented in 0.1.7 (D40):** the same runtime character is converted in
> place (race, revival, squad join), with strict race/Strength/Vampirism/Hunger
> checks. The new-character copy route is **discarded** by user decision; no
> follow-up implementation is planned. **0.1.8 (D41)** lifts the `IsPlayer`
> target exclusion: dead
> player-owned, same-faction NPCs can now be turned and are restored into the
> caster's active squad. **0.1.9 (D42)** corrects the playtest proximity
> gates. **0.1.10 (D43)** supersedes the old bed-area rule: both feeding and
> turning use a 10-unit active range; the dead target must be inside a bed
> (any bed the game permits, no player-ownership check); a valid Turn makes
> the PC walk to the target, share Feed's animation, and drain the existing
> 0.5 Hunger plus 20 Blood gradually over 20 normal-speed seconds. Interruption
> before completion forfeits the already-drained resources and does not turn the target.

**Assessment: implemented in place.** The target character stays the same
runtime character, so its name, stats, skills, parts, inventory, equipment and
history are not reconstructed. The mod changes its race to the matching
vampire clone and brings it back alive. No spawn-and-despawn character copy is
used or planned.

#### Implemented v1: in-place Turn (no spawn-copy)

The target character stays the same runtime character, so its name, stats,
skills, parts, inventory, equipment and history are not reconstructed. The
mod changes its race to the matching vampire clone and brings it back alive.

1. **UI.** Register a right-click "Turn" row with
   `AddCharacterMenuVerbs`. Show it only for a dead, non-vampire organic target
   when exactly one selected living player-side vampire is a plausible caster
   (or grey it with a reason). The menu source reads only snapshots; it must
   not inspect/mutate the world. A skill/Hunger/furniture check shown in the
   menu is a convenience; the serial command revalidates everything.
2. **Eligibility (serial).** Target: `Medical.Dead`, organic non-animal NPC
   with a matching clone race, not already vampire, not decapitated or carried,
   and **inside a bed** (`InSomething == HeldState.Bed`); any bed allowed by the
   game's own put-in-bed permissions is accepted. A target already player-owned is accepted
   only when it belongs to the caster's player faction (same `Faction`); a
   living non-vampire player-owned NPC is still not a Turn target because it
   is not dead. Actor: living,
   player-owned vampire, not down/carried/in combat; within 10 units of the
   target (right-click active range); at least
   0.5 Hunger (50 HUD points) and at least 20 Blood, and the target's `Stats.Strength` must be
   **strictly lower** than the actor's effective Vampirism skill level.
   `VampireTurningRules.CanPayHunger` and `CanOverpower` in Core implement
   the boundaries; equal Strength is refused.
3. **In-bed gate.** The target itself must have been placed in a bed; there is
   no bed-owner check, no nearby-bed scan and no custom bier record. The
   snapshot row requires `BedPosition`; an unavailable Turn button is shown
   greyed but remains labelled "Turn". Clicking that greyed button posts its
   full explanation through the game's native message system instead of
   changing the button label. Leaving the bed during the ritual interrupts it.
4. **Walk-up and drain, then commit serially.** `TurnCommand` queues a hidden
   Turn one-shot order (row 1001). The caster walks to the target; on reaching
   it, the same `VampireFeedSystem.ShowFeedingClip`/`ClearFeedingClip` helpers
   Feed uses play the "medic" clip. The total 0.5 internal Hunger (50 HUD)
   and 20 Blood drain continuously over 20 normal-speed seconds using `world.TickSeconds`.
   If the task/order is interrupted, the target leaves the bed, the caster
   becomes invalid/in combat or anything fails revalidation, the Turn stops
   without turning and the already-drained Hunger is not refunded. Only after
   the full drain does the commit run: use the engine's ScriptCommandRules `SetRace` path
   (same `ApplyAppearance`/keep-medical logic as ScriptSetRace) to change to
   the clone race, build the body's `MedicalContext`, call
   `MedicalState.Resuscitate`, clear corpse decay fields (`DiedTick`,
   `DiedEarlierTicks`, `HasFlies`, `Burst`), and stand the body. A turned
   unique keeps its `UniqueCharacters` entry Dead for world-state validation:
   unbind its handle with `Uniques.Left` (so population refresh cannot mark
   the dead entry Freed for a player-owned body) and set
   `CharacterCold.FormerUnique = true`. For a non-player
   target, call `JoinPlayerSquad(world, target, casterSquad)`. For a dead
   player-owned target, first call `SquadManagement.RestoreFromDeadSquad` to
   leave `__DEAD_SQUAD__`, then move the living member into the caster's squad
   with the engine's `SquadManagement.Move` / `MoveToSquadCommand` path
   (preflighted against the squad cap and same player faction). The 0.5 Hunger
   was already fully drained during the ritual; no extra cost is charged on
   commit. Stats, skills, appearance, inventory/equipment and the runtime character/
   `LastingId` stay the same with one new race; no duplicate body or
   `CharacterTable.Remove` exists.
5. **Follow-up state.** The normal SlowWorld loops attach the Vampirism
   status/skill modifiers, sun exposure and automatic feeding on the next
   tick(s). For a formerly non-player target, `JoinPlayerSquad` turns
   `IsPlayer` true and performs the player-side join; for a player-owned
   target, restore-plus-Move leaves it in the caster's active squad. Existing
   crimes/bounties/relationships are kept (in-place), and former unique bodies
   keep the dead ledger entry as above. Decapitated and carried bodies, caged/imprisoned bodies,
   and dead bodies not placed inside a bed are refused.

**Engine pieces used:**

- `CharacterEditing.ApplyAppearance(..., proposedRace: cloneRecord,
  keepMedical: true)` / its private `SwitchRace` is the race-change path. The
  decompiled `SwitchRace` assigns the new `RaceData`, keeps an existing
  `CharacterStats` object if present, and calls `MedicalState.SetRaceParts`
  when `keepMedical` is true; `SwitchRace` also updates footprint/walk speed.
  This is why in-place can preserve stats unlike a fresh spawn.
  `CharacterAppearance.CopyFull` can preserve the look if rebuilding it is
  needed; the race clone is a copy of the original race, so normal human /
  Scorchlander / Shek / Hiver looks have a corresponding target.
- `MedicalState.Resuscitate(ref MedicalContext)` revives; `BodySystem.ContextOf`
  builds the context. This is an internal/unpublicized path, so prove it on a
  headless dead NPC before building UI around it.
- `PopulationSystem.JoinPlayerSquad(world, character, squadId)` moves a living
  non-player character into a player squad and handles caps/leader. Check
  slave/cage/carried edge cases and exclude them initially.
- Clones exist only for races the current catalog accepted (organic, playable,
  has editor limits, referenced by a race group). Skeletons/robots, animals
  and unlisted races have no corresponding clone; mark them unavailable
  rather than inventing a race.

#### Discarded: new-character copy route

The user rejected the spawn-copy/despawn approach on 2026-12-30. It is not a
fallback, backlog item or future implementation. Turn always keeps the same
runtime character and only does the in-place race/revive/squad join above.

#### Bed placement and ritual presentation (D43)

- **In-bed requirement only.** The dead target must be inside a bed
  (`InSomething == HeldState.Bed`; snapshot `BedPosition`). There is no bed
  ownership, completeness, radius, record or fixture scan in the mod: if the
  game's own put-in-bed levers allow the corpse to be placed there, it
  qualifies. The old completed-player-owned-bed bier gate and its code are
  removed.
- **No extra furniture or animation asset is required.** The player places
  the corpse in a bed, selects a vampire within 10 units and clicks Turn. The
  vampire then walks to the target and shares Feed's animation helper
  (`ShowFeedingClip`/`ClearFeedingClip`); changing the Feed presentation in
  that helper also changes Turn. Custom coffins/graves, new VFX or corpse
  transport are not part of the current implementation.

#### Acceptance tests for Turn v1

- The Turn row is offered only for dead eligible targets and selected living
  eligible vampire casters; stale menu snapshots fail safely in serial
  validation.
- Strict comparison: target Strength equal to the caster's Vampirism level is
  refused; lower succeeds; higher fails. Test modified/effective values and a
  target that changed between menu and execution.
- Hunger exactly 50 points and Blood 20 can pay; less is refused. A started ritual drains
  exactly 50 HUD Hunger (0.5 internal) and 20 Blood gradually over about 20 normal-speed
  seconds; interruption keeps any partial drain and does not turn the target.
- Race becomes the corresponding vampire clone; name, stats/skills, stats
  modifiers, appearance, inventory and equipment are unchanged (compare
  before/after and after save/load). A dead non-vampire player-owned target of
  the same player faction is eligible and is restored to the caster's squad;
  a living player-owned non-vampire remains ineligible because it is not dead.
  No clone exists for robot/animal/unlisted race cases.
- Target becomes living, player-owned, in the caster's squad and controllable;
  old hostile AI does not keep attacking allies. The old dead body is gone
  because it became the live character; no duplicate exists.
- In-bed gate: a dead corpse not placed in a bed is refused/greyed; any bed
  the game permits works regardless of owner. Leaving the bed or losing the
  task/order during the drain interrupts without a Turn. Carried/caged/
  decapitated bodies and unique edge cases are explicit negatives.
- Save/reload after a Turn preserves the new race/stats/inventory/squad
  membership and does not re-trigger death/reward/farming logic. Death
  observers/unique bookkeeping must not undo or duplicate the result.

### Delivery status

1. **M0/M1 — multi-NPC foundation and automatic feeding: implemented in 0.1.5
   and fixed for simultaneous feeders in 0.1.6 (D38/D39).**
2. **M2 — Turn: implemented in 0.1.7 (D40); membership lifted in 0.1.8
   (D41); 10-unit active range and walk-up in-bed ritual with shared Feed
   animation and gradual 20-second Hunger+Blood drain in 0.2.1 (D46).** Right-click
   Turn row, serial validation, strict Strength/Vampirism and 50-point Hunger + 20 Blood
   rules, in-place race + revive + squad move. Uniques use the engine's unique
   revive; decapitated and non-bed bodies are refused.
3. **M3 — optional presentation/custom bier:** not requested and not present;
   the in-bed gate plus shared Feed animation is the current presentation.
4. **M4 — removed:** the new-character copy route is discarded and planned for
   no future implementation.

**Implemented choices:** vicinity radius 100 units; automatic feeds may
preempt ordinary jobs while not fighting real orders, but skip permanent/
manual Feed; automatic targets reuse legal Feed eligibility plus the vanilla
no-crime `IsLootTheft` filter and Hold/selection gates; active Feed/Turn range
is 10 units; Turn is in-place on the same runtime character and requires the
dead target to be inside a bed.

## Lethal-feed death cause: native enum versus a custom "Fatal vampire bite" (design; implemented 0.1.4)

> **Implemented in 0.1.4 (D37):** option 1. The native `DeathCause.BloodLoss`
> is unchanged. A validated lethal player-vampire feed receives a short-lived
> Hemopepsia "Fatal vampire bite" tag; our status/death line, the game's
> death log line (`DownLog.Text`) and `SquadManagement.DeathMessage` show the
> label. Generic bleed-outs and other causes keep all native behavior.

**Short answer:** the game has a closed `DeathCause` enum with no registration or
localization hook for a new named cause. We cannot add an official "Fatal
vampire bite" member at runtime. We *can* store an undefined enum value in our
own lethal-feed path and patch the places that print it, but that is an
unsupported sentinel, not a real game type. The safer route is to keep the
native `DeathCause.BloodLoss` for game logic and add a mod-owned "fatal vampire
bite" classification/display beside it.

### What the game actually uses `Cause` for (0.58.0)

`Meitou.Simulation.Bodies.DeathCause` has only `None=0`, `VitalPart=1`,
`BloodLoss=2`, `Starvation=3`, `Butchered=4`, `Eaten=5`.

- `MedicalState.Die(cause, events)` stores it in `MedicalState.Cause`, marks
  `DeathUnreported`, and puts the same cause in the `MedicalEventKind.Died`
  event. `Resuscitate` clears it back to `None`. `BeingEaten` uses
  `Cause == DeathCause.Eaten` as a return condition.
- `DeathObservers.Report` copies `medical.Cause` into
  `CharacterDeath.Cause`; `ICharacterDeathObserver`s (including our debug
  `Died` line, which currently prints `cause=BloodLoss`) receive it.
- `BodyHash.Add` hashes `(int)medical.Cause`; `DownLog.Text` writes the debug
  log death line as `died: {medical.Cause}` using the enum's default
  `ToString()`.
- No `DeathCause`/`CharacterDeath.Cause` reads were found in
  `MeitouClient.dll`, `Meitou.Data.dll` or `Meitou.Core.dll` in the 0.58.0
  inspection. The cause is not used to decide whether a character is dead,
  who the killer is, faction memory, unique credit, loot or XP.
- **The bottom-centre death message does not read `Cause` at all.**
  `SquadManagement.DeathMessage` chooses from the body's current numbers:
  blood <= -capacity gives "{1} has died from blood loss.", else hunger <= 0
  gives starvation, else "{1} is dead." Changing the enum alone therefore
  leaves the visible message saying "blood loss".
- The cause is not in the saved vitals inspected by
  `MedicalState.WriteSave`/`ReadSave` (`SavedVitals` has Blood, Hunger, Dead,
  etc., but no Cause); `ReadSave` sets `Dead` without restoring a cause. A
  loaded dead body is not re-reported as a fresh death. Any custom cause -
  and the native one - is therefore transient; do not build a gameplay rule
  that depends on it surviving a reload.
- Killer attribution is independent: the native death hook uses
  `DefeatedBy`/`CharacterDeath.Killer` and `CombatSystem.Died`; our existing
  `ClaimDrainKillCredit` patch sets those. A custom cause is not needed for
  credit, and changing the cause does not change the killer.

### Options

1. **Recommended for a label: keep `DeathCause.BloodLoss` and overlay the
   mod's own classification.** On a lethal feed, our existing pending-credit
   path already knows the victim was drained by a player vampire (the same
   condition that grants `ClaimDrainKillCredit`). Record that as a
   Hemopepsia-only "Fatal vampire bite" fact for the current world and use it
   when our own log/status or a Harmony-patched `SquadManagement.DeathMessage`
   renders the death. Native code, saves and other mods continue to see the
   expected `BloodLoss`. This changes only presentation and is the lowest
   compatibility risk.
2. **A sentinel in the actual game-internal `DeathCause` field.** After a
   validated drain kill, write an undefined value such as
   `(DeathCause)FatalVampireBiteId` (choose a high mod-owned integer rather
   than 6, so a future official enum member cannot silently collide; define it
   only in the Meitou adapter, not Core). `CharacterDeath.Cause`, our Died
   observer and external death observers would then see that integer. It is
   representable because .NET enums are integer-backed. It is not a named
   game type: `ToString()` gives the number, there is no localization entry,
   and every display/consumer we care about must be patched or accept it.
   This is acceptable only if "the game-internal entry" specifically means
   the `CharacterDeath` payload, not just the player-visible wording.
3. **A genuinely new named game cause is not supported.** There is no mod
   registration for enum members, no FCS record for `DeathCause`, and no
   localization lookup that would give a numeric value a friendly name.
   Replacing the enum or rewriting all its consumers would be a much larger
   patch with no compatibility guarantee.

### If the sentinel route is chosen

- **Where to write it:** the earliest clean point is a Harmony prefix on
  `MedicalState.Die(DeathCause cause, ...)`: only when `cause` is
  `DeathCause.BloodLoss`, the dying `MedicalState` matches a live
  pending-drain-credit target, and the victim is not already dead, replace the
  argument with the sentinel before the original runs. That gives the same
  value to `MedicalState.Cause`, `MedicalEvent.Died`, `DeathObservers.Report`,
  `BodyHash` and later observers. Matching `MedicalState` to the pending
  target is necessary because `Die` has no world slot argument; keep the
  target's medical object reference with the pending credit and clear it on
  every path. Alternatively, set it in the existing `DeathObservers.Report`
  prefix only after validating the pending credit: simpler, but
  `MedicalEvent.Died` and any earlier hash/observer saw `BloodLoss`.
- **Do not write it before the credit check.** `ClaimDrainKillCredit` currently
  rejects any cause except `DeathCause.BloodLoss`; either set the sentinel
  after that validation (Report-hook route) or update the guard to accept
  `BloodLoss` plus the sentinel for the same pending actor. Never relabel
  generic bleed-outs, target death from another cause, depleted-corpses or
  failed feeds.
- **Patch what prints it.** `DownLog.Text` is the debug `death` log line
  (`died: BloodLoss`); patch it to print "Fatal vampire bite" for the
  sentinel. `SquadManagement.DeathMessage` is the actual lower-centre
  notification; it reads Blood/Hunger, not `Cause`, so it needs its own
  conditional message (only for a validated lethal feed) to show "Fatal
  vampire bite". Guard both patches narrowly so all other deaths keep the
  native text.
- **Hash/determinism:** `BodyHash.Add` includes the cause integer. Make the
  replacement before the state hash for that tick is taken and verify
  1-thread vs 4-thread and save/load round trips (the cause disappears on load
  because it is not saved). Client/Data/Core had no cause readers in this
  version, but other mods may switch on the enum; an unknown value could show
  as blank/number to them. If a future Meitou adds members or a client-side
  cause list, re-check the sentinel.
- **Functional guardrails:** only the lethal living-victim drain sets it;
  `BeingEaten` equality checks and all other DeathCause-based behavior stay
  on the native values. The gameplay death remains the ordinary BloodLoss /
  DefeatedBy flow; do not call `Die` directly or add a second death path.

### Recommendation and verification checklist

Start with option 1 if the goal is that the player sees "Fatal vampire bite"
in place of "has died from blood loss." Keep the native enum value for
gameplay. If a mod-facing death observer must literally receive a distinct
cause, implement option 2 only in the feed adapter and patch the two print
paths. It is feasible but remains an internal-version-pinned sentinel.

Tests: non-vampire deaths stay `BloodLoss`/`VitalPart`/etc.; a lethal PC
vampire drain yields the custom cause only when credit is valid, not on a
generic bleed-out or corpse feed; the killer remains the PC and normal
`CombatSystem.Died` consequences still run exactly once; the lower-centre
message and `death` debug log use the custom label; `BeingEaten`/other cause
comparisons are unaffected; nonlethal drains and failed/abandoned feeds
leave Cause alone; body hashes agree at 1 and 4 threads; save/load keeps the
body dead but the cause is no longer custom after loading (plan the UI text
accordingly); no changes to the number of death observer events.

## Cross-cutting constraints

- **API level:** the scaffolding manifest originally declared API 3. The
  Phase 0 spike build now uses later hooks (including `IModDataPhase`,
  `AddConsoleCommand` and `ITaskOwner`), so the manifest declares API 11 to
  match the v0.64.0 runtime. Keep the declaration aligned with the surface
  actually used.
- **Public surface versus runtime internals:** documented mod hooks are the
  first choice. Cloning/filtering, the native title dialog and some medical
  integration reach members beyond the documented mod extension surface
  (publicized runtime internals). Keep those behind narrow adapters and treat
  them as pinned to 0.64.x, not as a stable public contract.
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
  hunger, the drain rate, blood thresholds, death event and witness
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
  chance/success rule and failed-kidnap route, the drain and absolute hunger
  conversion, continued draining at a full hunger bar, target validation,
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
8. **Feeding speed (2026-12-27, superseded by D49):** halve the progression
   speed relative to the original 20-second full-to-lethal design: both blood
   loss and the equivalent normalized hunger fill took 40 seconds from a full
   pool. D49 replaces this scaling with a fixed 5 absolute blood points/s and
   an absolute blood-to-Hunger conversion.

The revised wishlist and these clarifications settle the earlier questions
about UI scope, clone visibility, feed rate, unit conversion, depletion,
full-hunger continuation, animal/dead handling, failed attempts and the
criminal route. The later pickup-eligibility clarification above is also
settled, as are sun exposure, the creation note and Vampirism. No product
questions remain open. The `medic` feeding-animation placeholder is implemented
and awaiting in-game visual confirmation; the bespoke animation is shelved.
