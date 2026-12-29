using System.Collections;
using TMPro;
using UnityEngine;

namespace Lootopia
{
    [RequireComponent(typeof(SpriteRenderer), typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public class EnemyController2D : MonoBehaviour
    {
        public enum BossAttackType
        {
            None = 0,
            FlameAoE = 1,
            HeavySlam = 2
        }

        [Header("Enemy Profile")]
        [SerializeField] private EnemyType enemyType = EnemyType.Slime;
        [SerializeField] private int maxHp = 40;
        [SerializeField] private int contactDamage = 10;
        [SerializeField] private float moveSpeed = 2.2f;
        [SerializeField] private float patrolRange = 4f;
        [SerializeField] private float detectRange = 6f;
        [SerializeField] private bool isFlying = false;
        [SerializeField] private float respawnDelay = 25f;
        [SerializeField] private int maxRespawns = -1; // -1 = use LootopiaRules cap

        [Header("Boss Attack Tuning")]
        [SerializeField] private float bossMinAttackCooldown = 1.5f;
        [SerializeField] private float bossMaxAttackCooldown = 2.0f;
        [SerializeField] private float bossFlameRange = 6.2f;
        [SerializeField] private float bossSlamRange = 7.6f;

        [Header("Drops & Art")]
        [SerializeField] private ItemId dropItem = ItemId.SlimeGel;
        [SerializeField] private int dropQuantity = 1;
        [SerializeField] private Sprite[] animFrames;
        [SerializeField] private Sprite[] idleFrames;
        [SerializeField] private Sprite[] moveFrames;
        [SerializeField] private Sprite[] attackFrames;
        [SerializeField] private Sprite[] hurtFrames;
        [SerializeField] private Sprite[] deathFrames;
        [SerializeField] private Sprite[] projectileFrames;
        [SerializeField] private bool spriteFacesLeftByDefault;
        [SerializeField] private float idleFps = 6f;
        [SerializeField] private float moveFps = 9f;
        [SerializeField] private float attackFps = 12f;
        [SerializeField] private float hurtFps = 12f;
        [SerializeField] private float deathFps = 11f;
        [SerializeField] private Sprite dropSprite;

        public bool HasNewAnimationSet => (idleFrames != null && idleFrames.Length > 0) || (attackFrames != null && attackFrames.Length > 0);
        public bool HasProjectileArt => projectileFrames != null && projectileFrames.Length > 0;

        [Header("Boss Death Explosion (Dragon_Death.gif 14-Frame Sequence)")]
        [SerializeField] private int bossDeathExplosionDamage = LootopiaRules.BossDeathExplosionDamage;
        [SerializeField] private float bossDeathExplosionRadius = LootopiaRules.BossDeathExplosionRadius;
        [SerializeField] private float bossDeathExplosionCenterOffsetY = 1.85f;
        [SerializeField] private int bossDeathExplosionImpactFrame = LootopiaRules.BossDeathExplosionImpactFrame;

        private static readonly float[] BossDeathFrameDurations =
        {
            0.15f, 0.16f, 0.17f, 0.17f, 0.17f, 0.18f, // Frames 0-5: 1.00s dying telegraph
            0.05f,                                     // Frame 6: ignition flash
            0.06f, 0.07f, 0.07f, 0.08f, 0.09f, 0.10f, 0.12f // Frames 7-13: explosion impact & smoke
        };

        public EnemyType Type => enemyType;
        public bool IsBoss => enemyType == EnemyType.Dragon;
        public int ConfiguredContactDamage => contactDamage;
        public int BaseAttackDamage => IsBoss ? LootopiaRules.BossBaseDamage : LootopiaRules.DamagePerEnemyHit;
        public int EffectiveAttackDamage => IsBoss ? BaseAttackDamage * LootopiaRules.BossDamageMultiplier : BaseAttackDamage;
        public int MaxHp => maxHp;
        public int CurrentHp { get; private set; }
        public bool IsDead { get; private set; }
        public bool IsTelegraphing { get; private set; }
        public bool IsDormant => isDormant;
        public bool IsIntroPlaying => isIntroPlaying;
        public int RespawnsUsed => respawnsUsed;
        public int EffectiveMaxRespawns => IsBoss ? LootopiaRules.MaxBossRespawns : (maxRespawns >= 0 ? maxRespawns : LootopiaRules.MaxRegularEnemyRespawns);
        public bool HasReachedRespawnCap => !IsBoss && respawnsUsed >= EffectiveMaxRespawns;
        public bool IsRespawning { get; private set; }
        public float RespawnCountdownRemaining { get; private set; }
        public int DeathCycleCount { get; private set; }
        public bool IsDeathExplosionActive { get; private set; }
        public bool DeathExplosionDetonatedThisCycle { get; private set; }
        public float BossDeathExplosionRadius => bossDeathExplosionRadius;
        public Vector2 BossDeathExplosionCenter => (Vector2)transform.position + new Vector2(0f, bossDeathExplosionCenterOffsetY);
        public bool BossHealthBarVisible { get; private set; } = true;
        public BossAttackType LastBossAttack { get; private set; } = BossAttackType.None;
        public int FlameAoECount { get; private set; }
        public int HeavySlamCount { get; private set; }
        public float MinBossCooldown => bossMinAttackCooldown;
        public float MaxBossCooldown => bossMaxAttackCooldown;
        public float HomeX => homePosition.x;
        public ItemId DropItem => dropItem;
        public bool DefaultFacesLeft => spriteFacesLeftByDefault || enemyType == EnemyType.Slime || enemyType == EnemyType.Goblin || enemyType == EnemyType.Dragon;
        public float FacingDirection { get; private set; } = 1f;

        private Rigidbody2D rb;
        private SpriteRenderer sr;
        private Collider2D enemyCol;
        private Transform playerTransform;
        private Vector3 homePosition;
        private int patrolDir = 1;
        private float animTimer;
        private float hopTimer;
        private float knockbackTimer;
        private Transform hpBarRoot;
        private Transform hpBarFill;
        private TextMeshPro bossHpLabel;
        private float hpBarFillWidth = 1.0f;
        private bool hasDropped;
        private int respawnsUsed;
        private bool isDormant;
        private bool isIntroPlaying;
        private Vector3 initialScale;
        private float specialAttackTimer = 2.8f;
        private int sameBossAttackStreak;
        private bool isSpecialActionRunning;
        private bool isAttackAnimActive;
        private float attackAnimTimer;
        private float hurtAnimTimer;
        private Coroutine specialActionRoutine;
        private Coroutine deathRespawnRoutine;
        private GameObject bossTelegraphZone;
        private SpriteRenderer bossTelegraphSr;
        private static Sprite s_cachedSolidSprite;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            sr = GetComponent<SpriteRenderer>();
            enemyCol = GetComponent<Collider2D>();
            homePosition = transform.position;
            initialScale = transform.localScale;
            dropItem = LootopiaCatalog.GetDropForEnemy(enemyType);
            CurrentHp = Mathf.Clamp(maxHp, 1, maxHp);

            rb.freezeRotation = true;
            rb.gravityScale = isFlying ? 0f : 2.5f;
            if (IsBoss)
            {
                BuildBossTelegraphVisual();
                var gsm = GameStateManager.Instance;
                BossState state = gsm != null ? gsm.CurrentBossState : BossState.Locked;
                bool inArena = gsm != null && gsm.IsPlayerInBossArena;
                ApplyPersistedBossState(state, inArena);
                specialAttackTimer = 0.9f;
            }
            BuildHealthBar();
            UpdateHealthBar();
            if (IsBoss && (IsDead || isDormant) && hpBarRoot != null)
            {
                hpBarRoot.gameObject.SetActive(false);
            }
            SetFacingDirection(patrolDir);
        }

        public void ApplyPersistedBossState(BossState state, bool playerInBossArena)
        {
            if (!IsBoss) return;
            if (state == BossState.Defeated)
            {
                IsDead = true;
                isDormant = true;
                isIntroPlaying = false;
                IsRespawning = false;
                RespawnCountdownRemaining = 0f;
                BossHealthBarVisible = false;
                if (sr != null) sr.enabled = false;
                if (enemyCol != null) enemyCol.enabled = false;
                if (rb != null) { rb.linearVelocity = Vector2.zero; rb.simulated = false; }
                if (hpBarRoot != null) hpBarRoot.gameObject.SetActive(false);
                HideBossTelegraph();
                return;
            }

            if (state == BossState.Active && playerInBossArena)
            {
                ActivateOneTimeBoss();
                return;
            }

            // Locked, Unlocked (not yet entered), or Active while player is outside arena: stay hidden until arena entry
            IsDead = false;
            isDormant = true;
            isIntroPlaying = false;
            IsRespawning = false;
            RespawnCountdownRemaining = 0f;
            BossHealthBarVisible = false;
            if (sr != null) sr.enabled = false;
            if (enemyCol != null) enemyCol.enabled = false;
            if (rb != null) { rb.linearVelocity = Vector2.zero; rb.simulated = false; }
            if (hpBarRoot != null) hpBarRoot.gameObject.SetActive(false);
            HideBossTelegraph();
        }

        public void ActivateOneTimeBoss()
        {
            if (!IsBoss) return;
            var gsm = GameStateManager.Instance;
            if (IsDead || (gsm != null && gsm.BossPermanentlyDefeated)) return;

            IsDead = false;
            isDormant = false;
            isIntroPlaying = false;
            IsRespawning = false;
            RespawnCountdownRemaining = 0f;
            BossHealthBarVisible = true;
            CurrentHp = MaxHp;
            if (sr != null) { sr.enabled = true; sr.color = Color.white; }
            if (enemyCol != null) enemyCol.enabled = true;
            if (rb != null) { rb.simulated = true; rb.linearVelocity = Vector2.zero; }
            if (hpBarRoot != null) hpBarRoot.gameObject.SetActive(true);
            UpdateHealthBar();
            gsm?.Sfx?.Play(SfxType.BossRoar, 0.9f, 0.78f);
        }

        private void SetFacingDirection(float dirX)
        {
            if (Mathf.Abs(dirX) < 0.01f) return;
            FacingDirection = dirX > 0f ? 1f : -1f;
            if (sr != null)
            {
                bool wantsLeft = FacingDirection < 0f;
                sr.flipX = DefaultFacesLeft ? !wantsLeft : wantsLeft;
            }
        }

        private void OnEnable()
        {
            LootopiaLocalization.OnLanguageChanged += HandleLanguageChanged;
        }

        private void OnDisable()
        {
            LootopiaLocalization.OnLanguageChanged -= HandleLanguageChanged;
            isSpecialActionRunning = false;
            IsTelegraphing = false;
            isAttackAnimActive = false;
            hurtAnimTimer = 0f;
            isIntroPlaying = false;
            specialActionRoutine = null;
            deathRespawnRoutine = null;
            IsRespawning = false;
            RespawnCountdownRemaining = 0f;
            IsDeathExplosionActive = false;
            DeathExplosionDetonatedThisCycle = false;
            if (initialScale != Vector3.zero) transform.localScale = initialScale;
            if (sr != null && !IsDead) sr.color = Color.white;
            HideBossTelegraph();
        }

        private void HandleLanguageChanged(GameLanguage _)
        {
            UpdateHealthBar();
        }

        private void Update()
        {
            if (IsDead) return;

            if (hurtAnimTimer > 0f)
            {
                hurtAnimTimer = Mathf.Max(0f, hurtAnimTimer - Time.deltaTime);
            }

            if (sr != null)
            {
                if (hurtAnimTimer > 0f && hurtFrames != null && hurtFrames.Length > 0)
                {
                    int idx = Mathf.FloorToInt((0.30f - hurtAnimTimer) * Mathf.Max(1f, hurtFps)) % hurtFrames.Length;
                    if (hurtFrames[idx] != null) sr.sprite = hurtFrames[idx];
                }
                else if (isAttackAnimActive && attackFrames != null && attackFrames.Length > 0)
                {
                    attackAnimTimer += Time.deltaTime;
                    int idx = Mathf.Clamp(Mathf.FloorToInt(attackAnimTimer * Mathf.Max(1f, attackFps)), 0, attackFrames.Length - 1);
                    if (attackFrames[idx] != null) sr.sprite = attackFrames[idx];
                }
                else
                {
                    bool moving = rb != null && (Mathf.Abs(rb.linearVelocity.x) > 0.12f || isFlying);
                    Sprite[] loop = (moving && moveFrames != null && moveFrames.Length > 0)
                        ? moveFrames
                        : ((idleFrames != null && idleFrames.Length > 0) ? idleFrames : animFrames);
                    float fps = (moving && moveFrames != null && moveFrames.Length > 0) ? moveFps : idleFps;
                    if (loop != null && loop.Length > 0)
                    {
                        animTimer += Time.deltaTime;
                        int idx = Mathf.FloorToInt(animTimer * Mathf.Max(1f, fps)) % loop.Length;
                        if (loop[idx] != null) sr.sprite = loop[idx];
                    }
                }
            }

            if (playerTransform == null)
            {
                var p = FindFirstObjectByType<PlayerController2D>();
                if (p != null) playerTransform = p.transform;
            }
        }

        private void FixedUpdate()
        {
            if (IsDead) return;

            if (isDormant || isIntroPlaying || (GameStateManager.Instance != null && GameStateManager.Instance.IsGameplayBlocked))
            {
                rb.linearVelocity = isFlying ? Vector2.zero : new Vector2(0f, rb.linearVelocity.y);
                return;
            }

            if (playerTransform == null)
            {
                var p = FindFirstObjectByType<PlayerController2D>();
                if (p != null) playerTransform = p.transform;
            }

            if (knockbackTimer > 0f)
            {
                knockbackTimer = Mathf.Max(0f, knockbackTimer - Time.fixedDeltaTime);
                EnforceArenaBounds();
                return;
            }

            if (isSpecialActionRunning)
            {
                rb.linearVelocity = isFlying ? Vector2.zero : new Vector2(0f, rb.linearVelocity.y);
                EnforceArenaBounds();
                return;
            }

            bool chasing = false;
            float dirX = patrolDir;

            if (playerTransform != null)
            {
                bool playerInBossArena = GameStateManager.Instance != null
                    ? GameStateManager.Instance.IsPlayerInBossArena
                    : LootopiaRules.IsInBossArena(playerTransform.position.x);
                bool canEngagePlayer = IsBoss ? playerInBossArena : !playerInBossArena;
                float dist = Vector2.Distance(transform.position, playerTransform.position);
                if (!canEngagePlayer)
                {
                    // Strictly separate Monster Arena vs Boss Arena aggro & attacks
                }
                else if (enemyType == EnemyType.Slime)
                {
                    if (dist <= 1.75f)
                    {
                        dirX = playerTransform.position.x >= transform.position.x ? 1f : -1f;
                        specialAttackTimer -= Time.fixedDeltaTime;
                        if (specialAttackTimer <= 0f)
                        {
                            specialAttackTimer = 2.4f;
                            StartSpecialRoutine(SlimeBiteAttackRoutine(dirX));
                            return;
                        }
                    }
                }
                else if (dist <= detectRange)
                {
                    chasing = true;
                    dirX = playerTransform.position.x >= transform.position.x ? 1f : -1f;

                    // Faster, varied telegraphed attacks for Boss Dragon + redesigned Damin Fireball & Goblin Slash
                    specialAttackTimer -= Time.fixedDeltaTime;
                    if (specialAttackTimer <= 0f)
                    {
                        if (IsBoss && dist <= Mathf.Max(bossFlameRange, bossSlamRange))
                        {
                            BossAttackType chosen = ChooseBossAttack(dist);
                            specialAttackTimer = Random.Range(bossMinAttackCooldown, bossMaxAttackCooldown);
                            if (chosen == BossAttackType.HeavySlam)
                            {
                                StartSpecialRoutine(BossHeavySlamRoutine(dirX));
                            }
                            else
                            {
                                StartSpecialRoutine(BossFlameAoERoutine(dirX));
                            }
                            return;
                        }
                        else if (enemyType == EnemyType.Goblin && dist <= 2.6f)
                        {
                            specialAttackTimer = 2.6f;
                            StartSpecialRoutine(GoblinSlashAttackRoutine(dirX));
                            return;
                        }
                        else if (enemyType == EnemyType.Damin && dist <= 6.2f)
                        {
                            specialAttackTimer = 3.2f;
                            StartSpecialRoutine(DaminFireballAttackRoutine(dirX));
                            return;
                        }
                    }
                }
            }

            if (!chasing)
            {
                if (transform.position.x > homePosition.x + patrolRange) patrolDir = -1;
                else if (transform.position.x < homePosition.x - patrolRange) patrolDir = 1;
                dirX = patrolDir;
            }

            if (isFlying)
            {
                // Hover low right along the road combat plane so Julian can always fight it horizontally
                float baseHoverY = homePosition.y;
                float targetY = baseHoverY + Mathf.Sin(Time.time * 2.4f) * 0.16f;
                float vy = Mathf.Clamp((targetY - transform.position.y) * 3.0f, -moveSpeed, moveSpeed);
                rb.linearVelocity = new Vector2(dirX * moveSpeed, vy);
            }
            else
            {
                float vy = rb.linearVelocity.y;
                if (enemyType == EnemyType.Slime)
                {
                    hopTimer += Time.fixedDeltaTime;
                    if (hopTimer >= 2.2f && Mathf.Abs(vy) < 0.05f)
                    {
                        hopTimer = 0f;
                        vy = 3.8f;
                    }
                }
                rb.linearVelocity = new Vector2(dirX * moveSpeed, vy);
            }

            EnforceArenaBounds();
            SetFacingDirection(Mathf.Abs(rb.linearVelocity.x) > 0.05f ? rb.linearVelocity.x : dirX);
        }

        private void EnforceArenaBounds()
        {
            if (IsDead || rb == null) return;
            if (!IsBoss)
            {
                if (transform.position.x >= LootopiaRules.MonsterArenaMaxX && rb.linearVelocity.x > 0f)
                {
                    rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                    patrolDir = -1;
                }
                if (transform.position.x > LootopiaRules.MonsterArenaMaxX)
                {
                    Vector3 p = transform.position;
                    p.x = LootopiaRules.MonsterArenaMaxX;
                    transform.position = p;
                    rb.position = p;
                }
            }
            else
            {
                float bossMin = LootopiaRules.BossArenaMinX + 1.5f;
                float bossMax = LootopiaRules.BossArenaMaxX - 1.5f;
                if (transform.position.x <= bossMin && rb.linearVelocity.x < 0f)
                {
                    rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                    patrolDir = 1;
                }
                else if (transform.position.x >= bossMax && rb.linearVelocity.x > 0f)
                {
                    rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                    patrolDir = -1;
                }
                if (transform.position.x < bossMin || transform.position.x > bossMax)
                {
                    Vector3 p = transform.position;
                    p.x = Mathf.Clamp(p.x, bossMin, bossMax);
                    transform.position = p;
                    rb.position = p;
                }
            }
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            TryDamagePlayer(collision.collider);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            TryDamagePlayer(other);
        }

        private void TryDamagePlayer(Collider2D col)
        {
            if (IsDead || isDormant || isIntroPlaying || col == null) return;
            if (GameStateManager.Instance != null && GameStateManager.Instance.IsGameplayBlocked) return;

            var ph = col.GetComponent<PlayerHealth>();
            if (ph == null) return;

            float pushDir = col.transform.position.x >= transform.position.x ? 1f : -1f;
            ph.TakeDamage(EffectiveAttackDamage, new Vector2(pushDir * 6.5f, 5.5f), IsBoss);
        }

        public void TakeDamage(int amount, Vector2 knockback)
        {
            if (IsDead || isDormant || isIntroPlaying || amount <= 0) return;
            if (GameStateManager.Instance != null && GameStateManager.Instance.IsGameplayBlocked) return;

            CurrentHp = Mathf.Clamp(CurrentHp - amount, 0, maxHp);
            knockbackTimer = 0.22f;
            hurtAnimTimer = 0.30f;
            rb.linearVelocity = knockback;

            UpdateHealthBar();
            GameStateManager.Instance?.Sfx?.Play(SfxType.EnemyHit, IsBoss ? 0.92f : 0.80f, IsBoss ? 0.84f : 1.0f);
            VfxFactory.SpawnBurst(transform.position + Vector3.up * 0.5f, new Color(1f, 0.95f, 0.6f, 1f), 7, 4f);
            StartCoroutine(HitFlash());

            if (CurrentHp <= 0)
            {
                Die();
            }
        }

        private void Die()
        {
            if (IsDead) return;
            IsDead = true;
            DeathCycleCount++;

            // Enforce authoritative drop table & strictly prevent duplicate drops
            dropItem = LootopiaCatalog.GetDropForEnemy(enemyType);
            HideBossTelegraph();
            isSpecialActionRunning = false;
            IsTelegraphing = false;
            if (specialActionRoutine != null)
            {
                StopCoroutine(specialActionRoutine);
                specialActionRoutine = null;
            }

            GameStateManager.Instance?.Sfx?.Play(SfxType.EnemyDeath);
            GameStateManager.Instance?.OnMonsterDefeated(enemyType, homePosition.x);

            var itemInfo = LootopiaCatalog.GetItem(dropItem);
            VfxFactory.SpawnBurst(transform.position + Vector3.up * 0.5f, itemInfo.Tint, 14, 5f);

            bool canDrop = !hasDropped && (!IsBoss || GameStateManager.Instance == null || !GameStateManager.Instance.DragonBloodAwarded);
            if (canDrop)
            {
                hasDropped = true;
                if (IsBoss) GameStateManager.Instance?.MarkDragonBloodAwarded();
                SpawnDrop();
            }

            if (enemyCol != null) enemyCol.enabled = false;
            if (hpBarRoot != null) hpBarRoot.gameObject.SetActive(false);
            rb.linearVelocity = Vector2.zero;
            rb.simulated = false;

            if (deathRespawnRoutine != null) StopCoroutine(deathRespawnRoutine);
            deathRespawnRoutine = StartCoroutine(DeathAndRespawnRoutine());
        }

        private IEnumerator DeathAndRespawnRoutine()
        {
            isAttackAnimActive = false;
            DeathExplosionDetonatedThisCycle = false;

            if (IsBoss)
            {
                // One-time Dragon Boss encounter: play full death animation + Death Explosion, then stay permanently defeated (NO respawn)
                IsRespawning = false;
                RespawnCountdownRemaining = 0f;
                BossHealthBarVisible = false;
                IsDeathExplosionActive = true;

                if (sr != null && deathFrames != null && deathFrames.Length > 0)
                {
                    int impactFrame = Mathf.Clamp(bossDeathExplosionImpactFrame, 0, deathFrames.Length - 1);

                    if (bossTelegraphZone != null && bossTelegraphSr != null)
                    {
                        bossTelegraphZone.SetActive(true);
                        bossTelegraphZone.transform.localPosition = new Vector3(0f, 0.20f, 0f);
                        bossTelegraphZone.transform.localScale = new Vector3(bossDeathExplosionRadius * 2f, 0.44f, 1f);
                    }

                    for (int i = 0; i < deathFrames.Length; i++)
                    {
                        if (deathFrames[i] != null) sr.sprite = deathFrames[i];
                        if (i == impactFrame && !DeathExplosionDetonatedThisCycle)
                        {
                            HideBossTelegraph();
                            if (sr != null) sr.color = Color.white;
                            TriggerBossDeathExplosionImpact();
                        }

                        float frameDur = i < BossDeathFrameDurations.Length ? BossDeathFrameDurations[i] : (1f / Mathf.Max(4f, deathFps));
                        float elapsed = 0f;
                        while (elapsed < frameDur)
                        {
                            bool menuBlocked = GameStateManager.Instance != null && GameStateManager.Instance.UIState != null && GameStateManager.Instance.UIState.IsGameplayInputBlocked;
                            if (!menuBlocked)
                            {
                                elapsed += Time.deltaTime;
                                if (i < impactFrame && bossTelegraphSr != null)
                                {
                                    float pulse = 0.45f + Mathf.Abs(Mathf.Sin(Time.time * 22f)) * 0.50f;
                                    bossTelegraphSr.color = new Color(1f, 0.25f, 0.22f, pulse);
                                    if (sr != null) sr.color = Color.Lerp(Color.white, new Color(1f, 0.58f, 0.35f, 1f), pulse);
                                }
                            }
                            yield return null;
                        }
                    }
                    HideBossTelegraph();
                    sr.color = Color.white;
                    sr.enabled = false;
                }
                else
                {
                    if (sr != null) sr.enabled = false;
                    if (!DeathExplosionDetonatedThisCycle) TriggerBossDeathExplosionImpact();
                }

                IsDeathExplosionActive = false;
                IsRespawning = false;
                RespawnCountdownRemaining = 0f;
                deathRespawnRoutine = null;
                yield break;
            }

            if (sr != null)
            {
                if (deathFrames != null && deathFrames.Length > 0)
                {
                    float frameDur = 1f / Mathf.Max(4f, deathFps);
                    for (int i = 0; i < deathFrames.Length; i++)
                    {
                        if (deathFrames[i] != null) sr.sprite = deathFrames[i];
                        yield return new WaitForSeconds(frameDur);
                    }
                    sr.enabled = false;
                }
                else
                {
                    float elapsed = 0f;
                    const float deathDuration = 0.28f;
                    while (elapsed < deathDuration)
                    {
                        elapsed += Time.deltaTime;
                        float t = Mathf.Clamp01(elapsed / deathDuration);
                        sr.color = new Color(1f, 0.45f * (1f - t), 0.45f * (1f - t), 1f - t);
                        transform.localScale = new Vector3(
                            initialScale.x * (1f + 0.2f * t),
                            initialScale.y * Mathf.Max(0.15f, 1f - 0.7f * t),
                            initialScale.z);
                        yield return null;
                    }
                    sr.enabled = false;
                    transform.localScale = initialScale;
                }
            }

            if (respawnDelay > 0f && respawnsUsed < EffectiveMaxRespawns)
            {
                yield return new WaitForSeconds(respawnDelay);
                respawnsUsed++;
                RestoreAliveAtHome();
            }
            deathRespawnRoutine = null;
        }

        private void TriggerBossDeathExplosionImpact()
        {
            DeathExplosionDetonatedThisCycle = true;
            Vector2 center = BossDeathExplosionCenter;
            float radius = Mathf.Max(1.0f, bossDeathExplosionRadius);

            VfxFactory.SpawnBurst(center, new Color(1f, 0.56f, 0.18f, 1f), 32, 9.5f);
            VfxFactory.SpawnBurst(center, new Color(1f, 0.92f, 0.55f, 1f), 18, 7.2f);
            GameStateManager.Instance?.Sfx?.Play(SfxType.BossHeavySlam, 1.0f, 0.70f);
            FindFirstObjectByType<CameraFollow2D>()?.TriggerShake(0.32f, 0.34f);
            LootopiaInputManager.Instance?.TriggerVibration(0.65f, 0.55f, 0.30f);

            // Deal 7 HP strictly ONCE to Player if inside explosion radius (never damages regular monsters)
            var hits = Physics2D.OverlapCircleAll(center, radius);
            for (int i = 0; i < hits.Length; i++)
            {
                var ph = hits[i] != null ? hits[i].GetComponent<PlayerHealth>() : null;
                if (ph != null && !ph.IsDead)
                {
                    float pushDir = ph.transform.position.x >= center.x ? 1f : -1f;
                    ph.TakeDamage(Mathf.Max(1, bossDeathExplosionDamage), new Vector2(pushDir * 11f, 7.2f), true, canBeParried: false);
                    break;
                }
            }
        }

        private void RespawnBossCleanly()
        {
            // Prevent spawning directly on top of Julian
            Vector3 spawnPos = homePosition;
            if (playerTransform != null && Mathf.Abs(playerTransform.position.x - spawnPos.x) < 2.2f)
            {
                float offset = playerTransform.position.x <= spawnPos.x ? 2.6f : -2.6f;
                spawnPos.x = Mathf.Clamp(spawnPos.x + offset, LootopiaRules.BossArenaMinX + 2f, LootopiaRules.BossArenaMaxX - 2f);
            }

            isDormant = false;
            isIntroPlaying = false;
            isSpecialActionRunning = false;
            IsTelegraphing = false;
            isAttackAnimActive = false;
            hurtAnimTimer = 0f;
            specialActionRoutine = null;
            specialAttackTimer = 1.0f;
            LastBossAttack = BossAttackType.None;
            sameBossAttackStreak = 0;
            BossHealthBarVisible = true;

            RestoreAliveAtHome();
            transform.position = spawnPos;
            if (rb != null) rb.position = spawnPos;
            if (playerTransform != null)
            {
                SetFacingDirection(playerTransform.position.x >= spawnPos.x ? 1f : -1f);
            }
            else
            {
                SetFacingDirection(-1f);
            }

            VfxFactory.SpawnBurst(spawnPos + Vector3.up * 1.1f, new Color(1f, 0.45f, 0.22f, 1f), 22, 6.4f);
            GameStateManager.Instance?.Sfx?.Play(SfxType.BossRoar, 0.85f, 0.78f);
        }

        public void SetBossDormant(bool dormant)
        {
            if (!IsBoss) return;
            isDormant = dormant;
            if (dormant)
            {
                HideBossTelegraph();
                isSpecialActionRunning = false;
                IsTelegraphing = false;
                isAttackAnimActive = false;
                hurtAnimTimer = 0f;
                if (rb != null) rb.linearVelocity = Vector2.zero;
                SetFacingDirection(-1f); // face Julian entering from the left
                BossHealthBarVisible = false;
            }
            else
            {
                isIntroPlaying = false;
                isSpecialActionRunning = false;
                IsTelegraphing = false;
                isAttackAnimActive = false;
                BossHealthBarVisible = true;
                specialAttackTimer = 0.85f;
                if (playerTransform == null)
                {
                    var p = FindFirstObjectByType<PlayerController2D>();
                    if (p != null) playerTransform = p.transform;
                }
            }
            UpdateHealthBar();
        }

        public IEnumerator PlayBossIntroPose(float duration)
        {
            if (!IsBoss || IsDead) yield break;
            isIntroPlaying = true;
            isDormant = true;
            BossHealthBarVisible = false;
            UpdateHealthBar();

            SetFacingDirection(-1f);
            Vector3 baseScale = initialScale == Vector3.zero ? Vector3.one : initialScale;
            float elapsed = 0f;
            float d = Mathf.Max(0.25f, duration);
            VfxFactory.SpawnBurst(transform.position + Vector3.up * 0.9f, new Color(1f, 0.45f, 0.22f, 1f), 20, 6.2f);
            GameStateManager.Instance?.Sfx?.Play(SfxType.BossRoar, 0.92f, 0.72f);
            FindFirstObjectByType<CameraFollow2D>()?.TriggerShake(0.14f, 0.35f);

            while (elapsed < d && !IsDead)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / d);
                float pulse = 1f + Mathf.Sin(t * Mathf.PI * 3f) * 0.14f * (1f - t * 0.5f);
                transform.localScale = new Vector3(baseScale.x * pulse, baseScale.y * pulse, baseScale.z);
                if (sr != null)
                {
                    sr.color = Color.Lerp(Color.white, new Color(1f, 0.62f, 0.36f, 1f), Mathf.Abs(Mathf.Sin(t * Mathf.PI * 4f)) * 0.7f);
                }
                yield return null;
            }

            if (!IsDead)
            {
                transform.localScale = baseScale;
                if (sr != null) sr.color = Color.white;
            }
            isIntroPlaying = false;
        }

        public void ResetToInitialState()
        {
            StopAllCoroutines();
            HideBossTelegraph();
            isSpecialActionRunning = false;
            IsTelegraphing = false;
            isAttackAnimActive = false;
            hurtAnimTimer = 0f;
            isIntroPlaying = false;
            respawnsUsed = 0;
            specialActionRoutine = null;
            deathRespawnRoutine = null;
            IsRespawning = false;
            RespawnCountdownRemaining = 0f;
            IsDeathExplosionActive = false;
            DeathExplosionDetonatedThisCycle = false;
            specialAttackTimer = IsBoss ? 0.9f : 2.8f;
            LastBossAttack = BossAttackType.None;
            sameBossAttackStreak = 0;
            FlameAoECount = 0;
            HeavySlamCount = 0;
            if (IsBoss)
            {
                // Keep Boss active & health bar visible after reset (matches pre-update behavior)
                isDormant = false;
                BossHealthBarVisible = true;
            }
            RestoreAliveAtHome();
        }

        private void RestoreAliveAtHome()
        {
            transform.position = homePosition;
            transform.localScale = initialScale == Vector3.zero ? Vector3.one : initialScale;
            CurrentHp = maxHp;
            IsDead = false;
            hasDropped = false;
            knockbackTimer = 0f;
            patrolDir = 1;
            if (rb != null)
            {
                rb.simulated = true;
                rb.linearVelocity = Vector2.zero;
                rb.position = homePosition;
            }
            if (sr != null)
            {
                sr.enabled = true;
                sr.color = Color.white;
            }
            if (enemyCol != null) enemyCol.enabled = true;
            SetFacingDirection(patrolDir);
            UpdateHealthBar();
        }

        private void SpawnDrop()
        {
            ItemId drop = LootopiaCatalog.GetDropForEnemy(enemyType);
            var go = new GameObject($"Loot_{drop}");
            go.transform.position = transform.position + new Vector3(0f, 0.55f, 0f);
            go.AddComponent<SpriteRenderer>();
            var pickup = go.AddComponent<LootPickup>();
            pickup.Initialize(drop, dropQuantity, dropSprite, new Vector2(Random.Range(-1.2f, 1.2f), 4.2f));
        }

        private IEnumerator HitFlash()
        {
            if (sr == null) yield break;
            sr.color = new Color(1f, 0.45f, 0.45f, 1f);
            yield return new WaitForSeconds(0.12f);
            if (!IsDead && sr != null) sr.color = Color.white;
        }

        private void BuildHealthBar()
        {
            var root = new GameObject("HpBar");
            root.transform.SetParent(transform, false);
            float barY = IsBoss ? 5.35f : (enemyType == EnemyType.Goblin ? 2.55f : (isFlying ? 1.40f : 1.35f));
            root.transform.localPosition = new Vector3(0f, barY, 0f);
            hpBarRoot = root.transform;

            float bgWidth = IsBoss ? 1.85f : 1.1f;
            float bgHeight = IsBoss ? 0.18f : 0.14f;
            hpBarFillWidth = IsBoss ? 1.75f : 1.0f;
            float fillHeight = IsBoss ? 0.12f : 0.09f;

            var bg = new GameObject("Bg");
            bg.transform.SetParent(root.transform, false);
            var bgSr = bg.AddComponent<SpriteRenderer>();
            bgSr.sprite = CreateSolidSprite();
            bgSr.color = new Color(0.1f, 0.08f, 0.16f, 0.90f);
            bgSr.sortingLayerName = "Characters";
            bgSr.sortingOrder = 20;
            bg.transform.localScale = new Vector3(bgWidth, bgHeight, 1f);

            var fill = new GameObject("Fill");
            fill.transform.SetParent(root.transform, false);
            var fillSr = fill.AddComponent<SpriteRenderer>();
            fillSr.sprite = bgSr.sprite;
            fillSr.color = IsBoss ? new Color(0.95f, 0.24f, 0.36f, 1f) : new Color(0.95f, 0.28f, 0.42f, 1f);
            fillSr.sortingLayerName = "Characters";
            fillSr.sortingOrder = 21;
            fill.transform.localScale = new Vector3(hpBarFillWidth, fillHeight, 1f);
            hpBarFill = fill.transform;

            if (IsBoss)
            {
                var labelGo = new GameObject("BossHpLabel");
                labelGo.transform.SetParent(root.transform, false);
                labelGo.transform.localPosition = new Vector3(0f, 0.28f, 0f);
                bossHpLabel = labelGo.AddComponent<TextMeshPro>();
                bossHpLabel.alignment = TextAlignmentOptions.Center;
                bossHpLabel.color = new Color(1f, 0.96f, 0.84f, 1f);
                LootopiaTypography.ApplyStyle(bossHpLabel, LootopiaTextStyle.WorldPrompt, 2.7f);
                bossHpLabel.rectTransform.sizeDelta = new Vector2(4.2f, 0.6f);
                var mr = labelGo.GetComponent<MeshRenderer>();
                if (mr != null)
                {
                    mr.sortingLayerName = "Characters";
                    mr.sortingOrder = 22;
                }
            }

            hpBarRoot.gameObject.SetActive(IsBoss && BossHealthBarVisible);
        }

        private void UpdateHealthBar()
        {
            if (hpBarRoot == null || hpBarFill == null) return;
            bool show = !IsDead && ((IsBoss && BossHealthBarVisible) || (!IsBoss && CurrentHp < maxHp));
            hpBarRoot.gameObject.SetActive(show);
            if (show)
            {
                float ratio = Mathf.Clamp01(CurrentHp / (float)Mathf.Max(1, maxHp));
                float fillHeight = IsBoss ? 0.12f : 0.09f;
                hpBarFill.localScale = new Vector3(hpBarFillWidth * ratio, fillHeight, 1f);
                hpBarFill.localPosition = new Vector3(-(1f - ratio) * (hpBarFillWidth * 0.5f), 0f, 0f);

                if (bossHpLabel != null)
                {
                    int pct = Mathf.RoundToInt(ratio * 100f);
                    bossHpLabel.text = LootopiaLocalization.Format("boss_hp_label", LootopiaCatalog.GetEnemyDisplayName(enemyType), CurrentHp, maxHp, pct);
                }
            }
        }

        private void StartSpecialRoutine(IEnumerator routine)
        {
            if (specialActionRoutine != null) StopCoroutine(specialActionRoutine);
            specialActionRoutine = StartCoroutine(routine);
        }

        private IEnumerator SlimeBiteAttackRoutine(float dirX)
        {
            isSpecialActionRunning = true;
            IsTelegraphing = true;
            isAttackAnimActive = true;
            attackAnimTimer = 0f;
            SetFacingDirection(dirX);

            float t = 0f;
            while (t < 0.22f)
            {
                if (IsDead || (GameStateManager.Instance != null && GameStateManager.Instance.IsGameplayBlocked))
                {
                    isAttackAnimActive = false; isSpecialActionRunning = false; IsTelegraphing = false; specialActionRoutine = null;
                    yield break;
                }
                t += Time.deltaTime;
                yield return null;
            }

            IsTelegraphing = false;
            GameStateManager.Instance?.Sfx?.Play(SfxType.SlimeAttack, 0.85f);
            if (rb != null && !IsDead) rb.linearVelocity = new Vector2(dirX * 4.2f, 2.2f);
            DealMeleeBoxHit(dirX, 0.75f, new Vector2(1.55f, 0.90f), 0.45f, 5.2f);

            yield return new WaitForSeconds(0.28f);
            isAttackAnimActive = false;
            isSpecialActionRunning = false;
            specialActionRoutine = null;
        }

        private IEnumerator GoblinSlashAttackRoutine(float dirX)
        {
            isSpecialActionRunning = true;
            IsTelegraphing = true;
            isAttackAnimActive = true;
            attackAnimTimer = 0f;
            SetFacingDirection(dirX);
            if (sr != null)
            {
                sr.color = new Color(1f, 0.65f, 0.65f, 1f);
            }

            float t = 0f;
            while (t < 0.28f)
            {
                if (IsDead || (GameStateManager.Instance != null && GameStateManager.Instance.IsGameplayBlocked))
                {
                    if (sr != null && !IsDead) sr.color = Color.white;
                    isAttackAnimActive = false; isSpecialActionRunning = false; IsTelegraphing = false; specialActionRoutine = null;
                    yield break;
                }
                t += Time.deltaTime;
                yield return null;
            }

            IsTelegraphing = false;
            if (sr != null && !IsDead) sr.color = Color.white;
            GameStateManager.Instance?.Sfx?.Play(SfxType.GoblinAttack, 0.88f);
            if (rb != null && !IsDead) rb.linearVelocity = new Vector2(dirX * 7.2f, 1.8f);
            DealMeleeBoxHit(dirX, 1.05f, new Vector2(1.90f, 1.25f), 0.62f, 6.8f);

            yield return new WaitForSeconds(0.32f);
            isAttackAnimActive = false;
            isSpecialActionRunning = false;
            specialActionRoutine = null;
        }

        private IEnumerator DaminFireballAttackRoutine(float dirX)
        {
            isSpecialActionRunning = true;
            IsTelegraphing = true;
            isAttackAnimActive = true;
            attackAnimTimer = 0f;
            SetFacingDirection(dirX);
            if (sr != null)
            {
                sr.color = new Color(1f, 0.78f, 0.56f, 1f);
            }

            float t = 0f;
            while (t < 0.34f)
            {
                if (IsDead || (GameStateManager.Instance != null && GameStateManager.Instance.IsGameplayBlocked))
                {
                    if (sr != null && !IsDead) sr.color = Color.white;
                    isAttackAnimActive = false; isSpecialActionRunning = false; IsTelegraphing = false; specialActionRoutine = null;
                    yield break;
                }
                t += Time.deltaTime;
                yield return null;
            }

            IsTelegraphing = false;
            if (sr != null && !IsDead) sr.color = Color.white;
            GameStateManager.Instance?.Sfx?.Play(SfxType.FireballLaunch, 0.78f, 1.12f);
            SpawnProjectile(dirX, new Vector3(dirX * 0.75f, 0.58f, 0f), 7.2f, EffectiveAttackDamage, false, 0.34f);

            yield return new WaitForSeconds(0.32f);
            isAttackAnimActive = false;
            isSpecialActionRunning = false;
            specialActionRoutine = null;
        }

        private void DealMeleeBoxHit(float dirX, float centerOffsetX, Vector2 boxSize, float centerY, float knockbackX)
        {
            if (IsDead || isDormant || isIntroPlaying) return;
            if (GameStateManager.Instance != null && GameStateManager.Instance.IsGameplayBlocked) return;

            Vector2 center = (Vector2)transform.position + new Vector2(dirX * centerOffsetX, centerY);
            var hits = Physics2D.OverlapBoxAll(center, boxSize, 0f);
            for (int i = 0; i < hits.Length; i++)
            {
                var ph = hits[i] != null ? hits[i].GetComponent<PlayerHealth>() : null;
                if (ph != null && !ph.IsDead)
                {
                    ph.TakeDamage(EffectiveAttackDamage, new Vector2(dirX * knockbackX, 4.6f), IsBoss);
                    break;
                }
            }
        }

        private void SpawnProjectile(float dirX, Vector3 localOffset, float speed, int dmg, bool bossAttack, float radius)
        {
            if (IsDead || isDormant) return;
            var go = new GameObject(bossAttack ? "BossFireball" : "DaminFireball");
            go.transform.position = transform.position + localOffset;
            var proj = go.AddComponent<EnemyProjectile2D>();
            proj.Initialize(projectileFrames, dirX, speed, dmg, bossAttack, radius, bossAttack ? 2.8f : 2.2f);
        }

        private IEnumerator EnemyLungeTelegraphRoutine(float dirX, float telegraphDuration, float lungeSpeed, Color tint)
        {
            isSpecialActionRunning = true;
            IsTelegraphing = true;
            SetFacingDirection(dirX);
            if (sr != null)
            {
                sr.color = tint;
            }

            float t = 0f;
            while (t < telegraphDuration)
            {
                if (IsDead || (GameStateManager.Instance != null && GameStateManager.Instance.IsGameplayBlocked))
                {
                    if (sr != null && !IsDead) sr.color = Color.white;
                    isSpecialActionRunning = false;
                    IsTelegraphing = false;
                    specialActionRoutine = null;
                    yield break;
                }
                t += Time.deltaTime;
                yield return null;
            }

            IsTelegraphing = false;
            if (sr != null && !IsDead) sr.color = Color.white;
            if (rb != null && !IsDead)
            {
                rb.linearVelocity = new Vector2(dirX * lungeSpeed, isFlying ? 0f : 2.2f);
            }

            yield return new WaitForSeconds(0.28f);
            isSpecialActionRunning = false;
            specialActionRoutine = null;
        }

        private BossAttackType ChooseBossAttack(float dist)
        {
            BossAttackType next;
            if (dist > bossFlameRange)
            {
                // Mid-range: reach Julian with wider Heavy Slam shockwave
                next = BossAttackType.HeavySlam;
            }
            else if (sameBossAttackStreak >= 2)
            {
                // Strictly prevent monotonous 3x repeats of the same attack
                next = LastBossAttack == BossAttackType.FlameAoE ? BossAttackType.HeavySlam : BossAttackType.FlameAoE;
            }
            else if (dist <= 4.2f)
            {
                // Close range: favor Flame AoE, frequently mixing in Heavy Slam
                next = LastBossAttack == BossAttackType.FlameAoE && Random.value < 0.65f
                    ? BossAttackType.HeavySlam
                    : BossAttackType.FlameAoE;
            }
            else
            {
                // Mid-close range: favor Heavy Slam, alternating with Flame AoE
                next = LastBossAttack == BossAttackType.HeavySlam && Random.value < 0.65f
                    ? BossAttackType.FlameAoE
                    : BossAttackType.HeavySlam;
            }

            if (next == LastBossAttack) sameBossAttackStreak++;
            else sameBossAttackStreak = 1;
            LastBossAttack = next;
            return next;
        }

        private IEnumerator BossFlameAoERoutine(float dirX)
        {
            isSpecialActionRunning = true;
            IsTelegraphing = true;
            isAttackAnimActive = true;
            attackAnimTimer = 0f;
            FlameAoECount++;
            SetFacingDirection(dirX);

            // 1. Preparation / telegraph (0.48s): readable crimson-gold ground warning ahead of Boss
            const float aoeWidth = 4.4f;
            float aoeCenterOffsetX = dirX * (aoeWidth * 0.5f + 0.55f);
            if (bossTelegraphZone != null && bossTelegraphSr != null)
            {
                bossTelegraphZone.SetActive(true);
                bossTelegraphZone.transform.localPosition = new Vector3(aoeCenterOffsetX, 0.25f, 0f);
                bossTelegraphZone.transform.localScale = new Vector3(aoeWidth, 0.36f, 1f);
            }

            Vector3 baseScale = initialScale == Vector3.zero ? Vector3.one : initialScale;
            float elapsed = 0f;
            const float telegraphTime = 0.48f;
            while (elapsed < telegraphTime)
            {
                if (IsDead || isDormant || (GameStateManager.Instance != null && GameStateManager.Instance.IsGameplayBlocked))
                {
                    AbortBossAttack(baseScale);
                    yield break;
                }
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / telegraphTime);
                float pulse = 0.48f + Mathf.Abs(Mathf.Sin(elapsed * 18f)) * 0.48f;
                if (bossTelegraphSr != null) bossTelegraphSr.color = new Color(1f, 0.36f, 0.24f, pulse);
                if (sr != null) sr.color = Color.Lerp(Color.white, new Color(1f, 0.72f, 0.38f, 1f), pulse);
                // Slight forward inhale/lean during windup
                transform.localScale = new Vector3(baseScale.x * (1f + 0.08f * t), baseScale.y * (1f - 0.05f * t), baseScale.z);
                yield return null;
            }

            HideBossTelegraph();
            IsTelegraphing = false;
            if (sr != null && !IsDead) sr.color = Color.white;
            transform.localScale = new Vector3(baseScale.x * 1.14f, baseScale.y * 0.90f, baseScale.z);

            // 2. Active attack burst (single hit per activation) + Boss Fireball projectile + shake
            Vector3 burstWorld = transform.position + new Vector3(aoeCenterOffsetX, 0.85f, 0f);
            VfxFactory.SpawnBurst(burstWorld, new Color(1f, 0.44f, 0.20f, 1f), 22, 6.4f);
            if (projectileFrames != null && projectileFrames.Length > 0)
            {
                SpawnProjectile(dirX, new Vector3(dirX * 1.35f, 1.15f, 0f), 8.6f, EffectiveAttackDamage, true, 0.50f);
            }
            GameStateManager.Instance?.Sfx?.Play(SfxType.FireballLaunch, 0.96f, 0.82f);
            FindFirstObjectByType<CameraFollow2D>()?.TriggerShake(0.14f, 0.16f);
            LootopiaInputManager.Instance?.TriggerVibration(0.25f, 0.20f, 0.15f);

            if (!IsDead && !isDormant && (GameStateManager.Instance == null || !GameStateManager.Instance.IsGameplayBlocked))
            {
                var ph = FindFirstObjectByType<PlayerHealth>();
                if (ph != null && !ph.IsDead)
                {
                    float dx = Mathf.Abs(ph.transform.position.x - burstWorld.x);
                    float dy = Mathf.Abs(ph.transform.position.y - transform.position.y);
                    if (dx <= aoeWidth * 0.52f && dy <= 2.1f)
                    {
                        ph.TakeDamage(EffectiveAttackDamage, new Vector2(dirX * 8.0f, 5.2f), true, canBeParried: true);
                    }
                }
            }

            // 3. Natural recovery (0.50s)
            float rec = 0f;
            const float recoveryTime = 0.50f;
            while (rec < recoveryTime && !IsDead)
            {
                rec += Time.deltaTime;
                float rt = Mathf.Clamp01(rec / recoveryTime);
                transform.localScale = Vector3.Lerp(new Vector3(baseScale.x * 1.14f, baseScale.y * 0.90f, baseScale.z), baseScale, rt);
                yield return null;
            }
            if (!IsDead) transform.localScale = baseScale;
            isAttackAnimActive = false;
            isSpecialActionRunning = false;
            specialActionRoutine = null;
        }

        private IEnumerator BossHeavySlamRoutine(float dirX)
        {
            isSpecialActionRunning = true;
            IsTelegraphing = true;
            isAttackAnimActive = true;
            attackAnimTimer = 0f;
            HeavySlamCount++;
            SetFacingDirection(dirX);

            // 1. Preparation / telegraph (0.60s): Boss rises up while showing wide centered ground impact zone
            const float slamWidth = 6.8f;
            if (bossTelegraphZone != null && bossTelegraphSr != null)
            {
                bossTelegraphZone.SetActive(true);
                bossTelegraphZone.transform.localPosition = new Vector3(0f, 0.18f, 0f);
                bossTelegraphZone.transform.localScale = new Vector3(slamWidth, 0.42f, 1f);
            }

            Vector3 baseScale = initialScale == Vector3.zero ? Vector3.one : initialScale;
            float elapsed = 0f;
            const float windupTime = 0.60f;
            bool leaped = false;
            while (elapsed < windupTime)
            {
                if (IsDead || isDormant || (GameStateManager.Instance != null && GameStateManager.Instance.IsGameplayBlocked))
                {
                    AbortBossAttack(baseScale);
                    yield break;
                }
                if (!leaped && rb != null)
                {
                    leaped = true;
                    // Short dramatic leap upward + slight drift toward Julian
                    rb.linearVelocity = new Vector2(dirX * 1.8f, 5.8f);
                }
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / windupTime);
                float pulse = 0.45f + Mathf.Abs(Mathf.Sin(elapsed * 20f)) * 0.50f;
                if (bossTelegraphSr != null) bossTelegraphSr.color = new Color(0.98f, 0.28f, 0.54f, pulse);
                if (sr != null) sr.color = Color.Lerp(Color.white, new Color(1f, 0.45f, 0.65f, 1f), pulse);
                transform.localScale = new Vector3(baseScale.x * (1f - 0.12f * t), baseScale.y * (1f + 0.20f * t), baseScale.z);
                yield return null;
            }

            // 2. Slam impact drop (0.12s rapid descent)
            if (rb != null && !IsDead) rb.linearVelocity = new Vector2(0f, -15.5f);
            float slamWait = 0f;
            while (slamWait < 0.12f)
            {
                if (IsDead || isDormant || (GameStateManager.Instance != null && GameStateManager.Instance.IsGameplayBlocked))
                {
                    AbortBossAttack(baseScale);
                    yield break;
                }
                slamWait += Time.deltaTime;
                yield return null;
            }

            HideBossTelegraph();
            IsTelegraphing = false;
            if (sr != null && !IsDead) sr.color = Color.white;
            if (rb != null && !IsDead) rb.linearVelocity = Vector2.zero;

            // Impact squash pose + ground shockwave visual + dust burst + heavier shake
            Vector3 squashScale = new Vector3(baseScale.x * 1.30f, baseScale.y * 0.72f, baseScale.z);
            transform.localScale = squashScale;
            Vector3 impactWorld = new Vector3(transform.position.x, homePosition.y + 0.22f, 0f);
            SpawnSlamShockwave(impactWorld, slamWidth);
            VfxFactory.SpawnBurst(impactWorld, new Color(1f, 0.58f, 0.30f, 1f), 26, 7.2f);
            VfxFactory.SpawnBurst(impactWorld, new Color(0.86f, 0.78f, 0.70f, 1f), 14, 4.8f);
            GameStateManager.Instance?.Sfx?.Play(SfxType.BossHeavySlam, 0.98f, 0.76f);
            FindFirstObjectByType<CameraFollow2D>()?.TriggerShake(0.22f, 0.24f);
            LootopiaInputManager.Instance?.TriggerVibration(0.44f, 0.28f, 0.22f);

            // Active hitbox on impact frame ONLY (single hit per activation, strictly 3x Boss damage)
            if (!IsDead && !isDormant && (GameStateManager.Instance == null || !GameStateManager.Instance.IsGameplayBlocked))
            {
                var ph = FindFirstObjectByType<PlayerHealth>();
                if (ph != null && !ph.IsDead)
                {
                    float dx = ph.transform.position.x - impactWorld.x;
                    float dy = Mathf.Abs(ph.transform.position.y - transform.position.y);
                    if (Mathf.Abs(dx) <= slamWidth * 0.52f && dy <= 2.2f)
                    {
                        float pushDir = dx >= 0f ? 1f : -1f;
                        // Heavy Slam is a wide ground shockwave AoE and cannot be parried
                        ph.TakeDamage(EffectiveAttackDamage, new Vector2(pushDir * 9.5f, 6.2f), true, canBeParried: false);
                    }
                }
            }

            // 3. Recovery (0.65s): smoothly recover from squash to idle pose
            float rec = 0f;
            const float recoveryTime = 0.65f;
            while (rec < recoveryTime && !IsDead)
            {
                rec += Time.deltaTime;
                float rt = Mathf.Clamp01(rec / recoveryTime);
                transform.localScale = Vector3.Lerp(squashScale, baseScale, rt);
                yield return null;
            }
            if (!IsDead) transform.localScale = baseScale;
            isAttackAnimActive = false;
            isSpecialActionRunning = false;
            specialActionRoutine = null;
        }

        private void AbortBossAttack(Vector3 baseScale)
        {
            HideBossTelegraph();
            if (sr != null && !IsDead) sr.color = Color.white;
            if (!IsDead) transform.localScale = baseScale;
            isAttackAnimActive = false;
            isSpecialActionRunning = false;
            IsTelegraphing = false;
            specialActionRoutine = null;
        }

        private void SpawnSlamShockwave(Vector3 origin, float maxWidth)
        {
            var wave = new GameObject("BossSlamShockwave");
            wave.transform.position = origin;
            var wsr = wave.AddComponent<SpriteRenderer>();
            wsr.sprite = CreateSolidSprite();
            wsr.color = new Color(1f, 0.52f, 0.34f, 0.88f);
            wsr.sortingLayerName = "Characters";
            wsr.sortingOrder = 6;
            wave.AddComponent<ShockwaveExpandFade>().Init(maxWidth, 0.30f);
        }

        private void BuildBossTelegraphVisual()
        {
            bossTelegraphZone = new GameObject("BossTelegraph");
            bossTelegraphZone.transform.SetParent(transform, false);
            bossTelegraphSr = bossTelegraphZone.AddComponent<SpriteRenderer>();
            bossTelegraphSr.sprite = CreateSolidSprite();
            bossTelegraphSr.color = new Color(1f, 0.36f, 0.24f, 0.55f);
            bossTelegraphSr.sortingLayerName = "Characters";
            bossTelegraphSr.sortingOrder = 2;
            bossTelegraphZone.SetActive(false);
        }

        private void HideBossTelegraph()
        {
            if (bossTelegraphZone != null) bossTelegraphZone.SetActive(false);
        }

        private static Sprite CreateSolidSprite()
        {
            if (s_cachedSolidSprite != null) return s_cachedSolidSprite;
            var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            s_cachedSolidSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
            return s_cachedSolidSprite;
        }

        private void OnDrawGizmosSelected()
        {
            bool visuallyLeft = sr != null && (DefaultFacesLeft ? !sr.flipX : sr.flipX);
            float dirX = visuallyLeft ? -1f : 1f;
            Gizmos.color = new Color(1f, 0.78f, 0.2f, 0.45f);
            Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.6f, detectRange);

            Gizmos.color = new Color(1f, 0.25f, 0.25f, 0.85f);
            if (enemyType == EnemyType.Slime)
            {
                Gizmos.DrawWireCube(transform.position + new Vector3(dirX * 0.62f, 0.38f, 0f), new Vector3(1.15f, 0.78f, 0.05f));
            }
            else if (enemyType == EnemyType.Goblin)
            {
                Gizmos.DrawWireCube(transform.position + new Vector3(dirX * 0.92f, 0.62f, 0f), new Vector3(1.35f, 1.05f, 0.05f));
            }
            else if (enemyType == EnemyType.Damin)
            {
                Gizmos.DrawWireSphere(transform.position + new Vector3(dirX * 0.65f, 0.58f, 0f), 0.28f);
            }
            else if (IsBoss)
            {
                Gizmos.DrawWireCube(transform.position + new Vector3(dirX * 2.75f, 0.85f, 0f), new Vector3(4.4f, 1.8f, 0.05f));
                Gizmos.color = new Color(0.98f, 0.28f, 0.54f, 0.85f);
                Gizmos.DrawWireCube(transform.position + new Vector3(0f, 0.55f, 0f), new Vector3(6.8f, 1.1f, 0.05f));
                Gizmos.color = new Color(1f, 0.45f, 0.12f, 0.90f);
                Gizmos.DrawWireSphere(BossDeathExplosionCenter, bossDeathExplosionRadius);
            }
        }
    }

    /// <summary>
    /// Expanding pixel-clean ground shockwave visual for Boss Dragon's Heavy Slam attack.
    /// </summary>
    public class ShockwaveExpandFade : MonoBehaviour
    {
        private SpriteRenderer sr;
        private float targetWidth = 6.8f;
        private float duration = 0.30f;
        private float elapsed;

        public void Init(float maxWidth, float lifetime)
        {
            targetWidth = Mathf.Max(1f, maxWidth);
            duration = Mathf.Max(0.1f, lifetime);
            sr = GetComponent<SpriteRenderer>();
            transform.localScale = new Vector3(1.0f, 0.38f, 1f);
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float w = Mathf.Lerp(1.0f, targetWidth, 1f - (1f - t) * (1f - t));
            float h = Mathf.Lerp(0.46f, 0.14f, t);
            transform.localScale = new Vector3(w, h, 1f);
            if (sr != null)
            {
                Color c = sr.color;
                c.a = 0.88f * (1f - t);
                sr.color = c;
            }
            if (t >= 1f) Destroy(gameObject);
        }
    }
}
