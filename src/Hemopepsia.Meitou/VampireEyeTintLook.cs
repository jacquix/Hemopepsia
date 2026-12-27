using System.Numerics;
using Hemopepsia.Core;
using Meitou.Data.Characters;

namespace Hemopepsia.Meitou;

/// <summary>Applies a red iris tint to every look built for a vampire clone race.</summary>
internal static class VampireEyeTintLook
{
    private static readonly Vector3 Red = new(1f, 0f, 0f);

    public static LookExtras? Extras(LookExtrasContext context)
    {
        if (context.Race is null || context.Head is null)
        {
            return null;
        }

        string texturePath = context.Head.GetPath("texture map", "");
        if (!VampireEyeTintRules.TryGet(context.Race.StringId, texturePath, out VampireEyeTint eye))
        {
            return null;
        }

        return new LookExtras
        {
            Tints =
            [
                new LookTint(
                    LookArea.Head,
                    new Vector2(eye.CentreX, eye.CentreY),
                    eye.Radius,
                    Red)
                {
                    Strength = 1f,
                    Softness = 0.2f,
                    MaxLightness = 1f,
                },
            ],
        };
    }
}
