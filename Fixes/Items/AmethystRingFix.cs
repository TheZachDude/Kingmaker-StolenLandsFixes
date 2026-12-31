using HarmonyLib;
using Kingmaker.Blueprints.Items;

namespace StolenLandsFixes.Fixes.Items
{
    /// <summary>
    /// Fixes AmethystEncrustedRing mistakenly displaying as "Garnet Ring"
    /// instead of "Amethyst Ring" in Kingmaker 2.1.7b.
    /// </summary>
    internal static class AmethystRingFix
    {
        // Blueprint: AmethystEncrustedRing
        private const string AmethystRingGuid = "3cfeae23012c8b9488b5b36d51ee4a8d";

        [HarmonyPatch(typeof(BlueprintItem), nameof(BlueprintItem.Name), MethodType.Getter)]
        internal static class AmethystRingNamePatch
        {
            private static void Postfix(BlueprintItem __instance, ref string __result)
            {
                if (!Main.Enabled || !Main.Settings.FixAmethystRingName)
                    return;

                if (__instance != null && __instance.AssetGuid == AmethystRingGuid)
                {
                    __result = "Amethyst Ring";
                }
            }
        }
    }
}