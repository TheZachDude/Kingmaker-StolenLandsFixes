using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Designers.EventConditionActionSystem.Actions;
using Kingmaker.ElementsSystem;
using Kingmaker.Localization;
using Kingmaker.RuleSystem;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.TargetCheckers;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.UnitLogic.Mechanics.Conditions;
using UnityEngine;

namespace StolenLandsFixes.Fixes.Spells
{
    /// <summary>
    /// Fixes Daze (55f14bc84d7c85446b07a1b5dd6b2b4c) missing its 1-minute immunity
    /// after a creature has been dazed by the spell.
    /// </summary>
    internal static class DazeFix
    {
        private const string DazeAbilityGuid = "55f14bc84d7c85446b07a1b5dd6b2b4c";
        private const string DazeBuffGuid = "9934fedff1b14994ea90205d189c8759";
        private const string DazeImmunityBuffGuid = "a7f3c81e4b2d49a18e5c6f0d12349b71";

        private const string ImmunityNameKey = "StolenLandsFixes_DazeImmunity_Name";
        private const string ImmunityDescKey = "StolenLandsFixes_DazeImmunity_Desc";

        public static void Apply(LibraryScriptableObject library)
        {
            if (library == null || !Main.Settings.FixDazeImmunity)
                return;

            var dazeAbility = TryGetBlueprint<BlueprintAbility>(library, DazeAbilityGuid);
            var dazeBuff = TryGetBlueprint<BlueprintBuff>(library, DazeBuffGuid);
            if (dazeAbility == null || dazeBuff == null)
            {
                Main.Log("DazeFix: skipped (missing Daze or DazeBuff blueprint).");
                return;
            }

            var runAction = dazeAbility.ComponentsArray?.OfType<AbilityEffectRunAction>().FirstOrDefault();
            var condSaved = runAction?.Actions?.Actions?.OfType<ContextActionConditionalSaved>().FirstOrDefault();
            if (runAction == null || condSaved == null)
            {
                Main.Log("DazeFix: skipped (missing AbilityEffectRunAction or ContextActionConditionalSaved).");
                return;
            }

            // 1. Create and register the 1-minute Daze Immunity buff
            var immunityBuff = GetOrCreateImmunityBuff(library, dazeBuff);
            if (immunityBuff == null)
            {
                Main.Log("DazeFix: skipped (failed to create immunity buff).");
                return;
            }

            // 2. Append the 1-minute immunity buff application to the Failed save branch
            var applyImmunity = ScriptableObject.CreateInstance<ContextActionApplyBuff>();
            applyImmunity.name = "$ContextActionApplyBuff$StolenLandsFixes_DazeImmunity";
            applyImmunity.Buff = immunityBuff;
            applyImmunity.Permanent = false;
            applyImmunity.UseDurationSeconds = false;
            applyImmunity.DurationValue = new ContextDurationValue
            {
                Rate = DurationRate.Minutes,
                DiceType = DiceType.Zero,
                DiceCountValue = new ContextValue
                {
                    ValueType = ContextValueType.Simple,
                    Value = 0
                },
                BonusValue = new ContextValue
                {
                    ValueType = ContextValueType.Simple,
                    Value = 1
                }
            };
            applyImmunity.IsFromSpell = false;
            applyImmunity.IsNotDispelable = true;
            applyImmunity.ToCaster = false;
            applyImmunity.AsChild = false;

            var failedActions = (condSaved.Failed?.Actions ?? Array.Empty<GameAction>()).ToList();
            failedActions.Add(applyImmunity);
            condSaved.Failed = new ActionList { Actions = failedActions.ToArray() };

            // 3. Guard the save/daze action against simultaneous casts in the same round
            var notImmuneCond = ScriptableObject.CreateInstance<ContextConditionHasBuff>();
            notImmuneCond.name = "$ContextConditionHasBuff$StolenLandsFixes_NotDazeImmune";
            notImmuneCond.Buff = immunityBuff;
            notImmuneCond.Not = true;

            var guard = ScriptableObject.CreateInstance<Conditional>();
            guard.name = "$Conditional$StolenLandsFixes_DazeImmunityGuard";
            guard.ConditionsChecker = new ConditionsChecker
            {
                Operation = Operation.And,
                Conditions = new Condition[] { notImmuneCond }
            };
            guard.IfTrue = new ActionList
            {
                Actions = runAction.Actions.Actions
            };
            guard.IfFalse = new ActionList
            {
                Actions = Array.Empty<GameAction>()
            };
            runAction.Actions = new ActionList
            {
                Actions = new GameAction[] { guard }
            };

            // 4. Add AbilityTargetHasFact (Inverted = true) so immune targets cannot be targeted
            var targetCheck = ScriptableObject.CreateInstance<AbilityTargetHasFact>();
            targetCheck.name = "$AbilityTargetHasFact$StolenLandsFixes_DazeImmunityCheck";
            targetCheck.CheckedFacts = new BlueprintUnitFact[] { immunityBuff };
            targetCheck.Inverted = true;

            var components = (dazeAbility.ComponentsArray ?? Array.Empty<BlueprintComponent>()).ToList();
            components.Add(targetCheck);
            dazeAbility.ComponentsArray = components.ToArray();

            Main.Log(
                $"DazeFix: added 1-minute immunity buff ({DazeImmunityBuffGuid}) and target check to " +
                $"{dazeAbility.name} ({DazeAbilityGuid})."
            );
        }

        private static BlueprintBuff GetOrCreateImmunityBuff(LibraryScriptableObject library, BlueprintBuff dazeBuff)
        {
            if (library.BlueprintsByAssetId.TryGetValue(DazeImmunityBuffGuid, out var existing) &&
                existing is BlueprintBuff existingBuff)
            {
                return existingBuff;
            }

            var buff = ScriptableObject.CreateInstance<BlueprintBuff>();
            buff.name = "StolenLandsFixes_DazeImmunityBuff";
            buff.Stacking = StackingType.Replace;
            buff.ComponentsArray = Array.Empty<BlueprintComponent>();

            AccessTools.Field(typeof(BlueprintScriptableObject), "m_AssetGuid")
                ?.SetValue(buff, DazeImmunityBuffGuid);

            AccessTools.Field(typeof(BlueprintUnitFact), "m_Icon")
                ?.SetValue(buff, dazeBuff.Icon);

            SetLocalizedText(buff, "m_DisplayName", ImmunityNameKey, "Daze Immunity");
            SetLocalizedText(
                buff,
                "m_Description",
                ImmunityDescKey,
                "This creature has recently been dazed by the Daze spell and is immune to its effects for 1 minute."
            );

            library.BlueprintsByAssetId[DazeImmunityBuffGuid] = buff;
            var allBlueprints = library.GetAllBlueprints();
            if (allBlueprints != null && !allBlueprints.Contains(buff))
                allBlueprints.Add(buff);

            return buff;
        }

        private static void SetLocalizedText(BlueprintUnitFact fact, string fieldName, string key, string text)
        {
            if (LocalizationManager.CurrentPack?.Strings != null)
                LocalizationManager.CurrentPack.Strings[key] = text;

            var locString = new LocalizedString();
            AccessTools.Field(typeof(LocalizedString), "m_Key")?.SetValue(locString, key);
            AccessTools.Field(typeof(BlueprintUnitFact), fieldName)?.SetValue(fact, locString);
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