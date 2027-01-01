using Kingmaker.Blueprints;
using Kingmaker.Controllers.Brain.Blueprints;
using Kingmaker.UnitLogic.Abilities.Blueprints;

namespace StolenLandsFixes.Fixes.NPC
{
    internal static class TartukFix
    {
        private const string TartukUnitGuid = "203d8959cd0b23b46b20014d8e537255";
        private const string TartukBlindnessActionGuid = "49a3fc25c5114a34fb2f5249adf6d297";
        private const string BlindnessAbilityGuid = "46fd02ad56c35224c9c91c88cd457791";
        private const string SorcererClassGuid = "b3a505fb61437dc4097f43c3f8f9a4cf";

        public static void Apply(LibraryScriptableObject library)
        {
            if (library == null || !Main.Settings.FixTartukBlindnessAI)
                return;

            if (!library.BlueprintsByAssetId.TryGetValue(TartukBlindnessActionGuid, out var actionBp)
                || !(actionBp is BlueprintAiCastSpell castAction))
            {
                Main.Log($"TartukFix: could not find BlueprintAiCastSpell {TartukBlindnessActionGuid}.");
                return;
            }

            if (!library.BlueprintsByAssetId.TryGetValue(BlindnessAbilityGuid, out var abilityBp)
                || !(abilityBp is BlueprintAbility blindness))
            {
                Main.Log($"TartukFix: could not find BlueprintAbility {BlindnessAbilityGuid}.");
                return;
            }

            var before = castAction.Ability != null
                ? $"{castAction.Ability.name} ({castAction.Ability.AssetGuid})"
                : "null";

            castAction.Ability = blindness;

            Main.Log($"TartukFix: patched {castAction.name} ({castAction.AssetGuid}) Ability: {before} -> {blindness.name} ({blindness.AssetGuid}).");

            SpellbookKnownSpellPatch.Register(
                TartukUnitGuid,
                SorcererClassGuid,
                2,
                blindness,
                () => Main.Settings.FixTartukBlindnessAI,
                "TartukFix");
        }
    }
}