using System;
using System.Collections;
using System.Reflection;
using HarmonyLib;
using Kingmaker;
using Kingmaker.Blueprints.Classes;
using Kingmaker.UI.LevelUp.Phase;
using Kingmaker.UI._ConsoleUI.CharGen.Phases.Class;

namespace StolenLandsFixes.Fixes.QualityOfLife
{
    /// <summary>
    /// Sorts base classes and prestige classes alphabetically (keeping base classes
    /// above prestige classes) in both PC and controller character creation / level-up UI,
    /// without mutating ProgressionRoot.CharacterClasses permanently.
    /// </summary>
    internal static class ClassListSortFix
    {
        private static MemberInfo _consoleItemClassMember;
        private static MemberInfo _consoleItemAvailableMember;
        private static bool _consoleMembersResolved;

        private static BlueprintCharacterClass[] SortClasses(BlueprintCharacterClass[] source)
        {
            if (source == null || source.Length <= 1)
                return source;

            var copy = (BlueprintCharacterClass[])source.Clone();
            Array.Sort(copy, CompareClasses);
            return copy;
        }

        private static int CompareClasses(BlueprintCharacterClass a, BlueprintCharacterClass b)
        {
            if (ReferenceEquals(a, b))
                return 0;
            if (a == null)
                return 1;
            if (b == null)
                return -1;

            int prestigeCompare = a.PrestigeClass.CompareTo(b.PrestigeClass);
            if (prestigeCompare != 0)
                return prestigeCompare;

            return string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase);
        }

        // -------------------------------------------------------------------------
        // PC UI — Level-up & Character Creation
        // -------------------------------------------------------------------------

        [HarmonyPatch(typeof(CharBPhaseClass), "m_ClassesCollection", MethodType.Getter)]
        internal static class PcLevelUpClassListPatch
        {
            private static void Postfix(ref BlueprintCharacterClass[] __result)
            {
                if (!Main.Enabled || !Main.Settings.SortClassListAlphabetically)
                    return;

                __result = SortClasses(__result);
            }
        }

        [HarmonyPatch(typeof(CharBPhaseClassInChargen), "m_ClassesCollection", MethodType.Getter)]
        internal static class PcChargenClassListPatch
        {
            private static void Postfix(ref BlueprintCharacterClass[] __result)
            {
                if (!Main.Enabled || !Main.Settings.SortClassListAlphabetically)
                    return;

                __result = SortClasses(__result);
            }
        }

        // -------------------------------------------------------------------------
        // Controller UI — Sequential Selector (temporary swap + guaranteed restore)
        // -------------------------------------------------------------------------

        [HarmonyPatch(typeof(CharGenClassPhaseVM), "CreateClassSequentionalSelector")]
        internal static class ControllerSequentialClassListPatch
        {
            private static void Prefix(out BlueprintCharacterClass[] __state)
            {
                __state = null;

                if (!Main.Enabled || !Main.Settings.SortClassListAlphabetically)
                    return;

                var progression = Game.Instance?.BlueprintRoot?.Progression;
                if (progression?.CharacterClasses == null)
                    return;

                __state = progression.CharacterClasses;
                progression.CharacterClasses = SortClasses(__state);
            }

            private static void Finalizer(BlueprintCharacterClass[] __state)
            {
                if (__state != null && Game.Instance?.BlueprintRoot?.Progression != null)
                {
                    Game.Instance.BlueprintRoot.Progression.CharacterClasses = __state;
                }
            }
        }

        // -------------------------------------------------------------------------
        // Controller UI — List Selector (stable sort by availability, then class)
        // -------------------------------------------------------------------------

        [HarmonyPatch(typeof(CharGenClassPhaseVM), "CreateClassListSelector")]
        internal static class ControllerClassListPatch
        {
            private static void Postfix(CharGenClassPhaseVM __instance)
            {
                if (!Main.Enabled || !Main.Settings.SortClassListAlphabetically || __instance == null)
                    return;

                try
                {
                    var listField = AccessTools.Field(typeof(CharGenClassPhaseVM), "m_ClassesForListSelector");
                    var list = listField?.GetValue(__instance) as IList;
                    if (list == null || list.Count <= 1)
                        return;

                    ResolveConsoleItemMembers(list[0].GetType());
                    if (_consoleItemClassMember == null)
                        return;

                    var items = new object[list.Count];
                    for (int i = 0; i < list.Count; i++)
                    {
                        items[i] = list[i];
                    }

                    Array.Sort(items, CompareConsoleItems);

                    for (int i = 0; i < items.Length; i++)
                    {
                        list[i] = items[i];
                    }

                    var selectorPropObj = GetMemberValue(__instance, "ClassListSelector");
                    var chosenClass = GetMemberValue(__instance, "ChosenClass");
                    if (selectorPropObj == null)
                        return;

                    var valueProp = selectorPropObj.GetType().GetProperty("Value");
                    var oldSelector = valueProp?.GetValue(selectorPropObj, null);
                    if (oldSelector == null)
                        return;

                    var newSelector = Activator.CreateInstance(oldSelector.GetType(), list, chosenClass);
                    valueProp.SetValue(selectorPropObj, newSelector, null);

                    if (!ReferenceEquals(oldSelector, newSelector))
                    {
                        (oldSelector as IDisposable)?.Dispose();
                    }
                }
                catch (Exception ex)
                {
                    Main.Logger.Warning($"ClassListSortFix (controller list): {ex.Message}");
                }
            }
        }

        private static void ResolveConsoleItemMembers(Type itemType)
        {
            if (_consoleMembersResolved)
                return;

            _consoleMembersResolved = true;
            const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

            _consoleItemAvailableMember =
                (MemberInfo)itemType.GetProperty("IsAvailable", flags) ??
                itemType.GetField("IsAvailable", flags);

            foreach (var prop in itemType.GetProperties(flags))
            {
                if (prop.PropertyType == typeof(BlueprintCharacterClass) && prop.GetIndexParameters().Length == 0)
                {
                    _consoleItemClassMember = prop;
                    return;
                }
            }

            foreach (var field in itemType.GetFields(flags))
            {
                if (field.FieldType == typeof(BlueprintCharacterClass))
                {
                    _consoleItemClassMember = field;
                    return;
                }
            }
        }

        private static int CompareConsoleItems(object x, object y)
        {
            if (ReferenceEquals(x, y))
                return 0;
            if (x == null)
                return 1;
            if (y == null)
                return -1;

            bool xAvail = ReadMemberValue<bool>(x, _consoleItemAvailableMember);
            bool yAvail = ReadMemberValue<bool>(y, _consoleItemAvailableMember);

            int availCompare = yAvail.CompareTo(xAvail); // Available classes first
            if (availCompare != 0)
                return availCompare;

            var xClass = ReadMemberValue<BlueprintCharacterClass>(x, _consoleItemClassMember);
            var yClass = ReadMemberValue<BlueprintCharacterClass>(y, _consoleItemClassMember);
            return CompareClasses(xClass, yClass);
        }

        private static object GetMemberValue(object target, string name)
        {
            var type = target.GetType();
            var field = AccessTools.Field(type, name);
            if (field != null)
                return field.GetValue(target);

            var prop = AccessTools.Property(type, name);
            return prop?.GetValue(target, null);
        }

        private static T ReadMemberValue<T>(object target, MemberInfo member)
        {
            if (member is PropertyInfo prop && prop.GetValue(target, null) is T propVal)
                return propVal;

            if (member is FieldInfo field && field.GetValue(target) is T fieldVal)
                return fieldVal;

            return default;
        }
    }
}