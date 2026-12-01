using UnityEngine;

namespace MossyCavern
{
    public class CavernParallax : MonoBehaviour
    {
        [Tooltip("1.0 = estatico en el mundo; 0.15 = fondo muy lejano que acompana casi por completo a la camara.")]
        [Range(0f, 1.2f)]
        public float parallaxFactor = 0.35f;
        [Range(0f, 1f)]
        public float yParallaxFactor = 0.75f;

        private Transform cam;
        private Vector3 startPosition;
        private Vector3 cameraOrigin;
        private bool initialized;

        private void OnEnable()
        {
            CaptureOrigin();
        }

        public void CaptureOrigin()
        {
            if (cam == null && Camera.main != null)
                cam = Camera.main.transform;
            if (cam == null) return;
            startPosition = transform.position;
            cameraOrigin = cam.position;
            initialized = true;
        }

        private void LateUpdate()
        {
            if (!initialized)
            {
                CaptureOrigin();
                if (!initialized) return;
            }

            Vector3 delta = cam.position - cameraOrigin;
            float offsetX = delta.x * (1f - parallaxFactor);
            float offsetY = delta.y * (1f - yParallaxFactor);
            transform.position = new Vector3(startPosition.x + offsetX, startPosition.y + offsetY, startPosition.z);
        }
    }
}
