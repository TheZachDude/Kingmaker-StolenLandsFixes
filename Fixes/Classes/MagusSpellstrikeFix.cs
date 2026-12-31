using HarmonyLib;
using Kingmaker.Blueprints.Root;
using Kingmaker.Controllers;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;

namespace StolenLandsFixes.Fixes.Classes
{
    /// <summary>
    /// Fixes Magus Spellstrike granting a free extra weapon attack (MagusSpellStrikeBuff)
    /// when casting a touch spell fails (e.g., Arcane Spell Failure, failed concentration
    /// check, or failed Use Magic Device check with Wand Wielder).
    /// UnitCommand.Tick raises HandleUnitCommandDidAct even when OnAction returns
    /// ResultType.Fail, and MagusController does not check command.Result before
    /// applying MagusSpellStrikeBuff.
    /// </summary>
    internal static class MagusSpellstrikeFix
    {
        [HarmonyPatch(typeof(MagusController), nameof(MagusController.HandleUnitCommandDidAct))]
        private static class HandleUnitCommandDidActPatch
        {
            private static void Prefix(UnitCommand command, out bool __state)
            {
                __state = false;

                if (!Main.Enabled || !Main.Settings.FixMagusSpellstrikeOnFailedCast)
                    return;

                var useAbility = command as UnitUseAbility;
                if (useAbility == null || useAbility.Result != UnitCommand.ResultType.Fail)
                    return;

                var descriptor = command.Executor?.Descriptor;
                var spellStrikeBuff = BlueprintRoot.Instance?.SystemMechanics?.MagusSpellStrikeBuff;
                if (descriptor == null || spellStrikeBuff == null)
                    return;

                if (!descriptor.HasFact(spellStrikeBuff))
                {
                    __state = true;
                }
            }

            private static void Postfix(UnitCommand command, bool __state)
            {
                if (!__state)
                    return;

                var descriptor = command?.Executor?.Descriptor;
                var spellStrikeBuff = BlueprintRoot.Instance?.SystemMechanics?.MagusSpellStrikeBuff;
                if (descriptor != null && spellStrikeBuff != null)
                {
                    descriptor.RemoveFact(spellStrikeBuff);
                }
            }
        }
    }
}