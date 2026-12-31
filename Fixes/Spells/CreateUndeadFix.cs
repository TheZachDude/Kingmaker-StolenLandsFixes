using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.UnitLogic.Abilities.Blueprints;

namespace StolenLandsFixes.Fixes.Spells
{
    internal static class CreateUndeadFix
    {
        private static readonly string[] TargetGuids =
        {
            "76a11b460be25e44ca85904d6806e5a3", // CreateUndeadBase (Create Undead)
            "9b75cb3bd3108a24c81329a3734f2248", // CreateUndeadGraveknight (Create Undead - Graveknight)
            "43a1ea314c59c4a4eb2c193a1e17b805"  // CreateUndeadLivingArmor (Create Undead - Guardian Armor)
        };

        public static void Apply(LibraryScriptableObject library)
        {
            if (!Main.Enabled || !Main.Settings.FixCreateUndeadSummoningDescriptor || library == null)
                return;

            foreach (string guid in TargetGuids)
            {
                if (library.BlueprintsByAssetId == null ||
                    !library.BlueprintsByAssetId.TryGetValue(guid, out var bp) ||
                    !(bp is BlueprintAbility ability))
                {
                    Main.Logger.Warning($"CreateUndeadFix: BlueprintAbility not found for GUID {guid}.");
                    continue;
                }

                var descriptorComp = ability.ComponentsArray?
                    .OfType<SpellDescriptorComponent>()
                    .FirstOrDefault();

                if (descriptorComp == null)
                {
                    Main.Logger.Warning($"CreateUndeadFix: no SpellDescriptorComponent on {ability.name} ({guid}).");
                    continue;
                }

                SpellDescriptor before = descriptorComp.Descriptor;
                if ((before & SpellDescriptor.Summoning) != 0)
                    continue;

                SpellDescriptor after = before | SpellDescriptor.Summoning;
                descriptorComp.Descriptor = after;

                Main.Log($"CreateUndeadFix: {ability.name} ({guid}) Descriptors: [{before}] -> [{after}]");
            }
        }
    }
}