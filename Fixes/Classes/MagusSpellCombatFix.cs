using System;
using HarmonyLib;
using Kingmaker.Controllers;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.Parts;

namespace StolenLandsFixes.Fixes.Classes
{
    /// <summary>
    /// Fixes Magus Spell Combat action-type filtering in MagusController:
    /// 1. HandleUnitCommandDidAct: prevents full-round spells (e.g., Eldritch Scion
    ///    spontaneous metamagic spells, which still carry CommandType.Standard) from
    ///    opening a Spell Combat opportunity while preserving Spellstrike delivery.
    /// 2. HandleUnitCommandDidEnd: prevents failed non-Standard (Swift/Free/Move) or
    ///    full-round spells from falsely opening a Spell Combat window and applying
    ///    MagusSpellCombatBuff (-2 attack penalty).
    /// </summary>
    internal static class MagusSpellCombatFix
    {
        [HarmonyPatch(typeof(MagusController), nameof(MagusController.HandleUnitCommandDidAct))]
        private static class HandleUnitCommandDidActPatch
        {
            private static void Prefix(UnitCommand command, out TimeSpan? __state)
            {
                __state = null;

                if (!Main.Enabled || !Main.Settings.FixMagusSpellCombatActionType)
                    return;

                var useAbility = command as UnitUseAbility;
                if (useAbility?.Spell == null || !useAbility.Spell.RequireFullRoundAction)
                    return;

                var magus = command.Executor?.Get<UnitPartMagus>();
                if (magus == null)
                    return;

                __state = magus.LastSpellCombatOpportunityTime;
            }

            private static void Postfix(UnitCommand command, TimeSpan? __state)
            {
                if (!__state.HasValue)
                    return;

                var magus = command?.Executor?.Get<UnitPartMagus>();
                if (magus != null)
                {
                    magus.LastSpellCombatOpportunityTime = __state.Value;
                }
            }
        }

        [HarmonyPatch(typeof(MagusController), nameof(MagusController.HandleUnitCommandDidEnd))]
        private static class HandleUnitCommandDidEndPatch
        {
            private static bool Prefix(UnitCommand command)
            {
                if (!Main.Enabled || !Main.Settings.FixMagusSpellCombatActionType)
                    return true;

                var useAbility = command as UnitUseAbility;
                if (useAbility == null)
                    return true;

                bool isNonStandard = useAbility.Type != UnitCommand.CommandType.Standard;
                bool isFullRound = useAbility.Spell != null && useAbility.Spell.RequireFullRoundAction;

                if (isNonStandard || isFullRound)
                    return false;

                return true;
            }
        }
    }
}