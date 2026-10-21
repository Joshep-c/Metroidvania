using System.Collections.Generic;
using UnityEngine;

namespace MossyCavern
{
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public class CavernProjectile : MonoBehaviour
    {
        public int damage = 2;
        public LayerMask collisionMask;
        public float gravityScale = 1.4f;
        public bool HasHit { get; private set; }
        public event System.Action<Vector2> Impacted;
        public readonly List<Vector2> FlightSamples = new List<Vector2>(160);
        private Rigidbody2D body;
        private float radius;
        private Vector2 previous;
        private ContactFilter2D filter;

        public void Launch(Vector2 velocity)
        {
            body = GetComponent<Rigidbody2D>();
            body.gravityScale = gravityScale;
            body.linearDamping = body.angularDamping = 0f;
            body.linearVelocity = Vector2.zero;
            body.AddForce(velocity * body.mass, ForceMode2D.Impulse);
            previous = body.position;
            radius = GetComponent<CircleCollider2D>().radius;
            filter.SetLayerMask(collisionMask);
            filter.useTriggers = true;
            FlightSamples.Add(previous);
            Destroy(gameObject, 4f);
        }

        private void FixedUpdate()
        {
            if (body == null || HasHit) return;
            SweepCompletedStep();
        }

        private bool SweepCompletedStep()
        {
            Vector2 delta = body.position - previous;
            if (delta.sqrMagnitude < 0.0000001f) return false;
            var hit = gameObject.scene.GetPhysicsScene2D().CircleCast(previous, radius, delta.normalized, delta.magnitude, filter);
            if (hit.collider != null) { Impact(hit.collider, hit.centroid); return true; }
            previous = body.position;
            FlightSamples.Add(previous);
            return false;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (body == null || HasHit || (collisionMask.value & (1 << other.gameObject.layer)) == 0) return;
            if (!SweepCompletedStep()) Impact(other, body.position);
        }

        private void Impact(Collider2D other, Vector2 point)
        {
            if (HasHit) return;
            HasHit = true;
            Vector2 direction = body.linearVelocity.sqrMagnitude > 0f ? body.linearVelocity.normalized : Vector2.right;
            var target = other.GetComponentInParent<CavernHealth>();
            if (target != null) target.TryDamage(damage, direction * 5f + Vector2.up * 2f);
            var projectileSwitch = other.GetComponentInParent<CavernProjectileSwitch>();
            if (projectileSwitch != null) projectileSwitch.ReceiveProjectile(this);
            body.position = point;
            body.simulated = false;
            transform.position = point;
            FlightSamples.Add(point);
            Impacted?.Invoke(point);
            Destroy(gameObject, 0.12f);
        }
    }
}
