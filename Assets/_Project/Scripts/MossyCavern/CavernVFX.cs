using UnityEngine;

namespace MossyCavern
{
    [RequireComponent(typeof(CavernPlayerController))]
    public class CavernVFX : MonoBehaviour
    {
        private CavernPlayerController player;
        private CavernCombat combat;
        private CavernHealth health;
        private ParticleSystem burstSystem;
        private Material particleMaterial;

        private void Awake()
        {
            player = GetComponent<CavernPlayerController>();
            combat = GetComponent<CavernCombat>();
            health = GetComponent<CavernHealth>();
            CreateBurstSystem();
        }

        private void OnEnable()
        {
            if (player != null)
            {
                player.Landed += OnLanded;
                player.Dashed += OnDashed;
                player.DoubleJumped += OnDoubleJumped;
                player.WallJumped += OnWallJumped;
            }
            if (combat != null)
            {
                combat.MeleeHit += OnMeleeHit;
                combat.FocusHealed += OnFocusHealed;
            }
            if (health != null) health.Damaged += OnDamaged;
        }

        private void OnDisable()
        {
            if (player != null)
            {
                player.Landed -= OnLanded;
                player.Dashed -= OnDashed;
                player.DoubleJumped -= OnDoubleJumped;
                player.WallJumped -= OnWallJumped;
            }
            if (combat != null)
            {
                combat.MeleeHit -= OnMeleeHit;
                combat.FocusHealed -= OnFocusHealed;
            }
            if (health != null) health.Damaged -= OnDamaged;
        }

        private void OnDestroy()
        {
            if (particleMaterial != null) Destroy(particleMaterial);
        }

        private void CreateBurstSystem()
        {
            var go = new GameObject("CavernVFX_Particles");
            go.transform.SetParent(null);
            burstSystem = go.AddComponent<ParticleSystem>();
            var main = burstSystem.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.42f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 4.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
            main.gravityModifier = 0.6f;

            var emission = burstSystem.emission;
            emission.enabled = false;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            particleMaterial = new Material(shader);
            renderer.sharedMaterial = particleMaterial;
            renderer.sortingOrder = 20;
        }

        private void Emit(Vector2 position, Color color, int count, float minSpeed, float maxSpeed, float gravity = 0.5f)
        {
            if (burstSystem == null) return;
            burstSystem.transform.position = new Vector3(position.x, position.y, -0.05f);
            var main = burstSystem.main;
            main.startColor = color;
            main.startSpeed = new ParticleSystem.MinMaxCurve(minSpeed, maxSpeed);
            main.gravityModifier = gravity;
            burstSystem.Emit(count);
        }

        private void OnLanded() => Emit((Vector2)transform.position + Vector2.down * 0.45f, new Color(0.8f, 0.88f, 0.82f, 0.75f), 8, 1.2f, 3.2f, 0.4f);
        private void OnDoubleJumped() => Emit((Vector2)transform.position + Vector2.down * 0.35f, new Color(0.7f, 0.95f, 1f, 0.85f), 10, 1.5f, 4f, 0.1f);
        private void OnWallJumped() => Emit((Vector2)transform.position + new Vector2(-player.Facing * 0.3f, 0f), new Color(0.85f, 0.92f, 0.88f, 0.8f), 9, 1.5f, 3.5f, 0.3f);
        private void OnDashed() => Emit(transform.position, new Color(0.55f, 0.9f, 1f, 0.8f), 12, 2f, 5f, 0f);
        private void OnMeleeHit(Vector2 point, Vector2 _) => Emit(point, new Color(1f, 0.96f, 0.75f, 0.95f), 14, 2.5f, 6.5f, 0.2f);
        private void OnFocusHealed() => Emit(transform.position, new Color(0.95f, 1f, 0.98f, 0.95f), 18, 1.5f, 4.5f, -0.4f);
        private void OnDamaged(CavernHealth _) => Emit(transform.position, new Color(1f, 0.3f, 0.25f, 0.95f), 16, 2.5f, 6f, 0.6f);
    }
}
