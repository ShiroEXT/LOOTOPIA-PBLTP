using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lootopia
{
    public enum BgmTrack
    {
        None = 0,
        MainMenu = 1,
        Gameplay = 2,
        BossArena = 3
    }

    /// <summary>
    /// Single-instance, scene-persistent Background Music manager for Lootopia.
    /// Plays the 3 bundled .ogg BGM tracks from Resources/Audio/BGM with smooth
    /// sequential fade-out -> clip swap -> fade-in transitions so two tracks
    /// never overlap. Fully independent of SFX volume/mute and wired to the
    /// existing SoundEffectsManager BGM volume setting (Lootopia_BgmVolume).
    /// </summary>
    [DisallowMultipleComponent]
    public class LootopiaBgmManager : MonoBehaviour
    {
        private const string ResMainMenu = "Audio/BGM/BGM_MainMenu";
        private const string ResGameplay = "Audio/BGM/BGM_Gameplay";
        private const string ResBossArena = "Audio/BGM/BGM_BossArena";

        private const float BaseBgmGain = 0.42f;
        private const float DefaultFadeOutSec = 0.45f;
        private const float DefaultFadeInSec = 0.60f;

        public static LootopiaBgmManager Instance { get; private set; }

        public BgmTrack CurrentTrack { get; private set; } = BgmTrack.None;
        public bool IsPlaying => musicSource != null && musicSource.isPlaying;
        public string ActiveClipName => (musicSource != null && musicSource.clip != null) ? musicSource.clip.name : string.Empty;
        public float NormalizedBgmVolume => normalizedBgmVolume;
        public int LoadedClipCount { get; private set; }

        private AudioSource musicSource;
        private AudioClip mainMenuClip;
        private AudioClip gameplayClip;
        private AudioClip bossArenaClip;

        private float normalizedBgmVolume = 0.65f;
        private float currentFadeFactor = 0f;
        private bool isFadingOutToOther;
        private Coroutine transitionRoutine;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            EnsureInstance();
        }

        public static LootopiaBgmManager EnsureInstance()
        {
            if (Instance != null) return Instance;
            var existing = FindFirstObjectByType<LootopiaBgmManager>();
            if (existing != null)
            {
                Instance = existing;
                return Instance;
            }

            var go = new GameObject("LootopiaBgmManager");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<LootopiaBgmManager>();
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            musicSource = GetComponent<AudioSource>();
            if (musicSource == null)
            {
                musicSource = gameObject.AddComponent<AudioSource>();
            }
            musicSource.playOnAwake = false;
            musicSource.loop = true;
            musicSource.spatialBlend = 0f;
            musicSource.priority = 180;
            musicSource.volume = 0f;

            LoadClips();

            normalizedBgmVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(SoundEffectsManager.PrefBgmVolumeKey, 0.65f));
            SoundEffectsManager.OnBgmVolumeChanged += HandleBgmVolumeChanged;
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void Start()
        {
            // Ensure the track for the initially active scene begins playing immediately
            if (CurrentTrack == BgmTrack.None)
            {
                PlayForSceneName(SceneManager.GetActiveScene().name);
            }
        }

        private void LoadClips()
        {
            mainMenuClip = Resources.Load<AudioClip>(ResMainMenu);
            gameplayClip = Resources.Load<AudioClip>(ResGameplay);
            bossArenaClip = Resources.Load<AudioClip>(ResBossArena);

            int loaded = 0;
            if (mainMenuClip != null) loaded++;
            if (gameplayClip != null) loaded++;
            if (bossArenaClip != null) loaded++;
            LoadedClipCount = loaded;
        }

        private AudioClip GetClip(BgmTrack track)
        {
            switch (track)
            {
                case BgmTrack.MainMenu: return mainMenuClip;
                case BgmTrack.Gameplay: return gameplayClip;
                case BgmTrack.BossArena: return bossArenaClip;
                default: return null;
            }
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            PlayForSceneName(scene.name);
        }

        private void PlayForSceneName(string sceneName)
        {
            if (sceneName == LootopiaScenes.MainMenu)
            {
                PlayTrack(BgmTrack.MainMenu);
            }
            else if (sceneName == LootopiaScenes.City)
            {
                PlayTrack(BgmTrack.Gameplay);
            }
        }

        public void PlayTrack(BgmTrack track, float fadeOutSec = DefaultFadeOutSec, float fadeInSec = DefaultFadeInSec)
        {
            if (track == BgmTrack.None)
            {
                StopMusic(fadeOutSec);
                return;
            }

            AudioClip targetClip = GetClip(track);
            if (targetClip == null)
            {
                Debug.LogWarning($"[LootopiaBgmManager] Missing AudioClip for track: {track}");
                return;
            }

            // Prevent restarting or duplicating playback when already playing this track (e.g. UI/phone open or reload)
            if (track == CurrentTrack && musicSource != null && musicSource.isPlaying && !isFadingOutToOther)
            {
                return;
            }

            if (transitionRoutine != null)
            {
                StopCoroutine(transitionRoutine);
                transitionRoutine = null;
            }
            transitionRoutine = StartCoroutine(TransitionRoutine(track, targetClip, Mathf.Max(0f, fadeOutSec), Mathf.Max(0f, fadeInSec)));
        }

        public void StopMusic(float fadeOutSec = DefaultFadeOutSec)
        {
            if (transitionRoutine != null)
            {
                StopCoroutine(transitionRoutine);
                transitionRoutine = null;
            }
            transitionRoutine = StartCoroutine(FadeOutAndStopRoutine(Mathf.Max(0f, fadeOutSec)));
        }

        private IEnumerator TransitionRoutine(BgmTrack targetTrack, AudioClip targetClip, float fadeOutSec, float fadeInSec)
        {
            // Sequential fade-out of current track (zero overlap between BGM tracks)
            if (musicSource != null && musicSource.isPlaying && currentFadeFactor > 0.001f)
            {
                isFadingOutToOther = true;
                float startFade = currentFadeFactor;
                float t = 0f;
                while (t < fadeOutSec)
                {
                    t += Time.unscaledDeltaTime;
                    currentFadeFactor = fadeOutSec > 0f ? Mathf.Lerp(startFade, 0f, Mathf.Clamp01(t / fadeOutSec)) : 0f;
                    ApplyVolume();
                    yield return null;
                }
                musicSource.Stop();
            }

            isFadingOutToOther = false;
            currentFadeFactor = 0f;
            CurrentTrack = targetTrack;

            if (musicSource != null)
            {
                musicSource.clip = targetClip;
                musicSource.loop = true;
                musicSource.time = 0f;
                ApplyVolume();
                musicSource.Play();
                Debug.Log($"[LootopiaBgmManager] Playing {targetTrack} ({targetClip.name}, {targetClip.length:F2}s, loaded {LoadedClipCount}/3)");
            }

            // Smooth fade-in of target track
            float inElapsed = 0f;
            while (inElapsed < fadeInSec)
            {
                inElapsed += Time.unscaledDeltaTime;
                currentFadeFactor = fadeInSec > 0f ? Mathf.Clamp01(inElapsed / fadeInSec) : 1f;
                ApplyVolume();
                yield return null;
            }

            currentFadeFactor = 1f;
            ApplyVolume();
            transitionRoutine = null;
        }

        private IEnumerator FadeOutAndStopRoutine(float fadeOutSec)
        {
            isFadingOutToOther = true;
            float startFade = currentFadeFactor;
            float t = 0f;
            while (t < fadeOutSec && musicSource != null && musicSource.isPlaying)
            {
                t += Time.unscaledDeltaTime;
                currentFadeFactor = fadeOutSec > 0f ? Mathf.Lerp(startFade, 0f, Mathf.Clamp01(t / fadeOutSec)) : 0f;
                ApplyVolume();
                yield return null;
            }

            if (musicSource != null)
            {
                musicSource.Stop();
                musicSource.clip = null;
            }
            currentFadeFactor = 0f;
            CurrentTrack = BgmTrack.None;
            isFadingOutToOther = false;
            transitionRoutine = null;
        }

        private void HandleBgmVolumeChanged(float newNormalized)
        {
            normalizedBgmVolume = Mathf.Clamp01(newNormalized);
            ApplyVolume();
        }

        private void ApplyVolume()
        {
            if (musicSource != null)
            {
                musicSource.volume = Mathf.Clamp01(BaseBgmGain * normalizedBgmVolume * currentFadeFactor);
            }
        }

        private void OnDestroy()
        {
            SoundEffectsManager.OnBgmVolumeChanged -= HandleBgmVolumeChanged;
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            if (Instance == this)
            {
                Instance = null;
            }
        }
    }
}
