using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MossyCavern
{
    public class CavernTrajectoryPredictor : MonoBehaviour
    {
        public LineRenderer line;
        public Transform impactMarker;
        public Transform worldRoot;
        public LayerMask collisionMask;
        public float projectileRadius = 0.12f;
        public float gravityScale = 1.4f;
        [Range(10, 180)] public int simulationSteps = 120;
        public int PointCount { get; private set; }
        public readonly Vector2[] Samples = new Vector2[181];
        public Collider2D PredictedHit { get; private set; }

        private sealed class Fixture
        {
            public Collider2D source;
            public Collider2D copy;
            public WaypointFollower follower;
            public Vector2 offset;
        }
        private readonly List<Fixture> fixtures = new List<Fixture>();
        private Scene predictionScene;
        private PhysicsScene2D physicsWorld;
        private Rigidbody2D ghost;
        private ContactFilter2D filter;

        private void EnsureWorld()
        {
            if (ghost != null && predictionScene.IsValid()) return;
            predictionScene = SceneManager.CreateScene("CavernPrediction_" + System.Guid.NewGuid().ToString("N"), new CreateSceneParameters(LocalPhysicsMode.Physics2D));
            physicsWorld = predictionScene.GetPhysicsScene2D();
            var go = new GameObject("Prediction body") { hideFlags = HideFlags.HideAndDontSave, layer = 2 };
            SceneManager.MoveGameObjectToScene(go, predictionScene);
            ghost = go.AddComponent<Rigidbody2D>();
            ghost.mass = 0.25f;
            ghost.linearDamping = ghost.angularDamping = 0f;
            ghost.constraints = RigidbodyConstraints2D.FreezeRotation;
            var circle = go.AddComponent<CircleCollider2D>();
            circle.radius = projectileRadius;
            circle.isTrigger = true;
            filter = new ContactFilter2D();
            filter.SetLayerMask(collisionMask);
            filter.useTriggers = true;
            Transform root = worldRoot != null ? worldRoot : transform.root;
            foreach (var source in root.GetComponentsInChildren<Collider2D>(true))
            {
                if ((collisionMask.value & (1 << source.gameObject.layer)) == 0) continue;
                var fixtureObject = new GameObject("Forecast / " + source.name) { hideFlags = HideFlags.HideAndDontSave, layer = source.gameObject.layer };
                SceneManager.MoveGameObjectToScene(fixtureObject, predictionScene);
                Collider2D copy = null;
                if (source is BoxCollider2D box)
                {
                    var c = fixtureObject.AddComponent<BoxCollider2D>();
                    c.size = box.size; c.edgeRadius = box.edgeRadius; copy = c;
                }
                else if (source is CapsuleCollider2D capsule)
                {
                    var c = fixtureObject.AddComponent<CapsuleCollider2D>();
                    c.size = capsule.size; c.direction = capsule.direction; copy = c;
                }
                else if (source is CircleCollider2D sphere)
                {
                    var c = fixtureObject.AddComponent<CircleCollider2D>();
                    c.radius = sphere.radius; copy = c;
                }
                if (copy == null) { Destroy(fixtureObject); continue; }
                copy.offset = source.offset;
                // Trigger-only ghosts cannot transfer energy or alter the simulated shot.
                copy.isTrigger = true;
                var follower = source.GetComponentInParent<WaypointFollower>();
                fixtures.Add(new Fixture { source = source, copy = copy, follower = follower,
                    offset = follower != null ? (Vector2)(source.transform.position - follower.transform.position) : Vector2.zero });
            }
        }

        public int Predict(Vector2 origin, Vector2 launchVelocity, bool checkCollisions = true)
        {
            EnsureWorld();
            ghost.gravityScale = gravityScale;
            ghost.position = origin;
            ghost.linearVelocity = Vector2.zero;
            ghost.angularVelocity = 0f;
            ghost.AddForce(launchVelocity * ghost.mass, ForceMode2D.Impulse);
            foreach (var f in fixtures)
            {
                bool active = f.source != null && f.source.enabled && f.source.gameObject.activeInHierarchy;
                f.copy.enabled = active;
                if (!active) continue;
                f.copy.transform.SetPositionAndRotation(f.source.transform.position, f.source.transform.rotation);
                f.copy.transform.localScale = f.source.transform.lossyScale;
            }
            Samples[0] = origin;
            PointCount = 1;
            PredictedHit = null;
            float step = Time.fixedDeltaTime;
            for (int i = 1; i <= simulationSteps; i++)
            {
                foreach (var f in fixtures)
                    if (f.copy.enabled && f.follower != null)
                        f.copy.transform.position = f.follower.PredictPosition(i * step) + f.offset;
                Physics2D.SyncTransforms();
                // This simulates ONLY our local world, never the live gameplay scene.
                physicsWorld.Simulate(step);
                Vector2 next = ghost.position;
                Vector2 delta = next - Samples[PointCount - 1];
                var hit = checkCollisions && delta.sqrMagnitude > 0f
                    ? physicsWorld.CircleCast(Samples[PointCount - 1], projectileRadius, delta.normalized, delta.magnitude, filter)
                    : default;
                if (hit.collider != null)
                {
                    Samples[PointCount++] = hit.centroid;
                    foreach (var f in fixtures) if (f.copy == hit.collider) { PredictedHit = f.source; break; }
                    break;
                }
                Samples[PointCount++] = next;
            }
            return PointCount;
        }

        public void Draw()
        {
            line.enabled = true;
            line.positionCount = PointCount;
            for (int i = 0; i < PointCount; i++) line.SetPosition(i, new Vector3(Samples[i].x, Samples[i].y, -0.1f));
            if (impactMarker != null)
            {
                impactMarker.gameObject.SetActive(true);
                impactMarker.position = new Vector3(Samples[PointCount - 1].x, Samples[PointCount - 1].y, -0.1f);
            }
        }

        public void Hide()
        {
            if (line != null) line.enabled = false;
            if (impactMarker != null) impactMarker.gameObject.SetActive(false);
        }

        // An inspectable Edit Mode snapshot, with the same semi-implicit fixed-step integration.
        // The authoritative runtime preview above uses the actual Physics2D solver.
        public void DrawEditorSnapshot(Vector2 origin, Vector2 velocity)
        {
            Samples[0] = origin;
            PointCount = 1;
            var query = new ContactFilter2D(); query.SetLayerMask(collisionMask); query.useTriggers = true;
            for (int i = 1; i <= simulationSteps; i++)
            {
                velocity += Physics2D.gravity * gravityScale * Time.fixedDeltaTime;
                Vector2 delta = velocity * Time.fixedDeltaTime;
                var hit = gameObject.scene.GetPhysicsScene2D().CircleCast(origin, projectileRadius, delta.normalized, delta.magnitude, query);
                origin = hit.collider != null ? hit.centroid : origin + delta;
                Samples[PointCount++] = origin;
                if (hit.collider != null) break;
            }
            Draw();
        }

        private void OnDisable()
        {
            Hide();
            // HideAndDontSave objects are owned by this predictor, not by the scene
            // unload lifecycle. Remove their shapes/bodies before disposing its world.
            // These are isolated preview objects, never live gameplay objects/assets.
            foreach (var fixture in fixtures)
                if (fixture.copy != null) DestroyImmediate(fixture.copy.gameObject);
            fixtures.Clear();
            if (ghost != null) DestroyImmediate(ghost.gameObject);
            ghost = null;
            if (!predictionScene.IsValid() || !predictionScene.isLoaded) return;
#if UNITY_EDITOR
            if (!Application.isPlaying) UnityEditor.SceneManagement.EditorSceneManager.CloseScene(predictionScene, true);
            else
#endif
                SceneManager.UnloadSceneAsync(predictionScene);
            predictionScene = default;
        }
    }
}
