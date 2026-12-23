# Changelog

## 1.0.3

### Changed
- The code that starts the mod, adds its F6 page and reads the settings of older versions comes from KydlCore 1.3.0 instead of an own copy. Nothing changes while you play.
- Needs KydlCore 1.3.0 or newer. KydlCore writes `config/GunPowdered/translation/English.json` when the game starts; copy it to `German.json`, `French.json` and so on to translate the mod.
- The settings page (F6) shows every section name, setting name, description and the tab title in your language too.
- The recipe of every item and piece of the mod (station, station level, amount and ingredients) is a setting in the config file and in the F6 menu. Only the server's admin can change it; the other players get the server's values.
- The leftover Example tab is gone from the F6 menu.
- Internal clean-up: no code-analysis suppressions are left.

## 1.0.2

### New
- Gamepad support
  - Musket: Aim uses the game's secondary attack button and Reload the game's Use button (only while you are not pointing at something to interact with); both are settings (`[Musket] Aim Gamepad Button` / `Reload Gamepad Button`, a game button name). Fire and Block are as before. The musket's key hints show the gamepad glyphs.
  - Mobile Cannon crank: look at the crank and press D-pad up / down to turn it, one notch per press (held = repeat); the game gets no D-pad press while you look at the crank.
  - Controller support is offered, but it has not been tested with a real controller yet (only with simulated button presses in the test lab).

### Changed
- GunPowdered now builds on KydlCore only. Items, pieces, deposits, skills, the musket's key hints and the version check on servers now come from KydlCore 1.2.0 (which this version requires). Saved skill levels, items and placed pieces carry over unchanged.
- The buildable pieces (Leaching Station, Powder Mill, extensions, Rain Barrel, cannon pieces) now appear in the Hammer's KY-Items category together with the other KydlDev pieces.

### Fixed
- The musket's bullet is made even when the game's iron bolt cannot be found at game start (a start error reported "the musket cannot fire"); the bolt is looked up again when the musket is first fired.
- The name of a GunPowdered skill showed as `skill_-<number>` when the skill went up a level (fixed in KydlCore 1.2.0).

### Docs
- FAQ and README describe the gamepad controls.

### Testing
- Unit tests: 891 passed.
- Integration tests: 54 passed.
- Property-based tests (FsCheck, included in the unit tests above): 3 property checks with generated inputs.
- Coverage of the testable code: 99.7%. Mutation testing (Stryker): 92.1% of the mutants are caught by the tests.
- Performance benchmarks (BenchmarkDotNet): 97.
- Static analysis (SonarQube): no Medium or High issues.
- TestLab tests (in game with DrakesTestLab): the full suite of 165 tests per run, run 3 times in a row on the release build, all green (the release requirement).
- Visual tests: 28 (screenshots of icons and views, looked at in the test run).

## 1.0.1

- Fixed: once a cannon (Hand Cannon or Mobile Cannon) is filled, your character stops the fill animation at once (also when another player filled it while you were loading), and no fill animation starts in the last moment before it is loaded.
- Fixed: the Mobile Cannon's muzzle no longer offers "Load" while the cannon is loaded, being loaded or its fuse burns; it offers it again once the cannon is empty.
- Fixed: builds against Valheim 1.0.31 again (a test hook used `SoftReference.Name`, which the game renamed to `name`); no change for players.

### Testing
- Built and unit / integration tested against the 1.0.31 game files.
- Not tested in game yet.

## 1.0.0 (2026-11-24)
First release.
- Gunpowder chain: gather Bat Guano, Water and Sulfur, then make Saltpeter in the Leaching Station and Gunpowder in the Powder Mill (both automatic, each with extension pieces).
- Weapons: Spiked Grenade, Cannon, Iron Musket, Explosive Arrow, Dynamite, Deep North Dynamite Pack and a Mobile Cannon you can tow with an Asksvin Harness.
- Three skills: Explosives, Muskets and Cannons.
- Weapons API for other mods, one Enable switch per weapon type, all items in KY-Items.
