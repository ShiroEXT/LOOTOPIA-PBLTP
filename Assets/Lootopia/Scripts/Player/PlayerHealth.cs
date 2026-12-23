using System;
using System.Collections;
using UnityEngine;

namespace Lootopia
{
    public class PlayerHealth : MonoBehaviour
    {
        [SerializeField] private int maxHp = LootopiaRules.PlayerMaxHp;
        [SerializeField] private float invulnerabilityDuration = LootopiaRules.HitInvulnerabilitySeconds;

        public int MaxHp => maxHp;
        public int CurrentHp { get; private set; }
        public bool IsInvulnerable => invulnTimer > 0f;
        public bool IsDead { get; private set; }

        public event Action<int, int> OnHealthChanged;
        public event Action OnDied;

        private float invulnTimer;
        private SpriteRenderer sr;
        private PlayerController2D controller;
        private PlayerCombat combat;
        private PlayerSpriteAnimator spriteAnimator;
        private Coroutine flashRoutine;
        private Coroutine deathAnimRoutine;

        private void Awake()
        {
            maxHp = LootopiaRules.PlayerMaxHp;
            invulnerabilityDuration = Mathf.Max(0.1f, invulnerabilityDuration);
            CurrentHp = maxHp;
            IsDead = false;
            sr = GetComponent<SpriteRenderer>();
            controller = GetComponent<PlayerController2D>();
            combat = GetComponent<PlayerCombat>();
            spriteAnimator = GetComponent<PlayerSpriteAnimator>();
        }

        private void Start()
        {
            OnHealthChanged?.Invoke(CurrentHp, maxHp);
        }

        private void Update()
        {
            if (invulnTimer > 0f)
            {
                invulnTimer = Mathf.Max(0f, invulnTimer - Time.deltaTime);
            }
        }

        public bool TakeDamage(int amount, Vector2 knockbackImpulse, bool isBossAttack = false, bool canBeParried = true)
        {
            if (amount <= 0 || invulnTimer > 0f || IsDead) return false;
            var gsm = GameStateManager.Instance;
            if (gsm != null && (gsm.CurrentState != GameState.Playing || gsm.IsGameplayBlocked)) return false;

            bool parried = isBossAttack && canBeParried && combat != null && combat.IsParryActive;

            // Regular monsters deal 1 HP; Boss attacks deal normal 3x damage, or strictly 2 HP when Parried
            int appliedDamage = parried
                ? LootopiaRules.ParryReducedBossDamage
                : (isBossAttack ? Mathf.Max(1, amount) : LootopiaRules.DamagePerEnemyHit);

            CurrentHp = Mathf.Clamp(CurrentHp - appliedDamage, 0, maxHp);
            invulnTimer = invulnerabilityDuration;
            OnHealthChanged?.Invoke(CurrentHp, maxHp);

            if (parried)
            {
                combat.NotifyParrySuccess(knockbackImpulse);
            }
            else
            {
                LootopiaInputManager.Instance?.TriggerVibration(isBossAttack ? 0.42f : 0.30f, isBossAttack ? 0.52f : 0.38f, isBossAttack ? 0.20f : 0.14f);
                gsm?.Sfx?.Play(SfxType.PlayerHurt);
                VfxFactory.SpawnBurst(transform.position + Vector3.up * 0.7f, new Color(1f, 0.35f, 0.45f, 1f), 8, 3.5f);
            }

            if (CurrentHp <= 0)
            {
                IsDead = true;
                gsm?.Sfx?.Play(SfxType.PlayerDeath, 0.92f);
                invulnTimer = 0f;
                controller?.SetSkillMovementLock(false);
                controller?.CancelDash(false);
                combat?.CancelActiveSkills(false);
                spriteAnimator?.PlayDeath();
                OnDied?.Invoke();
                if (gsm != null)
                {
                    gsm.HandlePlayerDeath(this);
                }
                else
                {
                    RespawnFullHealth();
                }
                return true;
            }

            if (!parried)
            {
                spriteAnimator?.PlayHurt();
            }
            if (controller != null && !controller.IsDashing)
            {
                controller.ApplyKnockback(parried ? knockbackImpulse * 0.45f : knockbackImpulse, parried ? 0.14f : 0.22f);
            }

            if (flashRoutine != null) StopCoroutine(flashRoutine);
            flashRoutine = StartCoroutine(parried ? ParryFlashFeedback() : HurtInvulnFeedback());

            return true;
        }

        private IEnumerator ParryFlashFeedback()
        {
            if (sr == null) yield break;
            sr.color = new Color(0.75f, 0.98f, 1f, 1f);
            yield return new WaitForSeconds(0.12f);

            bool dim = true;
            while (invulnTimer > 0f && !IsDead)
            {
                sr.color = dim ? new Color(1f, 0.96f, 0.78f, 0.72f) : Color.white;
                dim = !dim;
                yield return new WaitForSeconds(0.08f);
            }

            if (sr != null && !IsDead) sr.color = Color.white;
            flashRoutine = null;
        }

        public void PlayDeathAnimation(float duration)
        {
            if (flashRoutine != null)
            {
                StopCoroutine(flashRoutine);
                flashRoutine = null;
            }
            if (deathAnimRoutine != null) StopCoroutine(deathAnimRoutine);
            deathAnimRoutine = StartCoroutine(DeathAnimCoroutine(duration));
        }

        private IEnumerator DeathAnimCoroutine(float duration)
        {
            float d = Mathf.Max(0.2f, duration);
            float elapsed = 0f;
            VfxFactory.SpawnBurst(transform.position + Vector3.up * 0.6f, new Color(0.95f, 0.32f, 0.48f, 1f), 14, 4.5f);
            bool hasDeathClip = spriteAnimator != null && spriteAnimator.HasDeathAnimation;
            while (elapsed < d)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / d);
                if (!hasDeathClip)
                {
                    transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, -75f, t));
                    if (sr != null)
                    {
                        sr.color = new Color(1f, 0.4f * (1f - t), 0.45f * (1f - t), Mathf.Lerp(1f, 0.25f, t));
                    }
                }
                yield return null;
            }
            deathAnimRoutine = null;
        }

        public void RespawnAtCheckpoint(float respawnInvulnerability = 1.6f)
        {
            StopVisualRoutines();
            IsDead = false;
            CurrentHp = maxHp;
            invulnTimer = Mathf.Max(invulnerabilityDuration, respawnInvulnerability);
            transform.rotation = Quaternion.identity;
            transform.localScale = Vector3.one;
            if (sr != null) sr.color = Color.white;
            controller?.CancelDash(false);
            combat?.CancelActiveSkills(false);
            spriteAnimator?.ResetAnimationState();
            controller?.Respawn();
            OnHealthChanged?.Invoke(CurrentHp, maxHp);
            flashRoutine = StartCoroutine(InvulnBlink(invulnTimer));
        }

        public void ResetForNewRun()
        {
            StopVisualRoutines();
            IsDead = false;
            CurrentHp = maxHp;
            invulnTimer = 0f;
            transform.rotation = Quaternion.identity;
            transform.localScale = Vector3.one;
            if (sr != null) sr.color = Color.white;
            controller?.CancelDash(true);
            combat?.CancelActiveSkills(true);
            spriteAnimator?.ResetAnimationState();
            controller?.Respawn();
            OnHealthChanged?.Invoke(CurrentHp, maxHp);
        }

        public void RespawnFullHealth()
        {
            RespawnAtCheckpoint(invulnerabilityDuration);
        }

        private void StopVisualRoutines()
        {
            if (flashRoutine != null)
            {
                StopCoroutine(flashRoutine);
                flashRoutine = null;
            }
            if (deathAnimRoutine != null)
            {
                StopCoroutine(deathAnimRoutine);
                deathAnimRoutine = null;
            }
        }

        private IEnumerator InvulnBlink(float duration)
        {
            if (sr == null) yield break;
            float elapsed = 0f;
            bool dim = false;
            while (elapsed < duration && !IsDead)
            {
                dim = !dim;
                sr.color = dim ? new Color(1f, 1f, 1f, 0.55f) : Color.white;
                yield return new WaitForSeconds(0.1f);
                elapsed += 0.1f;
            }
            if (sr != null && !IsDead) sr.color = Color.white;
            flashRoutine = null;
        }

        public void Heal(int amount)
        {
            if (amount <= 0 || IsDead) return;
            CurrentHp = Mathf.Clamp(CurrentHp + amount, 0, maxHp);
            OnHealthChanged?.Invoke(CurrentHp, maxHp);
        }

        private IEnumerator HurtInvulnFeedback()
        {
            if (sr == null) yield break;
            sr.color = new Color(1f, 0.42f, 0.48f, 0.92f);
            yield return new WaitForSeconds(0.09f);

            bool dim = true;
            while (invulnTimer > 0f && !IsDead)
            {
                sr.color = dim ? new Color(1f, 1f, 1f, 0.40f) : Color.white;
                dim = !dim;
                yield return new WaitForSeconds(0.08f);
            }

            if (sr != null && !IsDead)
            {
                sr.color = Color.white;
            }
            flashRoutine = null;
        }
    }
}
