# Hemopepsia — Design and Feasibility Notes

> **Status:** planning record, 2026-12-26. No gameplay implementation yet.
> **Requirements:** `Hemo Wishlist.txt`.
> **Basis:** the pinned Meitou v0.51.0 documentation and inspection of the
> installed v0.51.0 runtime assemblies. This is static investigation, not an
> in-game proof of behaviour.

## Summary

The four wishlist areas are feasible as a Meitou code mod, but the work is a
substantial feature set, not a small extension of the no-op skeleton.

The main risk is not adding content: it is making the new-game UI and the
feeding/health behaviour fit both Meitou's existing implementations and the
vanilla rules. The blood-loss, death and witness protocols must remain the
game's protocols; a private "vampire HP" or a second death path would be the
wrong shape.

| Area | Feasibility | Main cost or risk |
| --- | --- | --- |
| New-game checkbox | Feasible | No general hook for the title/new-game UI; Meitou mode needs an internal patch. |
| Race clones and creation filter | Feasible | Record cloning is supported; hiding clones outside vampire creation needs care. |
| Blood hunger and food lockout | Feasible | Race-level food gating; the effect on every eating path needs in-game tests. |
| Feed action, chance and cancellation | Feasible | Needs a real character task and alignment with the game's Kidnap eligibility. |
| Constant blood drain to vanilla death | Feasible with a spike | No single "Bleeding out rate" exists; medical, KO and death integration is the hard part. |
| Criminal and witnessed behaviour | Feasible | The crime system is reusable, but its normal rules have exemptions that conflict with "all faction domains". |

## Provisional operating model

The following is the working interpretation for planning. It is not a final
specification where marked unresolved.

- A vampire is a character whose race is one of Hemopepsia's cloned vampire
  races. That race identity is the persistent marker; there is no separate
  per-character vampire flag or saved shape in the proposed design.
- Vampires keep the normal hunger meter and starvation rules. The meter is
  restored only by feeding, not by food. A vampire's own blood pool remains
  the vanilla medical blood resource and is not renamed or reused as hunger.
- The Feed row belongs to the player's right-click menu. It acts through a
  character task, not through an immediate world edit made by a UI callback.
- Feeding uses the existing assault crime and witness pipeline rather than a
  new crime category. The final target and "all domains" rules are unresolved.
- Active feeding is transient: it is not saved as a lasting state. A save and
  load may end an in-progress feed.

## Findings by wishlist item

### 1. "Start as a vampire" checkbox

There is no documented public hook for adding this control to the title/new-game
UI. Key actions and mod frame callbacks do not run over the title screen, so a
separate rebindable key action or an overlay is not the answer.

- **Meitou mode:** the new-game dialog is drawn natively on `KitCanvas`. The
  checkbox and its input need an internal Harmony patch around that dialog's
  draw/input path.
- **Faithful mode:** the faithful screen controls may be usable for this, but a
  small spike is needed to confirm that the new-game screen is reached by that
  extension path.
- Supporting both UI modes means maintaining two separate presentation
  integrations. Meitou mode alone should be the first target unless both modes
  are explicitly required.
- The selection must become a session-local "vampire creation pending" flag
  and be consumed when the next creation world starts. Clear it on Cancel/Back,
  on returning to the title, on loading, and after the creation is confirmed.
  A stale flag must never turn a later ordinary new game into a vampire game.
- A scenario may restrict its starting characters to particular races. Mapping
  those restrictions to the matching vampire clones, rather than ignoring them,
  is the recommended default.

### 2. Vampire race clones and restricted character creation

The data phase can add copies of the loaded `RACE` records and update their
race groups. Doing the cloning in the late data pass allows earlier data mods'
races and changes to be seen, although that broader compatibility has not been
proven.

- Clone the eligible playable organic humanoid races. In the base game these
  are Greenlander, Scorchlander, Shek, Hive Prince, Hive Soldier Drone and Hive
  Worker Drone. Skeletons and other non-organic races are not vampire
  candidates.
- Each clone needs a new record id and display name, with the original's body,
  meshes, statistics, editor limits and gameplay references copied. The
  original record must remain untouched. A display convention such as
  "`<original name>` Vampire" avoids collapsing the three distinct Hive
  variants into one race.
- Character creation already has an allowlist. `PlayerFaction.CreationRaces`
  feeds the editor's race choices and its admission check. With the box
  checked, populate that allowlist with the vampire clones; the creation
  editor and validation then use the same choices.
- The runtime's filtered playable-race helper falls back to the whole playable
  list when the allowlist finds no match. Any integration must guard that case
  and fail closed (offer no vampire choices and report the problem) rather than
  unexpectedly offer every race.
- A normal playable clone would also appear in non-vampire creation, surgeon
  and recruit pickers. If clones must be invisible unless the box is checked,
  the playable-race list needs an additional filter in addition to the
  creation allowlist.
- The clone must be present in the race group(s) used by the character editor.
  It should not be added to faction, squad or NPC spawn pools unless NPC
  vampires are specifically wanted.
- Using the cloned race as the marker survives saves without a new schema.
  Changing a vampire's race can remove vampirism, and changing another
  character to a vampire clone makes them a vampire. Loading a save without
  Hemopepsia leaves the missing race to the game's normal fallback path.
- A cloned race is a new race id. Other data may still test for the original
  race id, so copying fields does not guarantee identical treatment by every
  base-game or third-party system. Supporting arbitrary modded races should be
  a later compatibility step, tested separately.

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
- Player characters have no ordinary free-food floor in v0.51.0, so a player
  vampire should not silently hover at a nourished floor. Captivity and
  squadmate-care paths still deserve coverage.
- The display can remain the ordinary hunger bar. Feeding should raise its
  live value; the stomach-food buffer (`MedicalState.Fed`) must not be used as
  a substitute for the designed blood-to-hunger conversion.

### 4. The Feed action, its chance and its limits

The right-click character menu has a documented extension point for adding
rows. The character snapshot exposes a nullable kidnapping chance, so the
result can be tied to the game's displayed value rather than guessing a new
formula from raw skills. The row and the task start must still agree with the
same living-target eligibility that offers Kidnap in the first place.

- **Implementation shape:** the menu verb enqueues a mod command. The system
  validates the actor and target, starts a walking-and-feeding task and keeps
  its active feed state tied to that task. Starting and stopping are not done
  directly in the UI callback.
- **Cancellation:** the native `stop_movement` action (R by default) ends the
  running character task. That gives the mod a correct cancellation hook if
  feeding lives in the task's `Start`/`End` lifecycle. Do not register a second
  default-R key action; R is already owned by the game action. Stops from
  going down, combat, losing the target and task replacement should use the
  same cleanup.
- **Leave the rate configurable.** There is no single global "Bleeding out"
  value in v0.51.0. Bleeding is recalculated each medical update from wounds,
  stumps, the chance-of-death setting and racial bleed rate, and wounds clot.
  "A constant rate identical to Bleeding Out" therefore needs a chosen
  constant/curve, not a lookup of an existing setting.
- **Convert the units explicitly.** Hunger is on a 0-3 scale while blood is a
  capacity in tens to hundreds of points. A literal one-for-one numeric rate
  is not meaningful. The recommended starting rule is normalized and
  configurable: losing 1% of the target's blood pool restores 1% of the
  vampire's hunger, so an empty vampire needs roughly a full blood pool.
- **Medical integration is the proof point.** Changing the blood property or
  using the script/debug blood setter alone does not establish the full
  blood-loss outcome. Vanilla needs to pass through its unconsciousness,
  `BloodLoss` death, notices, death observers and cleanup once, with no double
  death and no orphaned feed state. A short spike must demonstrate this path
  before the full task is built.
- **Depletion conflicts with normal thresholds.** Zero blood is not death in
  v0.51.0: it is the loss-of-consciousness region; blood-loss death is below
  negative blood capacity. If feeding stops at zero, an otherwise healthy
  victim should not die from feeding. The likely reading is that a living
  target is fed through the vanilla lethal threshold; a dead body is fed from
  only while positive blood remains. This wording needs confirmation.
- **Living targets versus animals and corpses conflicts with the Kidnap gate.**
  The wishlist says to offer Feed only when Kidnap is available, but dead bodies
  and (normally) animals have no Kidnap verb. The recommended interpretation is:
  for a living NPC, use the same gate and chance as Kidnap; for an organic
  animal or an organic dead body with blood left, offer Feed as a deliberate
  exception (still using the same chance calculation where applicable).
  Clarity is needed on living animals in particular.
- **A failed chance is unspecified.** The options are a harmless refusal or
  reproducing the consequences of a failed kidnapping (the target notices,
  wakes or becomes hostile). Recommend mirroring the existing kidnapping
  outcome through its normal reaction path if that can be reused cleanly.
- Eligibility must exclude skeletons and other non-organic life, stop at the
  chosen depleted threshold, and invalidate when either character leaves or
  the target no longer has blood to give. Rechecking whether Kidnap is offered
  after feeding begins is not desired; the gate applies to starting the action.

### 5. Crime, witnesses and aggression

The existing crime system can set a pending Assault, run witness checks and
raise the normal witnessed-crime and bounty consequences. That is the correct
foundation and there is no need to invent a new crime code.

- Apply the pending Assault when feeding starts and keep it from lapsing while
  the act continues. The game's ordinary witness sweep then supplies the
  "witnessed an assault" response.
- The standard assault helper is deliberately conditional: bandits, people
  already wanted, fights already under way and some other cases do not receive
  it in the same way. "Criminal in all faction domains" is stronger than that
  rule. If it is literal, the mod must set the pending assault more directly
  and decide what happens where no faction can book a bounty. If it means
  "use the normal witnessed-assault response," the existing helper is enough.
- Animals, dead bodies and other exceptional feeding targets will probably
  need the pending assault set directly rather than relying on the living
  combat-assault helper.
- A pending crime is legal consequences, not a complete reaction. The victim's
  and witnesses' hostility/fleeing must come from the existing threat and
  witness systems; a silent legal flag alone would not make feeding feel like
  the aggressive act the wishlist describes.

## Cross-cutting constraints

- **API level:** the scaffold manifest currently declares code-mod API 3. The
  v0.51.0 runtime's API level is 11, and newer hooks (for example the spawn
  observer) arrived after 3. Raise `apiVersion` to match the surface actually
  used and update the README/status wording at that time. The API-3 skeleton
  remains valid.
- **Public surface versus runtime internals:** documented mod hooks are the
  first choice. Cloning/filtering, the native title dialog and some medical
  integration reach members beyond the documented mod extension surface
  (publicized runtime internals). Keep those behind narrow adapters and treat
  them as pinned to 0.51.x, not as a stable public contract.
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
  control, right-click row, cancellation, food lockout, blood thresholds,
  death event and witness reaction need in-game checks, plus save/reload and
  mod-removal tests.

## Proposed implementation order

### Phase 0 — De-risking spikes

1. Add one cloned race in a data phase and prove it appears in character
   creation, saves and reloads without changing the original.
2. Prove a feeding task can lower blood to a normal `BloodLoss` death with
   one death report, and that the native Stop action ends it cleanly.
3. Draw, toggle and click the checkbox in the Meitou-mode new-game dialog and
   carry its state into creation.

These are go/no-go checks for the detailed design; do not build the complete
mod around untested assumptions in these three places.

### Phase 1 — Data and rules

Add the clone-generation design, stable id/name rules, race-group membership
and the pure eligibility/conversion rules in Core.

### Phase 2 — Creation flow

Add the checkbox, pending-start state, creation allowlist, clean reset/cancel
behaviour, and verify all eligible starting humans become vampire races while
starting animals are not.

### Phase 3 — Hunger replacement

Gate food for vampire races and verify every eating/care path while retaining
normal hunger drain and starvation.

### Phase 4 — Feed task

Add the menu row, command and task, walk-to-target, chance roll, rate and
conversion, target validation, all stop conditions and the normal R/Stop path.

### Phase 5 — Crime and reactions

Set/refresh the assault, connect target and witness reactions, and check
books/bounties in a normal domain plus the selected exceptions.

### Phase 6 — Hardening

Cover both base and modded race decisions, mixed selections, saves, removed
mods, determinism, live play and UI modes that were committed to.

## Decisions needed before implementation

1. **UI scope:** Meitou mode first, or both Meitou and Faithful modes?
   Recommended: Meitou mode first.
2. **Race scope:** the six base organic humanoid races only, or every eligible
   playable organic race added by data mods too? Recommended: base six first.
3. **Clone visibility:** should vampire races be hidden from ordinary
   creation when the checkbox is off? Recommended: yes; only the checkbox
   should offer them in character creation.
4. **Feed rate and unit conversion:** choose the blood points per second and
   the blood-loss-to-hunger conversion. Recommended: configurable rates and
   normalized percentages.
5. **Depleted:** zero blood, or the vanilla lethal threshold? Recommended:
   treat "depleted" as no feedable blood left, with a living target allowed
   to reach the vanilla `BloodLoss` death threshold before stopping.
6. **Dead/animal exception:** does it override the "only when Kidnap is
   available" rule? Recommended: yes, explicitly. The alternative is to keep
   the strict Kidnap gate and remove dead/animal feeding.
7. **Failed chance:** harmless refusal, or the same notice/hostility outcome
   as a failed kidnapping? Recommended: mirror the failed-kidnap reaction.
8. **"All faction domains":** the normal assault rules, or an unconditional
   criminal record even where the standard rules exempt the act or no one can
   book it? Recommended: normal protocol first, then decide whether stricter
   coverage is wanted.

Until these are answered, these notes are a feasibility assessment and working
design, not an approved behaviour specification.
