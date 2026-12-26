using Hemopepsia.Core;
using Meitou.Data;
using Meitou.Modding;
using Meitou.Simulation;

namespace Hemopepsia.Meitou;

/// <summary>Code-mod entry point and temporary spike scaffolding.</summary>
public sealed class HemopepsiaMod : IMod, IModDataPhase
{
    public void EditData(ModDataContext context)
    {
    }

    public void EditLateData(ModDataContext context)
    {
        VampireRaceSpike.EditLateData(context);
    }

    public void Initialize(ModContext context)
    {
        context.Harmony.PatchAll(typeof(HemopepsiaMod).Assembly);
        context.AddJobType(FeedSpikeSystem.Row, "Hemopepsia spike feeding");
        context.AddSystem(ModIdentity.Id, _ => new FeedSpikeSystem(), SystemAnchor.End);

        GameDatabase data = context.Data;
        context.AddConsoleCommand(
            "hemo-spike-race",
            "hemo-spike-race",
            "Show whether the Spike 1 cloned vampire race exists and is editor-playable.",
            _ => SpikeCommands.RaceReport(data));
        context.AddConsoleCommand(
            "hemo-spike-feed",
            "hemo-spike-feed <c:slot.generation>",
            "Start the Spike 2 feeding task from the selected character on one target.",
            SpikeCommands.Feed);
        context.AddConsoleCommand(
            "hemo-spike-status",
            "hemo-spike-status",
            "Show the latest Spike 2 feeding evidence and the Spike 3 prompt creation state.",
            SpikeCommands.Status);
    }
}
