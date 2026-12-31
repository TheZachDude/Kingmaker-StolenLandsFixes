using System;
using HarmonyLib;
using Kingmaker;
using Kingmaker.Blueprints.Classes;
using Kingmaker.UI.LevelUp.Phase;
using Kingmaker.UI._ConsoleUI.CharGen.Phases.Race;
using Kingmaker.UnitLogic.Class.LevelUp;

namespace StolenLandsFixes.Fixes.QualityOfLife
{
    /// <summary>
    /// Sorts playable races alphabetically in both PC and controller character creation UI,
    /// without mutating ProgressionRoot.CharacterRaces permanently.
    /// </summary>
    internal static class RaceListSortFix
    {
        private static BlueprintRace[] SortRaces(BlueprintRace[] source)
        {
            if (source == null || source.Length <= 1)
                return source;

            var copy = (BlueprintRace[])source.Clone();
            Array.Sort(copy, CompareRaces);
            return copy;
        }

        private static int CompareRaces(BlueprintRace a, BlueprintRace b)
        {
            if (ReferenceEquals(a, b))
                return 0;
            if (a == null)
                return 1;
            if (b == null)
                return -1;

            // Keep available DLC races first so controller IndexOf() matches the filtered list
            int dlcCompare = b.IsDlcAvailable().CompareTo(a.IsDlcAvailable());
            if (dlcCompare != 0)
                return dlcCompare;

            return string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase);
        }

        private static BlueprintRace[] SwapWithSortedRaces()
        {
            if (!Main.Enabled || !Main.Settings.SortRaceListAlphabetically)
                return null;

            var progression = Game.Instance?.BlueprintRoot?.Progression;
            if (progression?.CharacterRaces == null)
                return null;

            var original = progression.CharacterRaces;
            progression.CharacterRaces = SortRaces(original);
            return original;
        }

        private static void RestoreRaces(BlueprintRace[] original)
        {
            if (original != null && Game.Instance?.BlueprintRoot?.Progression != null)
            {
                Game.Instance.BlueprintRoot.Progression.CharacterRaces = original;
            }
        }

        // -------------------------------------------------------------------------
        // PC UI — Character Creation
        // -------------------------------------------------------------------------

        [HarmonyPatch(typeof(CharBPhaseRace), "m_RacesCollection", MethodType.Getter)]
        internal static class PcRaceListPatch
        {
            private static void Postfix(ref BlueprintRace[] __result)
            {
                if (!Main.Enabled || !Main.Settings.SortRaceListAlphabetically)
                    return;

                __result = SortRaces(__result);
            }
        }

        // -------------------------------------------------------------------------
        // Controller UI — List, Sequential Selector & Selection Index
        // -------------------------------------------------------------------------

        [HarmonyPatch(typeof(CharGenRacePhaseVM), MethodType.Constructor, new[] { typeof(LevelUpController) })]
        internal static class ControllerRaceListCtorPatch
        {
            private static void Prefix(out BlueprintRace[] __state)
            {
                __state = SwapWithSortedRaces();
            }

            private static void Finalizer(BlueprintRace[] __state)
            {
                RestoreRaces(__state);
            }
        }

        [HarmonyPatch(typeof(CharGenRacePhaseVM), "GetRaceSelectorVm")]
        internal static class ControllerRaceSequentialSelectorPatch
        {
            private static void Prefix(out BlueprintRace[] __state)
            {
                __state = SwapWithSortedRaces();
            }

            private static void Finalizer(BlueprintRace[] __state)
            {
                RestoreRaces(__state);
            }
        }

        [HarmonyPatch(typeof(CharGenRacePhaseVM), "SelectRace")]
        internal static class ControllerRaceSelectIndexPatch
        {
            private static void Prefix(out BlueprintRace[] __state)
            {
                __state = SwapWithSortedRaces();
            }

            private static void Finalizer(BlueprintRace[] __state)
            {
                RestoreRaces(__state);
            }
        }
    }
}