using System.Numerics;
using Meitou.Simulation;
using Meitou.Simulation.Aggro;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Carrying;
using Meitou.Simulation.Crime;
using Meitou.Simulation.Dialogue;
using Meitou.Simulation.Perception;
using Meitou.Simulation.Player;

namespace Hemopepsia.Meitou;

/// <summary>Ambient remarks from nearby non-player witnesses of a legal feeding.</summary>
internal static class VampireWitnessRemarks
{
    private static readonly string[] Lines =
    [
        "Ugh. Disgusting.",
        "Damn cannibals.",
        "I'd rather starve.",
        "What in the wastes is wrong with you?",
        "Keep that bloodsucker away from me.",
    ];

    public static void TryReact(
        World world,
        int actorSlot,
        int targetSlot,
        CharacterCold actor,
        RngPurpose purpose)
    {
        DialogueSystem? dialogue = world.SystemOf<DialogueSystem>();
        CrimeSystem? crimes = world.SystemOf<CrimeSystem>();
        if (dialogue is null || crimes is null || crimes.Settings.Sight <= 0f)
        {
            return;
        }

        CharacterTable characters = world.Characters;
        Vector3 actorPosition = characters.Next[actorSlot].Position;
        float sight = crimes.Settings.Sight;
        float radius = sight * MathF.Max(1f, characters.MaxVisionRangeMult);
        float radiusSquared = radius * radius;
        bool sneaking = (actor.Orders & CharacterOrders.Sneak) != 0;
        float stealth = sneaking ? Orders.Stealth(actor) : 0f;
        CharacterId actorId = characters.IdOf(actorSlot);

        var candidates = new List<(float DistanceSquared, int Slot)>();
        for (int slot = 0; slot < characters.HighWater; slot++)
        {
            if (slot == actorSlot || slot == targetSlot)
            {
                continue;
            }

            CharacterCold? witness = characters.Cold(slot);
            if (witness is null || witness.IsPlayer || witness.Animal is not null)
            {
                continue;
            }

            MedicalState? medical = witness.Medical;
            if (!characters.Next[slot].Alive
                || medical is null
                || medical.Dead
                || medical.Incapacitated
                || !witness.CarriedBy.IsNone
                || witness.IsImprisoned
                || CarrySystem.Asleep(characters, slot))
            {
                continue;
            }

            Vector3 difference = characters.Next[slot].Position - actorPosition;
            float distanceSquared = (difference.X * difference.X) + (difference.Z * difference.Z);
            if (distanceSquared <= radiusSquared)
            {
                candidates.Add((distanceSquared, slot));
            }
        }

        candidates.Sort((left, right) =>
        {
            int comparison = left.DistanceSquared.CompareTo(right.DistanceSquared);
            return comparison != 0 ? comparison : left.Slot.CompareTo(right.Slot);
        });

        string line = Lines[SelectLine(world, actorId, purpose)];
        foreach ((float _, int slot) in candidates)
        {
            float vision = AggroSystem.RangeOf(characters.Cold(slot)!, sight);
            if (SightRay.Sees(
                    world,
                    slot,
                    actorSlot,
                    characters.Next[slot].Position,
                    actorPosition,
                    vision,
                    stealth) <= 0f)
            {
                continue;
            }

            if (sneaking && !crimes.Spotted(world, slot, actorId))
            {
                continue;
            }

            var options = SpeechOptions.Default with
            {
                OnlyWhenFree = true,
                Facing = actorId,
            };
            if (dialogue.Say(world, characters.IdOf(slot), line, options))
            {
                return;
            }
        }
    }

    private static int SelectLine(World world, CharacterId actorId, RngPurpose purpose)
    {
        ulong roll = Rng.Hash(
            world.Seed,
            Rng.Key(actorId),
            purpose,
            unchecked((ulong)world.Tick + 0x9E3779B97F4A7C15UL));
        int index = (int)(Rng.Float(roll) * Lines.Length);
        return Math.Clamp(index, 0, Lines.Length - 1);
    }
}
