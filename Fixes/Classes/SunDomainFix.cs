using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Components;
using UnityEngine;

namespace StolenLandsFixes.Fixes.Classes
{
    /// <summary>
    /// Fixes Sun Domain's Nimbus of Light (level 8) missing DC calculation:
    /// SunDomainGreaterAura has no ContextAbilityParamsCalculator component, causing
    /// its Fortitude save against Blindness to fall back to a flat DC of 11 instead
    /// of 10 + 1/2 (Cleric + Inquisitor level) + Wisdom modifier.
    /// </summary>
    internal static class SunDomainFix
    {
        private const string SunDomainGreaterAuraGuid = "cfe8c5683c759f047a56a4b5e77ac93f";
        private const string ClericClassGuid = "67819271767a9dd4fbfd4ae700befea0";
        private const string InquisitorClassGuid = "f1a70d9e1b0b41e49874e1fa9052a1ce";

        public static void Apply(LibraryScriptableObject library)
        {
            if (library == null || !Main.Settings.FixSunDomainNimbusDC)
                return;

            var aura = TryGetBlueprint<BlueprintAbilityAreaEffect>(library, SunDomainGreaterAuraGuid);
            var clericClass = TryGetBlueprint<BlueprintCharacterClass>(library, ClericClassGuid);
            var inquisitorClass = TryGetBlueprint<BlueprintCharacterClass>(library, InquisitorClassGuid);

            if (aura == null || clericClass == null || inquisitorClass == null)
            {
                Main.Log("SunDomainFix: skipped Nimbus of Light DC fix (missing expected blueprint).");
                return;
            }

            bool alreadyPresent = aura.ComponentsArray != null &&
                                  aura.ComponentsArray.OfType<ContextAbilityParamsCalculator>().Any();

            if (alreadyPresent)
                return;

            var calc = ScriptableObject.CreateInstance<NimbusOfLightParamsCalculator>();
            calc.name = "$NimbusOfLightParamsCalculator$StolenLandsFixes";
            calc.ClericClass = clericClass;
            calc.InquisitorClass = inquisitorClass;

            var list = new List<BlueprintComponent>(aura.ComponentsArray ?? new BlueprintComponent[0])
            {
                calc
            };
            aura.ComponentsArray = list.ToArray();

            Main.Log(
                $"SunDomainFix: added NimbusOfLightParamsCalculator (Wisdom, Cleric/Inquisitor) " +
                $"to {aura.name} ({SunDomainGreaterAuraGuid})."
            );
        }

        private static T TryGetBlueprint<T>(LibraryScriptableObject library, string guid)
            where T : BlueprintScriptableObject
        {
            if (library?.BlueprintsByAssetId == null)
                return null;

            return library.BlueprintsByAssetId.TryGetValue(guid, out var bp) ? bp as T : null;
        }

        private sealed class NimbusOfLightParamsCalculator : ContextAbilityParamsCalculator
        {
            public BlueprintCharacterClass ClericClass;
            public BlueprintCharacterClass InquisitorClass;

            public override AbilityParams Calculate(MechanicsContext context)
            {
                UnitEntityData maybeCaster = context.MaybeCaster;
                if (maybeCaster == null)
                {
                    return context.Params;
                }

                int classLevel = 0;
                if (ClericClass != null)
                {
                    classLevel += maybeCaster.Descriptor.Progression.GetClassLevel(ClericClass);
                }
                if (InquisitorClass != null)
                {
                    classLevel += maybeCaster.Descriptor.Progression.GetClassLevel(InquisitorClass);
                }

                AbilityExecutionContext sourceAbilityContext = context.SourceAbilityContext;
                AbilityData abilityData = sourceAbilityContext != null ? sourceAbilityContext.Ability : null;
                RuleCalculateAbilityParams rule = abilityData != null
                    ? new RuleCalculateAbilityParams(maybeCaster, abilityData)
                    : new RuleCalculateAbilityParams(maybeCaster, context.AssociatedBlueprint, null);

                rule.ReplaceStat = StatType.Wisdom;
                rule.ReplaceCasterLevel = classLevel;
                rule.ReplaceSpellLevel = classLevel / 2;

                return context.TriggerRule(rule).Result;
            }
        }
    }
}