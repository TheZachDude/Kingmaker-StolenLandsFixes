### Changelog
---
** Version 1.1.0 NPCs & Bosses update:**
* Added BossSlaverFix for BossSlaver_QuickenedTrueStrikeAIAction (Clashing Rocks -> True Strike).
* Refactored TartukFix onto the shared SpellbookKnownSpellPatch (DemandSpellbook) postfix while preserving Mirror Image.
* Added GhostlyGuardCasterFix to restore Waves of Exhaustion (Sorcerer L7) across all three GhostlyGuardCaster variants.
* Confirmed Stag Lord (Hurricane Bow) and Tartuk (Blindness quickened, up to twice per combat) behavior in-game.
* *Frozen Crescent Fix (FrozenCrescentFix)**: Replaces the incorrect Furious (b606a3f5daa76cc40add055613970d2a) enchantment on Frozen Crescent (368792eedcfcf747bacb15ee0e95a28) with Frost (421e54078b7719d40915ce0672511d0b) while preserving FrozenCrescentEnchantment (0cb5cc9dd2eb6f348a4c4139cc377614) and Enhancement3. Configurable via EnableFrozenCrescentFix (opt-out toggle in UMM settings).
* Groetus Deity Fix (GroetusDeityFix): Removes the HarrimFeatureGroetus prerequisite from GroetusFeature so divine casters can select Groetus without Harrim.
---
** Version 1.0.0 **
Initial release.
