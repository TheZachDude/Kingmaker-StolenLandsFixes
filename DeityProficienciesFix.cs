using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Enums;
using Kingmaker.UnitLogic.FactLogic;

namespace StolenLandsFixes.Fixes.Deities
{
    internal static class DeityProficienciesFix
    {
        private sealed class DeityProfRule
        {
            public string FeatureGuid { get; set; }
            public WeaponCategory[] WeaponCategories { get; set; }
            public string DescriptionNote { get; set; }
        }

        // Remplis uniquement avec les GUIDs confirmés par [DeityScanner] dans output_log.txt.
        private static readonly List<DeityProfRule> Rules = new List<DeityProfRule>();

        public static void Apply(LibraryScriptableObject library)
        {
            if (library == null || Main.Settings == null || !Main.Settings.FixDeityProficiencies)
                return;

            foreach (var rule in Rules)
            {
                if (!library.BlueprintsByAssetId.TryGetValue(rule.FeatureGuid, out var bpObj) ||
                    !(bpObj is BlueprintFeature feature))
                {
                    Main.Log($"[DeityProficienciesFix] Skip missing feature {rule.FeatureGuid}.");
                    continue;
                }

                var added = new List<WeaponCategory>();
                foreach (var category in rule.WeaponCategories ?? Array.Empty<WeaponCategory>())
                {
                    var alreadyPresent = feature.GetComponents<AddProficiencies>()
                        .Any(c => c.WeaponProficiencies != null && c.WeaponProficiencies.Contains(category));

                    if (!alreadyPresent)
                        added.Add(category);
                }

                if (added.Count == 0)
                    continue;

                var beforeCount = feature.ComponentsArray.Length;
                var addProf = new AddProficiencies
                {
                    WeaponProficiencies = added.ToArray()
                };

                var components = feature.ComponentsArray.ToList();
                components.Add(addProf);
                feature.ComponentsArray = components.ToArray();

                Main.Log(
                    $"[DeityProficienciesFix] {feature.name} ({feature.AssetGuid}): " +
                    $"components {beforeCount} -> {feature.ComponentsArray.Length}, " +
                    $"added=[{string.Join(", ", added.Select(w => w.ToString()))}]" +
                    (string.IsNullOrWhiteSpace(rule.DescriptionNote) ? string.Empty : $" | note={rule.DescriptionNote}"));
            }
        }
    }
}