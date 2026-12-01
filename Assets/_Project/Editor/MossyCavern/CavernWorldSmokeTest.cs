using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace MossyCavern.Editor
{
    public static class CavernWorldSmokeTest
    {
        [Serializable] public class Check { public string name; public bool passed; public string detail; }
        [Serializable] public class Report { public string status = "not_started"; public List<Check> checks = new List<Check>(); }
        private static Report report = new Report();
        private static CavernWorldManager world;
        private static CavernPlayerController player;
        private static CavernCombat combat;
        private static CavernHealth health;
        private static WaypointFollower[] followers;
        private static WaypointFollower elevator;
        private static SceneTransitionTrigger forward;
        private static SceneTransitionTrigger back;
        private static Vector2[] positions;
        private static Vector2 shotDirection;
        private static CavernProjectile shot;
        private static Vector2 predictedImpact;
        private static Vector2 impact;
        private static bool impacted;
        private static int phase;
        private static float enteredAt;
        private static double startedAt;
        private static bool oldBackground;

        public static string Start()
        {
            if (!Application.isPlaying || report.status == "running") throw new InvalidOperationException("Enter Play Mode; run only one test at a time.");
            world = UnityEngine.Object.FindAnyObjectByType<CavernWorldManager>();
            if (world == null) throw new InvalidOperationException("Open MossyCavernWorld.unity.");
            player = world.session.player; combat = player.GetComponent<CavernCombat>(); health = player.GetComponent<CavernHealth>();
            followers = world.transform.root.GetComponentsInChildren<WaypointFollower>();
            elevator = followers.First(f => f.name == "Vertical waypoint elevator");
            forward = UnityEngine.Object.FindObjectsByType<SceneTransitionTrigger>().First(t => t.sourceZone == 0);
            back = UnityEngine.Object.FindObjectsByType<SceneTransitionTrigger>().First(t => t.sourceZone == 1 && t.destinationZone == 0);
            report = new Report { status = "running" };
            oldBackground = Application.runInBackground;
            Application.runInBackground = true;
            player.automationEnabled = true; player.automationMove = 0f;
            startedAt = EditorApplication.timeSinceStartup;
            EditorApplication.update += Tick; Application.logMessageReceived += OnLog;
            Enter(0);
            return "Started two-zone waypoint, ballistic puzzle and persistence checks.";
        }

        public static string Status() => JsonUtility.ToJson(report, true);
        private static void Enter(int value) { phase = value; enteredAt = Time.time; }
        private static void Record(string name, bool passed, string detail)
            => report.checks.Add(new Check { name = name, passed = passed, detail = detail });
        private static void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                Record("runtime_error", false, message);
        }

        private static void Tick()
        {
            if (!Application.isPlaying || world == null) { Finish("interrupted"); return; }
            if (EditorApplication.timeSinceStartup - startedAt > 100d)
            { Record("timeout", false, "phase=" + phase); Finish("failed"); return; }
            try
            {
                float elapsed = Time.time - enteredAt;
                switch (phase)
                {
                    case 0:
                        if (world.session.ControlsLocked && elapsed < 6f) break;
                        world.session.Restart();
                        Record("three_named_zones", world.zones.Length == 3 && world.zones[0].name == "Level_01_Entrance"
                            && world.zones[1].name == "Level_02_DeepCavern" && world.zones[2].name == "Level_03_CrystalRuins", string.Join(", ", world.zones.Select(z => z.name)));
                        Record("waypoint_transform_links", followers.Length == 10 && followers.All(f => f.path != null && f.path.points.Length >= 2
                            && f.path.points.All(p => p != null && p.IsChildOf(f.path.transform))), "followers=" + followers.Length);
                        var upperSlimes = world.zones[0].GetComponentsInChildren<EnemySlime>();
                        Record("entrance_upper_horizontal_patrols", upperSlimes.Length == 2 && upperSlimes.All(s => {
                            var p = s.GetComponent<WaypointFollower>().path;
                            return p.points.Length == 2 && Mathf.Abs(p.points[0].position.y - p.points[1].position.y) < 0.01f && p.points[0].position.y > 2f;
                        }), "Two A-B patrols on upper galleries.");
                        Record("vertical_elevator_links", elevator.path.points.Length == 2
                            && Mathf.Abs(elevator.path.points[0].position.x - elevator.path.points[1].position.x) < 0.01f
                            && elevator.path.points[1].position.y - elevator.path.points[0].position.y > 3f, "Low gallery to upper exit.");
                        var ferries = world.zones[1].GetComponentsInChildren<WaypointFollower>().Where(f => f.carryRiders).ToArray();
                        Record("deep_continuous_multisegment_loops", ferries.Length == 2 && ferries.All(f => !f.path.pingPong
                            && f.path.points.Length >= 3 && f.path.points.Select(p => p.position.y).Distinct().Count() > 1), "Two 4-point loops, L and diagonal.");
                        // Unity strips scene prefab connection metadata in Play Mode.
                        // Instance links are inspected in Edit Mode; runtime checks the asset contract.
                        var portalAsset = AssetDatabase.LoadAssetAtPath<GameObject>(CavernLevelBuilder.Root + "/Prefabs/SceneTransitionTrigger.prefab");
                        Record("transition_prefab_and_trigger_contract", portalAsset != null && portalAsset.GetComponent<SceneTransitionTrigger>() != null
                            && portalAsset.GetComponent<BoxCollider2D>().isTrigger
                            && forward.GetComponent<BoxCollider2D>().isTrigger && back.GetComponent<BoxCollider2D>().isTrigger,
                            "SceneTransitionTrigger prefab, Rigidbody2D-compatible triggers.");
                        Record("locked_portal_rejects_transition", !world.TryTransition(forward, player) && world.CurrentZoneIndex == 0,
                            "The puzzle is required even if the geometry is bypassed.");
                        positions = followers.Select(f => (Vector2)f.transform.position).ToArray();
                        Enter(1);
                        break;
                    case 1:
                        if (elapsed < 1f) break;
                        Record("seven_followers_move_in_play_mode", followers.Select((f, i) => Vector2.Distance(f.transform.position, positions[i]) > 0.05f).All(v => v),
                            string.Join(", ", followers.Select(f => f.name)));
                        elevator.ResetState();
                        player.Teleport((Vector2)elevator.transform.position + Vector2.up * 0.72f);
                        Enter(2);
                        break;
                    case 2:
                        if (elapsed < 2f) break;
                        Record("vertical_elevator_carries_player", player.IsGrounded && player.transform.position.y > 3.5f
                            && Mathf.Abs(player.transform.position.y - elevator.transform.position.y - 0.72f) < 0.18f,
                            "player=" + player.transform.position + ", elevator=" + elevator.transform.position);
                        player.Teleport(new Vector2(21.5f, 4.92f));
                        player.SetFacing(1f);
                        Enter(3);
                        break;
                    case 3:
                        if (elapsed < 0.15f) break;
                        Vector2 direct = ((Vector2)world.entranceSwitch.transform.position - (Vector2)player.transform.position).normalized;
                        combat.predictor.Predict(Origin(direct), direct * combat.launchSpeed);
                        Record("cover_blocks_direct_shot", combat.predictor.PredictedHit != null && combat.predictor.PredictedHit.name.Contains("Ballistic cover"),
                            combat.predictor.PredictedHit != null ? combat.predictor.PredictedHit.name : "no collision");
                        Record("projectile_only_switch", world.entranceSwitch.GetComponent<CavernHealth>() == null
                            && world.entranceSwitch.GetComponent<CavernInteractable>() == null && !world.entranceSwitch.ReceiveProjectile(null),
                            "No health/melee or E interaction entry point.");
                        combat.TryMelee();
                        Enter(4);
                        break;
                    case 4:
                        if (elapsed < 0.2f) break;
                        Record("melee_does_not_unlock_door", !world.entranceSwitch.Activated && !world.entranceSwitch.door.IsOpen, "Mossy_Door remains closed.");
                        bool found = FindBallisticSolution(out shotDirection);
                        Record("predictor_finds_high_arc_behind_cover", found, "direction=" + shotDirection);
                        if (!found) { Finish("failed"); break; }
                        combat.automationAim = true; combat.automationDirection = shotDirection;
                        shot = combat.TryShoot(shotDirection);
                        predictedImpact = combat.LastShotPrediction[combat.LastShotPrediction.Length - 1];
                        impacted = false;
                        shot.Impacted += p => { impact = p; impacted = true; };
                        Enter(5);
                        break;
                    case 5:
                        if (elapsed < 1.6f) break;
                        Record("physical_orb_activates_target", world.entranceSwitch.Activated && world.entranceSwitch.ProjectileHits == 1,
                            "projectile_hits=" + world.entranceSwitch.ProjectileHits);
                        Record("organic_door_unlocked", world.entranceSwitch.door.IsOpen && !world.entranceSwitch.door.organicBarrier.activeSelf,
                            "Collider and barrier visuals removed.");
                        Record("predicted_puzzle_impact_matches_actual", impacted && Vector2.Distance(predictedImpact, impact) < 0.025f,
                            "predicted=" + predictedImpact + ", actual=" + impact + ", error_m=" + Vector2.Distance(predictedImpact, impact).ToString("F6"));
                        Record("aim_line_visible", combat.predictor.line.enabled && combat.predictor.line.positionCount > 8, "points=" + combat.predictor.line.positionCount);
                        combat.automationAim = false;
                        health.TryDamage(2, Vector2.zero, true);
                        Enter(6);
                        break;
                    case 6:
                        if (elapsed < 0.3f) break;
                        player.Teleport(new Vector2(28.5f, 4.92f));
                        player.SetFacing(1f);
                        Record("dash_before_portal", player.RequestDash(), "Starting a real dash into the BoxCollider2D portal.");
                        Enter(7);
                        break;
                    case 7:
                        if (elapsed < 0.25f) break;
                        Record("trigger_enters_deep_zone", world.CurrentZoneIndex == 1 && world.TransitionCount == 1 && world.DeepCavernVisited,
                            "zone=" + world.CurrentZoneIndex + ", transitions=" + world.TransitionCount);
                        Record("health_persists_forward", health.Current == 3, "hp=" + health.Current);
                        Record("same_player_and_cooldown_persist", world.session.player == player && player.DashCooldownRemaining > 0.4f,
                            "dash_remaining=" + player.DashCooldownRemaining);
                        Record("facing_and_iframes_persist", player.Facing == 1 && health.IsInvulnerable,
                            "facing=" + player.Facing + ", invulnerable=" + health.IsInvulnerable);
                        Record("deep_checkpoint_and_camera", world.session.spawnPoint == world.zones[1].checkpoint && world.session.followCamera.minX == 54f,
                            "checkpoint=" + world.session.spawnPoint.position);
                        Enter(8);
                        break;
                    case 8:
                        if (elapsed < 1f) break;
                        Record("arrival_does_not_bounce_back", world.CurrentZoneIndex == 1 && world.TransitionCount == 1, "Arrival is outside the return trigger.");
                        player.Teleport(new Vector2(48.8f, 0.82f), false);
                        Enter(9);
                        break;
                    case 9:
                        if (elapsed < 0.2f) break;
                        Record("return_trigger_and_health_persist", world.CurrentZoneIndex == 0 && world.TransitionCount == 2 && health.Current == 3,
                            "zone=" + world.CurrentZoneIndex + ", hp=" + health.Current);
                        Record("puzzle_progress_persists_on_return", world.entranceSwitch.Activated && world.entranceSwitch.door.IsOpen && world.DeepCavernVisited,
                            "Door remains open; visited flag preserved.");
                        Enter(10);
                        break;
                    case 10:
                        if (elapsed < 0.9f) break;
                        player.Teleport(new Vector2(29.7f, 4.92f), false);
                        Enter(11);
                        break;
                    case 11:
                        if (elapsed < 0.2f) break;
                        Record("reenter_deep_without_resolving_puzzle", world.CurrentZoneIndex == 1 && world.TransitionCount == 3 && health.Current == 3,
                            "zone=" + world.CurrentZoneIndex + ", hp=" + health.Current);
                        player.Teleport(new Vector2(64f, -0.15f));
                        Enter(12);
                        break;
                    case 12:
                        if (elapsed < 0.2f) break;
                        Record("acid_respawns_in_current_zone", world.CurrentZoneIndex == 1 && health.Current == 2
                            && Mathf.Abs(player.transform.position.x - world.zones[1].checkpoint.position.x) < 0.25f,
                            "player=" + player.transform.position + ", hp=" + health.Current);
                        health.TryDamage(99, Vector2.zero, true);
                        Record("death_keeps_zone_and_progress", health.Current == 5 && world.CurrentZoneIndex == 1 && world.entranceSwitch.Activated,
                            "Full health at deep checkpoint; solved puzzle retained.");
                        world.session.Restart();
                        Enter(13);
                        break;
                    case 13:
                        if (elapsed < 0.15f) break;
                        Record("restart_resets_expedition", world.CurrentZoneIndex == 0 && world.TransitionCount == 0 && !world.DeepCavernVisited && !world.CrystalRuinsVisited
                            && !world.entranceSwitch.Activated && !world.entranceSwitch.door.IsOpen && health.Current == 5,
                            "R resets zones, health, door, visited flag, patrols and cooldowns.");
                        Finish(report.checks.All(c => c.passed) ? "passed" : "failed");
                        break;
                }
            }
            catch (Exception error) { Record("test_exception", false, error.ToString()); Finish("failed"); }
        }

        private static Vector2 Origin(Vector2 direction) => (Vector2)player.transform.position
            + new Vector2(direction.x * 0.58f, 0.12f + direction.y * 0.18f);

        public static bool FindBallisticSolution(out Vector2 direction)
        {
            direction = Vector2.zero;
            for (int angle = 55; angle <= 85; angle++)
            {
                Vector2 candidate = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
                combat.predictor.Predict(Origin(candidate), candidate * combat.launchSpeed);
                if (combat.predictor.PredictedHit != null && combat.predictor.PredictedHit.GetComponent<CavernProjectileSwitch>() == world.entranceSwitch)
                { direction = candidate; return true; }
            }
            return false;
        }

        private static void Finish(string status)
        {
            EditorApplication.update -= Tick; Application.logMessageReceived -= OnLog;
            if (player != null) { player.automationEnabled = false; player.automationMove = 0f; }
            if (combat != null) combat.automationAim = false;
            Application.runInBackground = oldBackground;
            report.status = status;
            Directory.CreateDirectory("Captures/MossyCavern");
            File.WriteAllText("Captures/MossyCavern/WorldSmokeTest.json", Status());
        }
    }
}
