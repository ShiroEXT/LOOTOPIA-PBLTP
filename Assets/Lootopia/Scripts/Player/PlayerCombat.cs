using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Lootopia
{
    [RequireComponent(typeof(PlayerController2D))]
    public class PlayerCombat : MonoBehaviour
    {
        [Header("Melee Attack & 3-Hit Combo (Edge-to-Edge Measured 180-PPU Sword Frames)")]
        [SerializeField] private int attackDamage = 25;
        [SerializeField] private float attackRange = 3.32f;
        [SerializeField] private float attackRadius = 0.95f;
        [SerializeField] private float attackStartOffsetX = -0.35f;
        [SerializeField] private float attack1Height = 1.60f;
        [SerializeField] private float attack2Height = 2.25f;
        [SerializeField] private float attackStartupSeconds = 0.11f;
        [SerializeField] private float attackActiveSeconds = 0.17f;
        [SerializeField] private float attackCooldown = 0.34f;
        [SerializeField] private float comboWindow = 0.85f;
        [SerializeField] private float knockbackForce = 7.5f;
        [SerializeField] private Sprite slashSprite;

        [Header("Skill 2 — Power Strike (Key Q, Edge-to-Edge Measured 2960x800 Ultimate Beam)")]
        [SerializeField] private int powerStrikeDamageMultiplier = LootopiaRules.PowerStrikeDamageMultiplier;
        [SerializeField] private float powerStrikeCooldown = LootopiaRules.PowerStrikeCooldownSeconds;
        [SerializeField] private float powerStrikeRange = 15.32f;
        [SerializeField] private float powerStrikeStartOffsetX = -0.80f;
        [SerializeField] private float powerStrikeHeight = 3.95f;
        [SerializeField] private float powerStrikeStartupSeconds = 0.28f;
        [SerializeField] private float powerStrikeActiveSeconds = 0.22f;
        [SerializeField] private float powerStrikeRecoverySeconds = 0.36f;
        [SerializeField] private float powerStrikeKnockback = 10.5f;
        [SerializeField] private Sprite powerStrikeSprite;

        [Header("Skill 3 — Parry (Key E, 0.25s Window, 2.0s Cooldown, Reduces Boss Damage to 2 HP)")]
        [SerializeField] private float parryActiveWindow = LootopiaRules.ParryActiveWindowSeconds;
        [SerializeField] private float parryCooldown = LootopiaRules.ParryCooldownSeconds;

        [Header("Debug Visualization (Editor Scene View Only)")]
        [SerializeField] private bool showHitboxGizmos = true;

        public int BasicAttackDamage => Mathf.Max(1, attackDamage);
        public int PowerStrikeDamageMultiplier => Mathf.Max(1, powerStrikeDamageMultiplier);
        public int PowerStrikeDamage => BasicAttackDamage * PowerStrikeDamageMultiplier;
        public float PowerStrikeCooldownRemaining => powerStrikeCooldownTimer;
        public float PowerStrikeCooldownDuration => Mathf.Max(0.01f, powerStrikeCooldown);
        public float BasicAttackMaxReach => attackRange;
        public float PowerStrikeMaxReach => powerStrikeRange;
        public float PowerStrikeTotalLockDuration => powerStrikeStartupSeconds + powerStrikeActiveSeconds + powerStrikeRecoverySeconds;
        public bool IsBasicAttackInProgress => basicAttackRoutine != null;
        public bool IsBasicAttackHitboxActive => basicHitboxActive;
        public bool IsPowerStrikeInProgress => powerStrikeRoutine != null;
        public bool IsPowerStrikeHitboxActive => powerHitboxActive;
        public bool IsParryActive => parryActiveTimer > 0f;
        public float ParryActiveRemaining => parryActiveTimer;
        public float ParryCooldownRemaining => parryCooldownTimer;
        public float ParryCooldownDuration => Mathf.Max(0.01f, parryCooldown);
        public int ParrySuccessCount { get; private set; }
        public int LastPowerStrikeHitCount { get; private set; }
        public int LastBasicAttackHitCount { get; private set; }

        public void SetBasicAttackDamage(int newDamage)
        {
            attackDamage = Mathf.Max(1, newDamage);
        }

        private PlayerController2D controller;
        private PlayerHealth playerHealth;
        private PlayerSpriteAnimator spriteAnimator;
        private CameraFollow2D cameraFollow;
        private InputAction attackAction;
        private InputAction mouseAttackAction;
        private InputAction powerStrikeAction;
        private InputAction parryAction;
        private float cooldownTimer;
        private float powerStrikeCooldownTimer;
        private float parryActiveTimer;
        private float parryCooldownTimer;
        private GameObject parryShieldVisual;
        private SpriteRenderer parryShieldRenderer;
        private int comboStep;
        private float comboResetTimer;
        private GameObject slashVisual;
        private SpriteRenderer slashRenderer;
        private Coroutine slashRoutine;
        private GameObject powerWaveVisual;
        private SpriteRenderer powerWaveRenderer;
        private Coroutine powerWaveRoutine;
        private Coroutine basicAttackRoutine;
        private Coroutine powerStrikeRoutine;
        private bool basicHitboxActive;
        private bool powerHitboxActive;
        private int activeBasicStep;
        private float lockedAttackDir = 1f;
        private readonly List<Collider2D> overlapResults = new List<Collider2D>(16);

        private void Awake()
        {
            controller = GetComponent<PlayerController2D>();
            playerHealth = GetComponent<PlayerHealth>();
            spriteAnimator = GetComponent<PlayerSpriteAnimator>();
            powerStrikeDamageMultiplier = LootopiaRules.PowerStrikeDamageMultiplier;
            powerStrikeCooldown = LootopiaRules.PowerStrikeCooldownSeconds;
            // Enforce exact measured edge-to-edge visual hitbox spans (Attack1/2: [-0.35..3.32], Ultimate: [-0.80..15.32])
            attackRange = 3.32f;
            attackStartOffsetX = -0.35f;
            attack1Height = 1.60f;
            attack2Height = 2.25f;
            powerStrikeRange = 15.32f;
            powerStrikeStartOffsetX = -0.80f;
            powerStrikeHeight = 3.95f;
            parryActiveWindow = LootopiaRules.ParryActiveWindowSeconds;
            parryCooldown = LootopiaRules.ParryCooldownSeconds;
            EnsureSlashVisual();
            EnsurePowerWaveVisual();
            EnsureParryShieldVisual();
        }

        private void OnEnable()
        {
            LootopiaInputManager.OnBindingsChanged += RebuildCombatActions;
            RebuildCombatActions();
        }

        private void OnDisable()
        {
            LootopiaInputManager.OnBindingsChanged -= RebuildCombatActions;
            CancelActiveSkills(false);
            DisposeCombatActions();
        }

        private void RebuildCombatActions()
        {
            DisposeCombatActions();

            attackAction = new InputAction("Attack", InputActionType.Button);
            attackAction.AddBinding("<Keyboard>/j");
            attackAction.AddBinding("<Keyboard>/f");
            attackAction.AddBinding("<Keyboard>/k");
            attackAction.AddBinding(LootopiaInputManager.StaticGetBindingPath(RebindableGamepadAction.Attack));
            attackAction.AddBinding("<Gamepad>/rightTrigger");
            attackAction.Enable();

            mouseAttackAction = new InputAction("MouseAttack", InputActionType.Button);
            mouseAttackAction.AddBinding("<Mouse>/leftButton");
            mouseAttackAction.Enable();

            powerStrikeAction = new InputAction("PowerStrike", InputActionType.Button);
            powerStrikeAction.AddBinding("<Keyboard>/q");
            powerStrikeAction.AddBinding(LootopiaInputManager.StaticGetBindingPath(RebindableGamepadAction.PowerStrike));
            powerStrikeAction.Enable();

            parryAction = new InputAction("Parry", InputActionType.Button);
            parryAction.AddBinding("<Keyboard>/e");
            parryAction.Enable();
        }

        private void DisposeCombatActions()
        {
            attackAction?.Disable();
            attackAction?.Dispose();
            attackAction = null;

            mouseAttackAction?.Disable();
            mouseAttackAction?.Dispose();
            mouseAttackAction = null;

            powerStrikeAction?.Disable();
            powerStrikeAction?.Dispose();
            powerStrikeAction = null;

            parryAction?.Disable();
            parryAction?.Dispose();
            parryAction = null;
        }

        public int ComboStep => comboStep;

        private void Update()
        {
            if (cooldownTimer > 0f)
            {
                cooldownTimer = Mathf.Max(0f, cooldownTimer - Time.deltaTime);
            }
            if (comboResetTimer > 0f)
            {
                comboResetTimer = Mathf.Max(0f, comboResetTimer - Time.deltaTime);
                if (comboResetTimer <= 0f) comboStep = 0;
            }
            if (powerStrikeCooldownTimer > 0f)
            {
                powerStrikeCooldownTimer = Mathf.Max(0f, powerStrikeCooldownTimer - Time.deltaTime);
            }
            if (parryCooldownTimer > 0f)
            {
                parryCooldownTimer = Mathf.Max(0f, parryCooldownTimer - Time.deltaTime);
            }
            if (parryActiveTimer > 0f)
            {
                parryActiveTimer = Mathf.Max(0f, parryActiveTimer - Time.deltaTime);
                UpdateParryVisualTransform();
                if (parryActiveTimer <= 0f)
                {
                    if (parryShieldVisual != null) parryShieldVisual.SetActive(false);
                    spriteAnimator?.CancelParryAnimation();
                }
            }

            if (GameStateManager.Instance != null && GameStateManager.Instance.IsGameplayBlocked)
            {
                return;
            }
            if (playerHealth != null && playerHealth.IsDead)
            {
                return;
            }
            if (LootopiaInputManager.Instance != null && LootopiaInputManager.Instance.IsGameplayInputSuppressed)
            {
                return;
            }

            if (parryAction != null && parryAction.WasPressedThisFrame())
            {
                bool consumedByMerchant = MerchantNPC.IsAnyPlayerInInteractRange || MerchantNPC.LastInteractConsumedFrame == Time.frameCount;
                if (!consumedByMerchant && TryActivateParry())
                {
                    return;
                }
            }

            if (IsParryActive)
            {
                return;
            }

            if (powerStrikeAction != null && powerStrikeAction.WasPressedThisFrame())
            {
                if (TryPerformPowerStrike(out _))
                {
                    return;
                }
            }

            if (IsPowerStrikeInProgress)
            {
                return;
            }

            bool pressedKey = false;
            if (attackAction != null && attackAction.WasPressedThisFrame())
            {
                // Context guard: when standing at Merchant NPC, gamepad X/Square triggers NPC interaction
                // rather than swinging Julian's sword (RT/R2 or keyboard J/F/K remain available).
                var ctrl = attackAction.activeControl;
                bool isSharedGamepadInteract = ctrl != null && ctrl.device is Gamepad && ctrl.name != "rightTrigger";
                bool consumedByNpc = isSharedGamepadInteract &&
                                     (MerchantNPC.IsAnyPlayerInInteractRange || MerchantNPC.LastInteractConsumedFrame == Time.frameCount);
                if (!consumedByNpc)
                {
                    pressedKey = true;
                }
            }
            bool pressedMouse = mouseAttackAction != null && mouseAttackAction.WasPressedThisFrame() && !IsPointerOverUI();

            if ((pressedKey || pressedMouse) && cooldownTimer <= 0f && !IsBasicAttackInProgress)
            {
                PerformAttack();
            }
        }

        public int TriggerAutomatedAttack()
        {
            if (IsPowerStrikeInProgress) return 0;
            cooldownTimer = 0f;
            int step = comboStep;
            comboStep = (comboStep + 1) % 3;
            comboResetTimer = comboWindow;
            float dir = controller != null && !controller.FacingRight ? -1f : 1f;
            GameStateManager.Instance?.Sfx?.Play(SfxType.Attack, step == 2 ? 0.95f : 0.8f);
            spriteAnimator?.PlayAttack(step);
            var hitSet = new HashSet<EnemyController2D>();
            int hits = EvaluateBasicAttackBox(dir, step, hitSet);
            LastBasicAttackHitCount = hits;
            return hits;
        }

        public int PerformAttack()
        {
            if (IsPowerStrikeInProgress || IsBasicAttackInProgress) return 0;

            int step = comboStep;
            comboStep = (comboStep + 1) % 3;
            comboResetTimer = comboWindow;
            cooldownTimer = step == 2 ? attackCooldown * 1.18f : attackCooldown;

            float dir = controller != null && !controller.FacingRight ? -1f : 1f;
            lockedAttackDir = dir;
            activeBasicStep = step;
            LastBasicAttackHitCount = 0;

            GameStateManager.Instance?.Sfx?.Play(SfxType.Attack, step == 2 ? 0.95f : 0.8f);
            spriteAnimator?.PlayAttack(step);
            if (spriteAnimator == null || !spriteAnimator.HasAttackAnimations)
            {
                ShowSlash(dir, step);
            }

            basicAttackRoutine = StartCoroutine(BasicAttackHitboxRoutine(dir, step));
            return 0;
        }

        private IEnumerator BasicAttackHitboxRoutine(float dir, int step)
        {
            basicHitboxActive = false;
            var hitSet = new HashSet<EnemyController2D>();

            // 1. Startup (frames 0-1 windup: hitbox strictly OFF)
            float startup = Mathf.Max(0f, attackStartupSeconds);
            float t = 0f;
            while (t < startup)
            {
                if (ShouldAbortCombatAction())
                {
                    basicHitboxActive = false;
                    basicAttackRoutine = null;
                    yield break;
                }
                t += Time.deltaTime;
                yield return null;
            }

            // 2. Active sword contact window (frames 2-4: hitbox ON, max 1 hit per enemy)
            basicHitboxActive = true;
            float active = Mathf.Max(0.04f, attackActiveSeconds);
            float a = 0f;
            bool shookFinisher = false;
            while (a < active)
            {
                if (ShouldAbortCombatAction())
                {
                    basicHitboxActive = false;
                    basicAttackRoutine = null;
                    yield break;
                }

                int newHits = EvaluateBasicAttackBox(dir, step, hitSet);
                if (newHits > 0)
                {
                    LastBasicAttackHitCount += newHits;
                    if (step == 2 && !shookFinisher)
                    {
                        shookFinisher = true;
                        if (cameraFollow == null) cameraFollow = FindFirstObjectByType<CameraFollow2D>();
                        cameraFollow?.TriggerShake(0.08f, 0.10f);
                    }
                }

                a += Time.deltaTime;
                yield return null;
            }

            // 3. Deactivate hitbox cleanly before recovery frame
            basicHitboxActive = false;
            basicAttackRoutine = null;
        }

        private void GetBasicAttackBox(float dir, int step, out Vector2 center, out Vector2 size)
        {
            float reach = Mathf.Max(1.0f, attackRange);
            float startX = Mathf.Clamp(attackStartOffsetX, -1.5f, reach - 0.5f);
            float width = Mathf.Max(0.6f, reach - startX);
            float height = (step % 2 == 1) ? Mathf.Max(1.2f, attack2Height) : Mathf.Max(1.0f, attack1Height);
            float centerX = startX + width * 0.5f;
            float centerY = height * 0.5f;
            center = (Vector2)transform.position + new Vector2(dir * centerX, centerY);
            size = new Vector2(width, height);
        }

        private int EvaluateBasicAttackBox(float dir, int step, HashSet<EnemyController2D> hitSet)
        {
            GetBasicAttackBox(dir, step, out Vector2 boxCenter, out Vector2 boxSize);
            var filter = ContactFilter2D.noFilter;
            filter.useTriggers = true;
            overlapResults.Clear();
            int count = Physics2D.OverlapBox(boxCenter, boxSize, 0f, filter, overlapResults);

            int enemiesHit = 0;
            for (int i = 0; i < count; i++)
            {
                var col = overlapResults[i];
                if (col == null || col.gameObject == gameObject) continue;
                var enemy = col.GetComponent<EnemyController2D>();
                if (enemy == null || enemy.IsDead || !hitSet.Add(enemy)) continue;

                float kbMult = step == 2 ? 1.25f : 1.0f;
                Vector2 kb = new Vector2(dir * knockbackForce * kbMult, step == 2 ? 4.2f : 3.8f);
                enemy.TakeDamage(BasicAttackDamage, kb);
                VfxFactory.SpawnBurst(
                    enemy.transform.position + Vector3.up * 0.55f,
                    step == 2 ? new Color(1f, 0.90f, 0.42f, 1f) : new Color(0.75f, 0.96f, 1f, 1f),
                    step == 2 ? 10 : 6,
                    step == 2 ? 4.8f : 3.6f);
                enemiesHit++;
            }

            return enemiesHit;
        }

        public bool TryPerformPowerStrike(out int enemiesHit)
        {
            enemiesHit = 0;
            if (powerStrikeCooldownTimer > 0f || IsPowerStrikeInProgress) return false;
            if (playerHealth != null && playerHealth.IsDead) return false;
            var gsm = GameStateManager.Instance;
            if (gsm != null && (gsm.CurrentState != GameState.Playing || gsm.IsGameplayBlocked)) return false;

            // Cancel any active basic attack hitbox cleanly before starting Power Strike
            if (basicAttackRoutine != null)
            {
                StopCoroutine(basicAttackRoutine);
                basicAttackRoutine = null;
            }
            basicHitboxActive = false;

            powerStrikeCooldownTimer = Mathf.Max(0.1f, powerStrikeCooldown);
            float dir = controller != null && !controller.FacingRight ? -1f : 1f;
            lockedAttackDir = dir;
            LastPowerStrikeHitCount = 0;

            float totalLock = PowerStrikeTotalLockDuration;
            controller?.SetSkillMovementLock(true, totalLock + 0.35f);

            gsm?.Sfx?.Play(SfxType.PowerStrike, 0.92f);
            spriteAnimator?.PlayPowerStrike();
            if (spriteAnimator == null || !spriteAnimator.HasPowerStrikeAnimation)
            {
                ShowPowerStrikeWave(dir);
            }
            VfxFactory.SpawnBurst(transform.position + new Vector3(dir * 0.7f, 0.75f, 0f), new Color(1f, 0.86f, 0.36f, 1f), 12, 5.2f);

            powerStrikeRoutine = StartCoroutine(PowerStrikeExecutionRoutine(dir));
            return true;
        }

        private IEnumerator PowerStrikeExecutionRoutine(float dir)
        {
            powerHitboxActive = false;
            var hitSet = new HashSet<EnemyController2D>();
            bool triggeredImpactFeedback = false;

            try
            {
                // 1. Startup / Charge-up (frames 0-4, ~0.28s): movement locked, hitbox strictly OFF
                float startup = Mathf.Max(0.05f, powerStrikeStartupSeconds);
                float t = 0f;
                while (t < startup)
                {
                    if (ShouldAbortCombatAction()) yield break;
                    t += Time.deltaTime;
                    yield return null;
                }

                // 2. Active Wave Contact Window (frames 5-8, ~0.22s): wide hitbox ON, max 1 hit per enemy
                powerHitboxActive = true;
                float active = Mathf.Max(0.05f, powerStrikeActiveSeconds);
                float a = 0f;
                while (a < active)
                {
                    if (ShouldAbortCombatAction()) yield break;

                    int newHits = EvaluatePowerStrikeBox(dir, hitSet);
                    if (newHits > 0)
                    {
                        LastPowerStrikeHitCount += newHits;
                        if (!triggeredImpactFeedback)
                        {
                            triggeredImpactFeedback = true;
                            if (cameraFollow == null) cameraFollow = FindFirstObjectByType<CameraFollow2D>();
                            cameraFollow?.TriggerShake(0.16f, 0.18f);
                            LootopiaInputManager.Instance?.TriggerVibration(0.22f, 0.38f, 0.14f);
                        }
                    }

                    a += Time.deltaTime;
                    yield return null;
                }

                // 3. Recovery (frames 9-15, ~0.36s): hitbox strictly OFF, brief recovery lock before returning control
                powerHitboxActive = false;
                float recovery = Mathf.Max(0f, powerStrikeRecoverySeconds);
                float r = 0f;
                while (r < recovery)
                {
                    if (ShouldAbortCombatAction()) yield break;
                    r += Time.deltaTime;
                    yield return null;
                }
            }
            finally
            {
                powerHitboxActive = false;
                powerStrikeRoutine = null;
                controller?.SetSkillMovementLock(false);
            }
        }

        private void GetPowerStrikeBox(float dir, out Vector2 center, out Vector2 size)
        {
            float reach = Mathf.Max(2.5f, powerStrikeRange);
            float startX = Mathf.Clamp(powerStrikeStartOffsetX, -2.0f, reach - 1.0f);
            float width = Mathf.Max(1.0f, reach - startX);
            float height = Mathf.Max(1.6f, powerStrikeHeight);
            float centerX = startX + width * 0.5f;
            float centerY = height * 0.5f;
            center = (Vector2)transform.position + new Vector2(dir * centerX, centerY);
            size = new Vector2(width, height);
        }

        private int EvaluatePowerStrikeBox(float dir, HashSet<EnemyController2D> hitSet)
        {
            GetPowerStrikeBox(dir, out Vector2 boxCenter, out Vector2 boxSize);
            var filter = ContactFilter2D.noFilter;
            filter.useTriggers = true;
            overlapResults.Clear();
            int count = Physics2D.OverlapBox(boxCenter, boxSize, 0f, filter, overlapResults);

            int enemiesHit = 0;
            for (int i = 0; i < count; i++)
            {
                var col = overlapResults[i];
                if (col == null || col.gameObject == gameObject) continue;
                var enemy = col.GetComponent<EnemyController2D>();
                if (enemy == null || enemy.IsDead) continue;
                // Strictly damage each unique enemy at most ONCE per Power Strike activation
                if (!hitSet.Add(enemy)) continue;

                Vector2 kb = new Vector2(dir * powerStrikeKnockback, 4.4f);
                enemy.TakeDamage(PowerStrikeDamage, kb);
                VfxFactory.SpawnBurst(enemy.transform.position + Vector3.up * 0.6f, new Color(1f, 0.62f, 0.32f, 1f), 14, 5.8f);
                enemiesHit++;
            }

            return enemiesHit;
        }

        private bool ShouldAbortCombatAction()
        {
            if (playerHealth != null && playerHealth.IsDead) return true;
            var gsm = GameStateManager.Instance;
            return gsm != null && (gsm.CurrentState != GameState.Playing || gsm.IsTransitioningToBoss);
        }

        public bool TryActivateParry()
        {
            var gsm = GameStateManager.Instance;
            if (gsm != null && (gsm.CurrentState != GameState.Playing || gsm.IsGameplayBlocked)) return false;
            if (playerHealth != null && (playerHealth.IsDead || playerHealth.IsInvulnerable)) return false;
            if (parryCooldownTimer > 0f || parryActiveTimer > 0f) return false;
            if (IsPowerStrikeInProgress || IsBasicAttackInProgress) return false;
            if (controller != null && controller.IsDashing) return false;

            parryActiveTimer = Mathf.Max(0.05f, parryActiveWindow);
            parryCooldownTimer = Mathf.Max(0.1f, parryCooldown);

            // Face nearest active Boss if nearby so guard stance faces the incoming attack
            var boss = FindNearestActiveBoss(9f);
            if (boss != null && controller != null)
            {
                var sr = GetComponent<SpriteRenderer>();
                if (sr != null) sr.flipX = boss.transform.position.x < transform.position.x;
            }

            spriteAnimator?.PlayParry(parryActiveTimer);
            UpdateParryVisualTransform();
            if (parryShieldVisual != null) parryShieldVisual.SetActive(true);
            gsm?.Sfx?.Play(SfxType.UiClick, 0.55f, 1.35f);
            return true;
        }

        public void NotifyParrySuccess(Vector2 incomingKnockback)
        {
            parryActiveTimer = 0f;
            ParrySuccessCount++;
            if (parryShieldVisual != null) parryShieldVisual.SetActive(false);
            spriteAnimator?.CancelParryAnimation();

            // Orient Julian toward the incoming attack source
            var sr = GetComponent<SpriteRenderer>();
            if (sr != null && Mathf.Abs(incomingKnockback.x) > 0.05f)
            {
                sr.flipX = incomingKnockback.x > 0f; // knockback pushes right -> attacker is on the left
            }

            float dir = (sr != null && sr.flipX) ? -1f : 1f;
            Vector3 impactPos = transform.position + new Vector3(dir * 0.65f, 0.85f, 0f);
            VfxFactory.SpawnBurst(impactPos, new Color(0.55f, 0.96f, 1f, 1f), 16, 6.2f);
            VfxFactory.SpawnBurst(impactPos, new Color(1f, 0.88f, 0.42f, 1f), 12, 4.8f);

            GameStateManager.Instance?.Sfx?.Play(SfxType.Parry, 0.95f, 1.0f);
            if (cameraFollow == null) cameraFollow = FindFirstObjectByType<CameraFollow2D>();
            cameraFollow?.TriggerShake(0.11f, 0.12f);
            LootopiaInputManager.Instance?.TriggerVibration(0.28f, 0.36f, 0.12f);
        }

        private EnemyController2D FindNearestActiveBoss(float maxDist)
        {
            var enemies = FindObjectsByType<EnemyController2D>(FindObjectsSortMode.None);
            EnemyController2D best = null;
            float bestD = maxDist;
            for (int i = 0; i < enemies.Length; i++)
            {
                var e = enemies[i];
                if (e == null || !e.IsBoss || e.IsDead) continue;
                float d = Vector2.Distance(transform.position, e.transform.position);
                if (d < bestD)
                {
                    bestD = d;
                    best = e;
                }
            }
            return best;
        }

        private void EnsureParryShieldVisual()
        {
            if (parryShieldVisual != null) return;
            parryShieldVisual = new GameObject("ParryShieldVisual");
            parryShieldVisual.transform.SetParent(transform, false);
            parryShieldRenderer = parryShieldVisual.AddComponent<SpriteRenderer>();
            parryShieldRenderer.sprite = CreateParryArcSprite();
            parryShieldRenderer.sortingLayerName = "Characters";
            parryShieldRenderer.sortingOrder = 14;
            parryShieldRenderer.color = new Color(0.60f, 0.96f, 1f, 0.92f);
            parryShieldVisual.SetActive(false);
        }

        private void UpdateParryVisualTransform()
        {
            if (parryShieldVisual == null) return;
            var sr = GetComponent<SpriteRenderer>();
            bool facingLeft = sr != null && sr.flipX;
            float dir = facingLeft ? -1f : 1f;
            parryShieldVisual.transform.localPosition = new Vector3(dir * 0.58f, 0.82f, 0f);
            parryShieldVisual.transform.localScale = new Vector3(dir * 0.95f, 1.15f, 1f);
        }

        private static Sprite CreateParryArcSprite()
        {
            const int w = 16;
            const int h = 28;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            for (int y = 0; y < h; y++)
            {
                float ny = (y - (h - 1) * 0.5f) / (h * 0.5f);
                float arcX = 11.5f - ny * ny * 7.5f;
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Abs(x - arcX);
                    if (dx <= 1.25f) tex.SetPixel(x, y, Color.white);
                    else if (dx <= 2.4f) tex.SetPixel(x, y, new Color(0.45f, 0.88f, 1f, 0.85f));
                    else tex.SetPixel(x, y, Color.clear);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 20f);
        }

        public void CancelParryOnly()
        {
            parryActiveTimer = 0f;
            if (parryShieldVisual != null) parryShieldVisual.SetActive(false);
            spriteAnimator?.CancelParryAnimation();
        }

        public void CancelActiveSkills(bool resetCooldowns)
        {
            parryActiveTimer = 0f;
            if (parryShieldVisual != null) parryShieldVisual.SetActive(false);
            spriteAnimator?.CancelParryAnimation();
            if (basicAttackRoutine != null)
            {
                StopCoroutine(basicAttackRoutine);
                basicAttackRoutine = null;
            }
            basicHitboxActive = false;

            if (powerStrikeRoutine != null)
            {
                StopCoroutine(powerStrikeRoutine);
                powerStrikeRoutine = null;
            }
            powerHitboxActive = false;
            controller?.SetSkillMovementLock(false);

            if (slashRoutine != null)
            {
                StopCoroutine(slashRoutine);
                slashRoutine = null;
            }
            if (slashVisual != null) slashVisual.SetActive(false);

            if (powerWaveRoutine != null)
            {
                StopCoroutine(powerWaveRoutine);
                powerWaveRoutine = null;
            }
            if (powerWaveVisual != null) powerWaveVisual.SetActive(false);
            if (controller == null || !controller.IsDashing)
            {
                transform.localScale = Vector3.one;
            }

            if (resetCooldowns)
            {
                cooldownTimer = 0f;
                comboStep = 0;
                comboResetTimer = 0f;
                powerStrikeCooldownTimer = 0f;
                parryCooldownTimer = 0f;
            }
        }

        private void OnDrawGizmos()
        {
            if (!showHitboxGizmos) return;
            float dir = (IsBasicAttackInProgress || IsPowerStrikeInProgress)
                ? lockedAttackDir
                : (controller != null && !controller.FacingRight ? -1f : 1f);

            // Basic Attack hitbox visualization
            GetBasicAttackBox(dir, activeBasicStep, out Vector2 bCenter, out Vector2 bSize);
            if (basicHitboxActive)
            {
                Gizmos.color = new Color(0.25f, 1f, 0.55f, 0.32f);
                Gizmos.DrawCube(bCenter, new Vector3(bSize.x, bSize.y, 0.05f));
                Gizmos.color = new Color(0.25f, 1f, 0.55f, 1f);
            }
            else
            {
                Gizmos.color = new Color(0.35f, 0.85f, 1f, 0.45f);
            }
            Gizmos.DrawWireCube(bCenter, new Vector3(bSize.x, bSize.y, 0.05f));

            // Power Strike hitbox visualization
            GetPowerStrikeBox(dir, out Vector2 pCenter, out Vector2 pSize);
            if (powerHitboxActive)
            {
                Gizmos.color = new Color(1f, 0.45f, 0.18f, 0.30f);
                Gizmos.DrawCube(pCenter, new Vector3(pSize.x, pSize.y, 0.05f));
                Gizmos.color = new Color(1f, 0.45f, 0.18f, 1f);
            }
            else
            {
                Gizmos.color = new Color(1f, 0.82f, 0.25f, 0.35f);
            }
            Gizmos.DrawWireCube(pCenter, new Vector3(pSize.x, pSize.y, 0.05f));

            // Facing / Attack direction arrow
            Vector3 origin = transform.position + Vector3.up * 0.85f;
            Vector3 tip = origin + Vector3.right * (dir * 1.25f);
            Gizmos.color = Color.white;
            Gizmos.DrawLine(origin, tip);
        }

        private void EnsureSlashVisual()
        {
            Transform existing = transform.Find("SlashVisual");
            if (existing != null)
            {
                slashVisual = existing.gameObject;
                slashRenderer = slashVisual.GetComponent<SpriteRenderer>();
            }
            else
            {
                slashVisual = new GameObject("SlashVisual");
                slashVisual.transform.SetParent(transform, false);
                slashRenderer = slashVisual.AddComponent<SpriteRenderer>();
                slashRenderer.sortingLayerName = "Characters";
                slashRenderer.sortingOrder = 8;
            }

            if (slashSprite != null && slashRenderer != null)
            {
                slashRenderer.sprite = slashSprite;
            }
            slashVisual.SetActive(false);
        }

        private void ShowSlash(float dir, int step = 0)
        {
            if (slashVisual == null) EnsureSlashVisual();
            if (slashVisual == null) return;

            float reach = step == 2 ? 1.15f : 0.95f;
            float rotZ = step == 0 ? 12f : (step == 1 ? -18f : 0f);
            float scale = step == 2 ? 1.28f : (step == 1 ? 1.08f : 1.0f);

            slashVisual.transform.localPosition = new Vector3(dir * reach, 0.75f, 0f);
            slashVisual.transform.localRotation = Quaternion.Euler(0f, 0f, dir < 0f ? -rotZ : rotZ);
            slashVisual.transform.localScale = Vector3.one * scale;
            if (slashRenderer != null)
            {
                slashRenderer.flipX = dir < 0f;
                slashRenderer.color = step == 2 ? new Color(1f, 0.90f, 0.56f, 1f) : Color.white;
                if (slashSprite != null && slashRenderer.sprite == null)
                {
                    slashRenderer.sprite = slashSprite;
                }
            }

            if (slashRoutine != null) StopCoroutine(slashRoutine);
            slashRoutine = StartCoroutine(SlashFlashCoroutine());
        }

        private IEnumerator SlashFlashCoroutine()
        {
            slashVisual.SetActive(true);
            yield return new WaitForSeconds(0.14f);
            slashVisual.SetActive(false);
        }

        private void EnsurePowerWaveVisual()
        {
            Transform existing = transform.Find("PowerStrikeVisual");
            if (existing != null)
            {
                powerWaveVisual = existing.gameObject;
                powerWaveRenderer = powerWaveVisual.GetComponent<SpriteRenderer>();
            }
            else
            {
                powerWaveVisual = new GameObject("PowerStrikeVisual");
                powerWaveVisual.transform.SetParent(transform, false);
                powerWaveRenderer = powerWaveVisual.AddComponent<SpriteRenderer>();
                powerWaveRenderer.sortingLayerName = "Characters";
                powerWaveRenderer.sortingOrder = 9;
            }

            if (powerWaveRenderer != null)
            {
                powerWaveRenderer.sprite = powerStrikeSprite != null ? powerStrikeSprite : BuildFallbackWaveSprite();
            }
            powerWaveVisual.SetActive(false);
        }

        private void ShowPowerStrikeWave(float dir)
        {
            if (powerWaveVisual == null) EnsurePowerWaveVisual();
            if (powerWaveVisual == null) return;

            if (powerWaveRenderer != null && powerWaveRenderer.sprite == null)
            {
                powerWaveRenderer.sprite = powerStrikeSprite != null ? powerStrikeSprite : BuildFallbackWaveSprite();
            }

            if (powerWaveRoutine != null) StopCoroutine(powerWaveRoutine);
            powerWaveRoutine = StartCoroutine(PowerStrikeWaveCoroutine(dir));
        }

        private IEnumerator PowerStrikeWaveCoroutine(float dir)
        {
            powerWaveVisual.SetActive(true);
            if (powerWaveRenderer != null)
            {
                powerWaveRenderer.flipX = dir < 0f;
                powerWaveRenderer.color = Color.white;
            }

            // Brief non-locking power strike lunge pose + sweeping golden energy wave across powerStrikeRange
            const float duration = 0.24f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float xPos = Mathf.Lerp(0.75f, powerStrikeRange * 0.88f, t) * dir;
                powerWaveVisual.transform.localPosition = new Vector3(xPos, 0.80f, 0f);
                powerWaveVisual.transform.localScale = Vector3.Lerp(new Vector3(0.9f, 0.9f, 1f), new Vector3(1.35f, 1.25f, 1f), t);

                if (powerWaveRenderer != null)
                {
                    powerWaveRenderer.color = new Color(1f, 1f, 1f, 1f - t * 0.65f);
                }

                if (controller == null || !controller.IsDashing)
                {
                    float pose = t < 0.45f ? Mathf.Lerp(1.12f, 1.0f, t / 0.45f) : 1.0f;
                    transform.localScale = new Vector3(pose, 2f - pose, 1f);
                }
                yield return null;
            }

            if (controller == null || !controller.IsDashing)
            {
                transform.localScale = Vector3.one;
            }
            powerWaveVisual.SetActive(false);
            powerWaveRoutine = null;
        }

        private static Sprite BuildFallbackWaveSprite()
        {
            const int w = 48;
            const int h = 40;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            var clear = new Color32(0, 0, 0, 0);
            var gold = new Color32(252, 214, 98, 240);
            var core = new Color32(255, 252, 224, 255);
            var cyan = new Color32(120, 232, 224, 215);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = (x - 10f) / 28f;
                    float dy = (y - 20f) / 18f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dx > 0.05f && r > 0.62f && r < 1.06f)
                    {
                        tex.SetPixel(x, y, (r > 0.80f && r < 0.94f) ? core : (r > 0.72f ? gold : cyan));
                    }
                    else
                    {
                        tex.SetPixel(x, y, clear);
                    }
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32f);
        }

        private static bool IsPointerOverUI()
        {
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        }
    }
}
