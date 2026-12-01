using UnityEngine;

namespace MossyCavern
{
    [RequireComponent(typeof(CircleCollider2D))]
    public class CavernProjectileSwitch : MonoBehaviour, ICavernResettable
    {
        public MossyDoor door;
        public SpriteRenderer rune;
        public bool Activated { get; private set; }
        public int ProjectileHits { get; private set; }

        private void Start()
        {
            if (CavernWorldState.Instance != null && CavernWorldState.Instance.IsSwitchActivated(this))
            {
                Activated = true;
                ProjectileHits = Mathf.Max(1, ProjectileHits);
                if (door != null) door.SetOpen(true);
                if (rune != null) rune.color = new Color(0.3f, 1f, 0.7f);
            }
        }

        // No CavernHealth/Interactable: melee, player contact and E cannot open it.
        public bool ReceiveProjectile(CavernProjectile projectile)
        {
            if (projectile == null || Activated) return false;
            ProjectileHits++;
            Activated = true;
            if (door != null) door.SetOpen(true);
            if (rune != null) rune.color = new Color(0.3f, 1f, 0.7f);
            CavernWorldState.Instance?.MarkSwitchActivated(this);
            Debug.Log("MOSSY PUZZLE | Diana alcanzada por un proyectil. Puerta a Profundidades Humedas abierta.");
            return true;
        }

        public void ResetState()
        {
            Activated = false;
            ProjectileHits = 0;
            if (door != null) door.SetOpen(false);
            if (rune != null) rune.color = new Color(1f, 0.72f, 0.2f);
        }
    }
}
