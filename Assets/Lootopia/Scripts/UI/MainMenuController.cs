using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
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
        [SerializeField] private GameObject mainButtonsContainer;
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

        [Header("Settings Tabs & Controller Settings")]
        [SerializeField] private Button settingsTabGeneralButton;
        [SerializeField] private Button settingsTabControllerButton;
        [SerializeField] private Image settingsTabGeneralBg;
        [SerializeField] private Image settingsTabControllerBg;
        [SerializeField] private TextMeshProUGUI settingsTabGeneralText;
        [SerializeField] private TextMeshProUGUI settingsTabControllerText;
        [SerializeField] private GameObject settingsGeneralContainer;
        [SerializeField] private GameObject settingsControllerContainer;
        [SerializeField] private TextMeshProUGUI padStatusText;
        [SerializeField] private Button padVibrationButton;
        [SerializeField] private Image padVibrationBg;
        [SerializeField] private TextMeshProUGUI padVibrationText;
        [SerializeField] private Button padDeadzoneButton;
        [SerializeField] private TextMeshProUGUI padDeadzoneText;
        [SerializeField] private Button padSensitivityButton;
        [SerializeField] private TextMeshProUGUI padSensitivityText;
        [SerializeField] private Button[] padRebindButtons = new Button[4];
        [SerializeField] private Image[] padRebindIcons = new Image[4];
        [SerializeField] private TextMeshProUGUI[] padRebindTexts = new TextMeshProUGUI[4];
        [SerializeField] private Button padResetButton;
        [SerializeField] private TextMeshProUGUI padResetText;

        [Header("Controller Prompt Footer")]
        [SerializeField] private GameObject menuPadFooter;
        [SerializeField] private Image menuPadConfirmIcon;
        [SerializeField] private Image menuPadBackIcon;
        [SerializeField] private TextMeshProUGUI menuPadFooterText;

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

        [Header("Nickname Input Modal (Before Play)")]
        [SerializeField] private GameObject nicknameOverlay;
        [SerializeField] private TextMeshProUGUI nicknameTitleText;
        [SerializeField] private TextMeshProUGUI nicknameSubtitleText;
        [SerializeField] private TMP_InputField nicknameInputField;
        [SerializeField] private TextMeshProUGUI nicknamePlaceholderText;
        [SerializeField] private TextMeshProUGUI nicknameErrorText;
        [SerializeField] private Button nicknameStartButton;
        [SerializeField] private Button nicknameCancelButton;
        [SerializeField] private TextMeshProUGUI nicknameStartText;
        [SerializeField] private TextMeshProUGUI nicknameCancelText;

        [Header("Embedded Global Leaderboard Panel")]
        [SerializeField] private RectTransform leaderboardPanelRect;
        [SerializeField] private CanvasGroup leaderboardPanelGroup;
        [SerializeField] private TextMeshProUGUI leaderboardTitleText;
        [SerializeField] private TextMeshProUGUI leaderboardColRankText;
        [SerializeField] private TextMeshProUGUI leaderboardColNickText;
        [SerializeField] private TextMeshProUGUI leaderboardColLumenText;
        [SerializeField] private Button leaderboardRefreshButton;
        [SerializeField] private TextMeshProUGUI leaderboardRefreshText;
        [SerializeField] private GameObject leaderboardRowsRoot;
        [SerializeField] private GameObject[] lbRowObjects = new GameObject[10];
        [SerializeField] private Image[] lbRowBackgrounds = new Image[10];
        [SerializeField] private TextMeshProUGUI[] lbRankTexts = new TextMeshProUGUI[10];
        [SerializeField] private TextMeshProUGUI[] lbNickTexts = new TextMeshProUGUI[10];
        [SerializeField] private TextMeshProUGUI[] lbScoreTexts = new TextMeshProUGUI[10];
        [SerializeField] private GameObject lbStateBox;
        [SerializeField] private TextMeshProUGUI lbStateText;
        [SerializeField] private TextMeshProUGUI lbPendingQueueText;
        [SerializeField] private GameObject lbOutsideTop10Box;
        [SerializeField] private TextMeshProUGUI lbOutsideTop10Text;
        [SerializeField] private Button lbPersonalResetButton;
        [SerializeField] private TextMeshProUGUI lbPersonalResetText;

        [Header("Personal Reset Confirmation Dialog")]
        [SerializeField] private GameObject personalResetOverlay;
        [SerializeField] private TextMeshProUGUI personalResetTitleText;
        [SerializeField] private TextMeshProUGUI personalResetBodyText;
        [SerializeField] private Button personalResetYesButton;
        [SerializeField] private Button personalResetCancelButton;
        [SerializeField] private TextMeshProUGUI personalResetYesText;
        [SerializeField] private TextMeshProUGUI personalResetCancelText;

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
        private static readonly Color Rank1Color = new Color32(248, 211, 134, 255);
        private static readonly Color Rank2Color = new Color32(204, 238, 246, 255);
        private static readonly Color Rank3Color = new Color32(245, 198, 158, 255);
        private static readonly Color RowEvenColor = new Color32(255, 249, 235, 255);
        private static readonly Color RowOddColor = new Color32(240, 234, 248, 255);
        private static readonly Color RowSelfTint = new Color32(194, 245, 224, 255);

        private float masterVolume = 0.7f;
        private bool sfxEnabled = true;
        private bool isFullscreen = true;
        private int resolutionIndex = 2; // 1920x1080 default
        private int qualityLevel;
        private bool isTransitioning;
        private bool settingsPadTabActive;
        private InputAction menuBackAction;
        private InputAction menuPrevTabAction;
        private InputAction menuNextTabAction;
        private LeaderboardFetchResult cachedLeaderboardResult;
        private string personalResetFeedbackMessage;

        public bool IsSettingsOpen => settingsOverlay != null && settingsOverlay.activeSelf;
        public bool IsCreditsOpen => creditsOverlay != null && creditsOverlay.activeSelf;
        public bool IsExitConfirmOpen => exitConfirmOverlay != null && exitConfirmOverlay.activeSelf;
        public bool IsNicknameOpen => nicknameOverlay != null && nicknameOverlay.activeSelf;
        public bool IsPersonalResetOpen => personalResetOverlay != null && personalResetOverlay.activeSelf;
        public bool IsControllerSettingsTabActive => settingsPadTabActive;
        public bool IsTransitioning => isTransitioning;
        public int ResolutionIndex => resolutionIndex;
        public int QualityLevelIndex => qualityLevel;
        public bool IsFullscreenSetting => isFullscreen;

        private void Awake()
        {
            Time.timeScale = 1f;
            LootopiaLocalization.EnsureInitialized();
            LootopiaInputManager.EnsureInstance();
            if (GetComponent<ControllerFocusHighlight>() == null)
            {
                gameObject.AddComponent<ControllerFocusHighlight>();
            }
            if (mainButtonsContainer == null && playButton != null && playButton.transform.parent != null)
            {
                mainButtonsContainer = playButton.transform.parent.gameObject;
            }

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

            BindButton(settingsTabGeneralButton, () => SetSettingsTab(false));
            BindButton(settingsTabControllerButton, () => SetSettingsTab(true));
            BindButton(padVibrationButton, OnPadVibrationClicked);
            BindButton(padDeadzoneButton, OnPadDeadzoneClicked);
            BindButton(padSensitivityButton, OnPadSensitivityClicked);
            BindButton(padResetButton, OnPadResetClicked);
            if (padRebindButtons != null)
            {
                for (int i = 0; i < padRebindButtons.Length && i < 4; i++)
                {
                    int actIdx = i;
                    BindButton(padRebindButtons[i], () => OnPadRebindClicked((RebindableGamepadAction)actIdx));
                }
            }

            BindButton(creditsBackButton, OnCreditsBackClicked);

            BindButton(exitYesButton, OnExitConfirmYes);
            BindButton(exitCancelButton, OnExitConfirmCancel);

            BindButton(nicknameStartButton, () => OnNicknameConfirmStart());
            BindButton(nicknameCancelButton, OnNicknameCancel);
            if (nicknameInputField != null)
            {
                nicknameInputField.characterLimit = LeaderboardManager.MaxNicknameLength;
                nicknameInputField.onValueChanged.AddListener(OnNicknameValueChanged);
                nicknameInputField.onSubmit.AddListener(_ => OnNicknameConfirmStart());
            }

            BindButton(leaderboardRefreshButton, OnLeaderboardRefreshClicked);
            BindButton(lbPersonalResetButton, OnPersonalResetClicked);
            BindButton(personalResetYesButton, OnPersonalResetConfirmYes);
            BindButton(personalResetCancelButton, OnPersonalResetConfirmCancel);

            if (volumeSlider != null)
            {
                volumeSlider.value = masterVolume;
                volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
            }

            if (settingsOverlay != null) settingsOverlay.SetActive(false);
            if (creditsOverlay != null) creditsOverlay.SetActive(false);
            if (exitConfirmOverlay != null) exitConfirmOverlay.SetActive(false);
            if (nicknameOverlay != null) nicknameOverlay.SetActive(false);
            if (personalResetOverlay != null) personalResetOverlay.SetActive(false);
            if (loadingLabelText != null) loadingLabelText.gameObject.SetActive(false);
            SetSettingsTab(false);
        }

        private void Start()
        {
            LootopiaInputManager.EnsureEventSystemUIActions();
            var lb = LeaderboardManager.EnsureInstance();
            lb.OnLeaderboardUpdated += HandleLeaderboardUpdated;
            lb.OnPendingQueueChanged += HandlePendingQueueChanged;

            RefreshLocalizedUI();
            SelectMainMenuDefaultButton(playButton);
            if (leaderboardPanelRect != null)
            {
                StartCoroutine(AnimateLeaderboardEntranceRoutine());
            }
            RequestLeaderboardRefresh();
            if (fadeOverlayGroup != null)
            {
                StartCoroutine(FadeInRoutine());
            }
        }

        private void OnEnable()
        {
            menuBackAction = new InputAction("MenuBack", InputActionType.Button);
            menuBackAction.AddBinding("<Keyboard>/escape");
            menuBackAction.AddBinding("<Gamepad>/buttonEast");
            menuBackAction.Enable();

            menuPrevTabAction = new InputAction("MenuPrevTab", InputActionType.Button, "<Gamepad>/leftShoulder");
            menuNextTabAction = new InputAction("MenuNextTab", InputActionType.Button, "<Gamepad>/rightShoulder");
            menuPrevTabAction.Enable();
            menuNextTabAction.Enable();

            LootopiaLocalization.OnLanguageChanged += HandleLanguageChanged;
            LootopiaInputManager.OnActiveDeviceChanged += HandleActiveDeviceChanged;
            LootopiaInputManager.OnBindingsChanged += RefreshLocalizedUI;
            LootopiaInputManager.OnControllerSettingsChanged += RefreshLocalizedUI;
            RefreshLocalizedUI();
        }

        private void OnDisable()
        {
            menuBackAction?.Dispose();
            menuPrevTabAction?.Dispose();
            menuNextTabAction?.Dispose();
            LootopiaLocalization.OnLanguageChanged -= HandleLanguageChanged;
            LootopiaInputManager.OnActiveDeviceChanged -= HandleActiveDeviceChanged;
            LootopiaInputManager.OnBindingsChanged -= RefreshLocalizedUI;
            LootopiaInputManager.OnControllerSettingsChanged -= RefreshLocalizedUI;
        }

        private void Update()
        {
            if (isTransitioning) return;
            var im = LootopiaInputManager.Instance;
            if (im != null && im.IsRebinding) return;

            if (im != null && im.IsUsingController)
            {
                EnsureActiveMenuSelection();
            }

            if (IsSettingsOpen &&
                ((menuPrevTabAction != null && menuPrevTabAction.WasPressedThisFrame()) ||
                 (menuNextTabAction != null && menuNextTabAction.WasPressedThisFrame())))
            {
                UIClickAudioSystem.PlayGlobalClick();
                SetSettingsTab(!settingsPadTabActive);
                SelectSettingsDefaultControl();
                return;
            }

            if (menuBackAction != null && menuBackAction.WasPressedThisFrame())
            {
                if (IsNicknameOpen)
                {
                    UIClickAudioSystem.PlayGlobalClick();
                    OnNicknameCancel();
                }
                else if (IsPersonalResetOpen)
                {
                    UIClickAudioSystem.PlayGlobalClick();
                    OnPersonalResetConfirmCancel();
                }
                else if (IsSettingsOpen)
                {
                    UIClickAudioSystem.PlayGlobalClick();
                    OnSettingsBackClicked();
                }
                else if (IsCreditsOpen)
                {
                    UIClickAudioSystem.PlayGlobalClick();
                    OnCreditsBackClicked();
                }
                else if (IsExitConfirmOpen)
                {
                    UIClickAudioSystem.PlayGlobalClick();
                    OnExitConfirmCancel();
                }
            }
        }

        private void HandleActiveDeviceChanged(InputDeviceFamily _)
        {
            RefreshControllerUI();
            if (LootopiaInputManager.Instance != null && LootopiaInputManager.Instance.IsUsingController)
            {
                EnsureActiveMenuSelection();
            }
        }

        private void SelectMainMenuDefaultButton(Button preferred)
        {
            GameObject container = mainButtonsContainer != null ? mainButtonsContainer : gameObject;
            LootopiaInputManager.SelectFirstInteractable(container, preferred != null ? preferred : playButton);
        }

        private void SelectSettingsDefaultControl()
        {
            if (settingsOverlay == null) return;
            Selectable pref = settingsPadTabActive
                ? (Selectable)padVibrationButton
                : (Selectable)langIdButton;
            GameObject container = settingsPadTabActive && settingsControllerContainer != null
                ? settingsControllerContainer
                : (settingsGeneralContainer != null ? settingsGeneralContainer : settingsOverlay);
            LootopiaInputManager.SelectFirstInteractable(container, pref);
        }

        private void EnsureActiveMenuSelection()
        {
            if (IsNicknameOpen)
            {
                LootopiaInputManager.EnsureValidSelectionInContainer(nicknameOverlay, nicknameStartButton);
            }
            else if (IsPersonalResetOpen)
            {
                LootopiaInputManager.EnsureValidSelectionInContainer(personalResetOverlay, personalResetCancelButton);
            }
            else if (IsExitConfirmOpen)
            {
                LootopiaInputManager.EnsureValidSelectionInContainer(exitConfirmOverlay, exitCancelButton);
            }
            else if (IsCreditsOpen)
            {
                LootopiaInputManager.EnsureValidSelectionInContainer(creditsOverlay, creditsBackButton);
            }
            else if (IsSettingsOpen)
            {
                LootopiaInputManager.EnsureValidSelectionInContainer(settingsOverlay,
                    settingsPadTabActive ? (Selectable)padVibrationButton : langIdButton);
            }
            else
            {
                GameObject container = mainButtonsContainer != null ? mainButtonsContainer : gameObject;
                LootopiaInputManager.EnsureValidSelectionInContainer(container, playButton);
            }
        }

        private void OnDestroy()
        {
            if (volumeSlider != null) volumeSlider.onValueChanged.RemoveListener(OnVolumeChanged);
            if (nicknameInputField != null) nicknameInputField.onValueChanged.RemoveListener(OnNicknameValueChanged);
            if (LeaderboardManager.Instance != null)
            {
                LeaderboardManager.Instance.OnLeaderboardUpdated -= HandleLeaderboardUpdated;
                LeaderboardManager.Instance.OnPendingQueueChanged -= HandlePendingQueueChanged;
            }
        }

        private static void BindButton(Button btn, UnityEngine.Events.UnityAction action)
        {
            if (btn == null) return;
            UIButtonClickSfx.Attach(btn);
            MenuButtonPolish.Attach(btn);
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

            // Credits submenu (real project credits only)
            if (creditsTitleText != null) creditsTitleText.text = LootopiaLocalization.Get("credits_title");
            if (creditsBodyText != null) creditsBodyText.text = LootopiaLocalization.Get("credits_body_real");
            if (creditsBackText != null) creditsBackText.text = LootopiaLocalization.Get("menu_back");

            // Exit confirmation dialog
            if (exitConfirmTitleText != null) exitConfirmTitleText.text = LootopiaLocalization.Get("exit_confirm_title");
            if (exitConfirmBodyText != null) exitConfirmBodyText.text = LootopiaLocalization.Get("exit_confirm_body");
            if (exitYesText != null) exitYesText.text = LootopiaLocalization.Get("exit_yes");
            if (exitCancelText != null) exitCancelText.text = LootopiaLocalization.Get("exit_cancel");

            // Nickname modal
            if (nicknameTitleText != null) nicknameTitleText.text = LootopiaLocalization.Get("nick_title");
            if (nicknameSubtitleText != null) nicknameSubtitleText.text = LootopiaLocalization.Get("nick_subtitle");
            if (nicknamePlaceholderText != null) nicknamePlaceholderText.text = LootopiaLocalization.Get("nick_placeholder");
            if (nicknameStartText != null) nicknameStartText.text = LootopiaLocalization.Get("nick_start_btn");
            if (nicknameCancelText != null) nicknameCancelText.text = LootopiaLocalization.Get("exit_cancel");

            // Global Leaderboard & Personal Reset dialog
            if (leaderboardTitleText != null) leaderboardTitleText.text = LootopiaLocalization.Get("lb_title");
            if (leaderboardColRankText != null) leaderboardColRankText.text = LootopiaLocalization.Get("lb_col_rank");
            if (leaderboardColNickText != null) leaderboardColNickText.text = LootopiaLocalization.Get("lb_col_nick");
            if (leaderboardColLumenText != null) leaderboardColLumenText.text = LootopiaLocalization.Get("lb_col_lumen");
            if (leaderboardRefreshText != null) leaderboardRefreshText.text = LootopiaLocalization.Get("lb_refresh");
            if (lbPersonalResetText != null) lbPersonalResetText.text = LootopiaLocalization.Get("lb_personal_reset_btn");

            if (personalResetTitleText != null) personalResetTitleText.text = LootopiaLocalization.Get("lb_personal_reset_title");
            if (personalResetBodyText != null) personalResetBodyText.text = LootopiaLocalization.Get("lb_personal_reset_body");
            if (personalResetYesText != null) personalResetYesText.text = LootopiaLocalization.Get("exit_yes");
            if (personalResetCancelText != null) personalResetCancelText.text = LootopiaLocalization.Get("exit_cancel");

            // Settings Tabs & Controller UI
            if (settingsTabGeneralText != null) settingsTabGeneralText.text = LootopiaLocalization.Get("settings_tab_main_general");
            if (settingsTabControllerText != null) settingsTabControllerText.text = LootopiaLocalization.Get("settings_tab_controller");
            if (padResetText != null) padResetText.text = LootopiaLocalization.Get("pad_reset_btn");
            RefreshControllerUI();
            RenderLeaderboardUI(cachedLeaderboardResult);
        }

        public void SetSettingsTab(bool showController)
        {
            settingsPadTabActive = showController;
            if (settingsGeneralContainer != null) settingsGeneralContainer.SetActive(!showController);
            if (settingsControllerContainer != null) settingsControllerContainer.SetActive(showController);

            if (settingsTabGeneralBg != null && activeTabSprite != null && inactiveTabSprite != null)
            {
                settingsTabGeneralBg.sprite = !showController ? activeTabSprite : inactiveTabSprite;
            }
            if (settingsTabControllerBg != null && activeTabSprite != null && inactiveTabSprite != null)
            {
                settingsTabControllerBg.sprite = showController ? activeTabSprite : inactiveTabSprite;
            }
            if (settingsTabGeneralText != null) settingsTabGeneralText.color = !showController ? InkLight : InkDark;
            if (settingsTabControllerText != null) settingsTabControllerText.color = showController ? InkLight : InkDark;

            RefreshControllerUI();
        }

        private void RefreshControllerUI()
        {
            var im = LootopiaInputManager.Instance;
            bool usingPad = im != null && im.IsUsingController;
            InputDeviceFamily fam = usingPad
                ? im.ActiveDeviceFamily
                : (im != null && im.CurrentGamepad != null ? LootopiaInputManager.ClassifyGamepad(im.CurrentGamepad) : InputDeviceFamily.Xbox);

            if (menuPadFooter != null)
            {
                menuPadFooter.SetActive(usingPad);
                if (usingPad)
                {
                    if (menuPadConfirmIcon != null) menuPadConfirmIcon.sprite = ControllerPromptIcons.GetButtonIcon("buttonSouth", fam);
                    if (menuPadBackIcon != null) menuPadBackIcon.sprite = ControllerPromptIcons.GetButtonIcon("buttonEast", fam);
                    if (menuPadFooterText != null)
                    {
                        string aLbl = ControllerPromptIcons.GetButtonLabel("buttonSouth", fam);
                        string bLbl = ControllerPromptIcons.GetButtonLabel("buttonEast", fam);
                        menuPadFooterText.text = LootopiaLocalization.Format("menu_pad_footer", aLbl, bLbl);
                    }
                }
            }

            if (im == null) return;

            if (padStatusText != null) padStatusText.text = im.GetConnectedControllerStatusText();
            if (padVibrationText != null)
            {
                padVibrationText.text = LootopiaLocalization.Get(im.VibrationEnabled ? "pad_vibration_on" : "pad_vibration_off");
                padVibrationText.color = InkDark;
            }
            if (padVibrationBg != null && sfxOnSprite != null && sfxOffSprite != null)
            {
                padVibrationBg.sprite = im.VibrationEnabled ? sfxOnSprite : sfxOffSprite;
            }
            if (padDeadzoneText != null)
            {
                padDeadzoneText.text = LootopiaLocalization.Format("pad_deadzone", Mathf.RoundToInt(im.StickDeadzone * 100f));
            }
            if (padSensitivityText != null)
            {
                padSensitivityText.text = LootopiaLocalization.Format("pad_sensitivity", Mathf.RoundToInt(im.StickSensitivity * 100f));
            }

            string[] actKeys = { "pad_act_jump", "pad_act_attack", "pad_act_power", "pad_act_dash" };
            for (int i = 0; i < 4; i++)
            {
                var act = (RebindableGamepadAction)i;
                string actName = LootopiaLocalization.Get(actKeys[i]);
                if (padRebindIcons != null && i < padRebindIcons.Length && padRebindIcons[i] != null)
                {
                    padRebindIcons[i].sprite = ControllerPromptIcons.GetButtonIcon(im.GetBindingControlName(act), fam);
                    padRebindIcons[i].enabled = padRebindIcons[i].sprite != null;
                }
                if (padRebindTexts != null && i < padRebindTexts.Length && padRebindTexts[i] != null)
                {
                    bool waiting = im.IsRebinding && im.PendingRebindAction == act;
                    string btnLbl = ControllerPromptIcons.GetButtonLabel(im.GetBindingControlName(act), fam);
                    padRebindTexts[i].text = waiting
                        ? LootopiaLocalization.Format("pad_rebinding_wait", actName)
                        : LootopiaLocalization.Format("pad_rebind_fmt", actName, btnLbl);
                }
            }
        }

        public void OnPlayClicked()
        {
            if (isTransitioning) return;
            if (nicknameOverlay != null)
            {
                OpenNicknameModal();
                return;
            }
            BeginGameplayTransition();
        }

        public void OpenNicknameModal()
        {
            if (isTransitioning || nicknameOverlay == null) return;
            CloseAllSubmenus();
            var lb = LeaderboardManager.EnsureInstance();
            if (nicknameInputField != null)
            {
                nicknameInputField.text = lb.PlayerNickname ?? string.Empty;
            }
            if (nicknameErrorText != null)
            {
                nicknameErrorText.text = string.Empty;
                nicknameErrorText.gameObject.SetActive(false);
            }
            nicknameOverlay.SetActive(true);
            RefreshLocalizedUI();
            StartCoroutine(AnimateOverlayInRoutine(nicknameOverlay));
            if (nicknameInputField != null && (LootopiaInputManager.Instance == null || !LootopiaInputManager.Instance.IsUsingController))
            {
                nicknameInputField.Select();
                nicknameInputField.ActivateInputField();
            }
            else
            {
                LootopiaInputManager.SelectFirstInteractable(nicknameOverlay, nicknameStartButton);
            }
        }

        private void OnNicknameValueChanged(string current)
        {
            if (nicknameErrorText == null) return;
            if (string.IsNullOrEmpty(current) || LeaderboardManager.ValidateNickname(current, out _))
            {
                nicknameErrorText.gameObject.SetActive(false);
            }
        }

        public bool OnNicknameConfirmStart()
        {
            if (isTransitioning) return false;
            string raw = nicknameInputField != null ? nicknameInputField.text : string.Empty;
            if (!LeaderboardManager.EnsureInstance().TrySetNickname(raw, out string errKey))
            {
                if (nicknameErrorText != null)
                {
                    nicknameErrorText.text = LootopiaLocalization.Get(errKey);
                    nicknameErrorText.gameObject.SetActive(true);
                }
                return false;
            }

            if (nicknameOverlay != null) nicknameOverlay.SetActive(false);
            BeginGameplayTransition();
            return true;
        }

        public void OnNicknameCancel()
        {
            if (nicknameOverlay != null) nicknameOverlay.SetActive(false);
            SelectMainMenuDefaultButton(playButton);
        }

        public void BeginGameplayTransition()
        {
            if (isTransitioning) return;
            isTransitioning = true;
            CloseAllSubmenus();
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            StartCoroutine(LoadCityWithFadeRoutine());
        }

        public void RequestLeaderboardRefresh()
        {
            personalResetFeedbackMessage = string.Empty;
            ShowLeaderboardLoadingState();
            LeaderboardManager.EnsureInstance().RefreshLeaderboard(HandleLeaderboardUpdated);
        }

        private void OnLeaderboardRefreshClicked()
        {
            RequestLeaderboardRefresh();
        }

        private void HandleLeaderboardUpdated(LeaderboardFetchResult result)
        {
            cachedLeaderboardResult = result;
            RenderLeaderboardUI(result);
        }

        private void HandlePendingQueueChanged(int _)
        {
            RenderLeaderboardUI(cachedLeaderboardResult);
        }

        private void ShowLeaderboardLoadingState()
        {
            if (leaderboardRowsRoot != null) leaderboardRowsRoot.SetActive(false);
            if (lbOutsideTop10Box != null) lbOutsideTop10Box.SetActive(false);
            if (lbStateBox != null) lbStateBox.SetActive(true);
            if (lbStateText != null) lbStateText.text = LootopiaLocalization.Get("lb_loading");
        }

        public void RenderLeaderboardUI(LeaderboardFetchResult result)
        {
            var lb = LeaderboardManager.Instance;
            int pending = lb != null ? lb.PendingSubmissionCount : 0;

            if (lbPendingQueueText != null)
            {
                bool showPending = pending > 0 || !string.IsNullOrEmpty(personalResetFeedbackMessage);
                lbPendingQueueText.gameObject.SetActive(showPending);
                if (!string.IsNullOrEmpty(personalResetFeedbackMessage))
                {
                    lbPendingQueueText.text = personalResetFeedbackMessage;
                }
                else if (pending > 0)
                {
                    lbPendingQueueText.text = LootopiaLocalization.Format("lb_pending_queue", pending);
                }
            }

            if (lb != null && lb.IsFetching && result == null)
            {
                ShowLeaderboardLoadingState();
                return;
            }

            if (result == null)
            {
                if (leaderboardRowsRoot != null) leaderboardRowsRoot.SetActive(false);
                if (lbOutsideTop10Box != null) lbOutsideTop10Box.SetActive(false);
                if (lbStateBox != null) lbStateBox.SetActive(true);
                if (lbStateText != null) lbStateText.text = LootopiaLocalization.Get("lb_err_not_configured");
                return;
            }

            if (!result.Success)
            {
                if (leaderboardRowsRoot != null) leaderboardRowsRoot.SetActive(false);
                if (lbOutsideTop10Box != null) lbOutsideTop10Box.SetActive(false);
                if (lbStateBox != null) lbStateBox.SetActive(true);
                if (lbStateText != null)
                {
                    lbStateText.text = !result.IsBackendConfigured
                        ? LootopiaLocalization.Get("lb_err_not_configured")
                        : (result.IsOffline ? LootopiaLocalization.Get("lb_err_offline") : result.ErrorMessage);
                }
                return;
            }

            if (result.TopEntries == null || result.TopEntries.Count == 0)
            {
                if (leaderboardRowsRoot != null) leaderboardRowsRoot.SetActive(false);
                if (lbOutsideTop10Box != null) lbOutsideTop10Box.SetActive(false);
                if (lbStateBox != null) lbStateBox.SetActive(true);
                if (lbStateText != null) lbStateText.text = LootopiaLocalization.Get("lb_empty");
                return;
            }

            if (lbStateBox != null) lbStateBox.SetActive(false);
            if (leaderboardRowsRoot != null) leaderboardRowsRoot.SetActive(true);

            string myId = lb != null ? lb.PlayerId : string.Empty;
            int count = Mathf.Min(10, result.TopEntries.Count);
            for (int i = 0; i < lbRowObjects.Length; i++)
            {
                if (lbRowObjects[i] == null) continue;
                bool active = i < count;
                lbRowObjects[i].SetActive(active);
                if (!active) continue;

                var entry = result.TopEntries[i];
                int rank = entry.rank > 0 ? entry.rank : (i + 1);
                bool isSelf = !string.IsNullOrEmpty(myId) && entry.playerId == myId;

                if (lbRowBackgrounds != null && i < lbRowBackgrounds.Length && lbRowBackgrounds[i] != null)
                {
                    if (rank == 1) lbRowBackgrounds[i].color = Rank1Color;
                    else if (rank == 2) lbRowBackgrounds[i].color = Rank2Color;
                    else if (rank == 3) lbRowBackgrounds[i].color = Rank3Color;
                    else if (isSelf) lbRowBackgrounds[i].color = RowSelfTint;
                    else lbRowBackgrounds[i].color = (i % 2 == 0) ? RowEvenColor : RowOddColor;
                }

                if (lbRankTexts != null && i < lbRankTexts.Length && lbRankTexts[i] != null)
                {
                    lbRankTexts[i].text = rank <= 3 ? $"<b>#{rank}</b>" : $"#{rank}";
                }
                if (lbNickTexts != null && i < lbNickTexts.Length && lbNickTexts[i] != null)
                {
                    lbNickTexts[i].text = isSelf ? $"<b>{entry.nickname}</b>" : entry.nickname;
                }
                if (lbScoreTexts != null && i < lbScoreTexts.Length && lbScoreTexts[i] != null)
                {
                    lbScoreTexts[i].text = $"{entry.finalLumenBalance:0.##} LMN";
                }
            }

            bool showOutside = result.CurrentPlayerEntry != null && result.CurrentPlayerEntry.rank > 10;
            if (lbOutsideTop10Box != null) lbOutsideTop10Box.SetActive(showOutside);
            if (showOutside && lbOutsideTop10Text != null)
            {
                lbOutsideTop10Text.text = LootopiaLocalization.Format(
                    "lb_player_outside",
                    result.CurrentPlayerEntry.rank,
                    result.CurrentPlayerEntry.nickname,
                    result.CurrentPlayerEntry.finalLumenBalance);
            }
        }

        public void OnPersonalResetClicked()
        {
            if (isTransitioning || personalResetOverlay == null) return;
            CloseAllSubmenus();
            personalResetOverlay.SetActive(true);
            RefreshLocalizedUI();
            StartCoroutine(AnimateOverlayInRoutine(personalResetOverlay));
            LootopiaInputManager.SelectFirstInteractable(personalResetOverlay, personalResetCancelButton);
        }

        public void OnPersonalResetConfirmYes()
        {
            if (personalResetOverlay != null) personalResetOverlay.SetActive(false);
            LeaderboardManager.EnsureInstance().RequestPersonalReset(res =>
            {
                personalResetFeedbackMessage = res != null && res.Success
                    ? LootopiaLocalization.Get("lb_personal_reset_done")
                    : LootopiaLocalization.Get("lb_personal_reset_offline");
                RenderLeaderboardUI(cachedLeaderboardResult);
            });
            SelectMainMenuDefaultButton(playButton);
        }

        public void OnPersonalResetConfirmCancel()
        {
            if (personalResetOverlay != null) personalResetOverlay.SetActive(false);
            SelectMainMenuDefaultButton(playButton);
        }

        private IEnumerator AnimateOverlayInRoutine(GameObject overlay)
        {
            if (overlay == null || overlay.transform.childCount == 0) yield break;
            var windowTf = overlay.transform.GetChild(0);
            float t = 0f;
            const float dur = 0.16f;
            while (t < dur && overlay.activeSelf)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / dur);
                float s = Mathf.Lerp(0.92f, 1.0f, 1f - (1f - k) * (1f - k));
                windowTf.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            if (windowTf != null) windowTf.localScale = Vector3.one;
        }

        private IEnumerator AnimateLeaderboardEntranceRoutine()
        {
            if (leaderboardPanelRect == null) yield break;
            Vector2 targetPos = leaderboardPanelRect.anchoredPosition;
            Vector2 startPos = targetPos + new Vector2(44f, 0f);
            float t = 0f;
            const float dur = 0.34f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float k = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / dur), 3f);
                leaderboardPanelRect.anchoredPosition = Vector2.Lerp(startPos, targetPos, k);
                if (leaderboardPanelGroup != null) leaderboardPanelGroup.alpha = k;
                yield return null;
            }
            leaderboardPanelRect.anchoredPosition = targetPos;
            if (leaderboardPanelGroup != null) leaderboardPanelGroup.alpha = 1f;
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
            if (!IsSettingsOpen && !IsCreditsOpen && !IsExitConfirmOpen)
            {
                SelectMainMenuDefaultButton(playButton);
            }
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
                StartCoroutine(AnimateOverlayInRoutine(settingsOverlay));
                SelectSettingsDefaultControl();
            }
        }

        public void OnSettingsBackClicked()
        {
            LootopiaInputManager.Instance?.CancelInteractiveRebind();
            if (settingsOverlay != null) settingsOverlay.SetActive(false);
            SelectMainMenuDefaultButton(settingsButton);
        }

        public void OnCreditsClicked()
        {
            if (isTransitioning) return;
            CloseAllSubmenus();
            if (creditsOverlay != null)
            {
                creditsOverlay.SetActive(true);
                RefreshLocalizedUI();
                StartCoroutine(AnimateOverlayInRoutine(creditsOverlay));
                LootopiaInputManager.SelectFirstInteractable(creditsOverlay, creditsBackButton);
            }
        }

        public void OnCreditsBackClicked()
        {
            if (creditsOverlay != null) creditsOverlay.SetActive(false);
            SelectMainMenuDefaultButton(creditsButton);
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
                StartCoroutine(AnimateOverlayInRoutine(exitConfirmOverlay));
                LootopiaInputManager.SelectFirstInteractable(exitConfirmOverlay, exitCancelButton);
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
            SelectMainMenuDefaultButton(quitButton);
        }

        public void CloseAllSubmenus()
        {
            LootopiaInputManager.Instance?.CancelInteractiveRebind();
            if (settingsOverlay != null) settingsOverlay.SetActive(false);
            if (creditsOverlay != null) creditsOverlay.SetActive(false);
            if (exitConfirmOverlay != null) exitConfirmOverlay.SetActive(false);
            if (nicknameOverlay != null) nicknameOverlay.SetActive(false);
            if (personalResetOverlay != null) personalResetOverlay.SetActive(false);
        }

        private void OnPadVibrationClicked()
        {
            var im = LootopiaInputManager.EnsureInstance();
            im.SetVibrationEnabled(!im.VibrationEnabled);
            RefreshControllerUI();
        }

        private void OnPadDeadzoneClicked()
        {
            LootopiaInputManager.EnsureInstance().CycleDeadzone();
            RefreshControllerUI();
        }

        private void OnPadSensitivityClicked()
        {
            LootopiaInputManager.EnsureInstance().CycleSensitivity();
            RefreshControllerUI();
        }

        private void OnPadRebindClicked(RebindableGamepadAction action)
        {
            int idx = (int)action;
            Button targetBtn = (padRebindButtons != null && idx >= 0 && idx < padRebindButtons.Length) ? padRebindButtons[idx] : null;
            LootopiaInputManager.EnsureInstance().StartInteractiveRebind(action, () =>
            {
                RefreshControllerUI();
                if (targetBtn != null && IsSettingsOpen)
                {
                    LootopiaInputManager.SelectFirstInteractable(settingsControllerContainer != null ? settingsControllerContainer : settingsOverlay, targetBtn);
                }
            });
            RefreshControllerUI();
        }

        private void OnPadResetClicked()
        {
            LootopiaInputManager.EnsureInstance().ResetControllerBindings();
            RefreshControllerUI();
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
