using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Kingmaker.Blueprints.Items;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UI.Common;

namespace StolenLandsFixes.Fixes.Items
{
    /// <summary>
    /// Fixes WeaponGroupAttackBonus ignoring its ModifierDescriptor field,
    /// and ensures the typed bonus is properly displayed in the inventory tooltip and combat log.
    /// Affects Bracers of Archery, Lesser Bracers of Archery, and Bracers of the Ruby Phoenix Champion,
    /// while leaving untyped features (such as Fighter's Weapon Training) untouched.
    /// </summary>
    internal static class BracersOfArcheryFix
    {
        private struct TypedBonusEntry
        {
            public int Bonus;
            public WeaponGroupAttackBonus Source;
            public ModifierDescriptor Descriptor;
        }

        // Associates typed attack bonuses with the rule's BonusSources list without causing memory leaks.
        // Both RuleCalculateAttackBonusWithoutTarget and RuleCalculateAttackBonus share the exact same BonusSources list.
        private static readonly ConditionalWeakTable<List<BonusSource>, List<TypedBonusEntry>> PendingBonuses =
            new ConditionalWeakTable<List<BonusSource>, List<TypedBonusEntry>>();

        private static readonly Stack<List<ModifiableValue.Modifier>> ActiveUiModifiers =
            new Stack<List<ModifiableValue.Modifier>>();

        [HarmonyPatch(typeof(WeaponGroupAttackBonus), nameof(WeaponGroupAttackBonus.OnEventAboutToTrigger))]
        internal static class WeaponGroupAttackBonusPatch
        {
            private static bool Prefix(WeaponGroupAttackBonus __instance, RuleCalculateAttackBonusWithoutTarget evt)
            {
                if (!Main.Enabled || !Main.Settings.FixWeaponGroupAttackBonus)
                    return true;

                // Only intercept components that specify a ModifierDescriptor (e.g. Competence)
                if (__instance.Descriptor == ModifierDescriptor.None)
                    return true;

                if (evt?.Weapon != null &&
                    evt.Initiator?.Stats?.AdditionalAttackBonus != null &&
                    evt.Weapon.Blueprint.FighterGroup == __instance.WeaponGroup)
                {
                    int rank = __instance.Fact != null ? __instance.Fact.GetRank() : 1;
                    int bonus = __instance.AttackBonus * rank;

                    ModifiableValue.Modifier modifier = evt.Initiator.Stats.AdditionalAttackBonus.AddModifier(
                        bonus,
                        __instance,
                        __instance.Descriptor
                    );
                    evt.AddTemporaryModifier(modifier);

                    // Record the bonus so StatModifiersBreakdown can display it (and natively handle stacking)
                    var entries = PendingBonuses.GetOrCreateValue(evt.BonusSources);
                    entries.Add(new TypedBonusEntry
                    {
                        Bonus = bonus,
                        Source = __instance,
                        Descriptor = __instance.Descriptor
                    });
                }

                // Skip vanilla method so the untyped evt.AddBonus() is not applied
                return false;
            }
        }

        [HarmonyPatch(
            typeof(StatModifiersBreakdown),
            nameof(StatModifiersBreakdown.AddAttackRule),
            new[] { typeof(RuleCalculateAttackBonusWithoutTarget) }
        )]
        internal static class BreakdownWithoutTargetPatch
        {
            private static void Prefix(RuleCalculateAttackBonusWithoutTarget rule)
            {
                PushTemporaryUiModifiers(rule?.Initiator?.Stats?.AdditionalAttackBonus, rule?.BonusSources);
            }

            private static void Finalizer()
            {
                PopTemporaryUiModifiers();
            }
        }

        [HarmonyPatch(
            typeof(StatModifiersBreakdown),
            nameof(StatModifiersBreakdown.AddAttackRule),
            new[] { typeof(RuleCalculateAttackBonus) }
        )]
        internal static class BreakdownWithTargetPatch
        {
            private static void Prefix(RuleCalculateAttackBonus rule)
            {
                PushTemporaryUiModifiers(rule?.Initiator?.Stats?.AdditionalAttackBonus, rule?.BonusSources);
            }

            private static void Finalizer()
            {
                PopTemporaryUiModifiers();
            }
        }

        private static void PushTemporaryUiModifiers(ModifiableValue attackStat, List<BonusSource> bonusSources)
        {
            List<ModifiableValue.Modifier> added = null;

            if (attackStat != null &&
                bonusSources != null &&
                PendingBonuses.TryGetValue(bonusSources, out var entries) &&
                entries.Count > 0)
            {
                added = new List<ModifiableValue.Modifier>(entries.Count);
                foreach (var entry in entries)
                {
                    var mod = attackStat.AddModifier(entry.Bonus, entry.Source, entry.Descriptor);
                    added.Add(mod);
                }
            }

            ActiveUiModifiers.Push(added);
        }

        private static void PopTemporaryUiModifiers()
        {
            if (ActiveUiModifiers.Count == 0)
                return;

            var added = ActiveUiModifiers.Pop();
            if (added == null)
                return;

            foreach (var mod in added)
            {
                mod?.Remove();
            }
        }
        [HarmonyPatch(typeof(BlueprintItem), nameof(BlueprintItem.Description), MethodType.Getter)]
        internal static class BracersDescriptionPatch
        {
            private static readonly HashSet<string> TargetGuids = new HashSet<string>
            {
                "0e7a0b96f67660c4ca74786c187a02d2", // BracersOfArchery
                "01d51ff5f3db2164b88aaa662a9b0f2e", // BracersOfArcheryLesser
                "34682af5f1b1a814bb174077dc3b4ee2"  // RubyPhoenixItem (Bracers of the Ruby Phoenix Champion)
            };

            private const string ProficiencyNote = " They also grant proficiency with longbows and shortbows.";

            private static void Postfix(BlueprintItem __instance, ref string __result)
            {
                if (!Main.Enabled || !Main.Settings.FixBracersOfArcheryDescriptions)
                    return;

                if (__instance == null || string.IsNullOrEmpty(__result))
                    return;

                if (TargetGuids.Contains(__instance.AssetGuid) &&
                    !__result.Contains("proficiency with longbows and shortbows"))
                {
                    __result = __result.TrimEnd() + ProficiencyNote;
                }
            }
        }
    }
}