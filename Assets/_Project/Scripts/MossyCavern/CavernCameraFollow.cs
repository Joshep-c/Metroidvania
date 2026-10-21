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
        private float startedAt;
        private Vector3 velocity;
        private bool introFinished;

        private void Start()
        {
            startedAt = Time.time;
            transform.position = new Vector3(introFocus.x, introFocus.y, -10f);
        }

        private void LateUpdate()
        {
            if (target == null) return;
            var destination = new Vector3(Mathf.Clamp(target.position.x + 1.7f, minX, maxX),
                Mathf.Clamp(target.position.y + 1.8f, minY, maxY), -10f);
            float elapsed = Time.time - startedAt;
            if (!introFinished && elapsed < 4.2f)
            {
                float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.8f, 4.2f, elapsed));
                transform.position = Vector3.Lerp(new Vector3(introFocus.x, introFocus.y, -10f), destination, t);
                return;
            }
            introFinished = true;
            transform.position = Vector3.SmoothDamp(transform.position, destination, ref velocity, 0.22f);
        }

        public void SnapToPlayer()
        {
            introFinished = true;
            velocity = Vector3.zero;
            transform.position = new Vector3(Mathf.Clamp(target.position.x + 1.7f, minX, maxX),
                Mathf.Clamp(target.position.y + 1.8f, minY, maxY), -10f);
        }
    }
}
