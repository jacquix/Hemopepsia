using System.Reflection;
using Hemopepsia.Core;
using HarmonyLib;
using Meitou.Data.Gameplay.Bodies;
using Meitou.Game.Ui;
using Meitou.Simulation;

namespace Hemopepsia.Meitou;

internal static class HemopepsiaRuntime
{
    public static VampireFeedSystem? Feed;
    public static SunExposureSystem? Sun;
    public static VampirismSystem? Vampirism;
    public static VampireTurningSystem? Turn;
}

internal static class VampireUiCache
{
    private static WorldSnapshot? _snapshot;
    private static ContextMenuWindow? _contextMenu;
    private static readonly MethodInfo KidnapOfferedMethod =
        AccessTools.Method(typeof(ContextMenuWindow), "KidnapOffered")
        ?? throw new MissingMethodException(typeof(ContextMenuWindow).FullName, "KidnapOffered");
    private static readonly Func<ContextMenuWindow, CharacterSnapshot, CharacterSnapshot, bool> KidnapOffered =
        (Func<ContextMenuWindow, CharacterSnapshot, CharacterSnapshot, bool>)Delegate.CreateDelegate(
            typeof(Func<ContextMenuWindow, CharacterSnapshot, CharacterSnapshot, bool>),
            KidnapOfferedMethod);

    public static WorldSnapshot? Snapshot
    {
        get => Volatile.Read(ref _snapshot);
        set => Volatile.Write(ref _snapshot, value);
    }

    public static ContextMenuWindow? ContextMenu
    {
        get => Volatile.Read(ref _contextMenu);
        set => Volatile.Write(ref _contextMenu, value);
    }

    public static bool CanKidnap(CharacterSnapshot lead, CharacterSnapshot target)
    {
        ContextMenuWindow? menu = Volatile.Read(ref _contextMenu);
        return menu is not null && KidnapOffered(menu, lead, target);
    }
}

internal sealed record StartFeedCommand(CharacterId Actor, CharacterId Target, bool NeedsKidnapRoll, bool Permanent) : SimCommand;

/// <summary>Offers the right-click Feed row only for a valid selection and target.</summary>
internal sealed class VampireUiExtension : IUiExtension
{
    public int ApiVersion => 1;
    public string Id => Hemopepsia.Core.ModIdentity.Id;

    public void Register(UiRegistration registration)
    {
        registration.AddCharacterMenuVerbs(MenuVerbs);
    }

    private static IEnumerable<UiMenuVerb> MenuVerbs(UiMenuContext context)
    {
        if (!TryFindActor(context, out CharacterSnapshot? actor) || actor is null)
        {
            return [];
        }

        CharacterSnapshot target = context.Target;
        if (target is null
            || target.Id.Equals(actor.Id))
        {
            return [];
        }

        CharacterId actorId = actor.Id;
        CharacterId targetId = target.Id;
        var verbs = new List<UiMenuVerb>();
        if (VampireUiCache.Snapshot is { } snapshot
            && GetFeedActors(context, target, snapshot).Count > 0)
        {
            List<(CharacterId Actor, bool NeedsKidnapRoll)> feedActors =
                GetFeedActors(context, target, snapshot);
            string caption = VampireFeedPolicy.CaptionWithChance(
                feedActors[0].NeedsKidnapRoll,
                target.KidnapChance);
            verbs.Add(new UiMenuVerb(caption, () => EnqueueFeed(context, targetId)));
        }
        TurnEvaluation turn = EvaluateTurn(actor, target);
        if (turn.Offered)
        {
            var turnVerb = new UiMenuVerb("Turn", () => context.Enqueue(turn.Available
                ? new TurnCommand(actorId, targetId) { Tick = context.Tick }
                : new TurnFailureNoticeCommand(actorId, targetId, TurnFailureMessage(turn))
                {
                    Tick = context.Tick,
                }))
            {
                // The row must stay clickable so the native message system can
                // explain why it is unavailable. A custom colour gives the same
                // greyed-out appearance without the engine swallowing the click.
                Colour = turn.Available
                    ? null
                    : new System.Numerics.Vector4(0.60f, 0.60f, 0.60f, 1f),
            };
            verbs.Add(turnVerb);
        }
        return verbs;
    }

    private static bool TryFindActor(UiMenuContext context, out CharacterSnapshot? actor)
    {
        actor = null;
        if (context.Selected.Count == 0 || VampireUiCache.Snapshot is not { } snapshot)
        {
            return false;
        }

        // The lead is the last selected character. The target's KidnapChance
        // is computed against that lead, and Feed's roll uses this same actor.
        CharacterId lead = context.Selected[context.Selected.Count - 1];
        return TryFindCharacter(snapshot, lead, out actor);
    }

    private static bool TryFindCharacter(
        WorldSnapshot snapshot,
        CharacterId id,
        out CharacterSnapshot? character)
    {
        character = null;
        foreach (CharacterSnapshot candidate in snapshot.Characters)
        {
            if (candidate.Id.Equals(id))
            {
                character = candidate;
                return true;
            }
        }

        return false;
    }

    private static List<(CharacterId Actor, bool NeedsKidnapRoll)> GetFeedActors(
        UiMenuContext context,
        CharacterSnapshot target,
        WorldSnapshot snapshot)
    {
        var actors = new List<(CharacterId Actor, bool NeedsKidnapRoll)>();
        if (context.Selected.Count == 0)
        {
            return actors;
        }

        if (!context.Shift)
        {
            CharacterId lead = context.Selected[context.Selected.Count - 1];
            if (TryFindCharacter(snapshot, lead, out CharacterSnapshot? leadSnapshot)
                && leadSnapshot is not null
                && CanFeed(leadSnapshot, target, snapshot, out bool leadNeedsRoll))
            {
                actors.Add((lead, leadNeedsRoll));
            }
            return actors;
        }

        var seen = new HashSet<CharacterId>();
        foreach (CharacterId selectedId in context.Selected)
        {
            if (!seen.Add(selectedId)
                || selectedId.Equals(target.Id)
                || !TryFindCharacter(snapshot, selectedId, out CharacterSnapshot? selected)
                || selected is null
                || !CanFeed(selected, target, snapshot, out bool needsRoll))
            {
                continue;
            }
            actors.Add((selectedId, needsRoll));
        }
        return actors;
    }

    private static void EnqueueFeed(UiMenuContext context, CharacterId targetId)
    {
        if (VampireUiCache.Snapshot is not { } snapshot
            || !TryFindCharacter(snapshot, targetId, out CharacterSnapshot? target)
            || target is null)
        {
            return;
        }

        foreach ((CharacterId actor, bool needsKidnapRoll) in GetFeedActors(context, target, snapshot))
        {
            context.Enqueue(
                new StartFeedCommand(actor, targetId, needsKidnapRoll, context.Shift) { Tick = context.Tick });
        }
    }

    private static bool CanFeed(
        CharacterSnapshot actor,
        CharacterSnapshot target,
        WorldSnapshot? snapshot,
        out bool needsKidnapRoll)
    {
        needsKidnapRoll = false;
        bool imprisonedInPlayerOwnedCage = IsInPlayerOwnedCage(target, actor, snapshot);
        if (!actor.IsPlayer
            || actor.Down
            || actor.Body is { Dead: true } or { Unconscious: true }
            || !IsVampire(actor)
            || target.IsPlayer)
        {
            return false;
        }

        if (target.Body is null
            || target.Appearance?.Race is not { } race
            || race.GetBool("is robot", false))
        {
            return false;
        }

        // Hud is a seat-only snapshot detail: it is present for selected or
        // inspected characters but null for a merely pointed menu target.
        // Use the public race/body data for the menu; the live task validation
        // still checks exact blood capacity and remaining blood on start.
        HudView? hud = target.Hud;
        if (hud is not null
            && (hud.Robot
                || hud.BloodCapacity <= 0f
                || !VampireFeedingRules.HasBloodRemaining(hud.Blood, hud.BloodCapacity)))
        {
            return false;
        }

        bool dead = target.Body is { Dead: true };
        bool animal = target.Animal;
        bool unconscious = target.Body is { Unconscious: true };
        bool canPickUp = (target.Down || target.Asleep)
            && target.CarriedBy.IsNone
            && !target.Prison.HasValue;
        bool friendlyOrPlayer = target.IsPlayer
            || target.Faction == actor.Faction
            || target.RegardsLeadFriendly;
        if (!VampireFeedPolicy.IsEligibleTarget(
            organic: true,
            isDead: dead,
            animal: animal,
            unconscious: unconscious,
            bloodRemaining: true,
            canPickUp: canPickUp,
            friendlyOrPlayer: friendlyOrPlayer,
            inPlayerOwnedCage: imprisonedInPlayerOwnedCage))
        {
            return false;
        }

        bool kidnapOffered = !dead
            && !animal
            && !imprisonedInPlayerOwnedCage
            && canPickUp
            && !friendlyOrPlayer
            && VampireUiCache.CanKidnap(actor, target);
        needsKidnapRoll = VampireFeedPolicy.NeedsKidnapRoll(dead, animal, kidnapOffered);
        return true;
    }

    private static bool IsInPlayerOwnedCage(
        CharacterSnapshot target,
        CharacterSnapshot actor,
        WorldSnapshot? snapshot)
    {
        if (target.Prison is not { } prison)
        {
            return false;
        }
        if (snapshot is not null)
        {
            foreach (var seat in snapshot.Players)
            {
                if (seat.Faction == prison.CageOwner)
                {
                    return true;
                }
            }
        }
        return prison.CageOwner == actor.Faction;
    }

    [Flags]
    private enum TurnBlock
    {
        None = 0,
        Hunger = 1,
        Skill = 2,
        CasterTooFar = 4,
        NotInBed = 8,
        Blood = 16,
    }

    private readonly record struct TurnEvaluation(
        bool Offered,
        TurnBlock Blocks,
        float Hunger,
        float Blood,
        float Skill,
        float Strength,
        float TargetDistance,
        bool InBed)
    {
        public bool Available => Offered && Blocks == TurnBlock.None;
    }

    private static TurnEvaluation EvaluateTurn(
        CharacterSnapshot actor,
        CharacterSnapshot target)
    {
        if (!actor.IsPlayer
            || actor.Down
            || actor.Body is { Dead: true } or { Unconscious: true }
            || !IsVampire(actor)
            || target.Animal
            || target.Body is not { Dead: true }
            || !target.CarriedBy.IsNone
            || target.Prison.HasValue
            || (target.IsPlayer && target.Faction != actor.Faction)
            || target.Appearance?.Race is not { } race
            || VampireRaceCatalog.IsVampire(race)
            || !VampireTurningSystem.CanTurnRaceId(race.StringId))
        {
            return new TurnEvaluation(
                false,
                TurnBlock.None,
                -1f,
                -1f,
                -1f,
                -1f,
                float.PositiveInfinity,
                false);
        }

        float hunger = actor.Body?.Hunger ?? -1f;
        float blood = actor.Hud?.Blood ?? -1f;
        int skillIndex = VampirismSystem.SkillIndex;
        float skill = actor.ModSkills is { } actorSkills
            && skillIndex >= 0
            && skillIndex < actorSkills.Count
                ? actorSkills[skillIndex]
                : -1f;
        float strength = target.AllSkills is { } targetSkills
            && (int)StatsEnumerated.Strength < targetSkills.Count
                ? targetSkills[(int)StatsEnumerated.Strength]
                : -1f;
        float targetDistance = DistanceXz(actor.Position, target.Position);
        bool inBed = target.BedPosition.HasValue;
        TurnBlock blocks = TurnBlock.None;
        if (hunger >= 0f && !VampireTurningRules.CanPayHunger(hunger))
        {
            blocks |= TurnBlock.Hunger;
        }
        if (blood >= 0f && !VampireTurningRules.CanPayBlood(blood))
        {
            blocks |= TurnBlock.Blood;
        }
        if (skill >= 0f && strength >= 0f && !VampireTurningRules.CanOverpower(skill, strength))
        {
            blocks |= TurnBlock.Skill;
        }
        if (targetDistance > VampireTurningSystem.TurnReach)
        {
            blocks |= TurnBlock.CasterTooFar;
        }
        if (!inBed)
        {
            blocks |= TurnBlock.NotInBed;
        }
        return new TurnEvaluation(
            true,
            blocks,
            hunger,
            blood,
            skill,
            strength,
            targetDistance,
            inBed);
    }

    private static string TurnFailureMessage(TurnEvaluation turn)
    {
        var reasons = new List<string>(4);
        if ((turn.Blocks & TurnBlock.Hunger) != 0)
        {
            reasons.Add("The vampire needs at least 50 Hunger.");
        }
        if ((turn.Blocks & TurnBlock.Blood) != 0)
        {
            reasons.Add(FormattableString.Invariant(
                $"The vampire needs at least {VampireTurningRules.BloodCost:F0} Blood."));
        }
        if ((turn.Blocks & TurnBlock.Skill) != 0)
        {
            reasons.Add(FormattableString.Invariant(
                $"Vampirism {turn.Skill:F0} must exceed the target's Strength {turn.Strength:F0}."));
        }
        if ((turn.Blocks & TurnBlock.CasterTooFar) != 0)
        {
            reasons.Add(FormattableString.Invariant(
                $"Move the selected vampire within {VampireTurningSystem.TurnReach:F0} units of the target."));
        }
        if ((turn.Blocks & TurnBlock.NotInBed) != 0)
        {
            reasons.Add("Place the dead character inside a bed.");
        }
        return reasons.Count == 0
            ? "Turn is not available."
            : "Turn failed: " + string.Join(" ", reasons);
    }

    internal static string DescribeTurn(
        CharacterSnapshot actor,
        CharacterSnapshot target,
        WorldSnapshot? snapshot)
    {
        TurnEvaluation turn = EvaluateTurn(actor, target);
        return FormattableString.Invariant(
            $"turn-info: offered={turn.Offered};available={turn.Available};blocks={turn.Blocks};hunger={turn.Hunger:F3};blood={turn.Blood:F1};vampSkill={turn.Skill:F1};strength={turn.Strength:F1};targetDistance={turn.TargetDistance:F1};inBed={turn.InBed};turnReach={VampireTurningSystem.TurnReach:F0};ritualSeconds={VampireTurningRules.RitualSeconds:F0};bloodCost={VampireTurningRules.BloodCost:F0}");
    }

    internal static string? TurnFailureNotice(CharacterSnapshot actor, CharacterSnapshot target)
    {
        TurnEvaluation turn = EvaluateTurn(actor, target);
        return turn.Offered && !turn.Available ? TurnFailureMessage(turn) : null;
    }

    private static float DistanceXz(System.Numerics.Vector3 a, System.Numerics.Vector3 b)
    {
        float dx = a.X - b.X;
        float dz = a.Z - b.Z;
        return MathF.Sqrt((dx * dx) + (dz * dz));
    }

    internal static bool IsVampire(CharacterSnapshot character)
    {
        return VampireRaceCatalog.IsVampire(character.Appearance?.Race)
            || VampireRaceCatalog.IsVampire(character.OwnAppearance?.Race);
    }
}
