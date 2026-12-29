using System.Reflection;
using Hemopepsia.Core;
using HarmonyLib;
using Meitou.Game.Ui;
using Meitou.Simulation;

namespace Hemopepsia.Meitou;

internal static class HemopepsiaRuntime
{
    public static VampireFeedSystem? Feed;
    public static SunExposureSystem? Sun;
    public static VampirismSystem? Vampirism;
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
            || target.Id.Equals(actor.Id)
            || !CanFeed(actor, target, out bool needsKidnapRoll))
        {
            return [];
        }

        CharacterId actorId = actor.Id;
        CharacterId targetId = target.Id;
        string caption = VampireFeedPolicy.CaptionWithChance(needsKidnapRoll, target.KidnapChance);
        return
        [
            new UiMenuVerb(caption, () => context.Enqueue(
                new StartFeedCommand(actorId, targetId, needsKidnapRoll, context.Shift) { Tick = context.Tick })),
        ];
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
        foreach (CharacterSnapshot candidate in snapshot.Characters)
        {
            if (candidate.Id.Equals(lead))
            {
                actor = candidate;
                break;
            }
        }

        return actor is not null;
    }

    private static bool CanFeed(
        CharacterSnapshot actor,
        CharacterSnapshot target,
        out bool needsKidnapRoll)
    {
        needsKidnapRoll = false;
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
            friendlyOrPlayer: friendlyOrPlayer))
        {
            return false;
        }

        bool kidnapOffered = !dead
            && !animal
            && canPickUp
            && !friendlyOrPlayer
            && VampireUiCache.CanKidnap(actor, target);
        needsKidnapRoll = VampireFeedPolicy.NeedsKidnapRoll(dead, animal, kidnapOffered);
        return true;
    }

    internal static bool IsVampire(CharacterSnapshot character)
    {
        return VampireRaceCatalog.IsVampire(character.Appearance?.Race)
            || VampireRaceCatalog.IsVampire(character.OwnAppearance?.Race);
    }
}
