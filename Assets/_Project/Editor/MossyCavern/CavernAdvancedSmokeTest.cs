using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace MossyCavern.Editor
{
    public static class CavernAdvancedSmokeTest
    {
        [Serializable] public class Result { public string name; public bool passed; public string detail; }
        [Serializable] public class Report { public string status = "not_started"; public List<Result> checks = new List<Result>(); }
        private static Report report = new Report();
        private static CavernGameSession session;
        private static CavernPlayerController player;
        private static CavernCombat combat;
        private static CavernHealth health;
        private static Rigidbody2D body;
        private static WaypointFollower[] followers;
        private static Vector2[] previousPositions;
        private static EnemySlime enemy;
        private static CavernBreakable rock;
        private static WaypointFollower support;
        private static CavernProjectile shot;
        private static Vector2[] forecast;
        private static float initialRelativeX;
        private static float previousVelocity;
        private static Vector2 before;
        private static float enteredAt;
        private static double startedAt;
        private static int phase;
        private static bool oldBackground;
        private static Vector2 expectedImpact;
        private static Vector2 actualImpact;
        private static bool receivedImpact;

        public static string Start()
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Enter Play Mode first.");
            if (report.status == "running") throw new InvalidOperationException("Test already running.");
            session = UnityEngine.Object.FindAnyObjectByType<CavernGameSession>();
            player = session.player;
            combat = player.GetComponent<CavernCombat>();
            health = player.GetComponent<CavernHealth>();
            body = player.GetComponent<Rigidbody2D>();
            followers = UnityEngine.Object.FindObjectsByType<WaypointFollower>();
            enemy = GameObject.Find("EnemySlime - West").GetComponent<EnemySlime>();
            rock = GameObject.Find("Breakable moss stone 01").GetComponent<CavernBreakable>();
            report = new Report { status = "running" };
            oldBackground = Application.runInBackground;
            Application.runInBackground = true;
            startedAt = EditorApplication.timeSinceStartup;
            player.automationEnabled = true;
            player.automationMove = 0f;
            EditorApplication.update += Tick;
            Application.logMessageReceived += OnLog;
            Enter(0);
            return "Started advanced Play Mode verification.";
        }

        public static string Status() => JsonUtility.ToJson(report, true);
        private static void Enter(int next) { phase = next; enteredAt = Time.time; }
        private static void Record(string name, bool passed, string detail)
            => report.checks.Add(new Result { name = name, passed = passed, detail = detail });
        private static void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) Record("runtime_error", false, message);
        }

        private static void Tick()
        {
            if (!Application.isPlaying || player == null) { Finish("interrupted"); return; }
            if (EditorApplication.timeSinceStartup - startedAt > 90) { Record("timeout", false, "phase=" + phase); Finish("failed"); return; }
            try
            {
                float elapsed = Time.time - enteredAt;
                switch (phase)
                {
                    case 0:
                        if (session.ControlsLocked && elapsed < 6f) break;
                        session.Restart();
                        Enter(1);
                        break;
                    case 1:
                        if (elapsed < 0.3f) break;
                        Record("grounded_start", player.IsGrounded, player.transform.position.ToString());
                        player.automationJump = true;
                        Enter(2);
                        break;
                    case 2:
                        if (elapsed < 0.18f) break;
                        before = player.transform.position;
                        player.automationJump = true;
                        Enter(3);
                        break;
                    case 3:
                        if (elapsed < 0.12f) break;
                        Record("double_jump", !player.IsGrounded && player.AirJumpsRemaining == 0 && body.linearVelocity.y > 6f && player.transform.position.y > before.y + 0.5f, body.linearVelocity.ToString());
                        previousVelocity = body.linearVelocity.y;
                        player.automationJump = true;
                        Enter(4);
                        break;
                    case 4:
                        if (elapsed < 0.12f) break;
                        Record("third_jump_rejected", body.linearVelocity.y < previousVelocity - 1f, body.linearVelocity.ToString());
                        // Isolate the dash distance test from ground patrol contact.
                        player.Teleport(new Vector2(0.8f, 4f));
                        player.automationMove = 1f;
                        Enter(5);
                        break;
                    case 5:
                        if (elapsed < 0.25f) break;
                        before = body.position;
                        Record("dash_requested", player.RequestDash(), "cooldown=" + player.DashCooldownRemaining);
                        Enter(6);
                        break;
                    case 6:
                        if (elapsed < 0.06f) break;
                        Record("dash_velocity_and_gravity", player.IsDashing && body.linearVelocity.x > 15f && body.gravityScale == 0f, body.linearVelocity.ToString());
                        Record("dash_invulnerability", !health.TryDamage(1, Vector2.left * 5f) && health.Current == 5, "hp=" + health.Current);
                        Record("dash_cooldown", !player.RequestDash() && player.DashCooldownRemaining > 0f, player.DashCooldownRemaining.ToString());
                        Enter(7);
                        break;
                    case 7:
                        if (elapsed < 0.24f) break;
                        Record("dash_end_restores_gravity", !player.IsDashing && Mathf.Abs(body.gravityScale - 2.7f) < 0.01f && body.position.x > before.x + 2f,
                            body.position + ", gravity=" + body.gravityScale + ", delta_x=" + (body.position.x - before.x));
                        player.automationMove = 0f;
                        player.Teleport(session.spawnPoint.position);
                        health.Restore();
                        bool damage = health.TryDamage(1, new Vector2(4f, 3f));
                        Record("health_and_hit_iframes", damage && health.Current == 4 && !health.TryDamage(1, Vector2.zero), "hp=" + health.Current);
                        Enter(8);
                        break;
                    case 8:
                        if (elapsed < 0.08f) break;
                        Record("knockback_preserved", body.linearVelocity.x > 3.5f, body.linearVelocity.ToString());
                        health.Restore(); player.Teleport(session.spawnPoint.position);
                        previousPositions = followers.Select(f => (Vector2)f.transform.position).ToArray();
                        Enter(9);
                        break;
                    case 9:
                        if (elapsed < 0.8f) break;
                        bool moved = followers.Select((f, i) => Vector2.Distance(f.transform.position, previousPositions[i]) > 0.04f).All(x => x);
                        Record("all_five_waypoint_followers", moved, string.Join(", ", followers.Select(f => f.name)));
                        bool oriented = followers.Where(f => f.facingSprite != null && Mathf.Abs(f.StepDelta.x) > 0.0001f).All(f => f.facingSprite.flipX == (f.StepDelta.x < 0f));
                        Record("slime_orientation", oriented, "Sprite direction follows route velocity.");
                        support = followers.First(f => f.name == "Step 02 - above thorns");
                        player.Teleport((Vector2)support.transform.position + Vector2.up * 0.74f);
                        initialRelativeX = body.position.x - support.transform.position.x;
                        Enter(10);
                        break;
                    case 10:
                        if (elapsed < 0.65f) break;
                        Record("moving_platform_carries_player", player.IsGrounded && Mathf.Abs(body.position.x - support.transform.position.x - initialRelativeX) < 0.25f,
                            "player=" + body.position + ", platform=" + support.transform.position);
                        enemy.GetComponent<WaypointFollower>().paused = true;
                        health.Restore(); health.GrantInvulnerability(20f);
                        player.Teleport((Vector2)enemy.transform.position + new Vector2(-0.95f, 0.33f));
                        player.SetFacing(1f);
                        Record("melee_started", combat.TryMelee(), "Temporary collider + query window.");
                        Enter(11);
                        break;
                    case 11:
                        if (elapsed < 0.22f) break;
                        Record("melee_damage_once_per_swing", enemy.GetComponent<CavernHealth>().Current == 2 && !combat.meleeHitbox.enabled,
                            "enemy_hp=" + enemy.GetComponent<CavernHealth>().Current);
                        player.Teleport((Vector2)enemy.transform.position + new Vector2(-2.3f, 0.33f));
                        var aimedShot = combat.TryShoot((Vector2)enemy.transform.position - (Vector2)player.transform.position);
                        expectedImpact = combat.LastShotPrediction[combat.LastShotPrediction.Length - 1];
                        receivedImpact = false;
                        aimedShot.Impacted += point => { actualImpact = point; receivedImpact = true; };
                        Enter(12);
                        break;
                    case 12:
                        if (elapsed < 0.75f) break;
                        Record("projectile_damage_and_enemy_death", enemy.GetComponent<CavernHealth>().IsDead && !enemy.gameObject.activeSelf,
                            "enemy_hp=" + enemy.GetComponent<CavernHealth>().Current + ", active=" + enemy.gameObject.activeSelf);
                        Record("predicted_impact_matches_collision", receivedImpact && Vector2.Distance(expectedImpact, actualImpact) < 0.025f,
                            "predicted=" + expectedImpact + ", actual=" + actualImpact + ", error_m=" + Vector2.Distance(expectedImpact, actualImpact).ToString("F6"));
                        player.Teleport(new Vector2(0.8f, 4f));
                        player.enabled = false;
                        body.simulated = false;
                        before = body.position;
                        float routeTime = support.Elapsed;
                        combat.predictor.Predict(new Vector2(1f, 4f), new Vector2(8f, 2f));
                        Record("prediction_isolated_from_gameplay", body.position == before && support.Elapsed == routeTime, "Local PhysicsScene2D only.");
                        shot = combat.TryShoot(new Vector2(1f, 0.25f));
                        forecast = combat.LastShotPrediction;
                        combat.automationAim = true;
                        combat.automationDirection = new Vector2(1f, 0.25f);
                        Enter(13);
                        break;
                    case 13:
                        if (elapsed < 0.24f) break;
                        int samples = shot != null ? Mathf.Min(shot.FlightSamples.Count, forecast.Length) : 0;
                        float maximumError = 0f;
                        for (int i = 0; i < samples; i++) maximumError = Mathf.Max(maximumError, Vector2.Distance(shot.FlightSamples[i], forecast[i]));
                        Record("physical_trajectory_matches_real_projectile", samples >= 8 && maximumError < 0.003f, "samples=" + samples + ", max_error_m=" + maximumError.ToString("F6"));
                        Record("trajectory_line_and_marker", combat.predictor.line.enabled && combat.predictor.line.positionCount > 8 && combat.predictor.impactMarker.gameObject.activeInHierarchy,
                            "points=" + combat.predictor.line.positionCount);
                        combat.automationAim = false;
                        if (shot != null) UnityEngine.Object.Destroy(shot.gameObject);
                        player.enabled = true; body.simulated = true;
                        player.Teleport(new Vector2(14.9f, 0.72f)); player.SetFacing(1f);
                        combat.TryMelee();
                        Enter(14);
                        break;
                    case 14:
                        if (elapsed < 0.4f) break;
                        Record("breakable_first_hit", rock.GetComponent<CavernHealth>().Current == 1, "rock_hp=" + rock.GetComponent<CavernHealth>().Current);
                        combat.TryMelee();
                        Enter(15);
                        break;
                    case 15:
                        if (elapsed < 0.22f) break;
                        Record("breakable_destroyed", !rock.gameObject.activeSelf, "active=" + rock.gameObject.activeSelf);
                        player.Teleport(new Vector2(23f, 1.42f));
                        var rune = UnityEngine.Object.FindAnyObjectByType<CavernInteractable>();
                        Record("interaction_range", !rune.Interact(Vector2.zero), "Rejects activation from outside interaction radius.");
                        Record("rune_opens_barrier", rune.Interact(player.transform.position) && rune.Activated && !rune.barrier.activeSelf, rune.Prompt);
                        health.Restore();
                        var contactEnemy = GameObject.Find("EnemySlime - Central");
                        player.Teleport((Vector2)contactEnemy.transform.position + Vector2.up * 0.33f);
                        Enter(16);
                        break;
                    case 16:
                        if (elapsed < 0.12f) break;
                        Record("slime_contact_damage", health.Current == 4 && health.IsInvulnerable, "hp=" + health.Current);
                        enemy.GetComponent<WaypointFollower>().paused = false;
                        session.Restart();
                        Enter(17);
                        break;
                    case 17:
                        if (elapsed < 0.3f) break;
                        var resetRune = UnityEngine.Object.FindAnyObjectByType<CavernInteractable>();
                        Record("restart_restores_world", health.Current == 5 && rock.gameObject.activeSelf && enemy.gameObject.activeSelf
                            && !resetRune.Activated && resetRune.barrier.activeSelf && player.DashCooldownRemaining == 0f, "Health, enemies, rocks, paths, switch and cooldowns reset.");
                        health.TryDamage(99, Vector2.zero, true);
                        Record("lethal_damage_respawns_with_full_health", session.RespawnCount == 1 && health.Current == health.maxHealth,
                            "hp=" + health.Current + ", respawns=" + session.RespawnCount);
                        session.Restart();
                        combat.predictor.enabled = false;
                        Enter(18);
                        break;
                    case 18:
                        if (elapsed < 0.15f) break;
                        int remainingWorlds = 0;
                        for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
                            if (UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).name.StartsWith("CavernPrediction_")) remainingWorlds++;
                        Record("prediction_world_cleanup", remainingWorlds == 0, "Remaining local prediction scenes=" + remainingWorlds);
                        combat.predictor.enabled = true;
                        combat.predictor.Predict(new Vector2(1f, 4f), new Vector2(8f, 2f));
                        Record("prediction_can_recreate_after_cleanup", combat.predictor.PointCount > 8, "points=" + combat.predictor.PointCount);
                        Finish(report.checks.All(c => c.passed) ? "passed" : "failed");
                        break;
                }
            }
            catch (Exception error) { Record("test_exception", false, error.ToString()); Finish("failed"); }
        }

        private static void Finish(string status)
        {
            EditorApplication.update -= Tick;
            Application.logMessageReceived -= OnLog;
            if (player != null) { player.enabled = true; player.automationEnabled = false; player.automationMove = 0f; }
            if (body != null) body.simulated = true;
            if (combat != null) combat.automationAim = false;
            if (enemy != null) enemy.GetComponent<WaypointFollower>().paused = false;
            Application.runInBackground = oldBackground;
            report.status = status;
            Directory.CreateDirectory("Captures/MossyCavern");
            File.WriteAllText("Captures/MossyCavern/AdvancedSmokeTest.json", Status());
        }
    }
}
