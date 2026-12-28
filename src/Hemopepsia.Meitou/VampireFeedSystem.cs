using System.Numerics;
using Hemopepsia.Core;
using Meitou.Data;
using Meitou.Data.Gameplay.Ai;
using Meitou.Data.Gameplay.Bodies;
using Meitou.Simulation;
using Meitou.Simulation.Ai;
using Meitou.Simulation.Aggro;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Carrying;
using Meitou.Simulation.Carriers;
using Meitou.Simulation.Combat;
using Meitou.Simulation.Crime;
using Meitou.Simulation.Dialogue;
using Meitou.Simulation.Locks;
using Meitou.Simulation.Movement;
using Meitou.Simulation.Population;

namespace Hemopepsia.Meitou;

/// <summary>The Feed action's one-character task, blood transfer and crime reporting.</summary>
internal sealed class VampireFeedSystem : ITickSystem, ITaskOwner, IWorldReady, ICharacterDeathObserver
{
    public const int RowNumber = 1000;
    public static readonly TaskType Row = (TaskType)RowNumber;
    private const float FeedReach = 3.0f;
    private const long CrimeRefreshTicks = 15;
    private const long RetryApproachTicks = 15;
    private const string FeedingClipName = "medic";
    private const long MaxPendingCreditTicks = 300;

    private enum FeedPhase
    {
        Approaching,
        Feeding,
    }

    private sealed class ActiveFeed(CharacterId actor, CharacterId target)
    {
        public CharacterId Actor { get; } = actor;
        public CharacterId Target { get; } = target;
        public FeedPhase Phase { get; set; } = FeedPhase.Approaching;
        public float Capacity { get; set; }
        public float StartBlood { get; set; }
        public long StartTick { get; set; }
        public long NextCrimeTick { get; set; }
        public long NextApproachTick { get; set; }
        public bool NeedsKidnapRoll { get; set; }
        public ModClip? AppliedClip { get; set; }
        public string StopReason { get; set; } = "";
    }

    private sealed class PendingKillCredit(CharacterId actor, float capacity, long sinceTick)
    {
        public CharacterId Actor { get; } = actor;
        public float Capacity { get; } = capacity;
        public long SinceTick { get; } = sinceTick;
    }

    private readonly GameDatabase _data;
    private readonly RngPurpose _purpose;
    private readonly Dictionary<int, ActiveFeed> _active = new();
    private readonly Dictionary<CharacterId, PendingKillCredit> _pendingKillCredit = new();
    private int _started;
    private int _completed;
    private int _failedRolls;
    private int _deathReports;
    private int _attributedDeaths;
    private string _lastEvent = "none";
    private float _lastChance;
    private float _lastRoll = -1f;
    private float _lastBlood;

    public VampireFeedSystem(GameDatabase data, RngPurpose purpose)
    {
        _data = data;
        _purpose = purpose;
        HemopepsiaRuntime.Feed = this;
    }

    public void Ready(World world, bool fromSave)
    {
        VampireCreation.OnWorldReady(world, fromSave, _data);
    }

    public void RegisterTasks(TaskHandlers tasks)
    {
        tasks.Register(Row, new Handler(this));
    }

    public void Inputs(World world, IReadOnlyList<SimCommand> commands)
    {
        foreach (SimCommand command in commands)
        {
            if (command is StartFeedCommand start)
            {
                StartTask(world, start);
            }
        }
    }

    public void SlowWorld(World world)
    {
        VampireCreation.Tick(world, _data);
        PrunePendingKillCredits(world);
        if (_active.Count == 0)
        {
            return;
        }

        foreach ((int actorSlot, ActiveFeed feed) in _active.ToArray())
        {
            if (!TryResolve(world, actorSlot, feed.Actor, out CharacterCold? actor, out CharacterHot actorHot))
            {
                RemoveWithoutEnding(world, actorSlot, "actor-gone");
                continue;
            }

            MedicalState? actorMedical = actor!.Medical;
            if (actorMedical is null || actorMedical.Dead)
            {
                RemoveWithoutEnding(world, actorSlot, "actor-dead");
                continue;
            }

            if (!VampireRaceCatalog.IsVampire(actor.Race))
            {
                Finish(world, actorSlot, "actor-no-longer-vampire");
                continue;
            }

            if (!world.Characters.TryResolveNext(feed.Target, out int targetSlot))
            {
                Finish(world, actorSlot, "target-gone");
                continue;
            }

            CharacterCold? target = world.Characters.Cold(targetSlot);
            MedicalState? targetMedical = target?.Medical;
            if (target is null || targetMedical is null)
            {
                Finish(world, actorSlot, "target-has-no-medical-state");
                continue;
            }

            if (feed.Phase == FeedPhase.Approaching)
            {
                UpdateApproach(world, actorSlot, feed, actor, actorHot, target, targetSlot);
            }
            else
            {
                UpdateFeeding(world, actorSlot, feed, actor, actorHot, actorMedical, target, targetMedical);
            }
        }
    }

    public void Died(World world, in CharacterDeath death)
    {
        _deathReports++;
        _lastEvent = FormattableString.Invariant(
            $"death:{death.Victim};cause={death.Cause};tick={death.Tick};killer={death.Killer};killerFaction={death.KillerFaction};reports={_deathReports};credited={_attributedDeaths}");
    }

    /// <summary>
    /// Claims a lethal-drain victim just before DeathObservers.Report builds
    /// the event and before CombatSystem.Died applies the normal kill credit.
    /// Returns the actor in the native event's Killer field as well.
    /// </summary>
    internal void ClaimDrainKillCredit(World world, int slot, ref CharacterId killer)
    {
        CharacterId victimId = world.Characters.IdOf(slot);
        if (!_pendingKillCredit.TryGetValue(victimId, out PendingKillCredit? credit))
        {
            return;
        }

        _pendingKillCredit.Remove(victimId);
        CharacterCold? victim = world.Characters.Cold(slot);
        MedicalState? medical = victim?.Medical;
        if (victim is null
            || medical is null
            || !medical.Dead
            || !medical.DeathUnreported
            || medical.DeathCharged
            || medical.Cause != DeathCause.BloodLoss
            || !killer.IsNone)
        {
            return;
        }

        if (!world.Characters.TryResolveNext(credit.Actor, out int actorSlot)
            || actorSlot == slot
            || world.Characters.Cold(actorSlot) is not { } actor
            || !actor.IsPlayer)
        {
            return;
        }

        // Leave DeathCharged false: that is what makes CombatSystem.Died
        // resolve this killer and run the native faction, memory and unique
        // consequences once.
        victim.DefeatedBy = credit.Actor;
        killer = credit.Actor;
        _attributedDeaths++;
        _lastEvent = FormattableString.Invariant(
            $"drain-kill-credit:actor={credit.Actor};target={victimId};tick={world.Tick}");
    }

    private void PrunePendingKillCredits(World world)
    {
        foreach ((CharacterId victimId, PendingKillCredit credit) in _pendingKillCredit.ToArray())
        {
            bool stale = !world.Characters.TryResolveNext(victimId, out int slot)
                || world.Characters.Cold(slot)?.Medical is not { } medical
                || medical.Dead
                || medical.Blood >= -credit.Capacity
                || world.Tick - credit.SinceTick > MaxPendingCreditTicks;
            if (stale)
            {
                _pendingKillCredit.Remove(victimId);
            }
        }
    }

    public string Describe()
    {
        ActiveFeed? first = _active.Values.FirstOrDefault();
        string firstText = first is null
            ? "none"
            : FormattableString.Invariant(
                $"{first.Phase};{first.Target};capacity={first.Capacity:F3};startBlood={first.StartBlood:F3}");
        string counts = FormattableString.Invariant(
            $"active={_active.Count};first=[{firstText}];started={_started};completed={_completed};failedRolls={_failedRolls};credited={_attributedDeaths}");
        return counts + FormattableString.Invariant(
            $";chance={_lastChance:F1};roll={_lastRoll:F1};blood={_lastBlood:F4};last=[{_lastEvent}]");
    }

    private void StartTask(World world, StartFeedCommand command)
    {
        if (!world.Characters.TryResolveNext(command.Actor, out int actorSlot)
            || !world.Characters.TryResolveNext(command.Target, out int targetSlot))
        {
            _lastEvent = "start-rejected:missing-character";
            return;
        }

        CharacterCold? actor = world.Characters.Cold(actorSlot);
        CharacterCold? target = world.Characters.Cold(targetSlot);
        MedicalState? actorMedical = actor?.Medical;
        MedicalState? targetMedical = target?.Medical;
        if (actor is null
            || target is null
            || actorMedical is null
            || targetMedical is null
            || actor.Id.Equals(command.Target)
            || !actor.IsPlayer
            || !VampireRaceCatalog.IsVampire(actor.Race)
            || actorMedical.Dead
            || actorMedical.Incapacitated)
        {
            _lastEvent = "start-rejected:actor";
            return;
        }

        if (!IsEligibleTarget(world, actorSlot, targetSlot, target, targetMedical, out _))
        {
            _lastEvent = "start-rejected:target-eligibility";
            return;
        }

        _lastEvent = FormattableString.Invariant(
            $"start-requested:actor={command.Actor};target={command.Target}");
        Vector3 targetPoint = world.Characters.Next[targetSlot].Position;
        var request = new TaskRequest(CharacterTask.GoTo, Row, TaskSource.Order)
        {
            Target = command.Target,
            Point = targetPoint,
            Detail = command.NeedsKidnapRoll,
        };
        StartResult result = TaskStart.Start(world, actorSlot, request);
        if (result != StartResult.Started)
        {
            _lastEvent = FormattableString.Invariant($"start-refused:{result};target={command.Target}");
        }
    }

    private void Started(World world, int actorSlot, in TaskRequest request)
    {
        CharacterId actor = world.Characters.IdOf(actorSlot);
        var feed = new ActiveFeed(actor, request.Target)
        {
            StartTick = world.Tick,
            NeedsKidnapRoll = request.Detail is true,
        };
        _active[actorSlot] = feed;
        _started++;
        _lastEvent = FormattableString.Invariant($"approaching:actor={actor};target={request.Target}");

        MovementSystem? movement = world.SystemOf<MovementSystem>();
        if (request.Task == CharacterTask.GoTo && movement is not null)
        {
            ((ITaskHandler)movement).Start(world, actorSlot, request);
            CharacterCold? actorCold = world.Characters.Cold(actorSlot);
            if (actorCold is not null)
            {
                actorCold.WalkEnd = WalkEnd.None;
            }
        }
    }

    private void Ended(World world, int actorSlot, TaskEnd reason)
    {
        if (!_active.Remove(actorSlot, out ActiveFeed? feed))
        {
            return;
        }

        string why = feed.StopReason.Length > 0 ? feed.StopReason : reason.ToString();
        ClearFeedingClip(world, actorSlot, feed);
        _lastEvent = FormattableString.Invariant(
            $"ended:{reason};why={why};tick={world.Tick};blood={_lastBlood:F4}");
    }

    private void UpdateApproach(
        World world,
        int actorSlot,
        ActiveFeed feed,
        CharacterCold actor,
        CharacterHot actorHot,
        CharacterCold target,
        int targetSlot)
    {
        if (actor.WalkEnd == WalkEnd.Failed)
        {
            Finish(world, actorSlot, "approach-failed");
            return;
        }

        CharacterHot targetHot = world.Characters.Next[targetSlot];
        float distance = DistanceXz(actorHot.Position, targetHot.Position);
        if (distance <= FeedReach)
        {
            TryBeginFeeding(world, actorSlot, feed, actor, target, targetSlot);
            return;
        }

        if (actor.Running?.Row == Row && actor.WalkEnd == WalkEnd.None)
        {
            return;
        }

        if (world.Tick < feed.NextApproachTick)
        {
            return;
        }

        feed.NextApproachTick = world.Tick + RetryApproachTicks;
        MovementSystem? movement = world.SystemOf<MovementSystem>();
        if (movement is null)
        {
            Finish(world, actorSlot, "no-movement-system");
            return;
        }

        var request = new TaskRequest(CharacterTask.GoTo, Row, TaskSource.Order)
        {
            Target = feed.Target,
            Point = targetHot.Position,
        };
        ((ITaskHandler)movement).Start(world, actorSlot, request);
        actor.WalkEnd = WalkEnd.None;
    }

    private void TryBeginFeeding(
        World world,
        int actorSlot,
        ActiveFeed feed,
        CharacterCold actor,
        CharacterCold target,
        int targetSlot)
    {
        MedicalState? targetMedical = target.Medical;
        if (targetMedical is null
            || !IsEligibleTarget(world, actorSlot, targetSlot, target, targetMedical, out float capacity))
        {
            Finish(world, actorSlot, "target-no-longer-eligible");
            return;
        }

        bool dead = targetMedical.Dead;
        bool animal = target.Animal is not null;
        if (VampireFeedPolicy.NeedsKidnapRoll(dead, animal, feed.NeedsKidnapRoll))
        {
            float chance = CarrySystem.KidnapChance(world, actorSlot, targetSlot);
            if (chance < 0f)
            {
                Finish(world, actorSlot, "target-no-longer-eligible");
                return;
            }

            CharacterId actorId = world.Characters.IdOf(actorSlot);
            ulong roll = Rng.Hash(world.Seed, Rng.Key(actorId), _purpose, (ulong)world.Tick);
            _lastChance = chance;
            _lastRoll = Rng.Float(roll) * 100f;
            if (_lastRoll > chance)
            {
                _failedRolls++;
                TriggerFailedKidnap(world, actorSlot, targetSlot, target, actor);
                Finish(world, actorSlot, "failed-kidnap-roll");
                return;
            }
        }
        else
        {
            _lastChance = 100f;
            _lastRoll = 0f;
        }

        world.SystemOf<VampirismSystem>()?.AwardSuccessfulFeed(world, actorSlot, targetSlot);

        feed.Capacity = capacity;
        feed.StartBlood = targetMedical.Blood;
        feed.StartTick = world.Tick;
        feed.NextCrimeTick = world.Tick;
        feed.NextApproachTick = 0;
        feed.Phase = FeedPhase.Feeding;
        _lastBlood = targetMedical.Blood;
        _lastEvent = FormattableString.Invariant(
            $"feeding-started:actor={feed.Actor};target={feed.Target};capacity={capacity:F3};blood={targetMedical.Blood:F4};chance={_lastChance:F1};roll={_lastRoll:F1}");

        MovementSystem? movement = world.SystemOf<MovementSystem>();
        if (movement is not null)
        {
            var idle = new TaskRequest(CharacterTask.Idle, Row, TaskSource.Order)
            {
                Target = feed.Target,
            };
            ((ITaskHandler)movement).Start(world, actorSlot, idle);
        }

        bool feedingIsCriminal = MarkAssault(world, actorSlot, targetSlot, target);
        if (!feedingIsCriminal)
        {
            VampireWitnessRemarks.TryReact(world, actorSlot, targetSlot, actor, _purpose);
        }
    }

    private void UpdateFeeding(
        World world,
        int actorSlot,
        ActiveFeed feed,
        CharacterCold actor,
        CharacterHot actorHot,
        MedicalState actorMedical,
        CharacterCold target,
        MedicalState targetMedical)
    {
        if (actor.Running?.Row != Row)
        {
            RemoveWithoutEnding(world, actorSlot, "task-no-longer-running");
            return;
        }

        if (!world.Characters.TryResolveNext(feed.Target, out int targetSlot))
        {
            Finish(world, actorSlot, "target-gone");
            return;
        }

        CharacterHot targetHot = world.Characters.Next[targetSlot];
        if (DistanceXz(actorHot.Position, targetHot.Position) > FeedReach + 1f)
        {
            Finish(world, actorSlot, "target-out-of-reach");
            return;
        }

        if (targetMedical.Blood < -feed.Capacity)
        {
            Finish(world, actorSlot, "target-already-depleted");
            return;
        }

        var clip = new ModClip(FeedingClipName, world.Tick + 1);
        actor.ModClip = clip;
        feed.AppliedClip = clip;

        double tickSeconds = world.TickSeconds;
        targetMedical.Blood -= (float)VampireFeedingRules.BloodDrainPerTick(feed.Capacity, tickSeconds);
        _lastBlood = targetMedical.Blood;
        actorMedical.Hunger = VampireFeedingRules.AddHunger(actorMedical.Hunger, tickSeconds);

        if (world.Tick >= feed.NextCrimeTick)
        {
            feed.NextCrimeTick = world.Tick + CrimeRefreshTicks;
            MarkAssault(world, actorSlot, targetSlot, target);
        }

        if (targetMedical.Blood < -feed.Capacity)
        {
            if (VampireFeedPolicy.ShouldCreditDrainKill(
                    targetMedical.Dead,
                    targetMedical.Blood,
                    feed.Capacity))
            {
                _pendingKillCredit[target.Id] =
                    new PendingKillCredit(actor.Id, feed.Capacity, world.Tick);
            }
            Finish(world, actorSlot, "depleted");
        }
    }

    private static bool IsEligibleTarget(
        World world,
        int actorSlot,
        int targetSlot,
        CharacterCold target,
        MedicalState medical,
        out float capacity)
    {
        capacity = BloodCapacity(target, medical);
        bool organic = target.Race is not null && !target.Race.IsRobot;
        bool dead = medical.Dead;
        bool animal = target.Animal is not null;
        bool unconscious = medical.Unconscious;
        bool bloodRemaining = VampireFeedingRules.HasBloodRemaining(medical.Blood, capacity);
        CharacterId actorId = world.Characters.IdOf(actorSlot);
        CharacterId targetId = world.Characters.IdOf(targetSlot);
        CharacterCold? actor = world.Characters.Cold(actorSlot);
        bool friendlyOrPlayer = target.IsPlayer
            || (actor is not null && target.Faction == actor.Faction)
            || world.RegardsFriendly(targetId, actorId);
        bool canPickUp = (CharacterFacts.Down(target) || CarrySystem.Asleep(world.Characters, targetSlot))
            && target.CarriedBy.IsNone
            && !target.IsImprisoned;

        return VampireFeedPolicy.IsEligibleTarget(
            organic,
            dead,
            animal,
            unconscious,
            bloodRemaining,
            canPickUp,
            friendlyOrPlayer);
    }

    private static float BloodCapacity(CharacterCold target, MedicalState medical)
    {
        if (target.Race is null)
        {
            return 0f;
        }

        CharacterStats? stats = target.Stats;
        float strength = stats?.Strength ?? 50f;
        bool hasStats = stats is not null && medical.HasStatsObject;
        return MedicalState.BloodCapacity(target.Race, strength, hasStats, medical.ScaleK, medical.ScaleZ);
    }

    /// <summary>Returns true when the feeder is criminal after marking Assault.</summary>
    private static bool MarkAssault(World world, int actorSlot, int targetSlot, CharacterCold target)
    {
        CrimeSystem? crimes = world.SystemOf<CrimeSystem>();
        if (crimes is null)
        {
            return true;
        }

        // Use both the ordinary combat-assault entry and the same pending Assault
        // code directly, so a dead or animal target still produces the standard
        // witnessed-assault state instead of failing the living-victim checks.
        bool alreadyCriminal = world.Characters.Cold(actorSlot)?.Pending is not null;
        crimes.Assault(world, actorSlot, targetSlot);
        CharacterId targetId = world.Characters.IdOf(targetSlot);
        bool assaultPending = crimes.SetPending(
            world,
            actorSlot,
            CrimeCode.Assault,
            target.Faction,
            targetId,
            3f);
        return assaultPending || alreadyCriminal;
    }

    private static void TriggerFailedKidnap(
        World world,
        int actorSlot,
        int targetSlot,
        CharacterCold target,
        CharacterCold actor)
    {
        CharacterId actorId = world.Characters.IdOf(actorSlot);
        CharacterId targetId = world.Characters.IdOf(targetSlot);
        DialogueSystem? dialogue = world.SystemOf<DialogueSystem>();
        CrimeSystem? crimes = world.SystemOf<CrimeSystem>();
        AggroSystem? aggro = world.SystemOf<AggroSystem>();

        dialogue?.TagEnemy(world, targetSlot, actorSlot);
        crimes?.SetPending(world, actorSlot, CrimeCode.Kidnapping, target.Faction, targetId, 3f);
        CampaignTown town = CrimeSystem.StandingTown(world, targetSlot);
        crimes?.TownAlarm(world, actorSlot, town, CrimeCode.Kidnapping, target.Faction);
        actor.RecentlyWanted = 250f;
        if (dialogue is not null && target.SquadId >= 0)
        {
            dialogue.Memory.Remember(world, target.SquadId, actorId, 1);
        }

        world.Defer(new DialogueEvent(targetId, actorId, 8) { Tick = world.Tick + 1 });
        aggro?.Alarm(world, targetId, actorId);
        if (!CarrySystem.Asleep(world.Characters, targetSlot))
        {
            return;
        }

        if (target.InSomething == HeldState.Bed)
        {
            world.Fixtures.LeaveBed(world, targetId);
        }

        world.SystemOf<CombatSystem>()?.BodyOrders.OutOfBed(world, targetSlot);
        if (world.Characters.Next[targetSlot].Task == (byte)CharacterTask.Sleep)
        {
            TaskStart.Stand(world.Characters, targetSlot);
        }

        aggro?.Threaten(world, targetSlot, actorSlot);
        dialogue?.TagEnemy(world, targetSlot, actorSlot);
        DecisionSystem.Request(target);
        if (target.Ai is { } mind)
        {
            mind.Replan = true;
        }
    }

    private void Finish(World world, int actorSlot, string why)
    {
        if (!_active.TryGetValue(actorSlot, out ActiveFeed? feed))
        {
            return;
        }

        feed.StopReason = why;
        ClearFeedingClip(world, actorSlot, feed);
        if (why == "depleted")
        {
            _completed++;
        }
        if (world.Characters.TryResolveNext(feed.Actor, out int resolvedActor)
            && resolvedActor == actorSlot
            && world.Characters.Cold(actorSlot)?.Running?.Row == Row)
        {
            TaskStart.End(world, actorSlot, TaskEnd.Done);
        }

        if (_active.Remove(actorSlot))
        {
            _lastEvent = FormattableString.Invariant($"finished:why={why};tick={world.Tick};blood={_lastBlood:F4}");
        }
    }

    private void RemoveWithoutEnding(World world, int actorSlot, string why)
    {
        if (_active.Remove(actorSlot, out ActiveFeed? feed))
        {
            ClearFeedingClip(world, actorSlot, feed);
            _lastEvent = $"removed:{why}";
        }
    }

    private static void ClearFeedingClip(World world, int actorSlot, ActiveFeed feed)
    {
        if (feed.AppliedClip is not { } applied)
        {
            return;
        }

        if (world.Characters.Cold(actorSlot) is { } actor && actor.ModClip == applied)
        {
            actor.ModClip = null;
        }

        feed.AppliedClip = null;
    }

    private static bool TryResolve(
        World world,
        int slot,
        CharacterId expected,
        out CharacterCold? cold,
        out CharacterHot hot)
    {
        cold = null;
        hot = default;
        if (!world.Characters.TryResolveNext(expected, out int resolved) || resolved != slot)
        {
            return false;
        }

        cold = world.Characters.Cold(slot);
        if (cold is null)
        {
            return false;
        }

        hot = world.Characters.Next[slot];
        return true;
    }

    private static float DistanceXz(Vector3 a, Vector3 b)
    {
        float dx = a.X - b.X;
        float dz = a.Z - b.Z;
        return MathF.Sqrt((dx * dx) + (dz * dz));
    }

    private sealed class Handler(VampireFeedSystem owner) : ITaskHandler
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
            return !owner._active.ContainsKey(slot);
        }
    }
}
