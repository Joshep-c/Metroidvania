using UnityEngine;

namespace MossyCavern
{
    public class CavernCameraFollow : MonoBehaviour
    {
        public Transform target;
        public Vector2 introFocus = new Vector2(24f, 3f);
        public float minX = 6f;
        public float maxX = 23f;
        public float minY = 2.8f;
        public float maxY = 4.1f;
        public float lookAheadX = 1.7f;
        public float maxShakeOffset = 0.35f;
        public float shakeDecay = 2.4f;
        private float startedAt;
        private Vector3 velocity;
        private bool introFinished;
        private float trauma;
        private float currentLookAhead;
        private CavernPlayerController playerController;

        private void Start()
        {
            startedAt = Time.time;
            transform.position = new Vector3(introFocus.x, introFocus.y, -10f);
            if (target != null) playerController = target.GetComponent<CavernPlayerController>();
            currentLookAhead = lookAheadX;
        }

        public void AddShake(float amount)
        {
            trauma = Mathf.Clamp01(trauma + amount);
        }

        private void LateUpdate()
        {
            if (target == null) return;
            if (playerController == null) playerController = target.GetComponent<CavernPlayerController>();
            float desiredLookAhead = playerController != null ? playerController.Facing * lookAheadX : lookAheadX;
            currentLookAhead = Mathf.Lerp(currentLookAhead, desiredLookAhead, Time.deltaTime * 6f);

            var destination = new Vector3(Mathf.Clamp(target.position.x + currentLookAhead, minX, maxX),
                Mathf.Clamp(target.position.y + 1.8f, minY, maxY), -10f);
            float elapsed = Time.time - startedAt;
            if (!introFinished && elapsed < 4.2f)
            {
                float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.8f, 4.2f, elapsed));
                transform.position = Vector3.Lerp(new Vector3(introFocus.x, introFocus.y, -10f), destination, t);
                return;
            }
            introFinished = true;
            Vector3 smoothed = Vector3.SmoothDamp(transform.position, destination, ref velocity, 0.22f);

            if (trauma > 0.001f)
            {
                float shake = trauma * trauma * maxShakeOffset;
                float seed = Time.unscaledTime * 35f;
                smoothed.x += (Mathf.PerlinNoise(seed, 0f) * 2f - 1f) * shake;
                smoothed.y += (Mathf.PerlinNoise(0f, seed) * 2f - 1f) * shake;
                trauma = Mathf.Max(0f, trauma - shakeDecay * Time.unscaledDeltaTime);
            }

            transform.position = smoothed;
        }

        public void SnapToPlayer()
        {
            introFinished = true;
            velocity = Vector3.zero;
            trauma = 0f;
            float offset = playerController != null ? playerController.Facing * lookAheadX : lookAheadX;
            currentLookAhead = offset;
            transform.position = new Vector3(Mathf.Clamp(target.position.x + offset, minX, maxX),
                Mathf.Clamp(target.position.y + 1.8f, minY, maxY), -10f);
        }
    }
}
