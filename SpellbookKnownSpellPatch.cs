using System.Collections.Generic;
using HarmonyLib;
using Kingmaker.Blueprints.Classes;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;

namespace StolenLandsFixes.Fixes.NPC
{
    [HarmonyPatch(typeof(UnitDescriptor), nameof(UnitDescriptor.DemandSpellbook), new[] { typeof(BlueprintCharacterClass) })]
    internal static class SpellbookKnownSpellPatch
    {
        private sealed class KnownSpellEntry
        {
            public string ClassGuid;
            public int SpellLevel;
            public BlueprintAbility Spell;
            public System.Func<bool> IsEnabled;
            public string Tag;
        }

        private static readonly Dictionary<string, List<KnownSpellEntry>> EntriesByUnitGuid =
            new Dictionary<string, List<KnownSpellEntry>>();

        public static void Register(
            string unitGuid,
            string classGuid,
            int spellLevel,
            BlueprintAbility spell,
            System.Func<bool> isEnabled,
            string tag)
        {
            if (string.IsNullOrEmpty(unitGuid) || string.IsNullOrEmpty(classGuid) || spell == null)
                return;

            if (!EntriesByUnitGuid.TryGetValue(unitGuid, out var list))
            {
                list = new List<KnownSpellEntry>();
                EntriesByUnitGuid[unitGuid] = list;
            }

            foreach (var existing in list)
            {
                if (existing.ClassGuid == classGuid && existing.SpellLevel == spellLevel && existing.Spell == spell)
                {
                    existing.IsEnabled = isEnabled;
                    existing.Tag = tag;
                    return;
                }
            }

            list.Add(new KnownSpellEntry
            {
                ClassGuid = classGuid,
                SpellLevel = spellLevel,
                Spell = spell,
                IsEnabled = isEnabled,
                Tag = tag
            });
        }

        private static void Postfix(UnitDescriptor __instance, BlueprintCharacterClass characterClass, Spellbook __result)
        {
            if (__result == null || characterClass == null || __instance?.Blueprint == null)
                return;

            if (!EntriesByUnitGuid.TryGetValue(__instance.Blueprint.AssetGuid, out var entries))
                return;

            foreach (var entry in entries)
            {
                if (entry.IsEnabled != null && !entry.IsEnabled())
                    continue;

                if (characterClass.AssetGuid != entry.ClassGuid)
                    continue;

                if (!__result.IsKnown(entry.Spell))
                {
                    __result.AddKnown(entry.SpellLevel, entry.Spell);
                    Main.Log($"{entry.Tag}: granted {entry.Spell.name} ({characterClass.name} L{entry.SpellLevel}) to {__instance.Blueprint.name} ({__instance.Blueprint.AssetGuid}).");
                }
            }
        }
    }
}