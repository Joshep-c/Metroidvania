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
        public LayerMask groundMask;
        public Animator animator;
        public SpriteRenderer visual;
        public TrailRenderer dashTrail;
        public bool IsGrounded { get; private set; }
        public CavernGameSession Session { get; set; }
        public bool IsDashing => Time.time < dashEndsAt;
        public float DashCooldownRemaining => Mathf.Max(0f, dashReadyAt - Time.time);
        public int AirJumpsRemaining => jumpsUsed < 2 ? 1 : 0;
        public int Facing => visual.flipX ? -1 : 1;
        public bool CanAct => (Session == null || !Session.ControlsLocked)
            && Time.time >= stunnedUntil && (health == null || !health.IsDead);

        private Rigidbody2D body;
        private CapsuleCollider2D capsule;
        private ContactFilter2D groundFilter;
        private readonly RaycastHit2D[] hits = new RaycastHit2D[8];
        private float horizontal;
        private float lastGroundedTime = float.NegativeInfinity;
        private float jumpPressedTime = float.NegativeInfinity;
        private CavernHealth health;
        private float normalGravity;
        private float dashEndsAt;
        private float dashReadyAt;
        private float stunnedUntil;
        private int dashDirection;
        private int jumpsUsed;
        private bool dashRequested;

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
            normalGravity = body.gravityScale;
            groundFilter = new ContactFilter2D();
            groundFilter.SetLayerMask(groundMask);
            groundFilter.useTriggers = false;
        }

        private void Update()
        {
            horizontal = 0f;
            bool jump = false;
            bool dash = false;
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                horizontal = (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1f : 0f)
                    - (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1f : 0f);
                jump = keyboard.spaceKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame
                    || keyboard.upArrowKey.wasPressedThisFrame;
                dash = keyboard.leftShiftKey.wasPressedThisFrame || keyboard.kKey.wasPressedThisFrame;
            }
            var gamepad = Gamepad.current;
            if (gamepad != null)
            {
                float axis = gamepad.leftStick.ReadValue().x + gamepad.dpad.ReadValue().x;
                if (Mathf.Abs(axis) > 0.2f) horizontal = Mathf.Clamp(axis, -1f, 1f);
                jump |= gamepad.buttonSouth.wasPressedThisFrame;
                dash |= gamepad.buttonEast.wasPressedThisFrame;
            }
#if UNITY_EDITOR
            if (automationEnabled)
            {
                horizontal = automationMove;
                jump = automationJump;
                dash = automationDash;
                automationJump = false;
                automationDash = false;
            }
#endif
            if (!CanAct)
            {
                horizontal = 0f;
                jumpPressedTime = float.NegativeInfinity;
            }
            else
            {
                if (jump) jumpPressedTime = Time.time;
                if (dash) RequestDash();
            }

            if (!IsDashing && Mathf.Abs(horizontal) > 0.05f) SetFacing(horizontal);
            animator.SetFloat("Speed", Mathf.Abs(body.linearVelocity.x));
            animator.SetBool("Grounded", IsGrounded);
        }

        private void FixedUpdate()
        {
            IsGrounded = false;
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
            if (IsGrounded) { lastGroundedTime = Time.time; jumpsUsed = 0; }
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
                }
            }
            body.gravityScale = IsDashing ? 0f : normalGravity;
            if (dashTrail != null) dashTrail.emitting = IsDashing;
            if (IsDashing)
            {
                body.linearVelocity = new Vector2(dashDirection * dashSpeed, 0f);
                return;
            }
            if (Time.time < stunnedUntil) return; // Preserve the physical knockback impulse.
            var velocity = body.linearVelocity;
            velocity.x = (CanAct ? horizontal * moveSpeed : 0f) + supportVelocity.x;
            if (IsGrounded) velocity.y = supportVelocity.y;
            bool groundJump = Time.time - lastGroundedTime <= 0.1f;
            if (CanAct && Time.time - jumpPressedTime <= 0.12f && (groundJump || jumpsUsed < 2))
            {
                velocity.y = jumpSpeed;
                jumpsUsed = groundJump ? 1 : 2;
                jumpPressedTime = lastGroundedTime = float.NegativeInfinity;
                IsGrounded = false;
            }
            velocity.y = Mathf.Max(velocity.y, -18f);
            body.linearVelocity = velocity;
            if (body.position.y < -4.5f && Session != null) Session.RecoverFromFall();
        }

        public void SetFacing(float direction) { if (Mathf.Abs(direction) > 0.01f) visual.flipX = direction < 0f; }

        public bool RequestDash()
        {
            if (!CanAct || IsDashing || Time.time < dashReadyAt) return false;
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
