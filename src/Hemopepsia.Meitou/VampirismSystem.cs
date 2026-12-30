using System.Collections.Immutable;
using System.IO;
using System.Text;
using Hemopepsia.Core;
using Meitou.Data.Gameplay.Bodies;
using Meitou.Game.Ui;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;

namespace Hemopepsia.Meitou;

/// <summary>The Vampirism skill, its hunger-tiered bonus and successful-feed progression.</summary>
internal sealed class VampirismSystem : ITickSystem, IWorldReady, IModSaveData, IStateHashed
{
    public const string SkillId = "hemopepsia.vampirism";
    public const string GroupName = "Vampirism";
    public const string EffectId = "hemopepsia.vampirism";
    public const string ModifierKey = "hemopepsia.vampirism";
    public const string FullHungerHealModifierKey = ModifierKey + ".full-hunger-heal";

    private const uint LedgerMagic = 0x484D5648;
    private const int LedgerVersion = 1;

    private static readonly string[] DefaultAffects =
    [
        "Strength, Toughness, Dexterity and Perception",
        "Melee attack, melee defence, dodge and martial arts",
        "Stealth, assassination and athletics",
    ];

    private static readonly List<string> ProfileAffects = new(DefaultAffects);

    private static readonly StatsEnumerated[] Targets =
    [
        StatsEnumerated.Strength,
        StatsEnumerated.Toughness,
        StatsEnumerated.Dexterity,
        StatsEnumerated.Perception,
        StatsEnumerated.MeleeAttack,
        StatsEnumerated.MeleeDefence,
        StatsEnumerated.Dodge,
        StatsEnumerated.MartialArts,
        StatsEnumerated.Stealth,
        StatsEnumerated.Assassination,
        StatsEnumerated.Athletics,
    ];

    private static ModSkill? _skill;
    private static StatusEffect? _effect;

    private readonly Dictionary<CharacterId, float> _appliedScale = new();
    private readonly HashSet<CharacterId> _fullHungerHeal = new();
    private readonly Dictionary<ulong, HashSet<ulong>> _rewardedVictims = new();
    private int _awarded;
    private int _duplicateVictims;

    public VampirismSystem()
    {
        HemopepsiaRuntime.Vampirism = this;
    }

    public static void Register(ModContext context)
    {
        _skill = context.AddSkill(
            new ModSkill(SkillId, "Vampirism", SkillColumn.Thievery)
            {
                Description =
                    "A vampire's strength grows through feeding. At Hunger 200 or more, Vampirism grants its full bonus; at 90 through 199 it grants half. Below 90 it grants none.",
                Affects = ProfileAffects,
                Training = ["Successful feeding on a new victim"],
                Start = 0f,
                Group = GroupName,
            });
        _effect = context.AddStatusEffect(
            new StatusEffect(EffectId, "Vampirism")
            {
                Description =
                    "Vampiric power rises with the Hunger level: full benefits at 200 or more, half at 90 through 199, none below 90.",
                Tone = StatusEffectTone.Good,
                Stacking = StatusEffectStacking.Refresh,
                MaxStacks = 1,
                Modifiers = Array.Empty<StatusEffectModifier>(),
                Terms = Array.Empty<StatusEffectTerm>(),
                Tags = ImmutableArray.Create("derived", "no-cure"),
                Priority = 0,
            });
    }

    /// <summary>
    /// Rebuilds the selected profile's affected-stat lines from its current
    /// skill level and Hunger value. Called by both stats-window profile paths.
    /// </summary>
    public static int SkillIndex
    {
        get
        {
            IReadOnlyList<ModSkill> all = ModSkills.All;
            for (int i = 0; i < all.Count; i++)
            {
                if (string.Equals(all[i].Id, SkillId, StringComparison.Ordinal))
                {
                    return i;
                }
            }
            return -1;
        }
    }

    public static float SkillLevelOf(CharacterCold actor)
    {
        if (_skill is not { } skill || actor.Stats is not { } stats)
        {
            return 0f;
        }
        return skill.Level(stats);
    }

    public static void RefreshProfileAffects(CharacterSnapshot? lead)
    {
        if (_skill is null)
        {
            return;
        }

        ProfileAffects.Clear();
        int index = -1;
        IReadOnlyList<ModSkill> all = ModSkills.All;
        for (int i = 0; i < all.Count; i++)
        {
            if (string.Equals(all[i].Id, SkillId, StringComparison.Ordinal))
            {
                index = i;
                break;
            }
        }

        if (lead is null || index < 0 || !VampireUiExtension.IsVampire(lead))
        {
            ProfileAffects.AddRange(DefaultAffects);
            return;
        }

        IReadOnlyList<float>? levels = lead.ModSkills;
        float level = levels is not null && index < levels.Count ? levels[index] : 0f;
        float hunger = lead.Body?.Hunger ?? 0f;
        foreach (StatsEnumerated stat in Targets)
        {
            ProfileAffects.Add(
                VampirismRules.CurrentBonusLine(StatsWindow.StatLabel(stat), level, hunger));
        }
    }

    public void Ready(World world, bool fromSave)
    {
        _appliedScale.Clear();
        _awarded = 0;
        _duplicateVictims = 0;
    }

    /// <summary>Awards the game-curve skill gain on a successful feed. Returns true on a new victim.</summary>
    public bool AwardSuccessfulFeed(World world, int actorSlot, int targetSlot)
    {
        if (_skill is not { } skill)
        {
            return false;
        }

        CharacterCold? actor = world.Characters.Cold(actorSlot);
        CharacterCold? target = world.Characters.Cold(targetSlot);
        CharacterStats? stats = actor?.Stats;
        if (actor is null
            || target is null
            || stats is null
            || !actor.IsPlayer
            || !VampireRaceCatalog.IsVampire(actor.Race))
        {
            return false;
        }

        ulong feederId = world.LastingIds.GetOrGive(world.Characters.IdOf(actorSlot)).Value;
        ulong victimId = world.LastingIds.GetOrGive(world.Characters.IdOf(targetSlot)).Value;
        if (!_rewardedVictims.TryGetValue(feederId, out HashSet<ulong>? victims))
        {
            victims = new HashSet<ulong>();
            _rewardedVictims[feederId] = victims;
        }

        if (!victims.Add(victimId))
        {
            _duplicateVictims++;
            return false;
        }

        skill.Gain(stats, VampirismRules.XpPerNewVictim);
        _awarded++;
        return true;
    }

    public void SlowWorld(World world)
    {
        if (_skill is not { } skill || _effect is not { } effect)
        {
            return;
        }

        for (int slot = 0; slot < world.Characters.HighWater; slot++)
        {
            CharacterCold? cold = world.Characters.Cold(slot);
            if (cold is null)
            {
                continue;
            }

            CharacterId id = world.Characters.IdOf(slot);
            MedicalState? medical = cold.Medical;
            CharacterHot hot = world.Characters.Next[slot];
            bool alive = hot.Alive && medical is not null && !medical.Dead;
            bool vampire = VampireRaceCatalog.IsVampire(cold.Race);

            if (!vampire || !alive || medical is null)
            {
                if (effect.On(world, id) is not null)
                {
                    effect.Remove(world, id);
                }

                ClearModifiers(world, id);
                continue;
            }

            if (effect.On(world, id) is null)
            {
                effect.Apply(world, id, double.PositiveInfinity, 1);
            }

            CharacterStats? stats = cold.Stats;
            float level = stats is null ? 0f : skill.Level(stats);
            float desired = VampirismRules.BonusScale(level, medical.Hunger);
            UpdateFullHungerHeal(world, id, medical);
            if (_appliedScale.TryGetValue(id, out float previous) && previous == desired)
            {
                continue;
            }

            if (desired <= 0f)
            {
                world.Modifiers.ForCharacter(id).RemoveAll(ModifierKey);
            }
            else
            {
                ModifierSet modifiers = world.Modifiers.ForCharacter(id);
                foreach (StatsEnumerated stat in Targets)
                {
                    modifiers.Set(
                        ModifierKey,
                        ModifierTarget.Of(stat),
                        ModifierOp.Scale,
                        desired,
                        priority: 0);
                }
            }

            _appliedScale[id] = desired;
        }
    }

    private void UpdateFullHungerHeal(World world, CharacterId id, MedicalState medical)
    {
        float multiplier = VampireFeedingRules.HealRateMultiplier(medical.Hunger);
        bool full = multiplier > 1.0f;
        if (full == _fullHungerHeal.Contains(id))
        {
            return;
        }

        ModifierSet modifiers = world.Modifiers.ForCharacter(id);
        if (full)
        {
            modifiers.Set(
                FullHungerHealModifierKey,
                ModifierTarget.Of(BodyNumber.HealRate),
                ModifierOp.Multiply,
                multiplier,
                priority: 0);
            _fullHungerHeal.Add(id);
        }
        else
        {
            modifiers.RemoveAll(FullHungerHealModifierKey);
            _fullHungerHeal.Remove(id);
        }
    }

    private void ClearModifiers(World world, CharacterId id)
    {
        bool hadScale = _appliedScale.Remove(id);
        bool hadHeal = _fullHungerHeal.Remove(id);
        if (hadScale)
        {
            world.Modifiers.ForCharacter(id).RemoveAll(ModifierKey);
        }
        if (hadHeal)
        {
            world.Modifiers.ForCharacter(id).RemoveAll(FullHungerHealModifierKey);
        }
    }

    public void Write(Stream stream)
    {
        using var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true);
        writer.Write(LedgerMagic);
        writer.Write(LedgerVersion);
        writer.Write(_rewardedVictims.Count);
        foreach ((ulong feeder, HashSet<ulong> victims) in SortedFeeders())
        {
            writer.Write(feeder);
            writer.Write(victims.Count);
            foreach (ulong victim in victims.OrderBy(value => value))
            {
                writer.Write(victim);
            }
        }
    }

    public void Read(Stream stream)
    {
        _rewardedVictims.Clear();
        try
        {
            using var reader = new BinaryReader(stream, Encoding.UTF8, leaveOpen: true);
            if (reader.ReadUInt32() != LedgerMagic || reader.ReadInt32() != LedgerVersion)
            {
                return;
            }

            int feederCount = reader.ReadInt32();
            if (feederCount < 0 || feederCount > 1_000_000)
            {
                return;
            }

            for (int i = 0; i < feederCount; i++)
            {
                ulong feeder = reader.ReadUInt64();
                int victimCount = reader.ReadInt32();
                if (victimCount < 0 || victimCount > 1_000_000)
                {
                    _rewardedVictims.Clear();
                    return;
                }

                var victims = new HashSet<ulong>();
                for (int j = 0; j < victimCount; j++)
                {
                    victims.Add(reader.ReadUInt64());
                }

                _rewardedVictims[feeder] = victims;
            }
        }
        catch (Exception exception) when (exception is EndOfStreamException or IOException)
        {
            _rewardedVictims.Clear();
        }
    }

    public void Hash(ref StateHasher hasher)
    {
        hasher.Add(_rewardedVictims.Count);
        foreach ((ulong feeder, HashSet<ulong> victims) in SortedFeeders())
        {
            hasher.Add(feeder);
            hasher.Add(victims.Count);
            foreach (ulong victim in victims.OrderBy(value => value))
            {
                hasher.Add(victim);
            }
        }
    }

    public string Describe() =>
        $"vampirism.skill={SkillId};vampirism.group={GroupName};vampirism.awarded={_awarded};vampirism.duplicateVictims={_duplicateVictims};vampirism.applied={_appliedScale.Count};vampirism.fullHeal={_fullHungerHeal.Count}";

    private IEnumerable<(ulong Feeder, HashSet<ulong> Victims)> SortedFeeders()
    {
        foreach (KeyValuePair<ulong, HashSet<ulong>> pair in _rewardedVictims.OrderBy(pair => pair.Key))
        {
            yield return (pair.Key, pair.Value);
        }
    }
}
