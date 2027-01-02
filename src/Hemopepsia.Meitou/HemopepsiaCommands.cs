using System.Globalization;
using Hemopepsia.Core;
using Meitou.Data;
using Meitou.Data.Gameplay.Bodies;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Production;

namespace Hemopepsia.Meitou;

/// <summary>Local console diagnostics used by the manual in-game verification pass.</summary>
internal static class HemopepsiaCommands
{
    public static string StartFeed(ConsoleCommandContext context)
    {
        if (context.Selected.Count == 0)
        {
            return "hemo-debug-feed: no selected actor";
        }

        if (context.Arguments.Count == 0
            || !TryParseCharacterId(context.Arguments[0], out CharacterId target))
        {
            return "usage: hemo-debug-feed <c:slot.generation> [permanent]";
        }

        bool permanent = context.Arguments.Count > 1
            && string.Equals(context.Arguments[1], "permanent", StringComparison.OrdinalIgnoreCase);
        context.Enqueue(new StartFeedCommand(context.Selected[0], target, NeedsKidnapRoll: true, permanent) { Tick = context.Tick });
        return FormattableString.Invariant(
            $"hemo-debug-feed: queued actor={context.Selected[0]};target={target};permanent={permanent}");
    }

    public static string Status(ConsoleCommandContext context)
    {
        string feed = HemopepsiaRuntime.Feed?.Describe() ?? "feed=unavailable";
        string sun = HemopepsiaRuntime.Sun?.Describe() ?? "sun=unavailable";
        string note = HemopepsiaNote.Describe();
        string vampirism = HemopepsiaRuntime.Vampirism?.Describe() ?? "vampirism=unavailable";
        string turning = HemopepsiaRuntime.Turn?.Describe() ?? "turning=unavailable";
        string activity = "none";
        string orders = "none";
        int feedJobs = -1;
        float vampSkill = -1f;
        float strength = -1f;
        float selectedHunger = -1f;
        float selectedBlood = -1f;
        float hudBlood = -1f;
        float hudBloodCapacity = -1f;
        int selectedSquad = -1;
        string selectedRecord = "none";
        string feedJobTargets = "none";
        if (context.Selected.Count > 0 && context.Snapshot is { } snapshot)
        {
            CharacterId selected = context.Selected[0];
            foreach (CharacterSnapshot character in snapshot.Characters)
            {
                if (character.Id.Equals(selected))
                {
                    activity = character.Activity ?? "null";
                    orders = character.Orders.ToString();
                    int skillIndex = VampirismSystem.SkillIndex;
                    if (character.ModSkills is { } modSkills
                        && skillIndex >= 0
                        && skillIndex < modSkills.Count)
                    {
                        vampSkill = modSkills[skillIndex];
                    }
                    if (character.AllSkills is { } allSkills
                        && (int)StatsEnumerated.Strength < allSkills.Count)
                    {
                        strength = allSkills[(int)StatsEnumerated.Strength];
                    }
                    selectedHunger = character.Body?.Hunger ?? -1f;
                    selectedBlood = character.Body?.Blood ?? -1f;
                    hudBlood = character.Hud?.Blood ?? -1f;
                    hudBloodCapacity = character.Hud?.BloodCapacity ?? -1f;
                    selectedSquad = character.SquadId;
                    selectedRecord = character.RecordId ?? "null";
                    feedJobs = 0;
                    var targets = new List<string>();
                    foreach (PermaJob job in character.Jobs)
                    {
                        if (job.Type == VampireFeedSystem.Row)
                        {
                            feedJobs++;
                            targets.Add(job.Character.IsNone ? "none" : job.Character.ToString());
                        }
                    }
                    feedJobTargets = string.Join(",", targets);
                    break;
                }
            }
        }
        return FormattableString.Invariant(
            $"{feed};{sun};{note};{vampirism};{turning};selected.activity={activity};selected.orders={orders};selected.feedJobs={feedJobs};selected.feedJobTargets=[{feedJobTargets}];selected.squad={selectedSquad};selected.record={selectedRecord};selected.vampSkill={vampSkill:F1};selected.strength={strength:F1};selected.hunger={selectedHunger:F3};selected.blood={selectedBlood:F4};selected.hudBlood={hudBlood:F3};selected.hudBloodCapacity={hudBloodCapacity:F3};creation.pending={VampireCreation.Pending};creation.active={VampireCreation.Active}");
    }

    public static string SetHunger(ConsoleCommandContext context)
    {
        if (context.Selected.Count == 0)
        {
            return "hemo-debug-hunger: no selected actor";
        }
        if (context.Arguments.Count == 0
            || !float.TryParse(
                context.Arguments[0],
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out float hunger)
            || !float.IsFinite(hunger))
        {
            return "usage: hemo-debug-hunger <0..3>";
        }

        hunger = Math.Clamp(hunger, 0f, VampireFeedingRules.MaxHunger);
        context.Enqueue(new SetHungerCommand(context.Selected[0], hunger) { Tick = context.Tick });
        return FormattableString.Invariant(
            $"hemo-debug-hunger: queued actor={context.Selected[0]};hunger={hunger:F3}");
    }

    public static string Turn(ConsoleCommandContext context)
    {
        if (context.Selected.Count == 0)
        {
            return "hemo-debug-turn: no selected actor";
        }
        if (context.Arguments.Count == 0
            || !TryParseCharacterId(context.Arguments[0], out CharacterId target))
        {
            return "usage: hemo-debug-turn <c:slot.generation>";
        }

        CharacterId actor = context.Selected[^1];
        if (VampireUiCache.Snapshot is { } snapshot)
        {
            CharacterSnapshot? actorSnapshot = null;
            CharacterSnapshot? targetSnapshot = null;
            foreach (CharacterSnapshot character in snapshot.Characters)
            {
                if (character.Id.Equals(actor))
                {
                    actorSnapshot = character;
                }
                if (character.Id.Equals(target))
                {
                    targetSnapshot = character;
                }
            }
            if (actorSnapshot is not null
                && targetSnapshot is not null
                && VampireUiExtension.TurnFailureNotice(actorSnapshot, targetSnapshot) is { } notice)
            {
                context.Enqueue(new TurnFailureNoticeCommand(actor, target, notice) { Tick = context.Tick });
                return FormattableString.Invariant(
                    $"hemo-debug-turn: queued unavailable notice;actor={actor};target={target}");
            }
        }
        context.Enqueue(new TurnCommand(actor, target) { Tick = context.Tick });
        return FormattableString.Invariant(
            $"hemo-debug-turn: queued actor={actor};target={target}");
    }

    public static string SetVampirism(ConsoleCommandContext context)
    {
        if (context.Selected.Count == 0)
        {
            return "hemo-debug-vampirism: no selected actor";
        }
        if (context.Arguments.Count == 0
            || !float.TryParse(
                context.Arguments[0],
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out float level)
            || !float.IsFinite(level))
        {
            return "usage: hemo-debug-vampirism <0..100>";
        }

        level = Math.Clamp(level, 0f, 100f);
        context.Enqueue(new SetVampirismCommand(context.Selected[0], level) { Tick = context.Tick });
        return FormattableString.Invariant(
            $"hemo-debug-vampirism: queued actor={context.Selected[0]};level={level:F1}");
    }

    public static string TurnInfo(ConsoleCommandContext context)
    {
        if (context.Selected.Count == 0)
        {
            return "hemo-debug-turn-info: no selected actor";
        }
        if (context.Arguments.Count == 0
            || !TryParseCharacterId(context.Arguments[0], out CharacterId targetId))
        {
            return "usage: hemo-debug-turn-info <c:slot.generation>";
        }
        if (VampireUiCache.Snapshot is not { } snapshot)
        {
            return "hemo-debug-turn-info: no frame snapshot";
        }

        CharacterId actorId = context.Selected[^1];
        CharacterSnapshot? actor = null;
        CharacterSnapshot? target = null;
        foreach (CharacterSnapshot character in snapshot.Characters)
        {
            if (character.Id.Equals(actorId))
            {
                actor = character;
            }
            if (character.Id.Equals(targetId))
            {
                target = character;
            }
        }
        if (actor is null || target is null)
        {
            return "hemo-debug-turn-info: actor or target not in snapshot";
        }
        return VampireUiExtension.DescribeTurn(actor, target, snapshot);
    }

    public static string PutInBed(ConsoleCommandContext context)
    {
        if (context.Arguments.Count == 0
            || !TryParseCharacterId(context.Arguments[0], out CharacterId target))
        {
            return "usage: hemo-debug-putinbed <c:slot.generation>";
        }
        context.Enqueue(new PutInBedCommand(target) { Tick = context.Tick });
        return FormattableString.Invariant($"hemo-debug-putinbed: queued target={target}");
    }

    public static string PutInCage(ConsoleCommandContext context)
    {
        if (context.Arguments.Count == 0
            || !TryParseCharacterId(context.Arguments[0], out CharacterId target))
        {
            return "usage: hemo-debug-putincage <c:slot.generation>";
        }
        context.Enqueue(new PutInCageCommand(target) { Tick = context.Tick });
        return FormattableString.Invariant($"hemo-debug-putincage: queued target={target}");
    }

    public static string Races(GameDatabase data)
    {
        IReadOnlyList<string> clones = VampireRaceCatalog.CloneIds(data);
        int gasImmune = VampireRaceCatalog.GasImmuneCloneCount(data);
        return FormattableString.Invariant(
            $"vampireClones={clones.Count};gasImmune={gasImmune};ids=[{string.Join(", ", clones)}]");
    }

    public static bool TryParseCharacterId(string text, out CharacterId id)
    {
        id = CharacterId.None;
        if (!text.StartsWith("c:", StringComparison.Ordinal))
        {
            return false;
        }

        string[] parts = text[2..].Split('.', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 2
            || !int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int slot)
            || !int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int generation))
        {
            return false;
        }

        id = new CharacterId(slot, generation);
        return true;
    }
}

internal sealed record SetHungerCommand(CharacterId Actor, float Hunger) : SimCommand;

internal sealed record SetVampirismCommand(CharacterId Actor, float Level) : SimCommand;
