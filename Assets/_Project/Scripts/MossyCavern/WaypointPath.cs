using UnityEngine;

namespace MossyCavern
{
    public class WaypointPath : MonoBehaviour
    {
        public Transform[] points;
        public bool pingPong = true;
        public bool smoothMovement = true;

        public Vector2 Evaluate(float seconds, float speed)
        {
            if (points == null || points.Length == 0) return transform.position;
            if (points.Length == 1) return points[0] != null ? (Vector2)points[0].position : (Vector2)transform.position;
            int segments = pingPong ? points.Length - 1 : points.Length;
            float length = 0f;
            for (int i = 0; i < segments; i++) length += SegmentLength(i);
            if (length < 0.001f) return points[0] != null ? (Vector2)points[0].position : (Vector2)transform.position;
            float distance = pingPong ? Mathf.PingPong(Mathf.Max(0f, seconds) * speed, length)
                : Mathf.Repeat(Mathf.Max(0f, seconds) * speed, length);
            for (int i = 0; i < segments; i++)
            {
                float segment = SegmentLength(i);
                if (distance <= segment || i == segments - 1)
                {
                    var a = points[i];
                    var b = points[(i + 1) % points.Length];
                    if (a == null || b == null) return transform.position;
                    float t = segment > 0.001f ? distance / segment : 0f;
                    if (smoothMovement) t = Mathf.SmoothStep(0f, 1f, t);
                    return Vector2.Lerp(a.position, b.position, t);
                }
                distance -= segment;
            }
            return transform.position;
        }

        private float SegmentLength(int i)
        {
            var a = points[i];
            var b = points[(i + 1) % points.Length];
            return a != null && b != null ? Vector2.Distance(a.position, b.position) : 0f;
        }

        private void OnDrawGizmos()
        {
            if (points == null) return;
            Gizmos.color = new Color(0.2f, 0.95f, 0.85f, 0.8f);
            for (int i = 0; i < points.Length; i++)
            {
                if (points[i] == null) continue;
                Gizmos.DrawWireSphere(points[i].position, 0.16f);
                int next = (i + 1) % points.Length;
                if (points[next] != null && (i < points.Length - 1 || !pingPong))
                    Gizmos.DrawLine(points[i].position, points[next].position);
#if UNITY_EDITOR
                UnityEditor.Handles.Label(points[i].position + Vector3.up * 0.2f, name + " / " + i);
#endif
            }
        }
    }
}
