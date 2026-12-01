using UnityEngine;

namespace MossyCavern
{
    // Deliberately uses 2D triggers, matching the player's Rigidbody2D physics.
    [RequireComponent(typeof(BoxCollider2D))]
    public class SceneTransitionTrigger : MonoBehaviour
    {
        public CavernWorldManager world;
        public int sourceZone;
        public int destinationZone;
        public Transform arrivalPoint;
        [Header("Additive Scene Mode")]
        public string destinationSceneName;
        public string arrivalPointName = "Arrival";
        [Header("Requirements")]
        public CavernProjectileSwitch requiredSwitch;
        public CavernAbility requiredAbility = CavernAbility.None;
        public string lockedMessage;

        private void Reset() => GetComponent<BoxCollider2D>().isTrigger = true;

        private void Awake()
        {
            if (world == null) world = FindAnyObjectByType<CavernWorldManager>();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            HandleTrigger(other, true);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            HandleTrigger(other, false);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            var player = other.GetComponentInParent<CavernPlayerController>();
            if (player != null && world != null)
                world.ClearBlockedHint(this);
        }

        private void HandleTrigger(Collider2D other, bool tryTransition)
        {
            var player = other.GetComponentInParent<CavernPlayerController>();
            if (player == null) return;
            if (world == null) world = FindAnyObjectByType<CavernWorldManager>();
            if (world == null) return;

            if (IsLockedFor(player, out string reason))
            {
                world.SetBlockedHint(this, reason);
                return;
            }

            if (tryTransition)
                world.TryTransition(this, player);
        }

        public bool IsLockedFor(CavernPlayerController player, out string reason)
        {
            if (requiredSwitch != null && !requiredSwitch.Activated)
            {
                reason = string.IsNullOrEmpty(lockedMessage)
                    ? "PUERTA SELLADA  —  ACTIVA LA DIANA CON ORBE ARCANO"
                    : lockedMessage;
                return true;
            }

            if (requiredAbility != CavernAbility.None)
            {
                var abilities = player != null ? player.GetComponent<CavernAbilitySystem>() : null;
                if (abilities != null && !abilities.Has(requiredAbility))
                {
                    reason = string.IsNullOrEmpty(lockedMessage)
                        ? "NO PUEDES PASAR  —  NECESITAS: " + CavernAbilitySystem.GetDisplayName(requiredAbility)
                        : lockedMessage;
                    return true;
                }
            }

            reason = null;
            return false;
        }
    }
}
