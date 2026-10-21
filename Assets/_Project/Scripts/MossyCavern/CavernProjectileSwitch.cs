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

        // No CavernHealth/Interactable: melee, player contact and E cannot open it.
        public bool ReceiveProjectile(CavernProjectile projectile)
        {
            if (projectile == null || Activated) return false;
            ProjectileHits++;
            Activated = true;
            door.SetOpen(true);
            if (rune != null) rune.color = new Color(0.3f, 1f, 0.7f);
            Debug.Log("MOSSY PUZZLE | Diana alcanzada por un proyectil. Puerta a Profundidades Humedas abierta.");
            return true;
        }

        public void ResetState()
        {
            Activated = false;
            ProjectileHits = 0;
            door.SetOpen(false);
            if (rune != null) rune.color = new Color(1f, 0.72f, 0.2f);
        }
    }
}
