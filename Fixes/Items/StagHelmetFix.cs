using System.Linq;
using System.Runtime.CompilerServices;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Items;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using UnityEngine;
using HarmonyLib;



namespace StolenLandsFixes.Fixes.Items
{
    /// <summary>
    /// Fixes Stag Helmet (StagHelmetFeature: 32c73d4df6c4f4746a748bc1f140d629) applying its
    /// +1 attack bonus against flanked and flat-footed targets as untyped ("Other") instead
    /// of ModifierDescriptor.Insight.
    /// </summary>
    internal static class StagHelmetFix
    {
        private const string StagHelmetItemGuid = "7437f12e61554634595e36fdbf804bbc";
        private const string StagHelmetFeatureGuid = "32c73d4df6c4f4746a748bc1f140d629";

        public static void Apply(LibraryScriptableObject library)
        {
            if (library == null || !Main.Settings.FixStagHelmetInsightBonus)
                return;

            var feature = TryGetBlueprint<BlueprintFeature>(library, StagHelmetFeatureGuid);
            if (feature == null)
            {
                Main.Log("StagHelmetFix: skipped (missing StagHelmetFeature).");
                return;
            }

            var components = feature.ComponentsArray;
            if (components == null || !components.OfType<FlankedAttackBonus>().Any())
            {
                Main.Log("StagHelmetFix: skipped (FlankedAttackBonus not found on StagHelmetFeature).");
                return;
            }

            var original = components.OfType<FlankedAttackBonus>().First();
            var replacement = ScriptableObject.CreateInstance<StagHelmetInsightAttackBonus>();
            replacement.name = "$StagHelmetInsightAttackBonus$StolenLandsFixes";
            replacement.AttackBonus = original.AttackBonus;

            feature.ComponentsArray = components
                .Select(c => ReferenceEquals(c, original) ? (BlueprintComponent)replacement : c)
                .ToArray();
            var item = TryGetBlueprint<BlueprintItem>(library, StagHelmetItemGuid);
            if (item != null && string.IsNullOrEmpty(feature.Name))
            {
                var itemDisplayName = AccessTools.Field(typeof(BlueprintItem), "m_DisplayNameText")?.GetValue(item);
                if (itemDisplayName != null)
                {
                    AccessTools.Field(typeof(Kingmaker.Blueprints.Facts.BlueprintUnitFact), "m_DisplayName")
                        ?.SetValue(feature, itemDisplayName);
                }
            }
            Main.Log(
                $"StagHelmetFix: replaced FlankedAttackBonus (+{original.AttackBonus} untyped) with " +
                $"StagHelmetInsightAttackBonus (+{replacement.AttackBonus} Insight) on " +
                $"{feature.name} ({StagHelmetFeatureGuid})."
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

    internal class StagHelmetInsightAttackBonus : RuleInitiatorLogicComponent<RuleAttackRoll>
    {
        public int AttackBonus = 1;

        public override void OnEventAboutToTrigger(RuleAttackRoll evt)
        {
            if (evt?.Initiator == null || evt.Target == null)
                return;

            bool isFlatFooted = Rulebook.Trigger(
                new RuleCheckTargetFlatFooted(evt.Initiator, evt.Target)
            ).IsFlatFooted;

            if (evt.Target.CombatState.IsFlanked || isFlatFooted)
            {
                var modifier = evt.Initiator.Stats.AdditionalAttackBonus.AddModifier(
                    AttackBonus * Fact.GetRank(),
                    this,
                    ModifierDescriptor.Insight
                );
                evt.AddTemporaryModifier(modifier);
            }
        }

        public override void OnEventDidTrigger(RuleAttackRoll evt)
        {
        }
    }
}