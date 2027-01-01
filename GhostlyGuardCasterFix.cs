using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.UnitLogic.Abilities.Blueprints;

namespace StolenLandsFixes.Fixes.NPC
{
    internal static class GhostlyGuardCasterFix
    {
        private const string SorcererClassGuid = "b3a505fb61437dc4097f43c3f8f9a4cf";

        private static readonly string[] GuardCasterGuids =
        {
            "62c5a582846f17744b2a6cdffbf4731f", // CR13_GhostlyGuardCaster
            "5a17f0d033fa5e94bb9a1eb623de187c", // AcidThemeMiniboss_GhostlyGuardCaster
            "5cd5b6dd8b9f5cc40a3ce90b646657f3"  // NegativeThemeMiniboss_GhostlyGuardCaster
        };

        public static void Apply(LibraryScriptableObject library)
        {
            if (library == null || !Main.Settings.FixGhostlyGuardCasterSpellbook)
                return;

            var wavesOfExhaustion = library.GetAllBlueprints()
                .OfType<BlueprintAbility>()
                .FirstOrDefault(a => a.name == "WavesOfExhaustion");

            if (wavesOfExhaustion == null)
            {
                Main.Log("GhostlyGuardCasterFix: could not find BlueprintAbility WavesOfExhaustion.");
                return;
            }

            foreach (var unitGuid in GuardCasterGuids)
            {
                SpellbookKnownSpellPatch.Register(
                    unitGuid,
                    SorcererClassGuid,
                    7,
                    wavesOfExhaustion,
                    () => Main.Settings.FixGhostlyGuardCasterSpellbook,
                    "GhostlyGuardCasterFix");
            }

            Main.Log($"GhostlyGuardCasterFix: registered WavesOfExhaustion (Sorcerer L7) for {GuardCasterGuids.Length} GhostlyGuardCaster unit(s).");
        }
    }
}