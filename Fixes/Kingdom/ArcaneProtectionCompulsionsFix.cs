using System.Linq;
using HarmonyLib;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Parts;

namespace StolenLandsFixes.Fixes.Kingdom
{
    /// <summary>
    /// Fixes the Arcane Rank V kingdom project buff "Immunity to Compulsions"
    /// (ArcRank5-ImmunitytoCompulsions) blocking compulsion effects cast by allies.
    /// Sets the buff as IgnoreFeature / CasterIgnoreImmunityFact on its vanilla components
    /// and supplements both immunity checks so all allied casters (including summons and
    /// allied NPCs without the kingdom buff) bypass this specific immunity while enemy
    /// compulsions remain blocked.
    /// </summary>
    internal static class ArcaneProtectionCompulsionsFix
    {
        private const string ImmunityToCompulsionsBuffGuid = "868a0ad22d7fa4d4480deb50a9dca681";

        public static void Apply(LibraryScriptableObject library)
        {
            if (!Main.Enabled || !Main.Settings.FixArcaneProtectionCompulsions || library == null)
                return;

            if (library.BlueprintsByAssetId == null ||
                !library.BlueprintsByAssetId.TryGetValue(ImmunityToCompulsionsBuffGuid, out var bp) ||
                !(bp is BlueprintBuff buff))
            {
                Main.Logger.Warning(
                    $"ArcaneProtectionCompulsionsFix: BlueprintBuff not found for GUID {ImmunityToCompulsionsBuffGuid}."
                );
                return;
            }

            var components = buff.ComponentsArray;
            if (components == null)
                return;

            int updatedBuffImmunities = 0;
            foreach (var buffImmunity in components.OfType<BuffDescriptorImmunity>())
            {
                if (buffImmunity.IgnoreFeature == null)
                {
                    buffImmunity.IgnoreFeature = buff;
                    updatedBuffImmunities++;
                }
            }

            int updatedSpellImmunities = 0;
            foreach (var spellImmunity in components.OfType<SpellImmunityToSpellDescriptor>())
            {
                if (spellImmunity.CasterIgnoreImmunityFact == null)
                {
                    spellImmunity.CasterIgnoreImmunityFact = buff;
                    updatedSpellImmunities++;
                }
            }

            Main.Log(
                $"ArcaneProtectionCompulsionsFix: patched {buff.name} ({ImmunityToCompulsionsBuffGuid}) " +
                $"(BuffDescriptorImmunity={updatedBuffImmunities}, SpellImmunityToSpellDescriptor={updatedSpellImmunities})."
            );
        }

        [HarmonyPatch(typeof(BuffDescriptorImmunity), nameof(BuffDescriptorImmunity.OnEventAboutToTrigger))]
        private static class BuffDescriptorImmunityPatch
        {
            private static bool Prefix(BuffDescriptorImmunity __instance, RuleApplyBuff evt)
            {
                if (!Main.Enabled || !Main.Settings.FixArcaneProtectionCompulsions)
                    return true;

                if (__instance.IgnoreFeature == null ||
                    __instance.IgnoreFeature.AssetGuid != ImmunityToCompulsionsBuffGuid)
                    return true;

                var caster = evt?.Context?.MaybeCaster;
                if (caster == null)
                    return true;

                var target = evt.Initiator;
                if (caster.Descriptor.IsPlayerFaction || (target != null && target.IsAlly(caster)))
                    return false;

                return true;
            }
        }

        [HarmonyPatch(
            typeof(UnitPartSpellResistance.SpellImmunity),
            nameof(UnitPartSpellResistance.SpellImmunity.CanApply)
        )]
        private static class SpellImmunityCanApplyPatch
        {
            private static void Postfix(
                UnitPartSpellResistance.SpellImmunity __instance,
                MechanicsContext context,
                ref bool __result)
            {
                if (!__result || !Main.Enabled || !Main.Settings.FixArcaneProtectionCompulsions)
                    return;

                if (__instance.CasterIgnoreImmunityFact == null ||
                    __instance.CasterIgnoreImmunityFact.AssetGuid != ImmunityToCompulsionsBuffGuid)
                    return;

                var caster = context?.MaybeCaster;
                if (caster == null)
                    return;

                if (caster.Descriptor.IsPlayerFaction)
                {
                    __result = false;
                    return;
                }

                var target = context.MainTarget?.Unit ?? Game.Instance?.Player?.MainCharacter.Value;
                if (target != null && target.IsAlly(caster))
                {
                    __result = false;
                }
            }
        }
    }
}