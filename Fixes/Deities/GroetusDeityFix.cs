using System.Linq;
using System.Reflection;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;

namespace StolenLandsFixes.Fixes.Deities
{
    internal static class GroetusDeityFix
    {
        private const string GroetusFeatureGuid = "c3e4d5681906d5246ab8b0637b98cbfe";
        private const string HarrimGroetusFeatureGuid = "9408d7c7953cbd84b80c7c7451252196";

        public static void Apply(LibraryScriptableObject library)
        {
            if (library == null || !Main.Settings.UnlockGroetusForDivineCasters)
                return;

            if (!library.BlueprintsByAssetId.TryGetValue(GroetusFeatureGuid, out var bp)
                || !(bp is BlueprintFeature groetus))
            {
                Main.Log($"GroetusDeityFix: could not find BlueprintFeature {GroetusFeatureGuid}.");
                return;
            }

            var toRemove = groetus.GetComponents<PrerequisiteFeature>()
                .Where(p => p.Feature != null && p.Feature.AssetGuid == HarrimGroetusFeatureGuid)
                .ToArray();

            if (toRemove.Length == 0)
                return;

            var comps = groetus.ComponentsArray.Where(c => !toRemove.Contains(c)).ToArray();
            if (!TrySetComponentsArray(groetus, comps))
            {
                Main.Log($"GroetusDeityFix: failed to update ComponentsArray on {groetus.name}.");
                return;
            }

            Main.Log($"GroetusDeityFix: removed {toRemove.Length} HarrimFeatureGroetus prerequisite(s) from {groetus.name}.");
        }

        private static bool TrySetComponentsArray(BlueprintScriptableObject bp, BlueprintComponent[] comps)
        {
            var type = typeof(BlueprintScriptableObject);
            var field = type.GetField("ComponentsArray", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                        ?? type.GetField("m_ComponentsArray", BindingFlags.Instance | BindingFlags.NonPublic);
            if (field != null)
            {
                field.SetValue(bp, comps);
                return true;
            }

            var prop = type.GetProperty("ComponentsArray", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (prop != null && prop.CanWrite)
            {
                prop.SetValue(bp, comps, null);
                return true;
            }

            return false;
        }
    }
}