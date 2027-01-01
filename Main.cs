using HarmonyLib;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items.Ecnchantments;
using StolenLandsFixes.Fixes.Classes;
using StolenLandsFixes.Fixes.Deities;
using StolenLandsFixes.Fixes.General;
using StolenLandsFixes.Fixes.Items;
using StolenLandsFixes.Fixes.Kingdom;
using StolenLandsFixes.Fixes.Spells;
using System;
using System.Reflection;
using UnityEngine;
using UnityModManagerNet;

namespace StolenLandsFixes
{
    public static class Main
    {
        public static bool Enabled { get; private set; }
        public static Settings Settings { get; private set; }
        public static UnityModManager.ModEntry.ModLogger Logger { get; private set; }

        private static Harmony _harmony;

        public static bool Load(UnityModManager.ModEntry modEntry)
        {
            Logger = modEntry.Logger;
            Settings = UnityModManager.ModSettings.Load<Settings>(modEntry);

            modEntry.OnToggle = OnToggle;
            modEntry.OnGUI = OnGUI;
            modEntry.OnSaveGUI = OnSaveGUI;

            try
            {
                _harmony = new Harmony(modEntry.Info.Id);
                _harmony.PatchAll(Assembly.GetExecutingAssembly());
                Log("Stolen Lands Fixes loaded successfully.");
            }
            catch (Exception ex)
            {
                Logger.Error($"Error while loading Harmony patches: {ex}");
                return false;
            }

            return true;
        }

        private static bool OnToggle(UnityModManager.ModEntry modEntry, bool value)
        {
            Enabled = value;
            return true;
        }
        private static GUIStyle _toggleStyle;

        private static bool DrawToggle(bool value, string label)
        {
            if (_toggleStyle == null)
            {
                var baseMargin = GUI.skin.toggle.margin;
                _toggleStyle = new GUIStyle(GUI.skin.toggle)
                {
                    clipping = TextClipping.Overflow,
                    margin = new RectOffset(
                        baseMargin.left,
                        baseMargin.right,
                        baseMargin.top,
                        baseMargin.bottom + 4
                    )
                };
            }

            return GUILayout.Toggle(value, label, _toggleStyle);
        }

        private struct ToggleEntry
        {
            public readonly string Label;
            public readonly Func<bool> Get;
            public readonly Action<bool> Set;

            public ToggleEntry(string label, Func<bool> get, Action<bool> set)
            {
                Label = label;
                Get = get;
                Set = set;
            }
        }

        private static ToggleEntry[] _restartFixToggles;
        private static ToggleEntry[] _immediateFixToggles;
        private static ToggleEntry[] _qolToggles;
        private static ToggleEntry[] _npcFixToggles;
        private static void EnsureToggleListsInitialized()
        {
            if (_restartFixToggles != null)
                return;

            _restartFixToggles = new[]
            {
                new ToggleEntry(
                    " Stalwart Defender (Internal Fortitude): grant Sickened/Nauseated immunity only during Defensive Stance",
                    () => Settings.FixStalwartDefenderInternalFortitude,
                    v => Settings.FixStalwartDefenderInternalFortitude = v
                ),
                new ToggleEntry(
                    " Bloodthirst: restrict equipment to Evil characters only",
                    () => Settings.FixBloodthirst,
                    v => Settings.FixBloodthirst = v
                ),
                new ToggleEntry(
                " Create Undead: add missing Summoning descriptor (base, Graveknight, Guardian Armor)",
                    () => Settings.FixCreateUndeadSummoningDescriptor,
                    v => Settings.FixCreateUndeadSummoningDescriptor = v
                ),
                new ToggleEntry(
                " Animate Dead: add missing Summoning descriptor (standard & Jaethal)",
                    () => Settings.FixAnimateDeadSummoningDescriptor,
                    v => Settings.FixAnimateDeadSummoningDescriptor = v
                ),
                new ToggleEntry(
                " Tactical Leader (Swift Tactician): fix duration formula to 3 + Inquisitor level / 2 rounds",
                    () => Settings.FixTacticalLeaderTacticianDuration,
                    v => Settings.FixTacticalLeaderTacticianDuration = v
                ),
                new ToggleEntry(
                " Immunity to Compulsions (Arcane V): allow compulsion effects cast by allies",
                    () => Settings.FixArcaneProtectionCompulsions,
                    v => Settings.FixArcaneProtectionCompulsions = v
                ),
                new ToggleEntry(
                " Magus (Spell Combat): ignore full-round spells and failed swift/free/move spells",
                    () => Settings.FixMagusSpellCombatActionType,
                    v => Settings.FixMagusSpellCombatActionType = v
                ),
                new ToggleEntry(
                " Magus (Spellstrike): do not grant a free extra attack when spellcasting fails",
                    () => Settings.FixMagusSpellstrikeOnFailedCast,
                    v => Settings.FixMagusSpellstrikeOnFailedCast = v
                ),
                new ToggleEntry(
                    " Armored Hulk (Armored Swiftness): prevent +5/+10 stacking and cap bonus at armor speed penalty",
                    () => Settings.FixArmoredHulkSwiftness,
                    v => Settings.FixArmoredHulkSwiftness = v
                ),
                new ToggleEntry(
                " Artifice Domain (Aura of Efficiency): fix DR scaling (1/- at lv 8, +1/- every 3 levels)",
                () => Settings.FixArtificeDomainAuraDR,
                v => Settings.FixArtificeDomainAuraDR = v
                ),
                new ToggleEntry(
                " Artifice Domain (Ecclesitheurge): grant Artifice domain spells when not chosen as primary or secondary domain",
                () => Settings.FixArtificeDomainEcclesitheurgeSpells,
                v => Settings.FixArtificeDomainEcclesitheurgeSpells = v
                ),
                new ToggleEntry(
                " Sun Domain (Nimbus of Light): calculate Blindness Fortitude DC from class level and Wisdom",
                () => Settings.FixSunDomainNimbusDC,
                v => Settings.FixSunDomainNimbusDC = v
            ),
                new ToggleEntry(
                " Darkness Domain (Moonfire): deal 1d10 damage per class level against lycanthropes",
                () => Settings.FixDarknessDomainMoonfireLycanthropes,
                v => Settings.FixDarknessDomainMoonfireLycanthropes = v
            ),
                new ToggleEntry(
                " Asmodeus: grant Heavy Mace & Light Mace proficiencies and fix favored weapon description",
                () => Settings.FixAsmodeusFavoredWeapon,
                v => Settings.FixAsmodeusFavoredWeapon = v
            ),
                new ToggleEntry(
                " Black Salt: fix on-hit ability score damage (replace broken BuffActionAddStatBonus)",
                () => Settings.FixBlackSaltAbilityDamage,
                v => Settings.FixBlackSaltAbilityDamage = v
            ),
                new ToggleEntry(
                " Divine Intervention: remove erroneous +5 Reach enchantment (TheDeceiverReach1)",
                () => Settings.FixDivineInterventionReach,
                v => Settings.FixDivineInterventionReach = v
            ),
                new ToggleEntry(
                " Daze: grant 1-minute immunity after a creature is dazed by the spell",
                () => Settings.FixDazeImmunity,
                v => Settings.FixDazeImmunity = v
            ),
                new ToggleEntry(
                " Stag Helmet: apply +1 attack bonus against flanked/flat-footed targets as Insight instead of untyped",
                () => Settings.FixStagHelmetInsightBonus,
                v => Settings.FixStagHelmetInsightBonus = v
            ),
                new ToggleEntry(
                " Groetus Fix: remove Harrim's prerequisite from Groetus to allow divine casters to select him as a deity",
                () => Settings.UnlockGroetusForDivineCasters,
                v => Settings.UnlockGroetusForDivineCasters = v
            ),
                new ToggleEntry(
                " Frozen Crescent: replace Furious enchantment with Frost enchantment (requires game restart)",
                () => Settings.EnableFrozenCrescentFix,
                v => Settings.EnableFrozenCrescentFix = v
                )

            };

            _immediateFixToggles = new[]
            {
                new ToggleEntry(
                    " Amethyst Ring: fix mistaken 'Garnet Ring' display name",
                    () => Settings.FixAmethystRingName,
                    v => Settings.FixAmethystRingName = v
                ),
                new ToggleEntry(
                    " Durance: rename mistaken 'Deterrence' weapon quality to 'Durance'",
                    () => Settings.FixDuranceEnchantmentName,
                    v => Settings.FixDuranceEnchantmentName = v
                ),
                new ToggleEntry(
                    " Lesser Bracers of Archery / Bracers of Archery / Ruby Phoenix: apply Competence type to bow attack bonus",
                    () => Settings.FixWeaponGroupAttackBonus,
                    v => Settings.FixWeaponGroupAttackBonus = v
                ),
                new ToggleEntry(
                    " Lesser Bracers of Archery / Bracers of Archery / Ruby Phoenix: mention longbow & shortbow proficiency in description",
                    () => Settings.FixBracersOfArcheryDescriptions,
                    v => Settings.FixBracersOfArcheryDescriptions = v
                ),
               new ToggleEntry(
                    " Stalwart Defender (Increased Damage Reduction): apply bonus DR only during Defensive Stance",
                    () => Settings.FixStalwartDefenderIncreasedDR,
                    v => Settings.FixStalwartDefenderIncreasedDR = v
                ),
               new ToggleEntry(
                " Charge: fix Target tooltip displaying '0 feet' instead of 'double your normal speed'",
                () => Settings.FixChargeTooltipRange,
                v => Settings.FixChargeTooltipRange = v
                ),
               
            };

            _qolToggles = new[]
            {
                new ToggleEntry(
                    " Class List: sort base and prestige classes alphabetically (PC & controller UI)",
                    () => Settings.SortClassListAlphabetically,
                    v => Settings.SortClassListAlphabetically = v
                 ),
                new ToggleEntry(
                    " Race List: sort playable races alphabetically (PC & controller UI)",
                    () => Settings.SortRaceListAlphabetically,
                    v => Settings.SortRaceListAlphabetically = v
                )
            };
            _npcFixToggles = new[]
{
            new ToggleEntry(
                " Stag Lord (Hurricane Bow AI): fix StagLordHurricaneBow casting Aspect of the Falcon instead of Hurricane Bow",
                () => Settings.FixStagLordHurricaneBowAI,
                v => Settings.FixStagLordHurricaneBowAI = v
            ),
            new ToggleEntry(
                " EXPERIMENTAL: Fallen Wizard / Slaver Boss (True Strike AI): fix BossSlaver_QuickenedTrueStrikeAIAction casting Clashing Rocks instead of True Strike",
                () => Settings.FixBossSlaverTrueStrikeAI,
                v => Settings.FixBossSlaverTrueStrikeAI = v
            ),
            new ToggleEntry(
                " EXPERIMENTAL: Tartuk (Blindness AI): fix TartukBlindnessAiAction casting Fireball instead of Quickened Blindness",
                () => Settings.FixTartukBlindnessAI,
                v => Settings.FixTartukBlindnessAI = v
            ),
            new ToggleEntry(
                "Ghostly Guard Casters (Waves of Exhaustion): restore dropped Sorcerer L7 spell in spellbook",
                () => Settings.FixGhostlyGuardCasterSpellbook,
                v => Settings.FixGhostlyGuardCasterSpellbook = v
),
            };

            Array.Sort(_qolToggles, (a, b) => string.Compare(a.Label, b.Label, StringComparison.OrdinalIgnoreCase));
            Array.Sort(_restartFixToggles, (a, b) => string.Compare(a.Label, b.Label, StringComparison.OrdinalIgnoreCase));
            Array.Sort(_immediateFixToggles, (a, b) => string.Compare(a.Label, b.Label, StringComparison.OrdinalIgnoreCase));
        }

        private static void DrawSortedToggles(ToggleEntry[] entries)
        {
            foreach (var entry in entries)
            {
                entry.Set(DrawToggle(entry.Get(), entry.Label));
            }
        }

        private static void OnGUI(UnityModManager.ModEntry modEntry)
        {
            EnsureToggleListsInitialized();

            GUILayout.Label("<b>Item, Class, Spell & Kingdom Fixes (game restart required)</b>");
            DrawSortedToggles(_restartFixToggles);

            GUILayout.Space(8);
            GUILayout.Label("<b>Item, Class & Spell Fixes (immediate effect, no game restart required)</b>");
            DrawSortedToggles(_immediateFixToggles);

            GUILayout.Space(8);
            GUILayout.Label("<b>Quality of Life</b>");
            DrawSortedToggles(_qolToggles);

            GUILayout.Space(8);
            GUILayout.Label("<b>NPCs & Bosses (game restart required)</b>");
            DrawSortedToggles(_npcFixToggles);

            GUILayout.Space(10);
            GUILayout.Label("<b>Debugging</b>");
            Settings.EnableDebugLogging = DrawToggle(
                Settings.EnableDebugLogging,
                " Enable verbose logging in the UMM console");
        }

        private static void OnSaveGUI(UnityModManager.ModEntry modEntry)
        {
            Settings.Save(modEntry);
        }

        public static void Log(string message)
        {
            if (Settings != null && Settings.EnableDebugLogging)
            {
                Logger?.Log(message);
            }
        }
    }

    /// <summary>
    /// Single entry point for all Blueprint fixes.
    /// Runs automatically once the game finishes loading its Blueprint library.
    /// </summary>
    [HarmonyPatch(typeof(LibraryScriptableObject), nameof(LibraryScriptableObject.LoadDictionary))]
    internal static class BlueprintsLoaderPatch
    {
        private static bool _initialized;

        private static void Postfix(LibraryScriptableObject __instance)
        {
            if (_initialized || !Main.Enabled)
                return;

            _initialized = true;

            // Apply Blueprint fixes
            Fixes.Items.BloodthirstFix.Apply(__instance);

            Fixes.Classes.StalwartDefenderFix.Apply(__instance);

            CreateUndeadFix.Apply(__instance);

            AnimateDeadFix.Apply(__instance);

            TacticalLeaderFix.Apply(__instance);

            ArcaneProtectionCompulsionsFix.Apply(__instance);

            ArtificeDomainFix.Apply(__instance);

            SunDomainFix.Apply(__instance);

            DarknessDomainFix.Apply(__instance);

            AsmodeusFix.Apply(__instance);

            BlackSaltFix.Apply(__instance);

            DivineInterventionFix.Apply(__instance);

            DazeFix.Apply(__instance);

            StagHelmetFix.Apply(__instance);

            Fixes.NPC.StagLordFix.Apply(__instance);

            Fixes.NPC.TartukFix.Apply(__instance);

            Fixes.NPC.BossSlaverFix.Apply(__instance);

            Fixes.NPC.GhostlyGuardCasterFix.Apply(__instance);

            GroetusDeityFix.Apply(__instance);

            Fixes.Items.FrozenCrescentFix.Apply(__instance);



        }

    }
}