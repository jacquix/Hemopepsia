using Hemopepsia.Core;
using Meitou.Data;
using Meitou.Modding;
using Meitou.Simulation;

namespace Hemopepsia.Meitou;

/// <summary>Code-mod entry point: data changes, world system, UI and patches.</summary>
public sealed class HemopepsiaMod : IMod, IModDataPhase
{
    public void EditData(ModDataContext context)
    {
    }

    public void EditLateData(ModDataContext context)
    {
        VampireRaceCatalog.CreateInLateData(context);
        HemopepsiaNote.CreateInLateData(context);
    }

    public void Initialize(ModContext context)
    {
        HemopepsiaNote.Initialize(context);
        context.Harmony.PatchAll(typeof(HemopepsiaMod).Assembly);
        SunExposureSystem.Register(context);
        VampirismSystem.Register(context);
        VampireWitnessRemarks.Initialize(context);
        context.AddLookExtras(VampireEyeTintLook.Extras);
        context.AddJobType(VampireFeedSystem.Row, "Feed");
        context.AddSystem(
            ModIdentity.Id,
            _ => new VampireFeedSystem(context.Data, context.RngPurpose),
            SystemAnchor.End);
        context.AddSystem(
            ModIdentity.Id + ".vampirism",
            _ => new VampirismSystem(),
            SystemAnchor.End);
        context.AddSystem(
            ModIdentity.Id + ".sun-exposure",
            _ => new SunExposureSystem(),
            SystemAnchor.End);
        context.AddUi(new VampireUiExtension());
        context.AddFrame(
            frame =>
            {
                VampireUiCache.Snapshot = frame.Snapshot;
                VampireUiCache.ContextMenu = frame.Ui.ContextMenuWindow;
                SunExposureWeatherCache.Update(frame);
            });

        GameDatabase data = context.Data;
        context.AddConsoleCommand(
            "hemo-debug-race",
            "hemo-debug-race",
            "Show the vampire race clones present in the merged data.",
            _ => HemopepsiaCommands.Races(data));
        context.AddConsoleCommand(
            "hemo-debug-feed",
            "hemo-debug-feed <c:slot.generation>",
            "Start the Feed task from the selected character on one target.",
            HemopepsiaCommands.StartFeed);
        context.AddConsoleCommand(
            "hemo-debug-status",
            "hemo-debug-status",
            "Show feeding and explicit-vampire-creation state for in-game verification.",
            HemopepsiaCommands.Status);
    }
}
