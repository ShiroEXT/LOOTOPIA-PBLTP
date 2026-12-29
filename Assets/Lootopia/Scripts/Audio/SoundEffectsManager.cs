using System;
using UnityEngine;

namespace Lootopia
{
    public enum SfxType
    {
        Jump = 0,
        Attack = 1,
        EnemyHit = 2,
        EnemyDeath = 3,
        Pickup = 4,
        SellCoin = 5,
        CryptoTrade = 6,
        PlayerHurt = 7,
        UiClick = 8,
        Error = 9,
        Dash = 10,
        PowerStrike = 11,
        JumpAlt = 12,
        SlimeAttack = 13,
        GoblinAttack = 14,
        FireballLaunch = 15,
        FireballHit = 16,
        BossRoar = 17,
        BossHeavySlam = 18,
        PlayerDeath = 19,
        Victory = 20,
        GameOver = 21,
        PanelOpen = 22,
        PanelClose = 23,
        Parry = 24,
        AttackAlt = 25
    }

    /// <summary>
    /// Centralized pooled 2D Sound Effects Manager with voice limiting, priority mixing,
    /// per-type anti-spam debounce, and separate Master / SFX / BGM volume persistence.
    /// </summary>
    public class SoundEffectsManager : MonoBehaviour
    {
        public const string PrefVolumeKey = "Lootopia_MasterVolume";
        public const string PrefSfxVolumeKey = "Lootopia_SfxVolume";
        public const string PrefBgmVolumeKey = "Lootopia_BgmVolume";
        public const string PrefSfxEnabledKey = "Lootopia_SfxEnabled";

        public static event Action<float> OnBgmVolumeChanged;

        [Header("External UI Audio")]
        [SerializeField] private AudioClip uiClickClip;
        [SerializeField, Range(0f, 1f)] private float uiClickVolume = 0.72f;

        [Header("External Player SFX (Google Drive)")]
        [SerializeField] private AudioClip playerJumpClip;
        [SerializeField] private AudioClip playerJumpAltClip;
        [SerializeField] private AudioClip playerAttackClip;
        [SerializeField] private AudioClip playerAttackAltClip;
        [SerializeField] private AudioClip playerPowerStrikeClip;
        [SerializeField] private AudioClip playerDashClip;
        [SerializeField] private AudioClip playerHurtClip;

        [Header("External Monster & Boss SFX (Google Drive)")]
        [SerializeField] private AudioClip enemyHitClip;
        [SerializeField] private AudioClip enemyDeathClip;
        [SerializeField] private AudioClip slimeAttackClip;
        [SerializeField] private AudioClip goblinAttackClip;
        [SerializeField] private AudioClip fireballLaunchClip;
        [SerializeField] private AudioClip fireballHitClip;
        [SerializeField] private AudioClip bossHeavySlamClip;

        private const int PoolSize = 8;
        private AudioSource[] voicePool;
        private AudioClip[] clips;
        private float[] lastPlayTimes;
        private int jumpToggle;
        private int attackToggle;

        public float MasterVolume { get; private set; } = 0.75f;
        public float SfxVolume { get; private set; } = 0.85f;
        public float BgmVolume { get; private set; } = 0.65f;
        public bool SfxEnabled { get; private set; } = true;
        public int LoadedExternalClipCount { get; private set; }

        private void Awake()
        {
            voicePool = new AudioSource[PoolSize];
            var existing = GetComponent<AudioSource>();
            for (int i = 0; i < PoolSize; i++)
            {
                var src = (i == 0 && existing != null) ? existing : gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.loop = false;
                src.spatialBlend = 0f;
                src.priority = 128;
                voicePool[i] = src;
            }

            MasterVolume = PlayerPrefs.GetFloat(PrefVolumeKey, 0.75f);
            SfxVolume = PlayerPrefs.GetFloat(PrefSfxVolumeKey, 0.85f);
            BgmVolume = PlayerPrefs.GetFloat(PrefBgmVolumeKey, 0.65f);
            SfxEnabled = PlayerPrefs.GetInt(PrefSfxEnabledKey, 1) == 1;
            AudioListener.volume = MasterVolume;

            int count = Enum.GetValues(typeof(SfxType)).Length;
            clips = new AudioClip[count];
            lastPlayTimes = new float[count];
            for (int i = 0; i < count; i++) lastPlayTimes[i] = -10f;

            BuildProceduralFallbacks();
            BindExternalClips();

            if (uiClickClip != null)
            {
                UIClickAudioSystem.Instance?.SetClickClip(uiClickClip);
            }
            UIClickAudioSystem.Instance?.SetSfxEnabled(SfxEnabled);
            UIClickAudioSystem.Instance?.SetClickVolume(uiClickVolume * SfxVolume);
            OnBgmVolumeChanged?.Invoke(BgmVolume);
        }

        private void BindExternalClips()
        {
            int ext = 0;
            if (uiClickClip != null) { clips[(int)SfxType.UiClick] = uiClickClip; ext++; }
            if (playerJumpClip != null) { clips[(int)SfxType.Jump] = playerJumpClip; ext++; }
            if (playerJumpAltClip != null) { clips[(int)SfxType.JumpAlt] = playerJumpAltClip; ext++; }
            if (playerAttackClip != null) { clips[(int)SfxType.Attack] = playerAttackClip; ext++; }
            if (playerAttackAltClip != null) { clips[(int)SfxType.AttackAlt] = playerAttackAltClip; ext++; }
            if (playerPowerStrikeClip != null) { clips[(int)SfxType.PowerStrike] = playerPowerStrikeClip; ext++; }
            if (playerDashClip != null) { clips[(int)SfxType.Dash] = playerDashClip; ext++; }
            if (playerHurtClip != null) { clips[(int)SfxType.PlayerHurt] = playerHurtClip; ext++; }
            if (enemyHitClip != null) { clips[(int)SfxType.EnemyHit] = enemyHitClip; ext++; }
            if (enemyDeathClip != null)
            {
                clips[(int)SfxType.EnemyDeath] = enemyDeathClip;
                clips[(int)SfxType.PlayerDeath] = enemyDeathClip;
                ext++;
            }
            if (slimeAttackClip != null) { clips[(int)SfxType.SlimeAttack] = slimeAttackClip; ext++; }
            if (goblinAttackClip != null) { clips[(int)SfxType.GoblinAttack] = goblinAttackClip; ext++; }
            if (fireballLaunchClip != null)
            {
                clips[(int)SfxType.FireballLaunch] = fireballLaunchClip;
                clips[(int)SfxType.BossRoar] = fireballLaunchClip;
                ext++;
            }
            if (fireballHitClip != null)
            {
                clips[(int)SfxType.FireballHit] = fireballHitClip;
                if (bossHeavySlamClip == null) clips[(int)SfxType.BossHeavySlam] = fireballHitClip;
                ext++;
            }
            if (bossHeavySlamClip != null)
            {
                clips[(int)SfxType.BossHeavySlam] = bossHeavySlamClip;
                ext++;
            }
            LoadedExternalClipCount = ext;
        }

        public void SetMasterVolume(float volume)
        {
            MasterVolume = Mathf.Clamp01(volume);
            AudioListener.volume = MasterVolume;
            PlayerPrefs.SetFloat(PrefVolumeKey, MasterVolume);
            PlayerPrefs.Save();
        }

        public void SetSfxVolume(float volume)
        {
            SfxVolume = Mathf.Clamp01(volume);
            UIClickAudioSystem.Instance?.SetClickVolume(uiClickVolume * SfxVolume);
            PlayerPrefs.SetFloat(PrefSfxVolumeKey, SfxVolume);
            PlayerPrefs.Save();
        }

        public void SetBgmVolume(float volume)
        {
            BgmVolume = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat(PrefBgmVolumeKey, BgmVolume);
            PlayerPrefs.Save();
            OnBgmVolumeChanged?.Invoke(BgmVolume);
        }

        public void SetSfxEnabled(bool enabled)
        {
            SfxEnabled = enabled;
            UIClickAudioSystem.Instance?.SetSfxEnabled(enabled);
            PlayerPrefs.SetInt(PrefSfxEnabledKey, enabled ? 1 : 0);
            PlayerPrefs.Save();
        }

        public void Play(SfxType type, float volumeScale = 1f, float pitch = 1f)
        {
            if (!SfxEnabled || SfxVolume <= 0.001f) return;

            if (type == SfxType.Jump && clips != null && clips[(int)SfxType.JumpAlt] != null)
            {
                jumpToggle = (jumpToggle + 1) & 1;
                if (jumpToggle == 1) type = SfxType.JumpAlt;
            }
            else if (type == SfxType.Attack && clips != null && clips[(int)SfxType.AttackAlt] != null)
            {
                attackToggle = (attackToggle + 1) & 1;
                if (attackToggle == 1) type = SfxType.AttackAlt;
            }
            else if (type == SfxType.PlayerDeath && Mathf.Approximately(pitch, 1f))
            {
                pitch = 0.78f;
            }

            if (type == SfxType.UiClick && UIClickAudioSystem.Instance != null)
            {
                UIClickAudioSystem.Instance.PlayClick(volumeScale * SfxVolume);
                return;
            }

            if (voicePool == null || clips == null) return;
            int idx = (int)type;
            if (idx < 0 || idx >= clips.Length || clips[idx] == null) return;

            // Per-type anti-spam debounce (prevents audio clipping on simultaneous triggers)
            float now = Time.unscaledTime;
            float minGap = GetMinDebounce(type);
            if (now - lastPlayTimes[idx] < minGap) return;
            lastPlayTimes[idx] = now;

            int priority = GetPriority(type);
            var voice = AcquireVoice(priority);
            if (voice == null) return;

            float baseGain = GetBaseGain(type);
            float finalVol = Mathf.Clamp01(volumeScale * baseGain * SfxVolume);
            voice.priority = priority;
            voice.pitch = Mathf.Clamp(pitch, 0.55f, 1.65f);
            voice.clip = clips[idx];
            voice.volume = finalVol;
            voice.Play();
        }

        private AudioSource AcquireVoice(int requestedPriority)
        {
            AudioSource lowestPriorityVoice = null;
            int worstPriority = -1;
            for (int i = 0; i < voicePool.Length; i++)
            {
                var v = voicePool[i];
                if (v == null) continue;
                if (!v.isPlaying) return v;
                if (v.priority > worstPriority)
                {
                    worstPriority = v.priority;
                    lowestPriorityVoice = v;
                }
            }
            // Voice stealing only if incoming sound has higher or equal priority (lower numeric value)
            return (lowestPriorityVoice != null && requestedPriority <= worstPriority) ? lowestPriorityVoice : null;
        }

        private float GetBaseGain(SfxType type)
        {
            switch (type)
            {
                case SfxType.UiClick: return uiClickVolume;
                case SfxType.Attack: return 0.78f;
                case SfxType.AttackAlt: return 0.88f;
                case SfxType.PowerStrike: return 0.92f;
                case SfxType.Dash: return 0.85f;
                case SfxType.FireballLaunch:
                case SfxType.BossRoar: return 0.80f;
                case SfxType.BossHeavySlam: return 0.88f;
                case SfxType.EnemyDeath: return 0.82f;
                case SfxType.PlayerDeath: return 0.90f;
                default: return 1f;
            }
        }

        private static int GetPriority(SfxType type)
        {
            switch (type)
            {
                case SfxType.PlayerHurt:
                case SfxType.PlayerDeath:
                    return 16;
                case SfxType.BossRoar:
                case SfxType.BossHeavySlam:
                case SfxType.FireballLaunch:
                case SfxType.FireballHit:
                    return 32;
                case SfxType.PowerStrike:
                case SfxType.Parry:
                case SfxType.Attack:
                case SfxType.AttackAlt:
                case SfxType.Dash:
                case SfxType.Jump:
                case SfxType.JumpAlt:
                    return 64;
                case SfxType.EnemyHit:
                case SfxType.SlimeAttack:
                case SfxType.GoblinAttack:
                case SfxType.EnemyDeath:
                    return 96;
                case SfxType.Pickup:
                case SfxType.SellCoin:
                case SfxType.CryptoTrade:
                case SfxType.Victory:
                case SfxType.GameOver:
                    return 128;
                default:
                    return 160;
            }
        }

        private static float GetMinDebounce(SfxType type)
        {
            switch (type)
            {
                case SfxType.EnemyHit: return 0.055f;
                case SfxType.PlayerHurt: return 0.12f;
                case SfxType.Pickup: return 0.06f;
                case SfxType.PanelOpen:
                case SfxType.PanelClose: return 0.08f;
                default: return 0.045f;
            }
        }

        private void BuildProceduralFallbacks()
        {
            clips[(int)SfxType.Jump] = CreateTone("sfx_jump", 0.14f, 280f, 620f, false);
            clips[(int)SfxType.JumpAlt] = CreateTone("sfx_jump_alt", 0.14f, 320f, 680f, false);
            clips[(int)SfxType.Attack] = CreateTone("sfx_attack", 0.10f, 520f, 180f, true);
            clips[(int)SfxType.AttackAlt] = CreateTone("sfx_attack_alt", 0.10f, 560f, 200f, true);
            clips[(int)SfxType.EnemyHit] = CreateTone("sfx_hit", 0.10f, 220f, 95f, true);
            clips[(int)SfxType.EnemyDeath] = CreateTone("sfx_death", 0.22f, 340f, 75f, true);
            clips[(int)SfxType.Pickup] = CreateArpeggio("sfx_pickup", new[] { 587f, 880f }, 0.065f);
            clips[(int)SfxType.SellCoin] = CreateArpeggio("sfx_sell", new[] { 659f, 880f, 1175f }, 0.065f);
            clips[(int)SfxType.CryptoTrade] = CreateArpeggio("sfx_crypto", new[] { 523f, 659f, 784f, 1046f }, 0.055f);
            clips[(int)SfxType.PlayerHurt] = CreateTone("sfx_hurt", 0.18f, 190f, 80f, true);
            clips[(int)SfxType.UiClick] = CreateTone("sfx_click", 0.05f, 760f, 840f, false);
            clips[(int)SfxType.Error] = CreateTone("sfx_error", 0.16f, 180f, 130f, false);
            clips[(int)SfxType.Dash] = CreateTone("sfx_dash", 0.14f, 640f, 260f, true);
            clips[(int)SfxType.PowerStrike] = CreateTone("sfx_power_strike", 0.24f, 440f, 110f, true);
            clips[(int)SfxType.SlimeAttack] = CreateTone("sfx_slime_atk", 0.14f, 320f, 140f, true);
            clips[(int)SfxType.GoblinAttack] = CreateTone("sfx_goblin_atk", 0.16f, 480f, 210f, true);
            clips[(int)SfxType.FireballLaunch] = CreateTone("sfx_fireball_launch", 0.24f, 360f, 160f, true);
            clips[(int)SfxType.FireballHit] = CreateTone("sfx_fireball_hit", 0.22f, 160f, 65f, true);
            clips[(int)SfxType.BossRoar] = CreateTone("sfx_boss_roar", 0.35f, 190f, 72f, true);
            clips[(int)SfxType.BossHeavySlam] = CreateTone("sfx_boss_slam", 0.30f, 140f, 52f, true);
            clips[(int)SfxType.PlayerDeath] = CreateArpeggio("sfx_player_death", new[] { 330f, 262f, 196f, 131f }, 0.09f);
            clips[(int)SfxType.Victory] = CreateArpeggio("sfx_victory", new[] { 523f, 659f, 784f, 1046f, 1318f }, 0.085f);
            clips[(int)SfxType.GameOver] = CreateArpeggio("sfx_gameover", new[] { 392f, 349f, 311f, 261f }, 0.12f);
            clips[(int)SfxType.PanelOpen] = CreateArpeggio("sfx_panel_open", new[] { 520f, 740f }, 0.04f);
            clips[(int)SfxType.PanelClose] = CreateArpeggio("sfx_panel_close", new[] { 680f, 460f }, 0.04f);
            clips[(int)SfxType.Parry] = CreateArpeggio("sfx_parry_deflect", new[] { 1046f, 1568f, 2093f }, 0.045f);
        }

        private static AudioClip CreateTone(string name, float duration, float startFreq, float endFreq, bool addNoise)
        {
            const int sampleRate = 22050;
            int count = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
            float[] data = new float[count];
            float phase = 0f;
            var rng = new System.Random(name.GetHashCode());

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float freq = Mathf.Lerp(startFreq, endFreq, t);
                phase += (2f * Mathf.PI * freq) / sampleRate;
                float wave = Mathf.Sign(Mathf.Sin(phase)) * 0.22f;
                if (addNoise)
                {
                    wave = wave * 0.65f + ((float)rng.NextDouble() * 2f - 1f) * 0.16f;
                }
                float env = 1f - t;
                data[i] = wave * env;
            }

            var clip = AudioClip.Create(name, count, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateArpeggio(string name, float[] freqs, float noteDuration)
        {
            const int sampleRate = 22050;
            int perNote = Mathf.Max(1, Mathf.RoundToInt(sampleRate * noteDuration));
            int total = perNote * freqs.Length;
            float[] data = new float[total];

            for (int n = 0; n < freqs.Length; n++)
            {
                float phase = 0f;
                for (int i = 0; i < perNote; i++)
                {
                    float t = i / (float)perNote;
                    phase += (2f * Mathf.PI * freqs[n]) / sampleRate;
                    float env = 1f - t * 0.7f;
                    data[n * perNote + i] = Mathf.Sin(phase) * 0.25f * env;
                }
            }

            var clip = AudioClip.Create(name, total, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
