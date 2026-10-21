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
        public CavernProjectileSwitch requiredSwitch;

        private void Reset() => GetComponent<BoxCollider2D>().isTrigger = true;

        private void OnTriggerEnter2D(Collider2D other)
        {
            var player = other.GetComponentInParent<CavernPlayerController>();
            if (player != null && world != null) world.TryTransition(this, player);
        }
    }
}
