using System.Globalization;
using Meitou.Data;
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
        string activity = "none";
        int feedJobs = -1;
        if (context.Selected.Count > 0 && context.Snapshot is { } snapshot)
        {
            CharacterId selected = context.Selected[0];
            foreach (CharacterSnapshot character in snapshot.Characters)
            {
                if (character.Id.Equals(selected))
                {
                    activity = character.Activity ?? "null";
                    feedJobs = 0;
                    foreach (PermaJob job in character.Jobs)
                    {
                        if (job.Type == VampireFeedSystem.Row)
                        {
                            feedJobs++;
                        }
                    }
                    break;
                }
            }
        }
        return FormattableString.Invariant(
            $"{feed};{sun};{note};{vampirism};selected.activity={activity};selected.feedJobs={feedJobs};creation.pending={VampireCreation.Pending};creation.active={VampireCreation.Active}");
    }

    public static string Races(GameDatabase data)
    {
        IReadOnlyList<string> clones = VampireRaceCatalog.CloneIds(data);
        return FormattableString.Invariant(
            $"vampireClones={clones.Count};ids=[{string.Join(", ", clones)}]");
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
