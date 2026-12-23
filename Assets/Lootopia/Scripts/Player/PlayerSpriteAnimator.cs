using UnityEngine;

namespace Lootopia
{
    /// <summary>
    /// Unified pixel-art frame animator for the Lootopia Main Character.
    /// Drives Idle, Run, Jump, Fall, Dash, Basic Attack 1/2, Power Strike (Ultimate),
    /// Hurt, and Death clips directly from sliced sprite frames while preserving
    /// all PlayerController2D, PlayerCombat, and PlayerHealth timings.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class PlayerSpriteAnimator : MonoBehaviour
    {
        [Header("Core Locomotion")]
        [SerializeField] private PlayerController2D controller;
        [SerializeField] private Sprite[] idleFrames;
        [SerializeField] private Sprite[] runFrames;
        [SerializeField] private Sprite[] jumpFrames;
        [SerializeField] private Sprite jumpSprite;
        [SerializeField] private Sprite fallSprite;

        [Header("Action & Combat Clips")]
        [SerializeField] private Sprite[] dashFrames;
        [SerializeField] private Sprite[] attack1Frames;
        [SerializeField] private Sprite[] attack2Frames;
        [SerializeField] private Sprite[] powerStrikeFrames;
        [SerializeField] private Sprite[] hurtFrames;
        [SerializeField] private Sprite[] deathFrames;

        [Header("Frame Rates")]
        [SerializeField] private float idleFps = 6f;
        [SerializeField] private float runFps = 10f;
        [SerializeField] private float jumpFps = 8f;
        [SerializeField] private float dashFps = 14f;
        [SerializeField] private float attackFps = 18f;
        [SerializeField] private float powerStrikeFps = 18.6f;
        [SerializeField] private float hurtFps = 14f;
        [SerializeField] private float deathFps = 14f;

        private SpriteRenderer sr;
        private PlayerHealth playerHealth;
        private float timer;
        private int lastState = -1;

        private Sprite[] oneShotFrames;
        private float oneShotFps;
        private float oneShotElapsed;
        private float oneShotDuration;
        private int oneShotPriority;
        private bool isPlayingDeath;
        private float deathElapsed;

        public bool HasAttackAnimations =>
            (attack1Frames != null && attack1Frames.Length > 0) ||
            (attack2Frames != null && attack2Frames.Length > 0);
        public bool HasPowerStrikeAnimation => powerStrikeFrames != null && powerStrikeFrames.Length > 0;
        public bool HasDeathAnimation => deathFrames != null && deathFrames.Length > 0;
        public int CurrentStateId => lastState;

        private void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
            if (controller == null) controller = GetComponent<PlayerController2D>();
            playerHealth = GetComponent<PlayerHealth>();
        }

        public void PlayAttack(int comboStep)
        {
            if (isPlayingDeath) return;
            Sprite[] clip = (comboStep % 2 == 1 && attack2Frames != null && attack2Frames.Length > 0)
                ? attack2Frames
                : (attack1Frames != null && attack1Frames.Length > 0 ? attack1Frames : attack2Frames);
            if (clip == null || clip.Length == 0) return;

            float fps = Mathf.Max(1f, attackFps);
            StartOneShot(clip, fps, clip.Length / fps, priority: 2);
        }

        public void PlayPowerStrike()
        {
            if (isPlayingDeath) return;
            if (powerStrikeFrames == null || powerStrikeFrames.Length == 0) return;

            float fps = Mathf.Max(1f, powerStrikeFps);
            StartOneShot(powerStrikeFrames, fps, powerStrikeFrames.Length / fps, priority: 3);
        }

        public void PlayParry(float duration)
        {
            if (isPlayingDeath) return;
            Sprite guardSprite = (attack1Frames != null && attack1Frames.Length > 0 && attack1Frames[0] != null)
                ? attack1Frames[0]
                : (idleFrames != null && idleFrames.Length > 0 ? idleFrames[0] : null);
            if (guardSprite == null) return;

            StartOneShot(new[] { guardSprite }, 4f, Mathf.Max(0.08f, duration), priority: 3);
        }

        public void CancelParryAnimation()
        {
            if (oneShotPriority == 3 && oneShotFrames != null && oneShotFrames.Length == 1)
            {
                ClearOneShot();
            }
        }

        public void PlayHurt()
        {
            if (isPlayingDeath) return;
            if (hurtFrames == null || hurtFrames.Length == 0) return;

            float fps = Mathf.Max(1f, hurtFps);
            StartOneShot(hurtFrames, fps, hurtFrames.Length / fps, priority: 4);
        }

        public void PlayDeath()
        {
            isPlayingDeath = true;
            deathElapsed = 0f;
            ClearOneShot();
            lastState = 9;
        }

        public void ResetAnimationState()
        {
            isPlayingDeath = false;
            deathElapsed = 0f;
            ClearOneShot();
            timer = 0f;
            lastState = -1;
            if (sr != null && idleFrames != null && idleFrames.Length > 0 && idleFrames[0] != null)
            {
                sr.sprite = idleFrames[0];
            }
        }

        private void StartOneShot(Sprite[] clip, float fps, float duration, int priority)
        {
            if (oneShotFrames != null && priority < oneShotPriority) return;
            oneShotFrames = clip;
            oneShotFps = fps;
            oneShotElapsed = 0f;
            oneShotDuration = Mathf.Max(0.05f, duration);
            oneShotPriority = priority;
            if (sr != null && clip[0] != null) sr.sprite = clip[0];
        }

        private void ClearOneShot()
        {
            oneShotFrames = null;
            oneShotElapsed = 0f;
            oneShotDuration = 0f;
            oneShotPriority = 0;
        }

        private void LateUpdate()
        {
            if (controller == null || sr == null) return;

            // 1. Death state (highest priority, non-looping)
            if (isPlayingDeath || (playerHealth != null && playerHealth.IsDead))
            {
                isPlayingDeath = true;
                if (deathFrames != null && deathFrames.Length > 0)
                {
                    deathElapsed += Time.deltaTime;
                    int idx = Mathf.Clamp(Mathf.FloorToInt(deathElapsed * Mathf.Max(1f, deathFps)), 0, deathFrames.Length - 1);
                    if (deathFrames[idx] != null) sr.sprite = deathFrames[idx];
                }
                lastState = 9;
                return;
            }

            // 2. Active one-shot clip (Hurt / Power Strike / Basic Attack)
            if (oneShotFrames != null && oneShotFrames.Length > 0)
            {
                int idx = Mathf.Clamp(Mathf.FloorToInt(oneShotElapsed * Mathf.Max(1f, oneShotFps)), 0, oneShotFrames.Length - 1);
                if (oneShotFrames[idx] != null) sr.sprite = oneShotFrames[idx];
                oneShotElapsed += Time.deltaTime;
                if (oneShotElapsed >= oneShotDuration)
                {
                    ClearOneShot();
                }
                else
                {
                    lastState = 10 + oneShotPriority;
                    return;
                }
            }

            // 3. Dash state
            if (controller.IsDashing && dashFrames != null && dashFrames.Length > 0)
            {
                if (lastState != 4)
                {
                    timer = 0f;
                    lastState = 4;
                }
                else
                {
                    timer += Time.deltaTime;
                }
                ApplyFrames(dashFrames, dashFps);
                return;
            }

            // 4. Locomotion (Idle, Run, Jump, Fall)
            Vector2 vel = controller.Velocity;
            int state;
            if (!controller.IsGrounded)
            {
                state = vel.y > 0.05f ? 2 : 3;
            }
            else if (Mathf.Abs(vel.x) > 0.1f)
            {
                state = 1;
            }
            else
            {
                state = 0;
            }

            if (state != lastState)
            {
                timer = 0f;
                lastState = state;
            }
            else
            {
                timer += Time.deltaTime;
            }

            switch (state)
            {
                case 0:
                    ApplyFrames(idleFrames, idleFps);
                    break;
                case 1:
                    ApplyFrames(runFrames, runFps);
                    break;
                case 2:
                    if (jumpFrames != null && jumpFrames.Length > 0)
                    {
                        int jIdx = Mathf.Clamp(Mathf.FloorToInt(timer * Mathf.Max(1f, jumpFps)), 0, jumpFrames.Length - 1);
                        if (jumpFrames[jIdx] != null) sr.sprite = jumpFrames[jIdx];
                    }
                    else if (jumpSprite != null)
                    {
                        sr.sprite = jumpSprite;
                    }
                    break;
                case 3:
                    if (fallSprite != null) sr.sprite = fallSprite;
                    else if (jumpFrames != null && jumpFrames.Length > 0 && jumpFrames[jumpFrames.Length - 1] != null)
                    {
                        sr.sprite = jumpFrames[jumpFrames.Length - 1];
                    }
                    break;
            }
        }

        private void ApplyFrames(Sprite[] frames, float fps)
        {
            if (frames == null || frames.Length == 0) return;
            int idx = Mathf.FloorToInt(timer * Mathf.Max(0.1f, fps)) % frames.Length;
            if (frames[idx] != null)
            {
                sr.sprite = frames[idx];
            }
        }
    }
}
