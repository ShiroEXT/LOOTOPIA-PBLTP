using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Lootopia
{
    [RequireComponent(typeof(Rigidbody2D), typeof(CapsuleCollider2D))]
    public class PlayerController2D : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float moveSpeed = 6.5f;
        [SerializeField] private float acceleration = 65f;
        [SerializeField] private float deceleration = 75f;
        [SerializeField] private float airControl = 0.85f;

        [Header("Optional Light Jump")]
        [SerializeField] private bool allowJump = true;
        [SerializeField] private float jumpVelocity = 9.5f;
        [SerializeField] private int maxJumps = 2;
        [SerializeField] private float gravityScale = 3f;
        [SerializeField] private float fallGravityMultiplier = 1.5f;
        [SerializeField] private float maxFallSpeed = 18f;
        [SerializeField] private float jumpCutMultiplier = 0.55f;
        [SerializeField] private float coyoteTime = 0.1f;
        [SerializeField] private float jumpBuffer = 0.12f;

        [Header("Ground Detection")]
        [SerializeField] private Transform groundCheck;
        [SerializeField] private Vector2 groundCheckSize = new Vector2(0.5f, 0.1f);
        [SerializeField] private LayerMask groundLayer;

        [Header("Skill 1 — Dash (Left Shift, 3 Charges)")]
        [SerializeField] private float dashSpeed = 16.5f;
        [SerializeField] private float dashDuration = LootopiaRules.DashDurationSeconds;
        [SerializeField] private float dashCooldown = LootopiaRules.DashCooldownSeconds;
        [SerializeField] private int maxDashCharges = LootopiaRules.DashMaxCharges;

        [Header("Respawn & References")]
        [SerializeField] private float killY = -12f;
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private SpriteRenderer spriteRenderer;

        public bool IsGrounded { get; private set; }
        public int MaxJumps => Mathf.Max(1, maxJumps);
        public int JumpsRemaining => jumpsRemaining;
        private int jumpsRemaining = 2;

        public bool TriggerAutomatedJump()
        {
            if (!allowJump || skillMovementLocked || jumpsRemaining <= 0) return false;
            jumpBufferCounter = jumpBuffer;
            return true;
        }
        public Vector2 Velocity => rb != null ? rb.linearVelocity : Vector2.zero;
        public bool FacingRight { get; private set; } = true;
        public Transform SpawnPoint => spawnPoint;
        public Vector3 CheckpointPosition => hasCheckpoint ? checkpointPosition : (spawnPoint != null ? spawnPoint.position : Vector3.zero);

        public bool IsDashing { get; private set; }
        public bool IsSkillMovementLocked => skillMovementLocked;
        public int MaxDashCharges => Mathf.Max(1, maxDashCharges);
        public int AvailableDashCharges
        {
            get
            {
                EnsureDashChargeSlots();
                int ready = 0;
                for (int i = 0; i < dashChargeTimers.Length; i++)
                {
                    if (dashChargeTimers[i] <= 0f) ready++;
                }
                return Mathf.Clamp(ready, 0, MaxDashCharges);
            }
        }
        public float NextDashChargeCooldownRemaining
        {
            get
            {
                EnsureDashChargeSlots();
                float minRem = float.PositiveInfinity;
                for (int i = 0; i < dashChargeTimers.Length; i++)
                {
                    if (dashChargeTimers[i] > 0f && dashChargeTimers[i] < minRem)
                    {
                        minRem = dashChargeTimers[i];
                    }
                }
                return minRem < float.PositiveInfinity ? minRem : 0f;
            }
        }
        public float DashCooldownRemaining => AvailableDashCharges > 0 ? 0f : NextDashChargeCooldownRemaining;
        public float DashCooldownDuration => Mathf.Max(0.01f, dashCooldown);
        public float DashDuration => dashDuration;

        public float GetDashChargeCooldown(int index)
        {
            EnsureDashChargeSlots();
            if (index < 0 || index >= dashChargeTimers.Length) return 0f;
            return dashChargeTimers[index];
        }

        public event Action Respawned;

        private Rigidbody2D rb;
        private CapsuleCollider2D playerCollider;
        private PlayerHealth playerHealth;
        private Vector3 checkpointPosition;
        private bool hasCheckpoint;

        private InputAction moveAction;
        private InputAction jumpAction;
        private InputAction downAction;
        private InputAction dashAction;

        private float moveInput;
        private bool downHeld;
        private float coyoteCounter;
        private float jumpBufferCounter;
        private float timeSinceJump = 999f;
        private float knockbackLockTimer;
        private bool isDroppingThrough;
        private bool skillMovementLocked;
        private float skillLockSafetyTimer;

        // Dash runtime state (3 independent 2-second charge cooldown slots)
        private float dashActiveTimer;
        private float[] dashChargeTimers;
        private float dashAfterimageTimer;
        private float dashDirection = 1f;
        private ContactFilter2D wallCastFilter;
        private readonly RaycastHit2D[] wallCastHits = new RaycastHit2D[8];
        private readonly List<Collider2D> ignoredEnemyColliders = new List<Collider2D>();

        private void EnsureDashChargeSlots()
        {
            int cap = Mathf.Max(1, maxDashCharges);
            if (dashChargeTimers == null || dashChargeTimers.Length != cap)
            {
                dashChargeTimers = new float[cap];
            }
        }

        // DevTools automated input hook
        private bool useAutomatedInput;
        private float autoMove;
        private bool autoDown;
        private bool autoJumpHeld;
        private bool prevAutoJumpHeld;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            playerCollider = GetComponent<CapsuleCollider2D>();
            playerHealth = GetComponent<PlayerHealth>();
            maxDashCharges = LootopiaRules.DashMaxCharges;
            EnsureDashChargeSlots();
            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponent<SpriteRenderer>();
            }
            rb.gravityScale = gravityScale;
            rb.freezeRotation = true;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            wallCastFilter = new ContactFilter2D
            {
                useLayerMask = true,
                layerMask = groundLayer,
                useTriggers = false
            };
        }

        private void OnEnable()
        {
            LootopiaInputManager.OnBindingsChanged += RebuildInputActions;
            RebuildInputActions();
        }

        private void OnDisable()
        {
            LootopiaInputManager.OnBindingsChanged -= RebuildInputActions;
            SetSkillMovementLock(false);
            CancelDash(false);
            DisposeInputActions();
        }

        public void SetSkillMovementLock(bool locked, float maxSafetyDuration = 1.25f)
        {
            skillMovementLocked = locked;
            skillLockSafetyTimer = locked ? Mathf.Max(0.15f, maxSafetyDuration) : 0f;
            if (locked)
            {
                jumpBufferCounter = 0f;
                if (IsDashing) StopDash();
            }
        }

        private void RebuildInputActions()
        {
            DisposeInputActions();

            moveAction = new InputAction("Move", InputActionType.Value);
            moveAction.AddCompositeBinding("1DAxis")
                .With("Negative", "<Keyboard>/a")
                .With("Positive", "<Keyboard>/d");
            moveAction.AddCompositeBinding("1DAxis")
                .With("Negative", "<Keyboard>/leftArrow")
                .With("Positive", "<Keyboard>/rightArrow");
            moveAction.AddBinding("<Gamepad>/leftStick/x");
            moveAction.AddBinding("<Gamepad>/dpad/x");
            moveAction.Enable();

            jumpAction = new InputAction("Jump", InputActionType.Button);
            jumpAction.AddBinding("<Keyboard>/space");
            jumpAction.AddBinding("<Keyboard>/w");
            jumpAction.AddBinding("<Keyboard>/upArrow");
            jumpAction.AddBinding(LootopiaInputManager.StaticGetBindingPath(RebindableGamepadAction.Jump));
            jumpAction.Enable();

            downAction = new InputAction("Down", InputActionType.Button);
            downAction.AddBinding("<Keyboard>/s");
            downAction.AddBinding("<Keyboard>/downArrow");
            downAction.AddBinding("<Gamepad>/leftStick/down");
            downAction.AddBinding("<Gamepad>/dpad/down");
            downAction.Enable();

            dashAction = new InputAction("Dash", InputActionType.Button);
            dashAction.AddBinding("<Keyboard>/leftShift");
            dashAction.AddBinding(LootopiaInputManager.StaticGetBindingPath(RebindableGamepadAction.Dash));
            dashAction.Enable();
        }

        private void DisposeInputActions()
        {
            moveAction?.Disable();
            moveAction?.Dispose();
            moveAction = null;

            jumpAction?.Disable();
            jumpAction?.Dispose();
            jumpAction = null;

            downAction?.Disable();
            downAction?.Dispose();
            downAction = null;

            dashAction?.Disable();
            dashAction?.Dispose();
            dashAction = null;
        }

        private void Update()
        {
            EnsureDashChargeSlots();
            float dt = Time.deltaTime;
            for (int i = 0; i < dashChargeTimers.Length; i++)
            {
                if (dashChargeTimers[i] > 0f)
                {
                    dashChargeTimers[i] = Mathf.Max(0f, dashChargeTimers[i] - dt);
                }
            }

            if (skillMovementLocked)
            {
                if (playerHealth != null && playerHealth.IsDead)
                {
                    SetSkillMovementLock(false);
                }
                else
                {
                    skillLockSafetyTimer -= dt;
                    if (skillLockSafetyTimer <= 0f)
                    {
                        SetSkillMovementLock(false);
                    }
                }
            }

            if (useAutomatedInput)
            {
                moveInput = autoMove;
                downHeld = autoDown;
                return;
            }

            if (GameStateManager.Instance != null && GameStateManager.Instance.IsGameplayBlocked)
            {
                moveInput = 0f;
                downHeld = false;
                jumpBufferCounter = 0f;
                return;
            }

            float rawMove = moveAction != null ? moveAction.ReadValue<float>() : 0f;
            float processedMove = LootopiaInputManager.Instance != null
                ? LootopiaInputManager.Instance.ProcessHorizontalInput(rawMove, moveAction?.activeControl)
                : Mathf.Clamp(rawMove, -1f, 1f);
            downHeld = downAction != null && downAction.IsPressed();

            if (skillMovementLocked)
            {
                // Keep reading input without moving or flipping character while Power Strike lock is active
                moveInput = 0f;
                jumpBufferCounter = 0f;
                return;
            }

            moveInput = processedMove;
            if (moveInput > 0.05f) FacingRight = true;
            else if (moveInput < -0.05f) FacingRight = false;

            if (LootopiaInputManager.Instance != null && LootopiaInputManager.Instance.IsGameplayInputSuppressed)
            {
                jumpBufferCounter = 0f;
                return;
            }

            if (dashAction != null && dashAction.WasPressedThisFrame())
            {
                TryPerformDash();
            }

            if (jumpAction != null && jumpAction.WasPressedThisFrame())
            {
                jumpBufferCounter = jumpBuffer;
            }

            if (jumpAction != null && jumpAction.WasReleasedThisFrame())
            {
                ApplyJumpCut();
            }
        }

        private void FixedUpdate()
        {
            if (GameStateManager.Instance != null && GameStateManager.Instance.IsGameplayBlocked)
            {
                if (IsDashing) StopDash();
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                return;
            }

            float dt = Time.fixedDeltaTime;

            if (IsDashing)
            {
                if (playerHealth != null && playerHealth.IsDead)
                {
                    StopDash();
                    return;
                }

                // Sweep player collider horizontally against solid walls so Dash never tunnels through barriers
                wallCastFilter.layerMask = groundLayer;
                float stepDist = dashSpeed * dt;
                int hitCount = playerCollider != null
                    ? playerCollider.Cast(new Vector2(dashDirection, 0f), wallCastFilter, wallCastHits, stepDist + 0.04f)
                    : 0;

                float minWallDist = float.PositiveInfinity;
                for (int i = 0; i < hitCount; i++)
                {
                    var h = wallCastHits[i];
                    if (h.collider == null || h.collider.isTrigger) continue;
                    // Only block on vertical/steep walls opposing our dash direction (ignore flat floor beneath feet)
                    if (h.normal.x * dashDirection < -0.5f && h.distance < minWallDist)
                    {
                        minWallDist = h.distance;
                    }
                }

                float actualSpeed = dashSpeed;
                if (minWallDist < float.PositiveInfinity)
                {
                    float allowed = Mathf.Max(0f, minWallDist - 0.02f);
                    actualSpeed = allowed / Mathf.Max(0.0001f, dt);
                }

                rb.gravityScale = 0f;
                rb.linearVelocity = new Vector2(dashDirection * actualSpeed, 0f);

                dashAfterimageTimer -= dt;
                if (dashAfterimageTimer <= 0f)
                {
                    dashAfterimageTimer = 0.045f;
                    SpawnDashAfterimage();
                }

                dashActiveTimer -= dt;
                if (dashActiveTimer <= 0f)
                {
                    StopDash();
                }
                return;
            }
            timeSinceJump += dt;
            if (knockbackLockTimer > 0f)
            {
                knockbackLockTimer = Mathf.Max(0f, knockbackLockTimer - dt);
            }

            Vector2 checkPos = groundCheck != null ? (Vector2)groundCheck.position : (Vector2)transform.position;
            Collider2D groundHit = Physics2D.OverlapBox(checkPos, groundCheckSize, 0f, groundLayer);

            bool recentlyJumpedUp = rb.linearVelocity.y > 0.1f && timeSinceJump < 0.15f;
            IsGrounded = groundHit != null && !recentlyJumpedUp && !isDroppingThrough;

            if (IsGrounded)
            {
                jumpsRemaining = MaxJumps;
            }
            else if (coyoteCounter <= 0f && jumpsRemaining >= MaxJumps)
            {
                // Walked off a ledge without jumping: leave strictly 1 air jump (Double Jump)
                jumpsRemaining = Mathf.Max(0, MaxJumps - 1);
            }

            coyoteCounter = IsGrounded ? coyoteTime : Mathf.Max(0f, coyoteCounter - dt);
            jumpBufferCounter = Mathf.Max(0f, jumpBufferCounter - dt);

            if (allowJump && !skillMovementLocked && jumpBufferCounter > 0f && jumpsRemaining > 0)
            {
                bool isGroundJump = coyoteCounter > 0f;
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpVelocity);
                jumpBufferCounter = 0f;
                coyoteCounter = 0f;
                timeSinceJump = 0f;
                IsGrounded = false;
                jumpsRemaining = isGroundJump ? Mathf.Max(0, MaxJumps - 1) : Mathf.Max(0, jumpsRemaining - 1);
                if (!isGroundJump)
                {
                    VfxFactory.SpawnBurst(transform.position + Vector3.up * 0.15f, new Color(0.88f, 0.95f, 1f, 0.9f), 8, 3.2f);
                }
                GameStateManager.Instance?.Sfx?.Play(SfxType.Jump, isGroundJump ? 0.72f : 0.65f, isGroundJump ? 1.0f : 1.15f);
            }

            float newVx = rb.linearVelocity.x;
            if (knockbackLockTimer <= 0f)
            {
                float targetVx = skillMovementLocked ? 0f : moveInput * moveSpeed;
                float rate = Mathf.Abs(targetVx) > 0.01f ? acceleration : deceleration;
                if (!IsGrounded)
                {
                    rate *= airControl;
                }
                newVx = Mathf.MoveTowards(rb.linearVelocity.x, targetVx, rate * dt);
            }

            rb.gravityScale = rb.linearVelocity.y < -0.01f
                ? gravityScale * fallGravityMultiplier
                : gravityScale;

            float newVy = Mathf.Max(rb.linearVelocity.y, -maxFallSpeed);
            rb.linearVelocity = new Vector2(newVx, newVy);

            if (!skillMovementLocked)
            {
                if (moveInput > 0.05f)
                {
                    FacingRight = true;
                }
                else if (moveInput < -0.05f)
                {
                    FacingRight = false;
                }
            }

            if (spriteRenderer != null)
            {
                spriteRenderer.flipX = !FacingRight;
            }

            if (transform.position.y < killY)
            {
                Respawn();
            }
        }

        public bool TryPerformDash()
        {
            EnsureDashChargeSlots();
            if (IsDashing || skillMovementLocked) return false;
            if (playerHealth != null && playerHealth.IsDead) return false;
            var gsm = GameStateManager.Instance;
            if (gsm != null && (gsm.CurrentState != GameState.Playing || gsm.IsGameplayBlocked)) return false;

            // Find an available (ready) charge slot and start its independent 2-second recovery timer
            int readySlot = -1;
            for (int i = 0; i < dashChargeTimers.Length; i++)
            {
                if (dashChargeTimers[i] <= 0f)
                {
                    readySlot = i;
                    break;
                }
            }
            if (readySlot < 0) return false;

            IsDashing = true;
            dashDirection = FacingRight ? 1f : -1f;
            dashActiveTimer = Mathf.Clamp(dashDuration, 0.15f, 0.4f);
            dashChargeTimers[readySlot] = Mathf.Max(0.1f, dashCooldown);
            dashAfterimageTimer = 0f;
            knockbackLockTimer = 0f;

            if (spriteRenderer != null)
            {
                spriteRenderer.flipX = !FacingRight;
            }

            // Subtle pixel-art speed lean & temporarily ignore solid enemy colliders so Julian never snags
            transform.localScale = new Vector3(1.08f, 0.93f, 1f);
            SetEnemyCollisionIgnored(true);

            rb.gravityScale = 0f;
            rb.linearVelocity = new Vector2(dashDirection * dashSpeed, 0f);

            gsm?.Sfx?.Play(SfxType.Dash, 0.75f);
            VfxFactory.SpawnBurst(transform.position + new Vector3(-dashDirection * 0.25f, 0.45f, 0f), new Color(0.48f, 0.96f, 0.90f, 1f), 7, 3.2f);
            SpawnDashAfterimage();
            return true;
        }

        public void CancelDash(bool resetCooldown)
        {
            if (IsDashing)
            {
                StopDash();
            }
            else
            {
                SetEnemyCollisionIgnored(false);
                transform.localScale = Vector3.one;
            }

            if (resetCooldown)
            {
                EnsureDashChargeSlots();
                for (int i = 0; i < dashChargeTimers.Length; i++)
                {
                    dashChargeTimers[i] = 0f;
                }
            }
        }

        private void StopDash()
        {
            IsDashing = false;
            dashActiveTimer = 0f;
            transform.localScale = Vector3.one;
            SetEnemyCollisionIgnored(false);
            if (rb != null)
            {
                rb.gravityScale = gravityScale;
                rb.linearVelocity = new Vector2(rb.linearVelocity.x * 0.35f, rb.linearVelocity.y);
            }
        }

        private void SetEnemyCollisionIgnored(bool ignore)
        {
            if (playerCollider == null) return;
            if (ignore)
            {
                ignoredEnemyColliders.Clear();
                var enemies = FindObjectsByType<EnemyController2D>(FindObjectsSortMode.None);
                for (int i = 0; i < enemies.Length; i++)
                {
                    if (enemies[i] == null) continue;
                    var col = enemies[i].GetComponent<Collider2D>();
                    if (col != null && !col.isTrigger)
                    {
                        Physics2D.IgnoreCollision(playerCollider, col, true);
                        ignoredEnemyColliders.Add(col);
                    }
                }
            }
            else
            {
                for (int i = 0; i < ignoredEnemyColliders.Count; i++)
                {
                    var col = ignoredEnemyColliders[i];
                    if (col != null)
                    {
                        Physics2D.IgnoreCollision(playerCollider, col, false);
                    }
                }
                ignoredEnemyColliders.Clear();
            }
        }

        private void SpawnDashAfterimage()
        {
            if (spriteRenderer == null || spriteRenderer.sprite == null) return;
            var ghost = new GameObject("DashAfterimage");
            ghost.transform.position = transform.position;
            ghost.transform.localScale = transform.localScale;
            var gsr = ghost.AddComponent<SpriteRenderer>();
            gsr.sprite = spriteRenderer.sprite;
            gsr.flipX = spriteRenderer.flipX;
            gsr.sortingLayerName = spriteRenderer.sortingLayerName;
            gsr.sortingOrder = spriteRenderer.sortingOrder - 1;
            gsr.color = new Color(0.45f, 0.95f, 0.92f, 0.58f);
            ghost.AddComponent<DashGhostFade>();
        }

        public void ApplyKnockback(Vector2 impulse, float lockDuration = 0.22f)
        {
            if (rb == null) return;
            knockbackLockTimer = Mathf.Max(knockbackLockTimer, lockDuration);
            rb.linearVelocity = impulse;
        }

        public void SetCheckpoint(Vector3 position)
        {
            checkpointPosition = position;
            hasCheckpoint = true;
        }

        public void TeleportTo(Vector3 position, bool facingRight)
        {
            SetSkillMovementLock(false);
            if (IsDashing) StopDash();
            FacingRight = facingRight;
            if (spriteRenderer != null) spriteRenderer.flipX = !FacingRight;
            transform.position = position;
            if (rb != null)
            {
                rb.position = position;
                rb.linearVelocity = Vector2.zero;
            }
            coyoteCounter = 0f;
            jumpBufferCounter = 0f;
            knockbackLockTimer = 0f;
            moveInput = 0f;
            Physics2D.SyncTransforms();
        }

        public void ResetCheckpointToSpawn()
        {
            hasCheckpoint = false;
            checkpointPosition = spawnPoint != null ? spawnPoint.position : Vector3.zero;
        }

        public void Respawn()
        {
            SetSkillMovementLock(false);
            if (IsDashing) StopDash();
            Vector3 targetPos = CheckpointPosition;
            transform.position = targetPos;
            rb.position = targetPos;
            rb.linearVelocity = Vector2.zero;
            coyoteCounter = 0f;
            jumpBufferCounter = 0f;
            knockbackLockTimer = 0f;
            Respawned?.Invoke();
        }

        /// <summary>
        /// DevTools hook for automated testing. Overrides physical input while active.
        /// </summary>
        public void SetAutomatedInput(float move, bool down, bool jumpPressed, bool jumpHeld)
        {
            useAutomatedInput = true;
            autoMove = Mathf.Clamp(move, -1f, 1f);
            autoDown = down;
            autoJumpHeld = jumpHeld;
            moveInput = autoMove;
            downHeld = autoDown;

            if (jumpPressed)
            {
                jumpBufferCounter = jumpBuffer;
            }
            if (prevAutoJumpHeld && !jumpHeld)
            {
                ApplyJumpCut();
            }
            prevAutoJumpHeld = jumpHeld;
        }

        public void ClearAutomatedInput()
        {
            useAutomatedInput = false;
            autoMove = 0f;
            autoDown = false;
            autoJumpHeld = false;
            prevAutoJumpHeld = false;
            moveInput = 0f;
            downHeld = false;
        }

        private void ApplyJumpCut()
        {
            if (rb != null && rb.linearVelocity.y > 0.1f && !isDroppingThrough)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * jumpCutMultiplier);
            }
        }

        private IEnumerator DisablePlatformCollisionTemporarily(Collider2D platformCol, float duration)
        {
            isDroppingThrough = true;
            if (playerCollider != null && platformCol != null)
            {
                Physics2D.IgnoreCollision(playerCollider, platformCol, true);
            }

            yield return new WaitForSeconds(duration);

            if (playerCollider != null && platformCol != null)
            {
                Physics2D.IgnoreCollision(playerCollider, platformCol, false);
            }
            isDroppingThrough = false;
        }

        private void OnDrawGizmosSelected()
        {
            if (groundCheck == null) return;
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(groundCheck.position, groundCheckSize);
        }
    }

    /// <summary>
    /// Lightweight pixel-art afterimage fade component for Julian's Dash trail.
    /// </summary>
    public class DashGhostFade : MonoBehaviour
    {
        private SpriteRenderer sr;
        private float elapsed;
        private const float Lifetime = 0.20f;

        private void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / Lifetime);
            if (sr != null)
            {
                Color c = sr.color;
                c.a = 0.58f * (1f - t);
                sr.color = c;
            }
            if (t >= 1f)
            {
                Destroy(gameObject);
            }
        }
    }
}
