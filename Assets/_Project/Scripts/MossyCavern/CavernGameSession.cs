using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Playables;
using System.Linq;

namespace MossyCavern
{
    public class CavernGameSession : MonoBehaviour
    {
        public CavernPlayerController player;
        public Transform spawnPoint;
        public CavernCameraFollow followCamera;
        public PlayableDirector introDirector;
        public TMP_Text objectiveText;
        public TMP_Text progressText;
        public GameObject completionPanel;
        public TMP_Text healthText;
        public TMP_Text abilityText;
        public TMP_Text interactionText;
        public CavernWorldManager world;
        public bool Completed { get; private set; }
        public int RespawnCount { get; private set; }
        public float RunElapsedSeconds => Mathf.Max(0f, Time.time - runStartedAt);
        public bool ControlsLocked => Completed || Time.time < introEndsAt || (guessSurvey != null && guessSurvey.IsOpen);

        private float introEndsAt;
        private float runStartedAt;
        private float respawnAllowedAt;
        private float messageUntil;
        private CavernHealth health;
        private CavernCombat combat;
        private CavernMapSystem mapSystem;
        private CavernGuess18Survey guessSurvey;
        private ICavernResettable[] resettableObjects;

        private void Awake()
        {
            player.Session = this;
            health = player.GetComponent<CavernHealth>();
            combat = player.GetComponent<CavernCombat>();
            if (health != null) health.Died += OnPlayerDied;
            resettableObjects = transform.parent.GetComponentsInChildren<MonoBehaviour>(true)
                .Where(m => m != null && m.gameObject.activeInHierarchy).OfType<ICavernResettable>().ToArray();
            completionPanel.SetActive(false);
            introEndsAt = Time.time + 4.2f;
            runStartedAt = introEndsAt;

            // Bootstrap Hollow Knight polish systems if not already placed in scene.
            if (player.GetComponent<CavernAbilitySystem>() == null) player.gameObject.AddComponent<CavernAbilitySystem>();
            if (player.GetComponent<CavernAudioFeedback>() == null) player.gameObject.AddComponent<CavernAudioFeedback>();
            if (player.GetComponent<CavernVFX>() == null) player.gameObject.AddComponent<CavernVFX>();
            if (GetComponent<CavernWorldState>() == null) gameObject.AddComponent<CavernWorldState>();
            if (GetComponent<CavernHUDController>() == null) gameObject.AddComponent<CavernHUDController>();
            mapSystem = FindAnyObjectByType<CavernMapSystem>();
            if (mapSystem == null) mapSystem = gameObject.AddComponent<CavernMapSystem>();
            if (FindAnyObjectByType<CavernMapUI>() == null) gameObject.AddComponent<CavernMapUI>();
            guessSurvey = GetComponent<CavernGuess18Survey>();
            if (guessSurvey == null) guessSurvey = gameObject.AddComponent<CavernGuess18Survey>();
        }

        private void Start()
        {
            Debug.Log("MOSSY CAVERN | A/D o flechas: mover | Espacio/W/Arriba: salto + doble salto | Shift/K: dash (0.85 s) | J: melee | RMB/Q: apuntar | LMB/F: lanzar | E: interactuar | R: reiniciar | Mando: stick mover, A salto, B dash, X melee, LT apuntar, RT lanzar, Y interactuar, View reiniciar.");
        }

        private void OnDestroy() { if (health != null) health.Died -= OnPlayerDied; }
        private void OnPlayerDied(CavernHealth _) => Respawn(true);

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame) Restart();
            if (Gamepad.current != null && Gamepad.current.selectButton.wasPressedThisFrame) Restart();
            if (healthText != null && health != null) healthText.text = "VITALIDAD  " + health.Current + " / " + health.maxHealth;
            if (abilityText != null) abilityText.text = "DASH " + (player.DashCooldownRemaining > 0f ? player.DashCooldownRemaining.ToString("0.0") + " s" : "LISTO")
                + "   /   SALTO AEREO " + (player.AirJumpsRemaining > 0 ? "LISTO" : "USADO");
            if (interactionText != null && combat != null) interactionText.text = combat.NearbyInteraction != null ? combat.NearbyInteraction.Prompt : "";
            if (Completed) return;
            if (Time.time < introEndsAt) objectiveText.text = "EL SELLO SE ABRE...";
            else if (Time.time > messageUntil) objectiveText.text = world != null ? world.Objective : "ALCANZA EL UMBRAL DE LUZ  >";
            float progress = world != null ? world.Progress : Mathf.InverseLerp(spawnPoint.position.x, 28.2f, player.transform.position.x);
            progressText.text = string.Format("{0:00}%   /   {1:00}:{2:00}", Mathf.RoundToInt(progress * 100f),
                (int)Mathf.Max(0f, Time.time - runStartedAt) / 60, (int)Mathf.Max(0f, Time.time - runStartedAt) % 60);
        }

        public void Respawn(bool restoreHealth = false)
        {
            if (Completed || (!restoreHealth && Time.time < respawnAllowedAt)) return;
            respawnAllowedAt = Time.time + 0.4f;
            RespawnCount++;
            if (restoreHealth) health?.Restore();
            if (spawnPoint != null) player.Teleport(spawnPoint.position);
            followCamera.SnapToPlayer();
            objectiveText.text = world != null ? "VUELVES AL REFUGIO DE ESTA ZONA." : "LAS ESPINAS DUELEN. VUELVE A INTENTARLO.";
            messageUntil = Time.time + 2f;
        }

        public void RecoverFromFall()
        {
            if (Completed || Time.time < respawnAllowedAt) return;
            if (health != null) health.TryDamage(1, Vector2.zero, true);
            if (health == null || !health.IsDead) Respawn();
        }

        public void ReachGoal()
        {
            if (ControlsLocked) return;
            Completed = true;
            completionPanel.SetActive(true);
            objectiveText.text = "UMBRAL ALCANZADO";
            progressText.text = "100%   /   COMPLETADO";
            guessSurvey?.NotifyGameCompleted();
        }

        public void RefreshResettables()
        {
            resettableObjects = FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(m => m != null && m.gameObject.activeInHierarchy).OfType<ICavernResettable>().ToArray();
        }

        public void Restart()
        {
            Completed = false;
            RespawnCount = 0;
            completionPanel.SetActive(false);
            introEndsAt = messageUntil = 0f;
            runStartedAt = Time.time;
            respawnAllowedAt = 0f;
            health?.Restore();
            if (resettableObjects != null)
                foreach (var item in resettableObjects) item.ResetState();
            CavernWorldState.Instance?.ClearAll();
            player.GetComponent<CavernAbilitySystem>()?.ResetAbilities();
            if (world != null) world.ResetRun();
            if (mapSystem != null) mapSystem.ResetMap();
            foreach (var projectile in FindObjectsByType<CavernProjectile>())
                Destroy(projectile.gameObject);
            if (spawnPoint != null) player.Teleport(spawnPoint.position);
            followCamera.SnapToPlayer();
            // Keep the gate open, even if restarting during the intro.
            introDirector.time = introDirector.duration;
            introDirector.Evaluate();
            introDirector.Pause();
        }
    }
}
