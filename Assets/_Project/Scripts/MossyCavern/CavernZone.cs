using UnityEngine;

namespace MossyCavern
{
    [RequireComponent(typeof(BoxCollider2D))]
    public class CavernZone : MonoBehaviour
    {
        public bool isGoal;
        public bool isFallRecovery;

        private void OnTriggerEnter2D(Collider2D other)
        {
            var player = other.GetComponentInParent<CavernPlayerController>();
            if (player == null || player.Session == null) return;
            if (isGoal) player.Session.ReachGoal();
            else if (isFallRecovery) player.Session.RecoverFromFall();
            else
            {
                var health = player.GetComponent<CavernHealth>();
                if (health == null || health.TryDamage(1, new Vector2(-player.Facing * 3f, 4f)))
                    player.Session.Respawn();
            }
        }
    }
}
