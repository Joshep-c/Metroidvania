using System.Collections;
using UnityEngine;

namespace MossyCavern
{
    [RequireComponent(typeof(CavernHealth), typeof(WaypointFollower))]
    public class EnemySlime : MonoBehaviour, ICavernResettable
    {
        public Sprite[] frames;
        public float framesPerSecond = 18f;
        public SpriteRenderer visual;
        public Transform healthBar;
        public int contactDamage = 1;
        private CavernHealth health;
        private WaypointFollower follower;
        private Collider2D hitbox;
        private Collider2D playerCollider;
        private CavernHealth playerHealth;
        private CavernPlayerController targetPlayer;
        private Vector3 originalVisualScale;
        private float nextContactAt;

        private void Awake()
        {
            health = GetComponent<CavernHealth>();
            follower = GetComponent<WaypointFollower>();
            hitbox = GetComponent<Collider2D>();
            originalVisualScale = visual.transform.localScale;
            health.Died += Die;
        }

        private void Start()
        {
            if (CavernWorldState.Instance != null && CavernWorldState.Instance.IsEnemyDefeated(this))
            {
                gameObject.SetActive(false);
                return;
            }
            var session = FindAnyObjectByType<CavernGameSession>();
            if (session != null)
            {
                playerCollider = session.player.GetComponent<Collider2D>();
                playerHealth = session.player.GetComponent<CavernHealth>();
                targetPlayer = session.player;
            }
        }

        private void Update()
        {
            if (!health.IsDead && frames != null && frames.Length > 0)
                visual.sprite = frames[(int)(Time.time * framesPerSecond) % frames.Length];
            if (healthBar != null)
            {
                var scale = healthBar.localScale;
                scale.x = Mathf.Max(0f, health.Current / (float)health.maxHealth);
                healthBar.localScale = scale;
            }
        }

        private void FixedUpdate()
        {
            if (health.IsDead || playerCollider == null || playerHealth == null || Time.time < nextContactAt) return;
            if (targetPlayer.Session != null && targetPlayer.Session.ControlsLocked) return;
            // Distance queries deliberately do not depend on the project's Enemy/Player collision matrix.
            if (hitbox.bounds.Intersects(playerCollider.bounds) && Physics2D.Distance(hitbox, playerCollider).isOverlapped)
            {
                float direction = playerCollider.transform.position.x >= transform.position.x ? 1f : -1f;
                if (playerHealth.TryDamage(contactDamage, new Vector2(direction * 6f, 4f))) nextContactAt = Time.time + 0.8f;
            }
        }

        private void Die(CavernHealth _)
        {
            CavernWorldState.Instance?.MarkEnemyDefeated(this);
            StartCoroutine(DeathAnimation());
        }

        private IEnumerator DeathAnimation()
        {
            hitbox.enabled = false;
            follower.enabled = false;
            float elapsed = 0f;
            while (elapsed < 0.28f)
            {
                elapsed += Time.deltaTime;
                visual.transform.localScale = originalVisualScale * Mathf.Max(0f, 1f - elapsed / 0.28f);
                yield return null;
            }
            gameObject.SetActive(false);
        }

        public void ResetState()
        {
            StopAllCoroutines();
            gameObject.SetActive(true);
            health.Restore();
            visual.transform.localScale = originalVisualScale;
            hitbox.enabled = true;
            follower.enabled = true;
            follower.ResetState();
            nextContactAt = Time.time + 0.5f;
        }
    }
}
