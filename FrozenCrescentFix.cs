using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items.Weapons;

namespace StolenLandsFixes.Fixes.Items
{
    internal static class FrozenCrescentFix
    {
        private const string FrozenCrescentGuid = "368792eedcfcf747bacb15ee0e95a28";
        private const string FuriousGuid = "b606a3f5daa76cc40add055613970d2a";
        private const string FrostGuid = "421e54078b7719d40915ce0672511d0b";
        private const string FrozenCrescentEnchantmentGuid = "0cb5cc9dd2eb6f348a4c4139cc377614";

        private static bool _applied;

        public static void Apply(LibraryScriptableObject library)
        {
            if (_applied || library == null || Main.Settings == null || !Main.Settings.EnableFrozenCrescentFix)
                return;

            if (!library.BlueprintsByAssetId.TryGetValue(FrostGuid, out var frostObj) || frostObj == null)
            {
                Main.Log($"[FrozenCrescentFix] Skipped: Frost blueprint {FrostGuid} not found.");
                return;
            }

            var weapon = ResolveFrozenCrescentBlueprint(library);
            if (weapon == null)
            {
                Main.Log($"[FrozenCrescentFix] Skipped: FrozenCrescent weapon blueprint ({FrozenCrescentGuid}) not found.");
                return;
            }

            if (!TryGetEnchantmentList(weapon, out var listObj, out var elementType, out var setter))
            {
                Main.Log($"[FrozenCrescentFix] Skipped: unable to access enchantments on {weapon.name} ({weapon.AssetGuid}).");
                return;
            }

            var list = listObj.Cast<object>().ToList();
            var removed = 0;

            for (int i = list.Count - 1; i >= 0; i--)
            {
                if (string.Equals(GetAssetGuid(list[i]), FuriousGuid, StringComparison.OrdinalIgnoreCase))
                {
                    list.RemoveAt(i);
                    removed++;
                }
            }

            var hasFrost = list.Any(item => string.Equals(GetAssetGuid(item), FrostGuid, StringComparison.OrdinalIgnoreCase));
            var addedFrost = false;
            if (!hasFrost)
            {
                list.Add(frostObj);
                addedFrost = true;
            }

            if (removed == 0 && !addedFrost)
            {
                _applied = true;
                return;
            }

            var typedArray = Array.CreateInstance(elementType, list.Count);
            for (int i = 0; i < list.Count; i++)
                typedArray.SetValue(list[i], i);

            setter(typedArray);
            _applied = true;

            var hasSpecial = list.Any(item =>
                string.Equals(GetAssetGuid(item), FrozenCrescentEnchantmentGuid, StringComparison.OrdinalIgnoreCase));

            Main.Log(
                $"[FrozenCrescentFix] {weapon.name} ({weapon.AssetGuid}): " +
                $"removed Furious x{removed}, Frost added={addedFrost}, kept FrozenCrescentEnchantment={hasSpecial}.");
        }

        private static BlueprintItemWeapon ResolveFrozenCrescentBlueprint(LibraryScriptableObject library)
        {
            if (library.BlueprintsByAssetId.TryGetValue(FrozenCrescentGuid, out var directObj) &&
                directObj is BlueprintItemWeapon directWeapon)
            {
                return directWeapon;
            }

            var weapons = library.GetAllBlueprints().OfType<BlueprintItemWeapon>().ToList();

            var bySpecialOrFurious = weapons.FirstOrDefault(w =>
            {
                if (!TryGetEnchantmentList(w, out var enchList, out _, out _))
                    return false;

                var guids = enchList.Cast<object>().Select(GetAssetGuid).Where(g => !string.IsNullOrEmpty(g)).ToList();
                var hasSpecial = guids.Any(g => string.Equals(g, FrozenCrescentEnchantmentGuid, StringComparison.OrdinalIgnoreCase));
                var hasFurious = guids.Any(g => string.Equals(g, FuriousGuid, StringComparison.OrdinalIgnoreCase));
                return hasSpecial || (hasFurious && w.name.IndexOf("Frozen", StringComparison.OrdinalIgnoreCase) >= 0);
            });

            return bySpecialOrFurious ?? weapons.FirstOrDefault(w =>
                string.Equals(w.name, "FrozenCrescent", StringComparison.OrdinalIgnoreCase) ||
                w.name.IndexOf("FrozenCrescent", StringComparison.OrdinalIgnoreCase) >= 0);
        }

        private static bool TryGetEnchantmentList(
            object weapon,
            out IEnumerable enchantments,
            out Type elementType,
            out Action<Array> setter)
        {
            enchantments = null;
            elementType = typeof(object);
            setter = null;

            var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var type = weapon.GetType();

            var prop = type.GetProperty("Enchantments", flags);
            if (prop != null && prop.CanRead && prop.CanWrite && prop.GetValue(weapon, null) is IEnumerable propEnum)
            {
                enchantments = propEnum;
                elementType = prop.PropertyType.IsArray ? prop.PropertyType.GetElementType() ?? typeof(object) : typeof(object);
                setter = arr => prop.SetValue(weapon, arr, null);
                return true;
            }

            var mField = type.GetField("m_Enchantments", flags);
            if (mField != null && mField.GetValue(weapon) is IEnumerable mEnum)
            {
                enchantments = mEnum;
                elementType = mField.FieldType.IsArray ? mField.FieldType.GetElementType() ?? typeof(object) : typeof(object);
                setter = arr => mField.SetValue(weapon, arr);
                return true;
            }

            var field = type.GetField("Enchantments", flags);
            if (field != null && field.GetValue(weapon) is IEnumerable fEnum)
            {
                enchantments = fEnum;
                elementType = field.FieldType.IsArray ? field.FieldType.GetElementType() ?? typeof(object) : typeof(object);
                setter = arr => field.SetValue(weapon, arr);
                return true;
            }

            return false;
        }

        private static string GetAssetGuid(object obj)
        {
            if (obj == null)
                return null;

            var prop = obj.GetType().GetProperty(
                "AssetGuid",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            return prop?.GetValue(obj, null)?.ToString();
        }
    }
}