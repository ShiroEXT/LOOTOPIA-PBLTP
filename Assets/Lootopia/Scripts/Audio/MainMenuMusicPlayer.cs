using UnityEngine;

namespace Lootopia
{
    /// <summary>
    /// Single-instance, non-overlapping ambient background music player for the Main Menu.
    /// Uses a soft procedural pastel-city chiptune loop when no external BGM clip is assigned,
    /// respects AudioListener.volume (Master Volume), and stops cleanly on scene unload.
    /// </summary>
    [DisallowMultipleComponent]
    public class MainMenuMusicPlayer : MonoBehaviour
    {
        [SerializeField] private AudioClip bgmClip;
        [SerializeField, Range(0f, 0.5f)] private float bgmVolume = 0.16f;

        private static MainMenuMusicPlayer activeInstance;
        private AudioSource musicSource;
        private AudioClip proceduralClip;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            activeInstance = null;
        }

        private void Awake()
        {
            if (activeInstance != null && activeInstance != this)
            {
                Destroy(this);
                return;
            }
            activeInstance = this;

            musicSource = GetComponent<AudioSource>();
            if (musicSource == null)
            {
                musicSource = gameObject.AddComponent<AudioSource>();
            }
            musicSource.playOnAwake = false;
            musicSource.loop = true;
            musicSource.spatialBlend = 0f;
            musicSource.priority = 180;
            ApplyBgmVolume(PlayerPrefs.GetFloat(SoundEffectsManager.PrefBgmVolumeKey, 0.65f));
            SoundEffectsManager.OnBgmVolumeChanged += ApplyBgmVolume;

            if (bgmClip == null)
            {
                proceduralClip = BuildCozyCityLoop();
                musicSource.clip = proceduralClip;
            }
            else
            {
                musicSource.clip = bgmClip;
            }
        }

        private void Start()
        {
            if (musicSource != null && musicSource.clip != null && !musicSource.isPlaying)
            {
                musicSource.Play();
            }
        }

        private void OnDisable()
        {
            if (musicSource != null && musicSource.isPlaying)
            {
                musicSource.Stop();
            }
        }

        private void ApplyBgmVolume(float normalizedBgm)
        {
            if (musicSource != null)
            {
                musicSource.volume = Mathf.Clamp01(bgmVolume * Mathf.Clamp01(normalizedBgm));
            }
        }

        private void OnDestroy()
        {
            SoundEffectsManager.OnBgmVolumeChanged -= ApplyBgmVolume;
            if (musicSource != null && musicSource.isPlaying)
            {
                musicSource.Stop();
            }
            if (proceduralClip != null)
            {
                Destroy(proceduralClip);
                proceduralClip = null;
            }
            if (activeInstance == this)
            {
                activeInstance = null;
            }
        }

        private static AudioClip BuildCozyCityLoop()
        {
            // Warm, gentle 8-second Cmaj7 -> Am7 -> Fmaj7 -> G6 pastel-city arpeggio loop (seamless)
            const int sampleRate = 22050;
            const float loopDuration = 8.0f;
            int totalSamples = Mathf.RoundToInt(sampleRate * loopDuration);
            float[] data = new float[totalSamples];

            float[][] chords =
            {
                new[] { 261.63f, 329.63f, 392.00f, 493.88f }, // Cmaj7
                new[] { 220.00f, 261.63f, 329.63f, 392.00f }, // Am7
                new[] { 174.61f, 220.00f, 261.63f, 329.63f }, // Fmaj7
                new[] { 196.00f, 246.94f, 293.66f, 329.63f }  // G6
            };

            const float stepSec = 0.25f; // 16th/8th gentle pulse (32 steps = 8.0s)
            int samplesPerStep = Mathf.RoundToInt(sampleRate * stepSec);

            for (int step = 0; step < 32; step++)
            {
                int chordIdx = step / 8;
                float[] chord = chords[chordIdx];
                float arpFreq = chord[step % 4] * 2f;
                float bassFreq = chord[0] * 0.5f;

                int start = step * samplesPerStep;
                for (int i = 0; i < samplesPerStep && (start + i) < totalSamples; i++)
                {
                    float tLocal = i / (float)samplesPerStep;
                    float tGlobal = (start + i) / (float)sampleRate;

                    // Soft triangle-like melody pluck
                    float env = Mathf.Sin(Mathf.Clamp01(tLocal * 8f) * Mathf.PI * 0.5f) * Mathf.Exp(-tLocal * 2.8f);
                    float mel = (Mathf.Sin(2f * Mathf.PI * arpFreq * tGlobal) +
                                 0.30f * Mathf.Sin(2f * Mathf.PI * arpFreq * 2f * tGlobal)) * 0.20f * env;

                    // Warm pad bass root
                    float bass = Mathf.Sin(2f * Mathf.PI * bassFreq * tGlobal) * 0.14f;

                    data[start + i] = Mathf.Clamp(mel + bass, -0.6f, 0.6f);
                }
            }

            // Tiny crossfade at loop seam so zero pop/click occurs
            const int fadeLen = 256;
            for (int i = 0; i < fadeLen; i++)
            {
                float k = i / (float)fadeLen;
                data[i] *= k;
                data[totalSamples - 1 - i] *= k;
            }

            var clip = AudioClip.Create("Lootopia_MainMenu_BGM", totalSamples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
