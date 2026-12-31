using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items.Components;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Enums;

namespace StolenLandsFixes.Fixes.Items
{
    public static class BloodthirstFix
    {
        // Blueprint: BloodthirstItem
        private const string BloodthirstGuid = "9ab054026b5c90c4097552792a80f7f2";

        public static void Apply(LibraryScriptableObject library)
        {
            if (!Main.Settings.FixBloodthirst)
            {
                Main.Log("BloodthirstFix: disabled in settings.");
                return;
            }

            library.BlueprintsByAssetId.TryGetValue(BloodthirstGuid, out var blueprint);
            var bloodthirst = blueprint as BlueprintItemWeapon;
            if (bloodthirst == null)
            {
                Main.Logger.Warning($"BloodthirstFix: could not find blueprint {BloodthirstGuid}.");
                return;
            }

            var restriction = bloodthirst.GetComponent<EquipmentRestrictionAlignment>();
            if (restriction == null)
            {
                Main.Logger.Warning("BloodthirstFix: EquipmentRestrictionAlignment component not found on BloodthirstItem.");
                return;
            }

            Main.Log($"BloodthirstFix: before -> Alignment={restriction.Alignment}, Not={restriction.Not}");

            restriction.Alignment = AlignmentComponent.Evil;
            restriction.Not = false;

            Main.Log($"BloodthirstFix: after -> Alignment={restriction.Alignment}, Not={restriction.Not}");
        }
    }
}