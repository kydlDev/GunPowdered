# Changelog

## 1.0.3

### New
- **Your own recipes:** station, station level, amount and ingredients of every item and piece are settings. Only the server's admin can change them; the other players get the server's values.
- **Play it in your language:** every text, the settings page included, can be translated. Copy `config/GunPowdered/translation/English.json` to `German.json`, `French.json` and so on and translate the right-hand side of each line.

### Changed
- Needs KydlCore 1.3.0 or newer. It now does the start-up, the F6 page and the settings for every KydlDev mod; nothing changes while you play.
- The leftover Example tab is gone from the F6 menu.
- README: shorter, with fewer pictures.

### Testing
- Unit tests: 960 (10 of them check a rule with random values, FsCheck)
- Integration tests: 74
- Coverage of the testable code: 99.3%. Mutation testing (Stryker): 93.2% of the changes to the code are noticed by the tests, in every file at least 85%
- Benchmarks: 110, all inside their time limits
- TestLab tests: 138 in the suite, run in the game on this build, all passed
- Visual tests: 20 (the F6 pages, the pieces, the cannon and how the musket and the dynamite are held)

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
