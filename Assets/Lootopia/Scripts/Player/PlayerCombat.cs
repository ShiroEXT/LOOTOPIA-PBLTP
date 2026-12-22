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
        [Header("Melee Attack & 3-Hit Combo")]
        [SerializeField] private int attackDamage = 25;
        [SerializeField] private float attackRange = 1.65f;
        [SerializeField] private float attackRadius = 0.95f;
        [SerializeField] private float attackCooldown = 0.28f;
        [SerializeField] private float comboWindow = 0.85f;
        [SerializeField] private float knockbackForce = 7.5f;
        [SerializeField] private Sprite slashSprite;

        [Header("Skill 2 — Power Strike (Key Q)")]
        [SerializeField] private int powerStrikeDamageMultiplier = LootopiaRules.PowerStrikeDamageMultiplier;
        [SerializeField] private float powerStrikeCooldown = LootopiaRules.PowerStrikeCooldownSeconds;
        [SerializeField] private float powerStrikeRange = 3.4f;
        [SerializeField] private float powerStrikeHeight = 2.2f;
        [SerializeField] private float powerStrikeKnockback = 10.5f;
        [SerializeField] private Sprite powerStrikeSprite;

        public int BasicAttackDamage => Mathf.Max(1, attackDamage);
        public int PowerStrikeDamageMultiplier => Mathf.Max(1, powerStrikeDamageMultiplier);
        public int PowerStrikeDamage => BasicAttackDamage * PowerStrikeDamageMultiplier;
        public float PowerStrikeCooldownRemaining => powerStrikeCooldownTimer;
        public float PowerStrikeCooldownDuration => Mathf.Max(0.01f, powerStrikeCooldown);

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
        private float cooldownTimer;
        private float powerStrikeCooldownTimer;
        private int comboStep;
        private float comboResetTimer;
        private GameObject slashVisual;
        private SpriteRenderer slashRenderer;
        private Coroutine slashRoutine;
        private GameObject powerWaveVisual;
        private SpriteRenderer powerWaveRenderer;
        private Coroutine powerWaveRoutine;
        private readonly List<Collider2D> overlapResults = new List<Collider2D>(16);

        private void Awake()
        {
            controller = GetComponent<PlayerController2D>();
            playerHealth = GetComponent<PlayerHealth>();
            spriteAnimator = GetComponent<PlayerSpriteAnimator>();
            powerStrikeDamageMultiplier = LootopiaRules.PowerStrikeDamageMultiplier;
            powerStrikeCooldown = LootopiaRules.PowerStrikeCooldownSeconds;
            EnsureSlashVisual();
            EnsurePowerWaveVisual();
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

            if (powerStrikeAction != null && powerStrikeAction.WasPressedThisFrame())
            {
                if (TryPerformPowerStrike(out _))
                {
                    return;
                }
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

            if ((pressedKey || pressedMouse) && cooldownTimer <= 0f)
            {
                PerformAttack();
            }
        }

        public int TriggerAutomatedAttack()
        {
            cooldownTimer = 0f;
            return PerformAttack();
        }

        public int PerformAttack()
        {
            int step = comboStep;
            comboStep = (comboStep + 1) % 3;
            comboResetTimer = comboWindow;
            cooldownTimer = step == 2 ? attackCooldown * 1.25f : attackCooldown;

            float dir = controller != null && !controller.FacingRight ? -1f : 1f;
            float stepReach = step == 2 ? attackRange * 0.80f : attackRange * 0.65f;
            float stepRadius = step == 2 ? attackRadius * 1.18f : attackRadius;
            Vector2 hitCenter = (Vector2)transform.position + new Vector2(dir * stepReach, 0.75f);

            GameStateManager.Instance?.Sfx?.Play(SfxType.Attack, step == 2 ? 0.95f : 0.8f);
            spriteAnimator?.PlayAttack(step);
            if (spriteAnimator == null || !spriteAnimator.HasAttackAnimations)
            {
                ShowSlash(dir, step);
            }

            Collider2D[] hits = Physics2D.OverlapCircleAll(hitCenter, stepRadius);
            int enemiesHit = 0;
            var hitSet = new HashSet<EnemyController2D>();
            foreach (var col in hits)
            {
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

            if (enemiesHit > 0 && step == 2)
            {
                if (cameraFollow == null) cameraFollow = FindFirstObjectByType<CameraFollow2D>();
                cameraFollow?.TriggerShake(0.08f, 0.10f);
            }

            return enemiesHit;
        }

        public bool TryPerformPowerStrike(out int enemiesHit)
        {
            enemiesHit = 0;
            if (powerStrikeCooldownTimer > 0f) return false;
            if (playerHealth != null && playerHealth.IsDead) return false;
            var gsm = GameStateManager.Instance;
            if (gsm != null && (gsm.CurrentState != GameState.Playing || gsm.IsGameplayBlocked)) return false;

            powerStrikeCooldownTimer = Mathf.Max(0.1f, powerStrikeCooldown);
            float dir = controller != null && !controller.FacingRight ? -1f : 1f;

            // Wide rectangular shockwave area in front of Julian (wider than normal attack, hits ground & flying enemies)
            Vector2 boxSize = new Vector2(powerStrikeRange, powerStrikeHeight);
            Vector2 boxCenter = (Vector2)transform.position + new Vector2(dir * (powerStrikeRange * 0.5f + 0.12f), 0.78f);

            gsm?.Sfx?.Play(SfxType.PowerStrike, 0.92f);
            spriteAnimator?.PlayPowerStrike();
            if (spriteAnimator == null || !spriteAnimator.HasPowerStrikeAnimation)
            {
                ShowPowerStrikeWave(dir);
            }
            VfxFactory.SpawnBurst(transform.position + new Vector3(dir * 0.7f, 0.75f, 0f), new Color(1f, 0.86f, 0.36f, 1f), 12, 5.2f);

            var filter = ContactFilter2D.noFilter;
            filter.useTriggers = true;
            overlapResults.Clear();
            int count = Physics2D.OverlapBox(boxCenter, boxSize, 0f, filter, overlapResults);

            var hitSet = new HashSet<EnemyController2D>();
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

            if (enemiesHit > 0)
            {
                if (cameraFollow == null) cameraFollow = FindFirstObjectByType<CameraFollow2D>();
                cameraFollow?.TriggerShake(0.16f, 0.18f);
                LootopiaInputManager.Instance?.TriggerVibration(0.22f, 0.38f, 0.14f);
            }

            return true;
        }

        public void CancelActiveSkills(bool resetCooldowns)
        {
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
            }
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
