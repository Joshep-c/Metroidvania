using UnityEngine;

namespace MossyCavern
{
    public interface ICavernResettable { void ResetState(); }

    [DefaultExecutionOrder(-200)]
    [RequireComponent(typeof(Rigidbody2D))]
    public class WaypointFollower : MonoBehaviour, ICavernResettable
    {
        public WaypointPath path;
        public float speed = 1.2f;
        public float phaseOffset;
        public bool paused;
        public SpriteRenderer facingSprite;
        public bool carryRiders;
        public float Elapsed { get; private set; }
        public Vector2 StepDelta { get; private set; }
        private Rigidbody2D body;
        private Vector2 knockbackOffset;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            ResetState();
        }

        private void FixedUpdate()
        {
            StepDelta = Vector2.zero;
            if (path == null || paused) return;
            Elapsed += Time.fixedDeltaTime;
            knockbackOffset *= Mathf.Exp(-8f * Time.fixedDeltaTime);
            Vector2 next = path.Evaluate(Elapsed + phaseOffset, speed) + knockbackOffset;
            StepDelta = next - body.position;
            body.MovePosition(next);
            if (facingSprite != null && Mathf.Abs(StepDelta.x) > 0.0001f)
                facingSprite.flipX = StepDelta.x < 0f;
        }

        public Vector2 PredictPosition(float secondsAhead)
        {
            if (path == null || paused || !enabled) return transform.position;
            return path.Evaluate(Elapsed + phaseOffset + secondsAhead, speed)
                + knockbackOffset * Mathf.Exp(-8f * secondsAhead);
        }

        public void Push(Vector2 impulse) => knockbackOffset += impulse * 0.06f;

        public void ResetState()
        {
            Elapsed = 0f;
            knockbackOffset = StepDelta = Vector2.zero;
            if (body == null) body = GetComponent<Rigidbody2D>();
            if (path != null)
            {
                Vector2 position = path.Evaluate(phaseOffset, speed);
                body.position = position;
                transform.position = new Vector3(position.x, position.y, 0f);
            }
        }
    }
}
