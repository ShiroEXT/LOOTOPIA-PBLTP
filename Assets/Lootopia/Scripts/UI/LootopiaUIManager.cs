using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Lootopia
{
    public class LootopiaUIManager : MonoBehaviour
    {
        [Header("Legacy / Item Sprites")]
        [SerializeField] private Sprite panelSprite;
        [SerializeField] private Sprite lumenIcon;
        [SerializeField] private Sprite heartIcon;
        [SerializeField] private Sprite slimeGelSprite;
        [SerializeField] private Sprite cursedEyeSprite;
        [SerializeField] private Sprite rustyDaggerSprite;
        [SerializeField] private Sprite dragonBloodSprite;

        [Header("Pocket GUI 9-Slice Panels & Buttons")]
        [SerializeField] private Sprite panelCream;
        [SerializeField] private Sprite panelPeach;
        [SerializeField] private Sprite panelGold;
        [SerializeField] private Sprite panelOrange;
        [SerializeField] private Sprite panelPink;
        [SerializeField] private Sprite panelBerry;
        [SerializeField] private Sprite panelCyan;
        [SerializeField] private Sprite panelBlue;
        [SerializeField] private Sprite panelMint;
        [SerializeField] private Sprite panelTeal;
        [SerializeField] private Sprite panelGrey;
        [SerializeField] private Sprite panelNavy;

        [Header("Pocket GUI Inset Cards")]
        [SerializeField] private Sprite cardCream;
        [SerializeField] private Sprite cardPeach;
        [SerializeField] private Sprite cardGold;
        [SerializeField] private Sprite cardCyan;

        [Header("Pocket GUI Controls & Icons")]
        [SerializeField] private Sprite hpFillSprite;
        [SerializeField] private Sprite sliderTrackSprite;
        [SerializeField] private Sprite sliderHandleSprite;
        [SerializeField] private Sprite closeBtnSprite;
        [SerializeField] private Sprite closeBtnHoverSprite;
        [SerializeField] private Sprite iconHeart;
        [SerializeField] private Sprite iconCoin;
        [SerializeField] private Sprite iconBag;
        [SerializeField] private Sprite iconWallet;
        [SerializeField] private Sprite iconExchange;
        [SerializeField] private Sprite iconEdu;
        [SerializeField] private Sprite iconSettings;
        [SerializeField] private Sprite iconExit;
        [SerializeField] private Sprite iconMail;
        [SerializeField] private Sprite iconSkillDash;
        [SerializeField] private Sprite iconSkillPowerStrike;

        // Cohesive Pocket GUI Palette (high-contrast dark indigo ink matching pocket_pal.png)
        private static readonly Color InkDark = new Color32(34, 30, 66, 255);        // #221E42
        private static readonly Color InkMuted = new Color32(68, 66, 104, 255);      // #444268
        private static readonly Color InkLight = new Color32(255, 254, 230, 255);    // #FFFEE6
        private static readonly Color AccentGold = new Color32(248, 211, 134, 255);  // #F8D386
        private static readonly Color AccentCyan = new Color32(128, 223, 223, 255);  // #80DFDF
        private static readonly Color AccentPink = new Color32(255, 173, 189, 255);  // #FFADBD
        private static readonly Color ProfitGreen = new Color32(36, 128, 86, 255);   // #248056
        private static readonly Color LossBerry = new Color32(178, 52, 104, 255);    // #B23468

        // HUD elements (all TMP SDF)
        private readonly Image[] hpHeartIcons = new Image[LootopiaRules.PlayerMaxHp];
        private TextMeshProUGUI livesText;
        private TextMeshProUGUI lumenText;
        private TextMeshProUGUI portfolioText;
        private TextMeshProUGUI newsText;
        private TextMeshProUGUI toastText;
        private Image toastBg;
        private CanvasGroup toastGroup;
        private float toastTimer;

        // Skill HUD elements (Dash 3-charge [Left Shift] & Power Strike [Q]) & Dungeon Progress
        private Image dashSlotBg;
        private Image dashIconImage;
        private Image dashCooldownOverlay;
        private TextMeshProUGUI dashCountdownText;
        private TextMeshProUGUI dashStatusText;
        private TextMeshProUGUI dashChargeCountText;
        private readonly Image[] dashChargePips = new Image[LootopiaRules.DashMaxCharges];
        private TextMeshProUGUI dungeonProgressText;
        private TextMeshProUGUI potionHudText;
        private TextMeshProUGUI walletIncomeBreakdownText;

        // Boss Phase Transition Fade & Intro Overlay
        private CanvasGroup screenFadeGroup;
        private GameObject bossIntroBanner;
        private TextMeshProUGUI bossIntroTitleText;
        private TextMeshProUGUI bossIntroSubText;

        private Image powerSlotBg;
        private Image powerIconImage;
        private Image powerCooldownOverlay;
        private TextMeshProUGUI powerCountdownText;
        private TextMeshProUGUI powerStatusText;
        private TextMeshProUGUI dashKeyBadgeText;
        private Image dashKeyPadIcon;
        private TextMeshProUGUI powerKeyBadgeText;
        private Image powerKeyPadIcon;

        private Image parrySlotBg;
        private Image parryIconImage;
        private Image parryCooldownOverlay;
        private TextMeshProUGUI parryCountdownText;
        private TextMeshProUGUI parryStatusText;

        private static Sprite s_whiteUiSprite;

        // Modal containers
        private GameObject modalBackdrop;
        private CanvasGroup modalBackdropGroup;
        private LootopiaBackgroundBlur backgroundBlur;
        private GameObject inventoryPanel;
        private GameObject walletPanel;
        private GameObject exchangePanel;
        private GameObject educationPanel;
        private GameObject pausePanel;
        private GameObject settingsPanel;
        private GameObject gameOverPanel;
        private GameObject victoryPanel;
        private GameObject bossGatePanel;
        private TextMeshProUGUI bossGatePriceText;
        private Button bossGateBuyBtn;
        private TextMeshProUGUI bossGateBuyBtnText;

        // In-Game Phone UI (GTA V-inspired bottom-right slide-up smartphone)
        private GameObject phonePanel;
        private RectTransform phoneRect;
        private Coroutine phoneAnimRoutine;
        private bool openedAppFromPhone;
        private bool isPhoneVisible;
        private readonly Dictionary<string, Sprite> fullPixelSpriteCache = new Dictionary<string, Sprite>();
        private static readonly Vector2 PhoneShownPos = new Vector2(-24f, 20f);
        private static readonly Vector2 PhoneHiddenPos = new Vector2(-24f, -600f);
        private const float PhoneSlideDuration = 0.22f;

        // Boss HUD Bar (Top-Center retro pixel-art Boss HP bar — shown only during active Boss fight)
        private GameObject bossHudBar;
        private Image bossHudFill;
        private TextMeshProUGUI bossHudNameText;
        private TextMeshProUGUI bossHudHpText;
        private float bossHudDisplayedRatio = 1f;

        // Shop UI (2 Categories: SELL & UPGRADE / BUY — replaces legacy Bag UI, bound to [I])
        private bool shopUpgradeBuyTabActive;
        private Button shopTabSellBtn;
        private Image shopTabSellImg;
        private TextMeshProUGUI shopTabSellText;
        private Button shopTabUpgradeBuyBtn;
        private Image shopTabUpgradeBuyImg;
        private TextMeshProUGUI shopTabUpgradeBuyText;
        private TextMeshProUGUI shopWalletText;
        private GameObject shopSellContainer;
        private GameObject shopUpgradeBuyContainer;

        private int selectedInvIndex;
        private int selectedSellQty = 1;
        private readonly Image[] invListBtnImages = new Image[4];
        private readonly TextMeshProUGUI[] invListBtnTexts = new TextMeshProUGUI[4];
        private Image invDetailIcon;
        private TextMeshProUGUI invDetailNameText;
        private TextMeshProUGUI invDetailQtyText;
        private TextMeshProUGUI invDetailValueText;
        private TextMeshProUGUI invDetailDescText;
        private Button invSellMinusBtn;
        private Button invSellPlusBtn;
        private Button invSellMaxBtn;
        private TextMeshProUGUI invSellQtyText;
        private Button invSellSelectedBtn;
        private TextMeshProUGUI invSellSelectedBtnText;
        private Button invSellAllBtn;
        private TextMeshProUGUI inventorySummaryText;
        private readonly TextMeshProUGUI[] invNameTexts = new TextMeshProUGUI[4];
        private readonly TextMeshProUGUI[] invQtyTexts = new TextMeshProUGUI[4];

        // Shop UPGRADE / BUY controls
        private TextMeshProUGUI shopKeyStatusText;
        private Button shopKeyBuyBtn;
        private TextMeshProUGUI shopKeyBuyBtnText;
        private TextMeshProUGUI shopWeaponDescText;
        private Button shopWeaponUpgradeBtn;
        private TextMeshProUGUI shopWeaponUpgradeBtnText;
        private TextMeshProUGUI shopPotionDescText;
        private Button shopPotionBuyBtn;
        private TextMeshProUGUI shopPotionBuyBtnText;
        private Button shopPotionUseBtn;
        private float lastTradeUnscaledTime = -10f;

        // Wallet KPI texts
        private TextMeshProUGUI walletLumenKpi;
        private TextMeshProUGUI walletPortfolioKpi;
        private TextMeshProUGUI walletNetWorthKpi;
        private TextMeshProUGUI walletHoldingsText;
        private TextMeshProUGUI walletHistoryText;

        // Exchange panel state
        private CryptoSymbol selectedCoin = CryptoSymbol.CRN;
        private TextMeshProUGUI exchangeHeaderText;
        private TextMeshProUGUI exchangeEventText;
        private TextMeshProUGUI exchangeHoldingText;
        private TextMeshProUGUI exchangeChartRangeText;
        private PriceChartGraphic priceChart;
        private readonly TextMeshProUGUI[] coinTabTexts = new TextMeshProUGUI[3];
        private readonly Image[] coinTabImages = new Image[3];
        private Button exchSell05Btn;
        private Button exchSell1Btn;
        private Button exchSellAllBtn;

        // Education panel state
        private int selectedEduTopic;
        private TextMeshProUGUI eduTitleText;
        private TextMeshProUGUI eduBodyText;
        private readonly Image[] eduTabImages = new Image[4];
        private readonly TextMeshProUGUI[] eduTabTexts = new TextMeshProUGUI[4];

        // Settings elements (Language + Master/SFX/BGM Audio)
        private Slider volumeSlider;
        private TextMeshProUGUI volumeLabel;
        private Slider sfxVolumeSlider;
        private TextMeshProUGUI sfxVolumeLabel;
        private Slider bgmVolumeSlider;
        private TextMeshProUGUI bgmVolumeLabel;
        private UIPanelType lastOpenedPanel = UIPanelType.None;
        private TextMeshProUGUI sfxToggleText;
        private Image sfxToggleImage;
        private Image langIdBtnImage;
        private Image langEnBtnImage;
        private TextMeshProUGUI langIdBtnText;
        private TextMeshProUGUI langEnBtnText;
        private readonly List<(TextMeshProUGUI tmp, string key)> localizedLabels = new List<(TextMeshProUGUI, string)>();

        // GameOver & Victory summary texts & animation state
        private GameStateManager gsm;
        private PlayerHealth playerHealth;
        private PlayerController2D playerController;
        private PlayerCombat playerCombat;
        private InputAction invKey;
        private InputAction walletKey;
        private InputAction exchangeKey;
        private InputAction eduKey;
        private InputAction potionKey;
        private InputAction escKey;
        private InputAction padStartKey;
        private InputAction padSelectKey;
        private InputAction padCancelKey;
        private InputAction padPrevTabKey;
        private InputAction padNextTabKey;
        private InputAction padSubPrevKey;
        private InputAction padSubNextKey;
        private TextMeshProUGUI hudInvBtnText;
        private TextMeshProUGUI hudExchBtnText;
        private TextMeshProUGUI hudEduBtnText;
        private TextMeshProUGUI hudPauseBtnText;
        private GameObject modalPadFooter;
        private TextMeshProUGUI modalPadFooterText;
        private Image modalPadConfirmIcon;
        private Image modalPadBackIcon;

        // Gameplay Settings Controller Tab elements
        private Button settingsTabGeneralBtn;
        private Button settingsTabPadBtn;
        private GameObject settingsGeneralContainer;
        private GameObject settingsPadContainer;
        private bool settingsPadTabActive;
        private TextMeshProUGUI padStatusText;
        private Button padVibBtn;
        private Image padVibImg;
        private TextMeshProUGUI padVibText;
        private Button padDeadzoneBtn;
        private TextMeshProUGUI padDeadzoneText;
        private Button padSensBtn;
        private TextMeshProUGUI padSensText;
        private readonly Button[] padRebindBtns = new Button[4];
        private readonly Image[] padRebindIcons = new Image[4];
        private readonly TextMeshProUGUI[] padRebindTexts = new TextMeshProUGUI[4];
        private Button padResetBtn;

        private static readonly UIPanelType[] HubPanels =
        {
            UIPanelType.Inventory,
            UIPanelType.Wallet,
            UIPanelType.Exchange,
            UIPanelType.Education
        };
        private TextMeshProUGUI gameOverSummaryText;
        private TextMeshProUGUI victorySummaryText;
        private TextMeshProUGUI victoryTitleText;
        private Coroutine victoryAnimRoutine;
        private readonly List<RectTransform> victoryGems = new List<RectTransform>();

        public PriceChartGraphic PriceChart => priceChart;

        private static readonly string[] EduTitleKeys = { "edu_t0", "edu_t1", "edu_t2", "edu_t3" };
        private static readonly string[] EduBodyKeys = { "edu_b0", "edu_b1", "edu_b2", "edu_b3" };

        private void OnEnable()
        {
            invKey = new InputAction("ToggleInventory", InputActionType.Button, "<Keyboard>/i");
            walletKey = new InputAction("ToggleWallet", InputActionType.Button, "<Keyboard>/w");
            exchangeKey = new InputAction("ToggleExchange", InputActionType.Button, "<Keyboard>/x");
            eduKey = new InputAction("ToggleEducation", InputActionType.Button, "<Keyboard>/h");
            potionKey = new InputAction("UsePotion", InputActionType.Button);
            potionKey.AddBinding("<Keyboard>/r");
            potionKey.AddBinding("<Gamepad>/dpad/up");
            escKey = new InputAction("TogglePause", InputActionType.Button, "<Keyboard>/escape");

            padStartKey = new InputAction("PadStart", InputActionType.Button, "<Gamepad>/start");
            padSelectKey = new InputAction("PadSelect", InputActionType.Button, "<Gamepad>/select");
            padCancelKey = new InputAction("PadCancel", InputActionType.Button, "<Gamepad>/buttonEast");
            padPrevTabKey = new InputAction("PadPrevTab", InputActionType.Button, "<Gamepad>/leftShoulder");
            padNextTabKey = new InputAction("PadNextTab", InputActionType.Button, "<Gamepad>/rightShoulder");
            padSubPrevKey = new InputAction("PadSubPrev", InputActionType.Button, "<Gamepad>/leftTrigger");
            padSubNextKey = new InputAction("PadSubNext", InputActionType.Button, "<Gamepad>/rightTrigger");

            invKey.Enable();
            walletKey.Enable();
            exchangeKey.Enable();
            eduKey.Enable();
            potionKey.Enable();
            escKey.Enable();
            padStartKey.Enable();
            padSelectKey.Enable();
            padCancelKey.Enable();
            padPrevTabKey.Enable();
            padNextTabKey.Enable();
            padSubPrevKey.Enable();
            padSubNextKey.Enable();
        }

        private void OnDisable()
        {
            invKey?.Dispose();
            walletKey?.Dispose();
            exchangeKey?.Dispose();
            eduKey?.Dispose();
            potionKey?.Dispose();
            escKey?.Dispose();
            padStartKey?.Dispose();
            padSelectKey?.Dispose();
            padCancelKey?.Dispose();
            padPrevTabKey?.Dispose();
            padNextTabKey?.Dispose();
            padSubPrevKey?.Dispose();
            padSubNextKey?.Dispose();
        }

        private void Start()
        {
            LootopiaLocalization.EnsureInitialized();
            LootopiaInputManager.EnsureInstance();
            if (GetComponent<ControllerFocusHighlight>() == null)
            {
                gameObject.AddComponent<ControllerFocusHighlight>();
            }
            gsm = GameStateManager.Instance;
            playerHealth = FindFirstObjectByType<PlayerHealth>();
            playerController = FindFirstObjectByType<PlayerController2D>();
            playerCombat = FindFirstObjectByType<PlayerCombat>();
            var staleHint = transform.Find("ControlsHint");
            if (staleHint != null) Destroy(staleHint.gameObject);

            BuildUI();
            BindEvents();
            RefreshAllUI();
        }

        private void OnDestroy()
        {
            if (gsm != null)
            {
                if (gsm.Inventory != null) gsm.Inventory.OnInventoryChanged -= RefreshAllUI;
                if (gsm.Wallet != null) gsm.Wallet.OnBalanceChanged -= HandleBalanceChanged;
                if (gsm.Market != null)
                {
                    gsm.Market.OnMarketUpdated -= RefreshAllUI;
                    gsm.Market.OnMarketEventTriggered -= HandleMarketEvent;
                }
                if (gsm.UIState != null)
                {
                    gsm.UIState.OnPanelChanged -= HandlePanelChanged;
                    gsm.UIState.OnToastRequested -= ShowToast;
                }
                gsm.OnLivesChanged -= HandleLivesChanged;
                gsm.OnGameStateChanged -= HandleGameStateChanged;
                gsm.OnProgressionChanged -= RefreshAllUI;
                gsm.OnScreenFadeRequested -= HandleScreenFade;
                gsm.OnBossIntroBannerChanged -= HandleBossIntroBanner;
            }
            if (playerHealth != null)
            {
                playerHealth.OnHealthChanged -= HandleHealthChanged;
            }
            LootopiaLocalization.OnLanguageChanged -= HandleLanguageChanged;
            LootopiaInputManager.OnActiveDeviceChanged -= HandleActiveDeviceChanged;
            LootopiaInputManager.OnBindingsChanged -= RefreshAllUI;
            LootopiaInputManager.OnControllerSettingsChanged -= RefreshAllUI;
        }

        private void HandleActiveDeviceChanged(InputDeviceFamily _)
        {
            RefreshAllUI();
            if (gsm != null && gsm.UIState != null && gsm.UIState.ActivePanel != UIPanelType.None)
            {
                EnsureActiveModalSelection(gsm.UIState.ActivePanel);
            }
        }

        private void Update()
        {
            if (gsm == null || gsm.UIState == null) return;

            if (isPhoneVisible)
            {
                UpdatePhoneSafeScale();
            }

            // Lock all hotkeys while in Victory, GameOver, Respawning, Boss Transition, or active Rebinding
            bool rebinding = LootopiaInputManager.Instance != null && LootopiaInputManager.Instance.IsRebinding;
            if (rebinding)
            {
                UpdateSkillCooldownUI();
                return;
            }

            bool endOrRespawn = gsm.CurrentState != GameState.Playing || gsm.IsTransitioningToBoss;
            UIPanelType activePanel = gsm.UIState.ActivePanel;

            // Keep controller focus alive inside any open modal (including Victory & GameOver)
            if (activePanel != UIPanelType.None && LootopiaInputManager.Instance != null && LootopiaInputManager.Instance.IsUsingController)
            {
                EnsureActiveModalSelection(activePanel);
            }

            bool escPressed = escKey != null && escKey.WasPressedThisFrame();
            bool padStartPressed = padStartKey != null && padStartKey.WasPressedThisFrame();
            bool padCancelPressed = activePanel != UIPanelType.None && padCancelKey != null && padCancelKey.WasPressedThisFrame();

            if (!endOrRespawn && (escPressed || padStartPressed || padCancelPressed))
            {
                if (activePanel == UIPanelType.GameOver || activePanel == UIPanelType.Victory) return;
                gsm.Sfx?.Play(SfxType.UiClick);
                LootopiaInputManager.Instance?.SuppressGameplayInputBriefly(0.16f);

                if (escPressed || padStartPressed)
                {
                    // ESC toggles In-Game Phone: closed -> open Phone (slide-up); open Phone or any App -> close all (slide-down)
                    if (activePanel == UIPanelType.None)
                    {
                        openedAppFromPhone = false;
                        gsm.UIState.OpenPanel(UIPanelType.Phone);
                    }
                    else
                    {
                        openedAppFromPhone = false;
                        gsm.UIState.CloseAll();
                    }
                }
                else if (padCancelPressed)
                {
                    // Gamepad B / Back: inside an app opened from Phone -> return to Phone home; otherwise close all
                    if (openedAppFromPhone && activePanel != UIPanelType.Phone && activePanel != UIPanelType.None)
                    {
                        gsm.UIState.OpenPanel(UIPanelType.Phone);
                    }
                    else
                    {
                        openedAppFromPhone = false;
                        gsm.UIState.CloseAll();
                    }
                }
            }
            else if (!endOrRespawn && activePanel == UIPanelType.Settings)
            {
                // LB / RB switches between Audio & Language and Controller tabs inside Settings
                if ((padPrevTabKey != null && padPrevTabKey.WasPressedThisFrame()) ||
                    (padNextTabKey != null && padNextTabKey.WasPressedThisFrame()))
                {
                    gsm.Sfx?.Play(SfxType.UiClick);
                    SetSettingsTab(!settingsPadTabActive);
                    SelectDefaultForPanel(UIPanelType.Settings);
                }
            }
            else if (!endOrRespawn && !gsm.UIState.IsPaused)
            {
                if ((invKey != null && invKey.WasPressedThisFrame()) || (padSelectKey != null && padSelectKey.WasPressedThisFrame()))
                {
                    gsm.Sfx?.Play(SfxType.UiClick);
                    gsm.UIState.TogglePanel(UIPanelType.Inventory);
                }
                else if (padPrevTabKey != null && padPrevTabKey.WasPressedThisFrame())
                {
                    CycleHubPanel(-1);
                }
                else if (padNextTabKey != null && padNextTabKey.WasPressedThisFrame())
                {
                    CycleHubPanel(1);
                }
                else if (activePanel != UIPanelType.None && padSubPrevKey != null && padSubPrevKey.WasPressedThisFrame())
                {
                    CyclePanelSubTab(activePanel, -1);
                }
                else if (activePanel != UIPanelType.None && padSubNextKey != null && padSubNextKey.WasPressedThisFrame())
                {
                    CyclePanelSubTab(activePanel, 1);
                }
                else if (walletKey != null && walletKey.WasPressedThisFrame())
                {
                    if (gsm.UIState.IsGameplayInputBlocked)
                    {
                        gsm.Sfx?.Play(SfxType.UiClick);
                        gsm.UIState.TogglePanel(UIPanelType.Wallet);
                    }
                }
                else if (exchangeKey != null && exchangeKey.WasPressedThisFrame())
                {
                    gsm.Sfx?.Play(SfxType.UiClick);
                    gsm.UIState.TogglePanel(UIPanelType.Exchange);
                }
                else if (eduKey != null && eduKey.WasPressedThisFrame())
                {
                    gsm.Sfx?.Play(SfxType.UiClick);
                    gsm.UIState.TogglePanel(UIPanelType.Education);
                }
                else if (!gsm.UIState.IsGameplayInputBlocked &&
                         ((potionKey != null && potionKey.WasPressedThisFrame()) ||
                          (padSubPrevKey != null && padSubPrevKey.WasPressedThisFrame())))
                {
                    if (!gsm.TryUseHealthPotion(out string pMsg))
                    {
                        gsm.Sfx?.Play(SfxType.Error, 0.7f);
                        gsm.UIState?.Notify(pMsg, true);
                    }
                }
            }

            if (toastTimer > 0f)
            {
                toastTimer -= Time.unscaledDeltaTime;
                if (toastGroup != null)
                {
                    toastGroup.alpha = Mathf.Clamp01(toastTimer * 1.5f);
                }
            }

            UpdateSkillCooldownUI();
            UpdateBossHudBar();
        }

        private void BindEvents()
        {
            if (gsm != null)
            {
                gsm.Inventory.OnInventoryChanged += RefreshAllUI;
                gsm.Wallet.OnBalanceChanged += HandleBalanceChanged;
                gsm.Market.OnMarketUpdated += RefreshAllUI;
                gsm.Market.OnMarketEventTriggered += HandleMarketEvent;
                gsm.UIState.OnPanelChanged += HandlePanelChanged;
                gsm.UIState.OnToastRequested += ShowToast;
                gsm.OnLivesChanged += HandleLivesChanged;
                gsm.OnGameStateChanged += HandleGameStateChanged;
                gsm.OnProgressionChanged += RefreshAllUI;
                gsm.OnScreenFadeRequested += HandleScreenFade;
                gsm.OnBossIntroBannerChanged += HandleBossIntroBanner;
            }
            if (playerHealth != null)
            {
                playerHealth.OnHealthChanged += HandleHealthChanged;
            }
            LootopiaLocalization.OnLanguageChanged += HandleLanguageChanged;
            LootopiaInputManager.OnActiveDeviceChanged += HandleActiveDeviceChanged;
            LootopiaInputManager.OnBindingsChanged += RefreshAllUI;
            LootopiaInputManager.OnControllerSettingsChanged += RefreshAllUI;
        }

        private void HandleLanguageChanged(GameLanguage _)
        {
            RefreshAllUI();
        }

        private void BindLoc(TextMeshProUGUI tmp, string key)
        {
            if (tmp != null && !string.IsNullOrEmpty(key))
            {
                localizedLabels.Add((tmp, key));
                tmp.text = LootopiaLocalization.Get(key);
            }
        }

        private void BindBtnLoc(Button btn, string key)
        {
            if (btn == null) return;
            var tmp = btn.GetComponentInChildren<TextMeshProUGUI>();
            BindLoc(tmp, key);
        }

        private void BindWindowTitle(GameObject win, string key)
        {
            if (win == null) return;
            var tf = win.transform.Find("HeaderBar/HeaderTitle");
            if (tf != null) BindLoc(tf.GetComponent<TextMeshProUGUI>(), key);
        }

        private void HandleBalanceChanged(float _)
        {
            RefreshAllUI();
        }

        private void HandleLivesChanged(int lives, int maxLives)
        {
            if (livesText != null)
            {
                livesText.text = LootopiaLocalization.Format("hud_lives", lives, maxLives);
            }
        }

        private void HandleGameStateChanged(GameState state)
        {
            RefreshAllUI();
        }

        private void HandleMarketEvent(MarketEventInfo ev)
        {
            RefreshAllUI();
            ShowToast(LootopiaLocalization.Format("notify_market_prefix", ev.Headline), false);
        }

        private void HandleHealthChanged(int cur, int max)
        {
            int clamped = Mathf.Clamp(cur, 0, hpHeartIcons.Length);
            for (int i = 0; i < hpHeartIcons.Length; i++)
            {
                var heart = hpHeartIcons[i];
                if (heart == null) continue;
                bool filled = i < clamped;
                heart.color = filled ? Color.white : new Color32(26, 22, 48, 165);
                heart.transform.localScale = filled ? Vector3.one : new Vector3(0.86f, 0.86f, 1f);
            }
        }

        private void UpdateSkillCooldownUI()
        {
            if (playerController == null) playerController = FindFirstObjectByType<PlayerController2D>();
            if (playerCombat == null) playerCombat = FindFirstObjectByType<PlayerCombat>();

            int dashAvail = playerController != null ? playerController.AvailableDashCharges : LootopiaRules.DashMaxCharges;
            int dashMax = playerController != null ? playerController.MaxDashCharges : LootopiaRules.DashMaxCharges;
            float dashNextRem = playerController != null ? playerController.NextDashChargeCooldownRemaining : 0f;
            float dashDur = playerController != null ? playerController.DashCooldownDuration : LootopiaRules.DashCooldownSeconds;
            ApplyDashChargeSlotState(dashAvail, dashMax, dashNextRem, dashDur);

            float pwrRem = playerCombat != null ? playerCombat.PowerStrikeCooldownRemaining : 0f;
            float pwrDur = playerCombat != null ? playerCombat.PowerStrikeCooldownDuration : LootopiaRules.PowerStrikeCooldownSeconds;
            ApplySkillSlotState(
                pwrRem, pwrDur,
                powerSlotBg, FallbackSprite(panelGold, panelSprite),
                powerIconImage, powerCooldownOverlay, powerCountdownText, powerStatusText);

            if (parrySlotBg != null)
            {
                bool parryActive = playerCombat != null && playerCombat.IsParryActive;
                float parryRem = playerCombat != null ? playerCombat.ParryCooldownRemaining : 0f;
                float parryDur = playerCombat != null ? playerCombat.ParryCooldownDuration : LootopiaRules.ParryCooldownSeconds;
                if (parryActive)
                {
                    parrySlotBg.sprite = LootopiaUIDesignSystem.ListSelectedPink;
                    if (parryIconImage != null) parryIconImage.color = Color.white;
                    if (parryCooldownOverlay != null) parryCooldownOverlay.fillAmount = 0f;
                    if (parryCountdownText != null) parryCountdownText.text = "";
                    if (parryStatusText != null)
                    {
                        parryStatusText.text = "ACTIVE!";
                        parryStatusText.color = LootopiaUIDesignSystem.InkLight;
                    }
                }
                else
                {
                    ApplySkillSlotState(
                        parryRem, parryDur,
                        parrySlotBg, LootopiaUIDesignSystem.WindowCream,
                        parryIconImage, parryCooldownOverlay, parryCountdownText, parryStatusText);
                }
            }
        }

        private void ApplyDashChargeSlotState(int available, int maxCharges, float nextRecoveryRemaining, float chargeDuration)
        {
            int clampedAvail = Mathf.Clamp(available, 0, Mathf.Max(1, maxCharges));
            bool empty = clampedAvail == 0;
            bool recovering = nextRecoveryRemaining > 0.01f;
            float ratio = empty && recovering && chargeDuration > 0.01f
                ? Mathf.Clamp01(nextRecoveryRemaining / chargeDuration)
                : 0f;

            if (dashSlotBg != null)
            {
                dashSlotBg.sprite = empty ? FallbackSprite(panelGrey, panelSprite) : FallbackSprite(panelCyan, panelSprite);
            }
            if (dashIconImage != null)
            {
                dashIconImage.color = empty ? new Color(1f, 1f, 1f, 0.45f) : Color.white;
            }
            if (dashCooldownOverlay != null)
            {
                dashCooldownOverlay.fillAmount = ratio;
                dashCooldownOverlay.gameObject.SetActive(empty && recovering);
            }
            if (dashCountdownText != null)
            {
                dashCountdownText.text = (empty && recovering) ? $"{nextRecoveryRemaining:0.0}" : "";
            }
            if (dashChargeCountText != null)
            {
                dashChargeCountText.text = $"{clampedAvail}/{maxCharges}";
                dashChargeCountText.color = empty ? LossBerry : InkDark;
            }
            for (int i = 0; i < dashChargePips.Length; i++)
            {
                var pip = dashChargePips[i];
                if (pip == null) continue;
                bool active = i < clampedAvail;
                pip.color = active ? new Color32(42, 212, 186, 255) : new Color32(34, 30, 66, 95);
            }
            if (dashStatusText != null)
            {
                if (recovering)
                {
                    dashStatusText.text = $"{nextRecoveryRemaining:0.0}s";
                    dashStatusText.color = empty ? LossBerry : InkMuted;
                }
                else
                {
                    dashStatusText.text = LootopiaLocalization.Get("skill_ready");
                    dashStatusText.color = ProfitGreen;
                }
            }
        }

        private void ApplySkillSlotState(
            float remaining, float duration,
            Image slotBg, Sprite readyBgSprite,
            Image iconImg, Image overlayImg,
            TextMeshProUGUI iconCountdownTmp, TextMeshProUGUI statusTmp)
        {
            bool cooling = remaining > 0.01f;
            float ratio = cooling && duration > 0.01f ? Mathf.Clamp01(remaining / duration) : 0f;

            if (slotBg != null)
            {
                slotBg.sprite = cooling ? FallbackSprite(panelGrey, panelSprite) : readyBgSprite;
            }
            if (iconImg != null)
            {
                iconImg.color = cooling ? new Color(1f, 1f, 1f, 0.45f) : Color.white;
            }
            if (overlayImg != null)
            {
                overlayImg.fillAmount = ratio;
                overlayImg.gameObject.SetActive(cooling);
            }
            if (iconCountdownTmp != null)
            {
                iconCountdownTmp.text = cooling ? $"{remaining:0.0}" : "";
            }
            if (statusTmp != null)
            {
                statusTmp.text = cooling ? $"{remaining:0.0}s" : LootopiaLocalization.Get("skill_ready");
                statusTmp.color = cooling ? LossBerry : ProfitGreen;
            }
        }

        private void HandlePanelChanged(UIPanelType active)
        {
            bool any = active != UIPanelType.None;
            bool isPhoneOnly = active == UIPanelType.Phone;
            bool showModalBackdrop = any && !isPhoneOnly;
            if (active != lastOpenedPanel)
            {
                if (lastOpenedPanel == UIPanelType.None && any && active != UIPanelType.Victory && active != UIPanelType.GameOver)
                {
                    gsm?.Sfx?.Play(SfxType.PanelOpen, 0.45f);
                }
                else if (lastOpenedPanel != UIPanelType.None && !any)
                {
                    gsm?.Sfx?.Play(SfxType.PanelClose, 0.40f);
                }
                lastOpenedPanel = active;
            }
            if (backgroundBlur != null)
            {
                backgroundBlur.SetBlurActive(showModalBackdrop);
            }
            else if (modalBackdrop != null)
            {
                modalBackdrop.SetActive(showModalBackdrop);
            }
            if (any)
            {
                Cursor.visible = true;
                Cursor.lockState = CursorLockMode.None;
            }
            else
            {
                openedAppFromPhone = false;
            }

            SetPhoneVisible(isPhoneOnly);

            if (inventoryPanel != null) inventoryPanel.SetActive(active == UIPanelType.Inventory);
            if (walletPanel != null) walletPanel.SetActive(active == UIPanelType.Wallet);
            if (exchangePanel != null) exchangePanel.SetActive(active == UIPanelType.Exchange);
            if (educationPanel != null) educationPanel.SetActive(active == UIPanelType.Education);
            if (pausePanel != null) pausePanel.SetActive(active == UIPanelType.Pause);
            if (settingsPanel != null) settingsPanel.SetActive(active == UIPanelType.Settings);
            if (gameOverPanel != null) gameOverPanel.SetActive(active == UIPanelType.GameOver);
            if (victoryPanel != null) victoryPanel.SetActive(active == UIPanelType.Victory);
            if (bossGatePanel != null) bossGatePanel.SetActive(active == UIPanelType.BossGate);

            if (active == UIPanelType.Victory)
            {
                if (victoryAnimRoutine != null) StopCoroutine(victoryAnimRoutine);
                victoryAnimRoutine = StartCoroutine(PlayVictoryAnimation());
            }
            else
            {
                if (victoryAnimRoutine != null)
                {
                    StopCoroutine(victoryAnimRoutine);
                    victoryAnimRoutine = null;
                }
                if (modalBackdropGroup != null) modalBackdropGroup.alpha = 1f;
                if (victoryPanel != null) victoryPanel.transform.localScale = Vector3.one;
            }

            RefreshAllUI();

            if (active == UIPanelType.None)
            {
                LootopiaInputManager.Instance?.CancelInteractiveRebind();
                LootopiaInputManager.Instance?.SuppressGameplayInputBriefly(0.15f);
                if (EventSystem.current != null)
                {
                    EventSystem.current.SetSelectedGameObject(null);
                }
            }
            else
            {
                SelectDefaultForPanel(active);
            }
        }

        private void CycleHubPanel(int delta)
        {
            if (gsm == null || gsm.UIState == null) return;
            UIPanelType cur = gsm.UIState.ActivePanel;

            int idx = System.Array.IndexOf(HubPanels, cur);
            int nextIdx;
            if (idx < 0)
            {
                nextIdx = delta >= 0 ? 0 : HubPanels.Length - 1;
            }
            else
            {
                nextIdx = (idx + delta + HubPanels.Length) % HubPanels.Length;
            }
            gsm.Sfx?.Play(SfxType.UiClick);
            gsm.UIState.OpenPanel(HubPanels[nextIdx]);
        }

        private void CyclePanelSubTab(UIPanelType panel, int delta)
        {
            if (panel == UIPanelType.Inventory)
            {
                gsm.Sfx?.Play(SfxType.UiClick);
                SetShopTab(!shopUpgradeBuyTabActive);
                SelectDefaultForPanel(UIPanelType.Inventory);
            }
            else if (panel == UIPanelType.Exchange)
            {
                gsm.Sfx?.Play(SfxType.UiClick);
                var syms = new[] { CryptoSymbol.LST, CryptoSymbol.CRN, CryptoSymbol.AET };
                int cur = System.Array.IndexOf(syms, selectedCoin);
                selectedCoin = syms[(Mathf.Max(0, cur) + delta + syms.Length) % syms.Length];
                RefreshAllUI();
            }
            else if (panel == UIPanelType.Education)
            {
                gsm.Sfx?.Play(SfxType.UiClick);
                selectedEduTopic = (selectedEduTopic + delta + EduTitleKeys.Length) % EduTitleKeys.Length;
                RefreshAllUI();
            }
        }

        private GameObject GetPanelContainer(UIPanelType panel)
        {
            switch (panel)
            {
                case UIPanelType.Inventory: return inventoryPanel;
                case UIPanelType.Wallet: return walletPanel;
                case UIPanelType.Exchange: return exchangePanel;
                case UIPanelType.Education: return educationPanel;
                case UIPanelType.Pause: return pausePanel;
                case UIPanelType.Settings: return settingsPanel;
                case UIPanelType.GameOver: return gameOverPanel;
                case UIPanelType.Victory: return victoryPanel;
                case UIPanelType.BossGate: return bossGatePanel;
                case UIPanelType.Phone: return phonePanel;
                default: return null;
            }
        }

        public void SelectDefaultForPanel(UIPanelType panel)
        {
            GameObject container = GetPanelContainer(panel);
            if (container == null) return;

            Selectable preferred = null;
            switch (panel)
            {
                case UIPanelType.Pause:
                    preferred = container.transform.Find("ResumeBtn")?.GetComponent<Selectable>();
                    break;
                case UIPanelType.Exchange:
                    preferred = container.transform.Find("Buy1")?.GetComponent<Selectable>();
                    break;
                case UIPanelType.Education:
                    preferred = container.transform.Find("EduTab_0")?.GetComponent<Selectable>();
                    break;
                case UIPanelType.Settings:
                    preferred = settingsPadTabActive
                        ? (Selectable)padVibBtn
                        : container.transform.Find("GeneralTabContent/LanguageCard/LangIdBtn")?.GetComponent<Selectable>();
                    break;
                case UIPanelType.GameOver:
                    preferred = container.transform.Find("RetryBtn")?.GetComponent<Selectable>();
                    break;
                case UIPanelType.Victory:
                    preferred = container.transform.Find("VictoryMenuBtn")?.GetComponent<Selectable>();
                    break;
                case UIPanelType.BossGate:
                    preferred = bossGateBuyBtn != null && bossGateBuyBtn.IsInteractable()
                        ? (Selectable)bossGateBuyBtn
                        : container.transform.Find("BossGateCancelBtn")?.GetComponent<Selectable>();
                    break;
                case UIPanelType.Phone:
                    preferred = container.transform.Find("PhoneApp_Shop")?.GetComponent<Selectable>();
                    break;
            }

            LootopiaInputManager.SelectFirstInteractable(container, preferred);
        }

        private void EnsureActiveModalSelection(UIPanelType panel)
        {
            GameObject container = GetPanelContainer(panel);
            if (container != null)
            {
                LootopiaInputManager.EnsureValidSelectionInContainer(container);
            }
        }

        private void ShowToast(string msg, bool isError)
        {
            if (toastText == null || toastGroup == null) return;
            toastText.text = msg;
            toastText.color = isError ? InkLight : InkLight;
            if (toastBg != null)
            {
                toastBg.sprite = isError ? FallbackSprite(panelBerry, panelNavy) : FallbackSprite(panelNavy, panelSprite);
            }
            toastGroup.alpha = 1f;
            toastTimer = 3.2f;
        }

        public void RefreshAllUI()
        {
            if (gsm == null) return;

            for (int i = 0; i < localizedLabels.Count; i++)
            {
                var pair = localizedLabels[i];
                if (pair.tmp != null) pair.tmp.text = LootopiaLocalization.Get(pair.key);
            }

            if (playerHealth != null)
            {
                HandleHealthChanged(playerHealth.CurrentHp, playerHealth.MaxHp);
            }
            HandleLivesChanged(gsm.Lives, gsm.MaxLives);
            UpdateSkillCooldownUI();

            if (lumenText != null)
            {
                lumenText.text = $"{gsm.Wallet.LumenBalance:0.00} LMN";
            }
            if (portfolioText != null)
            {
                float pv = gsm.Market.GetTotalPortfolioValue();
                float pnl = gsm.Market.GetTotalUnrealizedPnL();
                portfolioText.text = LootopiaLocalization.Format("hud_portfolio", pv, pnl, gsm.Market.GetTotalNetWorth());
            }
            if (newsText != null)
            {
                newsText.text = LootopiaLocalization.Format("hud_news_prefix", gsm.Market.LastEvent.Headline);
            }
            if (bossGatePriceText != null && gsm.Wallet != null)
            {
                float keyCost = LootopiaRules.BossSealCostLumen;
                bossGatePriceText.text = LootopiaLocalization.Format("boss_gate_price", keyCost, gsm.Wallet.LumenBalance);
                if (bossGateBuyBtnText != null)
                {
                    bossGateBuyBtnText.text = LootopiaLocalization.Format("boss_gate_buy_btn", keyCost);
                }
            }
            if (dungeonProgressText != null)
            {
                string d1 = gsm.Dungeon1Cleared ? "<color=#86F2C2>OK</color>" : $"{gsm.Zone1Kills}/{LootopiaRules.Dungeon1KillsRequired}";
                string d2 = gsm.Dungeon2Cleared ? "<color=#86F2C2>OK</color>" : $"{gsm.Zone2Kills}/{LootopiaRules.Dungeon2KillsRequired}";
                string bs = gsm.FinalBossDefeated ? "<color=#86F2C2>OK</color>" : $"{gsm.BossKills}/{LootopiaRules.FinalBossKillsRequired}";
                dungeonProgressText.text = LootopiaLocalization.Format("hud_dungeon_progress", d1, d2, bs, gsm.Wallet.LumenBalance, gsm.VictoryLumenTarget);
            }
            if (potionHudText != null)
            {
                var im = LootopiaInputManager.Instance;
                if (im != null && im.IsUsingController)
                {
                    string potBtn = ControllerPromptIcons.GetButtonLabel("leftTrigger", im.ActiveDeviceFamily);
                    potionHudText.text = LootopiaLocalization.Format("hud_potion_chip_pad", potBtn, gsm.HealthPotions, LootopiaRules.MaxHealthPotionsHeld, gsm.WeaponTier);
                }
                else
                {
                    potionHudText.text = LootopiaLocalization.Format("hud_potion_chip", gsm.HealthPotions, LootopiaRules.MaxHealthPotionsHeld, gsm.WeaponTier);
                }
            }
            if (walletIncomeBreakdownText != null)
            {
                walletIncomeBreakdownText.text = LootopiaLocalization.Format("wallet_income_breakdown_v2",
                    gsm.TotalCombatIncome, gsm.CombatIncomeSharePercent, gsm.TradingRealizedPnL, gsm.Market.TotalFeesPaid, gsm.TotalLumenSpent);
            }
            RefreshControllerPromptsUI();

            var items = LootopiaCatalog.AllItems;
            for (int i = 0; i < items.Length; i++)
            {
                var info = LootopiaCatalog.GetItem(items[i]);
                string locName = LootopiaCatalog.GetLocalizedItemName(items[i]);
                string locDesc = LootopiaCatalog.GetLocalizedItemDescription(items[i]);
                int qty = gsm.Inventory.GetQuantity(items[i]);
                if (invNameTexts[i] != null)
                {
                    invNameTexts[i].text = $"<b>{locName}</b>\n<size=17><color=#444268>{locDesc}</color></size>";
                }
                if (invQtyTexts[i] != null)
                {
                    invQtyTexts[i].text = $"x{qty}\n<size=16>{LootopiaLocalization.Format("inv_price_per", info.BaseSellPrice)}</size>";
                }
                if (invListBtnImages[i] != null)
                {
                    bool isSel = i == selectedInvIndex;
                    invListBtnImages[i].sprite = isSel ? LootopiaUIDesignSystem.ListSelectedPink : LootopiaUIDesignSystem.ListNormalGray;
                }
                if (invListBtnTexts[i] != null)
                {
                    bool isSel = i == selectedInvIndex;
                    invListBtnTexts[i].color = isSel ? LootopiaUIDesignSystem.InkLight : LootopiaUIDesignSystem.InkDark;
                    invListBtnTexts[i].text = $"{locName.ToUpperInvariant()}  (x{qty})";
                }
            }
            if (invSellAllBtn != null) invSellAllBtn.interactable = gsm.Inventory.GetTotalItemCount() > 0;
            if (shopWalletText != null && gsm.Wallet != null)
            {
                string keyTag = gsm.HasDragonsealKey ? "  •  [KEY]" : "";
                shopWalletText.text = LootopiaLocalization.Format("shop_wallet_bar", gsm.Wallet.LumenBalance) + keyTag;
            }
            if (shopTabSellImg != null && shopTabUpgradeBuyImg != null)
            {
                shopTabSellImg.sprite = !shopUpgradeBuyTabActive ? LootopiaUIDesignSystem.ListSelectedPink : LootopiaUIDesignSystem.ListNormalGray;
                shopTabUpgradeBuyImg.sprite = shopUpgradeBuyTabActive ? LootopiaUIDesignSystem.ListSelectedPink : LootopiaUIDesignSystem.ListNormalGray;
            }
            if (shopTabSellText != null) shopTabSellText.color = !shopUpgradeBuyTabActive ? LootopiaUIDesignSystem.InkLight : LootopiaUIDesignSystem.InkDark;
            if (shopTabUpgradeBuyText != null) shopTabUpgradeBuyText.color = shopUpgradeBuyTabActive ? LootopiaUIDesignSystem.InkLight : LootopiaUIDesignSystem.InkDark;

            // Update Shop SELL Right-Column Detail Card & Quantity Selector
            if (items.Length > 0)
            {
                int sIdx = Mathf.Clamp(selectedInvIndex, 0, items.Length - 1);
                var selId = items[sIdx];
                var selInfo = LootopiaCatalog.GetItem(selId);
                int selQty = gsm.Inventory.GetQuantity(selId);
                selectedSellQty = selQty > 0 ? Mathf.Clamp(selectedSellQty, 1, selQty) : 0;

                string selName = LootopiaCatalog.GetLocalizedItemName(selId);
                string selDesc = LootopiaCatalog.GetLocalizedItemDescription(selId);
                if (invDetailIcon != null) invDetailIcon.sprite = GetItemSprite(selId);
                if (invDetailNameText != null) invDetailNameText.text = $"<b>{selName.ToUpperInvariant()}</b>";
                if (invDetailQtyText != null) invDetailQtyText.text = LootopiaLocalization.CurrentLanguage == GameLanguage.Indonesian
                    ? $"Jumlah Dimiliki: <b>x{selQty}</b>"
                    : $"Owned Quantity: <b>x{selQty}</b>";
                if (invDetailValueText != null) invDetailValueText.text = LootopiaLocalization.CurrentLanguage == GameLanguage.Indonesian
                    ? $"Harga: <b>{selInfo.BaseSellPrice:0.##} LMN</b>/unit  •  Est: <b>+{selectedSellQty * selInfo.BaseSellPrice:0.##} LMN</b>"
                    : $"Price: <b>{selInfo.BaseSellPrice:0.##} LMN</b>/ea  •  Est: <b>+{selectedSellQty * selInfo.BaseSellPrice:0.##} LMN</b>";
                if (invDetailDescText != null) invDetailDescText.text = selDesc;

                if (invSellQtyText != null) invSellQtyText.text = selectedSellQty.ToString();
                if (invSellMinusBtn != null) invSellMinusBtn.interactable = selQty > 1 && selectedSellQty > 1;
                if (invSellPlusBtn != null) invSellPlusBtn.interactable = selQty > 1 && selectedSellQty < selQty;
                if (invSellMaxBtn != null) invSellMaxBtn.interactable = selQty > 0 && selectedSellQty < selQty;
                if (invSellSelectedBtn != null) invSellSelectedBtn.interactable = selQty > 0;
                if (invSellSelectedBtnText != null)
                {
                    invSellSelectedBtnText.text = selQty > 0
                        ? LootopiaLocalization.Format("shop_sell_qty_btn", selectedSellQty, selectedSellQty * selInfo.BaseSellPrice)
                        : LootopiaLocalization.Get("shop_sell_none_btn");
                }
            }

            // Update Shop UPGRADE / BUY cards (Dragonseal Key, Weapon Upgrade, Health Potion)
            if (shopKeyStatusText != null)
            {
                if (gsm.BossArenaUnlocked)
                {
                    shopKeyStatusText.text = LootopiaLocalization.Get("shop_key_status_unlocked");
                    if (shopKeyBuyBtn != null) shopKeyBuyBtn.interactable = false;
                    if (shopKeyBuyBtnText != null) shopKeyBuyBtnText.text = LootopiaLocalization.Get("shop_key_unlocked_btn");
                }
                else if (gsm.HasDragonsealKey)
                {
                    shopKeyStatusText.text = LootopiaLocalization.Get("shop_key_status_owned");
                    if (shopKeyBuyBtn != null) shopKeyBuyBtn.interactable = false;
                    if (shopKeyBuyBtnText != null) shopKeyBuyBtnText.text = LootopiaLocalization.Get("shop_key_owned_btn");
                }
                else
                {
                    shopKeyStatusText.text = LootopiaLocalization.Get("shop_key_status_none");
                    bool canAffordKey = gsm.Wallet != null && gsm.Wallet.LumenBalance + 0.0001f >= LootopiaRules.BossSealCostLumen;
                    if (shopKeyBuyBtn != null) shopKeyBuyBtn.interactable = canAffordKey;
                    if (shopKeyBuyBtnText != null) shopKeyBuyBtnText.text = LootopiaLocalization.Format("shop_key_buy_btn", LootopiaRules.BossSealCostLumen);
                }
            }
            if (shopWeaponDescText != null)
            {
                bool maxed = gsm.WeaponTier >= LootopiaRules.MaxWeaponUpgradeTier;
                if (maxed)
                {
                    shopWeaponDescText.text = LootopiaLocalization.Format("shop_weapon_desc_max",
                        LootopiaRules.MaxWeaponUpgradeTier, gsm.CurrentWeaponDamage, gsm.CurrentWeaponDamage * LootopiaRules.PowerStrikeDamageMultiplier);
                    if (shopWeaponUpgradeBtn != null) shopWeaponUpgradeBtn.interactable = false;
                    if (shopWeaponUpgradeBtnText != null) shopWeaponUpgradeBtnText.text = LootopiaLocalization.Get("shop_weapon_max_btn");
                }
                else
                {
                    float wCost = gsm.NextWeaponUpgradeCost;
                    int nextDmg = gsm.NextWeaponDamage;
                    shopWeaponDescText.text = LootopiaLocalization.Format("shop_weapon_desc",
                        gsm.WeaponTier, LootopiaRules.MaxWeaponUpgradeTier, gsm.CurrentWeaponDamage,
                        gsm.WeaponTier + 1, nextDmg, nextDmg * LootopiaRules.PowerStrikeDamageMultiplier);
                    bool canAffordWep = gsm.Wallet != null && gsm.Wallet.LumenBalance + 0.0001f >= wCost;
                    if (shopWeaponUpgradeBtn != null) shopWeaponUpgradeBtn.interactable = canAffordWep;
                    if (shopWeaponUpgradeBtnText != null) shopWeaponUpgradeBtnText.text = LootopiaLocalization.Format("shop_weapon_upgrade_btn", wCost);
                }
            }
            if (shopPotionDescText != null)
            {
                shopPotionDescText.text = LootopiaLocalization.Format("shop_potion_desc",
                    LootopiaRules.HealthPotionHealAmount, gsm.HealthPotions, LootopiaRules.MaxHealthPotionsHeld);
                bool canBuyPot = gsm.HealthPotions < LootopiaRules.MaxHealthPotionsHeld &&
                                 gsm.Wallet != null && gsm.Wallet.LumenBalance + 0.0001f >= LootopiaRules.HealthPotionCostLumen;
                if (shopPotionBuyBtn != null) shopPotionBuyBtn.interactable = canBuyPot;
                if (shopPotionBuyBtnText != null) shopPotionBuyBtnText.text = LootopiaLocalization.Format("shop_potion_buy_btn", LootopiaRules.HealthPotionCostLumen);
                if (shopPotionUseBtn != null) shopPotionUseBtn.interactable = gsm.HealthPotions > 0;
            }

            if (inventorySummaryText != null)
            {
                inventorySummaryText.text = LootopiaLocalization.Format("merch_balance_bar", gsm.Wallet.LumenBalance, gsm.Inventory.GetTotalSellValue());
            }

            // Wallet KPI Cards
            if (walletLumenKpi != null)
            {
                walletLumenKpi.text = LootopiaLocalization.Format("wallet_kpi_lumen", gsm.Wallet.LumenBalance);
            }
            if (walletPortfolioKpi != null)
            {
                float pv = gsm.Market.GetTotalPortfolioValue();
                float unPnl = gsm.Market.GetTotalUnrealizedPnL();
                string pnlHex = unPnl >= 0f ? "#248056" : "#B23468";
                walletPortfolioKpi.text = LootopiaLocalization.Format("wallet_kpi_portfolio", pv, pnlHex, unPnl);
            }
            if (walletNetWorthKpi != null)
            {
                float net = gsm.Market.GetTotalNetWorth();
                float realPnl = gsm.Market.GetTotalRealizedPnL();
                walletNetWorthKpi.text = LootopiaLocalization.Format("wallet_kpi_networth", net, realPnl);
            }

            if (walletHoldingsText != null)
            {
                var sb = new StringBuilder();
                foreach (var sym in gsm.Market.AllSymbols)
                {
                    var c = gsm.Market.GetCoin(sym);
                    string colHex = c.UnrealizedPnL >= 0f ? "#248056" : "#B23468";
                    sb.AppendLine(LootopiaLocalization.Format("wallet_holding_row", c.Symbol, c.Name, c.UnitsHeld, c.AverageBuyPrice, c.CurrentPrice, c.HoldingValue, colHex, c.UnrealizedPnL));
                }
                walletHoldingsText.text = sb.ToString();
            }
            if (walletHistoryText != null)
            {
                var sb = new StringBuilder();
                int limit = Mathf.Min(7, gsm.Wallet.History.Count);
                for (int i = 0; i < limit; i++)
                {
                    var rec = gsm.Wallet.History[i];
                    string colHex = rec.DeltaLumen >= 0f ? "#248056" : "#B23468";
                    sb.AppendLine($"[{rec.TimeLabel}] <b>{rec.Category}</b>: {rec.Description}  <color={colHex}><b>({rec.DeltaLumen:+0.00;-0.00;0.00} LMN)</b></color>");
                }
                if (limit == 0) sb.AppendLine(LootopiaLocalization.Get("wallet_history_empty"));
                walletHistoryText.text = sb.ToString();
            }

            // Exchange tabs & details
            var syms = gsm.Market.AllSymbols;
            for (int i = 0; i < syms.Length; i++)
            {
                var c = gsm.Market.GetCoin(syms[i]);
                bool isSel = syms[i] == selectedCoin;
                if (coinTabImages[i] != null)
                {
                    coinTabImages[i].sprite = isSel
                        ? LootopiaUIDesignSystem.ListSelectedPink
                        : LootopiaUIDesignSystem.ListNormalGray;
                }
                if (coinTabTexts[i] != null)
                {
                    coinTabTexts[i].color = isSel ? LootopiaUIDesignSystem.InkLight : LootopiaUIDesignSystem.InkDark;
                    coinTabTexts[i].text = $"{c.Symbol}\n{c.CurrentPrice:0.00} ({c.ChangePercent:+0.00;-0.00;0.00}%)";
                }
            }

            var sel = gsm.Market.GetCoin(selectedCoin);
            if (exchSell05Btn != null) exchSell05Btn.interactable = sel.UnitsHeld >= 0.499f;
            if (exchSell1Btn != null) exchSell1Btn.interactable = sel.UnitsHeld >= 0.999f;
            if (exchSellAllBtn != null) exchSellAllBtn.interactable = sel.UnitsHeld > 0.001f;
            if (exchangeHeaderText != null)
            {
                string chHex = sel.ChangePercent >= 0f ? "#248056" : "#B23468";
                exchangeHeaderText.text = LootopiaLocalization.Format("exch_header",
                    sel.Name, sel.Symbol, sel.CurrentPrice, sel.PreviousPrice, chHex, sel.ChangePercent, sel.TrendLabel, sel.RiskLabel);
            }
            if (exchangeEventText != null)
            {
                exchangeEventText.text = LootopiaLocalization.Format("exch_event_box", gsm.Market.LastEvent.Headline, gsm.Market.LastEvent.EducationalNote);
            }
            if (exchangeHoldingText != null)
            {
                string plHex = sel.UnrealizedPnL >= 0f ? "#248056" : "#B23468";
                exchangeHoldingText.text = LootopiaLocalization.Format("exch_holding_bar",
                    gsm.Wallet.LumenBalance, sel.UnitsHeld, sel.Symbol, sel.AverageBuyPrice, sel.HoldingValue, plHex, sel.UnrealizedPnL, gsm.Market.EstimateBuyFee(sel.Symbol, 1f));
            }
            if (priceChart != null)
            {
                priceChart.SetSeries(sel.PriceHistory, sel.AccentColor);
                if (exchangeChartRangeText != null)
                {
                    exchangeChartRangeText.text = LootopiaLocalization.Format("exch_chart_range", sel.PriceHistory.Count, priceChart.MinValue, priceChart.MaxValue);
                }
            }

            // Education tabs & body (Edukasi ID pink selected / gray unselected)
            string[] roman = { "I", "II", "III", "IV" };
            for (int i = 0; i < eduTabImages.Length; i++)
            {
                bool active = i == selectedEduTopic;
                if (eduTabImages[i] != null)
                {
                    eduTabImages[i].sprite = active ? LootopiaUIDesignSystem.ListSelectedPink : LootopiaUIDesignSystem.ListNormalGray;
                }
                if (eduTabTexts[i] != null)
                {
                    eduTabTexts[i].color = active ? LootopiaUIDesignSystem.InkLight : LootopiaUIDesignSystem.InkDark;
                    string prefix = LootopiaLocalization.CurrentLanguage == GameLanguage.Indonesian ? "BAGIAN" : "PART";
                    eduTabTexts[i].text = $"{prefix} {roman[i % roman.Length]}";
                }
            }
            if (eduTitleText != null) eduTitleText.text = $"DARI: DEV.  —  {LootopiaLocalization.Get(EduTitleKeys[selectedEduTopic])}";
            if (eduBodyText != null) eduBodyText.text = LootopiaLocalization.Get(EduBodyKeys[selectedEduTopic]);

            // Settings (Language + Audio)
            bool isId = LootopiaLocalization.CurrentLanguage == GameLanguage.Indonesian;
            if (langIdBtnImage != null) langIdBtnImage.sprite = isId ? FallbackSprite(panelTeal, panelSprite) : FallbackSprite(panelCream, panelSprite);
            if (langEnBtnImage != null) langEnBtnImage.sprite = !isId ? FallbackSprite(panelTeal, panelSprite) : FallbackSprite(panelCream, panelSprite);
            if (langIdBtnText != null) langIdBtnText.color = isId ? InkLight : InkDark;
            if (langEnBtnText != null) langEnBtnText.color = !isId ? InkLight : InkDark;

            if (volumeLabel != null && gsm.Sfx != null)
            {
                volumeLabel.text = LootopiaLocalization.Format("settings_volume", Mathf.RoundToInt(gsm.Sfx.MasterVolume * 100f));
            }
            if (sfxVolumeLabel != null && gsm.Sfx != null)
            {
                sfxVolumeLabel.text = $"SFX Volume: {Mathf.RoundToInt(gsm.Sfx.SfxVolume * 100f)}%";
            }
            if (bgmVolumeLabel != null && gsm.Sfx != null)
            {
                bgmVolumeLabel.text = $"BGM Volume: {Mathf.RoundToInt(gsm.Sfx.BgmVolume * 100f)}%";
            }
            if (sfxToggleText != null && gsm.Sfx != null)
            {
                bool on = gsm.Sfx.SfxEnabled;
                sfxToggleText.text = LootopiaLocalization.Get(on ? "settings_sfx_on" : "settings_sfx_off");
                sfxToggleText.color = InkDark;
                if (sfxToggleImage != null)
                {
                    sfxToggleImage.sprite = on ? FallbackSprite(panelMint, panelSprite) : FallbackSprite(panelGrey, panelSprite);
                }
            }

            // GameOver & Victory stats
            if (gameOverSummaryText != null)
            {
                float target = gsm.VictoryLumenTarget;
                float shortage = Mathf.Max(0f, target - gsm.Wallet.LumenBalance);
                gameOverSummaryText.text = LootopiaLocalization.Format("gameover_summary", target, gsm.Wallet.LumenBalance, shortage);
            }
            if (victorySummaryText != null)
            {
                string nick = LeaderboardManager.EnsureInstance().PlayerNickname;
                string nickLine = string.IsNullOrWhiteSpace(nick) ? "" : $"<b>{nick}</b>\n";
                victorySummaryText.text = nickLine + LootopiaLocalization.Format("victory_summary",
                    gsm.Wallet.LumenBalance, gsm.VictoryLumenTarget,
                    gsm.CompletedMilestonesCount, gsm.TotalMilestonesCount,
                    gsm.MonstersDefeatedCount, gsm.TotalCombatIncome,
                    gsm.CombatIncomeSharePercent, gsm.Market.GetTotalRealizedPnL());
            }
        }

        private void BuildUI()
        {
            BuildTopHud();

            modalBackdrop = CreateSolidPanel(transform, "ModalBackdrop", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0f));
            modalBackdropGroup = modalBackdrop.AddComponent<CanvasGroup>();
            backgroundBlur = LootopiaBackgroundBlur.AttachToBackdrop(modalBackdrop);
            modalBackdrop.SetActive(false);

            BuildInventoryPanel();
            BuildWalletPanel();
            BuildExchangePanel();
            BuildEducationPanel();
            BuildPausePanel();
            BuildSettingsPanel();
            BuildGameOverPanel();
            BuildVictoryPanel();
            BuildBossGatePanel();
            BuildPhonePanel();
            BuildModalControllerFooter();
            BuildBossTransitionOverlays();
        }

        private void HandleScreenFade(float alpha)
        {
            if (screenFadeGroup == null) return;
            float clamped = Mathf.Clamp01(alpha);
            screenFadeGroup.alpha = clamped;
            screenFadeGroup.blocksRaycasts = clamped > 0.05f;
        }

        private void HandleBossIntroBanner(string title, string subtitle, bool visible)
        {
            if (bossIntroBanner == null) return;
            bossIntroBanner.SetActive(visible);
            if (bossIntroTitleText != null) bossIntroTitleText.text = title;
            if (bossIntroSubText != null) bossIntroSubText.text = subtitle;
        }

        private void BuildBossTransitionOverlays()
        {
            // Dramatic Boss Intro Banner (shown during Boss Phase Transition intro)
            bossIntroBanner = CreateSlicedPanel(transform, "BossIntroBanner",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-460f, -86f), new Vector2(460f, 86f),
                FallbackSprite(panelNavy, panelSprite));
            bossIntroTitleText = CreateTmpText(bossIntroBanner.transform, "Title", "",
                LootopiaTextStyle.Heading, 38f, AccentGold, TextAlignmentOptions.Center,
                new Vector2(0f, 0.45f), new Vector2(1f, 1f), new Vector2(24f, 0f), new Vector2(-24f, -10f));
            bossIntroSubText = CreateTmpText(bossIntroBanner.transform, "Subtitle", "",
                LootopiaTextStyle.Subheading, 21f, InkLight, TextAlignmentOptions.Center,
                new Vector2(0f, 0f), new Vector2(1f, 0.48f), new Vector2(24f, 12f), new Vector2(-24f, 0f));
            bossIntroBanner.SetActive(false);

            // Full-screen Fade Overlay (top-most layer, unblocks raycasts when transparent)
            var fadeGo = CreateSolidPanel(transform, "ScreenFadeOverlay",
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                new Color(0.05f, 0.04f, 0.11f, 1f));
            screenFadeGroup = fadeGo.AddComponent<CanvasGroup>();
            screenFadeGroup.alpha = 0f;
            screenFadeGroup.blocksRaycasts = false;
            screenFadeGroup.interactable = false;
        }

        // =========================================================================
        // 1. FLOATING POCKET GUI GAMEPLAY HUD (Non-intrusive, crisp skyline open)
        // =========================================================================

        private void BuildTopHud()
        {
            var hudRoot = new GameObject("TopHUD");
            hudRoot.transform.SetParent(transform, false);
            var hrt = hudRoot.AddComponent<RectTransform>();
            hrt.anchorMin = new Vector2(0f, 1f);
            hrt.anchorMax = new Vector2(1f, 1f);
            hrt.offsetMin = new Vector2(0f, -124f);
            hrt.offsetMax = Vector2.zero;

            // --- TOP-LEFT STATUS CARD (Retro Pastel Cream Panel: 7-Heart HP Bar + 3 Lives + Coin Lumen + Net Worth) ---
            var statusCard = CreateSlicedPanel(hudRoot.transform, "StatusCard",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -112f), new Vector2(748f, -14f),
                LootopiaUIDesignSystem.WindowCream);
            LootopiaUIDesignSystem.AddWindowShadow(statusCard);

            // Pocket 7-Heart Health Bezel (7 discrete heart icons with generous spacing)
            var hpBezel = CreateSlicedPanel(statusCard.transform, "HpBezel",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -52f), new Vector2(304f, -12f),
                FallbackSprite(panelNavy, panelSprite));

            Sprite resolvedHeart = FallbackSprite(iconHeart, heartIcon);
            for (int i = 0; i < hpHeartIcons.Length; i++)
            {
                float hx = 14f + i * 38f;
                hpHeartIcons[i] = CreateIcon(hpBezel.transform, $"HpHeart_{i}", resolvedHeart,
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(hx, -14f), new Vector2(hx + 28f, 14f));
            }

            // Separate 3-Lives Chip (Pink Pocket badge, auto-sized)
            var livesChip = CreateSlicedPanel(statusCard.transform, "LivesChip",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(312f, -52f), new Vector2(446f, -12f),
                FallbackSprite(panelPink, panelPeach));
            CreateIcon(livesChip.transform, "LivesHeart", resolvedHeart,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(8f, -11f), new Vector2(30f, 11f));
            livesText = CreateTmpText(livesChip.transform, "LivesText", "Lives 3/3", LootopiaTextStyle.Button, 17f, InkDark, TextAlignmentOptions.MidlineLeft,
                Vector2.zero, Vector2.one, new Vector2(34f, 0f), new Vector2(-8f, 0f));
            livesText.textWrappingMode = TextWrappingModes.NoWrap;
            livesText.enableAutoSizing = true;
            livesText.fontSizeMin = 12f;
            livesText.fontSizeMax = 17f;

            // Gold Lumen Balance Chip (auto-sized so 2,000+ LMN never clips)
            var lumenChip = CreateSlicedPanel(statusCard.transform, "LumenChip",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(454f, -52f), new Vector2(-14f, -12f),
                FallbackSprite(cardGold, panelGold));
            CreateIcon(lumenChip.transform, "CoinIcon", FallbackSprite(iconCoin, lumenIcon),
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, -14f), new Vector2(38f, 14f));
            lumenText = CreateTmpText(lumenChip.transform, "LumenText", "50.00 LMN", LootopiaTextStyle.Subheading, 21f, InkDark, TextAlignmentOptions.MidlineLeft,
                Vector2.zero, Vector2.one, new Vector2(44f, 0f), new Vector2(-12f, 0f));
            lumenText.textWrappingMode = TextWrappingModes.NoWrap;
            lumenText.enableAutoSizing = true;
            lumenText.fontSizeMin = 14f;
            lumenText.fontSizeMax = 21f;

            // Portfolio & Net Worth strip (auto-sized so long P/L & Net Worth values stay crisp)
            var portStrip = CreateSlicedPanel(statusCard.transform, "PortfolioStrip",
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(14f, 10f), new Vector2(-14f, 42f),
                FallbackSprite(cardPeach, panelPeach));
            portfolioText = CreateTmpText(portStrip.transform, "PortfolioText", "Portofolio: 0.00 LMN", LootopiaTextStyle.Caption, 17.5f, InkDark, TextAlignmentOptions.MidlineLeft,
                Vector2.zero, Vector2.one, new Vector2(12f, 0f), new Vector2(-12f, 0f));
            portfolioText.textWrappingMode = TextWrappingModes.NoWrap;
            portfolioText.enableAutoSizing = true;
            portfolioText.fontSizeMin = 12.5f;
            portfolioText.fontSizeMax = 17.5f;

            // --- SKILL HUD BAR (Below StatusCard, non-overlapping with HP bar, ToastBanner, or gameplay road) ---
            BuildSkillHudBar(hudRoot.transform);

            // --- TOP-RIGHT MARKET NEWS TICKER (Old top-right HUD nav buttons replaced by In-Game Phone [ESC]) ---
            hudPauseBtnText = null;
            hudEduBtnText = null;
            hudExchBtnText = null;
            hudInvBtnText = null;

            var newsPill = CreateSlicedPanel(hudRoot.transform, "MarketNewsPill",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-878f, -60f), new Vector2(-18f, -16f),
                FallbackSprite(panelPeach, panelCream));
            LootopiaUIDesignSystem.AddWindowShadow(newsPill);
            var newsLayout = newsPill.AddComponent<HorizontalLayoutGroup>();
            newsLayout.padding = new RectOffset(14, 16, 6, 6);
            newsLayout.spacing = 10f;
            newsLayout.childAlignment = TextAnchor.MiddleLeft;
            newsLayout.childControlWidth = true;
            newsLayout.childControlHeight = true;
            newsLayout.childForceExpandWidth = false;
            newsLayout.childForceExpandHeight = false;

            var mailImg = CreateIcon(newsPill.transform, "MailIcon", iconMail,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var mailLe = mailImg.gameObject.AddComponent<LayoutElement>();
            mailLe.minWidth = 24f;
            mailLe.minHeight = 24f;
            mailLe.preferredWidth = 24f;
            mailLe.preferredHeight = 24f;
            mailLe.flexibleWidth = 0f;
            mailLe.flexibleHeight = 0f;

            newsText = CreateTmpText(newsPill.transform, "NewsText", "Berita Pasar: ...", LootopiaTextStyle.Caption, 16.5f, InkDark, TextAlignmentOptions.MidlineLeft,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var newsLe = newsText.gameObject.AddComponent<LayoutElement>();
            newsLe.minWidth = 100f;
            newsLe.minHeight = 28f;
            newsLe.preferredHeight = 30f;
            newsLe.flexibleWidth = 1f;
            newsLe.flexibleHeight = 0f;
            newsText.lineSpacing = 0f;
            newsText.textWrappingMode = TextWrappingModes.NoWrap;
            newsText.enableAutoSizing = true;
            newsText.fontSizeMin = 11.5f;
            newsText.fontSizeMax = 16.5f;
            newsText.overflowMode = TextOverflowModes.Ellipsis;

            // --- BOSS HEALTH BAR (Top-Center, retro pastel pixel-art frame, auto-shown when Boss is active) ---
            bossHudBar = CreateSlicedPanel(hudRoot.transform, "BossHudBar",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-240f, -158f), new Vector2(240f, -112f),
                LootopiaUIDesignSystem.WindowCream);
            LootopiaUIDesignSystem.AddWindowShadow(bossHudBar);
            var bossTrack = CreateSlicedPanel(bossHudBar.transform, "BossHpTrack",
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(12f, 8f), new Vector2(-12f, 22f),
                LootopiaUIDesignSystem.NavyPill);
            var bossFillGo = new GameObject("BossHpFill");
            bossFillGo.transform.SetParent(bossTrack.transform, false);
            var bfrt = bossFillGo.AddComponent<RectTransform>();
            bfrt.anchorMin = Vector2.zero; bfrt.anchorMax = Vector2.one;
            bfrt.offsetMin = new Vector2(3f, 3f); bfrt.offsetMax = new Vector2(-3f, -3f);
            bossHudFill = bossFillGo.AddComponent<Image>();
            bossHudFill.sprite = GetWhiteUiSprite();
            bossHudFill.type = Image.Type.Filled;
            bossHudFill.fillMethod = Image.FillMethod.Horizontal;
            bossHudFill.fillAmount = 1f;
            bossHudFill.color = LootopiaUIDesignSystem.RoseHeader;
            bossHudNameText = CreateTmpText(bossHudBar.transform, "BossName", "RED DRAGON BOSS", LootopiaTextStyle.Button, 15.5f, LootopiaUIDesignSystem.InkDark, TextAlignmentOptions.MidlineLeft,
                new Vector2(0f, 1f), new Vector2(0.65f, 1f), new Vector2(14f, -24f), new Vector2(0f, -4f));
            bossHudHpText = CreateTmpText(bossHudBar.transform, "BossHpVal", "450 / 450", LootopiaTextStyle.Caption, 15f, LootopiaUIDesignSystem.RoseHeader, TextAlignmentOptions.MidlineRight,
                new Vector2(0.65f, 1f), new Vector2(1f, 1f), new Vector2(0f, -24f), new Vector2(-14f, -4f));
            bossHudBar.SetActive(false);

            // --- FLOATING TOAST NOTIFICATION BANNER ---
            var toastPanel = CreateSlicedPanel(transform, "ToastBanner",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-430f, -168f), new Vector2(430f, -118f),
                FallbackSprite(panelNavy, panelSprite));
            toastBg = toastPanel.GetComponent<Image>();
            toastGroup = toastPanel.AddComponent<CanvasGroup>();
            toastGroup.alpha = 0f;
            toastGroup.blocksRaycasts = false;
            CreateIcon(toastPanel.transform, "ToastIcon", iconMail,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16f, -14f), new Vector2(44f, 14f));
            toastText = CreateTmpText(toastPanel.transform, "ToastText", "", LootopiaTextStyle.Button, 20f, InkLight, TextAlignmentOptions.Center,
                Vector2.zero, Vector2.one, new Vector2(52f, 2f), new Vector2(-24f, -2f));
        }

        private void ToggleFromHud(UIPanelType type)
        {
            if (gsm != null && gsm.CurrentState != GameState.Playing) return;
            gsm?.UIState?.TogglePanel(type);
        }

        private void UpdateBossHudBar()
        {
            if (bossHudBar == null) return;
            bool inBossArena = gsm != null && gsm.IsPlayerInBossArena && gsm.CurrentBossState == BossState.Active;
            EnemyController2D activeBoss = null;
            if (inBossArena)
            {
                var enemies = FindObjectsByType<EnemyController2D>(FindObjectsSortMode.None);
                for (int i = 0; i < enemies.Length; i++)
                {
                    var e = enemies[i];
                    if (e != null && e.IsBoss && !e.IsDead && e.BossHealthBarVisible)
                    {
                        activeBoss = e;
                        break;
                    }
                }
            }

            // Strictly hide Dragon Boss Health Bar whenever Julian is outside Boss Arena or Boss is not Active
            if (!inBossArena || activeBoss == null)
            {
                if (bossHudBar.activeSelf) bossHudBar.SetActive(false);
                return;
            }
            if (!bossHudBar.activeSelf)
            {
                bossHudBar.SetActive(true);
                bossHudDisplayedRatio = Mathf.Clamp01(activeBoss.CurrentHp / (float)Mathf.Max(1, activeBoss.MaxHp));
            }
            float targetRatio = Mathf.Clamp01(activeBoss.CurrentHp / (float)Mathf.Max(1, activeBoss.MaxHp));
            bossHudDisplayedRatio = Mathf.MoveTowards(bossHudDisplayedRatio, targetRatio, Time.deltaTime * 2.8f);
            if (bossHudFill != null) bossHudFill.fillAmount = bossHudDisplayedRatio;
            if (bossHudNameText != null)
            {
                bossHudNameText.text = LootopiaLocalization.CurrentLanguage == GameLanguage.Indonesian
                    ? "BOSS NAGA MERAH"
                    : "RED DRAGON BOSS";
            }
            if (bossHudHpText != null) bossHudHpText.text = $"{activeBoss.CurrentHp} / {activeBoss.MaxHp}";
        }

        private void BuildSkillHudBar(Transform hudRoot)
        {
            // Compact SkillHudBar (DASH + POWER STRIKE only; Parry card, DungeonProgressPill, PotionHudChip,
            // and skill keybind/status strips removed per HUD cleanup without altering gameplay systems)
            var bar = new GameObject("SkillHudBar");
            bar.transform.SetParent(hudRoot, false);
            var brt = bar.AddComponent<RectTransform>();
            brt.anchorMin = new Vector2(0f, 1f);
            brt.anchorMax = new Vector2(0f, 1f);
            brt.offsetMin = new Vector2(18f, -190f);
            brt.offsetMax = new Vector2(518f, -122f);

            // Card 1: DASH (width 250px, x: 0..250 — icon, title, charge count & 3 pips)
            var dashCard = CreateSkillHudCard(
                bar.transform, "SkillSlot_Dash", "DASH",
                iconSkillDash != null ? iconSkillDash : BuildFallbackSkillIcon(true),
                FallbackSprite(panelCyan, panelSprite),
                0f, 250f, centerTitleVertically: false, reserveTopRight: true,
                out dashSlotBg, out dashIconImage, out dashCooldownOverlay, out dashCountdownText);
            dashStatusText = null;
            dashKeyBadgeText = null;
            dashKeyPadIcon = null;

            // Charge counter ("3/3") in top-right of Dash card (clear of title)
            dashChargeCountText = CreateTmpText(dashCard.transform, "DashChargeCount", "3/3",
                LootopiaTextStyle.Subheading, 15.5f, InkDark, TextAlignmentOptions.MidlineRight,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(160f, -32f), new Vector2(-12f, -8f));
            dashChargeCountText.textWrappingMode = TextWrappingModes.NoWrap;

            // 3 discrete charge indicator pips cleanly positioned below DASH title
            for (int i = 0; i < dashChargePips.Length; i++)
            {
                float px = 72f + i * 55f;
                var pipBg = CreateSolidPanel(dashCard.transform, $"DashChargePipFrame_{i}",
                    new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(px, -55f), new Vector2(px + 50f, -41f),
                    InkDark);
                var pipFill = CreateSolidPanel(pipBg.transform, $"DashChargePip_{i}",
                    Vector2.zero, Vector2.one,
                    new Vector2(2f, 2f), new Vector2(-2f, -2f),
                    new Color32(42, 212, 186, 255));
                dashChargePips[i] = pipFill.GetComponent<Image>();
            }

            // Card 2: POWER STRIKE (width 240px, x: 260..500 — icon & vertically centered title)
            CreateSkillHudCard(
                bar.transform, "SkillSlot_PowerStrike", "POWER STRIKE",
                iconSkillPowerStrike != null ? iconSkillPowerStrike : BuildFallbackSkillIcon(false),
                FallbackSprite(panelGold, panelSprite),
                260f, 500f, centerTitleVertically: true, reserveTopRight: false,
                out powerSlotBg, out powerIconImage, out powerCooldownOverlay, out powerCountdownText);
            powerStatusText = null;
            powerKeyBadgeText = null;
            powerKeyPadIcon = null;

            // 1. Removed HUD elements remain null (all updaters are null-safe; gameplay systems stay active)
            parrySlotBg = null;
            parryIconImage = null;
            parryCooldownOverlay = null;
            parryCountdownText = null;
            parryStatusText = null;
            dungeonProgressText = null;
            potionHudText = null;
        }

        private GameObject CreateSkillHudCard(
            Transform parent, string objectName, string skillTitle,
            Sprite skillIcon, Sprite readyCardSprite,
            float xMin, float xMax, bool centerTitleVertically, bool reserveTopRight,
            out Image cardBg, out Image iconImg, out Image cooldownOverlay,
            out TextMeshProUGUI countdownTmp)
        {
            var card = CreateSlicedPanel(parent, objectName,
                new Vector2(0f, 0f), new Vector2(0f, 1f),
                new Vector2(xMin, 0f), new Vector2(xMax, 0f),
                readyCardSprite);
            LootopiaUIDesignSystem.AddWindowShadow(card);
            cardBg = card.GetComponent<Image>();

            var iconFrame = CreateSlicedPanel(card.transform, "IconFrame",
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(10f, -25f), new Vector2(60f, 25f),
                FallbackSprite(panelNavy, panelSprite));

            iconImg = CreateIcon(iconFrame.transform, "SkillIcon", skillIcon,
                Vector2.zero, Vector2.one, new Vector2(6f, 6f), new Vector2(-6f, -6f));

            var ovGo = new GameObject("CooldownOverlay");
            ovGo.transform.SetParent(iconFrame.transform, false);
            var ovRt = ovGo.AddComponent<RectTransform>();
            ovRt.anchorMin = Vector2.zero;
            ovRt.anchorMax = Vector2.one;
            ovRt.offsetMin = new Vector2(4f, 4f);
            ovRt.offsetMax = new Vector2(-4f, -4f);
            cooldownOverlay = ovGo.AddComponent<Image>();
            cooldownOverlay.sprite = GetWhiteUiSprite();
            cooldownOverlay.color = new Color(0.08f, 0.07f, 0.18f, 0.76f);
            cooldownOverlay.type = Image.Type.Filled;
            cooldownOverlay.fillMethod = Image.FillMethod.Radial360;
            cooldownOverlay.fillOrigin = (int)Image.Origin360.Top;
            cooldownOverlay.fillClockwise = false;
            cooldownOverlay.fillAmount = 0f;
            cooldownOverlay.raycastTarget = false;
            ovGo.SetActive(false);

            countdownTmp = CreateTmpText(iconFrame.transform, "CountdownText", "",
                LootopiaTextStyle.Button, 18f, InkLight, TextAlignmentOptions.Center,
                Vector2.zero, Vector2.one, new Vector2(2f, 2f), new Vector2(-2f, -2f));
            countdownTmp.raycastTarget = false;

            float titleRightPad = reserveTopRight ? -54f : -12f;
            Vector2 titleAnchorMin = centerTitleVertically ? new Vector2(0f, 0f) : new Vector2(0f, 1f);
            Vector2 titleAnchorMax = new Vector2(1f, 1f);
            Vector2 titleOffsetMin = centerTitleVertically ? new Vector2(72f, 6f) : new Vector2(72f, -32f);
            Vector2 titleOffsetMax = centerTitleVertically ? new Vector2(titleRightPad, -6f) : new Vector2(titleRightPad, -8f);

            var titleTmp = CreateTmpText(card.transform, "SkillName", skillTitle,
                LootopiaTextStyle.Subheading, 16f, InkDark, TextAlignmentOptions.MidlineLeft,
                titleAnchorMin, titleAnchorMax, titleOffsetMin, titleOffsetMax);
            titleTmp.textWrappingMode = TextWrappingModes.NoWrap;
            titleTmp.enableAutoSizing = true;
            titleTmp.fontSizeMin = 12.5f;
            titleTmp.fontSizeMax = 16f;
            return card;
        }

        private static Sprite GetWhiteUiSprite()
        {
            if (s_whiteUiSprite == null)
            {
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                tex.filterMode = FilterMode.Point;
                tex.SetPixels32(new[]
                {
                    new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255),
                    new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255)
                });
                tex.Apply();
                s_whiteUiSprite = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 100f);
            }
            return s_whiteUiSprite;
        }

        private static Sprite BuildFallbackSkillIcon(bool isDash)
        {
            var tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            var col = isDash ? new Color32(96, 224, 216, 255) : new Color32(252, 206, 88, 255);
            var clear = new Color32(0, 0, 0, 0);
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 16; x++)
                    tex.SetPixel(x, y, (x >= 3 && x <= 12 && y >= 3 && y <= 12) ? col : clear);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 32f);
        }

        private static Sprite BuildParryShieldIcon()
        {
            const int s = 16;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            Color navy = LootopiaUIDesignSystem.DarkNavy;
            Color cyan = new Color32(128, 223, 223, 255);
            Color pink = LootopiaUIDesignSystem.SoftPink;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    int dx = Mathf.Abs(x - 7);
                    bool inShield = (y >= 8 && y <= 14 && dx <= 5) ||
                                    (y >= 4 && y < 8 && dx <= (y - 3)) ||
                                    (y >= 2 && y < 4 && dx <= (y - 1));
                    bool border = inShield && (y == 14 || dx == 5 || (y < 8 && dx == (y >= 4 ? y - 3 : y - 1)) || y == 2);
                    if (!inShield) tex.SetPixel(x, y, Color.clear);
                    else if (border) tex.SetPixel(x, y, navy);
                    else tex.SetPixel(x, y, (x == 7 || y == 10) ? pink : cyan);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 32f);
        }

        private Button CreateHudActionBtn(
            Transform parent, string name, string label, Sprite bgSprite, Sprite icon, Color textColor,
            ref float rightOffset, float width, UnityEngine.Events.UnityAction onClick)
        {
            var btn = CreatePocketButton(parent, name, label, 18f, bgSprite, textColor,
                new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(rightOffset - width, -60f), new Vector2(rightOffset, -14f), onClick, icon);
            rightOffset -= (width + 10f);
            return btn;
        }

        // =========================================================================
        // 2. UNIFIED POCKET GUI MODAL WINDOW FACTORY
        // =========================================================================

        private GameObject CreatePocketWindow(
            string name, string title, Sprite headerSprite, Sprite titleIcon, Color headerTextColor,
            float width, float height, bool showCloseBtn = true)
        {
            var win = CreateSlicedPanel(modalBackdrop.transform, name,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-width * 0.5f, -height * 0.5f), new Vector2(width * 0.5f, height * 0.5f),
                LootopiaUIDesignSystem.WindowCream);
            LootopiaUIDesignSystem.AddWindowShadow(win);
            win.AddComponent<RetroPanelAnimator>();

            // Unified Retro Pixel-Art Pink / Rose Header Bar (matching Ransel ID & Edukasi ID)
            bool useRose = headerSprite == panelBerry || name == "EducationPanel" || name == "GameOverPanel";
            Sprite resolvedHeader = useRose ? LootopiaUIDesignSystem.HeaderRose : LootopiaUIDesignSystem.HeaderPink;
            var header = CreateSlicedPanel(win.transform, "HeaderBar",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(10f, -72f), new Vector2(-10f, -10f),
                resolvedHeader);

            float titleLeft = 20f;
            if (titleIcon != null)
            {
                CreateIcon(header.transform, "HeaderIcon", titleIcon,
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16f, -17f), new Vector2(50f, 17f));
                titleLeft = 62f;
            }

            CreateTmpText(header.transform, "HeaderTitle", title, LootopiaTextStyle.Heading, 29f, LootopiaUIDesignSystem.InkLight, TextAlignmentOptions.MidlineLeft,
                Vector2.zero, Vector2.one, new Vector2(titleLeft, 0f), new Vector2(showCloseBtn ? -66f : -20f, 0f));

            if (showCloseBtn)
            {
                var closeGo = new GameObject("CloseBtn");
                closeGo.transform.SetParent(header.transform, false);
                var crt = closeGo.AddComponent<RectTransform>();
                crt.anchorMin = new Vector2(1f, 0.5f);
                crt.anchorMax = new Vector2(1f, 0.5f);
                crt.offsetMin = new Vector2(-54f, -21f);
                crt.offsetMax = new Vector2(-12f, 21f);
                var cImg = closeGo.AddComponent<Image>();
                cImg.sprite = LootopiaUIDesignSystem.CloseSquare;
                cImg.preserveAspect = true;

                var btn = closeGo.AddComponent<Button>();
                ApplyButtonColorBlock(btn);
                MenuButtonPolish.Attach(btn);
                UIButtonClickSfx.Attach(btn);
                btn.onClick.AddListener(() =>
                {
                    if (openedAppFromPhone)
                    {
                        gsm?.UIState?.OpenPanel(UIPanelType.Phone);
                    }
                    else
                    {
                        gsm?.UIState?.CloseAll();
                    }
                });
            }

            win.SetActive(false);
            return win;
        }

        // =========================================================================
        // 3. ALL 10 GAMEPLAY UI PANELS (Ransel ID & Edukasi ID Retro Pastel System)
        // =========================================================================

        private void SetShopTab(bool showUpgradeBuy)
        {
            shopUpgradeBuyTabActive = showUpgradeBuy;
            if (shopSellContainer != null) shopSellContainer.SetActive(!showUpgradeBuy);
            if (shopUpgradeBuyContainer != null) shopUpgradeBuyContainer.SetActive(showUpgradeBuy);
            RefreshAllUI();
        }

        private void BuildInventoryPanel()
        {
            // Unified 2-Tab SHOP UI (SELL + UPGRADE / BUY), bound to [I] and Shop HUD button
            inventoryPanel = CreatePocketWindow("InventoryPanel", "LOOTOPIA SHOP", panelPink, iconCoin, LootopiaUIDesignSystem.InkLight, 1060f, 650f);
            BindWindowTitle(inventoryPanel, "shop_title");

            // Top Tab Bar: [SELL] [UPGRADE / BUY] + Live Wallet Balance Pill
            shopTabSellBtn = CreatePocketButton(inventoryPanel.transform, "ShopTabSellBtn", "SELL", 18.5f,
                LootopiaUIDesignSystem.ListSelectedPink, LootopiaUIDesignSystem.InkLight,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22f, -138f), new Vector2(246f, -90f),
                () => SetShopTab(false), iconBag);
            shopTabSellImg = shopTabSellBtn.GetComponent<Image>();
            shopTabSellText = shopTabSellBtn.GetComponentInChildren<TextMeshProUGUI>();
            BindBtnLoc(shopTabSellBtn, "shop_tab_sell");

            shopTabUpgradeBuyBtn = CreatePocketButton(inventoryPanel.transform, "ShopTabUpgradeBuyBtn", "UPGRADE / BUY", 18.5f,
                LootopiaUIDesignSystem.ListNormalGray, LootopiaUIDesignSystem.InkDark,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(256f, -138f), new Vector2(512f, -90f),
                () => SetShopTab(true), iconCoin);
            shopTabUpgradeBuyImg = shopTabUpgradeBuyBtn.GetComponent<Image>();
            shopTabUpgradeBuyText = shopTabUpgradeBuyBtn.GetComponentInChildren<TextMeshProUGUI>();
            BindBtnLoc(shopTabUpgradeBuyBtn, "shop_tab_upgrade_buy");

            var walletBar = CreateSlicedPanel(inventoryPanel.transform, "ShopWalletPill",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(526f, -138f), new Vector2(-22f, -90f),
                FallbackSprite(cardGold, panelGold));
            shopWalletText = CreateTmpText(walletBar.transform, "WalletText", "Wallet: 50.00 LMN",
                LootopiaTextStyle.Subheading, 19f, InkDark, TextAlignmentOptions.Center,
                Vector2.zero, Vector2.one, new Vector2(12f, 2f), new Vector2(-12f, -2f));
            shopWalletText.textWrappingMode = TextWrappingModes.NoWrap;
            shopWalletText.enableAutoSizing = true;
            shopWalletText.fontSizeMin = 13f;
            shopWalletText.fontSizeMax = 19f;

            // =====================================================================
            // TAB 1: SELL CONTAINER (Material List + Quantity Selector + Sell)
            // =====================================================================
            shopSellContainer = new GameObject("ShopSellTab");
            shopSellContainer.transform.SetParent(inventoryPanel.transform, false);
            var sellRt = shopSellContainer.AddComponent<RectTransform>();
            sellRt.anchorMin = Vector2.zero; sellRt.anchorMax = Vector2.one;
            sellRt.offsetMin = Vector2.zero; sellRt.offsetMax = Vector2.zero;

            var items = LootopiaCatalog.AllItems;
            for (int i = 0; i < items.Length; i++)
            {
                int idx = i;
                float top = -152f - i * 74f;
                var rowBtn = CreatePocketButton(shopSellContainer.transform, $"InvItemBtn_{items[i]}", items[i].ToString(), 18.5f,
                    i == 0 ? LootopiaUIDesignSystem.ListSelectedPink : LootopiaUIDesignSystem.ListNormalGray,
                    i == 0 ? LootopiaUIDesignSystem.InkLight : LootopiaUIDesignSystem.InkDark,
                    new Vector2(0f, 1f), new Vector2(0.375f, 1f),
                    new Vector2(22f, top - 62f), new Vector2(-6f, top), () =>
                    {
                        selectedInvIndex = idx;
                        selectedSellQty = 1;
                        RefreshAllUI();
                    }, GetItemSprite(items[i]));
                invListBtnImages[i] = rowBtn.GetComponent<Image>();
                invListBtnTexts[i] = rowBtn.GetComponentInChildren<TextMeshProUGUI>();
                if (invListBtnTexts[i] != null)
                {
                    invListBtnTexts[i].alignment = TextAlignmentOptions.MidlineLeft;
                }
            }

            invSellAllBtn = CreatePocketButton(shopSellContainer.transform, "InvSellAllBtn", "SELL ALL", 19f,
                LootopiaUIDesignSystem.ListSelectedPink, LootopiaUIDesignSystem.InkLight,
                new Vector2(0f, 0f), new Vector2(0.375f, 0f),
                new Vector2(22f, 22f), new Vector2(-6f, 76f), () =>
                {
                    if (gsm == null || Time.unscaledTime - lastTradeUnscaledTime < 0.08f) return;
                    lastTradeUnscaledTime = Time.unscaledTime;
                    int sold = gsm.SellAllMaterials(out float earned);
                    if (sold == 0)
                    {
                        gsm.Sfx?.Play(SfxType.Error);
                        gsm.UIState?.Notify(LootopiaLocalization.Get("merch_err_empty_bag"), true);
                    }
                    else
                    {
                        gsm.UIState?.Notify(LootopiaLocalization.Format("merch_thanks_everything", earned), false);
                        RefreshAllUI();
                    }
                });
            BindBtnLoc(invSellAllBtn, "shop_sell_all_btn");

            LootopiaUIDesignSystem.CreateVerticalDivider(shopSellContainer.transform, "InvDivider", 0.39f, 22f, -148f);

            var detailCard = CreateSlicedPanel(shopSellContainer.transform, "DetailCard",
                new Vector2(0.408f, 0f), new Vector2(1f, 1f),
                new Vector2(0f, 84f), new Vector2(-22f, -152f),
                LootopiaUIDesignSystem.CardPinkFrame);

            var portraitSlot = CreateSlicedPanel(detailCard.transform, "PortraitSlot",
                new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(18f, -146f), new Vector2(146f, -18f),
                LootopiaUIDesignSystem.PortraitSlot);
            invDetailIcon = CreateIcon(portraitSlot.transform, "Icon", GetItemSprite(items[0]),
                Vector2.zero, Vector2.one, new Vector2(14f, 14f), new Vector2(-14f, -14f));

            var namePill = CreateSlicedPanel(detailCard.transform, "NamePill",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(160f, -56f), new Vector2(-18f, -18f),
                LootopiaUIDesignSystem.CardPinkFrame);
            invDetailNameText = CreateTmpText(namePill.transform, "Name", "", LootopiaTextStyle.Subheading, 20f, LootopiaUIDesignSystem.InkDark, TextAlignmentOptions.MidlineLeft,
                Vector2.zero, Vector2.one, new Vector2(14f, 0f), new Vector2(-12f, 0f));

            var qtyPill = CreateSlicedPanel(detailCard.transform, "QtyPill",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(160f, -100f), new Vector2(-18f, -64f),
                LootopiaUIDesignSystem.CardPinkFrame);
            invDetailQtyText = CreateTmpText(qtyPill.transform, "Qty", "", LootopiaTextStyle.Body, 18.5f, LootopiaUIDesignSystem.InkDark, TextAlignmentOptions.MidlineLeft,
                Vector2.zero, Vector2.one, new Vector2(14f, 0f), new Vector2(-12f, 0f));

            var valPill = CreateSlicedPanel(detailCard.transform, "ValuePill",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(160f, -146f), new Vector2(-18f, -108f),
                LootopiaUIDesignSystem.CardPinkFrame);
            invDetailValueText = CreateTmpText(valPill.transform, "Value", "", LootopiaTextStyle.Body, 17.5f, LootopiaUIDesignSystem.InkDark, TextAlignmentOptions.MidlineLeft,
                Vector2.zero, Vector2.one, new Vector2(14f, 0f), new Vector2(-12f, 0f));
            invDetailValueText.enableAutoSizing = true;
            invDetailValueText.fontSizeMin = 12.5f;
            invDetailValueText.fontSizeMax = 17.5f;

            var descBox = CreateSlicedPanel(detailCard.transform, "DescBox",
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(18f, 84f), new Vector2(-18f, -160f),
                LootopiaUIDesignSystem.CardPinkFrame);
            invDetailDescText = CreateTmpText(descBox.transform, "Desc", "", LootopiaTextStyle.Body, 19f, LootopiaUIDesignSystem.InkDark, TextAlignmentOptions.TopLeft,
                Vector2.zero, Vector2.one, new Vector2(16f, 12f), new Vector2(-16f, -12f));
            invDetailDescText.enableAutoSizing = true;
            invDetailDescText.fontSizeMin = 14f;
            invDetailDescText.fontSizeMax = 19f;

            // Quantity Selector & Sell Selected Button Row inside Detail Card
            invSellMinusBtn = CreatePocketButton(detailCard.transform, "SellMinusBtn", "-", 22f, panelGrey, InkDark,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(18f, 18f), new Vector2(70f, 70f), () =>
                {
                    selectedSellQty = Mathf.Max(1, selectedSellQty - 1);
                    RefreshAllUI();
                });
            var qtyDisp = CreateSlicedPanel(detailCard.transform, "SellQtyBox",
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(76f, 18f), new Vector2(132f, 70f),
                FallbackSprite(cardCream, panelCream));
            invSellQtyText = CreateTmpText(qtyDisp.transform, "QtyVal", "1", LootopiaTextStyle.Subheading, 20f, InkDark, TextAlignmentOptions.Center,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            invSellPlusBtn = CreatePocketButton(detailCard.transform, "SellPlusBtn", "+", 22f, panelGrey, InkDark,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(138f, 18f), new Vector2(190f, 70f), () =>
                {
                    var curId = LootopiaCatalog.AllItems[Mathf.Clamp(selectedInvIndex, 0, LootopiaCatalog.AllItems.Length - 1)];
                    int owned = gsm != null ? gsm.Inventory.GetQuantity(curId) : 0;
                    selectedSellQty = Mathf.Clamp(selectedSellQty + 1, 1, Mathf.Max(1, owned));
                    RefreshAllUI();
                });
            invSellMaxBtn = CreatePocketButton(detailCard.transform, "SellMaxBtn", "MAX", 15f, panelPeach, InkDark,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(196f, 18f), new Vector2(262f, 70f), () =>
                {
                    var curId = LootopiaCatalog.AllItems[Mathf.Clamp(selectedInvIndex, 0, LootopiaCatalog.AllItems.Length - 1)];
                    int owned = gsm != null ? gsm.Inventory.GetQuantity(curId) : 0;
                    selectedSellQty = Mathf.Max(1, owned);
                    RefreshAllUI();
                });
            invSellSelectedBtn = CreatePocketButton(detailCard.transform, "SellSelectedBtn", "Sell (1)", 17.5f, panelMint, InkDark,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(272f, 18f), new Vector2(-18f, 70f), () =>
                {
                    if (gsm == null || Time.unscaledTime - lastTradeUnscaledTime < 0.08f) return;
                    lastTradeUnscaledTime = Time.unscaledTime;
                    var curId = LootopiaCatalog.AllItems[Mathf.Clamp(selectedInvIndex, 0, LootopiaCatalog.AllItems.Length - 1)];
                    if (selectedSellQty > 0 && gsm.SellMaterial(curId, selectedSellQty, out _))
                    {
                        RefreshAllUI();
                    }
                    else
                    {
                        gsm.Sfx?.Play(SfxType.Error);
                    }
                });
            invSellSelectedBtnText = invSellSelectedBtn.GetComponentInChildren<TextMeshProUGUI>();
            if (invSellSelectedBtnText != null)
            {
                invSellSelectedBtnText.enableAutoSizing = true;
                invSellSelectedBtnText.fontSizeMin = 12.5f;
                invSellSelectedBtnText.fontSizeMax = 17.5f;
            }

            var footer = CreateSlicedPanel(shopSellContainer.transform, "SummaryFooter",
                new Vector2(0.408f, 0f), new Vector2(1f, 0f), new Vector2(0f, 22f), new Vector2(-22f, 74f),
                LootopiaUIDesignSystem.CardPinkFrame);
            inventorySummaryText = CreateTmpText(footer.transform, "Summary", "", LootopiaTextStyle.Button, 18f, LootopiaUIDesignSystem.InkDark, TextAlignmentOptions.Center,
                Vector2.zero, Vector2.one, new Vector2(14f, 4f), new Vector2(-14f, -4f));

            // =====================================================================
            // TAB 2: UPGRADE / BUY CONTAINER (Dragonseal Key, Weapon Upgrade, Potion)
            // =====================================================================
            shopUpgradeBuyContainer = new GameObject("ShopUpgradeBuyTab");
            shopUpgradeBuyContainer.transform.SetParent(inventoryPanel.transform, false);
            var upgRt = shopUpgradeBuyContainer.AddComponent<RectTransform>();
            upgRt.anchorMin = Vector2.zero; upgRt.anchorMax = Vector2.one;
            upgRt.offsetMin = Vector2.zero; upgRt.offsetMax = Vector2.zero;

            // Card 1: BUY — Dragonseal Key (150 LMN)
            var keyCard = CreateSlicedPanel(shopUpgradeBuyContainer.transform, "ShopCard_DragonsealKey",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(22f, -296f), new Vector2(-22f, -156f),
                LootopiaUIDesignSystem.CardPinkFrame);
            var keyIconFrame = CreateSlicedPanel(keyCard.transform, "IconSlot",
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, -44f), new Vector2(106f, 44f),
                LootopiaUIDesignSystem.PortraitSlot);
            CreateIcon(keyIconFrame.transform, "Icon", FallbackSprite(iconCoin, lumenIcon),
                Vector2.zero, Vector2.one, new Vector2(14f, 14f), new Vector2(-14f, -14f));
            var keyTitle = CreateTmpText(keyCard.transform, "Title", "Dragonseal Key", LootopiaTextStyle.Heading, 22f, InkDark, TextAlignmentOptions.MidlineLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(122f, -42f), new Vector2(-260f, -10f));
            BindLoc(keyTitle, "shop_key_name");
            var keyDesc = CreateTmpText(keyCard.transform, "Desc", "", LootopiaTextStyle.Body, 16.5f, InkMuted, TextAlignmentOptions.TopLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(122f, -96f), new Vector2(-260f, -44f));
            keyDesc.enableAutoSizing = true; keyDesc.fontSizeMin = 12.5f; keyDesc.fontSizeMax = 16.5f;
            BindLoc(keyDesc, "shop_key_desc");
            shopKeyStatusText = CreateTmpText(keyCard.transform, "Status", "", LootopiaTextStyle.Button, 16f, ProfitGreen, TextAlignmentOptions.MidlineLeft,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(122f, 12f), new Vector2(-260f, 40f));
            shopKeyBuyBtn = CreatePocketButton(keyCard.transform, "BuyDragonsealKeyBtn", "Buy (150 LMN)", 18.5f, panelGold, InkDark,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-240f, -30f), new Vector2(-18f, 30f), () =>
                {
                    if (gsm == null || Time.unscaledTime - lastTradeUnscaledTime < 0.08f) return;
                    lastTradeUnscaledTime = Time.unscaledTime;
                    if (!gsm.TryBuyDragonsealKey(out _)) gsm.Sfx?.Play(SfxType.Error);
                    RefreshAllUI();
                }, iconCoin);
            shopKeyBuyBtnText = shopKeyBuyBtn.GetComponentInChildren<TextMeshProUGUI>();

            // Card 2: UPGRADE — Weapon Upgrade (Existing Tier 0..3 System)
            var wepCard = CreateSlicedPanel(shopUpgradeBuyContainer.transform, "ShopCard_WeaponUpgrade",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(22f, -450f), new Vector2(-22f, -310f),
                LootopiaUIDesignSystem.CardPinkFrame);
            var wepIconFrame = CreateSlicedPanel(wepCard.transform, "IconSlot",
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, -44f), new Vector2(106f, 44f),
                LootopiaUIDesignSystem.PortraitSlot);
            CreateIcon(wepIconFrame.transform, "Icon", iconSkillPowerStrike != null ? iconSkillPowerStrike : BuildFallbackSkillIcon(false),
                Vector2.zero, Vector2.one, new Vector2(14f, 14f), new Vector2(-14f, -14f));
            var wepTitle = CreateTmpText(wepCard.transform, "Title", "Weapon Upgrade", LootopiaTextStyle.Heading, 22f, InkDark, TextAlignmentOptions.MidlineLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(122f, -44f), new Vector2(-260f, -12f));
            BindLoc(wepTitle, "shop_weapon_name");
            shopWeaponDescText = CreateTmpText(wepCard.transform, "Desc", "", LootopiaTextStyle.Body, 17.5f, InkMuted, TextAlignmentOptions.TopLeft,
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(122f, 14f), new Vector2(-260f, -48f));
            shopWeaponDescText.enableAutoSizing = true; shopWeaponDescText.fontSizeMin = 13f; shopWeaponDescText.fontSizeMax = 17.5f;
            shopWeaponUpgradeBtn = CreatePocketButton(wepCard.transform, "UpgradeWeaponBtn", "Upgrade (120 LMN)", 18.5f, panelMint, InkDark,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-240f, -30f), new Vector2(-18f, 30f), () =>
                {
                    if (gsm == null || Time.unscaledTime - lastTradeUnscaledTime < 0.08f) return;
                    lastTradeUnscaledTime = Time.unscaledTime;
                    if (!gsm.TryUpgradeWeapon(out string msg))
                    {
                        gsm.Sfx?.Play(SfxType.Error);
                        gsm.UIState?.Notify(msg, true);
                    }
                    RefreshAllUI();
                });
            shopWeaponUpgradeBtnText = shopWeaponUpgradeBtn.GetComponentInChildren<TextMeshProUGUI>();

            // Card 3: BUY — Health Potion (Existing 45 LMN, +3 HP, Max 5)
            var potCard = CreateSlicedPanel(shopUpgradeBuyContainer.transform, "ShopCard_HealthPotion",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(22f, -604f), new Vector2(-22f, -464f),
                LootopiaUIDesignSystem.CardPinkFrame);
            var potIconFrame = CreateSlicedPanel(potCard.transform, "IconSlot",
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, -44f), new Vector2(106f, 44f),
                LootopiaUIDesignSystem.PortraitSlot);
            CreateIcon(potIconFrame.transform, "Icon", FallbackSprite(iconHeart, heartIcon),
                Vector2.zero, Vector2.one, new Vector2(14f, 14f), new Vector2(-14f, -14f));
            var potTitle = CreateTmpText(potCard.transform, "Title", $"Health Potion (+{LootopiaRules.HealthPotionHealAmount} HP)", LootopiaTextStyle.Heading, 22f, InkDark, TextAlignmentOptions.MidlineLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(122f, -44f), new Vector2(-360f, -12f));
            potTitle.text = LootopiaLocalization.Format("shop_potion_name", LootopiaRules.HealthPotionHealAmount);
            shopPotionDescText = CreateTmpText(potCard.transform, "Desc", "", LootopiaTextStyle.Body, 17.5f, InkMuted, TextAlignmentOptions.TopLeft,
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(122f, 14f), new Vector2(-360f, -48f));
            shopPotionDescText.enableAutoSizing = true; shopPotionDescText.fontSizeMin = 13f; shopPotionDescText.fontSizeMax = 17.5f;
            shopPotionBuyBtn = CreatePocketButton(potCard.transform, "BuyPotionBtn", "Buy (45 LMN)", 17.5f, panelCyan, InkDark,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-346f, -30f), new Vector2(-166f, 30f), () =>
                {
                    if (gsm == null || Time.unscaledTime - lastTradeUnscaledTime < 0.08f) return;
                    lastTradeUnscaledTime = Time.unscaledTime;
                    if (!gsm.TryBuyHealthPotion(out string msg))
                    {
                        gsm.Sfx?.Play(SfxType.Error);
                        gsm.UIState?.Notify(msg, true);
                    }
                    RefreshAllUI();
                });
            shopPotionBuyBtnText = shopPotionBuyBtn.GetComponentInChildren<TextMeshProUGUI>();
            shopPotionUseBtn = CreatePocketButton(potCard.transform, "UsePotionBtn", "Use [R]", 17.5f, panelPeach, InkDark,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-156f, -30f), new Vector2(-18f, 30f), () =>
                {
                    if (gsm == null || Time.unscaledTime - lastTradeUnscaledTime < 0.08f) return;
                    lastTradeUnscaledTime = Time.unscaledTime;
                    if (!gsm.TryUseHealthPotion(out string msg))
                    {
                        gsm.Sfx?.Play(SfxType.Error);
                        gsm.UIState?.Notify(msg, true);
                    }
                    RefreshAllUI();
                });
            BindBtnLoc(shopPotionUseBtn, "shop_potion_use_btn");

            SetShopTab(false);
        }

        private void BuildWalletPanel()
        {
            walletPanel = CreatePocketWindow("WalletPanel", "DIGITAL WALLET & PORTOFOLIO", panelCyan, iconWallet, InkDark, 1100f, 660f);
            BindWindowTitle(walletPanel, "wallet_title");

            // 3 Pocket KPI Cards row
            var kpi1 = CreateSlicedPanel(walletPanel.transform, "KpiLumen",
                new Vector2(0f, 1f), new Vector2(0.32f, 1f), new Vector2(24f, -172f), new Vector2(-6f, -94f),
                FallbackSprite(cardGold, panelGold));
            walletLumenKpi = CreateTmpText(kpi1.transform, "Text", "", LootopiaTextStyle.Subheading, 24f, InkDark, TextAlignmentOptions.Center,
                Vector2.zero, Vector2.one, new Vector2(12f, 6f), new Vector2(-12f, -6f));

            var kpi2 = CreateSlicedPanel(walletPanel.transform, "KpiPortfolio",
                new Vector2(0.33f, 1f), new Vector2(0.66f, 1f), new Vector2(6f, -172f), new Vector2(-6f, -94f),
                FallbackSprite(cardCyan, panelCyan));
            walletPortfolioKpi = CreateTmpText(kpi2.transform, "Text", "", LootopiaTextStyle.Subheading, 22f, InkDark, TextAlignmentOptions.Center,
                Vector2.zero, Vector2.one, new Vector2(12f, 6f), new Vector2(-12f, -6f));

            var kpi3 = CreateSlicedPanel(walletPanel.transform, "KpiNetWorth",
                new Vector2(0.67f, 1f), new Vector2(1f, 1f), new Vector2(6f, -172f), new Vector2(-24f, -94f),
                FallbackSprite(cardPeach, panelPeach));
            walletNetWorthKpi = CreateTmpText(kpi3.transform, "Text", "", LootopiaTextStyle.Subheading, 22f, InkDark, TextAlignmentOptions.Center,
                Vector2.zero, Vector2.one, new Vector2(12f, 6f), new Vector2(-12f, -6f));

            BindLoc(CreateTmpText(walletPanel.transform, "HoldingsTitle", "Kepemilikan Aset Kripto", LootopiaTextStyle.Subheading, 22f, InkDark, TextAlignmentOptions.MidlineLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(28f, -214f), new Vector2(-28f, -180f)), "wallet_holdings_title");

            var holdBox = CreateSlicedPanel(walletPanel.transform, "HoldingsBox",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -356f), new Vector2(-24f, -218f),
                LootopiaUIDesignSystem.CardPinkFrame);
            walletHoldingsText = CreateTmpText(holdBox.transform, "HoldingsText", "", LootopiaTextStyle.Body, 19f, InkDark, TextAlignmentOptions.TopLeft,
                Vector2.zero, Vector2.one, new Vector2(18f, 12f), new Vector2(-18f, -12f));

            BindLoc(CreateTmpText(walletPanel.transform, "HistTitle", "Riwayat Transaksi Terbaru", LootopiaTextStyle.Subheading, 22f, InkDark, TextAlignmentOptions.MidlineLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(28f, -398f), new Vector2(-28f, -364f)), "wallet_history_title");

            var histBox = CreateSlicedPanel(walletPanel.transform, "HistBox",
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(24f, 66f), new Vector2(-24f, -402f),
                LootopiaUIDesignSystem.CardPinkFrame);
            walletHistoryText = CreateTmpText(histBox.transform, "HistText", "", LootopiaTextStyle.Caption, 18f, InkDark, TextAlignmentOptions.TopLeft,
                Vector2.zero, Vector2.one, new Vector2(18f, 12f), new Vector2(-18f, -12f));

            var incBar = CreateSlicedPanel(walletPanel.transform, "IncomeBreakdownBar",
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(24f, 18f), new Vector2(-24f, 58f),
                FallbackSprite(cardGold, panelGold));
            walletIncomeBreakdownText = CreateTmpText(incBar.transform, "BreakdownText", "", LootopiaTextStyle.Caption, 16.5f, InkDark, TextAlignmentOptions.Center,
                Vector2.zero, Vector2.one, new Vector2(12f, 2f), new Vector2(-12f, -2f));
            walletIncomeBreakdownText.textWrappingMode = TextWrappingModes.NoWrap;
            walletIncomeBreakdownText.enableAutoSizing = true;
            walletIncomeBreakdownText.fontSizeMin = 12f;
            walletIncomeBreakdownText.fontSizeMax = 16.5f;
        }

        private void BuildExchangePanel()
        {
            exchangePanel = CreatePocketWindow("ExchangePanel", "LOOTOPIA CRYPTO EXCHANGE", panelNavy, iconExchange, AccentGold, 1150f, 730f);
            BindWindowTitle(exchangePanel, "exch_title");

            var syms = new[] { CryptoSymbol.LST, CryptoSymbol.CRN, CryptoSymbol.AET };
            for (int i = 0; i < syms.Length; i++)
            {
                CryptoSymbol sym = syms[i];
                float x0 = 24f + i * 246f;
                var btn = CreatePocketButton(exchangePanel.transform, $"Tab_{sym}", sym.ToString(), 19f, panelCream, InkDark,
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x0, -158f), new Vector2(x0 + 234f, -92f), () =>
                    {
                        selectedCoin = sym;
                        RefreshAllUI();
                    });
                coinTabImages[i] = btn.GetComponent<Image>();
                var tabTmp = btn.GetComponentInChildren<TextMeshProUGUI>();
                if (tabTmp != null)
                {
                    tabTmp.textWrappingMode = TextWrappingModes.Normal;
                    tabTmp.lineSpacing = 2f;
                }
                coinTabTexts[i] = tabTmp;
            }

            BindBtnLoc(CreatePocketButton(exchangePanel.transform, "SimTickBtn", "Simulasi Tick Pasar", 19f, panelNavy, InkLight,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-296f, -152f), new Vector2(-24f, -96f), () =>
                {
                    if (gsm?.Market != null && !gsm.Market.TriggerManualMarketTick(out string msg))
                    {
                        gsm.Sfx?.Play(SfxType.Error);
                        gsm.UIState?.Notify(msg, true);
                    }
                }), "exch_sim_tick");

            exchangeHeaderText = CreateTmpText(exchangePanel.transform, "CoinHeader", "", LootopiaTextStyle.Subheading, 19.5f, InkDark, TextAlignmentOptions.MidlineLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(28f, -204f), new Vector2(-28f, -166f));
            exchangeHeaderText.textWrappingMode = TextWrappingModes.NoWrap;
            exchangeHeaderText.enableAutoSizing = true;
            exchangeHeaderText.fontSizeMin = 13f;
            exchangeHeaderText.fontSizeMax = 19.5f;

            // High-contrast Dark Navy Bezel for Crisp Price Chart Readability
            var chartBox = CreateSlicedPanel(exchangePanel.transform, "ChartBox",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -446f), new Vector2(-24f, -210f),
                FallbackSprite(panelNavy, panelSprite));
            exchangeChartRangeText = CreateTmpText(chartBox.transform, "Range", "", LootopiaTextStyle.Caption, 18f, AccentCyan, TextAlignmentOptions.TopLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(18f, -40f), new Vector2(-18f, -12f));

            var chartGo = new GameObject("PriceChart");
            chartGo.transform.SetParent(chartBox.transform, false);
            var crt = chartGo.AddComponent<RectTransform>();
            crt.anchorMin = Vector2.zero;
            crt.anchorMax = Vector2.one;
            crt.offsetMin = new Vector2(16f, 14f);
            crt.offsetMax = new Vector2(-16f, -42f);
            priceChart = chartGo.AddComponent<PriceChartGraphic>();

            // Market Event Box
            var evBox = CreateSlicedPanel(exchangePanel.transform, "EventBox",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -534f), new Vector2(-24f, -456f),
                FallbackSprite(cardPeach, panelPeach));
            exchangeEventText = CreateTmpText(evBox.transform, "EventText", "", LootopiaTextStyle.Body, 18.5f, InkDark, TextAlignmentOptions.MidlineLeft,
                Vector2.zero, Vector2.one, new Vector2(18f, 6f), new Vector2(-18f, -6f));
            exchangeEventText.textWrappingMode = TextWrappingModes.Normal;
            exchangeEventText.enableAutoSizing = true;
            exchangeEventText.fontSizeMin = 13f;
            exchangeEventText.fontSizeMax = 18.5f;

            // Holding summary bar
            var holdBar = CreateSlicedPanel(exchangePanel.transform, "HoldingBar",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -592f), new Vector2(-24f, -544f),
                FallbackSprite(cardCyan, panelCyan));
            exchangeHoldingText = CreateTmpText(holdBar.transform, "Holding", "", LootopiaTextStyle.Body, 20f, InkDark, TextAlignmentOptions.MidlineLeft,
                Vector2.zero, Vector2.one, new Vector2(16f, 0f), new Vector2(-16f, 0f));

            // Buy (Mint) & Sell (Pink/Berry) Trade Controls
            BindBtnLoc(CreateTradeButton(exchangePanel.transform, "Buy05", "Beli 0.5", 24f, true, 0.5f), "exch_buy_05");
            BindBtnLoc(CreateTradeButton(exchangePanel.transform, "Buy1", "Beli 1", 196f, true, 1f), "exch_buy_1");
            BindBtnLoc(CreateTradeButton(exchangePanel.transform, "Buy5", "Beli 5", 368f, true, 5f), "exch_buy_5");

            exchSell05Btn = CreateTradeButton(exchangePanel.transform, "Sell05", "Jual 0.5", 580f, false, 0.5f);
            BindBtnLoc(exchSell05Btn, "exch_sell_05");
            exchSell1Btn = CreateTradeButton(exchangePanel.transform, "Sell1", "Jual 1", 752f, false, 1f);
            BindBtnLoc(exchSell1Btn, "exch_sell_1");
            exchSellAllBtn = CreatePocketButton(exchangePanel.transform, "SellAllCoin", "Jual Semua", 20f, panelBerry, InkLight,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(924f, 24f), new Vector2(1126f, 84f), () =>
                {
                    float held = gsm.Market.GetCoin(selectedCoin).UnitsHeld;
                    ExecuteTrade(false, held);
                });
            BindBtnLoc(exchSellAllBtn, "exch_sell_all");
        }

        private Button CreateTradeButton(Transform parent, string name, string label, float x, bool isBuy, float units)
        {
            return CreatePocketButton(parent, name, label, 20f,
                isBuy ? panelMint : panelPink, InkDark,
                new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(x, 24f), new Vector2(x + 158f, 84f), () => ExecuteTrade(isBuy, units));
        }

        private void ExecuteTrade(bool isBuy, float units)
        {
            if (gsm == null || gsm.Market == null) return;
            if (Time.unscaledTime - lastTradeUnscaledTime < 0.18f) return;
            lastTradeUnscaledTime = Time.unscaledTime;

            bool ok = isBuy
                ? gsm.Market.BuyUnits(selectedCoin, units, out string msg)
                : gsm.Market.SellUnits(selectedCoin, units, out msg);

            gsm.Sfx?.Play(ok ? SfxType.CryptoTrade : SfxType.Error);
            gsm.UIState?.Notify(msg, !ok);
            RefreshAllUI();
        }

        private void BuildEducationPanel()
        {
            educationPanel = CreatePocketWindow("EducationPanel", "EDUKASI", panelBerry, iconEdu, LootopiaUIDesignSystem.InkLight, 1040f, 620f);
            BindWindowTitle(educationPanel, "edu_title");

            // Left Column: Vertical Chapter List (BAGIAN I..IV — Pink Selected / Gray Unselected, exact Edukasi ID layout)
            for (int i = 0; i < EduTitleKeys.Length; i++)
            {
                int idx = i;
                float top = -92f - i * 68f;
                var btn = CreatePocketButton(educationPanel.transform, $"EduTab_{i}", $"BAGIAN {i + 1}", 20f,
                    i == 0 ? LootopiaUIDesignSystem.ListSelectedPink : LootopiaUIDesignSystem.ListNormalGray,
                    i == 0 ? LootopiaUIDesignSystem.InkLight : LootopiaUIDesignSystem.InkDark,
                    new Vector2(0f, 1f), new Vector2(0.335f, 1f),
                    new Vector2(22f, top - 56f), new Vector2(-6f, top), () =>
                    {
                        selectedEduTopic = idx;
                        RefreshAllUI();
                    });
                eduTabImages[i] = btn.GetComponent<Image>();
                eduTabTexts[i] = btn.GetComponentInChildren<TextMeshProUGUI>();
                if (eduTabTexts[i] != null) eduTabTexts[i].alignment = TextAlignmentOptions.MidlineLeft;
            }

            // Dark Navy Vertical Divider Track (matching Edukasi ID)
            LootopiaUIDesignSystem.CreateVerticalDivider(educationPanel.transform, "EduDivider", 0.35f, 22f, -86f);

            // Right Column: Pink-Framed Cream Reading Area with Top Header Pill ("DARI: DEV.")
            var rightCard = CreateSlicedPanel(educationPanel.transform, "EduReadingCard",
                new Vector2(0.368f, 0f), new Vector2(1f, 1f),
                new Vector2(0f, 22f), new Vector2(-22f, -86f),
                LootopiaUIDesignSystem.CardPinkFrame);

            var titlePill = CreateSlicedPanel(rightCard.transform, "TopicHeaderPill",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -62f), new Vector2(-16f, -14f),
                LootopiaUIDesignSystem.CardPinkFrame);
            eduTitleText = CreateTmpText(titlePill.transform, "TopicTitle", "DARI: DEV.", LootopiaTextStyle.Subheading, 21f, LootopiaUIDesignSystem.RoseHeader, TextAlignmentOptions.MidlineLeft,
                Vector2.zero, Vector2.one, new Vector2(16f, 0f), new Vector2(-16f, 0f));
            eduTitleText.enableAutoSizing = true;
            eduTitleText.fontSizeMin = 14f;
            eduTitleText.fontSizeMax = 21f;

            var bodyBox = CreateSlicedPanel(rightCard.transform, "BodyBox",
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(16f, 16f), new Vector2(-16f, -74f),
                LootopiaUIDesignSystem.CardPinkFrame);
            eduBodyText = CreateTmpText(bodyBox.transform, "TopicBody", "", LootopiaTextStyle.Body, 21f, LootopiaUIDesignSystem.InkDark, TextAlignmentOptions.TopLeft,
                Vector2.zero, Vector2.one, new Vector2(20f, 18f), new Vector2(-20f, -18f));
        }

        private void BuildPausePanel()
        {
            pausePanel = CreatePocketWindow("PausePanel", "GAME DIJEDA", panelNavy, iconExit, InkLight, 560f, 430f);
            BindWindowTitle(pausePanel, "pause_title");

            BindBtnLoc(CreatePocketButton(pausePanel.transform, "ResumeBtn", "Lanjutkan Petualangan", 23f, panelMint, InkDark,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-200f, 34f), new Vector2(200f, 96f), () =>
                {
                    gsm?.UIState?.CloseAll();
                }), "menu_resume");

            BindBtnLoc(CreatePocketButton(pausePanel.transform, "SettingsBtn", "Pengaturan", 23f, panelOrange, InkLight,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-200f, -48f), new Vector2(200f, 14f), () =>
                {
                    gsm?.UIState?.OpenPanel(UIPanelType.Settings);
                }, iconSettings), "menu_settings");

            BindBtnLoc(CreatePocketButton(pausePanel.transform, "MainMenuBtn", "Kembali ke Menu", 22f, panelBerry, InkLight,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-200f, -130f), new Vector2(200f, -68f), () =>
                {
                    Time.timeScale = 1f;
                    SceneManager.LoadScene(LootopiaScenes.MainMenu);
                }, iconExit), "menu_main_menu");
        }

        private void BuildBossGatePanel()
        {
            bossGatePanel = CreatePocketWindow("BossGatePanel", "BOSS ARENA GATE", panelPink, iconCoin, LootopiaUIDesignSystem.InkLight, 680f, 390f);
            BindWindowTitle(bossGatePanel, "boss_gate_title");

            var itemCard = CreateSlicedPanel(bossGatePanel.transform, "KeyItemCard",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(26f, -214f), new Vector2(-26f, -92f),
                LootopiaUIDesignSystem.CardPinkFrame);
            var itemName = CreateTmpText(itemCard.transform, "ItemName", "Boss Arena Key", LootopiaTextStyle.Heading, 23f, InkDark, TextAlignmentOptions.MidlineLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(20f, -44f), new Vector2(-20f, -10f));
            BindLoc(itemName, "boss_gate_item_name");

            var itemDesc = CreateTmpText(itemCard.transform, "ItemDesc", "", LootopiaTextStyle.Body, 17.5f, InkMuted, TextAlignmentOptions.TopLeft,
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(20f, 12f), new Vector2(-20f, -48f));
            itemDesc.textWrappingMode = TextWrappingModes.Normal;
            itemDesc.enableAutoSizing = true;
            itemDesc.fontSizeMin = 13f;
            itemDesc.fontSizeMax = 17.5f;
            BindLoc(itemDesc, "boss_gate_desc");

            var priceBar = CreateSlicedPanel(bossGatePanel.transform, "PriceBar",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(26f, -276f), new Vector2(-26f, -226f),
                FallbackSprite(cardGold, panelGold));
            bossGatePriceText = CreateTmpText(priceBar.transform, "PriceText", "", LootopiaTextStyle.Subheading, 19f, InkDark, TextAlignmentOptions.Center,
                Vector2.zero, Vector2.one, new Vector2(16f, 4f), new Vector2(-16f, -4f));
            bossGatePriceText.textWrappingMode = TextWrappingModes.NoWrap;
            bossGatePriceText.enableAutoSizing = true;
            bossGatePriceText.fontSizeMin = 13f;
            bossGatePriceText.fontSizeMax = 19f;

            bossGateBuyBtn = CreatePocketButton(bossGatePanel.transform, "BossGateBuyBtn", "Buy & Unlock (150 LMN)", 19f,
                panelMint, InkDark,
                new Vector2(0f, 0f), new Vector2(0.56f, 0f), new Vector2(26f, 26f), new Vector2(-8f, 84f), () =>
                {
                    if (gsm == null) return;
                    if (gsm.TryBuyBossArenaKey(out _))
                    {
                        gsm.UIState?.CloseAll();
                    }
                    else
                    {
                        gsm.Sfx?.Play(SfxType.Error);
                    }
                    RefreshAllUI();
                }, iconCoin);
            bossGateBuyBtnText = bossGateBuyBtn.GetComponentInChildren<TextMeshProUGUI>();

            var cancelBtn = CreatePocketButton(bossGatePanel.transform, "BossGateCancelBtn", "Cancel", 19f,
                panelGrey, InkDark,
                new Vector2(0.56f, 0f), new Vector2(1f, 0f), new Vector2(8f, 26f), new Vector2(-26f, 84f), () =>
                {
                    gsm?.UIState?.CloseAll();
                });
            BindBtnLoc(cancelBtn, "boss_gate_cancel_btn");

            bossGatePanel.SetActive(false);
        }

        private void BuildPhonePanel()
        {
            // GTA V-inspired pixel-art smartphone anchored bottom-right (exact 6x integer scale of elongated 48x92 Pause.aseprite)
            phonePanel = new GameObject("InGamePhone");
            phonePanel.transform.SetParent(transform, false);
            phoneRect = phonePanel.AddComponent<RectTransform>();
            phoneRect.anchorMin = new Vector2(1f, 0f);
            phoneRect.anchorMax = new Vector2(1f, 0f);
            phoneRect.pivot = new Vector2(1f, 0f);
            phoneRect.sizeDelta = new Vector2(288f, 552f);
            phoneRect.anchoredPosition = PhoneHiddenPos;

            var shellImg = phonePanel.AddComponent<Image>();
            Sprite phoneShell = LoadFullPixelArtSprite("UI/phone_shell");
            if (phoneShell != null)
            {
                shellImg.sprite = phoneShell;
                shellImg.type = Image.Type.Simple;
                shellImg.preserveAspect = true;
            }
            else
            {
                shellImg.sprite = FallbackSprite(panelTeal, panelSprite);
                shellImg.type = Image.Type.Sliced;
            }
            LootopiaUIDesignSystem.AddWindowShadow(phonePanel);

            // Hover-only tooltip pill (hidden by default; zero permanent text below app icons)
            var tipGo = CreateSlicedPanel(phonePanel.transform, "PhoneHoverTooltip",
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(34f, 128f), new Vector2(-34f, 160f),
                LootopiaUIDesignSystem.NavyPill);
            var tipText = CreateTmpText(tipGo.transform, "TooltipText", "",
                LootopiaTextStyle.Button, 14f, LootopiaUIDesignSystem.InkLight, TextAlignmentOptions.Center,
                Vector2.zero, Vector2.one, new Vector2(8f, 2f), new Vector2(-8f, -2f));
            tipGo.SetActive(false);

            // 6 Pixel-Art Icon-Only App Slots (3 columns x 2 rows) using exact sprites from logo_pause_.aseprite
            (string objName, string locKey, string resPath, Sprite fallbackIcon, System.Action onClick)[] apps =
            {
                ("PhoneApp_Shop",     "phone_app_shop",     "UI/phone_logo_0", FallbackSprite(iconBag, iconCoin),      () => OpenAppFromPhone(UIPanelType.Inventory)),
                ("PhoneApp_Wallet",   "phone_app_wallet",   "UI/phone_logo_1", FallbackSprite(iconWallet, iconCoin),   () => OpenAppFromPhone(UIPanelType.Wallet)),
                ("PhoneApp_Exchange", "phone_app_exchange", "UI/phone_logo_2", FallbackSprite(iconExchange, iconCoin), () => OpenAppFromPhone(UIPanelType.Exchange)),
                ("PhoneApp_Guide",    "phone_app_guide",    "UI/phone_logo_3", FallbackSprite(iconEdu, iconMail),      () => OpenAppFromPhone(UIPanelType.Education)),
                ("PhoneApp_Settings", "phone_app_settings", "UI/phone_logo_4", FallbackSprite(iconSettings, iconCoin), () => OpenAppFromPhone(UIPanelType.Settings)),
                ("PhoneApp_Exit",     "phone_app_exit",     "UI/phone_logo_5", BuildPhoneExitIcon(),                   ExitToMainMenuFromPhone)
            };

            // Exact 6x integer scale of 13x12 Aseprite icon slots = 78x72, centered inside cream screen (x: 21..267 = 246px)
            const float startX = 21f;
            const float startY = -146f;
            const float tileW = 78f;
            const float tileH = 72f;
            const float gapX = 6f;
            const float gapY = 18f;

            for (int i = 0; i < apps.Length; i++)
            {
                int col = i % 3;
                int row = i / 3;
                float x = startX + col * (tileW + gapX);
                float yTop = startY - row * (tileH + gapY);
                var app = apps[i];

                var tileGo = new GameObject(app.objName);
                tileGo.transform.SetParent(phonePanel.transform, false);
                var trt = tileGo.AddComponent<RectTransform>();
                trt.anchorMin = new Vector2(0f, 1f);
                trt.anchorMax = new Vector2(0f, 1f);
                trt.offsetMin = new Vector2(x, yTop - tileH);
                trt.offsetMax = new Vector2(x + tileW, yTop);

                var tileImg = tileGo.AddComponent<Image>();
                Sprite aseSprite = LoadFullPixelArtSprite(app.resPath);
                if (aseSprite != null)
                {
                    tileImg.sprite = aseSprite;
                    tileImg.type = Image.Type.Simple;
                    tileImg.preserveAspect = true;
                }
                else
                {
                    tileImg.sprite = LootopiaUIDesignSystem.CardPinkFrame;
                    tileImg.type = Image.Type.Sliced;
                    CreateIcon(tileGo.transform, "AppIcon", app.fallbackIcon,
                        new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                        new Vector2(-24f, -24f), new Vector2(24f, 24f));
                }

                var btn = tileGo.AddComponent<Button>();
                ApplyButtonColorBlock(btn);
                MenuButtonPolish.Attach(btn);
                UIButtonClickSfx.Attach(btn);

                // Hover-only tooltip (no permanent text labels under icons)
                var trigger = tileGo.AddComponent<EventTrigger>();
                string tipKey = app.locKey;
                var enterEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
                enterEntry.callback.AddListener(_ =>
                {
                    if (tipText != null) tipText.text = LootopiaLocalization.Get(tipKey);
                    if (tipGo != null) tipGo.SetActive(true);
                });
                var exitEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
                exitEntry.callback.AddListener(_ =>
                {
                    if (tipGo != null) tipGo.SetActive(false);
                });
                trigger.triggers.Add(enterEntry);
                trigger.triggers.Add(exitEntry);

                System.Action action = app.onClick;
                btn.onClick.AddListener(() =>
                {
                    if (tipGo != null) tipGo.SetActive(false);
                    action?.Invoke();
                });
            }

            // Bottom pink BACK button centered horizontally with generous spacing from grid & bottom bezel
            var backBtn = CreatePocketButton(phonePanel.transform, "PhoneBackBtn", "BACK", 16.5f,
                LootopiaUIDesignSystem.ListSelectedPink, LootopiaUIDesignSystem.InkLight,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(34f, 72f), new Vector2(-34f, 118f), () =>
                {
                    openedAppFromPhone = false;
                    gsm?.UIState?.CloseAll();
                });
            BindBtnLoc(backBtn, "phone_back");

            UpdatePhoneSafeScale();
            isPhoneVisible = false;
            phonePanel.SetActive(false);
        }

        private void OpenAppFromPhone(UIPanelType target)
        {
            if (gsm == null || gsm.UIState == null) return;
            openedAppFromPhone = true;
            gsm.UIState.OpenPanel(target);
        }

        private void ExitToMainMenuFromPhone()
        {
            openedAppFromPhone = false;
            isPhoneVisible = false;
            if (phoneAnimRoutine != null)
            {
                StopCoroutine(phoneAnimRoutine);
                phoneAnimRoutine = null;
            }
            if (phonePanel != null) phonePanel.SetActive(false);
            gsm?.UIState?.CloseAll();
            Time.timeScale = 1f;
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
            SceneManager.LoadScene(LootopiaScenes.MainMenu);
        }

        private static Sprite BuildPhoneExitIcon()
        {
            // Crisp 16x16 pixel-art Exit Door + Right Arrow icon matching Lootopia pastel palette
            var tex = new Texture2D(16, 16, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            var clear = new Color32(0, 0, 0, 0);
            var navy = new Color32(43, 39, 77, 255);
            var rose = new Color32(236, 114, 148, 255);
            var cream = new Color32(255, 249, 232, 255);

            var pixels = new Color32[16 * 16];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = clear;

            void Set(int x, int y, Color32 c)
            {
                if (x >= 0 && x < 16 && y >= 0 && y < 16) pixels[y * 16 + x] = c;
            }

            // Left door frame (x: 2..9, y: 2..13)
            for (int y = 2; y <= 13; y++)
            {
                for (int x = 2; x <= 9; x++)
                {
                    bool border = x == 2 || x == 9 || y == 2 || y == 13;
                    Set(x, y, border ? navy : cream);
                }
            }
            // Open doorway cutout on right side of door + rose accent bar
            for (int y = 4; y <= 11; y++)
            {
                Set(9, y, clear);
                Set(3, y, rose);
            }
            // Right-pointing exit arrow (x: 7..14, y: 5..10)
            for (int x = 7; x <= 13; x++)
            {
                Set(x, 7, navy);
                Set(x, 8, navy);
            }
            // Arrow head
            Set(11, 5, navy); Set(11, 6, navy); Set(12, 6, navy);
            Set(11, 10, navy); Set(11, 9, navy); Set(12, 9, navy);
            Set(13, 7, rose); Set(13, 8, rose); Set(14, 7, navy); Set(14, 8, navy);

            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
        }

        private Sprite LoadFullPixelArtSprite(string resourcePath)
        {
            if (fullPixelSpriteCache.TryGetValue(resourcePath, out Sprite cached) && cached != null)
            {
                return cached;
            }

            Texture2D tex = Resources.Load<Texture2D>(resourcePath);
            if (tex != null)
            {
                tex.filterMode = FilterMode.Point;
                tex.wrapMode = TextureWrapMode.Clamp;
                Sprite fullSprite = Sprite.Create(
                    tex,
                    new Rect(0f, 0f, tex.width, tex.height),
                    new Vector2(0.5f, 0.5f),
                    16f,
                    0u,
                    SpriteMeshType.FullRect);
                fullPixelSpriteCache[resourcePath] = fullSprite;
                return fullSprite;
            }

            return Resources.Load<Sprite>(resourcePath);
        }

        private void UpdatePhoneSafeScale()
        {
            if (phoneRect == null) return;
            RectTransform parentRt = phoneRect.parent as RectTransform;
            float canvasH = parentRt != null ? parentRt.rect.height : Screen.height;
            if (canvasH <= 0f) return;

            float maxAllowedH = Mathf.Max(260f, canvasH - 96f);
            float scale = Mathf.Min(1f, maxAllowedH / 552f);
            phoneRect.localScale = new Vector3(scale, scale, 1f);
        }

        private void SetPhoneVisible(bool show)
        {
            if (phonePanel == null || phoneRect == null) return;
            UpdatePhoneSafeScale();
            if (isPhoneVisible == show && phoneAnimRoutine == null)
            {
                if (show) phonePanel.SetActive(true);
                return;
            }
            isPhoneVisible = show;
            if (phoneAnimRoutine != null) StopCoroutine(phoneAnimRoutine);
            phoneAnimRoutine = StartCoroutine(AnimatePhoneRoutine(show));
        }

        private IEnumerator AnimatePhoneRoutine(bool show)
        {
            if (show)
            {
                phonePanel.SetActive(true);
                phonePanel.transform.SetAsLastSibling();
            }

            Vector2 fromPos = phoneRect.anchoredPosition;
            Vector2 toPos = show ? PhoneShownPos : PhoneHiddenPos;
            float elapsed = 0f;

            while (elapsed < PhoneSlideDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / PhoneSlideDuration);
                // Cubic ease-out on slide-up (responsive GTA V feel), cubic ease-in on slide-down
                float eased = show ? (1f - Mathf.Pow(1f - t, 3f)) : (t * t * t);
                phoneRect.anchoredPosition = Vector2.LerpUnclamped(fromPos, toPos, eased);
                yield return null;
            }

            phoneRect.anchoredPosition = toPos;
            if (!show)
            {
                phonePanel.SetActive(false);
            }
            phoneAnimRoutine = null;
        }

        private void BuildSettingsPanel()
        {
            settingsPanel = CreatePocketWindow("SettingsPanel", "PENGATURAN", panelOrange, iconSettings, InkDark, 720f, 670f);
            BindWindowTitle(settingsPanel, "settings_title");

            // Settings Tabs: [Audio & Language] | [Controller] (switchable via click, D-Pad, or LB/RB)
            settingsTabGeneralBtn = CreatePocketButton(settingsPanel.transform, "TabGeneralBtn", "Audio & Bahasa", 19f, panelCyan, InkDark,
                new Vector2(0f, 1f), new Vector2(0.5f, 1f), new Vector2(28f, -142f), new Vector2(-6f, -96f), () => SetSettingsTab(false));
            BindBtnLoc(settingsTabGeneralBtn, "settings_tab_general");

            settingsTabPadBtn = CreatePocketButton(settingsPanel.transform, "TabControllerBtn", "Controller", 19f, panelGold, InkDark,
                new Vector2(0.5f, 1f), new Vector2(1f, 1f), new Vector2(6f, -142f), new Vector2(-28f, -96f), () => SetSettingsTab(true));
            BindBtnLoc(settingsTabPadBtn, "settings_tab_controller");

            // --- TAB 0: GENERAL (Language + Audio) ---
            settingsGeneralContainer = new GameObject("GeneralTabContent");
            settingsGeneralContainer.transform.SetParent(settingsPanel.transform, false);
            var genRt = settingsGeneralContainer.AddComponent<RectTransform>();
            genRt.anchorMin = Vector2.zero; genRt.anchorMax = Vector2.one;
            genRt.offsetMin = Vector2.zero; genRt.offsetMax = Vector2.zero;

            var langCard = CreateSlicedPanel(settingsGeneralContainer.transform, "LanguageCard",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(28f, -268f), new Vector2(-28f, -156f),
                FallbackSprite(cardCyan, panelCyan));
            BindLoc(CreateTmpText(langCard.transform, "LangHeading", "BAHASA / LANGUAGE", LootopiaTextStyle.Subheading, 20f, InkDark, TextAlignmentOptions.MidlineLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(18f, -40f), new Vector2(-18f, -8f)), "settings_language");

            var idBtn = CreatePocketButton(langCard.transform, "LangIdBtn", "Indonesia", 20f, panelTeal, InkLight,
                new Vector2(0f, 0f), new Vector2(0.49f, 0f), new Vector2(16f, 12f), new Vector2(-6f, 62f), () =>
                {
                    LootopiaLocalization.SetLanguage(GameLanguage.Indonesian);
                });
            langIdBtnImage = idBtn.GetComponent<Image>();
            langIdBtnText = idBtn.GetComponentInChildren<TextMeshProUGUI>();
            BindLoc(langIdBtnText, "settings_lang_id");

            var enBtn = CreatePocketButton(langCard.transform, "LangEnBtn", "English", 20f, panelCream, InkDark,
                new Vector2(0.51f, 0f), new Vector2(1f, 0f), new Vector2(6f, 12f), new Vector2(-16f, 62f), () =>
                {
                    LootopiaLocalization.SetLanguage(GameLanguage.English);
                });
            langEnBtnImage = enBtn.GetComponent<Image>();
            langEnBtnText = enBtn.GetComponentInChildren<TextMeshProUGUI>();
            BindLoc(langEnBtnText, "settings_lang_en");

            var audioCard = CreateSlicedPanel(settingsGeneralContainer.transform, "AudioCard",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(28f, -490f), new Vector2(-28f, -276f),
                LootopiaUIDesignSystem.CardPinkFrame);

            volumeSlider = BuildRetroAudioSlider(audioCard.transform, "MasterVol", "Master Volume: 75%", -10f,
                gsm != null && gsm.Sfx != null ? gsm.Sfx.MasterVolume : 0.75f,
                out volumeLabel, v => { gsm?.Sfx?.SetMasterVolume(v); RefreshAllUI(); });

            sfxVolumeSlider = BuildRetroAudioSlider(audioCard.transform, "SfxVol", "SFX Volume: 85%", -76f,
                gsm != null && gsm.Sfx != null ? gsm.Sfx.SfxVolume : 0.85f,
                out sfxVolumeLabel, v => { gsm?.Sfx?.SetSfxVolume(v); RefreshAllUI(); });

            bgmVolumeSlider = BuildRetroAudioSlider(audioCard.transform, "BgmVol", "BGM Volume: 65%", -142f,
                gsm != null && gsm.Sfx != null ? gsm.Sfx.BgmVolume : 0.65f,
                out bgmVolumeLabel, v => { gsm?.Sfx?.SetBgmVolume(v); RefreshAllUI(); });

            var sfxBtn = CreatePocketButton(settingsGeneralContainer.transform, "SfxToggleBtn", "Efek Suara (SFX): AKTIF", 21f, panelMint, InkDark,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-240f, -488f), new Vector2(240f, -424f), () =>
                {
                    if (gsm?.Sfx != null)
                    {
                        bool nextEnabled = !gsm.Sfx.SfxEnabled;
                        gsm.Sfx.SetSfxEnabled(nextEnabled);
                        if (nextEnabled) UIClickAudioSystem.PlayGlobalClick();
                        RefreshAllUI();
                    }
                });
            sfxToggleImage = sfxBtn.GetComponent<Image>();
            sfxToggleText = sfxBtn.GetComponentInChildren<TextMeshProUGUI>();

            // --- TAB 1: CONTROLLER SETTINGS & REBINDING ---
            settingsPadContainer = new GameObject("ControllerTabContent");
            settingsPadContainer.transform.SetParent(settingsPanel.transform, false);
            var padRt = settingsPadContainer.AddComponent<RectTransform>();
            padRt.anchorMin = Vector2.zero; padRt.anchorMax = Vector2.one;
            padRt.offsetMin = Vector2.zero; padRt.offsetMax = Vector2.zero;

            var statusBar = CreateSlicedPanel(settingsPadContainer.transform, "PadStatusBar",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(28f, -204f), new Vector2(-28f, -154f),
                FallbackSprite(cardCyan, panelCyan));
            padStatusText = CreateTmpText(statusBar.transform, "PadStatusText", "", LootopiaTextStyle.Body, 18.5f, InkDark, TextAlignmentOptions.Center,
                Vector2.zero, Vector2.one, new Vector2(14f, 4f), new Vector2(-14f, -4f));

            padVibBtn = CreatePocketButton(settingsPadContainer.transform, "PadVibrationBtn", "Getaran: AKTIF", 19f, panelMint, InkDark,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(28f, -264f), new Vector2(-28f, -214f), () =>
                {
                    var im = LootopiaInputManager.EnsureInstance();
                    im.SetVibrationEnabled(!im.VibrationEnabled);
                });
            padVibImg = padVibBtn.GetComponent<Image>();
            padVibText = padVibBtn.GetComponentInChildren<TextMeshProUGUI>();

            padDeadzoneBtn = CreatePocketButton(settingsPadContainer.transform, "PadDeadzoneBtn", "Deadzone: 20%", 18.5f, panelPeach, InkDark,
                new Vector2(0f, 1f), new Vector2(0.49f, 1f), new Vector2(28f, -324f), new Vector2(-6f, -274f), () =>
                {
                    LootopiaInputManager.EnsureInstance().CycleDeadzone();
                });
            padDeadzoneText = padDeadzoneBtn.GetComponentInChildren<TextMeshProUGUI>();

            padSensBtn = CreatePocketButton(settingsPadContainer.transform, "PadSensitivityBtn", "Sensitivitas: 100%", 18.5f, panelPeach, InkDark,
                new Vector2(0.51f, 1f), new Vector2(1f, 1f), new Vector2(6f, -324f), new Vector2(-28f, -274f), () =>
                {
                    LootopiaInputManager.EnsureInstance().CycleSensitivity();
                });
            padSensText = padSensBtn.GetComponentInChildren<TextMeshProUGUI>();

            // 2x2 Grid of Interactive Rebind Buttons (Jump, Attack, Power Strike, Dash)
            for (int i = 0; i < 4; i++)
            {
                int actIdx = i;
                RebindableGamepadAction action = (RebindableGamepadAction)actIdx;
                bool leftCol = (i % 2) == 0;
                int row = i / 2;
                float top = -336f - row * 62f;
                Vector2 aMin = new Vector2(leftCol ? 0f : 0.51f, 1f);
                Vector2 aMax = new Vector2(leftCol ? 0.49f : 1f, 1f);
                Vector2 oMin = new Vector2(leftCol ? 28f : 6f, top - 52f);
                Vector2 oMax = new Vector2(leftCol ? -6f : -28f, top);

                Sprite icon = ControllerPromptIcons.GetActionIcon(action);
                padRebindBtns[i] = CreatePocketButton(settingsPadContainer.transform, $"RebindBtn_{action}", action.ToString(), 17.5f, panelCream, InkDark,
                    aMin, aMax, oMin, oMax, () =>
                    {
                        LootopiaInputManager.EnsureInstance().StartInteractiveRebind(action, RefreshAllUI);
                    }, icon);
                padRebindIcons[i] = padRebindBtns[i].transform.Find("Icon")?.GetComponent<Image>();
                padRebindTexts[i] = padRebindBtns[i].GetComponentInChildren<TextMeshProUGUI>();
            }

            padResetBtn = CreatePocketButton(settingsPadContainer.transform, "PadResetBtn", "Reset Kontrol Controller", 18.5f, panelGold, InkDark,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(28f, -522f), new Vector2(-28f, -470f), () =>
                {
                    LootopiaInputManager.EnsureInstance().ResetControllerBindings();
                    gsm?.UIState?.Notify(LootopiaLocalization.Get("pad_reset_done"));
                });
            BindBtnLoc(padResetBtn, "pad_reset_btn");

            BindBtnLoc(CreatePocketButton(settingsPanel.transform, "BackToPauseBtn", "Kembali", 22f, panelNavy, InkLight,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-230f, 22f), new Vector2(230f, 80f), () =>
                {
                    gsm?.UIState?.OpenPanel(UIPanelType.Pause);
                }), "menu_back");

            SetSettingsTab(false);
        }

        public void SetSettingsTab(bool showController)
        {
            settingsPadTabActive = showController;
            if (settingsGeneralContainer != null) settingsGeneralContainer.SetActive(!showController);
            if (settingsPadContainer != null) settingsPadContainer.SetActive(showController);
            if (settingsTabGeneralBtn != null)
            {
                var img = settingsTabGeneralBtn.GetComponent<Image>();
                if (img != null) img.sprite = FallbackSprite(!showController ? panelCyan : panelGrey, panelSprite);
            }
            if (settingsTabPadBtn != null)
            {
                var img = settingsTabPadBtn.GetComponent<Image>();
                if (img != null) img.sprite = FallbackSprite(showController ? panelGold : panelGrey, panelSprite);
            }
            RefreshControllerPromptsUI();
        }

        private void BuildModalControllerFooter()
        {
            modalPadFooter = CreateSlicedPanel(modalBackdrop.transform, "ModalPadFooter",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-430f, 12f), new Vector2(430f, 52f),
                FallbackSprite(panelNavy, panelSprite));
            modalPadConfirmIcon = CreateIcon(modalPadFooter.transform, "ConfirmIcon", ControllerPromptIcons.GetButtonIcon("buttonSouth", InputDeviceFamily.Xbox),
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16f, -12f), new Vector2(40f, 12f));
            modalPadBackIcon = CreateIcon(modalPadFooter.transform, "BackIcon", ControllerPromptIcons.GetButtonIcon("buttonEast", InputDeviceFamily.Xbox),
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-40f, -12f), new Vector2(-16f, 12f));
            modalPadFooterText = CreateTmpText(modalPadFooter.transform, "FooterText", "", LootopiaTextStyle.Caption, 16.5f, InkLight, TextAlignmentOptions.Center,
                Vector2.zero, Vector2.one, new Vector2(48f, 2f), new Vector2(-48f, -2f));
            modalPadFooterText.textWrappingMode = TextWrappingModes.NoWrap;
            modalPadFooterText.enableAutoSizing = true;
            modalPadFooterText.fontSizeMin = 12f;
            modalPadFooterText.fontSizeMax = 16.5f;
            modalPadFooter.SetActive(false);
        }

        private void RefreshControllerPromptsUI()
        {
            var im = LootopiaInputManager.Instance;
            bool pad = im != null && im.IsUsingController;
            InputDeviceFamily fam = pad ? im.ActiveDeviceFamily : (im != null && im.CurrentGamepad != null ? LootopiaInputManager.ClassifyGamepad(im.CurrentGamepad) : InputDeviceFamily.Xbox);

            // 1. Top-Right HUD Buttons
            if (hudInvBtnText != null) hudInvBtnText.text = LootopiaLocalization.Get(pad ? "hud_btn_inventory_pad" : "hud_btn_inventory");
            if (hudExchBtnText != null) hudExchBtnText.text = LootopiaLocalization.Get(pad ? "hud_btn_exchange_pad" : "hud_btn_exchange");
            if (hudEduBtnText != null) hudEduBtnText.text = LootopiaLocalization.Get(pad ? "hud_btn_edu_pad" : "hud_btn_edu");
            if (hudPauseBtnText != null)
            {
                hudPauseBtnText.text = pad
                    ? LootopiaLocalization.Format("hud_btn_pause_pad", ControllerPromptIcons.GetButtonLabel("start", fam))
                    : LootopiaLocalization.Get("hud_btn_pause");
            }

            // 2. Modal Controller Prompt Footer
            if (modalPadFooter != null)
            {
                UIPanelType active = gsm != null && gsm.UIState != null ? gsm.UIState.ActivePanel : UIPanelType.None;
                bool showFooter = pad && active != UIPanelType.None;
                modalPadFooter.SetActive(showFooter);
                if (showFooter)
                {
                    modalPadFooter.transform.SetAsLastSibling();
                    if (modalPadConfirmIcon != null) modalPadConfirmIcon.sprite = ControllerPromptIcons.GetButtonIcon("buttonSouth", fam);
                    if (modalPadBackIcon != null) modalPadBackIcon.sprite = ControllerPromptIcons.GetButtonIcon("buttonEast", fam);
                    bool hasSub = active == UIPanelType.Exchange || active == UIPanelType.Education;
                    string aLbl = ControllerPromptIcons.GetButtonLabel("buttonSouth", fam);
                    string bLbl = ControllerPromptIcons.GetButtonLabel("buttonEast", fam);
                    string lbLbl = ControllerPromptIcons.GetButtonLabel("leftShoulder", fam);
                    string rbLbl = ControllerPromptIcons.GetButtonLabel("rightShoulder", fam);
                    if (modalPadFooterText != null)
                    {
                        modalPadFooterText.text = hasSub
                            ? LootopiaLocalization.Format("modal_pad_footer_sub", aLbl, bLbl, lbLbl, rbLbl,
                                ControllerPromptIcons.GetButtonLabel("leftTrigger", fam),
                                ControllerPromptIcons.GetButtonLabel("rightTrigger", fam))
                            : LootopiaLocalization.Format("modal_pad_footer", aLbl, bLbl, lbLbl, rbLbl);
                    }
                }
            }

            // 5. Controller Settings Tab Values
            if (im != null)
            {
                if (padStatusText != null) padStatusText.text = im.GetConnectedControllerStatusText();
                if (padVibText != null) padVibText.text = LootopiaLocalization.Get(im.VibrationEnabled ? "pad_vibration_on" : "pad_vibration_off");
                if (padVibImg != null) padVibImg.sprite = FallbackSprite(im.VibrationEnabled ? panelMint : panelGrey, panelSprite);
                if (padDeadzoneText != null) padDeadzoneText.text = LootopiaLocalization.Format("pad_deadzone", Mathf.RoundToInt(im.StickDeadzone * 100f));
                if (padSensText != null) padSensText.text = LootopiaLocalization.Format("pad_sensitivity", Mathf.RoundToInt(im.StickSensitivity * 100f));

                string[] actKeys = { "pad_act_jump", "pad_act_attack", "pad_act_power", "pad_act_dash" };
                for (int i = 0; i < 4; i++)
                {
                    var act = (RebindableGamepadAction)i;
                    string actName = LootopiaLocalization.Get(actKeys[i]);
                    if (padRebindIcons[i] != null)
                    {
                        padRebindIcons[i].sprite = ControllerPromptIcons.GetButtonIcon(im.GetBindingControlName(act), fam);
                        padRebindIcons[i].enabled = padRebindIcons[i].sprite != null;
                    }
                    if (padRebindTexts[i] != null)
                    {
                        bool waiting = im.IsRebinding && im.PendingRebindAction == act;
                        string btnLbl = ControllerPromptIcons.GetButtonLabel(im.GetBindingControlName(act), fam);
                        padRebindTexts[i].text = waiting
                            ? LootopiaLocalization.Format("pad_rebinding_wait", actName)
                            : LootopiaLocalization.Format("pad_rebind_fmt", actName, btnLbl);
                    }
                }
            }
        }

        private static void UpdateSkillBadgePrompt(TextMeshProUGUI tmp, Image padIcon, bool isPad, InputDeviceFamily fam, RebindableGamepadAction act, string kbDefault)
        {
            if (tmp == null) return;
            var im = LootopiaInputManager.Instance;
            if (isPad && im != null)
            {
                string ctrl = im.GetBindingControlName(act);
                if (padIcon != null)
                {
                    padIcon.sprite = ControllerPromptIcons.GetButtonIcon(ctrl, fam);
                    padIcon.enabled = padIcon.sprite != null;
                    padIcon.gameObject.SetActive(true);
                }
                tmp.rectTransform.offsetMin = new Vector2(26f, 2f);
                tmp.text = ControllerPromptIcons.GetButtonLabel(ctrl, fam);
            }
            else
            {
                if (padIcon != null) padIcon.gameObject.SetActive(false);
                tmp.rectTransform.offsetMin = new Vector2(4f, 2f);
                tmp.text = kbDefault;
            }
        }

        private void BuildGameOverPanel()
        {
            gameOverPanel = CreatePocketWindow("GameOverPanel", "PERMAINAN BERAKHIR", panelBerry, iconHeart, InkLight, 700f, 430f, false);
            BindWindowTitle(gameOverPanel, "gameover_title");

            var box = CreateSlicedPanel(gameOverPanel.transform, "SummaryBox",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(28f, -294f), new Vector2(-28f, -98f),
                FallbackSprite(cardPeach, panelPeach));
            gameOverSummaryText = CreateTmpText(box.transform, "Summary", "", LootopiaTextStyle.Body, 22f, InkDark, TextAlignmentOptions.Center,
                Vector2.zero, Vector2.one, new Vector2(20f, 14f), new Vector2(-20f, -14f));

            BindBtnLoc(CreatePocketButton(gameOverPanel.transform, "RetryBtn", "Coba Lagi", 23f, panelMint, InkDark,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(28f, 28f), new Vector2(336f, 92f), () =>
                {
                    gsm?.RetryGame();
                }), "btn_retry");

            BindBtnLoc(CreatePocketButton(gameOverPanel.transform, "GameOverMenuBtn", "Kembali ke Menu", 23f, panelGrey, InkDark,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-336f, 28f), new Vector2(-28f, 92f), () =>
                {
                    Time.timeScale = 1f;
                    SceneManager.LoadScene(LootopiaScenes.MainMenu);
                }), "menu_main_menu");
        }

        private void BuildVictoryPanel()
        {
            victoryPanel = CreatePocketWindow("VictoryPanel", "KEMENANGAN!", panelGold, iconCoin, InkDark, 740f, 440f, false);
            BindWindowTitle(victoryPanel, "victory_title");
            var headerTitleTransform = victoryPanel.transform.Find("HeaderBar/HeaderTitle");
            if (headerTitleTransform != null)
            {
                victoryTitleText = headerTitleTransform.GetComponent<TextMeshProUGUI>();
            }

            // Decorative animated celebration gems/particles around the Victory window
            victoryGems.Clear();
            Color[] gemColors = { AccentGold, AccentCyan, AccentPink, new Color32(146, 236, 188, 255) };
            for (int i = 0; i < 12; i++)
            {
                var gemGo = new GameObject($"VictoryGem_{i}");
                gemGo.transform.SetParent(victoryPanel.transform, false);
                gemGo.transform.SetAsFirstSibling();
                var grt = gemGo.AddComponent<RectTransform>();
                grt.anchorMin = new Vector2(0.5f, 0.5f);
                grt.anchorMax = new Vector2(0.5f, 0.5f);
                grt.sizeDelta = new Vector2(22f, 22f);
                var gImg = gemGo.AddComponent<Image>();
                gImg.sprite = FallbackSprite(iconCoin, lumenIcon);
                gImg.color = gemColors[i % gemColors.Length];
                gImg.raycastTarget = false;
                victoryGems.Add(grt);
            }

            var box = CreateSlicedPanel(victoryPanel.transform, "SummaryBox",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(28f, -300f), new Vector2(-28f, -98f),
                FallbackSprite(cardCream, panelCream));
            victorySummaryText = CreateTmpText(box.transform, "Summary", "", LootopiaTextStyle.Body, 22f, InkDark, TextAlignmentOptions.Center,
                Vector2.zero, Vector2.one, new Vector2(22f, 14f), new Vector2(-22f, -14f));

            BindBtnLoc(CreatePocketButton(victoryPanel.transform, "VictoryMenuBtn", "Kembali ke Menu", 23f, panelNavy, InkLight,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-200f, 28f), new Vector2(200f, 92f), () =>
                {
                    Time.timeScale = 1f;
                    SceneManager.LoadScene(LootopiaScenes.MainMenu);
                }, iconExit), "menu_main_menu");
        }

        private IEnumerator PlayVictoryAnimation()
        {
            if (modalBackdropGroup != null) modalBackdropGroup.alpha = 0f;
            if (victoryPanel != null) victoryPanel.transform.localScale = Vector3.one * 0.78f;

            // Phase 1: Fade-in background + bouncy pop-up panel (unscaled time so works while paused)
            float elapsed = 0f;
            const float introDuration = 0.42f;
            while (elapsed < introDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / introDuration);
                if (modalBackdropGroup != null) modalBackdropGroup.alpha = t;
                if (victoryPanel != null)
                {
                    float scale = t < 0.75f
                        ? Mathf.Lerp(0.78f, 1.05f, t / 0.75f)
                        : Mathf.Lerp(1.05f, 1.0f, (t - 0.75f) / 0.25f);
                    victoryPanel.transform.localScale = Vector3.one * scale;
                }
                UpdateVictoryGems(elapsed);
                yield return null;
            }

            if (modalBackdropGroup != null) modalBackdropGroup.alpha = 1f;
            if (victoryPanel != null) victoryPanel.transform.localScale = Vector3.one;

            // Phase 2: Gentle ongoing victory title pulse & floating celebration gems
            while (victoryPanel != null && victoryPanel.activeInHierarchy)
            {
                elapsed += Time.unscaledDeltaTime;
                if (victoryTitleText != null)
                {
                    float pulse = 1f + Mathf.Sin(elapsed * 4.5f) * 0.04f;
                    victoryTitleText.transform.localScale = Vector3.one * pulse;
                }
                UpdateVictoryGems(elapsed);
                yield return null;
            }

            if (victoryTitleText != null) victoryTitleText.transform.localScale = Vector3.one;
            victoryAnimRoutine = null;
        }

        private void UpdateVictoryGems(float time)
        {
            for (int i = 0; i < victoryGems.Count; i++)
            {
                var rt = victoryGems[i];
                if (rt == null) continue;
                float angle = (i / (float)victoryGems.Count) * Mathf.PI * 2f + time * 0.65f;
                float rx = 385f + Mathf.Sin(time * 2.2f + i) * 18f;
                float ry = 232f + Mathf.Cos(time * 1.9f + i) * 16f;
                rt.anchoredPosition = new Vector2(Mathf.Cos(angle) * rx, Mathf.Sin(angle) * ry);
                rt.localRotation = Quaternion.Euler(0f, 0f, time * 80f + i * 30f);
            }
        }

        // =========================================================================
        // 4. REUSABLE POCKET UI PRIMITIVES
        // =========================================================================

        private Sprite GetItemSprite(ItemId id)
        {
            switch (id)
            {
                case ItemId.SlimeGel: return slimeGelSprite;
                case ItemId.CursedEye: return cursedEyeSprite;
                case ItemId.RustyDagger: return rustyDaggerSprite;
                case ItemId.DragonBlood: return dragonBloodSprite;
                default: return null;
            }
        }

        private Sprite FallbackSprite(Sprite primary, Sprite fallback)
        {
            return primary != null ? primary : (fallback != null ? fallback : panelSprite);
        }

        private static GameObject CreateSolidPanel(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = oMin;
            rt.offsetMax = oMax;
            var img = go.AddComponent<Image>();
            img.color = color;
            return go;
        }

        private GameObject CreateSlicedPanel(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, Sprite sprite)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = oMin;
            rt.offsetMax = oMax;
            var img = go.AddComponent<Image>();
            if (sprite != null)
            {
                img.sprite = sprite;
                img.type = Image.Type.Sliced;
                img.color = Color.white;
            }
            else
            {
                img.color = InkDark;
            }
            return go;
        }

        private static Image CreateIcon(Transform parent, string name, Sprite sprite, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = oMin;
            rt.offsetMax = oMax;
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.raycastTarget = false;
            img.enabled = sprite != null;
            return img;
        }

        private static TextMeshProUGUI CreateTmpText(
            Transform parent, string name, string value, LootopiaTextStyle style, float size,
            Color color, TextAlignmentOptions align, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = oMin;
            rt.offsetMax = oMax;
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = value;
            tmp.color = color;
            tmp.alignment = align;
            LootopiaTypography.ApplyStyle(tmp, style, size);
            return tmp;
        }

        private Button CreatePocketButton(
            Transform parent, string name, string label, float fontSize, Sprite bgSprite, Color textColor,
            Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax,
            UnityEngine.Events.UnityAction onClick, Sprite icon = null)
        {
            var go = CreateSlicedPanel(parent, name, aMin, aMax, oMin, oMax, FallbackSprite(bgSprite, panelSprite));
            var btn = go.AddComponent<Button>();
            ApplyButtonColorBlock(btn);
            MenuButtonPolish.Attach(btn);
            UIButtonClickSfx.Attach(btn);
            btn.onClick.AddListener(onClick);

            float leftPad = 12f;
            if (icon != null)
            {
                CreateIcon(go.transform, "Icon", icon,
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, -13f), new Vector2(36f, 13f));
                leftPad = 40f;
            }

            CreateTmpText(go.transform, "Text", label, LootopiaTextStyle.Button, fontSize, textColor, TextAlignmentOptions.Center,
                Vector2.zero, Vector2.one, new Vector2(leftPad, 3f), new Vector2(-10f, -3f));
            return btn;
        }

        private Slider BuildRetroAudioSlider(Transform parent, string name, string initialLabel, float topY, float initialVal, out TextMeshProUGUI labelOut, UnityEngine.Events.UnityAction<float> onChanged)
        {
            labelOut = CreateTmpText(parent, $"{name}Label", initialLabel, LootopiaTextStyle.Button, 18f, LootopiaUIDesignSystem.InkDark, TextAlignmentOptions.MidlineLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(18f, topY - 26f), new Vector2(-18f, topY));

            var sliderGo = new GameObject($"{name}Slider");
            sliderGo.transform.SetParent(parent, false);
            var srt = sliderGo.AddComponent<RectTransform>();
            srt.anchorMin = new Vector2(0f, 1f);
            srt.anchorMax = new Vector2(1f, 1f);
            srt.offsetMin = new Vector2(18f, topY - 56f);
            srt.offsetMax = new Vector2(-18f, topY - 30f);
            var sBg = sliderGo.AddComponent<Image>();
            sBg.sprite = LootopiaUIDesignSystem.NavyPill;
            sBg.type = Image.Type.Sliced;
            sBg.color = Color.white;

            var fillArea = new GameObject("FillArea");
            fillArea.transform.SetParent(sliderGo.transform, false);
            var fart = fillArea.AddComponent<RectTransform>();
            fart.anchorMin = Vector2.zero; fart.anchorMax = Vector2.one;
            fart.offsetMin = new Vector2(5f, 5f); fart.offsetMax = new Vector2(-5f, -5f);

            var fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(fillArea.transform, false);
            var flrt = fillGo.AddComponent<RectTransform>();
            flrt.anchorMin = Vector2.zero; flrt.anchorMax = Vector2.one; flrt.sizeDelta = Vector2.zero;
            var flImg = fillGo.AddComponent<Image>();
            flImg.sprite = LootopiaUIDesignSystem.HeaderPink;
            flImg.type = Image.Type.Sliced;
            flImg.color = Color.white;

            var handleArea = new GameObject("HandleSlideArea");
            handleArea.transform.SetParent(sliderGo.transform, false);
            var hart = handleArea.AddComponent<RectTransform>();
            hart.anchorMin = Vector2.zero; hart.anchorMax = Vector2.one;
            hart.offsetMin = new Vector2(12f, 0f); hart.offsetMax = new Vector2(-12f, 0f);

            var handleGo = new GameObject("Handle");
            handleGo.transform.SetParent(handleArea.transform, false);
            var hrt = handleGo.AddComponent<RectTransform>();
            hrt.sizeDelta = new Vector2(24f, 32f);
            var hImg = handleGo.AddComponent<Image>();
            hImg.sprite = LootopiaUIDesignSystem.WindowCream;
            hImg.type = Image.Type.Sliced;
            hImg.color = Color.white;

            var sl = sliderGo.AddComponent<Slider>();
            sl.minValue = 0f;
            sl.maxValue = 1f;
            sl.fillRect = flrt;
            sl.handleRect = hrt;
            sl.targetGraphic = hImg;
            sl.value = initialVal;
            sl.onValueChanged.AddListener(onChanged);
            return sl;
        }

        private static void ApplyButtonColorBlock(Button btn)
        {
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.92f, 0.96f, 1f, 1f);
            colors.pressedColor = new Color(0.76f, 0.74f, 0.84f, 1f);
            colors.selectedColor = new Color(0.95f, 0.98f, 1f, 1f);
            colors.disabledColor = new Color(0.84f, 0.84f, 0.86f, 0.78f);
            colors.fadeDuration = 0.08f;
            btn.colors = colors;
        }
    }
}
