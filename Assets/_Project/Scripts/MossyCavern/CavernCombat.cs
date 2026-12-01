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
        [Header("Hollow Knight Combat & Soul")]
        public float pogoBounceSpeed = 10.5f;
        public float sideRecoilSpeed = 3.2f;
        public int maxSoul = 99;
        public int soulPerHit = 11;
        public int focusCost = 33;
        public float focusDuration = 0.85f;
        public Vector2 AimDirection { get; private set; } = new Vector2(1f, 0.5f).normalized;
        public bool IsAiming { get; private set; }
        public bool IsFocusing { get; private set; }
        public float FocusProgress => IsFocusing ? Mathf.Clamp01(focusTimer / focusDuration) : 0f;
        public int Soul { get; private set; }
        public CavernProjectile LastProjectile { get; private set; }
        public Vector2[] LastShotPrediction { get; private set; }
        public CavernInteractable NearbyInteraction { get; private set; }
        public Vector2 LaunchOrigin => (Vector2)transform.position + new Vector2(AimDirection.x * 0.58f, 0.12f + AimDirection.y * 0.18f);

        public event System.Action<Vector2> MeleeSwung;
        public event System.Action<Vector2, Vector2> MeleeHit;
        public event System.Action<Vector2, Vector2> ProjectileShot;
        public event System.Action FocusHealed;
        public event System.Action<int, int> SoulChanged;

        private CavernPlayerController player;
        private CavernHealth playerHealth;
        private CavernInteractable[] interactables;
        private float meleeReadyAt;
        private float meleeEndsAt;
        private float shotReadyAt;
        private float focusTimer;
        private Vector2 meleeDirection = Vector2.right;
        private bool pogoedThisSwing;
        private readonly Collider2D[] overlaps = new Collider2D[24];
        private readonly HashSet<CavernHealth> hitThisSwing = new HashSet<CavernHealth>();
        private ContactFilter2D meleeFilter;
        private CavernAbilitySystem abilities;

#if UNITY_EDITOR
        [System.NonSerialized] public bool automationAim;
        [System.NonSerialized] public Vector2 automationDirection = new Vector2(1f, 0.5f);
#endif

        private void Awake()
        {
            player = GetComponent<CavernPlayerController>();
            playerHealth = GetComponent<CavernHealth>();
            if (playerHealth != null) playerHealth.Damaged += OnPlayerDamaged;
            abilities = GetComponent<CavernAbilitySystem>();
            RefreshInteractables();
            meleeFilter.SetLayerMask(meleeMask);
            meleeFilter.useTriggers = true;
            ResetState();
        }

        private void OnDestroy()
        {
            if (playerHealth != null) playerHealth.Damaged -= OnPlayerDamaged;
        }

        private void OnPlayerDamaged(CavernHealth _)
        {
            IsFocusing = false;
            focusTimer = 0f;
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            var pad = Gamepad.current;
            bool canShoot = abilities == null || abilities.HasProjectile;
            IsAiming = canShoot && ((keyboard != null && keyboard.qKey.isPressed) || (mouse != null && mouse.rightButton.isPressed)
                || (pad != null && pad.leftTrigger.isPressed));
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
                if ((keyboard != null && keyboard.jKey.wasPressedThisFrame) || (pad != null && pad.buttonWest.wasPressedThisFrame))
                    TryMelee(ReadMeleeDirection(keyboard, pad));
                if ((keyboard != null && keyboard.fKey.wasPressedThisFrame) || (mouse != null && mouse.leftButton.wasPressedThisFrame)
                    || (pad != null && pad.rightTrigger.wasPressedThisFrame)) TryShoot(AimDirection);
                if ((keyboard != null && keyboard.eKey.wasPressedThisFrame) || (pad != null && pad.buttonNorth.wasPressedThisFrame))
                    NearbyInteraction?.Interact(transform.position);

                bool focusHeld = (keyboard != null && keyboard.hKey.isPressed) || (pad != null && pad.leftShoulder.isPressed);
                UpdateFocus(focusHeld);
            }
            else
            {
                IsFocusing = false;
                focusTimer = 0f;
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

        private Vector2 ReadMeleeDirection(Keyboard keyboard, Gamepad pad)
        {
            float vertical = 0f;
            if (keyboard != null)
            {
                if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) vertical += 1f;
                if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) vertical -= 1f;
            }
            if (pad != null)
            {
                float stickY = pad.leftStick.ReadValue().y + pad.dpad.ReadValue().y;
                if (Mathf.Abs(stickY) > 0.45f) vertical = Mathf.Sign(stickY);
            }
            if (vertical > 0.5f) return Vector2.up;
            if (vertical < -0.5f && !player.IsGrounded) return Vector2.down;
            return new Vector2(player.Facing, 0f);
        }

        private void UpdateFocus(bool focusHeld)
        {
            bool canFocus = focusHeld && Soul >= focusCost && player.IsGrounded && !player.IsDashing
                && playerHealth != null && playerHealth.Current < playerHealth.maxHealth;
            if (!canFocus)
            {
                IsFocusing = false;
                focusTimer = 0f;
                return;
            }
            IsFocusing = true;
            focusTimer += Time.deltaTime;
            if (focusTimer >= focusDuration)
            {
                focusTimer = 0f;
                IsFocusing = false;
                if (playerHealth.Heal(1))
                {
                    AddSoul(-focusCost);
                    FocusHealed?.Invoke();
                }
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

        public bool TryMelee() => TryMelee(new Vector2(player.Facing, 0f));

        public bool TryMelee(Vector2 direction)
        {
            if (!player.CanAct || Time.time < meleeReadyAt) return false;
            meleeDirection = direction.sqrMagnitude > 0.01f ? direction.normalized : new Vector2(player.Facing, 0f);
            meleeReadyAt = Time.time + meleeCooldown;
            meleeEndsAt = Time.time + 0.14f;
            pogoedThisSwing = false;
            hitThisSwing.Clear();

            Vector3 offset = Mathf.Abs(meleeDirection.y) > 0.5f
                ? new Vector3(0f, meleeDirection.y * 0.9f, 0f)
                : new Vector3(meleeDirection.x * 0.85f, 0.05f, 0f);
            meleeHitbox.transform.localPosition = offset;
            meleeHitbox.enabled = true;

            slashVisual.enabled = true;
            float baseAngle = Mathf.Atan2(meleeDirection.y, meleeDirection.x);
            for (int i = 0; i < 15; i++)
            {
                float arcAngle = baseAngle + Mathf.Lerp(-70f, 70f, i / 14f) * Mathf.Deg2Rad;
                Vector2 centerOffset = meleeDirection * 0.3f;
                slashVisual.SetPosition(i, new Vector3(
                    centerOffset.x + Mathf.Cos(arcAngle) * 0.9f,
                    centerOffset.y + Mathf.Sin(arcAngle) * 0.75f,
                    -0.1f));
            }
            MeleeSwung?.Invoke(meleeDirection);
            return true;
        }

        private void FixedUpdate()
        {
            if (Time.time >= meleeEndsAt || !player.CanAct) return;
            int count = Physics2D.OverlapBox(meleeHitbox.bounds.center, meleeHitbox.size, 0f, meleeFilter, overlaps);
            for (int i = 0; i < count; i++)
            {
                var col = overlaps[i];
                var target = col.GetComponentInParent<CavernHealth>();
                if (target != null && target.gameObject != gameObject && hitThisSwing.Add(target))
                {
                    Vector2 knockback = Mathf.Abs(meleeDirection.y) > 0.5f
                        ? new Vector2(player.Facing * 2f, meleeDirection.y * 4f)
                        : new Vector2(meleeDirection.x * 5f, 2.5f);
                    if (target.TryDamage(meleeDamage, knockback))
                    {
                        AddSoul(soulPerHit);
                        CavernHitstop.Trigger(0.04f);
                        if (Camera.main != null)
                            Camera.main.GetComponent<CavernCameraFollow>()?.AddShake(0.22f);
                        MeleeHit?.Invoke(col.ClosestPoint(meleeHitbox.bounds.center), meleeDirection);

                        if (meleeDirection.y < -0.5f && !pogoedThisSwing)
                        {
                            pogoedThisSwing = true;
                            player.ApplyPogoBounce(pogoBounceSpeed);
                        }
                        else if (Mathf.Abs(meleeDirection.x) > 0.5f && target.GetComponent<EnemySlime>() != null)
                        {
                            player.ApplyRecoil(-meleeDirection.x * sideRecoilSpeed);
                        }
                    }
                    continue;
                }

                // Allow pogoing off spike hazards (CavernZone that is not goal or fall recovery).
                if (meleeDirection.y < -0.5f && !pogoedThisSwing)
                {
                    var hazard = col.GetComponent<CavernZone>();
                    if (hazard != null && !hazard.isGoal && !hazard.isFallRecovery)
                    {
                        pogoedThisSwing = true;
                        player.ApplyPogoBounce(pogoBounceSpeed);
                        CavernHitstop.Trigger(0.03f);
                        MeleeHit?.Invoke(col.ClosestPoint(meleeHitbox.bounds.center), meleeDirection);
                    }
                }
            }
        }

        public CavernProjectile TryShoot(Vector2 direction)
        {
            if (!player.CanAct || Time.time < shotReadyAt || direction.sqrMagnitude < 0.01f || (abilities != null && !abilities.HasProjectile)) return null;
            AimDirection = direction.normalized;
            shotReadyAt = Time.time + shotCooldown;
            predictor.Predict(LaunchOrigin, AimDirection * launchSpeed);
            LastShotPrediction = new Vector2[predictor.PointCount];
            System.Array.Copy(predictor.Samples, LastShotPrediction, LastShotPrediction.Length);
            LastProjectile = Instantiate(projectilePrefab, LaunchOrigin, Quaternion.identity);
            LastProjectile.name = "Cavern orb";
            LastProjectile.Launch(AimDirection * launchSpeed);
            ProjectileShot?.Invoke(LaunchOrigin, AimDirection);
            return LastProjectile;
        }

        public void RefreshInteractables()
        {
            interactables = FindObjectsByType<CavernInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        }

        public void AddSoul(int amount)
        {
            int next = Mathf.Clamp(Soul + amount, 0, maxSoul);
            if (next == Soul) return;
            Soul = next;
            SoulChanged?.Invoke(Soul, maxSoul);
        }

        public void ResetState()
        {
            meleeReadyAt = meleeEndsAt = shotReadyAt = focusTimer = 0f;
            IsFocusing = false;
            pogoedThisSwing = false;
            Soul = 0;
            SoulChanged?.Invoke(Soul, maxSoul);
            if (meleeHitbox != null) meleeHitbox.enabled = false;
            if (slashVisual != null) slashVisual.enabled = false;
            if (predictor != null) predictor.Hide();
            hitThisSwing.Clear();
        }
    }
}
