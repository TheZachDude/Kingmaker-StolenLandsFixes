using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Kingmaker.Blueprints.Items.Armors;
using Kingmaker.Designers.Mechanics.Buffs;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Items;
using Kingmaker.UnitLogic;

namespace StolenLandsFixes.Fixes.Classes
{
    /// <summary>
    /// Fixes Armored Hulk's Armored Swiftness (+5) and Improved Armored Swiftness (+10):
    /// 1. Prevents both features from stacking into a +15 speed bonus at level 5+
    ///    (both use ModifierDescriptor.None in vanilla and the archetype never removes
    ///    Armored Swiftness).
    /// 2. Caps the speed bonus to the actual armor speed penalty incurred by the unit
    ///    ("to a maximum of her speed"): 0 if immune (Dwarf Slow and Steady, Fighter
    ///    Armor Training), 5 for races with Racial speed < 30 (Gnome/Halfling), 10
    ///    for standard 30 ft races.
    /// </summary>
    internal static class ArmoredHulkFix
    {
        private const string ArmoredSwiftnessGuid = "f95f4f3a10917114c82bcbebc4d0fd36";
        private const string ImprovedArmoredSwiftnessGuid = "0db9a2b013e8fc6409611c2a16ae56bc";

        private static readonly AccessTools.FieldRef<SpeedBonusInArmorCategory, ModifiableValue.Modifier> ModifierRef =
            AccessTools.FieldRefAccess<SpeedBonusInArmorCategory, ModifiableValue.Modifier>("m_Modifier");

        private static readonly AccessTools.FieldRef<SpeedBonusInArmorCategory, bool> TurnedOnRef =
            AccessTools.FieldRefAccess<SpeedBonusInArmorCategory, bool>("m_TurnedOn");

        private static readonly MethodInfo CheckArmorMethod =
            AccessTools.Method(typeof(SpeedBonusInArmorCategory), "CheckArmor");

        private static readonly ConditionalWeakTable<UnitDescriptor, HashSet<SpeedBonusInArmorCategory>> TrackedComponents =
            new ConditionalWeakTable<UnitDescriptor, HashSet<SpeedBonusInArmorCategory>>();

        private static string GetFeatureGuid(SpeedBonusInArmorCategory component)
        {
            return (component?.Fact as Feature)?.Blueprint?.AssetGuid;
        }

        private static bool IsArmoredSwiftnessComponent(SpeedBonusInArmorCategory component, out string guid)
        {
            guid = GetFeatureGuid(component);
            return guid == ArmoredSwiftnessGuid || guid == ImprovedArmoredSwiftnessGuid;
        }

        private static void TrackComponent(SpeedBonusInArmorCategory component)
        {
            var owner = component?.Owner;
            if (owner == null)
                return;

            var set = TrackedComponents.GetOrCreateValue(owner);
            set.Add(component);
        }

        private static void UntrackComponent(SpeedBonusInArmorCategory component)
        {
            var owner = component?.Owner;
            if (owner == null)
                return;

            if (TrackedComponents.TryGetValue(owner, out var set))
            {
                set.Remove(component);
            }
        }

        private static bool HasActiveImprovedSwiftness(UnitDescriptor owner)
        {
            if (owner == null || !TrackedComponents.TryGetValue(owner, out var set))
                return false;

            foreach (var comp in set)
            {
                if (comp != null &&
                    TurnedOnRef(comp) &&
                    GetFeatureGuid(comp) == ImprovedArmoredSwiftnessGuid)
                {
                    return true;
                }
            }

            return false;
        }

        private static void RefreshOwner(UnitDescriptor owner, SpeedBonusInArmorCategory skip = null)
        {
            if (owner == null || CheckArmorMethod == null)
                return;

            if (!TrackedComponents.TryGetValue(owner, out var set) || set.Count == 0)
                return;

            foreach (var comp in set.ToList())
            {
                if (comp != null && comp != skip && TurnedOnRef(comp))
                {
                    CheckArmorMethod.Invoke(comp, null);
                }
            }
        }

        private static int GetArmorSpeedPenalty(UnitDescriptor owner, ArmorProficiencyGroup armorType)
        {
            if (armorType == ArmorProficiencyGroup.Medium)
            {
                if (owner.State.Features.ImmunToMediumArmorSpeedPenalty ||
                    owner.State.Features.ImmuneToArmorSpeedPenalty)
                {
                    return 0;
                }
            }
            else if (armorType == ArmorProficiencyGroup.Heavy)
            {
                if (owner.State.Features.ImmuneToArmorSpeedPenalty)
                {
                    return 0;
                }
            }
            else
            {
                return 0;
            }

            return owner.Stats.Speed.Racial < 30 ? 5 : 10;
        }

        [HarmonyPatch(typeof(SpeedBonusInArmorCategory), nameof(SpeedBonusInArmorCategory.OnTurnOn))]
        private static class OnTurnOnPatch
        {
            private static void Prefix(SpeedBonusInArmorCategory __instance)
            {
                if (IsArmoredSwiftnessComponent(__instance, out _))
                {
                    TrackComponent(__instance);
                }
            }

            private static void Postfix(SpeedBonusInArmorCategory __instance)
            {
                if (!Main.Enabled || !Main.Settings.FixArmoredHulkSwiftness)
                    return;

                if (IsArmoredSwiftnessComponent(__instance, out string guid) &&
                    guid == ImprovedArmoredSwiftnessGuid)
                {
                    RefreshOwner(__instance.Owner, skip: __instance);
                }
            }
        }

        [HarmonyPatch(typeof(SpeedBonusInArmorCategory), nameof(SpeedBonusInArmorCategory.OnTurnOff))]
        private static class OnTurnOffPatch
        {
            private static void Postfix(SpeedBonusInArmorCategory __instance)
            {
                if (!IsArmoredSwiftnessComponent(__instance, out string guid))
                    return;

                UntrackComponent(__instance);

                if (Main.Enabled && Main.Settings.FixArmoredHulkSwiftness &&
                    guid == ImprovedArmoredSwiftnessGuid)
                {
                    RefreshOwner(__instance.Owner, skip: __instance);
                }
            }
        }

        [HarmonyPatch(typeof(SpeedBonusInArmorCategory), "CheckArmor")]
        private static class CheckArmorPatch
        {
            private static bool Prefix(SpeedBonusInArmorCategory __instance)
            {
                if (!Main.Enabled || !Main.Settings.FixArmoredHulkSwiftness)
                    return true;

                if (!IsArmoredSwiftnessComponent(__instance, out string guid))
                    return true;

                if (!TurnedOnRef(__instance))
                    return false;

                var existing = ModifierRef(__instance);
                if (existing != null)
                {
                    existing.Remove();
                    ModifierRef(__instance) = null;
                }

                var owner = __instance.Owner;
                if (owner == null)
                    return false;

                if (guid == ArmoredSwiftnessGuid && HasActiveImprovedSwiftness(owner))
                    return false;

                if (!owner.Body.Armor.HasArmor || owner.Body.Armor.Armor == null)
                    return false;

                var armorType = owner.Body.Armor.Armor.ArmorType();
                if (__instance.Category == null || !__instance.Category.Contains(armorType))
                    return false;

                int armorPenalty = GetArmorSpeedPenalty(owner, armorType);
                int rawBonus = __instance.Bonus * __instance.Fact.GetRank();
                int effectiveBonus = Math.Min(rawBonus, armorPenalty);

                if (effectiveBonus > 0)
                {
                    ModifierRef(__instance) = owner.Stats.Speed.AddModifier(
                        effectiveBonus,
                        __instance,
                        __instance.Descriptor
                    );
                }

                return false;
            }
        }

        [HarmonyPatch(typeof(ItemEntityArmor), nameof(ItemEntityArmor.RecalculateStats))]
        private static class ArmorRecalculateStatsPatch
        {
            private static void Postfix(ItemEntityArmor __instance)
            {
                if (!Main.Enabled || !Main.Settings.FixArmoredHulkSwiftness)
                    return;

                if (__instance?.Wielder != null)
                {
                    RefreshOwner(__instance.Wielder);
                }
            }
        }
    }
}