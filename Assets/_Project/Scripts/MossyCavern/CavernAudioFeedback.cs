using UnityEngine;

namespace MossyCavern
{
    [RequireComponent(typeof(CavernPlayerController))]
    public class CavernAudioFeedback : MonoBehaviour
    {
        [Header("SFX Clips")]
        public AudioClip jumpClip;
        public AudioClip landClip;
        public AudioClip dashClip;
        public AudioClip attackClip;
        public AudioClip hitClip;
        public AudioClip runClip;

        [Header("Settings")]
        [Range(0f, 1f)] public float masterVolume = 0.75f;
        public float footstepInterval = 0.28f;

        private AudioSource sfxSource;
        private CavernPlayerController player;
        private CavernCombat combat;
        private CavernHealth health;
        private Rigidbody2D body;
        private float nextFootstepAt;

        private void Awake()
        {
            player = GetComponent<CavernPlayerController>();
            combat = GetComponent<CavernCombat>();
            health = GetComponent<CavernHealth>();
            body = GetComponent<Rigidbody2D>();

            sfxSource = GetComponent<AudioSource>();
            if (sfxSource == null) sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.spatialBlend = 0f;
        }

        private void OnEnable()
        {
            if (player != null)
            {
                player.Jumped += OnJump;
                player.DoubleJumped += OnDoubleJump;
                player.Landed += OnLand;
                player.Dashed += OnDash;
                player.WallJumped += OnWallJump;
            }
            if (combat != null)
            {
                combat.MeleeSwung += OnMeleeSwung;
                combat.MeleeHit += OnMeleeHit;
                combat.ProjectileShot += OnProjectileShot;
                combat.FocusHealed += OnFocusHealed;
            }
            if (health != null) health.Damaged += OnDamaged;
        }

        private void OnDisable()
        {
            if (player != null)
            {
                player.Jumped -= OnJump;
                player.DoubleJumped -= OnDoubleJump;
                player.Landed -= OnLand;
                player.Dashed -= OnDash;
                player.WallJumped -= OnWallJump;
            }
            if (combat != null)
            {
                combat.MeleeSwung -= OnMeleeSwung;
                combat.MeleeHit -= OnMeleeHit;
                combat.ProjectileShot -= OnProjectileShot;
                combat.FocusHealed -= OnFocusHealed;
            }
            if (health != null) health.Damaged -= OnDamaged;
        }

        private void Update()
        {
            if (runClip == null || player == null || body == null) return;
            if (player.IsGrounded && !player.IsDashing && player.CanAct && Mathf.Abs(body.linearVelocity.x) > 1.2f)
            {
                if (Time.time >= nextFootstepAt)
                {
                    nextFootstepAt = Time.time + footstepInterval;
                    PlayOneShot(runClip, 0.35f, 0.92f, 1.08f);
                }
            }
        }

        private void OnJump() => PlayOneShot(jumpClip, 0.7f, 0.96f, 1.04f);
        private void OnDoubleJump() => PlayOneShot(jumpClip, 0.65f, 1.12f, 1.2f);
        private void OnWallJump() => PlayOneShot(jumpClip, 0.7f, 1.05f, 1.15f);
        private void OnLand() => PlayOneShot(landClip, 0.55f, 0.92f, 1.05f);
        private void OnDash() => PlayOneShot(dashClip, 0.8f, 0.95f, 1.05f);
        private void OnMeleeSwung(Vector2 _) => PlayOneShot(attackClip, 0.75f, 0.94f, 1.06f);
        private void OnMeleeHit(Vector2 _, Vector2 __) => PlayOneShot(hitClip, 0.85f, 0.95f, 1.1f);
        private void OnProjectileShot(Vector2 _, Vector2 __) => PlayOneShot(attackClip, 0.6f, 1.15f, 1.25f);
        private void OnFocusHealed() => PlayOneShot(jumpClip, 0.65f, 1.35f, 1.45f);
        private void OnDamaged(CavernHealth _) => PlayOneShot(hitClip, 0.9f, 0.75f, 0.85f);

        private void PlayOneShot(AudioClip clip, float volumeScale, float minPitch, float maxPitch)
        {
            if (clip == null || sfxSource == null) return;
            sfxSource.pitch = Random.Range(minPitch, maxPitch);
            sfxSource.PlayOneShot(clip, masterVolume * volumeScale);
        }
    }
}
