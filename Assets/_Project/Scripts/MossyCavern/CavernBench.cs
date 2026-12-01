using UnityEngine;

namespace MossyCavern
{
    public class CavernBench : CavernInteractable
    {
        [Header("Bench Settings")]
        public string benchName = "Banco de la Caverna";
        public float healCooldown = 0.5f;

        private float nextUseAt;
        private CavernGameSession session;
        private CavernMapSystem mapSystem;

        public override string Prompt => "E / Y  >  DESCANSAR EN BANCO";

        private void Start()
        {
            session = FindAnyObjectByType<CavernGameSession>();
            mapSystem = FindAnyObjectByType<CavernMapSystem>();
            if (rune != null) rune.color = new Color(0.6f, 0.9f, 1f);
        }

        public override bool Interact(Vector2 position)
        {
            if (Time.time < nextUseAt || Vector2.Distance(position, transform.position) > interactionRadius)
                return false;

            nextUseAt = Time.time + healCooldown;
            if (session == null) session = FindAnyObjectByType<CavernGameSession>();
            if (mapSystem == null) mapSystem = FindAnyObjectByType<CavernMapSystem>();

            if (session != null && session.player != null)
            {
                var health = session.player.GetComponent<CavernHealth>();
                health?.Restore();
                session.player.RefreshAirAbilities();
                session.spawnPoint = transform;
            }

            if (mapSystem != null)
            {
                mapSystem.CommitPendingAndSave();
            }

            if (rune != null) rune.color = new Color(0.85f, 1f, 0.95f);
            Debug.Log($"MOSSY BENCH | Descansado en {benchName}. Salud restaurada y mapa actualizado.");
            return true;
        }

        public override void ResetState()
        {
            nextUseAt = 0f;
            if (rune != null) rune.color = new Color(0.6f, 0.9f, 1f);
        }
    }
}
