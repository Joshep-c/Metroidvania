using UnityEngine;

namespace MossyCavern
{
    public class CavernLevelZone : MonoBehaviour
    {
        public string displayName;
        public Transform checkpoint;
        public Vector2 cameraX;
        public Vector2 cameraY = new Vector2(2.8f, 6.2f);
        public Vector2 progressX;
    }
}
