using System.Globalization;
using Meitou.Data;
using Meitou.Modding;
using Meitou.Simulation;

namespace Hemopepsia.Meitou;

/// <summary>Local-only spike console controls and the shared diagnostic state.</summary>
internal static class SpikeRuntime
{
    public static FeedSpikeSystem? Feed;
    public static int PromptShownCount;
    public static int PromptYesCount;
    public static bool PromptPending;
    public static int EditorRaceCalls;
    public static bool EditorSawClone;
    public static bool EditorSawPromptPending;
    public static string LastEditorRaces = "none";
}

internal sealed record StartFeedSpikeCommand(CharacterId Actor, CharacterId Target) : SimCommand;

internal static class SpikeCommands
{
    public static string Feed(ConsoleCommandContext context)
    {
        if (context.Selected.Count == 0)
        {
            return "hemo-spike-feed: no selected actor";
        }

        if (context.Arguments.Count == 0 || !TryParseCharacterId(context.Arguments[0], out CharacterId target))
        {
            return "usage: hemo-spike-feed <c:slot.generation>";
        }

        context.Enqueue(new StartFeedSpikeCommand(context.Selected[0], target) { Tick = context.Tick });
        return FormattableString.Invariant($"hemo-spike-feed: queued actor={context.Selected[0]};target={target}");
    }

    public static string Status(ConsoleCommandContext context)
    {
        string feed = SpikeRuntime.Feed?.Status() ?? "feed.active=unknown";
        string prompts = FormattableString.Invariant(
            $"{feed};prompt.shown={SpikeRuntime.PromptShownCount};prompt.yes={SpikeRuntime.PromptYesCount};prompt.pending={SpikeRuntime.PromptPending}");
        return prompts + FormattableString.Invariant(
            $";editor.calls={SpikeRuntime.EditorRaceCalls};editor.sawClone={SpikeRuntime.EditorSawClone};editor.sawPending={SpikeRuntime.EditorSawPromptPending};editor.lastRaces=[{SpikeRuntime.LastEditorRaces}]");
    }

    public static string RaceReport(GameDatabase data)
    {
        return VampireRaceSpike.Report(data);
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
