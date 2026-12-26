using Hemopepsia.Core;
using Meitou.Data.Gameplay.Ai;
using Meitou.Simulation;
using Meitou.Simulation.Ai;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Movement;

namespace Hemopepsia.Meitou;

/// <summary>
/// Spike 2: a real mod-owned character task that lowers a target's vanilla
/// blood value. It proves task lifetime, native Stop cleanup and the game's
/// ordinary unconsciousness/BloodLoss death path before the production feed
/// rules and UI are built.
/// </summary>
internal sealed class FeedSpikeSystem : ITickSystem, ITaskOwner, ICharacterDeathObserver
{
    public const int RowNumber = 1000;
    public static readonly TaskType Row = (TaskType)RowNumber;

    private sealed record ActiveFeed(
        CharacterId Actor,
        CharacterId Target,
        float Capacity,
        float StartBlood,
        long StartTick);

    private readonly Dictionary<int, ActiveFeed> _active = new();
    private CharacterId _watchedTarget;
    private int _deaths;
    private string _lastDeath = "none";
    private string _lastEnd = "none";
    private string _lastStart = "none";
    private float _capacity;
    private float _lastBlood;
    private long _elapsedTicks;

    public FeedSpikeSystem()
    {
        SpikeRuntime.Feed = this;
    }

    public void RegisterTasks(TaskHandlers tasks)
    {
        tasks.Register(Row, new Handler(this));
    }

    public void Inputs(World world, IReadOnlyList<SimCommand> commands)
    {
        foreach (SimCommand command in commands)
        {
            if (command is StartFeedSpikeCommand start)
            {
                StartTask(world, start);
            }
        }
    }

    public void SlowWorld(World world)
    {
        if (_active.Count == 0)
        {
            return;
        }

        foreach ((int actorSlot, ActiveFeed feed) in _active.ToArray())
        {
            if (!world.Characters.TryResolveNext(feed.Actor, out int resolvedActor) || resolvedActor != actorSlot)
            {
                _active.Remove(actorSlot);
                _lastEnd = "actor-gone";
                continue;
            }

            var actor = world.Characters.Cold(actorSlot);
            if (actor is null || actor.Running?.Row != Row)
            {
                _active.Remove(actorSlot);
                _lastEnd = "task-no-longer-running";
                continue;
            }

            if (!world.Characters.TryResolveNext(feed.Target, out int targetSlot))
            {
                Finish(world, actorSlot, "target-gone");
                continue;
            }

            var target = world.Characters.Cold(targetSlot);
            MedicalState? medical = target?.Medical;
            if (target is null || medical is null)
            {
                Finish(world, actorSlot, "target-has-no-medical-state");
                continue;
            }

            _lastBlood = medical.Blood;
            _elapsedTicks = world.Tick - feed.StartTick;

            if (medical.Dead || medical.Blood < -feed.Capacity)
            {
                Finish(world, actorSlot, medical.Dead ? "target-already-dead" : "depleted");
                continue;
            }

            double drain = VampireFeedingRules.BloodDrainPerTick(feed.Capacity, world.TickSeconds);
            medical.Blood -= (float)drain;
            _lastBlood = medical.Blood;
            _elapsedTicks = world.Tick - feed.StartTick;

            if (medical.Blood < -feed.Capacity)
            {
                Finish(world, actorSlot, "depleted");
            }
        }
    }

    public void Died(World world, in CharacterDeath death)
    {
        if (!_watchedTarget.IsNone && death.Victim.Equals(_watchedTarget))
        {
            _deaths++;
            _lastDeath = FormattableString.Invariant(
                $"count={_deaths};cause={death.Cause};site={death.Site};killerIsNone={death.Killer.IsNone};tick={death.Tick}");
        }
    }

    public string Status()
    {
        ActiveFeed? active = _active.Values.FirstOrDefault();
        string first = FormattableString.Invariant(
            $"feed.active={_active.Count};target={_watchedTarget};capacity={_capacity:F3};lethal={-_capacity:F3};blood={_lastBlood:F4};elapsedTicks={_elapsedTicks};deaths={_deaths}");
        return first + FormattableString.Invariant(
            $";death=[{_lastDeath}];end=[{_lastEnd}];start=[{_lastStart}];runningRow={(active is null ? "none" : Row.ToString())}");
    }

    private void StartTask(World world, StartFeedSpikeCommand command)
    {
        if (!world.Characters.TryResolveNext(command.Actor, out int actorSlot))
        {
            _lastStart = "actor-not-in-world";
            return;
        }

        if (!world.Characters.TryResolveNext(command.Target, out int targetSlot))
        {
            _lastStart = "target-not-in-world";
            return;
        }

        var target = world.Characters.Cold(targetSlot);
        MedicalState? medical = target?.Medical;
        if (target is null || medical is null || medical.Dead)
        {
            _lastStart = "target-not-living";
            return;
        }

        _watchedTarget = command.Target;
        _deaths = 0;
        _lastDeath = "none";
        _lastEnd = "none";
        _capacity = medical.Blood;
        _lastBlood = medical.Blood;
        _elapsedTicks = 0;
        _lastStart = FormattableString.Invariant(
            $"requested actor={command.Actor};target={command.Target};targetBlood={medical.Blood:F4}");

        var request = new TaskRequest(CharacterTask.Idle, Row, TaskSource.Order)
        {
            Target = command.Target,
        };
        StartResult result = TaskStart.Start(world, actorSlot, request);
        _lastStart += FormattableString.Invariant($";startResult={result}");
        _lastBlood = medical.Blood;
    }

    private void Started(World world, int actorSlot, in TaskRequest request)
    {
        CharacterId actor = world.Characters.IdOf(actorSlot);
        if (!world.Characters.TryResolveNext(request.Target, out int targetSlot))
        {
            _lastStart = "handler-target-not-in-world";
            return;
        }

        var target = world.Characters.Cold(targetSlot);
        MedicalState? medical = target?.Medical;
        if (target is null || medical is null)
        {
            _lastStart = "handler-target-has-no-medical-state";
            return;
        }

        _active[actorSlot] = new ActiveFeed(actor, request.Target, medical.Blood, medical.Blood, world.Tick);
        _lastEnd = "none";
    }

    private void Ended(World world, int actorSlot, TaskEnd reason)
    {
        if (_active.Remove(actorSlot, out ActiveFeed? feed))
        {
            _lastEnd = FormattableString.Invariant(
                $"reason={reason};tick={world.Tick};elapsedTicks={world.Tick - feed.StartTick};blood={_lastBlood:F4}");
        }
    }

    private void Finish(World world, int actorSlot, string why)
    {
        if (!_active.ContainsKey(actorSlot))
        {
            return;
        }

        _lastEnd = FormattableString.Invariant(
            $"requested={why};tick={world.Tick};elapsedTicks={_elapsedTicks};blood={_lastBlood:F4}");
        TaskStart.End(world, actorSlot, TaskEnd.Done);
        if (_active.ContainsKey(actorSlot))
        {
            _active.Remove(actorSlot);
        }
    }

    private sealed class Handler(FeedSpikeSystem owner) : ITaskHandler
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
