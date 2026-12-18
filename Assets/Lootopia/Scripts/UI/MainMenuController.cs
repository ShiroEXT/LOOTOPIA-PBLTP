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

        [Header("Main Menu Buttons")]
        [SerializeField] private Button playButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button quitButton;

        [Header("Main Menu Localized Labels")]
        [SerializeField] private TextMeshProUGUI subtitleText;
        [SerializeField] private TextMeshProUGUI playLabelText;
        [SerializeField] private TextMeshProUGUI settingsLabelText;
        [SerializeField] private TextMeshProUGUI quitLabelText;
        [SerializeField] private TextMeshProUGUI versionLabelText;

        [Header("Main Menu Settings Panel")]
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
        [SerializeField] private Button settingsBackButton;
        [SerializeField] private TextMeshProUGUI settingsBackText;

        [Header("Button Theme Sprites")]
        [SerializeField] private Sprite activeTabSprite;
        [SerializeField] private Sprite inactiveTabSprite;
        [SerializeField] private Sprite sfxOnSprite;
        [SerializeField] private Sprite sfxOffSprite;

        private static readonly Color InkDark = new Color32(34, 30, 66, 255);
        private static readonly Color InkLight = new Color32(255, 254, 230, 255);

        private float masterVolume = 0.7f;
        private bool sfxEnabled = true;

        private void Awake()
        {
            LootopiaLocalization.EnsureInitialized();
            masterVolume = PlayerPrefs.GetFloat(PrefVolumeKey, 0.7f);
            sfxEnabled = PlayerPrefs.GetInt(PrefSfxEnabledKey, 1) == 1;
            AudioListener.volume = Mathf.Clamp01(masterVolume);

            if (playButton != null)
            {
                UIButtonClickSfx.Attach(playButton);
                playButton.onClick.AddListener(OnPlayClicked);
            }
            if (settingsButton != null)
            {
                UIButtonClickSfx.Attach(settingsButton);
                settingsButton.onClick.AddListener(OnSettingsClicked);
            }
            if (quitButton != null)
            {
                UIButtonClickSfx.Attach(quitButton);
                quitButton.onClick.AddListener(OnQuitClicked);
            }
            if (langIdButton != null)
            {
                UIButtonClickSfx.Attach(langIdButton);
                langIdButton.onClick.AddListener(() => SelectLanguage(GameLanguage.Indonesian));
            }
            if (langEnButton != null)
            {
                UIButtonClickSfx.Attach(langEnButton);
                langEnButton.onClick.AddListener(() => SelectLanguage(GameLanguage.English));
            }
            if (volumeSlider != null)
            {
                volumeSlider.value = masterVolume;
                volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
            }
            if (sfxToggleButton != null)
            {
                UIButtonClickSfx.Attach(sfxToggleButton);
                sfxToggleButton.onClick.AddListener(OnSfxToggleClicked);
            }
            if (settingsBackButton != null)
            {
                UIButtonClickSfx.Attach(settingsBackButton);
                settingsBackButton.onClick.AddListener(OnSettingsBackClicked);
            }

            if (settingsOverlay != null)
            {
                settingsOverlay.SetActive(false);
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
            if (playButton != null) playButton.onClick.RemoveListener(OnPlayClicked);
            if (settingsButton != null) settingsButton.onClick.RemoveListener(OnSettingsClicked);
            if (quitButton != null) quitButton.onClick.RemoveListener(OnQuitClicked);
            if (volumeSlider != null) volumeSlider.onValueChanged.RemoveListener(OnVolumeChanged);
            if (sfxToggleButton != null) sfxToggleButton.onClick.RemoveListener(OnSfxToggleClicked);
            if (settingsBackButton != null) settingsBackButton.onClick.RemoveListener(OnSettingsBackClicked);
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
            if (quitLabelText != null) quitLabelText.text = LootopiaLocalization.Get("menu_exit");
            if (versionLabelText != null) versionLabelText.text = LootopiaLocalization.Get("menu_version");

            if (settingsTitleText != null) settingsTitleText.text = LootopiaLocalization.Get("settings_title");
            if (languageHeadingText != null) languageHeadingText.text = LootopiaLocalization.Get("settings_language");
            if (langIdText != null) langIdText.text = LootopiaLocalization.Get("settings_lang_id");
            if (langEnText != null) langEnText.text = LootopiaLocalization.Get("settings_lang_en");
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
        }

        public void OnPlayClicked()
        {
            UIClickAudioSystem.PlayGlobalClick();
            SceneManager.LoadScene(LootopiaScenes.City);
        }

        public void OnSettingsClicked()
        {
            if (settingsOverlay != null)
            {
                settingsOverlay.SetActive(true);
                RefreshLocalizedUI();
            }
        }

        public void OnSettingsBackClicked()
        {
            if (settingsOverlay != null)
            {
                settingsOverlay.SetActive(false);
            }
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

        public void OnQuitClicked()
        {
            UIClickAudioSystem.PlayGlobalClick();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
