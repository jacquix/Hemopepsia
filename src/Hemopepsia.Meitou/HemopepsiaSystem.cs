using Meitou.Simulation;

namespace Hemopepsia.Meitou;

/// <summary>
/// Minimal per-world system. Replace its ready hook with the mod's first
/// observer or world setup step.
/// </summary>
public sealed class HemopepsiaSystem : IWorldReady
{
    public void Ready(World world, bool fromSave)
    {
    }
}
