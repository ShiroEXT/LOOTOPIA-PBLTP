using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Lootopia
{
    public class MainMenuController : MonoBehaviour
    {
        private const string PrefVolumeKey = "Lootopia_MasterVolume";
        private const string PrefSfxEnabledKey = "Lootopia_SfxEnabled";
        private const string PrefFullscreenKey = "Lootopia_Fullscreen";
        private const string PrefResolutionKey = "Lootopia_ResolutionIdx";
        private const string PrefQualityKey = "Lootopia_QualityLevel";

        private static readonly Vector2Int[] SupportedResolutions =
        {
            new Vector2Int(1280, 720),
            new Vector2Int(1600, 900),
            new Vector2Int(1920, 1080),
            new Vector2Int(2560, 1440)
        };

        [Header("Main Menu Buttons (Exactly 4)")]
        [SerializeField] private Button playButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button creditsButton;
        [SerializeField] private Button quitButton;

        [Header("Main Menu Localized Labels")]
        [SerializeField] private TextMeshProUGUI subtitleText;
        [SerializeField] private TextMeshProUGUI playLabelText;
        [SerializeField] private TextMeshProUGUI settingsLabelText;
        [SerializeField] private TextMeshProUGUI creditsLabelText;
        [SerializeField] private TextMeshProUGUI quitLabelText;
        [SerializeField] private TextMeshProUGUI versionLabelText;

        [Header("Settings Submenu")]
        [SerializeField] private GameObject settingsOverlay;
        [SerializeField] private TextMeshProUGUI settingsTitleText;
        [SerializeField] private TextMeshProUGUI languageHeadingText;
        [SerializeField] private Button langIdButton;
        [SerializeField] private Button langEnButton;
        [SerializeField] private Image langIdBg;
        [SerializeField] private Image langEnBg;
        [SerializeField] private TextMeshProUGUI langIdText;
        [SerializeField] private TextMeshProUGUI langEnText;
        [SerializeField] private Slider volumeSlider;
        [SerializeField] private TextMeshProUGUI volumeLabelText;
        [SerializeField] private Button sfxToggleButton;
        [SerializeField] private Image sfxToggleBg;
        [SerializeField] private TextMeshProUGUI sfxToggleText;
        [SerializeField] private TextMeshProUGUI displayHeadingText;
        [SerializeField] private Button fullscreenToggleButton;
        [SerializeField] private Image fullscreenToggleBg;
        [SerializeField] private TextMeshProUGUI fullscreenToggleText;
        [SerializeField] private Button resolutionCycleButton;
        [SerializeField] private TextMeshProUGUI resolutionText;
        [SerializeField] private Button qualityCycleButton;
        [SerializeField] private TextMeshProUGUI qualityText;
        [SerializeField] private Button settingsBackButton;
        [SerializeField] private TextMeshProUGUI settingsBackText;

        [Header("Credits Submenu")]
        [SerializeField] private GameObject creditsOverlay;
        [SerializeField] private TextMeshProUGUI creditsTitleText;
        [SerializeField] private TextMeshProUGUI creditsBodyText;
        [SerializeField] private Button creditsBackButton;
        [SerializeField] private TextMeshProUGUI creditsBackText;

        [Header("Exit Confirmation Dialog")]
        [SerializeField] private GameObject exitConfirmOverlay;
        [SerializeField] private TextMeshProUGUI exitConfirmTitleText;
        [SerializeField] private TextMeshProUGUI exitConfirmBodyText;
        [SerializeField] private TextMeshProUGUI exitNoteText;
        [SerializeField] private Button exitYesButton;
        [SerializeField] private Button exitCancelButton;
        [SerializeField] private TextMeshProUGUI exitYesText;
        [SerializeField] private TextMeshProUGUI exitCancelText;

        [Header("Scene Transition Fade")]
        [SerializeField] private CanvasGroup fadeOverlayGroup;
        [SerializeField] private TextMeshProUGUI loadingLabelText;
        [SerializeField] private float fadeDuration = 0.38f;

        [Header("Button Theme Sprites")]
        [SerializeField] private Sprite activeTabSprite;
        [SerializeField] private Sprite inactiveTabSprite;
        [SerializeField] private Sprite sfxOnSprite;
        [SerializeField] private Sprite sfxOffSprite;

        private static readonly Color InkDark = new Color32(34, 30, 66, 255);
        private static readonly Color InkLight = new Color32(255, 254, 230, 255);

        private float masterVolume = 0.7f;
        private bool sfxEnabled = true;
        private bool isFullscreen = true;
        private int resolutionIndex = 2; // 1920x1080 default
        private int qualityLevel;
        private bool isTransitioning;

        public bool IsSettingsOpen => settingsOverlay != null && settingsOverlay.activeSelf;
        public bool IsCreditsOpen => creditsOverlay != null && creditsOverlay.activeSelf;
        public bool IsExitConfirmOpen => exitConfirmOverlay != null && exitConfirmOverlay.activeSelf;
        public bool IsTransitioning => isTransitioning;
        public int ResolutionIndex => resolutionIndex;
        public int QualityLevelIndex => qualityLevel;
        public bool IsFullscreenSetting => isFullscreen;

        private void Awake()
        {
            Time.timeScale = 1f;
            LootopiaLocalization.EnsureInitialized();

            masterVolume = PlayerPrefs.GetFloat(PrefVolumeKey, 0.7f);
            sfxEnabled = PlayerPrefs.GetInt(PrefSfxEnabledKey, 1) == 1;
            isFullscreen = PlayerPrefs.GetInt(PrefFullscreenKey, Screen.fullScreen ? 1 : 0) == 1;
            resolutionIndex = Mathf.Clamp(PlayerPrefs.GetInt(PrefResolutionKey, 2), 0, SupportedResolutions.Length - 1);
            int maxQ = Mathf.Max(0, QualitySettings.names.Length - 1);
            qualityLevel = Mathf.Clamp(PlayerPrefs.GetInt(PrefQualityKey, QualitySettings.GetQualityLevel()), 0, maxQ);

            AudioListener.volume = Mathf.Clamp01(masterVolume);
            UIClickAudioSystem.Instance?.SetSfxEnabled(sfxEnabled);

            BindButton(playButton, OnPlayClicked);
            BindButton(settingsButton, OnSettingsClicked);
            BindButton(creditsButton, OnCreditsClicked);
            BindButton(quitButton, OnQuitClicked);

            BindButton(langIdButton, () => SelectLanguage(GameLanguage.Indonesian));
            BindButton(langEnButton, () => SelectLanguage(GameLanguage.English));
            BindButton(sfxToggleButton, OnSfxToggleClicked);
            BindButton(fullscreenToggleButton, OnFullscreenToggleClicked);
            BindButton(resolutionCycleButton, OnCycleResolutionClicked);
            BindButton(qualityCycleButton, OnCycleQualityClicked);
            BindButton(settingsBackButton, OnSettingsBackClicked);

            BindButton(creditsBackButton, OnCreditsBackClicked);

            BindButton(exitYesButton, OnExitConfirmYes);
            BindButton(exitCancelButton, OnExitConfirmCancel);

            if (volumeSlider != null)
            {
                volumeSlider.value = masterVolume;
                volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
            }

            if (settingsOverlay != null) settingsOverlay.SetActive(false);
            if (creditsOverlay != null) creditsOverlay.SetActive(false);
            if (exitConfirmOverlay != null) exitConfirmOverlay.SetActive(false);
            if (loadingLabelText != null) loadingLabelText.gameObject.SetActive(false);
        }

        private void Start()
        {
            RefreshLocalizedUI();
            if (fadeOverlayGroup != null)
            {
                StartCoroutine(FadeInRoutine());
            }
        }

        private void OnEnable()
        {
            LootopiaLocalization.OnLanguageChanged += HandleLanguageChanged;
            RefreshLocalizedUI();
        }

        private void OnDisable()
        {
            LootopiaLocalization.OnLanguageChanged -= HandleLanguageChanged;
        }

        private void OnDestroy()
        {
            if (volumeSlider != null) volumeSlider.onValueChanged.RemoveListener(OnVolumeChanged);
        }

        private static void BindButton(Button btn, UnityEngine.Events.UnityAction action)
        {
            if (btn == null) return;
            UIButtonClickSfx.Attach(btn);
            btn.onClick.AddListener(action);
        }

        private void HandleLanguageChanged(GameLanguage _)
        {
            RefreshLocalizedUI();
        }

        public void SelectLanguage(GameLanguage lang)
        {
            LootopiaLocalization.SetLanguage(lang);
            RefreshLocalizedUI();
        }

        public void RefreshLocalizedUI()
        {
            if (subtitleText != null) subtitleText.text = LootopiaLocalization.Get("menu_subtitle");
            if (playLabelText != null) playLabelText.text = LootopiaLocalization.Get("menu_play");
            if (settingsLabelText != null) settingsLabelText.text = LootopiaLocalization.Get("menu_settings");
            if (creditsLabelText != null) creditsLabelText.text = LootopiaLocalization.Get("menu_credits");
            if (quitLabelText != null) quitLabelText.text = LootopiaLocalization.Get("menu_exit");
            if (versionLabelText != null) versionLabelText.text = LootopiaLocalization.Get("menu_version");
            if (loadingLabelText != null) loadingLabelText.text = LootopiaLocalization.Get("menu_loading");

            // Settings submenu
            if (settingsTitleText != null) settingsTitleText.text = LootopiaLocalization.Get("settings_title");
            if (languageHeadingText != null) languageHeadingText.text = LootopiaLocalization.Get("settings_language");
            if (langIdText != null) langIdText.text = LootopiaLocalization.Get("settings_lang_id");
            if (langEnText != null) langEnText.text = LootopiaLocalization.Get("settings_lang_en");
            if (displayHeadingText != null) displayHeadingText.text = LootopiaLocalization.Get("settings_display");
            if (settingsBackText != null) settingsBackText.text = LootopiaLocalization.Get("menu_back");

            bool isId = LootopiaLocalization.CurrentLanguage == GameLanguage.Indonesian;
            if (langIdBg != null && activeTabSprite != null && inactiveTabSprite != null)
            {
                langIdBg.sprite = isId ? activeTabSprite : inactiveTabSprite;
            }
            if (langEnBg != null && activeTabSprite != null && inactiveTabSprite != null)
            {
                langEnBg.sprite = !isId ? activeTabSprite : inactiveTabSprite;
            }
            if (langIdText != null) langIdText.color = isId ? InkLight : InkDark;
            if (langEnText != null) langEnText.color = !isId ? InkLight : InkDark;

            if (volumeLabelText != null)
            {
                volumeLabelText.text = LootopiaLocalization.Format("settings_volume", Mathf.RoundToInt(masterVolume * 100f));
            }
            if (sfxToggleText != null)
            {
                sfxToggleText.text = LootopiaLocalization.Get(sfxEnabled ? "settings_sfx_on" : "settings_sfx_off");
                sfxToggleText.color = InkDark;
            }
            if (sfxToggleBg != null && sfxOnSprite != null && sfxOffSprite != null)
            {
                sfxToggleBg.sprite = sfxEnabled ? sfxOnSprite : sfxOffSprite;
            }
            if (fullscreenToggleText != null)
            {
                fullscreenToggleText.text = LootopiaLocalization.Get(isFullscreen ? "settings_fullscreen_on" : "settings_fullscreen_off");
                fullscreenToggleText.color = InkDark;
            }
            if (fullscreenToggleBg != null && sfxOnSprite != null && sfxOffSprite != null)
            {
                fullscreenToggleBg.sprite = isFullscreen ? sfxOnSprite : sfxOffSprite;
            }
            if (resolutionText != null)
            {
                Vector2Int r = SupportedResolutions[Mathf.Clamp(resolutionIndex, 0, SupportedResolutions.Length - 1)];
                resolutionText.text = LootopiaLocalization.Format("settings_resolution", r.x, r.y);
            }
            if (qualityText != null)
            {
                string[] names = QualitySettings.names;
                string qName = (names != null && names.Length > 0)
                    ? names[Mathf.Clamp(qualityLevel, 0, names.Length - 1)]
                    : "Standard";
                qualityText.text = LootopiaLocalization.Format("settings_quality", qName);
            }

            // Credits submenu
            if (creditsTitleText != null) creditsTitleText.text = LootopiaLocalization.Get("credits_title");
            if (creditsBodyText != null) creditsBodyText.text = LootopiaLocalization.Get("credits_body");
            if (creditsBackText != null) creditsBackText.text = LootopiaLocalization.Get("menu_back");

            // Exit confirmation dialog
            if (exitConfirmTitleText != null) exitConfirmTitleText.text = LootopiaLocalization.Get("exit_confirm_title");
            if (exitConfirmBodyText != null) exitConfirmBodyText.text = LootopiaLocalization.Get("exit_confirm_body");
            if (exitYesText != null) exitYesText.text = LootopiaLocalization.Get("exit_yes");
            if (exitCancelText != null) exitCancelText.text = LootopiaLocalization.Get("exit_cancel");
        }

        public void OnPlayClicked()
        {
            if (isTransitioning) return;
            isTransitioning = true;
            CloseAllSubmenus();
            StartCoroutine(LoadCityWithFadeRoutine());
        }

        private IEnumerator FadeInRoutine()
        {
            fadeOverlayGroup.gameObject.SetActive(true);
            fadeOverlayGroup.alpha = 1f;
            fadeOverlayGroup.blocksRaycasts = true;
            float t = 0f;
            float dur = Mathf.Max(0.15f, fadeDuration);
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                fadeOverlayGroup.alpha = 1f - Mathf.Clamp01(t / dur);
                yield return null;
            }
            fadeOverlayGroup.alpha = 0f;
            fadeOverlayGroup.blocksRaycasts = false;
        }

        private IEnumerator LoadCityWithFadeRoutine()
        {
            if (fadeOverlayGroup != null)
            {
                fadeOverlayGroup.gameObject.SetActive(true);
                fadeOverlayGroup.blocksRaycasts = true;
                if (loadingLabelText != null) loadingLabelText.gameObject.SetActive(true);
                float t = 0f;
                float dur = Mathf.Max(0.2f, fadeDuration);
                while (t < dur)
                {
                    t += Time.unscaledDeltaTime;
                    fadeOverlayGroup.alpha = Mathf.Clamp01(t / dur);
                    yield return null;
                }
                fadeOverlayGroup.alpha = 1f;
            }

            AsyncOperation op = SceneManager.LoadSceneAsync(LootopiaScenes.City);
            while (op != null && !op.isDone)
            {
                yield return null;
            }
        }

        public void OnSettingsClicked()
        {
            if (isTransitioning) return;
            CloseAllSubmenus();
            if (settingsOverlay != null)
            {
                settingsOverlay.SetActive(true);
                RefreshLocalizedUI();
            }
        }

        public void OnSettingsBackClicked()
        {
            if (settingsOverlay != null) settingsOverlay.SetActive(false);
        }

        public void OnCreditsClicked()
        {
            if (isTransitioning) return;
            CloseAllSubmenus();
            if (creditsOverlay != null)
            {
                creditsOverlay.SetActive(true);
                RefreshLocalizedUI();
            }
        }

        public void OnCreditsBackClicked()
        {
            if (creditsOverlay != null) creditsOverlay.SetActive(false);
        }

        public void OnQuitClicked()
        {
            if (isTransitioning) return;
            CloseAllSubmenus();
            if (exitNoteText != null) exitNoteText.gameObject.SetActive(false);
            if (exitConfirmOverlay != null)
            {
                exitConfirmOverlay.SetActive(true);
                RefreshLocalizedUI();
            }
        }

        public void OnExitConfirmYes()
        {
#if UNITY_EDITOR
            if (exitNoteText != null)
            {
                exitNoteText.text = LootopiaLocalization.Get("exit_editor_note");
                exitNoteText.gameObject.SetActive(true);
            }
            Debug.Log("[MainMenu] Exit confirmed (Unity Editor safe mode: Editor not force-stopped).");
#else
            Application.Quit();
#endif
        }

        public void OnExitConfirmCancel()
        {
            if (exitConfirmOverlay != null) exitConfirmOverlay.SetActive(false);
            if (exitNoteText != null) exitNoteText.gameObject.SetActive(false);
        }

        public void CloseAllSubmenus()
        {
            if (settingsOverlay != null) settingsOverlay.SetActive(false);
            if (creditsOverlay != null) creditsOverlay.SetActive(false);
            if (exitConfirmOverlay != null) exitConfirmOverlay.SetActive(false);
        }

        private void OnVolumeChanged(float v)
        {
            masterVolume = Mathf.Clamp01(v);
            AudioListener.volume = masterVolume;
            PlayerPrefs.SetFloat(PrefVolumeKey, masterVolume);
            PlayerPrefs.Save();
            RefreshLocalizedUI();
        }

        private void OnSfxToggleClicked()
        {
            sfxEnabled = !sfxEnabled;
            PlayerPrefs.SetInt(PrefSfxEnabledKey, sfxEnabled ? 1 : 0);
            PlayerPrefs.Save();
            UIClickAudioSystem.Instance?.SetSfxEnabled(sfxEnabled);
            if (sfxEnabled) UIClickAudioSystem.PlayGlobalClick();
            RefreshLocalizedUI();
        }

        public void OnFullscreenToggleClicked()
        {
            isFullscreen = !isFullscreen;
            PlayerPrefs.SetInt(PrefFullscreenKey, isFullscreen ? 1 : 0);
            PlayerPrefs.Save();
#if !UNITY_EDITOR
            Screen.fullScreen = isFullscreen;
#endif
            RefreshLocalizedUI();
        }

        public void OnCycleResolutionClicked()
        {
            resolutionIndex = (resolutionIndex + 1) % SupportedResolutions.Length;
            PlayerPrefs.SetInt(PrefResolutionKey, resolutionIndex);
            PlayerPrefs.Save();
#if !UNITY_EDITOR
            Vector2Int r = SupportedResolutions[resolutionIndex];
            Screen.SetResolution(r.x, r.y, isFullscreen);
#endif
            RefreshLocalizedUI();
        }

        public void OnCycleQualityClicked()
        {
            string[] names = QualitySettings.names;
            if (names == null || names.Length == 0) return;
            qualityLevel = (qualityLevel + 1) % names.Length;
            QualitySettings.SetQualityLevel(qualityLevel, true);
            PlayerPrefs.SetInt(PrefQualityKey, qualityLevel);
            PlayerPrefs.Save();
            RefreshLocalizedUI();
        }
    }
}
