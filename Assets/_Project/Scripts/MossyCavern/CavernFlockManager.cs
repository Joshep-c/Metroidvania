using System.Collections.Generic;
using UnityEngine;

namespace MossyCavern
{
    public class CavernFlockManager : MonoBehaviour, ICavernResettable
    {
        [Header("Flight Bounds (relative to this object)")]
        public Vector2 boundsSize = new Vector2(14f, 5f);

        [Header("Boids Rules (Separation, Alignment, Cohesion)")]
        public float neighborRadius = 2.4f;
        public float separationRadius = 1.0f;
        public float separationWeight = 1.7f;
        public float alignmentWeight = 1.0f;
        public float cohesionWeight = 0.9f;
        public float boundsWeight = 2.4f;

        [Header("Speed & Steering")]
        public float minSpeed = 1.5f;
        public float maxSpeed = 3.6f;
        public float maxForce = 6.5f;

        [Header("Player Avoidance (Ambient Flee)")]
        public float fleeRadius = 3.5f;
        public float fleeWeight = 3.8f;

        private readonly List<CavernFlockAgent> agents = new List<CavernFlockAgent>();
        private CavernPlayerController player;

        private void Awake()
        {
            agents.Clear();
            GetComponentsInChildren(true, agents);
            foreach (var agent in agents)
                agent.Initialize(RandomVelocity());
        }

        private void Start()
        {
            player = FindAnyObjectByType<CavernPlayerController>();
        }

        private void Update()
        {
            if (agents.Count == 0) return;
            if (player == null) player = FindAnyObjectByType<CavernPlayerController>();

            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            Vector2 center = transform.position;
            Vector2 halfBounds = boundsSize * 0.5f;
            bool hasPlayer = player != null && player.gameObject.activeInHierarchy;
            Vector2 playerPos = hasPlayer ? (Vector2)player.transform.position : Vector2.zero;

            for (int i = 0; i < agents.Count; i++)
            {
                var agent = agents[i];
                if (agent == null || !agent.gameObject.activeInHierarchy) continue;

                Vector2 pos = agent.transform.position;
                Vector2 vel = agent.Velocity;

                Vector2 sep = Vector2.zero;
                Vector2 ali = Vector2.zero;
                Vector2 coh = Vector2.zero;
                int sepCount = 0;
                int neighborCount = 0;

                for (int j = 0; j < agents.Count; j++)
                {
                    if (i == j) continue;
                    var other = agents[j];
                    if (other == null || !other.gameObject.activeInHierarchy) continue;

                    Vector2 otherPos = other.transform.position;
                    Vector2 diff = pos - otherPos;
                    float dist = diff.magnitude;

                    if (dist > 0.0001f && dist < neighborRadius)
                    {
                        ali += other.Velocity;
                        coh += otherPos;
                        neighborCount++;

                        if (dist < separationRadius)
                        {
                            sep += diff.normalized / dist;
                            sepCount++;
                        }
                    }
                }

                Vector2 steer = Vector2.zero;
                if (sepCount > 0)
                    steer += SteerTowards(sep / sepCount, vel) * separationWeight;
                if (neighborCount > 0)
                {
                    steer += SteerTowards(ali / neighborCount, vel) * alignmentWeight;
                    Vector2 toCenter = (coh / neighborCount) - pos;
                    steer += SteerTowards(toCenter, vel) * cohesionWeight;
                }

                // Soft containment inside flight bounds
                Vector2 boundsForce = Vector2.zero;
                if (pos.x < center.x - halfBounds.x) boundsForce.x = 1f;
                else if (pos.x > center.x + halfBounds.x) boundsForce.x = -1f;
                if (pos.y < center.y - halfBounds.y) boundsForce.y = 1f;
                else if (pos.y > center.y + halfBounds.y) boundsForce.y = -1f;

                if (boundsForce != Vector2.zero)
                    steer += SteerTowards(boundsForce, vel) * boundsWeight;

                // Ambient flee when player approaches
                float speedLimit = maxSpeed;
                if (hasPlayer)
                {
                    Vector2 away = pos - playerPos;
                    float pDist = away.magnitude;
                    if (pDist > 0.001f && pDist < fleeRadius)
                    {
                        float strength = 1f - (pDist / fleeRadius);
                        steer += SteerTowards(away.normalized, vel) * (fleeWeight * (0.5f + strength));
                        speedLimit = maxSpeed * 1.45f;
                    }
                }

                vel += steer * dt;
                float speed = vel.magnitude;
                if (speed < minSpeed)
                    vel = (speed > 0.001f ? vel.normalized : Random.insideUnitCircle.normalized) * minSpeed;
                else if (speed > speedLimit)
                    vel = vel.normalized * speedLimit;

                agent.Velocity = vel;
                agent.transform.position = new Vector3(pos.x + vel.x * dt, pos.y + vel.y * dt, agent.transform.position.z);
                agent.StepVisual(Time.time);
            }
        }

        private Vector2 SteerTowards(Vector2 desiredDir, Vector2 currentVel)
        {
            if (desiredDir.sqrMagnitude < 0.0001f) return Vector2.zero;
            Vector2 desired = desiredDir.normalized * maxSpeed;
            return Vector2.ClampMagnitude(desired - currentVel, maxForce);
        }

        private Vector2 RandomVelocity()
        {
            Vector2 dir = Random.insideUnitCircle;
            if (dir.sqrMagnitude < 0.01f) dir = Vector2.right;
            return dir.normalized * Random.Range(minSpeed, maxSpeed);
        }

        public void ResetState()
        {
            foreach (var agent in agents)
                agent?.ResetAgent(RandomVelocity());
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.45f, 1f, 0.75f, 0.7f);
            Gizmos.DrawWireCube(transform.position, new Vector3(boundsSize.x, boundsSize.y, 0.1f));
        }
    }
}
