using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Items.Weapons;

namespace StolenLandsFixes.Fixes.Diag
{
    internal static class DeityScanner
    {
        private const string DeitySelectionGuid = "59e7a76987fe3b547b9cce045f4db3e4";
        private static bool _hasScanned;

        public static void RunOnce(LibraryScriptableObject library)
        {
            if (_hasScanned || library == null)
                return;

            _hasScanned = true;

            try
            {
                var features = new Dictionary<string, BlueprintFeature>(StringComparer.OrdinalIgnoreCase);

                if (library.BlueprintsByAssetId.TryGetValue(DeitySelectionGuid, out var selObj) &&
                    selObj is BlueprintFeatureSelection selection)
                {
                    foreach (var f in selection.AllFeatures.OfType<BlueprintFeature>())
                        features[f.AssetGuid] = f;
                }

                foreach (var bp in library.GetAllBlueprints().OfType<BlueprintFeature>())
                {
                    if (HasDeityGroup(bp))
                        features[bp.AssetGuid] = bp;
                }

                Main.Log($"[DeityScanner] Found {features.Count} deity feature(s).");

                foreach (var feature in features.Values.OrderBy(f => f.name, StringComparer.OrdinalIgnoreCase))
                {
                    var profs = ExtractProficiencies(feature);
                    var prereqs = DescribePrerequisites(feature);
                    var desc = (feature.Description ?? string.Empty).Replace("\r", " ").Replace("\n", " ").Trim();
                    if (desc.Length > 140)
                        desc = desc.Substring(0, 140) + "...";

                    Main.Log(
                        $"[DeityScanner] {feature.name} ({feature.AssetGuid}) | " +
                        $"Profs=[{string.Join(", ", profs)}] | " +
                        $"Prereqs=[{string.Join("; ", prereqs)}] | " +
                        $"Desc=\"{desc}\"");
                }
            }
            catch (Exception ex)
            {
                Main.Log($"[DeityScanner] Error: {ex}");
            }
        }

        private static bool HasDeityGroup(BlueprintFeature feature)
        {
            var groupsProp = feature.GetType().GetProperty(
                "Groups",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            var groupsVal = groupsProp?.GetValue(feature, null) as IEnumerable;
            if (groupsVal == null)
                return false;

            foreach (var g in groupsVal)
            {
                if (string.Equals(g?.ToString(), "Deities", StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        private static List<string> ExtractProficiencies(BlueprintFeature feature)
        {
            var result = new List<string>();
            foreach (var comp in feature.ComponentsArray)
            {
                if (comp == null || comp.GetType().Name.IndexOf("Proficienc", StringComparison.OrdinalIgnoreCase) < 0)
                    continue;

                var weaponTypes = ExtractWeaponTypes(comp);
                if (weaponTypes.Count > 0)
                    result.Add($"{comp.GetType().Name}({string.Join("/", weaponTypes)})");
                else
                    result.Add(comp.GetType().Name);
            }
            return result;
        }

        private static List<string> ExtractWeaponTypes(object component)
        {
            var names = new List<string>();
            var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            foreach (var field in component.GetType().GetFields(flags))
            {
                var val = field.GetValue(component);
                if (val is BlueprintWeaponType wt)
                {
                    names.Add(wt.name);
                }
                else if (val is IEnumerable enumerable && !(val is string))
                {
                    foreach (var item in enumerable)
                    {
                        if (item is BlueprintWeaponType w)
                            names.Add(w.name);
                    }
                }
            }
            return names;
        }

        private static List<string> DescribePrerequisites(BlueprintFeature feature)
        {
            var list = new List<string>();
            foreach (var prereq in feature.GetComponents<Prerequisite>())
            {
                if (prereq is PrerequisiteAlignment align)
                    list.Add($"Align({align.Alignment})");
                else if (prereq is PrerequisiteFeature feat)
                    list.Add($"Feat({feat.Feature?.name}/{feat.Feature?.AssetGuid})");
                else
                    list.Add(prereq.GetType().Name);
            }
            return list;
        }
    }
}