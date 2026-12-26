using Meitou.Data;
using Meitou.Data.Characters;
using Meitou.Data.Fcs;
using Meitou.Modding;

namespace Hemopepsia.Meitou;

/// <summary>Spike 1: add one cloned playable race in the code-mod data phase.</summary>
internal static class VampireRaceSpike
{
    public const string CloneId = "hemo-spike-greenlander-vampire";
    public const string CloneName = "Greenlander Vampire";

    public static void EditLateData(ModDataContext context)
    {
        GameDatabase data = context.Data;
        if (data.Find(CloneId) is not null)
        {
            context.Log($"spike clone already present: {CloneId}");
            return;
        }

        GameRecord? original = FindGreenlander(data);
        if (original is null)
        {
            context.LogError("spike clone source was not found: Greenlander");
            return;
        }

        var source = original.ToFcsRecord();
        var clone = context.Add(CloneId, FcsRecordType.Race, CloneName);
        CopyRecord(source, clone);

        int groups = 0;
        foreach (GameRecord group in data.OfType(FcsRecordType.RaceGroup))
        {
            IReadOnlyList<GameReference> references = group.GetReferences("races");
            GameReference originalReference = references.FirstOrDefault(
                reference => string.Equals(reference.TargetStringId, original.StringId, StringComparison.OrdinalIgnoreCase));
            if (originalReference.TargetStringId is null)
            {
                continue;
            }

            FcsRecord change = context.Edit(group.StringId);
            var expanded = new List<FcsReference>(references.Count + 1);
            foreach (GameReference reference in references)
            {
                ReferenceValues values = reference.Values;
                expanded.Add(new FcsReference(
                    reference.TargetStringId,
                    values.Value0,
                    values.Value1,
                    values.Value2));
            }

            expanded.Add(new FcsReference(
                CloneId,
                originalReference.Values.Value0,
                originalReference.Values.Value1,
                originalReference.Values.Value2));
            change.References["races"] = expanded;
            groups++;
        }

        context.Log(
            $"spike clone queued id={CloneId}; original={original.StringId}; groupReferencesAdded={groups}");
    }

    public static string Report(GameDatabase data)
    {
        GameRecord? clone = data.Find(CloneId);
        if (clone is null)
        {
            return $"clone.found=false;id={CloneId}";
        }

        IReadOnlyList<EditorRaceGroup> playable = PlayableRaces.Of(data);
        bool inEditor = playable.Any(
            group => group.Races.Any(race => string.Equals(race.StringId, CloneId, StringComparison.OrdinalIgnoreCase)));
        bool originalExists = data.Find("17-gamedata.quack") is not null;
        return FormattableString.Invariant(
            $"clone.found=true;id={clone.StringId};name={clone.BaseName};type={clone.Type};playableList={inEditor};originalId17Exists={originalExists}");
    }

    private static GameRecord? FindGreenlander(GameDatabase data)
    {
        foreach (GameRecord race in data.OfType(FcsRecordType.Race))
        {
            if (string.Equals(race.BaseName, "Greenlander", StringComparison.OrdinalIgnoreCase))
            {
                return race;
            }
        }

        return data.Find("17-gamedata.quack");
    }

    private static void CopyRecord(FcsRecord source, FcsRecord destination)
    {
        destination.Flags = source.Flags;
        foreach (KeyValuePair<string, bool> pair in source.Bools)
        {
            destination.Bools[pair.Key] = pair.Value;
        }

        foreach (KeyValuePair<string, int> pair in source.Ints)
        {
            destination.Ints[pair.Key] = pair.Value;
        }

        foreach (KeyValuePair<string, float> pair in source.Floats)
        {
            destination.Floats[pair.Key] = pair.Value;
        }

        foreach (KeyValuePair<string, string> pair in source.Strings)
        {
            destination.Strings[pair.Key] = pair.Value;
        }

        foreach (KeyValuePair<string, string> pair in source.Filenames)
        {
            destination.Filenames[pair.Key] = pair.Value;
        }

        foreach (KeyValuePair<string, System.Numerics.Vector3> pair in source.Vector3S)
        {
            destination.Vector3S[pair.Key] = pair.Value;
        }

        foreach (KeyValuePair<string, System.Numerics.Vector4> pair in source.Vector4S)
        {
            destination.Vector4S[pair.Key] = pair.Value;
        }

        foreach (KeyValuePair<string, List<FcsReference>> pair in source.References)
        {
            destination.References[pair.Key] = [.. pair.Value];
        }

        foreach (FcsInstance instance in source.Instances)
        {
            var copy = new FcsInstance
            {
                Id = instance.Id,
                Position = instance.Position,
                Rotation = instance.Rotation,
                Target = instance.Target,
            };
            copy.States.AddRange(instance.States);
            destination.Instances.Add(copy);
        }
    }
}
