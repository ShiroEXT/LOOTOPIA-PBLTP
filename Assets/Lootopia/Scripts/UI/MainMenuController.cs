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
        private bool settingsPadTabActive;
        private InputAction menuBackAction;
        private InputAction menuPrevTabAction;
        private InputAction menuNextTabAction;

        public bool IsSettingsOpen => settingsOverlay != null && settingsOverlay.activeSelf;
        public bool IsCreditsOpen => creditsOverlay != null && creditsOverlay.activeSelf;
        public bool IsExitConfirmOpen => exitConfirmOverlay != null && exitConfirmOverlay.activeSelf;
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

            if (volumeSlider != null)
            {
                volumeSlider.value = masterVolume;
                volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
            }

            if (settingsOverlay != null) settingsOverlay.SetActive(false);
            if (creditsOverlay != null) creditsOverlay.SetActive(false);
            if (exitConfirmOverlay != null) exitConfirmOverlay.SetActive(false);
            if (loadingLabelText != null) loadingLabelText.gameObject.SetActive(false);
            SetSettingsTab(false);
        }

        private void Start()
        {
            LootopiaInputManager.EnsureEventSystemUIActions();
            RefreshLocalizedUI();
            SelectMainMenuDefaultButton(playButton);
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
                if (IsSettingsOpen)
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
            if (IsExitConfirmOpen)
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

            // Settings Tabs & Controller UI
            if (settingsTabGeneralText != null) settingsTabGeneralText.text = LootopiaLocalization.Get("settings_tab_main_general");
            if (settingsTabControllerText != null) settingsTabControllerText.text = LootopiaLocalization.Get("settings_tab_controller");
            if (padResetText != null) padResetText.text = LootopiaLocalization.Get("pad_reset_btn");
            RefreshControllerUI();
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
            isTransitioning = true;
            CloseAllSubmenus();
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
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
