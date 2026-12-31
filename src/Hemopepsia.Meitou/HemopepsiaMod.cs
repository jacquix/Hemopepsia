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
        VampireBloodBagPhrases.Initialize(context);
        context.AddLookExtras(VampireEyeTintLook.Extras);
        context.AddJobType(VampireFeedSystem.Row, "Feed");
        context.AddJobType(VampireTurningSystem.TurnRow, "Turn");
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
        context.AddSystem(
            ModIdentity.Id + ".turning",
            _ => new VampireTurningSystem(context.Data),
            SystemAnchor.End);
        VampireTurningSystem.Prepare(context.Data);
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
        context.AddConsoleCommand(
            "hemo-debug-hunger",
            "hemo-debug-hunger <0..3>",
            "Set the first selected character's Hunger for local verification.",
            HemopepsiaCommands.SetHunger);
        context.AddConsoleCommand(
            "hemo-debug-turn",
            "hemo-debug-turn <c:slot.generation>",
            "Ask the selected vampire to turn one dead NPC.",
            HemopepsiaCommands.Turn);
        context.AddConsoleCommand(
            "hemo-debug-vampirism",
            "hemo-debug-vampirism <0..100>",
            "Set the first selected character's Vampirism level for local verification.",
            HemopepsiaCommands.SetVampirism);
        context.AddConsoleCommand(
            "hemo-debug-turn-info",
            "hemo-debug-turn-info <c:slot.generation>",
            "Describe the snapshot Turn-row gates for the current selection and a target.",
            HemopepsiaCommands.TurnInfo);
        context.AddConsoleCommand(
            "hemo-debug-putinbed",
            "hemo-debug-putinbed <c:slot.generation>",
            "Put one character into its nearest bed for local Turn verification.",
            HemopepsiaCommands.PutInBed);
        context.AddConsoleCommand(
            "hemo-debug-putincage",
            "hemo-debug-putincage <c:slot.generation>",
            "Put one character into its nearest cage for local blood-bag verification.",
            HemopepsiaCommands.PutInCage);
    }
}
