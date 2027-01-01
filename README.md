# Kingmaker-StolenLandsFixes

A standalone, modular bug-fix hub for **Pathfinder: Kingmaker (v2.1.7b)** built with Unity Mod Manager and Harmony.

**Stolen Lands Fixes** is designed to complement existing community bug-fix mods (such as *Kingmaker Bugfixes*) by addressing remaining mechanical bugs, item issues, and misleading descriptions in `v2.1.7b`—with zero external mod dependencies and individual in-game toggles for every fix.

---

## My objectives and other remarks

* **Standalone:** Zero external mod dependencies (only requires Unity Mod Manager).
* **Modular & Configurable:** Every fix can be toggled individually in the Unity Mod Manager menu (`Ctrl + F10`). Some fixes require a restart to activate or deactivate. I've documented those in this repository.
* **Minimal Footprint:** Patches target specific blueprints or methods rather than overhauling unrelated systems, keeping compatibility high with other mods.
* **Kingmaker Bugfixes and this mod:** My mod is meant to complement *Kingmaker Bugfixes*. It is not a requirement, but it fixes bugs I didn't fix and that I don't intend to integrate in my mod.

---

## Requirements & Installation

### Requirements
* *Pathfinder: Kingmaker* `v2.1.7b`
* [Unity Mod Manager](https://www.nexusmods.com/site/mods/21) (tested on `v0.34.2`)

### Installation
1. Download the latest release archive (`.zip`).
2. Open **Unity Mod Manager**, select *Pathfinder: Kingmaker*, and drag and drop the `.zip` archive into the **Mods** tab.
3. Launch the game and press `Ctrl + F10` to configure individual fixes.

*(Blueprint-level fixes require a game restart after toggling; runtime Harmony fixes take effect immediately.)*

---
## Changelog
 
* Version 1.1.0 **NPCs & Bosses update:**
  * Added `BossSlaverFix` for `BossSlaver_QuickenedTrueStrikeAIAction` (*Clashing Rocks* -> *True Strike*).
  * Refactored `TartukFix` onto the shared `SpellbookKnownSpellPatch` (`DemandSpellbook`) postfix while preserving *Mirror Image*.
  * Added `GhostlyGuardCasterFix` to restore *Waves of Exhaustion* (Sorcerer L7) across all three `GhostlyGuardCaster` variants.
  * Confirmed *Stag Lord* (*Hurricane Bow*) and *Tartuk* (*Blindness* quickened, up to twice per combat) behavior in-game.
  * *Frozen Crescent Fix (`FrozenCrescentFix`)**: Replaces the incorrect **Furious** (`b606a3f5daa76cc40add055613970d2a`) enchantment on **Frozen Crescent** (`368792eedcfcf747bacb15ee0e95a28`) with **Frost** (`421e54078b7719d40915ce0672511d0b`) while preserving `FrozenCrescentEnchantment` (`0cb5cc9dd2eb6f348a4c4139cc377614`) and `Enhancement3`. Configurable via `EnableFrozenCrescentFix` (opt-out toggle in UMM settings).
  * **Groetus Deity Fix (`GroetusDeityFix`)**: Removes the `HarrimFeatureGroetus` prerequisite from `GroetusFeature` so divine casters can select Groetus without Harrim.


---
## Registry of Fixes

### Amethyst Ring — Mistaken "Garnet Ring" Display Name (Disabled by default)
* *Active immediately*
* **Affected Item & Blueprint:**
  * *Amethyst Ring* — `AmethystEncrustedRing` (`3cfeae23012c8b9488b5b36d51ee4a8d`)
* **Vanilla Bug (`2.1.7b`):** `AmethystEncrustedRing` mistakenly displays as `"Garnet Ring"` in-game instead of `"Amethyst Ring"`.
* **Fix:** Adds a Harmony Getter Postfix on `BlueprintItem.Name` to return `"Amethyst Ring"` for this blueprint when enabled. I didn't realize the fix was already provided in *Kingmaker Bugfixes*. I kept it here in case someone didn't use that mod and it was good practice for me.
---
### Animate Dead — Missing `Summoning` Spell Descriptor
* *Restart required*
* **Affected Blueprints:**
  * *Animate Dead* — `AnimateDead` (`4b76d32feb089ad4499c3a1ce8e1ac27`)
  * *Animate Dead (Jaethal)* — `UndeadSummonAnimate` (`4c1556984f24e5c4282c6fcda832b7b2`)
* **Vanilla Bug (`2.1.7b`):** Both playable versions of *Animate Dead* only carry the `Evil` descriptor on their `SpellDescriptorComponent` and omit `Summoning`, preventing summon-enhancing items and effects (such as the *Ring of Enhanced Summons*) from applying to the raised undead.
* **Fix:** Adds `SpellDescriptor.Summoning` to the existing `SpellDescriptorComponent` on both blueprints at load time (`Evil` -> `Summoning, Evil`). No custom GUIDs are added (save-safe).
---
### Archery Bracers — Competence Bonus Type on Bow Attack Rolls
* *Active immediately*
* **Affected Items & Blueprints:**
  * *Lesser Bracers of Archery* — `ArcheryBonusesLesser` (`1440703181bc6e54487b4673e73af34e`)
  * *Bracers of Archery* — `ArcheryBonuses` (`136adc54467964446b2e790c1698d93a`)
  * *Bracers of the Ruby Phoenix Champion* — `RubyPhoenixFeature` (`f614ae47f0d385445ac647c6ba6e2d26`)
* **Vanilla Bug (`2.1.7b`):** Although these blueprints properly declare `Descriptor = Competence` on their `WeaponGroupAttackBonus` component, Owlcat's `WeaponGroupAttackBonus.OnEventAboutToTrigger` method ignores `this.Descriptor` and calls the untyped `evt.AddBonus(...)`. As a result, the bow attack bonus is treated as `[Other]` and illegally stacks with other `Competence` bonuses (such as Bard's *Inspire Courage*), while the damage bonus (`WeaponGroupDamageBonus`) correctly respects `Competence`.
* **Fix:**
  * Intercepts `WeaponGroupAttackBonus.OnEventAboutToTrigger` via a Harmony Prefix **only** when `Descriptor != ModifierDescriptor.None` (leaving untyped features such as Fighter's *Weapon Training* completely untouched).
  * Applies the attack bonus as a typed temporary modifier on `evt.Initiator.Stats.AdditionalAttackBonus`, allowing the engine's native stacking rules to suppress lower `Competence` bonuses automatically.
  * Tracks pending typed modifiers per rule instance via a `ConditionalWeakTable` and pairs Prefix/Finalizer patches on both overloads of `StatModifiersBreakdown.AddAttackRule` so the `[Competence]` bonus and item name display accurately in both the inventory tooltip and the combat log without leaking modifiers.
---
### Archery Bracers — Explicit Bow Proficiency in Item Descriptions
* *Active immediately*
* **Affected Items & Blueprints:**
  * *Lesser Bracers of Archery* — `BracersOfArcheryLesser` (`01d51ff5f3db2164b88aaa662a9b0f2e`)
  * *Bracers of Archery* — `BracersOfArchery` (`0e7a0b96f67660c4ca74786c187a02d2`)
  * *Bracers of the Ruby Phoenix Champion* — `RubyPhoenixItem` (`34682af5f1b1a814bb174077dc3b4ee2`)
* **Vanilla Issue (`2.1.7b`):** All three bracers grant proficiency with longbows and shortbows while equipped, but none of their in-game descriptions mention it.
* **Fix:** Adds a Harmony Getter Postfix on `BlueprintItem.Description` that appends *"They also grant proficiency with longbows and shortbows."* for these three GUIDs when enabled.
---
### Armored Hulk (Armored Swiftness & Improved Armored Swiftness) — Improper +15 Stacking and Missing Speed Cap
* *Restart required*
* **Affected Blueprints / Methods:** `ArmoredHulkArmoredSwiftness` (`f95f4f3a10917114c82bcbebc4d0fd36`), `ArmoredHulkImprovedArmoredSwiftness` (`0db9a2b013e8fc6409611c2a16ae56bc`), `SpeedBonusInArmorCategory.CheckArmor`, `ItemEntityArmor.RecalculateStats`
* **Vanilla Bug (`2.1.7b`):** `ArmoredHulkArchetype` grants `ArmoredHulkArmoredSwiftness` (`+5` speed in medium/heavy armor) at level 2 and `ArmoredHulkImprovedArmoredSwiftness` (`+10` speed in medium/heavy armor) at level 5 without removing the level 2 feature. Because both components use `ModifierDescriptor.None`, they stack into a `+15` speed bonus at level 5+, allowing a 30 ft character in medium or heavy armor (`-10` penalty) to move at 35 ft — faster than while unarmored. Furthermore, neither component enforces the tabletop/description cap (*"to a maximum of her speed"*), so characters immune to armor speed penalties (Dwarves with *Slow and Steady*, multiclassed Fighters with *Armor Training*) or Small races (`-5` penalty) gain excess speed above their base speed.
* **Fix:** Patches `SpeedBonusInArmorCategory` exclusively for Armored Hulk's two swiftness features so `Armored Swiftness` is suppressed while `Improved Armored Swiftness` is active, and caps the applied speed bonus to the unit's actual armor speed penalty (`0` when immune via *Slow and Steady* or *Armor Training*, `5` when racial speed is below 30, `10` otherwise), automatically refreshing on `ItemEntityArmor.RecalculateStats`.
---
### Artifice Domain (Aura of Efficiency: Damage Resistance) — Incorrect DR Scaling
* *Restart required*
* **Affected Blueprint:** `ArtificeDomainGreaterEffect` (`9d4a139cb5605fa409b1be3ad6e87ba9`)
* **Vanilla Bug (`2.1.7b`):** While `ArtificeDomainBaseAura` defines the intended `ContextRankConfig` (`DelayedStartPlusDivStep`, `m_StartLevel = 8`, `m_StepLevel = 3`), the applied buff `ArtificeDomainGreaterEffect` — where `AddDamageResistancePhysical` actually reads its rank — uses `DivStep` (`m_StartLevel = 0`, `m_StepLevel = 3`). As a result, allies receive `Level / 3` DR (DR `2/—` at level 8, `3/—` at level 9, up to `6/—` at level 18) instead of the documented progression (`1/—` at level 8, `+1/—` every 3 levels beyond 8th: `1/2/3/4/5` at levels `8/11/14/17/20`).
* **Fix:** Updates `ArtificeDomainGreaterEffect`'s `ContextRankConfig` to `DelayedStartPlusDivStep` (`m_StartLevel = 8`, `m_StepLevel = 3`, `m_UseMin = true`, `m_Min = 1`).
---
### Artifice Domain (Ecclesitheurge) — Missing Domain Spells When Not Primary/Secondary
* *Restart required*
* **Affected Blueprint:** `ArtificeDomainAllowed` (`9656b1c7214180f4b9a6ab56f83b92fb`)
* **Vanilla Bug (`2.1.7b`):** Out of all 33 `*DomainAllowed` blueprints in the game, 32 include an `AddSpecialSpellListForArchetype` component granting their domain spell list to `EcclesitheurgeArchetype`. `ArtificeDomainAllowed` is the only one missing this component, preventing Ecclesitheurges whose deity grants the Artifice Domain from preparing its spells unless they select Artifice as their primary or secondary domain.
* **Fix:** Adds `AddSpecialSpellListForArchetype` (`CharacterClass = ClericClass`, `SpellList = ArtificeDomainSpellList`, `Archetype = EcclesitheurgeArchetype`) to `ArtificeDomainAllowed`.
---
### Asmodeus — Missing Favored Weapon Proficiency & Ambiguous Description
* *Restart required*
* **Affected Blueprint:** `AsmodeusFeature` (`a3a5ccc9c670e6f4ca4a686d23b89900`)
* **Vanilla Bug (`2.1.7b`):** `AsmodeusFeature` has no weapon proficiency component (unlike other deities such as `ToragFeature`), leaving Ecclesitheurges who worship Asmodeus (and lack Simple Weapon Proficiency) without proficiency in their deity's favored weapon. Additionally, its description lists `"Favored Weapon: Mace"`, even though *Pathfinder: Kingmaker* only has `Light Mace` and `Heavy Mace` weapon categories.
* **Fix:** Adds `AddProficiencies` (`WeaponCategory.HeavyMace`, `WeaponCategory.LightMace`) directly to `AsmodeusFeature` and updates its localized description text from `"Favored Weapon: Mace"` to `"Favored Weapon: Heavy Mace, Light Mace"`.
---
### Black Salt — Broken On-Hit Ability Score Damage
* *Restart required*
* **Affected Blueprint:** `BlackSaltEnchantment` (`d686790990d66394b937f0a1ad536682`) on `BlackSaltItem` (`0719364187329ce43abff3c214587df7`)
* **Vanilla Bug (`2.1.7b`):** `BlackSaltEnchantment`'s `AddInitiatorAttackRollTrigger` uses `BuffActionAddStatBonus` inside all 6 `ContextActionRandomize` branches. Because `BuffActionAddStatBonus` only functions inside a buff context, the weapon's on-hit ability score damage never triggers. Additionally, the `N = 8` fallback `ContextConditionStatValue` in the Dexterity branch has `Stat = StatType.Unknown` instead of `StatType.Dexterity`.
* **Fix:** Replaces `BuffActionAddStatBonus` with `ContextActionDealDamage` (`AbilityDamage`, `Drain = false`, dealing 2 damage if the rolled ability is `>= 9` or 1 damage if `== 8`, never reducing any score below 7) across all 6 ability score branches, and fixes the Dexterity `N = 8` condition to check `StatType.Dexterity`.
---
### Bloodthirst — Evil Alignment Restriction
* *Restart required*
* **Affected Item:** *Bloodthirst* (`BlueprintItemWeapon`)
* **Vanilla Bug (`2.1.7b`):** The item's `EquipmentRestrictionAlignment` component is configured as `Alignment = Good, Not = True`, which blocks Good characters but allows Neutral characters to equip a weapon meant for Evil characters only.
* **Fix:** Patches the item's `EquipmentRestrictionAlignment` component during `LibraryScriptableObject.LoadDictionary` to set `Alignment = Evil` and `Not = False`, restricting the weapon strictly to Evil characters.
---
### Charge — Target Field Displays "0 feet" Instead of Double Normal Speed
* *Active immediately*
* **Affected Method / Blueprint:** `BlueprintAbility.GetTarget()` — affects `ChargeAbility` (`c78506dd0e14f7c45a599990e4e65038`) and any other `AbilityRange.DoubleMove` ability
* **Vanilla Bug (`2.1.7b`):** `ChargeAbility` uses `Range = AbilityRange.DoubleMove` with `CustomRange = 0 ft.`. Because `LocalizedTexts.Instance.AbilityTargetRanges` has no entry for `AbilityRange.DoubleMove`, `BlueprintAbility.GetTarget()` falls back to the `WithinCustomRange` branch using `GetRange(false)`, which evaluates to `0 feet` without a caster context (`"One enemy creature within 0 feet."`).
* **Fix:** Adds a Harmony postfix on `BlueprintAbility.GetTarget()` that replaces the fallback `WithinCustomRange` text (`"within 0 feet"`) with `"within double your normal speed"` whenever `Range == AbilityRange.DoubleMove`.
---
### Create Undead — Missing `Summoning` Spell Descriptor
* *Restart required*
* **Affected Blueprints:**
  * *Create Undead* — `CreateUndeadBase` (`76a11b460be25e44ca85904d6806e5a3`)
  * *Create Undead (Graveknight)* — `CreateUndeadGraveknight` (`9b75cb3bd3108a24c81329a3734f2248`)
  * *Create Undead (Guardian Armor)* — `CreateUndeadLivingArmor` (`43a1ea314c59c4a4eb2c193a1e17b805`)
* **Vanilla Bug (`2.1.7b`):** The base *Create Undead* spell and both of its variants only carry the `Evil` descriptor and omit `Summoning`, preventing summon-enhancing items and effects (such as the *Ring of Enhanced Summons*) from applying to the summoned undead.
* **Fix:** Adds `SpellDescriptor.Summoning` to the existing `SpellDescriptorComponent` on the base spell and both variants at load time (`Evil` -> `Summoning, Evil`). No custom GUIDs are added (save-safe).
---
### Darkness Domain (Moonfire) — Missing Bonus Damage Against Lycanthropes
* *Restart required*
* **Affected Blueprint:** `DarknessDomainGreaterAbility` (`31acd268039966940872c916782ae018`)
* **Vanilla Bug (`2.1.7b`):** `DarknessDomainGreaterAbility`'s `AbilityEffectRunAction` only contains a single `ContextActionDealDamage` dealing `1d8` per 2 class levels to all targets, without checking whether the target is a lycanthrope. As a result, the documented `1d10` per class level damage against lycanthropes is never applied.
* **Fix:** Wraps the damage action in a `Conditional` checking `ContextConditionHasFact` for `LycanthropeType` (`9a122a03b2548d94ba90546083d999c0`), dealing `1d10` per class level (using the existing `Default` `ClassLevel` rank) to lycanthropes and keeping the standard `1d8` per 2 class levels for all other targets.
---
### Daze — Missing 1-Minute Immunity
* *Restart required*
* **Affected Blueprint:** `Daze` (`55f14bc84d7c85446b07a1b5dd6b2b4c`)
* **Vanilla Bug (`2.1.7b`):** `Daze`'s `AbilityEffectRunAction` applies `DazeBuff` (`9934fedff1b14994ea90205d189c8759`) for 1 round on a failed Will save, but never grants or checks the 1-minute immunity stated in its description ("After a creature has been dazed by this spell, it is immune to the effects of this spell for 1 minute"), allowing targets to be chain-dazed indefinitely.
* **Fix:** Registers a dedicated `StolenLandsFixes_DazeImmunityBuff` (`a7f3c81e4b2d49a18e5c6f0d12349b71`) applied for 1 minute (`IsNotDispelable = true`) alongside `DazeBuff` on a failed save, adds an inverted `AbilityTargetHasFact` check to prevent targeting immune creatures, and wraps the `AbilityEffectRunAction` in a `ContextConditionHasBuff` (`Not = true`) guard against simultaneous casts in the same round.
---
### Divine Intervention — Erroneous Increased Reach
* *Restart required*
* **Affected Blueprint:** `DivineInterventionScimitarItem` (`8df12b4e95fee2846a4c78b1bb2faa50`)
* **Vanilla Bug (`2.1.7b`):** `DivineInterventionScimitarItem` (+4 holy flaming scimitar) erroneously includes the `TheDeceiverReach1` (`ba74409f08836e34fbdc1c29e44478c9`) enchantment belonging to another item, which grants an unintended `+5` enhancement bonus to `Reach` via `AddStatBonusEquipment`.
* **Fix:** Removes `TheDeceiverReach1` (`ba74409f08836e34fbdc1c29e44478c9`) from `DivineInterventionScimitarItem`'s `m_Enchantments` array, restoring standard scimitar reach.
---
### Durance — Mistaken "Deterrence" Weapon Quality Name
* *Active immediately*
* **Affected Item & Blueprints:**
  * *Durance* — `DuranceItem` (`971abbdca2a6d4b4e8aad10a076509e5`)
  * `DuranceEnchantment` (`8e2cc3e249d794b4aa5428437f20556d`)
  * `DuranceFeature` (`f2e4e8803d5219745b56f3922b4d7b17`)
* **Vanilla Bug (`2.1.7b`):** `DuranceEnchantment` mistakenly uses the display name `Deterrence` in the weapon's *Qualities* section, even though its actual effect (`DuranceFeature`) grants immunity to the *Shaken* and *Sickened* conditions rather than the *Deterrence* weapon trait.
* **Fix:** Adds a Harmony Getter Postfix on `BlueprintItemEnchantment.Name` to rename `DuranceEnchantment` from `"Deterrence"` to `"Durance"` when enabled.
---
### Fallen Wizard / Slaver Boss - True Strike AI
* *Restart required*
* **Affected Blueprints:** `BossSlaver_QuickenedTrueStrikeAIAction` (`e97eec72d3a71dc4bbdbb09439af6b3b`)
* **Vanilla Bug (`2.1.7b`):** Quickened AI action pointed to *Clashing Rocks* instead of *True Strike*.
* **Fix:** Points the quickened action to *True Strike* (`2c38da66e5a599347ac95b3294acbe00`
---
### Frozen Crescent Fix
* *Restart required*
* **Vanilla Bug (`2.1.7b`):** The weapon as the furious trait insteand of the cold trait.
* **Fix:** Frozen Crescent now properly uses the 'Cold' trait instead of the 'Furious' one.
---
### Ghostly Guard Casters - Wave of Exhaustion
* *Restart required*
* **Affected Blueprints:** `CR13_GhostlyGuardCaster` (`62c5a582846f17744b2a6cdffbf4731f`), `AcidThemeMiniboss_GhostlyGuardCaster` (`5a17f0d033fa5e94bb9a1eb623de187c`), `NegativeThemeMiniboss_GhostlyGuardCaster` (`5cd5b6dd8b9f5cc40a3ce90b646657f3`)
* ** Vanilla Bug (`2.1.7b`):** Sorcerer L7 `SelectSpells` overflow (2/1) dropped *Waves of Exhaustion* even though their AI references it.
* **Fix:** Restores *Waves of Exhaustion* (Sorcerer L7) via the shared `DemandSpellbook` postfix alongside *Plague Storm*.
---
### Groetus Fix for PC Clerics and Inquisitors
* *Restart Required*
* **Vanilla Bug (`2.1.7b`):** In vanilla, the player cannot create a character with Groetus as a deity. It is unique to Harrim.
* **Fixes:** Removes the `HarrimFeatureGroetus` prerequisite from `GroetusFeature` so divine casters can select Groetus without Harrim.
---
### Immunity to Compulsions (Arcane Rank V) — Blocks Allied Compulsion Effects
* *Restart required*
* **Affected Blueprint:** *Immunity to Compulsions* — `ArcRank5-ImmunitytoCompulsions` (`868a0ad22d7fa4d4480deb50a9dca681`, applied via `ArcRank5-ImmunitytoCompulsionsKingdomBuff` / `4d50c92e5d6dc1849a853c8b32b95cca`)
* **Vanilla Bug (`2.1.7b`):** The party-wide buff granted by the Arcane Rank V kingdom project applies `BuffDescriptorImmunity` and `SpellImmunityToSpellDescriptor` for `SpellDescriptor.Compulsion` with no caster filter (`IgnoreFeature = null`, `CasterIgnoreImmunityFact = null`). While fighting in claimed regions, this inadvertently makes party members immune to beneficial allied compulsion spells (such as *Blessing of Luck and Resolve*, *Heroism*, *Good Hope*, and *Rage*).
* **Fix:** Assigns `ArcRank5-ImmunitytoCompulsions` as `IgnoreFeature` on `BuffDescriptorImmunity` and `CasterIgnoreImmunityFact` on `SpellImmunityToSpellDescriptor` at load time, paired with targeted Harmony patches on `BuffDescriptorImmunity.OnEventAboutToTrigger` and `UnitPartSpellResistance.SpellImmunity.CanApply` so all compulsion effects cast by allies (including allied summons and NPCs without the kingdom buff) bypass this specific immunity while enemy compulsions remain blocked. No custom GUIDs are added (save-safe).
---
### Magus (Spell Combat) — Full-Round Spells and Failed Non-Standard Spells Trigger Spell Combat
* *Active immediately*
* **Affected Methods:** `Kingmaker.Controllers.MagusController.HandleUnitCommandDidAct`, `Kingmaker.Controllers.MagusController.HandleUnitCommandDidEnd`
* **Vanilla Bug (`2.1.7b`):** Spell Combat is supposed to work only with Magus spells that have a casting time of 1 standard action. However, `HandleUnitCommandDidAct` checks only `unitUseAbility.Type == UnitCommand.CommandType.Standard` without checking `!unitUseAbility.Spell.RequireFullRoundAction`, allowing full-round spells (such as spontaneous metamagic spells cast by an Eldritch Scion) to open a Spell Combat window. In addition, `HandleUnitCommandDidEnd` updates `LastCastedMagusSpellTime` and `LastSpellCombatOpportunityTime` on `ResultType.Fail` without checking the action type at all, so failed Swift (e.g., *Quickened*), Free, Move, or Full-Round spells falsely trigger Spell Combat and apply the `-2` attack penalty (`MagusSpellCombatBuff`) to the next attack.
* **Fix:** Restores `UnitPartMagus.LastSpellCombatOpportunityTime` in `HandleUnitCommandDidAct` when `RequireFullRoundAction` is true (blocking Spell Combat while keeping Spellstrike delivery intact), and skips `HandleUnitCommandDidEnd` for failed `UnitUseAbility` commands that are non-Standard or Full-Round.
---
### Magus (Spellstrike) — Free Extra Weapon Attack Granted on Failed Touch Spells
* *Active immediately*
* **Affected Methods:** `Kingmaker.Controllers.MagusController.HandleUnitCommandDidAct` (invoked by `UnitCommand.Tick`)
* **Vanilla Bug (`2.1.7b`):** `UnitCommand.Tick` unconditionally raises `IUnitCommandActHandler.HandleUnitCommandDidAct` immediately after `OnAction()`, even when `OnAction()` returns `UnitCommand.ResultType.Fail` (such as Arcane Spell Failure, a failed concentration check, or a failed Use Magic Device check with Wand Wielder). Because `MagusController.HandleUnitCommandDidAct` never checks `command.Result`, failing to cast a standard-action touch spell (`StickyTouch`) with Spellstrike active still applies `MagusSpellStrikeBuff`, granting a free extra weapon attack at highest BAB with no spell charge held.
* **Fix:** Patches `MagusController.HandleUnitCommandDidAct` to remove `MagusSpellStrikeBuff` if it was newly applied by a `UnitUseAbility` command whose `Result` is `UnitCommand.ResultType.Fail`.
---
### Shared Spellbook Postfix
* ** `SpellbookKnownSpellPatch` hooks `UnitDescriptor.DemandSpellbook(BlueprintCharacterClass)` once so `TartukFix` and `GhostlyGuardCasterFix` can register known spells without duplicate Harmony patches.
---
### Stag Helmet — Untyped Attack Bonus Instead of Insight
* *Restart required*
* **Affected Blueprint:** `StagHelmetFeature` (`32c73d4df6c4f4746a748bc1f140d629`)
* **Vanilla Bug (`2.1.7b`):** `StagHelmetItem` (`7437f12e61554634595e36fdbf804bbc`) grants `StagHelmetFeature`, which uses `FlankedAttackBonus` (`evt.AddBonus(...)` with no `ModifierDescriptor`). As a result, its `+1` attack bonus against flanked and flat-footed targets is applied as untyped (`Other`) instead of `Insight`, allowing it to stack with other Insight attack bonuses.
* **Fix:** Replaces `FlankedAttackBonus` on `StagHelmetFeature` with a dedicated `StagHelmetInsightAttackBonus` (`RuleInitiatorLogicComponent<RuleAttackRoll>`) that applies a temporary `ModifierDescriptor.Insight` modifier to `AdditionalAttackBonus` via `evt.AddTemporaryModifier`, and copies `StagHelmetItem`'s localized display name onto `StagHelmetFeature` so the combat log clearly displays `Insight: +1 [Stag Helmet]`.
---
### Stag Lord - Hurricane Bow AI
* *Restart required*
* **Affected Blueprint:** `StagLordHurricaneBow` (`ed2098fe80a3f0b4e8e73ed193e28c00`)
* **Vanilla Bug (`2.1.7b`):** Action-ability mismatch where the AI action pointed to *Aspect of the Falcon* instead of *Hurricane Bow*.
* **Fix:**: Restores *Hurricane Bow* targeting on the boss AI action.
---
### Stalwart Defender (Increased Damage Reduction) — Active Outside Defensive Stance
* *Active immediately*
* **Affected Class & Blueprints:**
  * *Increased Damage Reduction* — `IncreasedDamageReductionDefensivePower` (`d10496e92d0799a40bb3930b8f4fda0d`)
  * *Defensive Stance* — `DefensiveStanceBuff` (`3dccdf27a8209af478ac71cded18a271`)
* **Vanilla Bug (`2.1.7b`):** `IncreasedDamageReductionDefensivePower` attaches `AddDamageResistancePhysical` and `ContextRankConfig` directly to the passive `BlueprintFeature`, causing the extra DR (`+1/—` per rank, up to `+2/—`) to remain permanently active even when the character is not in *Defensive Stance*.
* **Fix:** Adds runtime Harmony Postfixes on `AddDamageResistanceBase.GetValue`, `UnitDescriptionHelper.ExctractDamageReduction`, and `UnitDescriptionHelper.ExtractDamageReductions` so the bonus DR applies in combat and displays on the character sheet only while `DefensiveStanceBuff` is active.
---
### Stalwart Defender (Internal Fortitude) — Active Outside Defensive Stance
* *Restart required*
* **Affected Class & Blueprints:**
  * *Internal Fortitude* — `InternalFortitudeDefensivePower` (`727fcc6ef87e568479ab9dc3a8a5dc6c`)
  * *Defensive Stance* — `DefensiveStanceBuff` (`3dccdf27a8209af478ac71cded18a271`)
  * *Internal Fortitude (Buff)* — `InternalFortitudeRageBuff` (`21ff8159995fe194b81d89b1c83f33a3`)
* **Vanilla Bug (`2.1.7b`):** `InternalFortitudeDefensivePower` places its two `AddConditionImmunity` components (*Sickened* and *Nauseated*) directly on the passive `BlueprintFeature`, granting permanent immunity instead of restricting it to *Defensive Stance*.
* **Fix:** Removes the two passive `AddConditionImmunity` components at blueprint load time, applies/removes the vanilla `InternalFortitudeRageBuff` via Harmony Postfixes on `Fact.TurnOn` and `Fact.Deactivate` whenever `DefensiveStanceBuff` starts or ends (no custom GUIDs added; save-safe), and updates the ability's description via `BlueprintUnitFact.Description` to clarify that the immunities only apply while in a defensive stance.
---
### Sun Domain (Nimbus of Light) — Missing DC Calculation (Flat DC 11)
* *Restart required*
* **Affected Blueprint:** `SunDomainGreaterAura` (`cfe8c5683c759f047a56a4b5e77ac93f`)
* **Vanilla Bug (`2.1.7b`):** `SunDomainGreaterAura` (and its parent buff/ability) has no `ContextAbilityParamsCalculator` component. Without it, the Fortitude saving throw against the aura's Blindness effect falls back to a flat base DC of `11` regardless of the caster's class level or Wisdom modifier.
* **Fix:** Adds a custom `ContextAbilityParamsCalculator` (`NimbusOfLightParamsCalculator`) to `SunDomainGreaterAura` that computes the ability parameters using `StatType.Wisdom` and the combined `ClericClass` + `InquisitorClass` level (`10 + 1/2 class level + Wisdom modifier`).
---
### Tactical Leader — Swift Tactician Duration Formula
* *Restart required*
* **Affected Blueprint:** *Swift Tactician* — `TacticalLeaderFeatShareAbility` (`f1c8ec6179505714083ed9bd47599268`)
* **Vanilla Bug (`2.1.7b`):** The ability's description states that allies retain shared teamwork feats for **3 rounds + 1 round per 2 Inquisitor levels** (`3 + floor(level / 2)`). However, its `ContextRankConfig` is configured with `m_Progression = StartPlusDivStep`, `m_StartLevel = -1`, and `m_StepLevel = 2`, which evaluates `1 + floor((level + 1) / 2)`. This makes the buff last **1 round less at odd levels** and **2 rounds less at even levels** (e.g., 3 rounds / 18s instead of 5 rounds / 30s at level 4, and 11 rounds instead of 13 rounds at level 20).
* **Fix:** Updates the ability's `ContextRankConfig` at load time to `m_Progression = Div2PlusStep`, `m_StartLevel = 0`, and `m_StepLevel = 3` (`floor(level / 2) + 3`), matching the documented duration at every Inquisitor level. No custom GUIDs are added (save-safe).
---
### Tartuk / Tartuccio — Quickened Blindness**
* **Category**

## Quality of Life

### Class List — Alphabetical Sorting (PC & Controller UI)
* **Category:** Quality of Life *(opt-out; active immediately)*
* **Affected UI Methods:**
  * PC UI: `CharBPhaseClass.m_ClassesCollection` (getter), `CharBPhaseClassInChargen.m_ClassesCollection` (getter)
  * Controller UI: `CharGenClassPhaseVM.CreateClassListSelector`, `CharGenClassPhaseVM.CreateClassSequentionalSelector`
* **Vanilla Behavior (`2.1.7b`):** While base classes are listed alphabetically in Character Creation and Level-Up, prestige classes appear in an arbitrary order (*Arcane Trickster*, *Stalwart Defender*, *Eldritch Knight*, *Dragon Disciple*, *Mystic Theurge*, *Duelist*, *Aldori Swordlord*).
* **Improvement:** Sorts a UI-only copy of the class list alphabetically within each group—keeping base classes above prestige classes—for both PC and controller interfaces (including modded classes). `ProgressionRoot.CharacterClasses` is never permanently mutated, preserving index-based lookups such as *Beneath the Stolen Lands* boons.
---
### Race List — Alphabetical Sorting (PC & Controller UI)
* **Category:** Quality of Life *(opt-out; active immediately)*
* **Affected UI Methods:**
  * PC UI: `CharBPhaseRace.m_RacesCollection` (getter)
  * Controller UI: `CharGenRacePhaseVM` constructor, `CharGenRacePhaseVM.GetRaceSelectorVm`, `CharGenRacePhaseVM.SelectRace`
* **Vanilla Behavior (`2.1.7b`):** Playable races are listed in a non-alphabetical order in Character Creation (*Human*, *Elf*, *Dwarf*, *Gnome*, *Halfling*, *Half-Elf*, *Half-Orc*, *Aasimar*, *Tiefling*).
* **Improvement:** Sorts a UI-only copy of playable races alphabetically (*Aasimar* through *Tiefling*, including modded races) for both PC and controller interfaces. Available DLC races are kept grouped first so controller index lookups remain aligned, and `ProgressionRoot.CharacterRaces` is never permanently mutated—preserving vanilla engine lookups such as `UnitCustomizationVariation.Default` and `UnitEntityView.GetSpeedAnimationCoeff`.
---

## Configuration (`Ctrl + F10`)

| Option | Effect | Requires Restart |
| :--- | :--- | :---: |
| **Amethyst Ring: fix mistaken 'Garnet Ring' display name** | Corrects the mislabeled `"Garnet Ring"` display name on `AmethystEncrustedRing` to `"Amethyst Ring"` (Disabled by default) | No |
| **Animate Dead: add missing Summoning descriptor (standard & Jaethal)** | Adds the `Summoning` spell descriptor to *Animate Dead* and Jaethal's variant so summon bonuses (e.g., *Ring of Enhanced Summons*) apply | Yes |
| **Armored Hulk (Armored Swiftness): prevent +5/+10 stacking and cap bonus at armor speed penalty** | Prevents Armored Swiftness (+5) and Improved Armored Swiftness (+10) from stacking into +15 and caps the bonus at the actual armor speed penalty | Yes |
| **Artifice Domain (Aura of Efficiency): fix DR scaling (1/- at lv 8, +1/- every 3 levels)** | Fixes `ArtificeDomainGreaterEffect` DR progression from `Level / 3` to `1/-` at level 8, `+1/-` every 3 levels beyond 8th | Yes |
| **Artifice Domain (Ecclesitheurge): grant Artifice domain spells when not chosen as primary or secondary domain** | Restores missing `AddSpecialSpellListForArchetype` on `ArtificeDomainAllowed` for Ecclesitheurge | Yes |
| **Asmodeus: grant Heavy Mace & Light Mace proficiencies and fix favored weapon description** | Adds `HeavyMace` and `LightMace` proficiencies to `AsmodeusFeature` and updates its description from `Mace` to `Heavy Mace, Light Mace` | Yes |
| **Black Salt: fix on-hit ability score damage (replace broken BuffActionAddStatBonus)** | Replaces `BuffActionAddStatBonus` with `ContextActionDealDamage` (`AbilityDamage`) on `BlackSaltEnchantment` and fixes the Dexterity `N = 8` stat condition | Yes |
| **Bloodthirst: restrict equipment to Evil characters only** | Enforces Evil-only alignment restriction on *Bloodthirst* | Yes |
| **Charge: fix Target tooltip displaying '0 feet' instead of 'double your normal speed'** | Replaces the broken `0 feet` fallback in `BlueprintAbility.GetTarget()` with `within double your normal speed` for `AbilityRange.DoubleMove` abilities | No |
| **Class List: sort base and prestige classes alphabetically (PC & controller UI)** | Sorts base classes and prestige classes alphabetically (base above prestige) in Character Creation and Level-Up | No *(reload if UI was already opened)* |
| **Create Undead: add missing Summoning descriptor (base, Graveknight, Guardian Armor)** | Adds the `Summoning` spell descriptor to *Create Undead* and both variants so summon bonuses (e.g., *Ring of Enhanced Summons*) apply | Yes |
| **Darkness Domain (Moonfire): deal 1d10 damage per class level against lycanthropes** | Wraps `DarknessDomainGreaterAbility` damage in a `LycanthropeType` check so lycanthropes take `1d10` per class level instead of `1d8` per 2 class levels | Yes |
| **Daze: grant 1-minute immunity after a creature is dazed by the spell** | Applies a 1-minute `Daze Immunity` buff on a failed save against `Daze` and blocks re-targeting or re-applying the spell while active | Yes |
| **Divine Intervention: remove erroneous +5 Reach enchantment (TheDeceiverReach1)** | Removes the misplaced `TheDeceiverReach1` (+5 Reach) enchantment from `DivineInterventionScimitarItem` | Yes |
| **Durance: rename mistaken 'Deterrence' weapon quality to 'Durance'** | Replaces the misleading `Deterrence` quality label on *Durance* with `Durance` | No |
| **Fallen Wizard / Slaver Boss — True Strike AI** | `BossSlaver_QuickenedTrueStrikeAIAction` (`e97eec72d3a71dc4bbdbb09439af6b3b`) | Quickened AI action pointed to *Clashing Rocks* instead of *True Strike*. | Points the quickened action to *True Strike* (`2c38da66e5a599347ac95b3294acbe00`). | Yes |
| **Ghostly Guard Casters — Waves of Exhaustion** | `CR13_GhostlyGuardCaster` (`62c5a582846f17744b2a6cdffbf4731f`), `AcidThemeMiniboss_GhostlyGuardCaster` (`5a17f0d033fa5e94bb9a1eb623de187c`), `NegativeThemeMiniboss_GhostlyGuardCaster` (`5cd5b6dd8b9f5cc40a3ce90b646657f3`) | Sorcerer L7 `SelectSpells` overflow (2/1) dropped *Waves of Exhaustion* even though their AI references it. | Restores *Waves of Exhaustion* (Sorcerer L7) via the shared `DemandSpellbook` postfix alongside *Plague Storm*. | Yes |
| **Immunity to Compulsions (Arcane V): allow compulsion effects cast by allies** | Prevents the Arcane Rank V kingdom buff from blocking compulsion effects cast by allies while keeping full immunity against enemy compulsions | Yes |
| **Lesser Bracers of Archery / Bracers of Archery / Ruby Phoenix: apply Competence type to bow attack bonus** | Fixes `WeaponGroupAttackBonus` to respect `ModifierDescriptor` and display properly in UI/combat log | No |
| **Lesser Bracers of Archery / Bracers of Archery / Ruby Phoenix: mention longbow & shortbow proficiency in description** | Appends the hidden bow proficiency note to all three bracers' tooltips | No |
| **Magus (Spell Combat): ignore full-round spells and failed swift/free/move spells** | Prevents full-round spells and failed Swift/Free/Move/Full-Round spells from opening a Spell Combat window or applying its `-2` attack penalty | No |
| **Magus (Spellstrike): do not grant a free extra attack when spellcasting fails** | Prevents failed touch spells (e.g., Arcane Spell Failure or failed concentration) from granting `MagusSpellStrikeBuff`'s extra weapon attack | No |
| **Race List: sort playable races alphabetically (PC & controller UI)** | Sorts playable races alphabetically in Character Creation | No *(reload if UI was already opened)* |
| **Stag Helmet: apply +1 attack bonus against flanked/flat-footed targets as Insight instead of untyped** | Replaces `FlankedAttackBonus` on `StagHelmetFeature` with a typed `Insight` attack bonus (`Insight: +1 [Stag Helmet]`) | Yes |
| **Stag Lord — Hurricane Bow AI** | `StagLordHurricaneBow` (`ed2098fe80a3f0b4e8e73ed193e28c00`) | Action-ability mismatch where the AI action pointed to *Aspect of the Falcon* instead of *Hurricane Bow*. | Restores *Hurricane Bow* targeting on the boss AI action. | Yes |
| **Stalwart Defender (Increased Damage Reduction): apply bonus DR only during Defensive Stance** | Restricts the extra DR from *Increased Damage Reduction* (`+1/—` per rank) to active *Defensive Stance* in both combat and the character sheet | No |
| **Stalwart Defender (Internal Fortitude): grant Sickened/Nauseated immunity only during Defensive Stance** | Restricts *Sickened* and *Nauseated* immunities from *Internal Fortitude* to active *Defensive Stance* | Yes |
| **Sun Domain (Nimbus of Light): calculate Blindness Fortitude DC from class level and Wisdom** | Adds missing `ContextAbilityParamsCalculator` to `SunDomainGreaterAura` so the Blindness Fortitude save uses `10 + 1/2 (Cleric + Inquisitor level) + Wisdom` instead of a flat DC 11 | Yes |
| **Tactical Leader (Swift Tactician): fix duration formula to 3 + Inquisitor level / 2 rounds** | Fixes *Swift Tactician*'s `ContextRankConfig` progression so shared teamwork feats last `3 + floor(Inquisitor level / 2)` rounds instead of 1–2 rounds less | Yes |
| **Tartuk / Tartuccio — Quickened Blindness** | `TartukBlindnessAiAction` (`49a3fc25c5114a34fb2f5249adf6d297`), `TartukTartuccio` (`203d8959cd0b23b46b20014d8e537255`) | AI action pointed to *Fireball* instead of *Blindness*, and Sorcerer L2 `SelectSpells` overflow dropped *Blindness* from his spellbook. | Points the action to *Blindness* and injects *Blindness* (Sorcerer L2) via a shared `UnitDescriptor.DemandSpellbook` Harmony postfix while keeping *Mirror Image* and *Scorching Ray*. | Yes |
| **Enable verbose logging in the UMM console** | Outputs diagnostic information in the Unity Mod Manager log | No |

---

## Building from Source

* **Target Framework:** `.NET Framework 4.8`
* **Dependencies:** Game assemblies from `Kingmaker_Data\Managed\` (`Assembly-CSharp.dll`, `UnityEngine.dll`, `UnityEngine.CoreModule.dll`, `UnityEngine.IMGUIModule.dll`) and `UnityModManager.dll` / `0Harmony.dll` from Unity Mod Manager.
* Clone the repository, ensure local assembly reference paths in `StolenLandsFixes.csproj` point to your game installation, and build in Visual Studio (`Release`).

---

## Credits & Acknowledgments

* **Owlcat Games** for *Pathfinder: Kingmaker*
* **Unity Mod Manager** & **Harmony** authors
* **Pathfinder: Kingmaker Wiki** contributors for documenting `2.1.7b` bugs and blueprint GUIDs
* Inspired by the modular approach of **Kingmaker Bug Fixes (`kmbf`)**

---

## License

MIT License (see `LICENSE` file for details).
