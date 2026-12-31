using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Designers.EventConditionActionSystem.Actions;
using Kingmaker.ElementsSystem;
using Kingmaker.Enums;
using Kingmaker.RuleSystem;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.UnitLogic.Mechanics.Conditions;
using UnityEngine;

namespace StolenLandsFixes.Fixes.Classes
{
    /// <summary>
    /// Fixes Darkness Domain's Moonfire (level 8) missing bonus damage against lycanthropes:
    /// DarknessDomainGreaterAbility only deals 1d8 per 2 class levels to all targets.
    /// Wraps the damage action in a Conditional checking LycanthropeType so lycanthropes
    /// take 1d10 per class level (using the existing Default ClassLevel rank) instead.
    /// </summary>
    internal static class DarknessDomainFix
    {
        private const string MoonfireAbilityGuid = "31acd268039966940872c916782ae018";
        private const string LycanthropeTypeGuid = "9a122a03b2548d94ba90546083d999c0";

        public static void Apply(LibraryScriptableObject library)
        {
            if (library == null || !Main.Settings.FixDarknessDomainMoonfireLycanthropes)
                return;

            var moonfire = TryGetBlueprint<BlueprintAbility>(library, MoonfireAbilityGuid);
            var lycanthropeType = TryGetBlueprint<BlueprintFeature>(library, LycanthropeTypeGuid);

            if (moonfire == null || lycanthropeType == null)
            {
                Main.Log("DarknessDomainFix: skipped Moonfire fix (missing expected blueprint).");
                return;
            }

            var runAction = moonfire.ComponentsArray?.OfType<AbilityEffectRunAction>().FirstOrDefault();
            if (runAction?.Actions?.Actions == null)
            {
                Main.Log("DarknessDomainFix: skipped Moonfire fix (missing AbilityEffectRunAction).");
                return;
            }

            var actions = runAction.Actions.Actions;
            int damageIndex = -1;
            for (int i = 0; i < actions.Length; i++)
            {
                if (actions[i] is ContextActionDealDamage)
                {
                    damageIndex = i;
                    break;
                }
            }

            if (damageIndex < 0)
            {
                Main.Log("DarknessDomainFix: skipped Moonfire fix (no top-level ContextActionDealDamage found).");
                return;
            }

            var normalDamage = (ContextActionDealDamage)actions[damageIndex];

            var lycanDamage = Object.Instantiate(normalDamage);
            lycanDamage.name = "$ContextActionDealDamage$StolenLandsFixes_MoonfireLycanthrope";
            lycanDamage.Value = new ContextDiceValue
            {
                DiceType = DiceType.D10,
                DiceCountValue = new ContextValue
                {
                    ValueType = ContextValueType.Rank,
                    ValueRank = AbilityRankType.Default
                },
                BonusValue = new ContextValue
                {
                    ValueType = ContextValueType.Simple,
                    Value = 0
                }
            };

            var hasLycanthrope = ScriptableObject.CreateInstance<ContextConditionHasFact>();
            hasLycanthrope.name = "$ContextConditionHasFact$StolenLandsFixes_MoonfireLycanthrope";
            hasLycanthrope.Fact = lycanthropeType;

            var conditional = ScriptableObject.CreateInstance<Conditional>();
            conditional.name = "$Conditional$StolenLandsFixes_MoonfireLycanthrope";
            conditional.ConditionsChecker = new ConditionsChecker
            {
                Operation = Operation.And,
                Conditions = new Condition[] { hasLycanthrope }
            };
            conditional.IfTrue = new ActionList
            {
                Actions = new GameAction[] { lycanDamage }
            };
            conditional.IfFalse = new ActionList
            {
                Actions = new GameAction[] { normalDamage }
            };

            actions[damageIndex] = conditional;

            Main.Log(
                $"DarknessDomainFix: patched {moonfire.name} ({MoonfireAbilityGuid}) to deal " +
                $"1d10/level (Rank.Default) to targets with {lycanthropeType.name} ({LycanthropeTypeGuid})."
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
}