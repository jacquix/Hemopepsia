using Hemopepsia.Core;
using Meitou.Modding;
using Meitou.Simulation;

namespace Hemopepsia.Meitou;

/// <summary>Code-mod entry point named by <c>meitou.json</c>.</summary>
public sealed class HemopepsiaMod : IMod
{
    public void Initialize(ModContext context)
    {
        // A no-op world-ready system gives the skeleton a real registration
        // surface without yet imposing any gameplay behaviour.
        context.AddSystem(ModIdentity.Id, _ => new HemopepsiaSystem(), SystemAnchor.End);
    }
}
