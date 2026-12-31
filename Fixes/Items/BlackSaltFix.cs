using System;
using System.Linq;
using HarmonyLib;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items.Ecnchantments;
using Kingmaker.Designers.EventConditionActionSystem.Actions;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.RuleSystem;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.UnitLogic.Mechanics.Components;
using Kingmaker.UnitLogic.Mechanics.Conditions;
using UnityEngine;

namespace StolenLandsFixes.Fixes.Items
{
    /// <summary>
    /// Fixes Black Salt (+5 vicious rapier) ability score damage on hit:
    /// - BlackSaltEnchantment uses BuffActionAddStatBonus directly inside an
    ///   AddInitiatorAttackRollTrigger (without a buff context), so it does nothing.
    /// - The Dexterity N=8 fallback condition also has Stat = StatType.Unknown instead of Dexterity.
    /// Replaces BuffActionAddStatBonus with ContextActionDealDamage (AbilityDamage, Drain = false)
    /// for all 6 ability scores and fixes the Dexterity condition.
    /// </summary>
    internal static class BlackSaltFix
    {
        private const string BlackSaltEnchantmentGuid = "d686790990d66394b937f0a1ad536682";

        public static void Apply(LibraryScriptableObject library)
        {
            if (library == null || !Main.Settings.FixBlackSaltAbilityDamage)
                return;

            var enchant = TryGetBlueprint<BlueprintItemEnchantment>(library, BlackSaltEnchantmentGuid);
            if (enchant == null)
            {
                Main.Log("BlackSaltFix: skipped (missing BlackSaltEnchantment).");
                return;
            }

            var trigger = enchant.ComponentsArray?.OfType<AddInitiatorAttackRollTrigger>().FirstOrDefault();
            var randomize = trigger?.Action?.Actions?.OfType<ContextActionRandomize>().FirstOrDefault();
            if (randomize == null)
            {
                Main.Log("BlackSaltFix: skipped (missing ContextActionRandomize).");
                return;
            }

            var actionsField = AccessTools.Field(typeof(ContextActionRandomize), "m_Actions");
            var wrappers = actionsField?.GetValue(randomize) as Array;
            if (wrappers == null || wrappers.Length == 0)
            {
                Main.Log("BlackSaltFix: skipped (empty m_Actions).");
                return;
            }

            var wrapperActionField = AccessTools.Field(wrappers.GetType().GetElementType(), "Action");
            var damageTypeField = AccessTools.Field(typeof(ContextActionDealDamage), "m_Type");
            if (wrapperActionField == null || damageTypeField == null)
            {
                Main.Log("BlackSaltFix: skipped (missing reflection fields).");
                return;
            }

            object abilityDamageEnumValue = Enum.Parse(damageTypeField.FieldType, "AbilityDamage");

            int patchedBranches = 0;
            bool fixedDexCondition = false;

            foreach (var wrapper in wrappers)
            {
                var actionList = wrapperActionField.GetValue(wrapper) as ActionList;
                var outerCond = actionList?.Actions?.OfType<Conditional>().FirstOrDefault();
                var outerStatCond = outerCond?.ConditionsChecker?.Conditions?
                    .OfType<ContextConditionStatValue>()
                    .FirstOrDefault();

                if (outerCond == null || outerStatCond == null || outerStatCond.Stat == StatType.Unknown)
                    continue;

                StatType stat = outerStatCond.Stat;

                // Replace -2 BuffActionAddStatBonus with 2 AbilityDamage
                outerCond.IfTrue = new ActionList
                {
                    Actions = new GameAction[]
                    {
                        CreateAbilityDamageAction(stat, 2, damageTypeField, abilityDamageEnumValue)
                    }
                };

                // Fix inner N=8 branch (and Dexterity Stat=Unknown bug)
                var innerCond = outerCond.IfFalse?.Actions?.OfType<Conditional>().FirstOrDefault();
                if (innerCond != null)
                {
                    var innerStatCond = innerCond.ConditionsChecker?.Conditions?
                        .OfType<ContextConditionStatValue>()
                        .FirstOrDefault();

                    if (innerStatCond != null && innerStatCond.Stat == StatType.Unknown)
                    {
                        innerStatCond.Stat = stat;
                        fixedDexCondition = true;
                    }

                    innerCond.IfTrue = new ActionList
                    {
                        Actions = new GameAction[]
                        {
                            CreateAbilityDamageAction(stat, 1, damageTypeField, abilityDamageEnumValue)
                        }
                    };
                }

                patchedBranches++;
            }

            Main.Log(
                $"BlackSaltFix: patched {patchedBranches} ability-damage branch(es) on {enchant.name} " +
                $"({BlackSaltEnchantmentGuid}); fixedDexCondition={fixedDexCondition}."
            );
        }

        private static ContextActionDealDamage CreateAbilityDamageAction(
            StatType stat,
            int amount,
            System.Reflection.FieldInfo damageTypeField,
            object abilityDamageEnumValue)
        {
            var action = ScriptableObject.CreateInstance<ContextActionDealDamage>();
            action.name = $"$ContextActionDealDamage$StolenLandsFixes_BlackSalt_{stat}_{amount}";
            damageTypeField.SetValue(action, abilityDamageEnumValue);
            action.AbilityType = stat;
            action.Drain = false;
            action.Value = new ContextDiceValue
            {
                DiceType = DiceType.Zero,
                DiceCountValue = new ContextValue
                {
                    ValueType = ContextValueType.Simple,
                    Value = 0
                },
                BonusValue = new ContextValue
                {
                    ValueType = ContextValueType.Simple,
                    Value = amount
                }
            };
            return action;
        }

        private static T TryGetBlueprint<T>(LibraryScriptableObject library, string guid)
            where T : BlueprintScriptableObject
        {
            if (library?.BlueprintsByAssetId == null)
                return null;

            return library.BlueprintsByAssetId.TryGetValue(guid, out var bp) ? bp as T : null;
        }
    }
}