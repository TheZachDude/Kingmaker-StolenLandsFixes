using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics.Components;
using UnityEngine;

namespace StolenLandsFixes.Fixes.Classes
{
    /// <summary>
    /// Fixes two vanilla bugs in the Artifice Domain:
    /// 1. Aura of Efficiency: Damage Resistance:
    ///    - ArtificeDomainGreaterEffect's ContextRankConfig uses DivStep (0, 3) instead of
    ///      DelayedStartPlusDivStep (start=8, step=3, min=1), causing wrong DR scaling (Lv/3
    ///      instead of 1/- at level 8, +1/- every 3 levels beyond 8th).
    /// 2. Ecclesitheurge secondary domain spells:
    ///    - ArtificeDomainAllowed is the only *DomainAllowed blueprint missing
    ///      AddSpecialSpellListForArchetype for EcclesitheurgeArchetype.
    /// </summary>
    internal static class ArtificeDomainFix
    {
        private const string ArtificeDomainAllowedGuid = "9656b1c7214180f4b9a6ab56f83b92fb";
        private const string ArtificeDomainSpellListGuid = "5ef652f325d21414d8565fcfb19d8177";
        private const string ClericClassGuid = "67819271767a9dd4fbfd4ae700befea0";
        private const string EcclesitheurgeArchetypeGuid = "472af8cb3de628f4a805dc4a038971bc";
        private const string GreaterEffectGuid = "9d4a139cb5605fa409b1be3ad6e87ba9";

        public static void Apply(LibraryScriptableObject library)
        {
            if (library == null)
                return;

            if (Main.Settings.FixArtificeDomainAuraDR)
            {
                ApplyAuraDamageResistanceFix(library);
            }

            if (Main.Settings.FixArtificeDomainEcclesitheurgeSpells)
            {
                ApplyEcclesitheurgeSpellListFix(library);
            }
        }

        private static T TryGetBlueprint<T>(LibraryScriptableObject library, string guid)
            where T : BlueprintScriptableObject
        {
            if (library?.BlueprintsByAssetId == null)
                return null;

            return library.BlueprintsByAssetId.TryGetValue(guid, out var bp) ? bp as T : null;
        }

        private static void ApplyAuraDamageResistanceFix(LibraryScriptableObject library)
        {
            var greaterEffect = TryGetBlueprint<BlueprintBuff>(library, GreaterEffectGuid);
            if (greaterEffect == null)
            {
                Main.Log("ArtificeDomainFix: skipped Aura DR fix (missing ArtificeDomainGreaterEffect).");
                return;
            }

            var rankConfig = greaterEffect.ComponentsArray?.OfType<ContextRankConfig>().FirstOrDefault();
            if (rankConfig == null)
            {
                Main.Log("ArtificeDomainFix: skipped Aura DR fix (missing ContextRankConfig).");
                return;
            }

            var progressionField = AccessTools.Field(typeof(ContextRankConfig), "m_Progression");
            var startLevelField = AccessTools.Field(typeof(ContextRankConfig), "m_StartLevel");
            var stepLevelField = AccessTools.Field(typeof(ContextRankConfig), "m_StepLevel");
            var useMinField = AccessTools.Field(typeof(ContextRankConfig), "m_UseMin");
            var minField = AccessTools.Field(typeof(ContextRankConfig), "m_Min");

            var beforeProg = progressionField?.GetValue(rankConfig);
            var beforeStart = startLevelField?.GetValue(rankConfig);
            var beforeStep = stepLevelField?.GetValue(rankConfig);

            progressionField?.SetValue(rankConfig, ContextRankProgression.DelayedStartPlusDivStep);
            startLevelField?.SetValue(rankConfig, 8);
            stepLevelField?.SetValue(rankConfig, 3);
            useMinField?.SetValue(rankConfig, true);
            minField?.SetValue(rankConfig, 1);

            Main.Log(
                $"ArtificeDomainFix: ArtificeDomainGreaterEffect ({GreaterEffectGuid}) ContextRankConfig: " +
                $"[{beforeProg}, start={beforeStart}, step={beforeStep}] -> [DelayedStartPlusDivStep, start=8, step=3, min=1]"
            );
        }

        private static void ApplyEcclesitheurgeSpellListFix(LibraryScriptableObject library)
        {
            var domainAllowed = TryGetBlueprint<BlueprintFeature>(library, ArtificeDomainAllowedGuid);
            var spellList = TryGetBlueprint<BlueprintSpellList>(library, ArtificeDomainSpellListGuid);
            var clericClass = TryGetBlueprint<BlueprintCharacterClass>(library, ClericClassGuid);
            var ecclesitheurge = TryGetBlueprint<BlueprintArchetype>(library, EcclesitheurgeArchetypeGuid);

            if (domainAllowed == null || spellList == null || clericClass == null || ecclesitheurge == null)
            {
                Main.Log("ArtificeDomainFix: skipped Ecclesitheurge spell list fix (missing expected blueprint).");
                return;
            }

            bool alreadyPresent = domainAllowed.ComponentsArray != null &&
                                  domainAllowed.ComponentsArray.OfType<AddSpecialSpellListForArchetype>()
                                      .Any(c => c.Archetype == ecclesitheurge && c.SpellList == spellList);

            if (alreadyPresent)
                return;

            var comp = ScriptableObject.CreateInstance<AddSpecialSpellListForArchetype>();
            comp.name = "$AddSpecialSpellListForArchetype$StolenLandsFixes_ArtificeDomain";
            comp.CharacterClass = clericClass;
            comp.SpellList = spellList;
            comp.Archetype = ecclesitheurge;

            var list = new List<BlueprintComponent>(domainAllowed.ComponentsArray ?? new BlueprintComponent[0])
            {
                comp
            };
            domainAllowed.ComponentsArray = list.ToArray();

            Main.Log(
                $"ArtificeDomainFix: added AddSpecialSpellListForArchetype ({spellList.name}) to " +
                $"{domainAllowed.name} ({ArtificeDomainAllowedGuid}) for {ecclesitheurge.name}."
            );
        }
    }
}