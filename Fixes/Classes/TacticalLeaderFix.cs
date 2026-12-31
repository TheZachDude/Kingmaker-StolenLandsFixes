using System.Linq;
using System.Reflection;
using HarmonyLib;
using Kingmaker.Blueprints;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Mechanics.Components;

namespace StolenLandsFixes.Fixes.Classes
{
    /// <summary>
    /// Fixes Tactical Leader's Swift Tactician (TacticalLeaderFeatShareAbility) buff duration.
    /// Vanilla 2.1.7b uses StartPlusDivStep (start = -1, step = 2) -> 1 + (level + 1) / 2 rounds,
    /// which is 1–2 rounds shorter than the documented 3 + level / 2 rounds.
    /// </summary>
    internal static class TacticalLeaderFix
    {
        private const string TacticalLeaderFeatShareAbilityGuid = "f1c8ec6179505714083ed9bd47599268";

        private static readonly FieldInfo ProgressionField =
            AccessTools.Field(typeof(ContextRankConfig), "m_Progression");

        private static readonly FieldInfo StartLevelField =
            AccessTools.Field(typeof(ContextRankConfig), "m_StartLevel");

        private static readonly FieldInfo StepLevelField =
            AccessTools.Field(typeof(ContextRankConfig), "m_StepLevel");

        public static void Apply(LibraryScriptableObject library)
        {
            if (!Main.Enabled || !Main.Settings.FixTacticalLeaderTacticianDuration || library == null)
                return;

            if (ProgressionField == null || StartLevelField == null || StepLevelField == null)
            {
                Main.Logger.Warning("TacticalLeaderFix: failed to reflect ContextRankConfig fields.");
                return;
            }

            if (library.BlueprintsByAssetId == null ||
                !library.BlueprintsByAssetId.TryGetValue(TacticalLeaderFeatShareAbilityGuid, out var bp) ||
                !(bp is BlueprintAbility ability))
            {
                Main.Logger.Warning($"TacticalLeaderFix: BlueprintAbility not found for GUID {TacticalLeaderFeatShareAbilityGuid}.");
                return;
            }

            var rankConfig = ability.ComponentsArray?
                .OfType<ContextRankConfig>()
                .FirstOrDefault();

            if (rankConfig == null)
            {
                Main.Logger.Warning($"TacticalLeaderFix: no ContextRankConfig on {ability.name}.");
                return;
            }

            var beforeProgression = (ContextRankProgression)ProgressionField.GetValue(rankConfig);
            int beforeStart = (int)StartLevelField.GetValue(rankConfig);
            int beforeStep = (int)StepLevelField.GetValue(rankConfig);

            ProgressionField.SetValue(rankConfig, ContextRankProgression.Div2PlusStep);
            StartLevelField.SetValue(rankConfig, 0);
            StepLevelField.SetValue(rankConfig, 3);

            Main.Log(
                $"TacticalLeaderFix: {ability.name} ({TacticalLeaderFeatShareAbilityGuid}) " +
                $"ContextRankConfig: [{beforeProgression}, start={beforeStart}, step={beforeStep}] -> " +
                $"[Div2PlusStep, start=0, step=3]"
            );
        }
    }
}