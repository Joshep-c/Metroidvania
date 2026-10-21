using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Playables;

namespace MossyCavern.Editor
{
    // Real Play Mode frames and Physics2D, not transform-only simulations.
    public static class CavernSmokeTest
    {
        [Serializable] public class Check { public string name; public bool passed; public string detail; }
        [Serializable] public class Report { public string status; public List<Check> checks = new List<Check>(); }
        private static Report report = new Report { status = "not_started" };
        private static CavernGameSession session;
        private static CavernPlayerController player;
        private static int phase;
        private static float enteredAt;
        private static Vector2 before;
        private static int deathsBefore;
        private static bool oldRunInBackground;
        private static int routeIndex;
        private static bool routeStarted;
        private static readonly Vector3[] Route = {
            // x, landing surface y, jump (1) or walk (0).
            new Vector3(2.7f, 0f, 0f), new Vector3(5.5f, 1.4f, 1f),
            new Vector3(8.8f, 2.45f, 1f), new Vector3(9.8f, 2.45f, 0f),
            new Vector3(12.9f, 3.5f, 1f), new Vector3(13.9f, 3.5f, 0f),
            new Vector3(18.2f, 1.5f, 1f), new Vector3(19.15f, 1.5f, 0f),
            new Vector3(23.2f, 0.7f, 1f), new Vector3(28.2f, 0.7f, 0f)
        };

        public static string Start()
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Enter Play Mode first.");
            if (report.status == "running") throw new InvalidOperationException("Smoke test already running.");
            session = UnityEngine.Object.FindAnyObjectByType<CavernGameSession>();
            if (session == null) throw new InvalidOperationException("Open the playable cavern scene.");
            player = session.player;
            report = new Report { status = "running" };
            oldRunInBackground = Application.runInBackground;
            Application.runInBackground = true;
            player.automationEnabled = true;
            player.automationMove = 0f;
            Enter(0);
            Application.logMessageReceived += OnLog;
            EditorApplication.update += Tick;
            return "Started: intro, grounding, movement, animations, jump, hazards, goal, restart and full route.";
        }

        public static string Status() => JsonUtility.ToJson(report, true);

        private static void Enter(int next) { phase = next; enteredAt = Time.time; }
        private static void CheckResult(string name, bool passed, string detail)
            => report.checks.Add(new Check { name = name, passed = passed, detail = detail });
        private static void OnLog(string condition, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                CheckResult("runtime_console", false, condition);
        }

        private static void Tick()
        {
            if (!Application.isPlaying || player == null) { Finish("interrupted"); return; }
            try
            {
                float elapsed = Time.time - enteredAt;
                switch (phase)
                {
                    case 0:
                        if (session.ControlsLocked && elapsed < 7f) break;
                        var gate = GameObject.Find("Exit Gate Motion").transform;
                        CheckResult("timeline_playback", Mathf.Abs(gate.localPosition.y - 4.4f) < 0.03f, gate.localPosition.ToString());
                        session.Restart();
                        Enter(1);
                        break;
                    case 1:
                        if (elapsed < 0.35f) break;
                        CheckResult("ground_and_idle", player.IsGrounded && player.animator.GetCurrentAnimatorStateInfo(0).IsName("Idle"), player.transform.position.ToString());
                        before = player.transform.position;
                        player.automationMove = 1f;
                        Enter(2);
                        break;
                    case 2:
                        if (elapsed < 0.45f) break;
                        CheckResult("move_right_and_run", player.transform.position.x > before.x + 1.8f && player.animator.GetCurrentAnimatorStateInfo(0).IsName("Run"), player.transform.position.ToString());
                        before = player.transform.position;
                        player.automationMove = 0f;
                        player.automationJump = true;
                        Enter(3);
                        break;
                    case 3:
                        if (elapsed < 0.25f) break;
                        CheckResult("jump_and_animation", player.transform.position.y > before.y + 1f && !player.IsGrounded && player.animator.GetCurrentAnimatorStateInfo(0).IsName("Jump"), player.transform.position.ToString());
                        Enter(4);
                        break;
                    case 4:
                        if (elapsed < 1f) break;
                        CheckResult("landing", player.IsGrounded, player.transform.position.ToString());
                        player.Teleport(new Vector2(15f, 0.85f));
                        before = player.transform.position;
                        player.automationMove = -1f;
                        Enter(5);
                        break;
                    case 5:
                        if (elapsed < 0.4f) break;
                        CheckResult("move_left_and_flip", player.transform.position.x < before.x - 1.5f && player.visual.flipX, player.transform.position.ToString());
                        player.automationMove = 0f;
                        deathsBefore = session.RespawnCount;
                        player.Teleport(new Vector2(9f, -0.3f));
                        Enter(6);
                        break;
                    case 6:
                        if (elapsed < 0.5f) break;
                        CheckResult("thorn_respawn", session.RespawnCount > deathsBefore && Mathf.Abs(player.transform.position.x - session.spawnPoint.position.x) < 0.2f, "respawns=" + session.RespawnCount);
                        deathsBefore = session.RespawnCount;
                        player.Teleport(new Vector2(21f, -5.5f));
                        Enter(7);
                        break;
                    case 7:
                        if (elapsed < 0.65f) break;
                        CheckResult("fall_respawn", session.RespawnCount > deathsBefore, "respawns=" + session.RespawnCount);
                        player.Teleport(new Vector2(28.2f, 1.6f));
                        Enter(8);
                        break;
                    case 8:
                        if (elapsed < 0.4f) break;
                        CheckResult("goal_and_completion_ui", session.Completed && session.completionPanel.activeSelf, "completed=" + session.Completed);
                        session.Restart();
                        Enter(9);
                        break;
                    case 9:
                        if (elapsed < 0.4f) break;
                        CheckResult("restart", !session.Completed && !session.completionPanel.activeSelf && player.IsGrounded && session.RespawnCount == 0, player.transform.position.ToString());
                        routeIndex = 0;
                        routeStarted = false;
                        Enter(10);
                        break;
                    case 10:
                        TickRoute();
                        break;
                }
            }
            catch (Exception exception)
            {
                CheckResult("test_exception", false, exception.ToString());
                Finish("failed");
            }
        }

        private static void TickRoute()
        {
            if (routeIndex >= Route.Length)
            {
                CheckResult("complete_playable_route", session.Completed && session.RespawnCount == 0, "spawn -> 4 platforms -> 2 thorn pits -> goal; respawns=" + session.RespawnCount);
                Finish(report.checks.All(c => c.passed) ? "passed" : "failed");
                return;
            }
            var step = Route[routeIndex];
            if (!routeStarted)
            {
                if (!player.IsGrounded) return;
                routeStarted = true;
                enteredAt = Time.time;
                if (step.z > 0f) player.automationJump = true;
            }
            float delta = step.x - player.transform.position.x;
            player.automationMove = Mathf.Abs(delta) > 0.11f ? Mathf.Sign(delta) : 0f;
            float elapsed = Time.time - enteredAt;
            if (elapsed > 0.22f && Mathf.Abs(delta) < 0.18f && player.IsGrounded && Mathf.Abs(player.transform.position.y - (step.y + 0.71f)) < 0.2f)
            {
                CheckResult("route_step_" + routeIndex, true, player.transform.position.ToString());
                routeIndex++;
                routeStarted = false;
                player.automationMove = 0f;
            }
            else if (session.Completed && routeIndex == Route.Length - 1)
            {
                routeIndex++;
            }
            else if (elapsed > 5f || session.RespawnCount > 0)
            {
                CheckResult("route_step_" + routeIndex, false, "target=" + step + ", actual=" + player.transform.position + ", respawns=" + session.RespawnCount);
                Finish("failed");
            }
        }

        private static void Finish(string status)
        {
            EditorApplication.update -= Tick;
            Application.logMessageReceived -= OnLog;
            if (player != null) { player.automationEnabled = false; player.automationMove = 0f; }
            Application.runInBackground = oldRunInBackground;
            report.status = status;
        }
    }
}
