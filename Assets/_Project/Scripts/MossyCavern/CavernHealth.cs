using System;
using UnityEngine;

namespace MossyCavern
{
    public class CavernHealth : MonoBehaviour
    {
        public int maxHealth = 5;
        public float hitInvulnerability = 0.75f;
        public SpriteRenderer visual;
        public int Current => initialized ? current : maxHealth;
        public bool IsDead => Current <= 0;
        public bool IsInvulnerable => Time.time < invulnerableUntil;
        public event Action<CavernHealth> Died;
        public event Action<CavernHealth> Damaged;
        public event Action<CavernHealth> Healed;
        private int current;
        private bool initialized;
        private float invulnerableUntil;
        private float flashUntil;
        private Color normalColor = Color.white;
        private CavernPlayerController player;
        private WaypointFollower follower;

        private void Awake()
        {
            player = GetComponent<CavernPlayerController>();
            follower = GetComponent<WaypointFollower>();
            if (visual != null) normalColor = visual.color;
            Restore();
        }

        public bool TryDamage(int damage, Vector2 impulse, bool ignoreInvulnerability = false)
        {
            if (damage <= 0 || IsDead || (!ignoreInvulnerability && IsInvulnerable)) return false;
            current = Mathf.Max(0, Current - damage);
            initialized = true;
            invulnerableUntil = Time.time + hitInvulnerability;
            flashUntil = Time.time + 0.12f;
            if (player != null)
            {
                player.ApplyKnockback(impulse);
                CavernHitstop.Trigger(0.055f);
                if (Camera.main != null)
                    Camera.main.GetComponent<CavernCameraFollow>()?.AddShake(0.45f);
            }
            else if (follower != null) follower.Push(impulse);
            Damaged?.Invoke(this);
            if (IsDead) Died?.Invoke(this);
            return true;
        }

        public bool Heal(int amount)
        {
            if (amount <= 0 || IsDead || Current >= maxHealth) return false;
            current = Mathf.Min(maxHealth, Current + amount);
            initialized = true;
            Healed?.Invoke(this);
            return true;
        }

        public void GrantInvulnerability(float duration)
            => invulnerableUntil = Mathf.Max(invulnerableUntil, Time.time + duration);

        public void Restore()
        {
            initialized = true;
            current = Mathf.Max(1, maxHealth);
            invulnerableUntil = flashUntil = 0f;
            if (visual != null) visual.color = normalColor;
        }

        private void Update()
        {
            if (visual == null || IsDead) return;
            Color color = Time.time < flashUntil ? new Color(1f, 0.35f, 0.25f) : normalColor;
            if (IsInvulnerable && Time.time >= flashUntil) color.a *= Mathf.Sin(Time.time * 45f) > 0f ? 1f : 0.35f;
            visual.color = color;
        }
    }
}
