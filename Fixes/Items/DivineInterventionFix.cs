using System.Linq;
using HarmonyLib;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items.Ecnchantments;
using Kingmaker.Blueprints.Items.Weapons;

namespace StolenLandsFixes.Fixes.Items
{
    /// <summary>
    /// Fixes Divine Intervention (+4 holy flaming scimitar) erroneously having
    /// TheDeceiverReach1 (+5 Reach) enchantment from another item.
    /// </summary>
    internal static class DivineInterventionFix
    {
        private const string DivineInterventionGuid = "8df12b4e95fee2846a4c78b1bb2faa50";
        private const string TheDeceiverReach1Guid = "ba74409f08836e34fbdc1c29e44478c9";

        public static void Apply(LibraryScriptableObject library)
        {
            if (library == null || !Main.Settings.FixDivineInterventionReach)
                return;

            var weapon = TryGetBlueprint<BlueprintItemWeapon>(library, DivineInterventionGuid);
            if (weapon == null)
            {
                Main.Log("DivineInterventionFix: skipped (missing DivineInterventionScimitarItem).");
                return;
            }

            var enchantsField = AccessTools.Field(typeof(BlueprintItemWeapon), "m_Enchantments");
            var enchants = enchantsField?.GetValue(weapon) as BlueprintWeaponEnchantment[];
            if (enchants == null)
            {
                Main.Log("DivineInterventionFix: skipped (missing m_Enchantments field).");
                return;
            }

            var filtered = enchants
                .Where(e => e == null || e.AssetGuid != TheDeceiverReach1Guid)
                .ToArray();

            if (filtered.Length == enchants.Length)
            {
                Main.Log("DivineInterventionFix: TheDeceiverReach1 not found on DivineInterventionScimitarItem (already removed?).");
                return;
            }

            enchantsField.SetValue(weapon, filtered);
            Main.Log(
                $"DivineInterventionFix: removed TheDeceiverReach1 ({TheDeceiverReach1Guid}) from " +
                $"{weapon.name} ({DivineInterventionGuid}) ({enchants.Length} -> {filtered.Length} enchantments)."
            );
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