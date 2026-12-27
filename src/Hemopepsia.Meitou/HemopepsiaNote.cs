using System.Text;
using Hemopepsia.Core;
using Meitou.Data;
using Meitou.Data.Fcs;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Items;

namespace Hemopepsia.Meitou;

/// <summary>Creates the startup note item and grants one at completed vampire creation.</summary>
internal static class HemopepsiaNote
{
    private const string ResourceName = "Hemopepsia.Meitou.TechHuntersNotes.txt";

    // These are stocked Wanted notes: a normal 1x1 Letter-icon parchment note.
    private static readonly string[] TemplateIds =
    [
        "56685-Dialogue.mod",
        "56682-Dialogue.mod",
        "56790-Dialogue.mod",
        "44921-rebirth.mod",
    ];

    private static ItemFactory? _items;

    public static string LastGrant { get; private set; } = "none";

    public static void Initialize(ModContext context)
    {
        _items = context.Population.Items;
    }

    public static void CreateInLateData(ModDataContext context)
    {
        GameDatabase data = context.Data;
        if (data.Find(HemopepsiaNoteIdentity.Id) is not null)
        {
            context.Log($"wanted note: {HemopepsiaNoteIdentity.Id} already exists; left unchanged");
            return;
        }

        GameRecord? template = FindTemplate(data);
        if (template is null)
        {
            context.LogError("wanted note: no Wanted-note template was found");
            return;
        }

        string? content = ReadContent(out string error);
        if (content is null)
        {
            context.LogError($"wanted note: {error}");
            return;
        }

        FcsRecord note = context.Add(
            HemopepsiaNoteIdentity.Id,
            FcsRecordType.Item,
            HemopepsiaNoteIdentity.Title);
        VampireRaceCatalog.CopyRecord(template.ToFcsRecord(), note);
        note.Strings["description"] = content;
        context.Log(
            $"wanted note: created {HemopepsiaNoteIdentity.Id} from {template.StringId}; descriptionChars={content.Length}");
    }

    public static bool Grant(World world, IReadOnlyList<CharacterId>? members)
    {
        if (_items is null || members is null)
        {
            LastGrant = "unavailable";
            return false;
        }

        foreach (CharacterId member in members)
        {
            if (!world.Characters.TryResolveNext(member, out int slot))
            {
                continue;
            }

            CharacterCold? cold = world.Characters.Cold(slot);
            if (cold is null || !cold.IsPlayer || !VampireRaceCatalog.IsVampire(cold.Race))
            {
                continue;
            }

            ItemInstance? note = _items.Create(HemopepsiaNoteIdentity.Id, quantity: 1, quality: 1f);
            if (note is null)
            {
                LastGrant = $"{member}:create-failed";
                return false;
            }

            bool added = cold.Inventory is { } inventory && inventory.Add(note);
            LastGrant = added ? member.ToString() : $"{member}:no-room";
            return added;
        }

        LastGrant = "no-player-vampire";
        return false;
    }

    public static string Describe() => $"note.lastGrant={LastGrant}";

    private static GameRecord? FindTemplate(GameDatabase data)
    {
        foreach (string id in TemplateIds)
        {
            GameRecord? record = data.Find(id);
            if (record is not null
                && record.Type == FcsRecordType.Item
                && record.GetInt("item function", 0) == 13)
            {
                return record;
            }
        }

        foreach (GameRecord record in data.OfType(FcsRecordType.Item))
        {
            if (record.Name.StartsWith("WANTED:", StringComparison.OrdinalIgnoreCase)
                && record.GetInt("item function", 0) == 13)
            {
                return record;
            }
        }

        return null;
    }

    private static string? ReadContent(out string error)
    {
        error = "";
        using Stream? stream = typeof(HemopepsiaNote).Assembly.GetManifestResourceStream(ResourceName);
        if (stream is null)
        {
            error = $"embedded resource {ResourceName} is missing";
            return null;
        }

        try
        {
            using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
            return reader.ReadToEnd();
        }
        catch (Exception exception)
        {
            error = $"could not read {ResourceName}: {exception.Message}";
            return null;
        }
    }
}
