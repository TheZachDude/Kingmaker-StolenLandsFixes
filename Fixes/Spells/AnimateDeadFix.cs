using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.UnitLogic.Abilities.Blueprints;

namespace StolenLandsFixes.Fixes.Spells
{
    internal static class AnimateDeadFix
    {
        private static readonly string[] TargetGuids =
        {
            "4b76d32feb089ad4499c3a1ce8e1ac27", // AnimateDead (Animate Dead)
            "4c1556984f24e5c4282c6fcda832b7b2"  // UndeadSummonAnimate (Animate Dead - Jaethal)
        };

        public static void Apply(LibraryScriptableObject library)
        {
            if (!Main.Enabled || !Main.Settings.FixAnimateDeadSummoningDescriptor || library == null)
                return;

            foreach (string guid in TargetGuids)
            {
                if (library.BlueprintsByAssetId == null ||
                    !library.BlueprintsByAssetId.TryGetValue(guid, out var bp) ||
                    !(bp is BlueprintAbility ability))
                {
                    Main.Logger.Warning($"AnimateDeadFix: BlueprintAbility not found for GUID {guid}.");
                    continue;
                }

                var descriptorComp = ability.ComponentsArray?
                    .OfType<SpellDescriptorComponent>()
                    .FirstOrDefault();

                if (descriptorComp == null)
                {
                    Main.Logger.Warning($"AnimateDeadFix: no SpellDescriptorComponent on {ability.name} ({guid}).");
                    continue;
                }

                SpellDescriptor before = descriptorComp.Descriptor;
                if ((before & SpellDescriptor.Summoning) != 0)
                    continue;

                SpellDescriptor after = before | SpellDescriptor.Summoning;
                descriptorComp.Descriptor = after;

                Main.Log($"AnimateDeadFix: {ability.name} ({guid}) Descriptors: [{before}] -> [{after}]");
            }
        }
    }
}