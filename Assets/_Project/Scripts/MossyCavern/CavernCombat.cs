using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MossyCavern
{
    [RequireComponent(typeof(CavernPlayerController))]
    public class CavernCombat : MonoBehaviour, ICavernResettable
    {
        public CavernProjectile projectilePrefab;
        public CavernTrajectoryPredictor predictor;
        public BoxCollider2D meleeHitbox;
        public LineRenderer slashVisual;
        public LayerMask meleeMask;
        public float launchSpeed = 10f;
        public float meleeCooldown = 0.35f;
        public float shotCooldown = 0.45f;
        public int meleeDamage = 1;
        public Vector2 AimDirection { get; private set; } = new Vector2(1f, 0.5f).normalized;
        public bool IsAiming { get; private set; }
        public CavernProjectile LastProjectile { get; private set; }
        public Vector2[] LastShotPrediction { get; private set; }
        public CavernInteractable NearbyInteraction { get; private set; }
        public Vector2 LaunchOrigin => (Vector2)transform.position + new Vector2(AimDirection.x * 0.58f, 0.12f + AimDirection.y * 0.18f);
        private CavernPlayerController player;
        private CavernInteractable[] interactables;
        private float meleeReadyAt;
        private float meleeEndsAt;
        private float shotReadyAt;
        private readonly Collider2D[] overlaps = new Collider2D[24];
        private readonly HashSet<CavernHealth> hitThisSwing = new HashSet<CavernHealth>();
        private ContactFilter2D meleeFilter;

#if UNITY_EDITOR
        [System.NonSerialized] public bool automationAim;
        [System.NonSerialized] public Vector2 automationDirection = new Vector2(1f, 0.5f);
#endif

        private void Awake()
        {
            player = GetComponent<CavernPlayerController>();
            interactables = transform.root.GetComponentsInChildren<CavernInteractable>(true);
            meleeFilter.SetLayerMask(meleeMask);
            meleeFilter.useTriggers = true;
            ResetState();
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            var pad = Gamepad.current;
            IsAiming = (keyboard != null && keyboard.qKey.isPressed) || (mouse != null && mouse.rightButton.isPressed)
                || (pad != null && pad.leftTrigger.isPressed);
            Vector2 direction = new Vector2(player.Facing, 0.5f);
            if (IsAiming && mouse != null && Camera.main != null)
                direction = (Vector2)Camera.main.ScreenToWorldPoint(mouse.position.ReadValue()) - (Vector2)transform.position;
            if (pad != null && pad.rightStick.ReadValue().sqrMagnitude > 0.09f)
                direction = pad.rightStick.ReadValue();
#if UNITY_EDITOR
            if (automationAim) { IsAiming = true; direction = automationDirection; }
#endif
            if (direction.sqrMagnitude > 0.01f) AimDirection = direction.normalized;
            if (IsAiming && player.CanAct) player.SetFacing(AimDirection.x);
            if (player.CanAct)
            {
                if ((keyboard != null && keyboard.jKey.wasPressedThisFrame) || (pad != null && pad.buttonWest.wasPressedThisFrame)) TryMelee();
                if ((keyboard != null && keyboard.fKey.wasPressedThisFrame) || (mouse != null && mouse.leftButton.wasPressedThisFrame)
                    || (pad != null && pad.rightTrigger.wasPressedThisFrame)) TryShoot(AimDirection);
                if ((keyboard != null && keyboard.eKey.wasPressedThisFrame) || (pad != null && pad.buttonNorth.wasPressedThisFrame))
                    NearbyInteraction?.Interact(transform.position);
            }
            NearbyInteraction = null;
            float nearest = float.MaxValue;
            foreach (var item in interactables)
            {
                if (item == null || !item.gameObject.activeInHierarchy) continue;
                float distance = Vector2.Distance(transform.position, item.transform.position);
                if (distance <= item.interactionRadius && distance < nearest) { nearest = distance; NearbyInteraction = item; }
            }
            if (Time.time >= meleeEndsAt)
            {
                meleeHitbox.enabled = false;
                slashVisual.enabled = false;
            }
        }

        private void LateUpdate()
        {
            if (IsAiming && player.CanAct)
            {
                predictor.Predict(LaunchOrigin, AimDirection * launchSpeed);
                predictor.Draw();
            }
            else predictor.Hide();
        }

        public bool TryMelee()
        {
            if (!player.CanAct || Time.time < meleeReadyAt) return false;
            meleeReadyAt = Time.time + meleeCooldown;
            meleeEndsAt = Time.time + 0.14f;
            hitThisSwing.Clear();
            meleeHitbox.transform.localPosition = new Vector3(player.Facing * 0.85f, 0.05f, 0f);
            meleeHitbox.enabled = true;
            slashVisual.enabled = true;
            for (int i = 0; i < 15; i++)
            {
                float angle = Mathf.Lerp(-70f, 70f, i / 14f) * Mathf.Deg2Rad;
                slashVisual.SetPosition(i, new Vector3(player.Facing * (0.3f + Mathf.Cos(angle) * 0.9f), Mathf.Sin(angle) * 0.75f, -0.1f));
            }
            return true;
        }

        private void FixedUpdate()
        {
            if (Time.time >= meleeEndsAt || !player.CanAct) return;
            int count = Physics2D.OverlapBox(meleeHitbox.bounds.center, meleeHitbox.size, 0f, meleeFilter, overlaps);
            for (int i = 0; i < count; i++)
            {
                var target = overlaps[i].GetComponentInParent<CavernHealth>();
                if (target == null || target.gameObject == gameObject || !hitThisSwing.Add(target)) continue;
                target.TryDamage(meleeDamage, new Vector2(player.Facing * 5f, 2.5f));
            }
        }

        public CavernProjectile TryShoot(Vector2 direction)
        {
            if (!player.CanAct || Time.time < shotReadyAt || direction.sqrMagnitude < 0.01f) return null;
            AimDirection = direction.normalized;
            shotReadyAt = Time.time + shotCooldown;
            predictor.Predict(LaunchOrigin, AimDirection * launchSpeed);
            LastShotPrediction = new Vector2[predictor.PointCount];
            System.Array.Copy(predictor.Samples, LastShotPrediction, LastShotPrediction.Length);
            LastProjectile = Instantiate(projectilePrefab, LaunchOrigin, Quaternion.identity);
            LastProjectile.name = "Cavern orb";
            LastProjectile.Launch(AimDirection * launchSpeed);
            return LastProjectile;
        }

        public void ResetState()
        {
            meleeReadyAt = meleeEndsAt = shotReadyAt = 0f;
            if (meleeHitbox != null) meleeHitbox.enabled = false;
            if (slashVisual != null) slashVisual.enabled = false;
            if (predictor != null) predictor.Hide();
            hitThisSwing.Clear();
        }
    }
}
