using System.IO;
using System.Numerics;
using System.Text;
using Hemopepsia.Core;
using Meitou.Data;
using Meitou.Data.Gameplay.Ai;
using Meitou.Data.Gameplay.Bodies;
using Meitou.Modding;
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
using Meitou.Simulation.Player;
using Meitou.Simulation.Population;
using Meitou.Simulation.Production;

namespace Hemopepsia.Meitou;

/// <summary>The Feed action's one-character task, blood transfer and crime reporting.</summary>
internal sealed class VampireFeedSystem : ITickSystem, ITaskOwner, IWorldReady, ICharacterDeathObserver, IChooserOwner,
    IOrderOwner, IOrderSteps, IModSaveData
{
    public const int RowNumber = 1000;
    public static readonly TaskType Row = (TaskType)RowNumber;
    internal const float FeedReach = 10.0f;
    private const long CrimeRefreshTicks = 15;
    private const long RetryApproachTicks = 15;
    internal const string FeedingClipName = "medic";
    private const long MaxPendingCreditTicks = 300;
    private const long FatalBiteMarkerTicks = 300;
    private const long AutoScanIntervalTicks = 15;
    private const long AutoFailureCooldownTicks = 300;
    private const uint FeedSaveMagic = 0x484D464Au;
    private const int FeedSaveVersion = 1;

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
        public bool OneShot { get; set; }
        public bool Automatic { get; set; }
        public bool PrisonerRemarked { get; set; }
        public ModClip? AppliedClip { get; set; }
        public string StopReason { get; set; } = "";
    }

    private sealed class FeedIntent(CharacterId target, bool needsKidnapRoll)
    {
        public CharacterId Target { get; } = target;
        public bool NeedsKidnapRoll { get; } = needsKidnapRoll;
    }

    private sealed class OneShotFeed(FeedIntent intent, OrderEntry order, bool automatic)
    {
        public FeedIntent Intent { get; } = intent;
        public OrderEntry Order { get; } = order;
        public bool Automatic { get; } = automatic;
    }

    private sealed class PermanentFeedIntent(
        CharacterId target,
        bool needsKidnapRoll,
        LastingId actorLasting,
        LastingId targetLasting)
    {
        public CharacterId Target { get; } = target;
        public bool NeedsKidnapRoll { get; } = needsKidnapRoll;
        public LastingId ActorLasting { get; } = actorLasting;
        public LastingId TargetLasting { get; } = targetLasting;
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
    private readonly Dictionary<(CharacterId Actor, CharacterId Target), PermanentFeedIntent> _jobIntents = new();
    private readonly Dictionary<CharacterId, OneShotFeed> _oneShots = new();
    private readonly List<(LastingId Actor, LastingId Target, bool NeedsKidnapRoll)> _loadedJobIntents = new();
    private readonly Dictionary<CharacterId, PendingKillCredit> _pendingKillCredit = new();
    private readonly Dictionary<CharacterId, long> _fatalBiteVictims = new();
    private readonly Dictionary<CharacterId, long> _autoRetryAt = new();
    private long _nextAutoScanTick;
    private int _started;
    private int _completed;
    private int _failedRolls;
    private int _deathReports;
    private int _attributedDeaths;
    private int _jobChecks;
    private int _jobStarts;
    private int _autoQueued;
    private int _autoStarted;
    private int _autoFullStops;
    private string _lastAutoEvent = "none";
    private string _lastEvent = "none";
    private string _lastJobDecision = "none";
    private string _lastRestore = "none";
    private float _lastChance;
    private float _lastRoll = -1f;
    private float _lastBlood;
    private int _prisonerRemarks;

    public VampireFeedSystem(GameDatabase data, RngPurpose purpose)
    {
        _data = data;
        _purpose = purpose;
        HemopepsiaRuntime.Feed = this;
    }

    public void Ready(World world, bool fromSave)
    {
        VampireCreation.OnWorldReady(world, fromSave, _data);
        RestorePermanentFeedIntents(world);
    }

    public void RegisterTasks(TaskHandlers tasks)
    {
        tasks.Register(Row, new Handler(this));
    }

    public void Register(ChooserRegistry chooser)
    {
        chooser.Jobs(Row, new FeedJobSource(this));
    }

    public void Inputs(World world, IReadOnlyList<SimCommand> commands)
    {
        foreach (SimCommand command in commands)
        {
            if (command is StartFeedCommand start)
            {
                QueueFeedJob(world, start);
            }
            else if (command is SetHungerCommand hunger)
            {
                if (world.Characters.TryResolveNext(hunger.Actor, out int slot)
                    && world.Characters.Cold(slot)?.Medical is { } medical)
                {
                    medical.Hunger = hunger.Hunger;
                }
            }
        }
    }

    public void SlowWorld(World world)
    {
        VampireCreation.Tick(world, _data);
        PrunePendingKillCredits(world);
        PruneFatalBiteVictims(world);
        PruneFeedIntents(world);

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

        UpdateAutomaticFeeding(world);
    }

    public void Died(World world, in CharacterDeath death)
    {
        _deathReports++;
        string cause = _fatalBiteVictims.ContainsKey(death.Victim)
            ? VampireFeedPolicy.FatalVampireBiteLabel
            : death.Cause.ToString();
        _lastEvent = FormattableString.Invariant(
            $"death:{death.Victim};cause={cause};nativeCause={death.Cause};tick={death.Tick};killer={death.Killer};killerFaction={death.KillerFaction};reports={_deathReports};credited={_attributedDeaths}");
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
        _fatalBiteVictims[victimId] = world.Tick;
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

    /// <summary>True only for the short-lived presentation tag of a validated drain kill.</summary>
    internal bool IsFatalBiteVictim(CharacterId victimId) => _fatalBiteVictims.ContainsKey(victimId);

    private void PruneFatalBiteVictims(World world)
    {
        foreach ((CharacterId victimId, long markedTick) in _fatalBiteVictims.ToArray())
        {
            if (world.Tick - markedTick > FatalBiteMarkerTicks
                || !world.Characters.TryResolveNext(victimId, out _))
            {
                _fatalBiteVictims.Remove(victimId);
            }
        }
    }

    private static int FeedJobIndex(CharacterCold cold, CharacterId target)
    {
        for (int i = 0; i < cold.Jobs.Count; i++)
        {
            if (cold.Jobs[i].Type == Row && cold.Jobs[i].Character.Equals(target))
            {
                return i;
            }
        }
        return -1;
    }

    private static bool IsActorFeedable(CharacterCold? actor, MedicalState? actorMedical) =>
        actor is not null
        && actorMedical is not null
        && !actorMedical.Dead
        && !actorMedical.Incapacitated
        && VampireRaceCatalog.IsVampire(actor.Race);

    private static bool NeedsPermanentFeed(CharacterCold actor, MedicalState medical)
    {
        bool anyBodyPartBelowFull = false;
        foreach (HealthPart part in medical.PartSpan)
        {
            if (part.Fraction < 1f)
            {
                anyBodyPartBelowFull = true;
                break;
            }
        }

        float capacity = BloodCapacity(actor, medical);
        bool bloodBelowFull = capacity > 0f && medical.Blood < capacity;
        return VampireFeedPolicy.ShouldRunPermanentFeed(
            medical.Hunger,
            anyBodyPartBelowFull,
            bloodBelowFull);
    }

    private void RemoveOneShot(World world, CharacterId actorId)
    {
        if (!_oneShots.Remove(actorId, out OneShotFeed? shot))
        {
            return;
        }

        if (world.Characters.TryResolveNext(actorId, out int slot)
            && world.Characters.Cold(slot) is { } cold)
        {
            if (cold.SecondList.Remove(shot.Order))
            {
                DecisionSystem.Request(cold);
            }
        }
    }

    private void PruneFeedIntents(World world)
    {
        // A permanent Feed job belongs to the player's job list. Its row is
        // never inserted or removed here; only our matching intent is dropped
        // when the row itself is gone or the actor has left the world.
        foreach (((CharacterId actorId, CharacterId targetId), PermanentFeedIntent intent) in _jobIntents.ToArray())
        {
            if (!world.Characters.TryResolveNext(actorId, out int actorSlot)
                || world.Characters.Cold(actorSlot) is not { } actor)
            {
                _jobIntents.Remove((actorId, targetId));
                continue;
            }

            if (FeedJobIndex(actor, targetId) >= 0)
            {
                continue;
            }

            _jobIntents.Remove((actorId, targetId));
            if (_active.TryGetValue(actorSlot, out ActiveFeed? active)
                && !active.OneShot
                && active.Target.Equals(targetId))
            {
                Finish(world, actorSlot, "feed-job-removed");
            }
        }

        foreach ((CharacterId actorId, OneShotFeed shot) in _oneShots.ToArray())
        {
            if (!world.Characters.TryResolveNext(actorId, out int actorSlot)
                || world.Characters.Cold(actorSlot) is not { } actor)
            {
                _oneShots.Remove(actorId);
                continue;
            }

            if (shot.Automatic
                && (world.Players.Selects(actorId) || Orders.Holding(actor) || actor.OrderQueue.Count > 0))
            {
                if (_active.TryGetValue(actorSlot, out ActiveFeed? blocked) && blocked.OneShot)
                {
                    Finish(world, actorSlot, "auto-feed-blocked");
                }
                else
                {
                    RemoveOneShot(world, actorId);
                }
                continue;
            }

            if (!actor.SecondList.Contains(shot.Order))
            {
                if (_active.TryGetValue(actorSlot, out ActiveFeed? active) && active.OneShot)
                {
                    Finish(world, actorSlot, "feed-order-removed");
                }
                _oneShots.Remove(actorId);
                continue;
            }

            MedicalState? actorMedical = actor.Medical;
            bool targetValid = world.Characters.TryResolveNext(shot.Intent.Target, out int targetSlot)
                && world.Characters.Cold(targetSlot) is { } target
                && target.Medical is { } targetMedical
                && IsEligibleTarget(world, actorSlot, targetSlot, target, targetMedical, out _)
                && (!shot.Automatic || IsAutomaticTargetAllowed(world, actor, target));
            if (!IsActorFeedable(actor, actorMedical) || !targetValid)
            {
                if (_active.TryGetValue(actorSlot, out ActiveFeed? active) && active.OneShot)
                {
                    Finish(world, actorSlot, "feed-order-no-longer-eligible");
                }
                else
                {
                    RemoveOneShot(world, actorId);
                }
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
            $"active={_active.Count};first=[{firstText}];started={_started};completed={_completed};failedRolls={_failedRolls};credited={_attributedDeaths};intents={_jobIntents.Count};oneShots={_oneShots.Count};jobChecks={_jobChecks};jobStarts={_jobStarts};autoActive={_active.Values.Count(feed => feed.Automatic)};autoOneShots={_oneShots.Values.Count(shot => shot.Automatic)};autoQueued={_autoQueued};autoStarted={_autoStarted};autoFullStops={_autoFullStops};autoRetry={_autoRetryAt.Count}");
        return counts + FormattableString.Invariant(
            $";prisonerRemarks={_prisonerRemarks};chance={_lastChance:F1};roll={_lastRoll:F1};blood={_lastBlood:F4};last=[{_lastEvent}];autoLast=[{_lastAutoEvent}];jobLast=[{_lastJobDecision}];restore=[{_lastRestore}]");
    }

    public void Write(Stream stream)
    {
        using var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true);
        writer.Write(FeedSaveMagic);
        writer.Write(FeedSaveVersion);
        PermanentFeedIntent[] intents = _jobIntents.Values
            .Where(intent => !intent.ActorLasting.IsNone && !intent.TargetLasting.IsNone)
            .OrderBy(intent => intent.ActorLasting.Value)
            .ThenBy(intent => intent.TargetLasting.Value)
            .ToArray();
        writer.Write(intents.Length);
        foreach (PermanentFeedIntent intent in intents)
        {
            writer.Write(intent.ActorLasting.Value);
            writer.Write(intent.TargetLasting.Value);
            writer.Write(intent.NeedsKidnapRoll);
        }
    }

    public void Read(Stream stream)
    {
        _loadedJobIntents.Clear();
        try
        {
            using var reader = new BinaryReader(stream, Encoding.UTF8, leaveOpen: true);
            if (reader.ReadUInt32() != FeedSaveMagic || reader.ReadInt32() != FeedSaveVersion)
            {
                return;
            }

            int count = reader.ReadInt32();
            if (count < 0 || count > 100_000)
            {
                return;
            }
            for (int i = 0; i < count; i++)
            {
                ulong actor = reader.ReadUInt64();
                ulong target = reader.ReadUInt64();
                bool needsKidnapRoll = reader.ReadBoolean();
                _loadedJobIntents.Add(
                    (new LastingId(actor), new LastingId(target), needsKidnapRoll));
            }
        }
        catch (Exception exception) when (exception is EndOfStreamException or IOException)
        {
            _loadedJobIntents.Clear();
        }
    }

    private void RestorePermanentFeedIntents(World world)
    {
        if (_loadedJobIntents.Count == 0)
        {
            _lastRestore = "loaded=0";
            return;
        }

        int loaded = _loadedJobIntents.Count;
        int actors = 0;
        int targets = 0;
        int matched = 0;
        foreach ((LastingId actorLasting, LastingId targetLasting, bool needsKidnapRoll) in _loadedJobIntents)
        {
            CharacterId actorId = world.LastingIds.Find(actorLasting);
            CharacterId targetId = world.LastingIds.Find(targetLasting);
            if (actorId.IsNone)
            {
                continue;
            }
            actors++;
            if (targetId.IsNone
                || !world.Characters.TryResolveNext(actorId, out int slot)
                || world.Characters.Cold(slot) is not { } actor)
            {
                continue;
            }
            targets++;

            // Meitou's mod-job save keys restore the job's type and list
            // position but drop a character target. Reattach the target and
            // its Kidnap-roll flag from our sidecar when the row is still in
            // the user's job list.
            for (int i = 0; i < actor.Jobs.Count; i++)
            {
                PermaJob job = actor.Jobs[i];
                if (job.Type != Row
                    || (!job.Character.IsNone && !job.Character.Equals(targetId)))
                {
                    continue;
                }

                if (job.Character.IsNone)
                {
                    actor.Jobs[i] = job with { Character = targetId };
                }
                _jobIntents[(actorId, targetId)] =
                    new PermanentFeedIntent(targetId, needsKidnapRoll, actorLasting, targetLasting);
                DecisionSystem.Request(actor);
                matched++;
                break;
            }
        }
        _loadedJobIntents.Clear();
        _lastRestore = FormattableString.Invariant(
            $"loaded={loaded};actors={actors};targets={targets};matched={matched};intents={_jobIntents.Count}");
    }

    private void QueueFeedJob(World world, StartFeedCommand command)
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

        if (command.Permanent)
        {
            QueuePermanentFeedJob(world, actor, command.Target, command.NeedsKidnapRoll);
            return;
        }

        QueueOneShotFeed(world, actorSlot, targetSlot, actor, command.Target, command.NeedsKidnapRoll);
    }

    private void QueueOneShotFeed(
        World world,
        int actorSlot,
        int targetSlot,
        CharacterCold actor,
        CharacterId targetId,
        bool needsKidnapRoll)
    {
        if (_oneShots.TryGetValue(actor.Id, out OneShotFeed? existing))
        {
            if (!existing.Automatic && existing.Intent.Target.Equals(targetId))
            {
                _lastEvent = FormattableString.Invariant(
                    $"start-requested:already-queued;actor={actor.Id};target={targetId}");
                DecisionSystem.Request(actor);
                return;
            }

            if (_active.TryGetValue(actorSlot, out ActiveFeed? active) && active.OneShot)
            {
                Finish(world, actorSlot, "retargeted");
            }
            else
            {
                RemoveOneShot(world, actor.Id);
            }
        }

        var order = new OrderEntry(Row, this)
        {
            Target = targetId,
            Point = world.Characters.Next[targetSlot].Position,
            Detail = needsKidnapRoll,
        };
        _oneShots[actor.Id] =
            new OneShotFeed(new FeedIntent(targetId, needsKidnapRoll), order, automatic: false);
        actor.SecondList.Add(order);
        _lastEvent = FormattableString.Invariant(
            $"feed-order-queued:actor={actor.Id};target={targetId}");
        DecisionSystem.Request(actor);
    }

    private void QueuePermanentFeedJob(
        World world,
        CharacterCold actor,
        CharacterId targetId,
        bool needsKidnapRoll)
    {
        // Job-list insertion/removal is the user's: only Shift + Feed adds
        // this permanent entry, and nothing in the mod removes it later.
        int index = FeedJobIndex(actor, targetId);
        if (index < 0)
        {
            actor.Jobs.Add(PermaJob.OfCharacter(Row, targetId));
            Orders.SetJobs(actor, true);
            index = FeedJobIndex(actor, targetId);
        }
        if (index < 0)
        {
            _lastEvent = "start-rejected:could-not-add-feed-job";
            return;
        }

        LastingId actorLasting = world.LastingIds.GetOrGive(actor.Id);
        LastingId targetLasting = world.LastingIds.GetOrGive(targetId);
        _jobIntents[(actor.Id, targetId)] =
            new PermanentFeedIntent(targetId, needsKidnapRoll, actorLasting, targetLasting);
        _lastEvent = FormattableString.Invariant(
            $"feed-job-queued:actor={actor.Id};target={targetId}");
        DecisionSystem.Request(actor);
    }

    private void BeginFeedTask(World world, int actorSlot, CharacterId target, bool needsKidnapRoll, int job)
    {
        if (!world.Characters.TryResolveNext(target, out int targetSlot)
            || world.Characters.Cold(actorSlot) is null
            || world.Characters.Cold(targetSlot) is null)
        {
            _lastEvent = "start-rejected:missing-character";
            return;
        }

        Vector3 targetPoint = world.Characters.Next[targetSlot].Position;
        var request = new TaskRequest(CharacterTask.GoTo, Row, TaskSource.Job)
        {
            Target = target,
            Point = targetPoint,
            Detail = needsKidnapRoll,
            Job = job,
        };
        StartResult result = TaskStart.Start(world, actorSlot, request);
        if (result != StartResult.Started)
        {
            _lastEvent = FormattableString.Invariant($"start-refused:{result};target={target}");
        }
    }

    private DecisionCheck FeedJobCanRun(World world, int slot, int k)
    {
        System.Threading.Interlocked.Increment(ref _jobChecks);
        CharacterTable characters = world.Characters;
        CharacterCold? cold = characters.Cold(slot);
        if (cold is null
            || k < 0
            || k >= cold.Jobs.Count
            || cold.Jobs[k].Type != Row)
        {
            _lastJobDecision = "not a Feed job";
            return DecisionCheck.No("not a Feed job");
        }

        CharacterId actorId = characters.IdOf(slot);
        CharacterId targetId = cold.Jobs[k].Character;
        RunningTask? running = cold.Running;
        if (running is not null
            && running.Source == TaskSource.Job
            && running.Row == Row
            && running.Job == k
            && running.Runs((CharacterTask)characters.Next[slot].Task))
        {
            if (cold.Medical is not { } runningMedical
                || !IsActorFeedable(cold, runningMedical)
                || !NeedsPermanentFeed(cold, runningMedical))
            {
                Finish(world, slot, "no-longer-needs-feed");
                _lastJobDecision = FormattableString.Invariant($"actor={actorId};no longer needs feeding;target={targetId}");
                return DecisionCheck.No("actor no longer needs feeding");
            }
            if (targetId.IsNone
                || !_jobIntents.ContainsKey((actorId, targetId)))
            {
                Finish(world, slot, "missing-feed-target");
                _lastJobDecision = FormattableString.Invariant($"actor={actorId};running target missing;target={targetId}");
                return DecisionCheck.No("no Feed intent");
            }
            _lastJobDecision = FormattableString.Invariant($"actor={actorId};running;target={targetId}");
            return DecisionCheck.Runs;
        }

        if (cold.InCombat || cold.Fleeing || cold.IsImprisoned || cold.Gunning is not null)
        {
            _lastJobDecision = FormattableString.Invariant($"actor={actorId};busy;target={targetId}");
            return DecisionCheck.No("busy");
        }

        if (!IsActorFeedable(cold, cold.Medical))
        {
            _lastJobDecision = FormattableString.Invariant($"actor={actorId};cannot feed now;target={targetId}");
            return DecisionCheck.No("actor cannot feed now");
        }

        if (!NeedsPermanentFeed(cold, cold.Medical!))
        {
            _lastJobDecision = FormattableString.Invariant($"actor={actorId};does not need feeding;target={targetId}");
            return DecisionCheck.No("actor does not need feeding");
        }

        bool targetValid = !targetId.IsNone
            && _jobIntents.ContainsKey((actorId, targetId))
            && characters.TryResolveNext(targetId, out int targetSlot)
            && characters.Cold(targetSlot) is { } target
            && target.Medical is { } targetMedical
            && IsEligibleTarget(world, slot, targetSlot, target, targetMedical, out _);
        if (!targetValid
            && !TryRetargetPermanentFeed(world, slot, k, cold, actorId, out targetId))
        {
            _lastJobDecision = FormattableString.Invariant($"actor={actorId};target not eligible;target={targetId}");
            return DecisionCheck.No("target not eligible");
        }

        _lastJobDecision = FormattableString.Invariant($"actor={actorId};run;target={targetId}");
        return DecisionCheck.Run;
    }

    private bool TryRetargetPermanentFeed(
        World world,
        int actorSlot,
        int jobIndex,
        CharacterCold actor,
        CharacterId actorId,
        out CharacterId targetId)
    {
        targetId = FindAutomaticFeedTarget(world, actorSlot, actor, [], out int targetSlot);
        if (targetId.IsNone)
        {
            return false;
        }

        PermaJob previous = actor.Jobs[jobIndex];
        if (!previous.Character.IsNone)
        {
            _jobIntents.Remove((actorId, previous.Character));
        }

        actor.Jobs[jobIndex] = previous with { Character = targetId };
        LastingId actorLasting = world.LastingIds.GetOrGive(actorId);
        LastingId targetLasting = world.LastingIds.GetOrGive(targetId);
        _jobIntents[(actorId, targetId)] =
            new PermanentFeedIntent(targetId, needsKidnapRoll: false, actorLasting, targetLasting);
        _lastEvent = FormattableString.Invariant(
            $"feed-job-retargeted:actor={actorId};target={targetId};tick={world.Tick}");
        DecisionSystem.Request(actor);
        return true;
    }

    private void FeedJobStart(World world, int slot, int k)
    {
        CharacterCold? cold = world.Characters.Cold(slot);
        if (cold is null || k < 0 || k >= cold.Jobs.Count || cold.Jobs[k].Type != Row)
        {
            return;
        }

        CharacterId actorId = world.Characters.IdOf(slot);
        CharacterId targetId = cold.Jobs[k].Character;
        if (targetId.IsNone
            || !_jobIntents.TryGetValue((actorId, targetId), out PermanentFeedIntent? intent))
        {
            return;
        }

        RunningTask? running = cold.Running;
        if (running is not null
            && running.Source == TaskSource.Job
            && running.Row == Row
            && running.Job == k
            && running.Runs((CharacterTask)world.Characters.Next[slot].Task))
        {
            return;
        }

        _jobStarts++;
        BeginFeedTask(world, slot, intent.Target, intent.NeedsKidnapRoll, k);
    }

    private void FeedJobStop(World world, int slot, int k)
    {
        CharacterCold? cold = world.Characters.Cold(slot);
        if (cold is null || k < 0 || k >= cold.Jobs.Count || cold.Jobs[k].Type != Row)
        {
            return;
        }

        CharacterId targetId = cold.Jobs[k].Character;
        if (_active.TryGetValue(slot, out ActiveFeed? active)
            && !active.OneShot
            && active.Target.Equals(targetId))
        {
            Finish(world, slot, "job-stopped");
        }
    }

    OrderCheck IOrderOwner.CanRun(World world, int slot, OrderEntry order)
    {
        CharacterId actorId = world.Characters.IdOf(slot);
        if (!_oneShots.TryGetValue(actorId, out OneShotFeed? shot)
            || !ReferenceEquals(shot.Order, order))
        {
            return OrderCheck.Gone;
        }

        CharacterCold? actor = world.Characters.Cold(slot);
        if (!IsActorFeedable(actor, actor?.Medical)
            || actor is null
            || actor.InCombat
            || actor.Fleeing
            || actor.IsImprisoned
            || actor.Gunning is not null)
        {
            return OrderCheck.Blocked();
        }

        if (shot.Automatic && Orders.Holding(actor))
        {
            return OrderCheck.Blocked();
        }

        if (!world.Characters.TryResolveNext(shot.Intent.Target, out int targetSlot)
            || world.Characters.Cold(targetSlot) is not { } target
            || target.Medical is not { } targetMedical
            || !IsEligibleTarget(world, slot, targetSlot, target, targetMedical, out _)
            || (shot.Automatic && !IsAutomaticTargetAllowed(world, actor, target)))
        {
            return OrderCheck.Gone;
        }

        return OrderCheck.Run;
    }

    void IOrderOwner.Start(World world, int slot, OrderEntry order)
    {
        CharacterId actorId = world.Characters.IdOf(slot);
        if (!_oneShots.TryGetValue(actorId, out OneShotFeed? shot)
            || !ReferenceEquals(shot.Order, order))
        {
            return;
        }

        BeginFeedTask(world, slot, shot.Intent.Target, shot.Intent.NeedsKidnapRoll, job: -1);
    }

    bool IOrderSteps.Between(World world, int slot, OrderEntry order)
    {
        return _active.TryGetValue(slot, out ActiveFeed? feed)
            && feed.OneShot
            && _oneShots.TryGetValue(world.Characters.IdOf(slot), out OneShotFeed? shot)
            && ReferenceEquals(shot.Order, order);
    }

    private void Started(World world, int actorSlot, in TaskRequest request)
    {
        CharacterId actor = world.Characters.IdOf(actorSlot);
        bool oneShot = request.Job < 0;
        bool automatic = oneShot
            && _oneShots.TryGetValue(actor, out OneShotFeed? startedShot)
            && startedShot.Automatic;
        var feed = new ActiveFeed(actor, request.Target)
        {
            StartTick = world.Tick,
            NeedsKidnapRoll = request.Detail is true,
            OneShot = oneShot,
            Automatic = automatic,
        };
        _active[actorSlot] = feed;
        _started++;
        if (automatic)
        {
            _autoStarted++;
        }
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
        if (feed.Automatic && reason != TaskEnd.Replaced && feed.StopReason.Length == 0)
        {
            RecordAutomaticRetry(world, feed.Actor, why);
        }
        if (reason != TaskEnd.Replaced && feed.OneShot)
        {
            RemoveOneShot(world, feed.Actor);
        }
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

        if (actor.Running is { Task: CharacterTask.GoTo } running
            && running.Row == Row
            && actor.WalkEnd == WalkEnd.None)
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

        int feedJob = feed.OneShot ? -1 : FeedJobIndex(actor, feed.Target);
        if (!feed.OneShot && feedJob < 0)
        {
            Finish(world, actorSlot, "feed-job-removed");
            return;
        }

        var request = new TaskRequest(CharacterTask.GoTo, Row, TaskSource.Job)
        {
            Target = feed.Target,
            Point = targetHot.Position,
            Job = feedJob,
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

        if (feed.Automatic && !IsAutomaticTargetAllowed(world, actor, target))
        {
            Finish(world, actorSlot, "auto-target-would-be-crime");
            return;
        }

        bool dead = targetMedical.Dead;
        bool animal = target.Animal is not null;
        bool imprisonedInPlayerOwnedCage = IsPlayerOwnedCagePrisoner(world, target);
        if (!imprisonedInPlayerOwnedCage
            && VampireFeedPolicy.NeedsKidnapRoll(dead, animal, feed.NeedsKidnapRoll))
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
            int feedJob = feed.OneShot ? -1 : FeedJobIndex(actor, feed.Target);
            if (!feed.OneShot && feedJob < 0)
            {
                Finish(world, actorSlot, "feed-job-removed");
                return;
            }

            var idle = new TaskRequest(CharacterTask.Idle, Row, TaskSource.Job)
            {
                Target = feed.Target,
                Job = feedJob,
            };
            ((ITaskHandler)movement).Start(world, actorSlot, idle);
            CharacterCold? current = world.Characters.Cold(actorSlot);
            if (current?.Running is { } running
                && running.Row == Row
                && running.Source == TaskSource.Job)
            {
                current.Running = running with { Task = CharacterTask.Idle };
            }
        }

        bool feedingIsCriminal = feed.Automatic
            ? false
            : MarkAssault(world, actorSlot, targetSlot, target);
        if (feed.Automatic)
        {
            _lastAutoEvent = FormattableString.Invariant(
                $"auto-feeding:actor={feed.Actor};target={feed.Target};pending={actor.Pending is not null};tick={world.Tick}");
        }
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
            if (feed.Automatic)
            {
                // Bodies and living targets can be nudged by nearby pawns
                // during a feed. Re-approach instead of abandoning a valid
                // automatic target on a small displacement.
                feed.Phase = FeedPhase.Approaching;
                feed.NextApproachTick = 0;
                return;
            }

            Finish(world, actorSlot, "target-out-of-reach");
            return;
        }

        if (targetMedical.Blood < -feed.Capacity)
        {
            Finish(world, actorSlot, "target-already-depleted");
            return;
        }

        if (feed.Automatic && !IsAutomaticTargetAllowed(world, actor, target))
        {
            Finish(world, actorSlot, "auto-target-would-be-crime");
            return;
        }

        if (!feed.OneShot && !NeedsPermanentFeed(actor, actorMedical))
        {
            Finish(world, actorSlot, "no-longer-needs-feed");
            return;
        }

        if (!feed.PrisonerRemarked
            && IsPlayerOwnedCagePrisoner(world, target)
            && VampireBloodBagPhrases.TryReact(
                world,
                actorSlot,
                targetSlot,
                feed.Actor,
                targetMedical,
                _purpose))
        {
            feed.PrisonerRemarked = true;
            _prisonerRemarks++;
        }

        feed.AppliedClip = ShowFeedingClip(world, actor);

        double tickSeconds = world.TickSeconds;
        double bloodDrained = VampireFeedingRules.BloodDrainPerTick(tickSeconds);
        targetMedical.Blood -= (float)bloodDrained;
        _lastBlood = targetMedical.Blood;
        actorMedical.Hunger = VampireFeedingRules.AddHungerForBlood(actorMedical.Hunger, bloodDrained);

        if (feed.Automatic && VampireFeedingRules.IsFullHunger(actorMedical.Hunger))
        {
            _autoFullStops++;
            Finish(world, actorSlot, "hunger-full");
            return;
        }

        if (!feed.Automatic && world.Tick >= feed.NextCrimeTick)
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
        bool imprisonedInPlayerOwnedCage = IsPlayerOwnedCagePrisoner(world, target);

        return VampireFeedPolicy.IsEligibleTarget(
            organic,
            dead,
            animal,
            unconscious,
            bloodRemaining,
            canPickUp,
            friendlyOrPlayer,
            imprisonedInPlayerOwnedCage);
    }

    private static bool IsPlayerOwnedCagePrisoner(World world, CharacterCold target)
    {
        if (!target.IsImprisoned || string.IsNullOrEmpty(target.InWhat))
        {
            return false;
        }
        return world.Fixtures.Find(target.InWhat) is { } cage
            && world.Players.IsPlayed(cage.Owner);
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

    /// <summary>
    /// The same consequence-free looting predicate the crime system uses for
    /// downed bodies. Automatic feeding only chooses targets for which this is
    /// false, and never invokes the manual Feed Assault marking.
    /// </summary>
    private static bool IsAutomaticTargetAllowed(World world, CharacterCold actor, CharacterCold target) =>
        IsPlayerOwnedCagePrisoner(world, target)
        || !CrimeSystem.IsLootTheft(world, actor, target);

    private static bool HasAnyFeedJob(CharacterCold actor)
    {
        foreach (PermaJob job in actor.Jobs)
        {
            if (job.Type == Row)
            {
                return true;
            }
        }
        return false;
    }

    private bool HasPermanentFeedIntent(CharacterId actorId)
    {
        foreach (var key in _jobIntents.Keys)
        {
            if (key.Actor.Equals(actorId))
            {
                return true;
            }
        }
        return false;
    }

    private void PruneAutomaticRetries(World world)
    {
        foreach ((CharacterId actorId, long retryAt) in _autoRetryAt.ToArray())
        {
            if (world.Tick >= retryAt || !world.Characters.TryResolveNext(actorId, out _))
            {
                _autoRetryAt.Remove(actorId);
            }
        }
    }

    private void RecordAutomaticRetry(World world, CharacterId actorId, string why)
    {
        long tick = world.Tick;
        bool pending = world.Characters.TryResolveNext(actorId, out int actorSlot)
            && world.Characters.Cold(actorSlot)?.Pending is not null;
        _lastAutoEvent = FormattableString.Invariant(
            $"auto-finished:actor={actorId};why={why};pending={pending};tick={tick}");
        if (why is "hunger-full" or "depleted" or "auto-feed-blocked")
        {
            return;
        }

        _autoRetryAt[actorId] = tick + AutoFailureCooldownTicks;
    }

    private void UpdateAutomaticFeeding(World world)
    {
        PruneAutomaticRetries(world);
        if (world.Tick < _nextAutoScanTick)
        {
            return;
        }

        _nextAutoScanTick = world.Tick + AutoScanIntervalTicks;
        CharacterTable characters = world.Characters;
        var claimedTargets = new HashSet<CharacterId>();
        foreach (ActiveFeed active in _active.Values)
        {
            claimedTargets.Add(active.Target);
        }
        foreach (OneShotFeed shot in _oneShots.Values)
        {
            claimedTargets.Add(shot.Intent.Target);
        }
        foreach (PermanentFeedIntent intent in _jobIntents.Values)
        {
            claimedTargets.Add(intent.Target);
        }

        for (int actorSlot = 0; actorSlot < characters.HighWater; actorSlot++)
        {
            CharacterCold? actor = characters.Cold(actorSlot);
            MedicalState? medical = actor?.Medical;
            if (actor is null
                || medical is null
                || !actor.IsPlayer
                || !VampireFeedPolicy.ShouldSeekAutomaticFeed(medical.Hunger)
                || !IsActorFeedable(actor, medical))
            {
                continue;
            }

            CharacterId actorId = actor.Id;
            if (world.Players.Selects(actorId)
                || Orders.Holding(actor)
                || actor.OrderQueue.Count > 0
                || actor.SecondList.Count > 0
                || actor.InCombat
                || actor.Fleeing
                || actor.IsImprisoned
                || actor.Gunning is not null
                || !actor.CarriedBy.IsNone
                || _active.ContainsKey(actorSlot)
                || _oneShots.ContainsKey(actorId)
                || _autoRetryAt.ContainsKey(actorId)
                || HasPermanentFeedIntent(actorId)
                || HasAnyFeedJob(actor))
            {
                continue;
            }

            CharacterId targetId =
                FindAutomaticFeedTarget(world, actorSlot, actor, claimedTargets, out int targetSlot);
            if (targetId.IsNone)
            {
                continue;
            }

            QueueAutomaticFeed(world, targetSlot, actor, targetId);
            claimedTargets.Add(targetId);
        }
    }

    private static CharacterId FindAutomaticFeedTarget(
        World world,
        int actorSlot,
        CharacterCold actor,
        HashSet<CharacterId> claimedTargets,
        out int targetSlot)
    {
        targetSlot = -1;
        CharacterTable characters = world.Characters;
        CharacterHot actorHot = characters.Next[actorSlot];
        float limitSquared = VampireFeedPolicy.AutomaticFeedSearchRadius
            * VampireFeedPolicy.AutomaticFeedSearchRadius;
        double bestBloodPool = double.NegativeInfinity;
        float bestDistanceSquared = float.PositiveInfinity;
        CharacterId best = CharacterId.None;

        for (int slot = 0; slot < characters.HighWater; slot++)
        {
            if (slot == actorSlot)
            {
                continue;
            }

            CharacterCold? target = characters.Cold(slot);
            if (target is null)
            {
                continue;
            }

            CharacterId targetId = target.Id;
            if (targetId.IsNone || claimedTargets.Contains(targetId))
            {
                continue;
            }

            CharacterHot hot = characters.Next[slot];
            float dx = hot.Position.X - actorHot.Position.X;
            float dz = hot.Position.Z - actorHot.Position.Z;
            float distanceSquared = (dx * dx) + (dz * dz);
            if (!float.IsFinite(distanceSquared)
                || distanceSquared > limitSquared)
            {
                continue;
            }

            if (target.Medical is not { } targetMedical
                || !IsEligibleTarget(world, actorSlot, slot, target, targetMedical, out float capacity)
                || !IsAutomaticTargetAllowed(world, actor, target))
            {
                continue;
            }

            double bloodPool = Math.Max(0.0, targetMedical.Blood + capacity);
            if (!VampireFeedPolicy.IsBetterAutomaticTarget(
                    bloodPool,
                    distanceSquared,
                    slot,
                    bestBloodPool,
                    bestDistanceSquared,
                    targetSlot))
            {
                continue;
            }

            bestBloodPool = bloodPool;
            bestDistanceSquared = distanceSquared;
            targetSlot = slot;
            best = targetId;
        }

        return best;
    }

    private void QueueAutomaticFeed(
        World world,
        int targetSlot,
        CharacterCold actor,
        CharacterId targetId)
    {
        if (_oneShots.ContainsKey(actor.Id) || actor.SecondList.Count > 0)
        {
            return;
        }

        var order = new OrderEntry(Row, this)
        {
            Target = targetId,
            Point = world.Characters.Next[targetSlot].Position,
            Detail = false,
        };
        _oneShots[actor.Id] =
            new OneShotFeed(new FeedIntent(targetId, needsKidnapRoll: false), order, automatic: true);
        actor.SecondList.Add(order);
        _autoQueued++;
        _lastAutoEvent = FormattableString.Invariant(
            $"auto-feed-queued:actor={actor.Id};target={targetId};tick={world.Tick}");
        DecisionSystem.Request(actor);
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
        if (feed.Automatic)
        {
            RecordAutomaticRetry(world, feed.Actor, why);
        }
        if (feed.OneShot)
        {
            RemoveOneShot(world, feed.Actor);
        }
    }

    private void RemoveWithoutEnding(World world, int actorSlot, string why)
    {
        if (_active.Remove(actorSlot, out ActiveFeed? feed))
        {
            ClearFeedingClip(world, actorSlot, feed);
            _lastEvent = $"removed:{why}";
            if (feed.OneShot)
            {
                RemoveOneShot(world, feed.Actor);
            }
        }
    }

    private static void ClearFeedingClip(World world, int actorSlot, ActiveFeed feed)
    {
        ModClip? applied = feed.AppliedClip;
        ClearFeedingClip(world, actorSlot, ref applied);
        feed.AppliedClip = applied;
    }

    /// <summary>Shared Feed presentation: Turn uses this same helper so animation changes carry over.</summary>
    internal static ModClip ShowFeedingClip(World world, CharacterCold actor)
    {
        var clip = new ModClip(FeedingClipName, world.Tick + 1);
        actor.ModClip = clip;
        return clip;
    }

    internal static void ClearFeedingClip(World world, int actorSlot, ref ModClip? applied)
    {
        if (applied is not { } clip)
        {
            return;
        }

        if (world.Characters.Cold(actorSlot) is { } actor && actor.ModClip == clip)
        {
            actor.ModClip = null;
        }

        applied = null;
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

    private sealed class FeedJobSource(VampireFeedSystem owner) : IJobSource
    {
        public DecisionCheck CanRun(World world, int slot, int k) =>
            owner.FeedJobCanRun(world, slot, k);

        public void Start(World world, int slot, int k) =>
            owner.FeedJobStart(world, slot, k);

        public void Stop(World world, int slot, int k) =>
            owner.FeedJobStop(world, slot, k);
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
