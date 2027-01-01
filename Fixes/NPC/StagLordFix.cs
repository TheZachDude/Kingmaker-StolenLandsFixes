using Kingmaker.Blueprints;
using Kingmaker.Controllers.Brain.Blueprints;
using Kingmaker.UnitLogic.Abilities.Blueprints;

namespace StolenLandsFixes.Fixes.NPC
{
    internal static class StagLordFix
    {
        private const string StagLordHurricaneBowActionGuid = "ed2098fe80a3f0b4e8e73ed193e28c00";
        private const string HurricaneBowAbilityGuid = "3e9d1119d43d07c4c8ba9ebfd1671952";

        public static void Apply(LibraryScriptableObject library)
        {
            if (library == null || !Main.Settings.FixStagLordHurricaneBowAI)
                return;

            if (!library.BlueprintsByAssetId.TryGetValue(StagLordHurricaneBowActionGuid, out var actionBp)
                || !(actionBp is BlueprintAiCastSpell castAction))
            {
                Main.Log($"StagLordFix: could not find BlueprintAiCastSpell {StagLordHurricaneBowActionGuid}.");
                return;
            }

            if (!library.BlueprintsByAssetId.TryGetValue(HurricaneBowAbilityGuid, out var abilityBp)
                || !(abilityBp is BlueprintAbility hurricaneBow))
            {
                Main.Log($"StagLordFix: could not find BlueprintAbility {HurricaneBowAbilityGuid}.");
                return;
            }

            var before = castAction.Ability != null
                ? $"{castAction.Ability.name} ({castAction.Ability.AssetGuid})"
                : "null";

            castAction.Ability = hurricaneBow;

            Main.Log($"StagLordFix: patched {castAction.name} ({castAction.AssetGuid}) Ability: {before} -> {hurricaneBow.name} ({hurricaneBow.AssetGuid}).");
        }
    }
}