using UnityModManagerNet;

namespace StolenLandsFixes
{
    public class Settings : UnityModManager.ModSettings
    {
        // Blueprint fixes (require a game restart)
        public bool FixBloodthirst = true;
        public bool FixStalwartDefenderInternalFortitude = true;
        public bool FixCreateUndeadSummoningDescriptor = true;
        public bool FixAnimateDeadSummoningDescriptor = true;
        public bool FixTacticalLeaderTacticianDuration = true;
        public bool FixArcaneProtectionCompulsions = true;
        public bool FixArtificeDomainAuraDR = true;
        public bool FixArtificeDomainEcclesitheurgeSpells = true;
        public bool FixSunDomainNimbusDC = true;
        public bool FixArmoredHulkSwiftness = true;
        public bool FixDarknessDomainMoonfireLycanthropes = true;
        public bool FixAsmodeusFavoredWeapon = true;
        public bool FixBlackSaltAbilityDamage = true;
        public bool FixDivineInterventionReach = true;
        public bool FixDazeImmunity = true;
        public bool FixStagHelmetInsightBonus = true;
        public bool FixStagLordHurricaneBowAI = true;
        public bool FixTartukBlindnessAI = true;
        public bool FixBossSlaverTrueStrikeAI = true;
        public bool FixGhostlyGuardCasterSpellbook = true;
        public bool UnlockGroetusForDivineCasters = true;
        public bool FixDeityProficiencies = true;
        public bool EnableFrozenCrescentFix = true;

        // Runtime mechanics / UI fixes (take effect immediately)
        public bool FixAmethystRingName = false;
        public bool FixBracersOfArcheryDescriptions = true;
        public bool FixDuranceEnchantmentName = true;
        public bool FixStalwartDefenderIncreasedDR = true;
        public bool FixWeaponGroupAttackBonus = true;
        public bool FixMagusSpellCombatActionType = true;
        public bool FixMagusSpellstrikeOnFailedCast = true;
        public bool FixChargeTooltipRange = true;
        public bool EnableDiagnosticLogging = false;
        


        // Quality of Life
        public bool SortClassListAlphabetically = true;
        public bool SortRaceListAlphabetically = true;

        // Debugging tools
        public bool EnableDebugLogging = false;

        public override void Save(UnityModManager.ModEntry modEntry)
        {
            Save(this, modEntry);
        }
    }
}