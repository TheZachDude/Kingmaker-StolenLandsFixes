using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Controllers.Brain.Blueprints;
using Kingmaker.UnitLogic.Abilities.Blueprints;

namespace StolenLandsFixes.Fixes.NPC
{
    internal static class BossSlaverFix
    {
        private const string BossSlaverUnitGuid = "e510a761829fd8a45ad65868b9d17663";
        private const string BossSlaverTrueStrikeActionGuid = "e97eec72d3a71dc4bbdbb09439af6b3b";

        public static void Apply(LibraryScriptableObject library)
        {
            if (library == null || !Main.Settings.FixBossSlaverTrueStrikeAI)
                return;

            if (!library.BlueprintsByAssetId.TryGetValue(BossSlaverTrueStrikeActionGuid, out var actionBp)
                || !(actionBp is BlueprintAiCastSpell castAction))
            {
                Main.Log($"BossSlaverFix: could not find BlueprintAiCastSpell {BossSlaverTrueStrikeActionGuid}.");
                return;
            }

            BlueprintAbility trueStrike = null;

            if (library.BlueprintsByAssetId.TryGetValue(BossSlaverUnitGuid, out var unitBp)
                && unitBp is BlueprintUnit slaverUnit)
            {
                trueStrike = slaverUnit.GetComponents<AddClassLevels>()
                    .Where(acl => acl.SelectSpells != null)
                    .SelectMany(acl => acl.SelectSpells)
                    .FirstOrDefault(s => s != null && s.name == "TrueStrike");
            }

            if (trueStrike == null)
            {
                trueStrike = library.GetAllBlueprints()
                    .OfType<BlueprintAbility>()
                    .FirstOrDefault(a => a.name == "TrueStrike");
            }

            if (trueStrike == null)
            {
                Main.Log("BossSlaverFix: could not find BlueprintAbility TrueStrike.");
                return;
            }

            var before = castAction.Ability != null
                ? $"{castAction.Ability.name} ({castAction.Ability.AssetGuid})"
                : "null";

            castAction.Ability = trueStrike;

            Main.Log($"BossSlaverFix: patched {castAction.name} ({castAction.AssetGuid}) Ability: {before} -> {trueStrike.name} ({trueStrike.AssetGuid}).");
        }
    }
}