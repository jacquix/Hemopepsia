using System.Collections.Immutable;
using System.Numerics;
using Hemopepsia.Core;
using Meitou.Data;
using Meitou.Data.Gameplay;
using Meitou.Data.World;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Weather;

namespace Hemopepsia.Meitou;

internal sealed class SunWeatherSample(
    float cloudDensity,
    float rain,
    string? regionName,
    IReadOnlyDictionary<CharacterId, string> playerRegions)
{
    public float CloudDensity { get; } = cloudDensity;
    public float Rain { get; } = rain;
    public string? RegionName { get; } = regionName;

    public string? RegionFor(CharacterId character) =>
        playerRegions.TryGetValue(character, out string? region) ? region : RegionName;
}

/// <summary>Latest frame-side weather state, copied for the simulation tick.</summary>
internal static class SunExposureWeatherCache
{
    private static SunWeatherSample? _current;

    public static SunWeatherSample? Current => Volatile.Read(ref _current);

    public static void Reset() => Volatile.Write(ref _current, null);

    public static void Update(ModFrame frame)
    {
        if (frame.Weather is not { } weather)
        {
            Reset();
            return;
        }

        var regions = new Dictionary<CharacterId, string>();
        WorldSnapshot? snapshot = frame.Snapshot;
        if (snapshot is not null)
        {
            foreach (CharacterSnapshot character in snapshot.Characters)
            {
                if (!character.IsPlayer)
                {
                    continue;
                }

                string? region = frame.RegionNameAt(character.Position);
                if (!string.IsNullOrEmpty(region))
                {
                    regions[character.Id] = region;
                }
            }
        }

        Volatile.Write(
            ref _current,
            new SunWeatherSample(
                weather.CloudDensity,
                weather.Rain,
                weather.RegionName,
                regions));
    }
}

/// <summary>Applies daytime sunlight scorching only to player-owned vampire clones.</summary>
internal sealed class SunExposureSystem : ITickSystem, IWorldReady
{
    public const string EffectId = "hemopepsia.sun_exposure";
    private const double EffectRefreshHours = 0.01d;

    private static StatusEffect? _effect;
    private int _exposed;
    private float _lastProtection;
    private string _lastRegion = "";

    public SunExposureSystem()
    {
        HemopepsiaRuntime.Sun = this;
    }

    public static void Register(ModContext context)
    {
        _effect = context.AddStatusEffect(
            new StatusEffect(EffectId, "Sun Exposure")
            {
                Description = "Direct sunlight scorches exposed vampire flesh.",
                Tone = StatusEffectTone.Bad,
                Stacking = StatusEffectStacking.Refresh,
                MaxStacks = 1,
                Modifiers = Array.Empty<StatusEffectModifier>(),
                Terms = Array.Empty<StatusEffectTerm>(),
                Tags = ImmutableArray.Create("derived", "no-cure"),
                Priority = 0,
            });
    }

    public void Ready(World world, bool fromSave)
    {
        SunExposureWeatherCache.Reset();
        _exposed = 0;
        _lastProtection = 0f;
        _lastRegion = "";
    }

    public void SlowWorld(World world)
    {
        if (_effect is not { } effect)
        {
            return;
        }

        SunWeatherSample? sample = SunExposureWeatherCache.Current;
        GameConstants? constants = world.SystemOf<WeatherSystem>()?.Constants;
        float tickSeconds = world.TickSeconds;
        int exposed = 0;
        float lastProtection = 0f;
        string lastRegion = "";

        for (int slot = 0; slot < world.Characters.HighWater; slot++)
        {
            CharacterCold? cold = world.Characters.Cold(slot);
            if (cold is null || !cold.IsPlayer)
            {
                continue;
            }

            CharacterId id = world.Characters.IdOf(slot);
            MedicalState? medical = cold.Medical;
            CharacterHot hot = world.Characters.Next[slot];
            bool alive = hot.Alive && medical is not null && !medical.Dead;
            bool playerVampire = VampireRaceCatalog.IsVampire(cold.Race);
            Vector3 position = hot.Position;
            bool directSun = playerVampire
                && alive
                && world.Daytime
                && world.Sight.Outdoors(slot)
                && world.Shelters.At(world, position) == Shelter.None;

            if (!directSun
                || sample is null
                || constants is null
                || tickSeconds <= 0f
                || medical is null)
            {
                effect.Remove(world, id);
                continue;
            }

            string? region = sample.RegionFor(id);
            float protection = SunExposureRules.Protection(
                sample.CloudDensity,
                sample.Rain > 0f,
                SunExposureRules.RegionalProtection(region));

            effect.Apply(world, id, EffectRefreshHours, 1);

            float damageSeconds = tickSeconds * MathF.Max(
                0f,
                ModifierTable.Apply(cold, BodyNumber.DamageTaken, 1f));
            HealthObservers.Before(world, slot);
            medical.AcidRain(damageSeconds, protection, constants);
            HealthObservers.After(world, slot, HealthChangeKind.Environment);

            exposed++;
            lastProtection = protection;
            lastRegion = region ?? "";
        }

        _exposed = exposed;
        _lastProtection = lastProtection;
        _lastRegion = lastRegion;
    }

    public string Describe()
    {
        SunWeatherSample? sample = SunExposureWeatherCache.Current;
        string weather = sample is null
            ? "weather=none"
            : FormattableString.Invariant(
                $"weather.cloud={sample.CloudDensity:F2};weather.rain={sample.Rain:F1};weather.region={sample.RegionName ?? "none"}");
        return FormattableString.Invariant(
            $"sun.effect={EffectId};sun.exposed={_exposed};sun.protection={_lastProtection:F2};sun.region={_lastRegion};{weather}");
    }
}
