using System.Collections.Generic;
using HarmonyLib;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.Utility;

namespace StolenLandsFixes.Fixes.Classes
{
    /// <summary>
    /// Fixes Stalwart Defender defensive powers whose bonuses erroneously remain active
    /// outside of Defensive Stance in Kingmaker 2.1.7b:
    /// 1. Increased Damage Reduction (runtime Harmony patch — active immediately)
    /// 2. Internal Fortitude (Blueprint cleanup + Defensive Stance lifecycle — restart required)
    /// </summary>
    internal static class StalwartDefenderFix
    {
        private const string DefensiveStanceBuffGuid = "3dccdf27a8209af478ac71cded18a271";
        private const string IncreasedDamageReductionGuid = "d10496e92d0799a40bb3930b8f4fda0d";
        private const string InternalFortitudeGuid = "727fcc6ef87e568479ab9dc3a8a5dc6c";
        private const string InternalFortitudeRageBuffGuid = "21ff8159995fe194b81d89b1c83f33a3";

        private static BlueprintFeature _internalFortitudeFeature;
        private static BlueprintBuff _internalFortitudeRageBuff;
        private static bool _internalFortitudeBlueprintPatched;

        public static void Apply(LibraryScriptableObject library)
        {
            if (!Main.Settings.FixStalwartDefenderInternalFortitude)
                return;

            if (!library.BlueprintsByAssetId.TryGetValue(InternalFortitudeGuid, out var rawFeature) ||
                !(rawFeature is BlueprintFeature internalFortitude))
            {
                Main.Logger.Warning($"StalwartDefenderFix: Could not find InternalFortitudeDefensivePower ({InternalFortitudeGuid}).");
                return;
            }

            if (!library.BlueprintsByAssetId.TryGetValue(InternalFortitudeRageBuffGuid, out var rawBuff) ||
                !(rawBuff is BlueprintBuff rageBuff))
            {
                Main.Logger.Warning($"StalwartDefenderFix: Could not find InternalFortitudeRageBuff ({InternalFortitudeRageBuffGuid}).");
                return;
            }

            _internalFortitudeFeature = internalFortitude;
            _internalFortitudeRageBuff = rageBuff;

            int removed = 0;
            var kept = new List<BlueprintComponent>();

            if (internalFortitude.ComponentsArray != null)
            {
                foreach (var comp in internalFortitude.ComponentsArray)
                {
                    if (comp is AddConditionImmunity)
                    {
                        removed++;
                        continue;
                    }

                    kept.Add(comp);
                }
            }

            internalFortitude.ComponentsArray = kept.ToArray();
            _internalFortitudeBlueprintPatched = true;

            Main.Log($"StalwartDefenderFix: removed {removed} passive AddConditionImmunity component(s) from InternalFortitudeDefensivePower.");
        }

        private static bool HasDefensiveStance(UnitDescriptor owner)
        {
            if (owner == null || owner.Buffs == null)
                return false;

            foreach (var buff in owner.Buffs.Enumerable)
            {
                if (buff != null && buff.Active && buff.Blueprint != null &&
                    buff.Blueprint.AssetGuid == DefensiveStanceBuffGuid)
                {
                    return true;
                }
            }

            return false;
        }

        // -------------------------------------------------------------------------
        // 1. Increased Damage Reduction — combat calculation
        // -------------------------------------------------------------------------

        [HarmonyPatch(typeof(AddDamageResistanceBase), nameof(AddDamageResistanceBase.GetValue))]
        internal static class IncreasedDRGetValuePatch
        {
            private static void Postfix(AddDamageResistanceBase __instance, ref int __result)
            {
                if (!Main.Enabled || !Main.Settings.FixStalwartDefenderIncreasedDR || __result <= 0)
                    return;

                var fact = __instance?.Fact;
                if (fact?.Blueprint == null || fact.Blueprint.AssetGuid != IncreasedDamageReductionGuid)
                    return;

                if (!HasDefensiveStance(__instance.Owner))
                {
                    __result = 0;
                }
            }
        }

        // -------------------------------------------------------------------------
        // 1b. Increased Damage Reduction — character sheet / inspect UI
        // -------------------------------------------------------------------------

        [HarmonyPatch(typeof(UnitDescriptionHelper), "ExctractDamageReduction")]
        internal static class IncreasedDRExtractSinglePatch
        {
            private static void Postfix(AddDamageResistancePhysical dr, Fact fact, ref UnitDescription.DamageReduction __result)
            {
                if (!Main.Enabled || !Main.Settings.FixStalwartDefenderIncreasedDR || __result == null)
                    return;

                if (fact?.Blueprint == null || fact.Blueprint.AssetGuid != IncreasedDamageReductionGuid)
                    return;

                var owner = (fact as Feature)?.Owner ?? dr?.Owner;
                if (!HasDefensiveStance(owner))
                {
                    __result = null;
                }
            }
        }

        [HarmonyPatch(typeof(UnitDescriptionHelper), "ExtractDamageReductions")]
        internal static class IncreasedDRExtractListPatch
        {
            private static void Postfix(ref UnitDescription.DamageReduction[] __result)
            {
                if (!Main.Enabled || !Main.Settings.FixStalwartDefenderIncreasedDR || __result == null)
                    return;

                bool hasNull = false;
                for (int i = 0; i < __result.Length; i++)
                {
                    if (__result[i] == null)
                    {
                        hasNull = true;
                        break;
                    }
                }

                if (!hasNull)
                    return;

                var filtered = new List<UnitDescription.DamageReduction>(__result.Length);
                for (int i = 0; i < __result.Length; i++)
                {
                    if (__result[i] != null)
                    {
                        filtered.Add(__result[i]);
                    }
                }

                __result = filtered.ToArray();
            }
        }

        // -------------------------------------------------------------------------
        // 2. Internal Fortitude — apply/remove immunity buff with Defensive Stance
        // -------------------------------------------------------------------------

        [HarmonyPatch(typeof(Fact), nameof(Fact.TurnOn))]
        internal static class DefensiveStanceTurnOnPatch
        {
            private static void Postfix(Fact __instance)
            {
                if (!Main.Enabled || !_internalFortitudeBlueprintPatched)
                    return;

                if (!(__instance is Buff buff) || buff.Blueprint == null ||
                    buff.Blueprint.AssetGuid != DefensiveStanceBuffGuid)
                    return;

                var owner = buff.Owner;
                if (owner == null || _internalFortitudeFeature == null || _internalFortitudeRageBuff == null)
                    return;

                if (owner.HasFact(_internalFortitudeFeature) && !owner.HasFact(_internalFortitudeRageBuff))
                {
                    owner.AddBuff(_internalFortitudeRageBuff, owner.Unit, null);
                }
            }
        }

        [HarmonyPatch(typeof(Fact), nameof(Fact.Deactivate))]
        internal static class DefensiveStanceDeactivatePatch
        {
            private static void Postfix(Fact __instance)
            {
                if (!_internalFortitudeBlueprintPatched)
                    return;

                if (!(__instance is Buff buff) || buff.Blueprint == null ||
                    buff.Blueprint.AssetGuid != DefensiveStanceBuffGuid)
                    return;

                var owner = buff.Owner;
                if (owner == null || _internalFortitudeRageBuff == null)
                    return;

                if (owner.HasFact(_internalFortitudeRageBuff))
                {
                    owner.RemoveFact(_internalFortitudeRageBuff);
                }
            }
        }
        [HarmonyPatch(typeof(BlueprintUnitFact), nameof(BlueprintUnitFact.Description), MethodType.Getter)]
        internal static class InternalFortitudeDescriptionPatch
        {
            private const string FixedDescription =
                "While in a defensive stance, the stalwart defender is immune to the sickened and nauseated conditions.";

            private static void Postfix(BlueprintUnitFact __instance, ref string __result)
            {
                if (!Main.Enabled || !_internalFortitudeBlueprintPatched)
                    return;

                if (__instance != null && __instance.AssetGuid == InternalFortitudeGuid)
                {
                    __result = FixedDescription;
                }
            }
        }
    }
}