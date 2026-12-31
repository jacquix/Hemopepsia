using Hemopepsia.Core;
using Meitou.Data;
using Meitou.Data.Fcs;
using Meitou.Data.Gameplay.Bodies;
using Meitou.Data.World;
using Meitou.Modding;

namespace Hemopepsia.Meitou;

/// <summary>Creates and identifies the playable organic vampire race copies.</summary>
internal static class VampireRaceCatalog
{
    public static void CreateInLateData(ModDataContext context)
    {
        GameDatabase data = context.Data;
        var groups = new List<(GameRecord Group, IReadOnlyList<GameReference> References)>();
        foreach (GameRecord group in data.OfType(FcsRecordType.RaceGroup))
        {
            IReadOnlyList<GameReference> references = group.GetReferences("races");
            if (references.Count > 0)
            {
                groups.Add((group, references));
            }
        }

        var originals = new List<GameRecord>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach ((GameRecord _, IReadOnlyList<GameReference> references) in groups)
        {
            foreach (GameReference reference in references)
            {
                GameRecord? race = data.Find(reference.TargetStringId);
                if (race is null
                    || race.Type != FcsRecordType.Race
                    || IsVampire(race)
                    || !seen.Add(race.StringId)
                    || !IsEligibleOrganicPlayableRace(race))
                {
                    continue;
                }

                originals.Add(race);
            }
        }

        var cloneByOriginal = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        int created = 0;
        foreach (GameRecord original in originals)
        {
            string cloneId = VampireRaceIdentity.CloneId(original.StringId);
            cloneByOriginal[original.StringId] = cloneId;
            if (data.Find(cloneId) is not null)
            {
                continue;
            }

            var clone = context.Add(
                cloneId,
                FcsRecordType.Race,
                VampireRaceIdentity.CloneName(original.BaseName));
            CopyRecord(original.ToFcsRecord(), clone);
            AddGasImmunity(clone);
            created++;
        }

        int changedGroups = 0;
        foreach ((GameRecord group, IReadOnlyList<GameReference> references) in groups)
        {
            var expanded = new List<FcsReference>(references.Count + originals.Count);
            var referencedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            bool changed = false;
            foreach (GameReference reference in references)
            {
                referencedIds.Add(reference.TargetStringId);
                ReferenceValues values = reference.Values;
                expanded.Add(new FcsReference(
                    reference.TargetStringId,
                    values.Value0,
                    values.Value1,
                    values.Value2));
            }

            foreach (GameReference reference in references)
            {
                if (!cloneByOriginal.TryGetValue(reference.TargetStringId, out string? cloneId)
                    || !referencedIds.Add(cloneId))
                {
                    continue;
                }

                ReferenceValues values = reference.Values;
                expanded.Add(new FcsReference(cloneId, values.Value0, values.Value1, values.Value2));
                changed = true;
            }

            if (!changed)
            {
                continue;
            }

            FcsRecord edit = context.Edit(group.StringId);
            edit.References["races"] = expanded;
            changedGroups++;
        }

        context.Log(
            $"vampire races: {created} created; source={string.Join(", ", originals.Select(race => race.StringId))}; " +
            $"groupsUpdated={changedGroups}");
        if (originals.Count == 0)
        {
            context.LogError("vampire races: no eligible organic playable race was found in the loaded race groups");
        }
    }

    public static IReadOnlyList<string> CloneIds(GameDatabase data)
    {
        var ids = new List<string>();
        foreach (GameRecord race in data.OfType(FcsRecordType.Race))
        {
            if (IsVampire(race))
            {
                ids.Add(race.StringId);
            }
        }

        return ids;
    }

    public static int GasImmuneCloneCount(GameDatabase data)
    {
        int count = 0;
        foreach (GameRecord race in data.OfType(FcsRecordType.Race))
        {
            if (IsVampire(race) && HasGasImmunity(race.ToFcsRecord()))
            {
                count++;
            }
        }
        return count;
    }

    public static bool IsVampire(GameRecord? race) =>
        race is not null && VampireRaceIdentity.IsVampireRaceId(race.StringId);

    public static bool IsVampire(RaceData? race) =>
        race is not null && VampireRaceIdentity.IsVampireRaceId(race.StringId);

    private static bool IsEligibleOrganicPlayableRace(GameRecord race) =>
        race.GetBool("playable", true)
        && race.GetPath("editor limits", "").Length > 0
        && !race.GetBool("is robot", false);

    internal static void CopyRecord(FcsRecord source, FcsRecord destination)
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

    private static void AddGasImmunity(FcsRecord race)
    {
        int index = 0;
        while (race.Ints.TryGetValue($"weather immunity{index}", out int kind))
        {
            if (kind == (int)WeatherAffecting.Gas)
            {
                return;
            }
            index++;
        }
        race.Ints[$"weather immunity{index}"] = (int)WeatherAffecting.Gas;
    }

    private static bool HasGasImmunity(FcsRecord race)
    {
        int index = 0;
        while (race.Ints.TryGetValue($"weather immunity{index}", out int kind))
        {
            if (kind == (int)WeatherAffecting.Gas)
            {
                return true;
            }
            index++;
        }
        return false;
    }
}
