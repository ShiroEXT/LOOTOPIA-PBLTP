using UnityEngine;

namespace Lootopia
{
    public enum SfxType
    {
        Jump,
        Attack,
        EnemyHit,
        EnemyDeath,
        Pickup,
        SellCoin,
        CryptoTrade,
        PlayerHurt,
        UiClick,
        Error,
        Dash,
        PowerStrike
    }

    public class SoundEffectsManager : MonoBehaviour
    {
        private const string PrefVolumeKey = "Lootopia_MasterVolume";
        private const string PrefSfxEnabledKey = "Lootopia_SfxEnabled";

        [Header("External UI Audio")]
        [SerializeField] private AudioClip uiClickClip;
        [SerializeField, Range(0f, 1f)] private float uiClickVolume = 0.72f;

        private AudioSource source;
        private AudioClip[] clips;

        public float MasterVolume { get; private set; } = 0.7f;
        public bool SfxEnabled { get; private set; } = true;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            if (source == null)
            {
                source = gameObject.AddComponent<AudioSource>();
            }
            source.playOnAwake = false;
            source.spatialBlend = 0f;

            MasterVolume = PlayerPrefs.GetFloat(PrefVolumeKey, 0.7f);
            SfxEnabled = PlayerPrefs.GetInt(PrefSfxEnabledKey, 1) == 1;
            AudioListener.volume = MasterVolume;

            BuildProceduralClips();
            if (uiClickClip != null)
            {
                clips[(int)SfxType.UiClick] = uiClickClip;
                UIClickAudioSystem.Instance?.SetClickClip(uiClickClip);
            }
            UIClickAudioSystem.Instance?.SetSfxEnabled(SfxEnabled);
            UIClickAudioSystem.Instance?.SetClickVolume(uiClickVolume);
        }

        public void SetMasterVolume(float volume)
        {
            MasterVolume = Mathf.Clamp01(volume);
            AudioListener.volume = MasterVolume;
            PlayerPrefs.SetFloat(PrefVolumeKey, MasterVolume);
            PlayerPrefs.Save();
        }

        public void SetSfxEnabled(bool enabled)
        {
            SfxEnabled = enabled;
            UIClickAudioSystem.Instance?.SetSfxEnabled(enabled);
            PlayerPrefs.SetInt(PrefSfxEnabledKey, enabled ? 1 : 0);
            PlayerPrefs.Save();
        }

        public void Play(SfxType type, float volumeScale = 1f)
        {
            if (!SfxEnabled) return;
            if (type == SfxType.UiClick && UIClickAudioSystem.Instance != null)
            {
                UIClickAudioSystem.Instance.PlayClick(volumeScale);
                return;
            }
            if (source == null || clips == null) return;
            int idx = (int)type;
            if (idx < 0 || idx >= clips.Length || clips[idx] == null) return;
            float vol = type == SfxType.UiClick ? Mathf.Clamp01(volumeScale * uiClickVolume) : Mathf.Clamp01(volumeScale);
            source.PlayOneShot(clips[idx], vol);
        }

        private void BuildProceduralClips()
        {
            clips = new AudioClip[12];
            clips[(int)SfxType.Jump] = CreateTone("sfx_jump", 0.14f, 280f, 620f, false);
            clips[(int)SfxType.Attack] = CreateTone("sfx_attack", 0.10f, 520f, 180f, true);
            clips[(int)SfxType.EnemyHit] = CreateTone("sfx_hit", 0.10f, 220f, 95f, true);
            clips[(int)SfxType.EnemyDeath] = CreateTone("sfx_death", 0.22f, 340f, 75f, true);
            clips[(int)SfxType.Pickup] = CreateArpeggio("sfx_pickup", new[] { 587f, 880f }, 0.07f);
            clips[(int)SfxType.SellCoin] = CreateArpeggio("sfx_sell", new[] { 659f, 880f, 1175f }, 0.065f);
            clips[(int)SfxType.CryptoTrade] = CreateArpeggio("sfx_crypto", new[] { 523f, 659f, 784f, 1046f }, 0.055f);
            clips[(int)SfxType.PlayerHurt] = CreateTone("sfx_hurt", 0.18f, 190f, 80f, true);
            clips[(int)SfxType.UiClick] = CreateTone("sfx_click", 0.05f, 760f, 840f, false);
            clips[(int)SfxType.Error] = CreateTone("sfx_error", 0.16f, 180f, 130f, false);
            clips[(int)SfxType.Dash] = CreateTone("sfx_dash", 0.14f, 640f, 260f, true);
            clips[(int)SfxType.PowerStrike] = CreateTone("sfx_power_strike", 0.24f, 440f, 110f, true);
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
                float wave = Mathf.Sign(Mathf.Sin(phase)) * 0.25f;
                if (addNoise)
                {
                    wave = wave * 0.65f + ((float)rng.NextDouble() * 2f - 1f) * 0.18f;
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
                    data[n * perNote + i] = Mathf.Sin(phase) * 0.28f * env;
                }
            }

            var clip = AudioClip.Create(name, total, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
