using UnityEngine;
using UnityEngine.InputSystem;

namespace MossyCavern
{
    [RequireComponent(typeof(Rigidbody2D), typeof(CapsuleCollider2D))]
    public class CavernPlayerController : MonoBehaviour
    {
        public float moveSpeed = 5.2f;
        public float jumpSpeed = 10.5f;
        public float dashSpeed = 16f;
        public float dashDuration = 0.17f;
        public float dashCooldown = 0.85f;
        [Header("Hollow Knight Feel")]
        public float groundAcceleration = 65f;
        public float groundDeceleration = 75f;
        public float airAcceleration = 42f;
        public float airDeceleration = 30f;
        [Range(0.2f, 1f)] public float variableJumpCut = 0.5f;
        public float fallGravityMultiplier = 1.55f;
        public float apexVelocityThreshold = 1.4f;
        public float apexGravityMultiplier = 0.72f;
        public bool enableWallJump = true;
        public float wallSlideSpeed = 2.6f;
        public Vector2 wallJumpVelocity = new Vector2(8.2f, 10.2f);
        public float wallJumpLockDuration = 0.12f;
        public LayerMask groundMask;
        public Animator animator;
        public SpriteRenderer visual;
        public TrailRenderer dashTrail;
        public bool IsGrounded { get; private set; }
        public bool IsWallSliding { get; private set; }
        public CavernGameSession Session { get; set; }
        public bool IsDashing => Time.time < dashEndsAt;
        public float DashCooldownRemaining => Mathf.Max(0f, dashReadyAt - Time.time);
        public int AirJumpsRemaining => (abilities == null || abilities.HasDoubleJump) && jumpsUsed < 2 ? 1 : 0;
        public int Facing => visual.flipX ? -1 : 1;
        public bool CanAct => (Session == null || !Session.ControlsLocked)
            && Time.time >= stunnedUntil && (health == null || !health.IsDead);

        public event System.Action Jumped;
        public event System.Action DoubleJumped;
        public event System.Action Landed;
        public event System.Action Dashed;
        public event System.Action WallJumped;

        private Rigidbody2D body;
        private CapsuleCollider2D capsule;
        private ContactFilter2D groundFilter;
        private readonly RaycastHit2D[] hits = new RaycastHit2D[8];
        private float horizontal;
        private float lastGroundedTime = float.NegativeInfinity;
        private float jumpPressedTime = float.NegativeInfinity;
        private bool jumpHeld;
        private bool jumpReleasedEarly;
        private CavernHealth health;
        private CavernAbilitySystem abilities;
        private float normalGravity;
        private float dashEndsAt;
        private float dashReadyAt;
        private float stunnedUntil;
        private float wallJumpLockUntil;
        private int dashDirection;
        private int jumpsUsed;
        private int wallDirection;
        private bool dashRequested;
        private bool wasGrounded;

#if UNITY_EDITOR
        // Used only by the reproducible Editor smoke test, never in player builds.
        [System.NonSerialized] public bool automationEnabled;
        [System.NonSerialized] public float automationMove;
        [System.NonSerialized] public bool automationJump;
        [System.NonSerialized] public bool automationDash;
#endif

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            capsule = GetComponent<CapsuleCollider2D>();
            health = GetComponent<CavernHealth>();
            abilities = GetComponent<CavernAbilitySystem>();
            normalGravity = body.gravityScale;
            groundFilter = new ContactFilter2D();
            groundFilter.SetLayerMask(groundMask);
            groundFilter.useTriggers = false;
        }

        private void Update()
        {
            horizontal = 0f;
            bool jump = false;
            bool jumpIsHeld = false;
            bool jumpReleased = false;
            bool dash = false;
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                horizontal = (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1f : 0f)
                    - (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1f : 0f);
                jump = keyboard.spaceKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame
                    || keyboard.upArrowKey.wasPressedThisFrame;
                jumpIsHeld = keyboard.spaceKey.isPressed || keyboard.wKey.isPressed
                    || keyboard.upArrowKey.isPressed;
                jumpReleased = keyboard.spaceKey.wasReleasedThisFrame || keyboard.wKey.wasReleasedThisFrame
                    || keyboard.upArrowKey.wasReleasedThisFrame;
                dash = keyboard.leftShiftKey.wasPressedThisFrame || keyboard.kKey.wasPressedThisFrame;
            }
            var gamepad = Gamepad.current;
            if (gamepad != null)
            {
                float axis = gamepad.leftStick.ReadValue().x + gamepad.dpad.ReadValue().x;
                if (Mathf.Abs(axis) > 0.2f) horizontal = Mathf.Clamp(axis, -1f, 1f);
                jump |= gamepad.buttonSouth.wasPressedThisFrame;
                jumpIsHeld |= gamepad.buttonSouth.isPressed;
                jumpReleased |= gamepad.buttonSouth.wasReleasedThisFrame;
                dash |= gamepad.buttonEast.wasPressedThisFrame;
            }
            bool isAutomated = false;
#if UNITY_EDITOR
            if (automationEnabled)
            {
                isAutomated = true;
                horizontal = automationMove;
                jump = automationJump;
                jumpIsHeld = automationJump;
                jumpReleased = false;
                dash = automationDash;
                automationJump = false;
                automationDash = false;
            }
#endif
            jumpHeld = jumpIsHeld;
            if (!CanAct)
            {
                horizontal = 0f;
                jumpPressedTime = float.NegativeInfinity;
            }
            else
            {
                if (jump) jumpPressedTime = Time.time;
                if (jumpReleased && !isAutomated && !jumpHeld) jumpReleasedEarly = true;
                if (dash) RequestDash();
            }

            if (!IsDashing && Time.time >= wallJumpLockUntil && Mathf.Abs(horizontal) > 0.05f) SetFacing(horizontal);
            animator.SetFloat("Speed", Mathf.Abs(body.linearVelocity.x));
            animator.SetBool("Grounded", IsGrounded);
        }

        private void FixedUpdate()
        {
            wasGrounded = IsGrounded;
            IsGrounded = false;
            IsWallSliding = false;
            wallDirection = 0;
            Vector2 supportVelocity = Vector2.zero;
            int count = capsule.Cast(Vector2.down, groundFilter, hits, 0.09f);
            for (int i = 0; i < count; i++)
            {
                var platform = hits[i].rigidbody != null ? hits[i].rigidbody.GetComponent<WaypointFollower>() : null;
                Vector2 platformVelocity = platform != null && platform.carryRiders ? platform.StepDelta / Time.fixedDeltaTime : Vector2.zero;
                if (hits[i].normal.y > 0.55f && body.linearVelocity.y <= platformVelocity.y + 0.2f)
                {
                    IsGrounded = true;
                    supportVelocity = platformVelocity;
                    break;
                }
            }
            if (IsGrounded)
            {
                lastGroundedTime = Time.time;
                jumpsUsed = 0;
                if (!wasGrounded && body.linearVelocity.y <= 0.1f) Landed?.Invoke();
            }
            else if (enableWallJump && (abilities == null || abilities.HasWallJump) && CanAct && !IsDashing)
            {
                int rightHits = capsule.Cast(Vector2.right, groundFilter, hits, 0.08f);
                if (rightHits > 0 && Mathf.Abs(hits[0].normal.x) > 0.7f) wallDirection = 1;
                else
                {
                    int leftHits = capsule.Cast(Vector2.left, groundFilter, hits, 0.08f);
                    if (leftHits > 0 && Mathf.Abs(hits[0].normal.x) > 0.7f) wallDirection = -1;
                }
                if (wallDirection != 0 && body.linearVelocity.y < 0f && horizontal * wallDirection > 0.1f)
                    IsWallSliding = true;
            }

            if (Session != null && Session.ControlsLocked) { dashRequested = false; dashEndsAt = 0f; }
            if (dashRequested)
            {
                dashRequested = false;
                if (CanAct && Time.time >= dashReadyAt)
                {
                    dashDirection = Mathf.Abs(horizontal) > 0.1f ? (int)Mathf.Sign(horizontal) : Facing;
                    dashEndsAt = Time.time + dashDuration;
                    dashReadyAt = Time.time + dashCooldown;
                    health?.GrantInvulnerability(dashDuration + Time.fixedDeltaTime);
                    Dashed?.Invoke();
                }
            }
            if (IsDashing)
            {
                body.gravityScale = 0f;
                if (dashTrail != null) dashTrail.emitting = true;
                body.linearVelocity = new Vector2(dashDirection * dashSpeed, 0f);
                return;
            }
            if (dashTrail != null) dashTrail.emitting = false;
            if (Time.time < stunnedUntil)
            {
                body.gravityScale = normalGravity;
                return; // Preserve the physical knockback impulse.
            }

            var velocity = body.linearVelocity;
            if (jumpReleasedEarly && velocity.y > 0f)
            {
                velocity.y *= variableJumpCut;
            }
            jumpReleasedEarly = false;

            if (Time.time >= wallJumpLockUntil)
            {
                float targetX = (CanAct ? horizontal * moveSpeed : 0f) + supportVelocity.x;
                float accel = IsGrounded
                    ? (Mathf.Abs(horizontal) > 0.05f ? groundAcceleration : groundDeceleration)
                    : (Mathf.Abs(horizontal) > 0.05f ? airAcceleration : airDeceleration);
                velocity.x = Mathf.MoveTowards(velocity.x, targetX, accel * Time.fixedDeltaTime);
            }

            if (IsGrounded) velocity.y = supportVelocity.y;

            bool groundJump = Time.time - lastGroundedTime <= 0.1f;
            bool bufferedJump = CanAct && Time.time - jumpPressedTime <= 0.12f;
            if (bufferedJump && IsWallSliding && wallDirection != 0 && !groundJump)
            {
                velocity = new Vector2(-wallDirection * wallJumpVelocity.x, wallJumpVelocity.y);
                SetFacing(-wallDirection);
                wallJumpLockUntil = Time.time + wallJumpLockDuration;
                jumpsUsed = 1;
                jumpPressedTime = float.NegativeInfinity;
                IsWallSliding = false;
                WallJumped?.Invoke();
            }
            else if (bufferedJump && (groundJump || jumpsUsed < ((abilities == null || abilities.HasDoubleJump) ? 2 : 1)))
            {
                velocity.y = jumpSpeed;
                bool isDouble = !groundJump;
                jumpsUsed = groundJump ? 1 : 2;
                jumpPressedTime = lastGroundedTime = float.NegativeInfinity;
                IsGrounded = false;
                if (isDouble) DoubleJumped?.Invoke();
                else Jumped?.Invoke();
            }

            // Asymmetric gravity + apex hang time for Hollow Knight jump feel.
            if (IsWallSliding)
            {
                body.gravityScale = normalGravity * 0.5f;
                velocity.y = Mathf.Max(velocity.y, -wallSlideSpeed);
            }
            else if (!IsGrounded && Mathf.Abs(velocity.y) <= apexVelocityThreshold)
            {
                body.gravityScale = normalGravity * apexGravityMultiplier;
            }
            else if (velocity.y < -0.1f)
            {
                body.gravityScale = normalGravity * fallGravityMultiplier;
            }
            else
            {
                body.gravityScale = normalGravity;
            }

            velocity.y = Mathf.Max(velocity.y, -18f);
            body.linearVelocity = velocity;
            if (body.position.y < -4.5f && Session != null) Session.RecoverFromFall();
        }

        public void ApplyPogoBounce(float bounceSpeed = 10.2f)
        {
            if (body == null) return;
            dashEndsAt = 0f;
            body.gravityScale = normalGravity;
            body.linearVelocity = new Vector2(body.linearVelocity.x, bounceSpeed);
            RefreshAirAbilities();
        }

        public void RefreshAirAbilities()
        {
            jumpsUsed = Mathf.Min(jumpsUsed, 1);
            dashReadyAt = Mathf.Min(dashReadyAt, Time.time);
        }

        public void SetFacing(float direction) { if (Mathf.Abs(direction) > 0.01f) visual.flipX = direction < 0f; }

        public bool RequestDash()
        {
            if (!CanAct || IsDashing || Time.time < dashReadyAt || (abilities != null && !abilities.HasDash)) return false;
            dashRequested = true;
            return true;
        }

        public void ApplyKnockback(Vector2 impulse)
        {
            if (body == null) body = GetComponent<Rigidbody2D>();
            dashEndsAt = 0f;
            body.gravityScale = normalGravity;
            body.linearVelocity = Vector2.zero;
            body.AddForce(impulse * body.mass, ForceMode2D.Impulse);
            stunnedUntil = Time.time + 0.22f;
        }

        public void ApplyRecoil(float horizontalImpulse)
        {
            if (body == null || IsDashing) return;
            body.linearVelocity = new Vector2(horizontalImpulse, body.linearVelocity.y);
        }

        public void ResetAbilities()
        {
            dashReadyAt = dashEndsAt = stunnedUntil = 0f;
            dashRequested = false;
            jumpsUsed = 0;
            if (dashTrail != null) { dashTrail.emitting = false; dashTrail.Clear(); }
        }

        public void Teleport(Vector2 position, bool resetAbilities = true)
        {
            body.position = position;
            body.linearVelocity = Vector2.zero;
            transform.position = new Vector3(position.x, position.y, 0f);
            horizontal = 0f;
            if (resetAbilities) ResetAbilities();
            else if (dashTrail != null) dashTrail.Clear();
            body.gravityScale = IsDashing ? 0f : normalGravity;
            jumpPressedTime = lastGroundedTime = float.NegativeInfinity;
            IsGrounded = false;
            Physics2D.SyncTransforms();
        }
    }
}
