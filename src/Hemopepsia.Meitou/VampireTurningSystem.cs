using System.Numerics;
using System.Reflection;
using HarmonyLib;
using Hemopepsia.Core;
using Meitou.Data;
using Meitou.Data.Fcs;
using Meitou.Data.Gameplay.Ai;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Ai;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Carriers;
using Meitou.Simulation.Factions;
using Meitou.Simulation.Locks;
using Meitou.Simulation.Movement;
using Meitou.Simulation.Player;
using Meitou.Simulation.Population;

namespace Hemopepsia.Meitou;

internal sealed record TurnCommand(CharacterId Actor, CharacterId Target) : SimCommand;
internal sealed record PutInBedCommand(CharacterId Target) : SimCommand;
internal sealed record PutInCageCommand(CharacterId Target) : SimCommand;
internal sealed record TurnFailureNoticeCommand(
    CharacterId Actor,
    CharacterId Target,
    string Message) : SimCommand;

/// <summary>
/// Turns a dead NPC in place after a walk-up ritual: the same runtime
/// character changes to the matching vampire clone race, is revived, and
/// joins the caster's squad. The caster's Hunger drains gradually while the
/// shared Feed animation plays; any interruption keeps the partial cost.
/// </summary>
internal sealed class VampireTurningSystem : ITickSystem, ITaskOwner, IOrderOwner, IOrderSteps, IWorldReady
{
    public const int TurnRowNumber = 1001;
    public static readonly TaskType TurnRow = (TaskType)TurnRowNumber;

    internal const float TurnReach = 10f;
    private const float ApproachReach = 4f;
    private const long RetryApproachTicks = 15;
    private const float HungerEpsilon = 0.0001f;
    private const double TimeEpsilon = 0.000001;

    private static readonly HashSet<string> ConvertibleRaceIds = new(StringComparer.OrdinalIgnoreCase);
    private static readonly MethodInfo SetRaceMethod =
        AccessTools.Method(
            AccessTools.TypeByName("Meitou.Simulation.Scripting.ScriptCommandRules"),
            "SetRace",
            [typeof(World), typeof(PopulationData), typeof(CharacterId), typeof(int),
                typeof(CharacterCold), typeof(string)])
        ?? throw new MissingMethodException("ScriptCommandRules.SetRace");
    private static readonly MethodInfo RestoreFromDeadSquadMethod =
        AccessTools.Method(
            typeof(SquadManagement),
            "RestoreFromDeadSquad",
            [typeof(World), typeof(PopulationData), typeof(CharacterId), typeof(int),
                typeof(CharacterCold)])
        ?? throw new MissingMethodException("SquadManagement.RestoreFromDeadSquad");
    private static readonly MethodInfo MoveToSquadMethod =
        AccessTools.Method(
            typeof(SquadManagement),
            "Move",
            [typeof(World), typeof(PlayerFaction), typeof(int), typeof(MoveToSquadCommand)])
        ?? throw new MissingMethodException("SquadManagement.Move");

    private enum TurnPhase
    {
        Queued,
        Approaching,
        Draining,
    }

    private sealed class TurnState(CharacterId actor, CharacterId target, OrderEntry order)
    {
        public CharacterId Actor { get; } = actor;
        public CharacterId Target { get; } = target;
        public OrderEntry Order { get; } = order;
        public TurnPhase Phase { get; set; } = TurnPhase.Queued;
        public long NextApproachTick { get; set; }
        public double DrainSeconds { get; set; }
        public float DrainedHunger { get; set; }
        public float DrainedBlood { get; set; }
        public ModClip? AppliedClip { get; set; }
    }

    private readonly GameDatabase _data;
    private readonly Dictionary<CharacterId, TurnState> _turns = new();
    private int _turned;
    private int _rejected;
    private int _interrupted;
    private int _startedRituals;
    private string _lastResult = "none";

    public VampireTurningSystem(GameDatabase data)
    {
        _data = data;
        HemopepsiaRuntime.Turn = this;
    }

    internal static void Prepare(GameDatabase data)
    {
        ConvertibleRaceIds.Clear();
        foreach (GameRecord race in data.OfType(FcsRecordType.Race))
        {
            if (!VampireRaceIdentity.IsVampireRaceId(race.StringId))
            {
                string cloneId = VampireRaceIdentity.CloneId(race.StringId);
                if (data.Find(cloneId) is { } clone && clone.Type == FcsRecordType.Race)
                {
                    ConvertibleRaceIds.Add(race.StringId);
                }
            }
        }
    }

    internal static bool CanTurnRaceId(string? raceId) =>
        !string.IsNullOrEmpty(raceId) && ConvertibleRaceIds.Contains(raceId);

    public void Ready(World world, bool fromSave)
    {
        _turns.Clear();
        _turned = 0;
        _rejected = 0;
        _interrupted = 0;
        _startedRituals = 0;
        _lastResult = "none";
        HemopepsiaRuntime.Turn = this;
    }

    public void RegisterTasks(TaskHandlers tasks) => tasks.Register(TurnRow, new Handler(this));

    public void Inputs(World world, IReadOnlyList<SimCommand> commands)
    {
        foreach (SimCommand command in commands)
        {
            if (command is TurnCommand turn)
            {
                QueueTurnOrder(world, turn);
            }
            else if (command is SetVampirismCommand vampirism
                && world.Characters.TryResolveNext(vampirism.Actor, out int slot)
                && world.Characters.Cold(slot)?.Stats is { } stats)
            {
                stats.ModSkills.Set(VampirismSystem.SkillId, vampirism.Level);
            }
            else if (command is PutInBedCommand putInBed)
            {
                TryPutInBed(world, putInBed.Target);
            }
            else if (command is PutInCageCommand putInCage)
            {
                TryPutInCage(world, putInCage.Target);
            }
            else if (command is TurnFailureNoticeCommand notice)
            {
                _lastResult = FormattableString.Invariant(
                    $"notice:actor={notice.Actor};target={notice.Target};text={notice.Message}");
                world.Post(notice.Message);
            }
        }
    }

    private void TryPutInBed(World world, CharacterId target)
    {
        if (!world.Characters.TryResolveNext(target, out int slot)
            || world.Characters.Cold(slot) is not { } cold)
        {
            _lastResult = "putinbed:missing-target";
            return;
        }

        Vector3 position = world.Characters.Next[slot].Position;
        List<Fixture> beds = new(world.Fixtures.Beds);
        beds.Sort((left, right) =>
            DistanceXz(position, left.Position).CompareTo(DistanceXz(position, right.Position)));
        int tried = 0;
        foreach (Fixture bed in beds)
        {
            tried++;
            if (world.Fixtures.EnterBed(world, target, bed))
            {
                _lastResult = FormattableString.Invariant(
                    $"putinbed:target={target};bed={bed.Id};tried={tried};inSomething={cold.InSomething}");
                return;
            }
        }
        _lastResult = FormattableString.Invariant(
            $"putinbed:failed;target={target};tried={tried}");
    }

    private void TryPutInCage(World world, CharacterId target)
    {
        if (!world.Characters.TryResolveNext(target, out int slot)
            || world.Characters.Cold(slot) is null)
        {
            _lastResult = "putincage:missing-target";
            return;
        }

        Vector3 position = world.Characters.Next[slot].Position;
        List<Fixture> cages = new(world.Fixtures.Cages);
        cages.Sort((left, right) =>
            DistanceXz(position, left.Position).CompareTo(DistanceXz(position, right.Position)));
        int tried = 0;
        foreach (Fixture cage in cages)
        {
            tried++;
            if (world.Fixtures.Imprison(world, target, cage, 999999f, null))
            {
                _lastResult = FormattableString.Invariant(
                    $"putincage:target={target};cage={cage.Id};owner={cage.Owner};tried={tried}");
                return;
            }
        }
        _lastResult = FormattableString.Invariant($"putincage:failed;target={target};tried={tried}");
    }

    public void SlowWorld(World world)
    {
        if (_turns.Count == 0)
        {
            return;
        }

        PruneQueuedOrders(world);
        foreach (TurnState state in _turns.Values.ToArray())
        {
            if (state.Phase == TurnPhase.Queued
                || !world.Characters.TryResolveNext(state.Actor, out int actorSlot))
            {
                continue;
            }

            CharacterCold? actor = world.Characters.Cold(actorSlot);
            MedicalState? actorMedical = actor?.Medical;
            if (actor is null || actorMedical is null || actorMedical.Dead)
            {
                FinishTurn(world, actorSlot, state, "actor-gone-or-dead", turned: false, endTask: true);
                continue;
            }
            if (!world.Characters.TryResolveNext(state.Target, out int targetSlot)
                || world.Characters.Cold(targetSlot) is not { } target
                || target.Medical is not { } targetMedical)
            {
                FinishTurn(world, actorSlot, state, "target-gone", turned: false, endTask: true);
                continue;
            }
            if (!actor.SecondList.Contains(state.Order))
            {
                FinishTurn(world, actorSlot, state, "order-removed", turned: false, endTask: true);
                continue;
            }

            if (state.Phase == TurnPhase.Approaching)
            {
                UpdateApproach(world, actorSlot, state, actor, target, targetSlot);
            }
            else
            {
                UpdateDraining(
                    world,
                    actorSlot,
                    state,
                    actor,
                    actorMedical,
                    target,
                    targetMedical,
                    targetSlot);
            }
        }
    }

    public string Describe() =>
        FormattableString.Invariant(
            $"turning.active={_turns.Count};turning.turned={_turned};turning.rejected={_rejected};turning.interrupted={_interrupted};turning.started={_startedRituals};turning.last=[{_lastResult}]");

    private void QueueTurnOrder(World world, TurnCommand command)
    {
        if (!world.Characters.TryResolveNext(command.Actor, out int actorSlot)
            || !world.Characters.TryResolveNext(command.Target, out int targetSlot)
            || world.Characters.Cold(actorSlot) is not { } actor
            || world.Characters.Cold(targetSlot) is not { } target
            || actor.Medical is not { } actorMedical
            || target.Medical is not { } targetMedical)
        {
            Reject(world, command, "missing-character-or-state");
            return;
        }

        if (!ValidateTurnState(
                world,
                actorSlot,
                targetSlot,
                actor,
                actorMedical,
                target,
                targetMedical,
                requireFullHunger: true,
                requireReach: true,
                out string reason))
        {
            Reject(world, command, reason);
            return;
        }

        if (_turns.TryGetValue(actor.Id, out TurnState? existing))
        {
            if (existing.Target.Equals(target.Id))
            {
                _lastResult = FormattableString.Invariant(
                    $"turn-already-requested:actor={actor.Id};target={target.Id};tick={world.Tick}");
                return;
            }

            FinishTurn(world, actorSlot, existing, "retargeted", turned: false, endTask: true);
        }

        var order = new OrderEntry(TurnRow, this)
        {
            Target = target.Id,
            Point = world.Characters.Next[targetSlot].Position,
            Detail = false,
        };
        var state = new TurnState(actor.Id, target.Id, order);
        _turns[actor.Id] = state;
        actor.SecondList.Add(order);
        _lastResult = FormattableString.Invariant(
            $"turn-queued:actor={actor.Id};target={target.Id};tick={world.Tick}");
        DecisionSystem.Request(actor);
    }

    private void Reject(World world, TurnCommand command, string reason)
    {
        _rejected++;
        _lastResult = FormattableString.Invariant(
            $"rejected:{reason};actor={command.Actor};target={command.Target};tick={world.Tick}");
    }

    private bool ValidateTurnState(
        World world,
        int actorSlot,
        int targetSlot,
        CharacterCold actor,
        MedicalState actorMedical,
        CharacterCold target,
        MedicalState targetMedical,
        bool requireFullHunger,
        bool requireReach,
        out string reason)
    {
        reason = "";
        if (actor.Id.Equals(target.Id)
            || !actor.IsPlayer
            || actorMedical.Dead
            || actorMedical.Incapacitated
            || actor.Stats is null
            || !VampireRaceCatalog.IsVampire(actor.Race)
            || !actor.CarriedBy.IsNone
            || actor.InCombat
            || actor.Fleeing
            || actor.IsImprisoned
            || actor.Gunning is not null)
        {
            reason = "caster-not-valid-ritualist";
            return false;
        }

        if (target.Animal is not null
            || !targetMedical.Dead
            || targetMedical.Decapitated
            || target.IsImprisoned
            || !target.CarriedBy.IsNone
            || target.InSomething != HeldState.Bed)
        {
            reason = "target-not-dead-in-bed-npc";
            return false;
        }

        if (target.IsPlayer && target.Faction != actor.Faction)
        {
            reason = "target-other-player-faction";
            return false;
        }

        if (target.Race is null || VampireRaceCatalog.IsVampire(target.Race))
        {
            reason = "target-race-not-convertible";
            return false;
        }

        string cloneId = VampireRaceIdentity.CloneId(target.Race.StringId);
        if (_data.Find(cloneId) is not { Type: FcsRecordType.Race })
        {
            reason = "no-vampire-clone-race";
            return false;
        }

        if (!VampireTurningRules.CanOverpower(
                VampirismSystem.SkillLevelOf(actor),
                target.Stats?.Strength ?? 0f))
        {
            reason = "vampirism-not-higher-than-strength";
            return false;
        }

        if (requireFullHunger && !VampireTurningRules.CanPayHunger(actorMedical.Hunger))
        {
            reason = "insufficient-hunger";
            return false;
        }
        if (requireFullHunger && !VampireTurningRules.CanPayBlood(actorMedical.Blood))
        {
            reason = "insufficient-blood";
            return false;
        }

        if (requireReach
            && DistanceXz(
                world.Characters.Next[actorSlot].Position,
                world.Characters.Next[targetSlot].Position) > TurnReach)
        {
            reason = "caster-too-far-from-target";
            return false;
        }

        PopulationSystem? population = world.SystemOf<PopulationSystem>();
        if (population is null
            || !CanJoinSquad(world, population, actor, target, out _))
        {
            reason = "squad-capacity-or-eligibility";
            return false;
        }

        return true;
    }

    private void PruneQueuedOrders(World world)
    {
        foreach (TurnState state in _turns.Values.ToArray())
        {
            if (state.Phase != TurnPhase.Queued)
            {
                continue;
            }

            if (world.Characters.TryResolveNext(state.Actor, out int actorSlot)
                && world.Characters.Cold(actorSlot) is { } actor
                && actor.SecondList.Contains(state.Order))
            {
                continue;
            }

            FinishTurn(world, actorSlot, state, "order-removed", turned: false, endTask: false);
        }
    }

    OrderCheck IOrderOwner.CanRun(World world, int slot, OrderEntry order)
    {
        CharacterId actorId = world.Characters.IdOf(slot);
        if (!_turns.TryGetValue(actorId, out TurnState? state)
            || !ReferenceEquals(state.Order, order))
        {
            return OrderCheck.Gone;
        }
        if (state.Phase != TurnPhase.Queued)
        {
            return OrderCheck.Run;
        }

        CharacterCold? actor = world.Characters.Cold(slot);
        MedicalState? actorMedical = actor?.Medical;
        if (actor is null
            || actorMedical is null
            || actor.InCombat
            || actor.Fleeing
            || actor.IsImprisoned
            || actor.Gunning is not null)
        {
            return OrderCheck.Blocked();
        }

        if (!world.Characters.TryResolveNext(state.Target, out int targetSlot)
            || world.Characters.Cold(targetSlot) is not { } target
            || target.Medical is not { } targetMedical
            || !ValidateTurnState(
                world,
                slot,
                targetSlot,
                actor,
                actorMedical,
                target,
                targetMedical,
                requireFullHunger: true,
                requireReach: true,
                out _))
        {
            return OrderCheck.Gone;
        }
        return OrderCheck.Run;
    }

    void IOrderOwner.Start(World world, int slot, OrderEntry order)
    {
        CharacterId actorId = world.Characters.IdOf(slot);
        if (!_turns.TryGetValue(actorId, out TurnState? state)
            || !ReferenceEquals(state.Order, order)
            || state.Phase != TurnPhase.Queued)
        {
            return;
        }

        if (!world.Characters.TryResolveNext(state.Target, out int targetSlot)
            || world.Characters.Cold(slot) is not { } actor
            || actor.Medical is not { } actorMedical
            || world.Characters.Cold(targetSlot) is not { } target
            || target.Medical is not { } targetMedical)
        {
            FinishTurn(world, slot, state, "missing-character-or-state", turned: false, endTask: false);
            return;
        }

        if (!ValidateTurnState(
                world,
                slot,
                targetSlot,
                actor,
                actorMedical,
                target,
                targetMedical,
                requireFullHunger: true,
                requireReach: true,
                out string reason))
        {
            FinishTurn(world, slot, state, $"revalidation-failed:{reason}", turned: false, endTask: false);
            return;
        }

        var request = new TaskRequest(CharacterTask.GoTo, TurnRow, TaskSource.Job)
        {
            Target = state.Target,
            Point = world.Characters.Next[targetSlot].Position,
            Job = -1,
        };
        StartResult result = TaskStart.Start(world, slot, request);
        if (result != StartResult.Started)
        {
            FinishTurn(world, slot, state, $"start-refused:{result}", turned: false, endTask: false);
        }
    }

    bool IOrderSteps.Between(World world, int slot, OrderEntry order)
    {
        CharacterId actorId = world.Characters.IdOf(slot);
        return _turns.TryGetValue(actorId, out TurnState? state)
            && ReferenceEquals(state.Order, order)
            && state.Phase != TurnPhase.Queued;
    }

    private void Started(World world, int actorSlot, in TaskRequest request)
    {
        CharacterId actorId = world.Characters.IdOf(actorSlot);
        if (!_turns.TryGetValue(actorId, out TurnState? state)
            || state.Phase != TurnPhase.Queued
            || !state.Target.Equals(request.Target))
        {
            return;
        }

        state.Phase = TurnPhase.Approaching;
        state.NextApproachTick = 0;
        MovementSystem? movement = world.SystemOf<MovementSystem>();
        if (request.Task == CharacterTask.GoTo && movement is not null)
        {
            ((ITaskHandler)movement).Start(world, actorSlot, request);
            if (world.Characters.Cold(actorSlot) is { } actor)
            {
                actor.WalkEnd = WalkEnd.None;
            }
        }
        _lastResult = FormattableString.Invariant(
            $"approaching:actor={actorId};target={state.Target};tick={world.Tick}");
    }

    private void Ended(World world, int actorSlot, TaskEnd reason)
    {
        CharacterId actorId = world.Characters.IdOf(actorSlot);
        if (!_turns.TryGetValue(actorId, out TurnState? state))
        {
            return;
        }
        FinishTurn(world, actorSlot, state, reason.ToString(), turned: false, endTask: false);
    }

    private void UpdateApproach(
        World world,
        int actorSlot,
        TurnState state,
        CharacterCold actor,
        CharacterCold target,
        int targetSlot)
    {
        MedicalState? actorMedical = actor.Medical;
        MedicalState? targetMedical = target.Medical;
        if (actorMedical is null || targetMedical is null)
        {
            FinishTurn(world, actorSlot, state, "interrupted:missing-state", turned: false, endTask: true);
            return;
        }
        if (!ValidateTurnState(
                world,
                actorSlot,
                targetSlot,
                actor,
                actorMedical,
                target,
                targetMedical,
                requireFullHunger: true,
                requireReach: false,
                out string reason))
        {
            FinishTurn(world, actorSlot, state, "interrupted:revalidation-failed:" + reason, turned: false, endTask: true);
            return;
        }

        if (actor.WalkEnd == WalkEnd.Failed)
        {
            FinishTurn(world, actorSlot, state, "interrupted:approach-failed", turned: false, endTask: true);
            return;
        }

        CharacterHot targetHot = world.Characters.Next[targetSlot];
        if (DistanceXz(world.Characters.Next[actorSlot].Position, targetHot.Position) <= ApproachReach)
        {
            BeginDraining(world, actorSlot, state, actor, target, targetSlot);
            return;
        }

        if (actor.Running is { Task: CharacterTask.GoTo } running
            && running.Row == TurnRow
            && actor.WalkEnd == WalkEnd.None)
        {
            return;
        }

        if (world.Tick < state.NextApproachTick)
        {
            return;
        }
        state.NextApproachTick = world.Tick + RetryApproachTicks;
        MovementSystem? movement = world.SystemOf<MovementSystem>();
        if (movement is null)
        {
            FinishTurn(world, actorSlot, state, "interrupted:no-movement-system", turned: false, endTask: true);
            return;
        }

        var request = new TaskRequest(CharacterTask.GoTo, TurnRow, TaskSource.Job)
        {
            Target = state.Target,
            Point = targetHot.Position,
            Job = -1,
        };
        ((ITaskHandler)movement).Start(world, actorSlot, request);
        actor.WalkEnd = WalkEnd.None;
    }

    private void BeginDraining(
        World world,
        int actorSlot,
        TurnState state,
        CharacterCold actor,
        CharacterCold target,
        int targetSlot)
    {
        MedicalState? actorMedical = actor.Medical;
        MedicalState? targetMedical = target.Medical;
        if (actorMedical is null || targetMedical is null)
        {
            FinishTurn(world, actorSlot, state, "interrupted:missing-state", turned: false, endTask: true);
            return;
        }
        if (!ValidateTurnState(
                world,
                actorSlot,
                targetSlot,
                actor,
                actorMedical,
                target,
                targetMedical,
                requireFullHunger: true,
                requireReach: false,
                out string reason))
        {
            FinishTurn(world, actorSlot, state, "interrupted:revalidation-failed:" + reason, turned: false, endTask: true);
            return;
        }

        MovementSystem? movement = world.SystemOf<MovementSystem>();
        if (movement is null)
        {
            FinishTurn(world, actorSlot, state, "interrupted:no-movement-system", turned: false, endTask: true);
            return;
        }

        var idle = new TaskRequest(CharacterTask.Idle, TurnRow, TaskSource.Job)
        {
            Target = state.Target,
            Job = -1,
        };
        ((ITaskHandler)movement).Start(world, actorSlot, idle);
        CharacterCold? current = world.Characters.Cold(actorSlot);
        if (current?.Running is { } running
            && running.Row == TurnRow
            && running.Source == TaskSource.Job)
        {
            current.Running = running with { Task = CharacterTask.Idle };
        }

        state.Phase = TurnPhase.Draining;
        state.DrainSeconds = 0;
        state.DrainedHunger = 0;
        state.DrainedBlood = 0;
        _startedRituals++;
        state.AppliedClip = VampireFeedSystem.ShowFeedingClip(world, actor);
        _lastResult = FormattableString.Invariant(
            $"ritual-started:actor={state.Actor};target={state.Target};tick={world.Tick}");
    }

    private void UpdateDraining(
        World world,
        int actorSlot,
        TurnState state,
        CharacterCold actor,
        MedicalState actorMedical,
        CharacterCold target,
        MedicalState targetMedical,
        int targetSlot)
    {
        if (actor.Running?.Row != TurnRow)
        {
            FinishTurn(world, actorSlot, state, "interrupted:task-no-longer-running", turned: false, endTask: false);
            return;
        }

        if (!ValidateTurnState(
                world,
                actorSlot,
                targetSlot,
                actor,
                actorMedical,
                target,
                targetMedical,
                requireFullHunger: false,
                requireReach: true,
                out string reason))
        {
            FinishTurn(
                world,
                actorSlot,
                state,
                "interrupted:revalidation-failed:" + reason,
                turned: false,
                endTask: true);
            return;
        }

        double dt = Math.Max(0.0, world.TickSeconds);
        state.DrainSeconds = Math.Min(
            VampireTurningRules.RitualSeconds,
            state.DrainSeconds + dt);
        float desired = (float)(
            VampireTurningRules.HungerCost
            * state.DrainSeconds
            / VampireTurningRules.RitualSeconds);
        float delta = desired - state.DrainedHunger;
        if (delta > 0f)
        {
            if (actorMedical.Hunger + HungerEpsilon < delta)
            {
                FinishTurn(world, actorSlot, state, "interrupted:hunger-exhausted", turned: false, endTask: true);
                return;
            }
            actorMedical.Hunger = Math.Max(0f, actorMedical.Hunger - delta);
            state.DrainedHunger = desired;
        }

        float desiredBlood = (float)(
            VampireTurningRules.BloodCost
            * state.DrainSeconds
            / VampireTurningRules.RitualSeconds);
        float bloodDelta = desiredBlood - state.DrainedBlood;
        if (bloodDelta > 0f)
        {
            if (actorMedical.Blood + HungerEpsilon < bloodDelta)
            {
                FinishTurn(world, actorSlot, state, "interrupted:blood-exhausted", turned: false, endTask: true);
                return;
            }
            actorMedical.Blood = Math.Max(0f, actorMedical.Blood - bloodDelta);
            state.DrainedBlood = desiredBlood;
        }

        state.AppliedClip = VampireFeedSystem.ShowFeedingClip(world, actor);
        if (state.DrainSeconds + TimeEpsilon < VampireTurningRules.RitualSeconds)
        {
            return;
        }

        if (!CommitTurn(
                world,
                actorSlot,
                targetSlot,
                state,
                actor,
                target,
                out string result))
        {
            FinishTurn(world, actorSlot, state, "interrupted:" + result, turned: false, endTask: true);
            return;
        }
        FinishTurn(world, actorSlot, state, result, turned: true, endTask: true);
    }

    private bool CommitTurn(
        World world,
        int actorSlot,
        int targetSlot,
        TurnState state,
        CharacterCold actor,
        CharacterCold target,
        out string result)
    {
        result = "";
        PopulationSystem? population = world.SystemOf<PopulationSystem>();
        if (population is null
            || target.Race is null
            || target.Medical is null)
        {
            result = "missing-commit-state";
            return false;
        }

        string cloneId = VampireRaceIdentity.CloneId(target.Race.StringId);
        CharacterId targetId = state.Target;
        if (_data.Find(cloneId) is not { Type: FcsRecordType.Race })
        {
            result = "no-vampire-clone-race";
            return false;
        }

        if (!CanJoinSquad(world, population, actor, target, out int squadId))
        {
            result = "squad-capacity-or-eligibility";
            return false;
        }

        bool targetWasPlayer = target.IsPlayer;
        SetRaceMethod.Invoke(
            null,
            [world, population.Data, targetId, targetSlot, target, cloneId]);
        if (target.Race is null || !string.Equals(target.Race.StringId, cloneId, StringComparison.Ordinal))
        {
            result = "race-change-failed";
            return false;
        }

        var body = MedicalBody.Of(world, population.Data, targetId);
        if (body is null)
        {
            result = "revive-failed";
            return false;
        }
        (MedicalState revivedMedical, MedicalContext context) = body.Value;
        if (!revivedMedical.Resuscitate(in context))
        {
            result = "revive-failed";
            return false;
        }

        target.DiedTick = -1;
        target.DiedEarlierTicks = 0;
        target.HasFlies = false;
        target.Burst = null;
        if (target.CarriedBy.IsNone && target.InSomething == HeldState.None)
        {
            TaskStart.Stand(world.Characters, targetSlot);
            world.Characters.Next[targetSlot].Velocity = Vector3.Zero;
        }
        string? deadUnique = null;
        if (!target.FormerUnique)
        {
            string? unique = world.Uniques.RecordOf(targetId);
            if (unique is not null)
            {
                // The world-state ledger checks UniqueState: keep this unique
                // recorded Dead even though its original body is now alive and
                // player-owned. Unbinding the handle stops RefreshUniques from
                // calling Freed for a dead entry whose character is a player.
                if (world.Uniques.StateOf(unique) != UniqueState.Dead)
                {
                    world.Uniques.Died(unique, byPlayer: false, target.Faction);
                }
                world.Uniques.Left(targetId);
                target.FormerUnique = true;
                deadUnique = unique;
            }
        }

        if (targetWasPlayer)
        {
            RestoreFromDeadSquadMethod.Invoke(
                null,
                [world, population.Data, targetId, targetSlot, target]);
            PlayerFaction? playerFaction = world.Players.OfCharacter(target);
            if (playerFaction is null)
            {
                result = "player-faction-missing";
                return false;
            }
            int maxSize = SquadManagement.SquadSizeCap(
                world,
                population.Data.Bodies.MaxSquadSize);
            MoveToSquadMethod.Invoke(
                null,
                [
                    world,
                    playerFaction,
                    maxSize,
                    new MoveToSquadCommand(targetId, squadId, -1, false)
                    {
                        Tick = world.Tick,
                    },
                ]);
            if (target.SquadId != squadId)
            {
                result = "squad-move-failed";
                return false;
            }
        }
        else if (!population.JoinPlayerSquad(world, targetId, squadId))
        {
            result = "join-player-squad-refused";
            return false;
        }

        result = FormattableString.Invariant(
            $"turned:actor={state.Actor};target={targetId};race={cloneId};squad={squadId};tick={world.Tick}")
            + (deadUnique is null
                ? ""
                : FormattableString.Invariant(
                    $";unique={deadUnique};uniqueState={world.Uniques.StateOf(deadUnique)};uniqueBound={world.Uniques.RecordOf(targetId) is not null}"));
        return true;
    }

    private void FinishTurn(
        World world,
        int actorSlot,
        TurnState state,
        string why,
        bool turned,
        bool endTask)
    {
        if (!_turns.TryGetValue(state.Actor, out TurnState? current)
            || !ReferenceEquals(current, state))
        {
            return;
        }

        ModClip? clip = state.AppliedClip;
        VampireFeedSystem.ClearFeedingClip(world, actorSlot, ref clip);
        state.AppliedClip = clip;
        _turns.Remove(state.Actor);

        if (actorSlot >= 0
            && world.Characters.TryResolveNext(state.Actor, out int resolved)
            && resolved == actorSlot
            && world.Characters.Cold(actorSlot) is { } actor)
        {
            if (actor.SecondList.Remove(state.Order))
            {
                DecisionSystem.Request(actor);
            }
        }

        if (turned)
        {
            _turned++;
            _lastResult = why;
        }
        else
        {
            _interrupted++;
            _lastResult = FormattableString.Invariant(
                $"interrupted:{why};actor={state.Actor};target={state.Target};tick={world.Tick}");
        }

        if (endTask
            && actorSlot >= 0
            && world.Characters.TryResolveNext(state.Actor, out resolved)
            && resolved == actorSlot
            && world.Characters.Cold(actorSlot)?.Running?.Row == TurnRow)
        {
            TaskStart.End(world, actorSlot, TaskEnd.Done);
        }
    }

    private static bool CanJoinSquad(
        World world,
        PopulationSystem population,
        CharacterCold actor,
        CharacterCold target,
        out int squadId)
    {
        squadId = actor.SquadId;
        Squad? squad = world.Squads.Find(squadId);
        if (squad is null
            || !SquadManagement.IsPlayerSquad(world, squad)
            || target.IsImprisoned)
        {
            return false;
        }
        if (target.IsPlayer)
        {
            if (target.Faction != actor.Faction)
            {
                return false;
            }
            Squad? current = world.Squads.Find(target.SquadId);
            if (current is null || !current.Members.Contains(target.Id))
            {
                return false;
            }
        }

        BodyFactory bodies = population.Data.Bodies;
        if ((!target.IsPlayer || target.SquadId != squadId)
            && squad.Members.Count >= SquadManagement.SquadSizeCap(world, bodies.MaxSquadSize))
        {
            return false;
        }

        if (target.IsPlayer)
        {
            return true;
        }

        PlayerFaction faction = world.Players.Of(squad.Faction) ?? world.Players.Factions[0];
        return squad.Uncounted
            || SquadManagement.CappedHeads(world, faction)
                < SquadManagement.HeadCap(world, faction, bodies.MaxFactionSize);
    }

    private static float DistanceXz(Vector3 a, Vector3 b)
    {
        float dx = a.X - b.X;
        float dz = a.Z - b.Z;
        return MathF.Sqrt((dx * dx) + (dz * dz));
    }

    private sealed class Handler(VampireTurningSystem owner) : ITaskHandler
    {
        public void Start(World world, int slot, in TaskRequest request)
        {
            owner.Started(world, slot, request);
        }

        public void End(World world, int slot, CharacterTask task, TaskEnd reason)
        {
            owner.Ended(world, slot, reason);
        }

        public bool Done(World world, int slot, CharacterTask task)
        {
            CharacterId id = world.Characters.IdOf(slot);
            return !owner._turns.TryGetValue(id, out TurnState? state)
                || state.Phase == TurnPhase.Queued;
        }
    }
}
