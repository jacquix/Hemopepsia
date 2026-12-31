using HarmonyLib;
using Hemopepsia.Core;
using Meitou.Game;
using Meitou.Game.Ui;
using Meitou.Localisation;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;

namespace Hemopepsia.Meitou;

/// <summary>
/// Adds the live bonus percentages to the two mod status effects' State text
/// and removes the Sun Exposure countdown from that text.
/// </summary>
[HarmonyPatch(typeof(HudPanels), "StateLines")]
internal static class VampireStatusTextPatch
{
    [HarmonyPostfix]
    private static void Postfix(CharacterSnapshot lead, ref PlayerInterface.HudLine[] __result)
    {
        if (__result is null || lead.Effects.Count == 0)
        {
            return;
        }

        string stateLabel = Loc.Tr("State:");
        for (int lineIndex = 0; lineIndex < __result.Length; lineIndex++)
        {
            PlayerInterface.HudLine line = __result[lineIndex];
            if (!string.Equals(line.Label, stateLabel, StringComparison.Ordinal))
            {
                continue;
            }

            string value = line.Value;
            string tooltip = line.Tooltip ?? "";
            foreach (StatusEffectView effectView in lead.Effects)
            {
                string id = effectView.Effect.Id;
                if (id == SunExposureSystem.EffectId)
                {
                    float percent = SunExposureSystem.TryGetExposurePercent(lead.Id, out float exposure)
                        ? exposure
                        : 100f;
                    string name = Loc.Tr(effectView.Effect.Name);
                    string heading = FormattableString.Invariant($"{name} {percent:0}%");
                    value = value.Replace(name, heading, StringComparison.Ordinal);
                    tooltip = ReplaceHeading(tooltip, name, heading);
                }
                else if (id == VampirismSystem.EffectId)
                {
                    float percent = MathF.Round(
                        VampirismRules.TierFactor(lead.Body?.Hunger ?? 0f) * 100f);
                    string name = Loc.Tr(effectView.Effect.Name);
                    string heading = FormattableString.Invariant($"{name} {percent:0}%");
                    value = value.Replace(name, heading, StringComparison.Ordinal);
                    tooltip = ReplaceHeading(tooltip, name, heading);
                }
            }

            __result[lineIndex] = line with
            {
                Value = value,
                Tooltip = tooltip,
            };
        }
    }

    private static string ReplaceHeading(string tooltip, string oldName, string newHeading)
    {
        if (string.IsNullOrEmpty(tooltip))
        {
            return tooltip;
        }

        string[] lines = tooltip.Split('\n');
        string prefix = "#492620" + oldName;
        for (int i = 0; i < lines.Length; i++)
        {
            if (lines[i].StartsWith(prefix, StringComparison.Ordinal))
            {
                lines[i] = "#492620" + newHeading;
            }
        }
        return string.Join("\n", lines);
    }
}
