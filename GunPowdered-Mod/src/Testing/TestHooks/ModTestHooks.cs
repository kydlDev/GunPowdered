using KydlCore.Common;
using GunPowdered.Bootstrap;
using GunPowdered.Features.Example.Infrastructure;
using GunPowdered.Presentation.Hub.Commands;
using GunPowdered.Presentation.Hub.Registration;
using GunPowdered.Core;

namespace GunPowdered.Testing.TestHooks
{
    /// <summary>
    /// DrakesTestLab hooks (spec 8.7) for the suite in tests/TestLab/suites/GunPowdered. A hook is a static method with [TestHook("name")];
    /// DrakesTestLab finds it by the attribute's NAME (the mod has no reference to DrakesTestLab; TestHookAttribute comes from KydlCore.dll:
    /// KydlCore.Common.TestHookAttribute, KydlCore\KydlCore-Mod\src\Shared\Common\TestLabSupport.cs). Names start with "GunPowdered." so two mods never clash.
    /// Hooks call the REAL code paths (the command dispatcher, the feature registry), never a copy of a rule. Only add a hook where a normal
    /// player action or a built-in check cannot reach the behaviour. Reads return short values a suite compares with expect / contains / notContains / regex (NOT min / max: a `do: hook` step silently ignores them, PROJECT_RULES 21 - numeric limits go into `wait until`, a `check` step or `asserts`). A hook that returns false for a reason logs that reason (throttled, ModLog.IsDue): lessons\DIAGNOSTIC_LOGGING.md section 3.
    /// </summary>
    internal static class ModTestHooks
    {
        /// Every test starts here (MIGRATION_DECISIONS C26, lessons TESTLAB_PLAYBOOK): the player on the open arena spot 70 m from the lab start, facing +z, god mode on.
        [TestHook("GunPowdered.arena")]
        static string Arena()
        {
            // D-175: KydlCore's terrain restore keys the template by zone and rebuilds the heightmaps itself, so nothing terrain-related is done here.
            string moved = TestArena.MovePlayer();
            _arenaPlacedAt = UnityEngine.Time.realtimeSinceStartup;
            _arenaGroundReported = false;
            string held = HoldForGround();
            string cleaned = CleanArena();
            UnityEngine.Random.InitState(RandomSeed);
            string s = moved + "; " + held + "; " + cleaned + "; random seed " + RandomSeed + "; " + GroundCheck(out bool _);
            ModLog.Info("ModTestHooks.Arena: returns " + s);
            return s;
        }

        /// <summary>
        /// a19full-1 (03:24, 03:38): the arena step teleports the player back from a far trip (spot visits, cave runs) in ONE frame, but the arena zones load
        /// over the next frames (heightmap first, collider and TerrainComp after): the ground check in the same frame read 44 m (the unlevelled world) and "no hit"
        /// 6 m ahead although nothing was wrong. The check is its own step now: a `wait until` on this hook right after the arena step (timeout 15 s) passes as soon
        /// as the ground is level and fails with the last reading when it never gets there. Expected outcome: "ground flat: ground y ..." or "ground NOT flat: ...".
        /// </summary>
        [TestHook("GunPowdered.arenaGround")]
        static string ArenaGround()
        {
            string ground = GroundCheck(out bool flat);
            float since = UnityEngine.Time.realtimeSinceStartup - _arenaPlacedAt;
            string s = (flat ? "ground flat: " : "ground NOT flat: ") + ground + $" ({since:0.0} s after the arena step)";
            // a37 (a20ash / q7fixgp mobilecannon-fire-spread): the levelled arena ground arrives 7-15.5 s after a far trip (the zones load time-sliced), so the
            // arrival time itself is logged ONCE per arena step at Info (a CHECK that warns above 30 s = a real loading problem, not the usual wait).
            if (flat && !_arenaGroundReported && _arenaPlacedAt > 0f)
            {
                _arenaGroundReported = true;
                ModLog.Info($"ModTestHooks.ArenaGround: the arena ground was level {since:0.0} s after the arena step");
                ModLog.Check("TestArena: seconds until the arena ground was level", since, 10.0, 20.0, "s");
            }
            ModLog.Verbose("ModTestHooks.ArenaGround: returns " + s);
            return s;
        }

        /// <summary>
        /// User 2026-11-28 (q2gunp1 mobilecannon-ash): the arena step puts the player on the spot at once, but the zone's ground arrives seconds later - the
        /// player stood on nothing, fell to y -18 and was gone for 9 s. For at most <see cref="HoldSeconds"/> the player is therefore put back on the spot every
        /// physics step (velocity zero) until the ground check passes. Expected outcome: "player held on the spot until the ground is level (max 15 s)" or why not.
        /// </summary>
        static string HoldForGround()
        {
            if (RuleLog.IsOn()) ModLog.Verbose("ModTestHooks.HoldForGround()");
            Player p = Player.m_localPlayer;
            UnityEngine.Rigidbody body = p == null ? null : p.GetComponent<UnityEngine.Rigidbody>();
            if (body == null) { if (RuleLog.IsOn()) ModLog.Verbose("ModTestHooks.HoldForGround: returns \"no hold\" because there is no player or body"); return "no hold (no player)"; }
            p.StartCoroutine(HoldLoop(p, body, TestArena.Spot));
            { var r = $"player held on the spot until the ground is level (max {HoldSeconds:0} s)"; if (RuleLog.IsOn()) ModLog.Verbose("ModTestHooks.HoldForGround: returns " + r); return r; }
        }

        /// <summary>Longest time (s) the player is held on the arena spot while the ground loads (user 2026-11-28: 15 s).</summary>
        internal const float HoldSeconds = 15f;

        static System.Collections.IEnumerator HoldLoop(Player p, UnityEngine.Rigidbody body, UnityEngine.Vector3 spot)
        {
            float until = UnityEngine.Time.realtimeSinceStartup + HoldSeconds, start = UnityEngine.Time.realtimeSinceStartup;
            bool flat = false;
            while (p != null && body != null && UnityEngine.Time.realtimeSinceStartup < until)
            {
                GroundCheck(out flat);
                if (flat) { ModLog.Verbose("ModTestHooks.HoldLoop: the ground is level - stops holding the player"); break; }
                body.linearVelocity = UnityEngine.Vector3.zero;
                body.position = spot;
                yield return new UnityEngine.WaitForFixedUpdate();
            }
            ModLog.Info($"ModTestHooks.HoldLoop: player released after {UnityEngine.Time.realtimeSinceStartup - start:0.0} s, ground level {flat}");
        }

        /// <summary>
        /// User 2026-11-28: a test that follows a lava test starts with this check in a `wait until`: the local player exists and is not dead (after a death
        /// the game respawns it seconds later). Expected outcome: "player alive" or "no player" / "player dead".
        /// </summary>
        [TestHook("GunPowdered.playerAlive")]
        static string PlayerAlive()
        {
            Player p = Player.m_localPlayer;
            string s = p == null ? "no player" : p.IsDead() ? "player dead" : "player alive";
            if (RuleLog.Due("ModTestHooks.PlayerAlive", 2d)) ModLog.Every("ModTestHooks.PlayerAlive", 2d, "ModTestHooks.PlayerAlive: returns " + s);
            return s;
        }

        static float _arenaPlacedAt;
        static bool _arenaGroundReported;

        const float GroundTolerance = 0.3f;

        /// <summary>How far (m) the ground under the player may be from the arena spot's own level (a20ash1: the unlevelled world was 9 m lower).</summary>
        const float LevelTolerance = 0.5f;

        /// <summary>
        /// a18g16b / a18g16d-2 / a18kneel2-3: after the relog tests the arena ground was no longer level - visual-dynamite-kneel stood 1.6 m low and found no
        /// ground 6 m ahead (or a step up). The arena step now checks the ground where the player stands and 6 m ahead (where the tests put things), both from
        /// the heightmap and with a ray (a missing ground collider shows as "no hit"), so a test that leaves the arena broken is caught by the NEXT test's
        /// first step instead of a later, unrelated one. Expected outcome: "ground y A here, B 6 m ahead (ray A', B')" and flat = all within 0.3 m.
        /// </summary>
        static string GroundCheck(out bool flat)
        {
            if (RuleLog.IsOn()) ModLog.Verbose($"ModTestHooks.GroundCheck()");
            Player p = Player.m_localPlayer;
            // q2gunp1: no player used to count as "flat" - the ground wait passed while the player was dead and the next hook found no player. Not checked = not flat.
            flat = false;
            if (p == null) { if (RuleLog.IsOn()) ModLog.Verbose($"ModTestHooks.GroundCheck: returns \"ground not checked (no player)\" because p == null (line 63)"); return "ground not checked (no player)"; }
            if (p.IsDead()) { if (RuleLog.IsOn()) ModLog.Verbose($"ModTestHooks.GroundCheck: returns \"ground not checked (player dead)\" because p.IsDead()"); return "ground not checked (player dead)"; }
            UnityEngine.Vector3 here = p.transform.position, ahead = here + UnityEngine.Vector3.forward * 6f;
            float h0 = Heightmap.GetHeight(here, out float a) ? a : float.NaN, h6 = Heightmap.GetHeight(ahead, out float b) ? b : float.NaN;
            float r0 = Ray(here), r6 = Ray(ahead);
            // a20ash1 rep05 / rep07: back from the Ashlands the arena zone first showed the unlevelled world (44 m, flat too) and the lab's levelled terrain
            // (53 m) came ~7 s later - it pushed the cannon up 24 m, broke the wall and pushed the player through the ground. Flat is not enough: the ground
            // must also be at the level the arena spot was chosen at (TestArena.Spot.y is that ground + 0.2 m).
            float level = KydlCore.Common.TestArena.Spot == default ? float.NaN : KydlCore.Common.TestArena.Spot.y - 0.2f;
            bool atLevel = float.IsNaN(level) || UnityEngine.Mathf.Abs(r0 - level) <= LevelTolerance;
            flat = atLevel && !float.IsNaN(r0) && !float.IsNaN(r6) && UnityEngine.Mathf.Abs(h0 - h6) <= GroundTolerance && UnityEngine.Mathf.Abs(r0 - h0) <= GroundTolerance && UnityEngine.Mathf.Abs(r6 - h6) <= GroundTolerance;
            { var groundCheck = $"ground y {h0:0.00} here, {h6:0.00} 6 m ahead (ray {(float.IsNaN(r0) ? "no hit" : r0.ToString("0.00"))}, {(float.IsNaN(r6) ? "no hit" : r6.ToString("0.00"))}), arena level {(float.IsNaN(level) ? "unknown" : level.ToString("0.00"))}"; if (RuleLog.IsOn()) ModLog.Verbose($"ModTestHooks.GroundCheck: returns {groundCheck} (line 73)"); return groundCheck; }
        }

        static float Ray(UnityEngine.Vector3 at) =>
            UnityEngine.Physics.Raycast(at + UnityEngine.Vector3.up * 5f, UnityEngine.Vector3.down, out UnityEngine.RaycastHit hit, 20f, UnityEngine.LayerMask.GetMask("terrain"), UnityEngine.QueryTriggerInteraction.Ignore) ? hit.point.y : float.NaN;

        /// <summary>
        /// User 2026-11-23 ("is the test done consistently on same seed? if not, then we should"): the world is the same every run (baked template KydlFlat),
        /// but UnityEngine.Random (creature AI wander / idle timers, drop rolls) was not seeded. Every test re-seeds it in its first step, so a test starts
        /// from the same random numbers whatever ran before it. Frame timing still varies, so this narrows the spread; it does not make a run exact.
        /// </summary>
        internal const int RandomSeed = 20261123;

        /// <summary>
        /// User 2026-11-23 ("did I not already say that first steps have to be clean arena?"): the first step of every test leaves nothing of an earlier
        /// test behind - items lying on the ground within 80 m (lab a17full3: a Wood dropped by a broken tree lay next to the Mobile Cannon), ghost mode
        /// (dynamite-alerts-mobs switches it on and off; a failure in between left it on) and the musket test switches. Expected outcome: "cleaned N item(s), ...".
        /// </summary>
        static string CleanArena()
        {
            Player p = Player.m_localPlayer;
            if (p == null) { ModLog.Verbose("ModTestHooks.CleanArena: no player - returns why"); return "no player to clean around"; }
            int items = 0;
            foreach (ItemDrop drop in UnityEngine.Object.FindObjectsByType<ItemDrop>(UnityEngine.FindObjectsSortMode.None))
            {
                if (drop == null || UnityEngine.Vector3.Distance(drop.transform.position, p.transform.position) > 80f) { if (RuleLog.IsOn()) ModLog.Verbose($"ModTestHooks.CleanArena: skips to the next item (continue) because drop == null || UnityEngine.Vector3.Distance(drop.transform.position, p.transform.position) > 80f (line 98)"); continue; }
                ZNetView nv = drop.GetComponent<ZNetView>();
                if (nv == null || !nv.IsValid()) { if (RuleLog.IsOn()) ModLog.Verbose($"ModTestHooks.CleanArena: skips to the next item (continue) because nv == null || !nv.IsValid() (line 100)"); continue; }      // a model in a hand or a prefab, not an item on the ground
                nv.ClaimOwnership();
                ZNetScene.instance.Destroy(drop.gameObject);
                items++;
            }
            int spawners = CleanSpawners(p.transform.position);      // creatures: KydlCore TestWorldCleanup (inside TestArena.MovePlayer) already removes them
            string plain = PlainPlayer(p);
            TowEndTestHooks.ForgetDropSpot();
            PersistTestHooks.Forget();
            CaveEntryRun.Forget();
            SpawnBlock.Disarm();      // D-185: a test that armed it and failed must not leave the game's spawns off
            GunPowdered.Features.Musket.Infrastructure.MusketRig.TestSpeed = -1f;
            GunPowdered.Features.Musket.Infrastructure.MusketRig.TraceFrames = 0;
            string s = "cleaned " + items + " item(s) on the ground, " + spawners + " spawner(s)" + plain + ", musket test switches off";
            ModLog.Verbose("ModTestHooks.CleanArena: returns " + s);
            return s;
        }

        /// <summary>
        /// User 2026-11-23 ("test cleanup does also removes any spawners created by the previous tests"): every creature spawner (CreatureSpawner) and spawn
        /// area (SpawnArea, e.g. a bone pile) loaded within <see cref="SpawnerMetres"/> of the player is destroyed with its networked object. The baked world
        /// has none within 360 m of the lab start (templates README), so anything found here was left by a test (a generated cave / crypt, a spawned pile).
        /// Expected outcome: the number destroyed.
        /// </summary>
        const float SpawnerMetres = 300f;
        static int CleanSpawners(UnityEngine.Vector3 at)
        {
            var seen = new System.Collections.Generic.HashSet<ZNetView>();
            foreach (var c in UnityEngine.Object.FindObjectsByType<CreatureSpawner>(UnityEngine.FindObjectsSortMode.None)) Mark(c, at, seen);
            foreach (var a in UnityEngine.Object.FindObjectsByType<SpawnArea>(UnityEngine.FindObjectsSortMode.None)) Mark(a, at, seen);
            foreach (ZNetView nv in seen)
            {
                ModLog.Verbose("ModTestHooks.CleanSpawners: destroys " + nv.name + " at " + nv.transform.position.ToString("0"));
                nv.ClaimOwnership();
                ZNetScene.instance.Destroy(nv.gameObject);
            }
            { var cleanSpawners = seen.Count; if (RuleLog.IsOn()) ModLog.Verbose($"ModTestHooks.CleanSpawners: returns {cleanSpawners} (line 136)"); return cleanSpawners; }
        }

        static void Mark(UnityEngine.Component c, UnityEngine.Vector3 at, System.Collections.Generic.HashSet<ZNetView> seen)
        {
            if (RuleLog.IsOn()) ModLog.Verbose($"ModTestHooks.Mark(c={c}, at={at}, seen={seen})");
            if (c == null || UnityEngine.Vector3.Distance(c.transform.position, at) > SpawnerMetres) return;
            ZNetView nv = c.GetComponentInParent<ZNetView>();
            if (nv != null && nv.IsValid()) seen.Add(nv);
        }

        /// <summary>
        /// T-030 (user 2026-11-23 03:20: "remove ghost from player and fly mode before the explosion"): a ghost player is still the Brute's target ("target Human")
        /// but cannot be seen or reached. Expected outcome: always "ghost off, fly off" (what was switched is logged).
        /// </summary>
        [TestHook("GunPowdered.playerPlain")]
        static string PlayerPlain()
        {
            Player p = Player.m_localPlayer;
            if (p == null) { ModLog.Verbose("ModTestHooks.PlayerPlain: no player - returns why"); return "no player"; }
            string was = PlainPlayer(p);
            ModLog.Info("ModTestHooks.PlayerPlain: ghost off, fly off (switched:" + (was.Length > 0 ? was : " nothing") + ")");
            return "ghost off, fly off";
        }

        /// Switches ghost mode and debug fly off. Returns ", ghost mode off" / ", fly mode off" for what it switched, "" when nothing was on.
        static string PlainPlayer(Player p)
        {
            if (RuleLog.IsOn()) ModLog.Verbose($"ModTestHooks.PlainPlayer(p={p})");
            string s = "";
            if (p.InGhostMode()) { p.SetGhostMode(false); s += ", ghost mode off"; }
            if (p.InDebugFlyMode()) { p.ToggleDebugFly(); s += ", fly mode off"; }
            { var plainPlayer = s; if (RuleLog.IsOn()) ModLog.Verbose($"ModTestHooks.PlainPlayer: returns {plainPlayer} (line 168)"); return plainPlayer; }
        }

        /// All Startup_* / World_* checks of InGameTests (the ones Kydl.GameProbe runs): "PASS: ..." or "FAIL: ...".
        [TestHook("GunPowdered.selftest")]
        static string SelfTest() { return TestLabSupport.RunInGameTests(typeof(InGameTests)); }

        /// Is the feature running (FeatureRegistry state after its Enable switches)?
        [TestHook("GunPowdered.featureRunning")]
        static bool FeatureRunning(string id) { return ModInstaller.Current != null && ModInstaller.Current.Features.IsRunning(id); }

        /// Is the example tab registered in the KY hub right now (no stale tab after the feature stops)?
        [TestHook("GunPowdered.exampleTab")]
        static bool ExampleTab() { return global::KydlCore.Features.Hub.Contracts.KyHub.HasTab(Plugin.ModGuid, HubTabs.ExampleId); }

        /// EXAMPLE: the same path as the hub slider (dispatcher -> handler -> rules -> executor). Returns the response, e.g. "Success: clamped into range".
        [TestHook("GunPowdered.example.set")]
        static string ExampleSet(double value)
        {
            if (RuleLog.IsOn()) ModLog.Verbose($"ModTestHooks.ExampleSet(value={value})");
            if (ModInstaller.Current == null) return "Failed: mod not installed";
            { var setValue = ExampleCommands.SetValue(ModInstaller.Current.Deps.Commands, (float)value).ToString(); if (RuleLog.IsOn()) ModLog.Verbose($"ModTestHooks.ExampleSet: returns {setValue} (line 189)"); return setValue; }
        }

        /// Generates a real location (e.g. Crypt2, TrollCave02, MountainCave02, FireHole) several times through the game's own ZoneSystem.SpawnLocation (SpawnMode.Full), so the
        /// mod's placement patches run as in a real world. Returns "spawned N of M". Each copy is far from the others, in the interior band for dungeons.
        [TestHook("GunPowdered.spawnLocations")]
        static string SpawnLocations(string name, int count)
        {
            if (RuleLog.IsOn()) ModLog.Verbose($"ModTestHooks.SpawnLocations(name={name}, count={count})");
            var zs = ZoneSystem.instance;
            if (zs == null) { if (RuleLog.IsOn()) ModLog.Verbose($"ModTestHooks.SpawnLocations: returns \"FAIL: no ZoneSystem\" because zs == null (line 199)"); return "FAIL: no ZoneSystem"; }
            ZoneSystem.ZoneLocation loc = zs.m_locations.Find(l => l.m_prefabName == name);
            if (loc == null) { var spawnLocationsResult = "FAIL: no location " + name; if (RuleLog.IsOn()) ModLog.Verbose($"ModTestHooks.SpawnLocations: returns {spawnLocationsResult} because loc == null (line 201)"); return spawnLocationsResult; }
            if (loc.m_prefab != null) loc.m_prefab.Load();
            var method = HarmonyLib.AccessTools.Method(typeof(ZoneSystem), "SpawnLocation");
            if (method == null) { if (RuleLog.IsOn()) ModLog.Verbose($"ModTestHooks.SpawnLocations: returns \"FAIL: ZoneSystem.SpawnLocation not found\" because method == null (line 204)"); return "FAIL: ZoneSystem.SpawnLocation not found"; }
            var pars = method.GetParameters();
            bool interior = loc.m_prefab != null && loc.m_prefab.IsLoaded && loc.m_prefab.Asset.GetComponentInChildren<DungeonGenerator>(true) != null;
            int ok = 0;
            for (int i = 0; i < count; i++)
            {
                var args = new object[pars.Length];
                var pos = new UnityEngine.Vector3(-6000f + (i % 10) * 400f, interior ? 5000f : 40f, -6000f + (i / 10) * 400f);
                for (int p = 0; p < pars.Length; p++)
                {
                    var t = pars[p].ParameterType;
                    if (t == typeof(ZoneSystem.ZoneLocation)) args[p] = loc;
                    else if (t == typeof(int)) args[p] = 1000 + i;
                    else if (t == typeof(UnityEngine.Vector3)) args[p] = pos;
                    else if (t == typeof(UnityEngine.Quaternion)) args[p] = UnityEngine.Quaternion.identity;
                    else if (t == typeof(ZoneSystem.SpawnMode)) args[p] = ZoneSystem.SpawnMode.Full;
                    else if (t == typeof(System.Collections.Generic.List<UnityEngine.GameObject>)) args[p] = new System.Collections.Generic.List<UnityEngine.GameObject>();
                    else args[p] = pars[p].HasDefaultValue ? pars[p].DefaultValue : null;
                }
                if (method.Invoke(zs, args) != null) ok++;
            }
            string why = ok == 0 ? " (prefab loaded " + (loc.m_prefab != null && loc.m_prefab.IsLoaded) + ", valid " + (loc.m_prefab != null && loc.m_prefab.IsValid) + ", method returns " + method.ReturnType.Name + ", enabled " + loc.m_enable + ")" : "";
            { var spawnLocationsValue = "spawned " + ok + " of " + count + why; if (RuleLog.IsOn()) ModLog.Verbose($"ModTestHooks.SpawnLocations: returns {spawnLocationsValue} (line 226)"); return spawnLocationsValue; }
        }

        static int _spawnLeft;

        /// Like spawnLocations, but one copy at a time with the player standing at it (objects far from every player are never kept active): starts a coroutine, returns "started N".
        /// Poll GunPowdered.spawnLeft until it is 0; the player goes back to the arena afterwards.
        [TestHook("GunPowdered.spawnNear")]
        static string SpawnNear(string name, int count, double waitSeconds)
        {
            if (RuleLog.IsOn()) ModLog.Verbose($"ModTestHooks.SpawnNear(name={name}, count={count}, waitSeconds={waitSeconds})");
            if (_spawnLeft > 0) return "FAIL: a spawn run is still going (" + _spawnLeft + " left)";
            _spawnLeft = count;
            Plugin.Instance.StartCoroutine(SpawnNearRun(name, count, (float)waitSeconds));
            { var spawnNearResult = "started " + count; if (RuleLog.IsOn()) ModLog.Verbose($"ModTestHooks.SpawnNear: returns {spawnNearResult} (line 240)"); return spawnNearResult; }
        }

        [TestHook("GunPowdered.spawnLeft")]
        static int SpawnLeft() { return _spawnLeft; }

        static System.Collections.IEnumerator SpawnNearRun(string name, int count, float waitSeconds)
        {
            var zs = ZoneSystem.instance;
            ZoneSystem.ZoneLocation loc = zs != null ? zs.m_locations.Find(l => l.m_prefabName == name) : null;
            var method = HarmonyLib.AccessTools.Method(typeof(ZoneSystem), "SpawnLocation");
            if (loc == null || method == null) { ModLog.Warn("spawnNear: no location " + name + " or no SpawnLocation method"); _spawnLeft = 0; yield break; }
            if (loc.m_prefab != null) loc.m_prefab.Load();
            bool interior = loc.m_prefab != null && loc.m_prefab.IsLoaded && loc.m_prefab.Asset.GetComponentInChildren<DungeonGenerator>(true) != null;
            var info = HarmonyLib.Harmony.GetPatchInfo(method);
            if (info != null)
            {
                foreach (var pf in info.Prefixes) ModLog.Verbose("spawnNear: SpawnLocation prefix " + pf.owner + " " + pf.PatchMethod.DeclaringType.Name + "." + pf.PatchMethod.Name + " prio " + pf.priority);
                foreach (var pf in info.Postfixes) ModLog.Verbose("spawnNear: SpawnLocation postfix " + pf.owner + " " + pf.PatchMethod.DeclaringType.Name + "." + pf.PatchMethod.Name);
                foreach (var pf in info.Transpilers) ModLog.Verbose("spawnNear: SpawnLocation transpiler " + pf.owner + " " + pf.PatchMethod.DeclaringType.Name + "." + pf.PatchMethod.Name);
            }
            int made = 0;
            var start = Player.m_localPlayer != null ? Player.m_localPlayer.transform.position : UnityEngine.Vector3.zero;
            for (int i = 0; i < count; i++)
            {
                UnityEngine.Vector3 pos;
                if (interior)
                {
                    pos = new UnityEngine.Vector3(-3000f + i * 300f, 5000f, 3000f);
                    var player = Player.m_localPlayer;
                    if (player != null) player.transform.position = pos + UnityEngine.Vector3.up * 3f;
                }
                else
                {
                    // outdoor locations: on the flat arena ground beside the player, where the terrain collider exists (the floor ray of the placers needs it)
                    var around = start + new UnityEngine.Vector3(-30f + (i % 6) * 12f, 0f, 25f + (i / 6) * 14f);
                    float ground;
                    zs.GetGroundHeight(around, out ground);
                    pos = new UnityEngine.Vector3(around.x, ground, around.z);
                }
                yield return new UnityEngine.WaitForSeconds(1f);
                if (zs.TestSpawnLocation(name, pos, true)) made++;
                yield return new UnityEngine.WaitForSeconds(waitSeconds);
                _spawnLeft = count - i - 1;
            }
            ModLog.Verbose("spawnNear: " + name + " " + made + " of " + count + " created");
            _spawnLeft = 0;
            TestArena.MovePlayer();
        }

        /// How many live game objects have a prefab name starting with the given text (counts the deposits the placement patches made).
        [TestHook("GunPowdered.countObjects")]
        static int CountObjects(string prefix)
        {
            if (RuleLog.IsOn()) ModLog.Verbose($"ModTestHooks.CountObjects(prefix={prefix})");
            int n = 0;
            foreach (var view in UnityEngine.Object.FindObjectsByType<ZNetView>(UnityEngine.FindObjectsSortMode.None))
                if (view != null && view.gameObject.name.StartsWith(prefix)) n++;
            { var countObjectsResult = n; if (RuleLog.IsOn()) ModLog.Verbose($"ModTestHooks.CountObjects: returns {countObjectsResult} (line 298)"); return countObjectsResult; }
        }

        /// Is the guano deposit one of the vegetation entries of an alt biome called Bat Swamp (BatSwampPatch ran)? Returns the number of entries.
        [TestHook("GunPowdered.batSwampEntries")]
        static int BatSwampEntries()
        {
            if (RuleLog.IsOn()) ModLog.Verbose($"ModTestHooks.BatSwampEntries()");
            int n = 0;
            foreach (var list in ZoneSystem.instance.m_altBiomeLists)
                foreach (var alt in list.m_alts)
                    if (alt.m_name == "Bat Swamp") foreach (var v in alt.m_addVegetation) if (v.m_name == "GP_GuanoDeposit") n++;
            { var batSwampEntriesResult = n; if (RuleLog.IsOn()) ModLog.Verbose($"ModTestHooks.BatSwampEntries: returns {batSwampEntriesResult} (line 310)"); return batSwampEntriesResult; }
        }

        /// D-033: generates N real caves of one kind and goes in through each entrance like a player; poll caveRunLeft until 0, then read caveRunResult.
        [TestHook("GunPowdered.enterCaves")]
        static string EnterCaves(string name, int count) { return CaveEntryRun.Start(name, count); }

        [TestHook("GunPowdered.caveRunLeft")]
        static int CaveRunLeft() { return CaveEntryRun.Left; }

        /// "<name>: caves N, entrance E, entered T of E, filled F, planned P, placed Q" (filled / planned / placed count since the game started).
        [TestHook("GunPowdered.caveRunResult")]
        static string CaveRunResult() { return CaveEntryRun.Result(); }

        /// "ok" when the last cave run entered every cave and placed every planned deposit, else "bad: <first problem>".
        [TestHook("GunPowdered.caveRunVerdict")]
        static string CaveRunVerdict() { return CaveEntryRun.Verdict(); }

        /// EXAMPLE: the current value.
        [TestHook("GunPowdered.example.value")]
        static double ExampleValue() { return ExampleFeature.Instance != null ? ExampleFeature.Instance.Value : double.NaN; }
    }
}
