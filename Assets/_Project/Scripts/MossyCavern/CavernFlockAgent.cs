using UnityEngine;

namespace MossyCavern
{
    public class CavernFlockAgent : MonoBehaviour
    {
        public SpriteRenderer visual;
        public Vector2 Velocity { get; set; }

        private Vector3 initialLocalPosition;
        private Vector3 baseScale;
        private Color baseColor;
        private float flutterPhase;
        private float flutterSpeed;
        private bool initialized;

        public void Initialize(Vector2 initialVelocity)
        {
            if (!initialized)
            {
                initialLocalPosition = transform.localPosition;
                if (visual == null) visual = GetComponentInChildren<SpriteRenderer>();
                baseScale = visual != null ? visual.transform.localScale : Vector3.one;
                baseColor = visual != null ? visual.color : Color.white;
                flutterPhase = Random.Range(0f, Mathf.PI * 2f);
                flutterSpeed = Random.Range(9f, 14f);
                initialized = true;
            }
            Velocity = initialVelocity;
        }

        public void StepVisual(float time)
        {
            if (visual == null) return;

            float wave = Mathf.Sin(time * flutterSpeed + flutterPhase);
            var s = baseScale;
            s.y = baseScale.y * (0.72f + 0.32f * wave);
            s.x = baseScale.x * (0.92f + 0.10f * Mathf.Cos(time * flutterSpeed + flutterPhase));
            visual.transform.localScale = s;

            var c = baseColor;
            c.a = baseColor.a * (0.78f + 0.22f * wave);
            visual.color = c;

            if (Velocity.sqrMagnitude > 0.01f)
            {
                float angle = Mathf.Atan2(Velocity.y, Velocity.x) * Mathf.Rad2Deg;
                transform.rotation = Quaternion.Lerp(transform.rotation, Quaternion.Euler(0f, 0f, angle * 0.25f), Time.deltaTime * 8f);
            }
        }

        public void ResetAgent(Vector2 initialVelocity)
        {
            if (initialized) transform.localPosition = initialLocalPosition;
            Velocity = initialVelocity;
        }
    }
}
