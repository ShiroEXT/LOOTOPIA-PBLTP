using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Lootopia
{
    /// <summary>
    /// Centralized, scene-persistent UI Click SFX manager.
    /// Uses a single 2D AudioSource across all scenes to play the official UI click clip
    /// without creating per-button AudioSources, without overlapping duplicate triggers,
    /// and without interrupting BGM or gameplay audio.
    /// </summary>
    public class UIClickAudioSystem : MonoBehaviour
    {
        public const string DefaultClipAssetPath = "Assets/Audio/SFX/SFX UI.wav";
        private const string PrefVolumeKey = "Lootopia_MasterVolume";
        private const string PrefSfxEnabledKey = "Lootopia_SfxEnabled";

        public static UIClickAudioSystem Instance { get; private set; }

        [Header("UI Click Audio")]
        [SerializeField] private AudioClip uiClickClip;
        [SerializeField, Range(0f, 1f)] private float clickVolume = 0.72f;
        [SerializeField, Range(0.01f, 0.2f)] private float minTriggerInterval = 0.04f;

        private AudioSource uiSource;
        private float lastPlayUnscaledTime = -10f;
        private bool sfxEnabled = true;

        public AudioClip ClickClip => uiClickClip;
        public float ClickVolume => clickVolume;
        public bool SfxEnabled => sfxEnabled;
        public int PlayCount { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                if (Instance.uiClickClip == null && uiClickClip != null)
                {
                    Instance.uiClickClip = uiClickClip;
                }
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            EnsureAudioSource();
            SyncFromPreferences();
            AttachToActiveSceneButtons();
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            SyncFromPreferences();
            AttachToActiveSceneButtons();
        }

        private void EnsureAudioSource()
        {
            uiSource = GetComponent<AudioSource>();
            if (uiSource == null)
            {
                uiSource = gameObject.AddComponent<AudioSource>();
            }
            uiSource.playOnAwake = false;
            uiSource.loop = false;
            uiSource.spatialBlend = 0f;
            uiSource.ignoreListenerPause = true;
            uiSource.priority = 64;
        }

        public void SyncFromPreferences()
        {
            float masterVol = PlayerPrefs.GetFloat(PrefVolumeKey, 0.7f);
            sfxEnabled = PlayerPrefs.GetInt(PrefSfxEnabledKey, 1) == 1;
            AudioListener.volume = Mathf.Clamp01(masterVol);
        }

        public void SetSfxEnabled(bool enabled)
        {
            sfxEnabled = enabled;
        }

        public void SetClickClip(AudioClip clip)
        {
            if (clip != null)
            {
                uiClickClip = clip;
            }
        }

        public void SetClickVolume(float volume)
        {
            clickVolume = Mathf.Clamp01(volume);
        }

        public void ResetPlayCount()
        {
            PlayCount = 0;
            lastPlayUnscaledTime = -10f;
        }

        /// <summary>
        /// Plays a single UI click sound using the shared AudioSource.
        /// Guards against double triggers within the same click frame/window.
        /// </summary>
        public bool PlayClick(float volumeScale = 1f)
        {
            if (!sfxEnabled || uiClickClip == null) return false;

            float now = Time.unscaledTime;
            if (now - lastPlayUnscaledTime < minTriggerInterval)
            {
                return false;
            }

            if (uiSource == null) EnsureAudioSource();
            if (uiSource == null) return false;

            lastPlayUnscaledTime = now;
            float vol = Mathf.Clamp01(clickVolume * Mathf.Clamp01(volumeScale));
            uiSource.PlayOneShot(uiClickClip, vol);
            PlayCount++;
            return true;
        }

        public static bool PlayGlobalClick(float volumeScale = 1f)
        {
            if (Instance != null)
            {
                return Instance.PlayClick(volumeScale);
            }
            var gsm = GameStateManager.Instance;
            if (gsm != null && gsm.Sfx != null)
            {
                gsm.Sfx.Play(SfxType.UiClick, volumeScale);
                return true;
            }
            return false;
        }

        /// <summary>
        /// Safely attaches UIButtonClickSfx to all buttons in the loaded scene without duplicates.
        /// </summary>
        public static void AttachToActiveSceneButtons()
        {
            var buttons = FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < buttons.Length; i++)
            {
                UIButtonClickSfx.Attach(buttons[i]);
            }
        }
    }
}
