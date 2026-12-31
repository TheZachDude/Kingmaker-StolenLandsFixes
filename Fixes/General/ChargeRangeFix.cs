using HarmonyLib;
using Kingmaker.Blueprints.Root;
using Kingmaker.UnitLogic.Abilities.Blueprints;

namespace StolenLandsFixes.Fixes.General
{
    /// <summary>
    /// Fixes Charge (and any other AbilityRange.DoubleMove ability) displaying "0 feet"
    /// in the Target field of its tooltip.
    /// LocalizedTexts.Instance.AbilityTargetRanges has no entry for AbilityRange.DoubleMove,
    /// causing BlueprintAbility.GetTarget() to fall back to WithinCustomRange with GetRange(false) = 0 feet.
    /// </summary>
    [HarmonyPatch(typeof(BlueprintAbility), nameof(BlueprintAbility.GetTarget))]
    internal static class ChargeRangeFix
    {
        private static void Postfix(BlueprintAbility __instance, ref string __result)
        {
            if (!Main.Settings.FixChargeTooltipRange ||
                __instance == null ||
                __instance.Range != AbilityRange.DoubleMove ||
                string.IsNullOrEmpty(__result))
            {
                return;
            }

            var abilityTargets = LocalizedTexts.Instance?.AbilityTargets;
            if (abilityTargets == null)
                return;

            string brokenRangeText = string.Format(abilityTargets.WithinCustomRange, __instance.GetRange(false));
            if (!string.IsNullOrEmpty(brokenRangeText) && __result.Contains(brokenRangeText))
            {
                __result = __result.Replace(brokenRangeText, "within double your normal speed");
            }
        }
    }
}