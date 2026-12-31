using HarmonyLib;
using Kingmaker.Blueprints.Items.Ecnchantments;

namespace StolenLandsFixes.Fixes.Items
{
    /// <summary>
    /// Fixes DuranceEnchantment mistakenly sharing the "Deterrence" trait name
    /// despite granting immunity to shaken and sickened conditions instead.
    /// </summary>
    internal static class DuranceFix
    {
        // Blueprint: DuranceEnchantment
        private const string DuranceEnchantmentGuid = "8e2cc3e249d794b4aa5428437f20556d";

        [HarmonyPatch(typeof(BlueprintItemEnchantment), nameof(BlueprintItemEnchantment.Name), MethodType.Getter)]
        internal static class DuranceEnchantmentNamePatch
        {
            private static void Postfix(BlueprintItemEnchantment __instance, ref string __result)
            {
                if (!Main.Enabled || !Main.Settings.FixDuranceEnchantmentName)
                    return;

                if (__instance != null && __instance.AssetGuid == DuranceEnchantmentGuid)
                {
                    __result = "Durance";
                }
            }
        }
    }
}