using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Enums;
using Kingmaker.Localization;
using Kingmaker.UnitLogic.FactLogic;
using UnityEngine;

namespace StolenLandsFixes.Fixes.Classes
{
    /// <summary>
    /// Fixes Asmodeus deity favored weapon proficiency and description:
    /// - AsmodeusFeature lacks any weapon proficiency component, leaving Ecclesitheurges
    ///   (who lack Simple Weapon Proficiency) without proficiency in their deity's favored weapon.
    /// - Description lists "Favored Weapon: Mace", even though Kingmaker only has Light Mace
    ///   and Heavy Mace.
    /// Adds AddProficiencies (HeavyMace, LightMace) directly to AsmodeusFeature and updates
    /// its description text accordingly.
    /// </summary>
    internal static class AsmodeusFix
    {
        private const string AsmodeusFeatureGuid = "a3a5ccc9c670e6f4ca4a686d23b89900";

        public static void Apply(LibraryScriptableObject library)
        {
            if (library == null || !Main.Settings.FixAsmodeusFavoredWeapon)
                return;

            var asmodeus = TryGetBlueprint<BlueprintFeature>(library, AsmodeusFeatureGuid);
            if (asmodeus == null)
            {
                Main.Log("AsmodeusFix: skipped (missing AsmodeusFeature).");
                return;
            }

            // 1. Grant HeavyMace and LightMace proficiencies directly on AsmodeusFeature
            bool hasProf = asmodeus.ComponentsArray != null &&
                           asmodeus.ComponentsArray.OfType<AddProficiencies>().Any(p =>
                               p.WeaponProficiencies != null &&
                               p.WeaponProficiencies.Contains(WeaponCategory.HeavyMace) &&
                               p.WeaponProficiencies.Contains(WeaponCategory.LightMace));

            if (!hasProf)
            {
                var prof = ScriptableObject.CreateInstance<AddProficiencies>();
                prof.name = "$AddProficiencies$StolenLandsFixes_AsmodeusMaces";
                prof.WeaponProficiencies = new[]
                {
                    WeaponCategory.HeavyMace,
                    WeaponCategory.LightMace
                };

                var list = new List<BlueprintComponent>(asmodeus.ComponentsArray ?? new BlueprintComponent[0])
                {
                    prof
                };
                asmodeus.ComponentsArray = list.ToArray();

                Main.Log($"AsmodeusFix: added AddProficiencies (HeavyMace, LightMace) to {asmodeus.name} ({AsmodeusFeatureGuid}).");
            }

            // 2. Update localized description text ("Favored Weapon: Mace" -> "Favored Weapon: Heavy Mace, Light Mace")
            var descField = AccessTools.Field(typeof(BlueprintUnitFact), "m_Description");
            var localizedDesc = descField?.GetValue(asmodeus) as LocalizedString;
            string key = localizedDesc?.Key;

            if (!string.IsNullOrEmpty(key) &&
                LocalizationManager.CurrentPack?.Strings != null &&
                LocalizationManager.CurrentPack.Strings.TryGetValue(key, out string currentText) &&
                !string.IsNullOrEmpty(currentText) &&
                currentText.Contains("Favored Weapon: Mace"))
            {
                LocalizationManager.CurrentPack.Strings[key] =
                    currentText.Replace("Favored Weapon: Mace", "Favored Weapon: Heavy Mace, Light Mace");
                Main.Log("AsmodeusFix: updated AsmodeusFeature description ('Favored Weapon: Mace' -> 'Favored Weapon: Heavy Mace, Light Mace').");
            }
        }

        private static T TryGetBlueprint<T>(LibraryScriptableObject library, string guid)
            where T : BlueprintScriptableObject
        {
            if (library?.BlueprintsByAssetId == null)
                return null;

            return library.BlueprintsByAssetId.TryGetValue(guid, out var bp) ? bp as T : null;
        }
    }
}