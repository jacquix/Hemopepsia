using System.Text;
using Hemopepsia.Core;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Carrying;
using Meitou.Simulation.Dialogue;

namespace Hemopepsia.Meitou;

/// <summary>Awake prisoners in a player-owned cage protest being fed from.</summary>
internal static class VampireBloodBagPhrases
{
    private const string PhraseFileName = "blood_bag_phrases.txt";

    private static readonly string[] DefaultLines =
    [
        "Get away from me, bloodsucker!",
        "No! Stay away!",
        "Filthy creature. I hate you.",
        "Please let me go!",
        "I'll kill you when I get out of here.",
    ];

    private static string? _folder;

    public static void Initialize(ModContext context)
    {
        _folder = context.Folder;
        string path = Path.Combine(_folder, PhraseFileName);
        try
        {
            if (File.Exists(path))
            {
                int count = ReadLines(path).Count;
                context.Log($"blood bag phrases: loaded {count} line(s) from {PhraseFileName}");
            }
            else
            {
                context.Log(
                    $"blood bag phrases: {PhraseFileName} not found; using {DefaultLines.Length} built-in defaults");
            }
        }
        catch (Exception exception)
        {
            context.LogError(
                $"blood bag phrases: could not read {PhraseFileName}; using built-in defaults: {exception.Message}");
        }
    }

    public static bool TryReact(
        World world,
        int actorSlot,
        int targetSlot,
        CharacterId actorId,
        MedicalState targetMedical,
        RngPurpose purpose)
    {
        if (targetMedical.Dead
            || targetMedical.Unconscious
            || !world.Characters.Next[targetSlot].Alive
            || CarrySystem.Asleep(world.Characters, targetSlot))
        {
            return false;
        }

        DialogueSystem? dialogue = world.SystemOf<DialogueSystem>();
        if (dialogue is null)
        {
            return false;
        }
        IReadOnlyList<string> lines = CurrentLines();
        if (lines.Count == 0)
        {
            return false;
        }

        CharacterId targetId = world.Characters.IdOf(targetSlot);
        string line = lines[SelectLine(world, targetId, purpose, lines.Count)];
        var options = SpeechOptions.Default with
        {
            OnlyWhenFree = true,
            Facing = actorId,
            Logged = true,
        };
        return dialogue.Say(world, targetId, line, options);
    }

    private static int SelectLine(World world, CharacterId targetId, RngPurpose purpose, int lineCount)
    {
        ulong roll = Rng.Hash(
            world.Seed,
            Rng.Key(targetId),
            purpose,
            unchecked((ulong)world.Tick + 0xA24BAED4963EE407UL));
        int index = (int)(Rng.Float(roll) * lineCount);
        return Math.Clamp(index, 0, lineCount - 1);
    }

    private static IReadOnlyList<string> CurrentLines()
    {
        if (_folder is not null)
        {
            string path = Path.Combine(_folder, PhraseFileName);
            try
            {
                if (File.Exists(path))
                {
                    return ReadLines(path);
                }
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // A transient or invalid edit must not stop feeding.
            }
        }

        return DefaultLines;
    }

    private static IReadOnlyList<string> ReadLines(string path)
    {
        return WitnessPhraseRules.Parse(File.ReadAllLines(path, Encoding.UTF8));
    }
}
