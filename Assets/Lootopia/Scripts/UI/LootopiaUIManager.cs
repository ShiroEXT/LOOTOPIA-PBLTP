using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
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
        [SerializeField] private Sprite merchantPortrait;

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

        private static Sprite s_whiteUiSprite;

        // Modal containers
        private GameObject modalBackdrop;
        private CanvasGroup modalBackdropGroup;
        private GameObject inventoryPanel;
        private GameObject merchantPanel;
        private GameObject dialoguePanel;
        private GameObject walletPanel;
        private GameObject exchangePanel;
        private GameObject educationPanel;
        private GameObject pausePanel;
        private GameObject settingsPanel;
        private GameObject gameOverPanel;
        private GameObject victoryPanel;

        // Dynamic TMP text & button references (4 monster drop items)
        private TextMeshProUGUI inventorySummaryText;
        private readonly TextMeshProUGUI[] invNameTexts = new TextMeshProUGUI[4];
        private readonly TextMeshProUGUI[] invQtyTexts = new TextMeshProUGUI[4];
        private TextMeshProUGUI merchantBalanceText;
        private TextMeshProUGUI merchantGreetingText;
        private readonly TextMeshProUGUI[] merchQtyTexts = new TextMeshProUGUI[4];
        private readonly TextMeshProUGUI[] merchSelectQtyTexts = new TextMeshProUGUI[4];
        private readonly TextMeshProUGUI[] merchPreviewTexts = new TextMeshProUGUI[4];
        private readonly Button[] merchMinusBtns = new Button[4];
        private readonly Button[] merchPlusBtns = new Button[4];
        private readonly Button[] merchSell1Btns = new Button[4];
        private readonly Button[] merchSellAllBtns = new Button[4];
        private readonly int[] merchSelectedCounts = { 1, 1, 1, 1 };
        private Button merchSellEverythingBtn;
        private Button merchTabSellBtn;
        private Button merchTabShopBtn;
        private GameObject merchSellContainer;
        private GameObject merchShopContainer;
        private bool merchShopTabActive;
        private TextMeshProUGUI sinkWeaponTitleText;
        private TextMeshProUGUI sinkWeaponDescText;
        private Button sinkWeaponBuyBtn;
        private TextMeshProUGUI sinkPotionTitleText;
        private TextMeshProUGUI sinkPotionDescText;
        private Button sinkPotionBuyBtn;
        private Button sinkPotionUseBtn;
        private TextMeshProUGUI sinkSealTitleText;
        private TextMeshProUGUI sinkSealDescText;
        private Button sinkSealActionBtn;

        // NPC Dialogue state
        private TextMeshProUGUI dialogueBodyText;
        private int dialogueTipIndex;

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

        // Settings elements (Language + Audio)
        private Slider volumeSlider;
        private TextMeshProUGUI volumeLabel;
        private TextMeshProUGUI sfxToggleText;
        private Image sfxToggleImage;
        private Image langIdBtnImage;
        private Image langEnBtnImage;
        private TextMeshProUGUI langIdBtnText;
        private TextMeshProUGUI langEnBtnText;
        private TextMeshProUGUI controlsHintText;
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
        private TextMeshProUGUI gameOverSummaryText;
        private TextMeshProUGUI victorySummaryText;
        private TextMeshProUGUI victoryTitleText;
        private Coroutine victoryAnimRoutine;
        private readonly List<RectTransform> victoryGems = new List<RectTransform>();

        public PriceChartGraphic PriceChart => priceChart;

        private static readonly string[] EduTitleKeys = { "edu_t0", "edu_t1", "edu_t2", "edu_t3" };
        private static readonly string[] EduBodyKeys = { "edu_b0", "edu_b1", "edu_b2", "edu_b3" };
        private static readonly string[] MerchantTipKeys = { "dlg_tip_0", "dlg_tip_1", "dlg_tip_2" };

        private void OnEnable()
        {
            invKey = new InputAction("ToggleInventory", InputActionType.Button, "<Keyboard>/i");
            walletKey = new InputAction("ToggleWallet", InputActionType.Button, "<Keyboard>/w");
            exchangeKey = new InputAction("ToggleExchange", InputActionType.Button, "<Keyboard>/x");
            eduKey = new InputAction("ToggleEducation", InputActionType.Button, "<Keyboard>/h");
            potionKey = new InputAction("UsePotion", InputActionType.Button, "<Keyboard>/r");
            escKey = new InputAction("TogglePause", InputActionType.Button, "<Keyboard>/escape");

            invKey.Enable();
            walletKey.Enable();
            exchangeKey.Enable();
            eduKey.Enable();
            potionKey.Enable();
            escKey.Enable();
        }

        private void OnDisable()
        {
            invKey?.Dispose();
            walletKey?.Dispose();
            exchangeKey?.Dispose();
            eduKey?.Dispose();
            potionKey?.Dispose();
            escKey?.Dispose();
        }

        private void Start()
        {
            LootopiaLocalization.EnsureInitialized();
            gsm = GameStateManager.Instance;
            playerHealth = FindFirstObjectByType<PlayerHealth>();
            playerController = FindFirstObjectByType<PlayerController2D>();
            playerCombat = FindFirstObjectByType<PlayerCombat>();
            var hintTf = transform.Find("ControlsHint/Text");
            if (hintTf != null) controlsHintText = hintTf.GetComponent<TextMeshProUGUI>();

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
        }

        private void Update()
        {
            if (gsm == null || gsm.UIState == null) return;

            // Lock all hotkeys while in Victory, GameOver, or Respawning state
            bool endOrRespawn = gsm.CurrentState != GameState.Playing;
            if (!endOrRespawn && escKey != null && escKey.WasPressedThisFrame())
            {
                if (gsm.UIState.ActivePanel == UIPanelType.GameOver || gsm.UIState.ActivePanel == UIPanelType.Victory) return;
                gsm.Sfx?.Play(SfxType.UiClick);
                if (gsm.UIState.ActivePanel != UIPanelType.None)
                {
                    gsm.UIState.CloseAll();
                }
                else
                {
                    gsm.UIState.OpenPanel(UIPanelType.Pause);
                }
            }
            else if (!endOrRespawn && !gsm.UIState.IsPaused)
            {
                if (invKey != null && invKey.WasPressedThisFrame())
                {
                    gsm.Sfx?.Play(SfxType.UiClick);
                    gsm.UIState.TogglePanel(UIPanelType.Inventory);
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
                else if (potionKey != null && potionKey.WasPressedThisFrame() && !gsm.UIState.IsGameplayInputBlocked)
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
        }

        private void HandleLanguageChanged(GameLanguage _)
        {
            if (merchantGreetingText != null)
            {
                merchantGreetingText.text = LootopiaLocalization.Get("merch_greeting_default");
            }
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
            if (modalBackdrop != null) modalBackdrop.SetActive(any);
            if (inventoryPanel != null) inventoryPanel.SetActive(active == UIPanelType.Inventory);
            if (merchantPanel != null) merchantPanel.SetActive(active == UIPanelType.Merchant);
            if (dialoguePanel != null) dialoguePanel.SetActive(active == UIPanelType.Dialogue);
            if (walletPanel != null) walletPanel.SetActive(active == UIPanelType.Wallet);
            if (exchangePanel != null) exchangePanel.SetActive(active == UIPanelType.Exchange);
            if (educationPanel != null) educationPanel.SetActive(active == UIPanelType.Education);
            if (pausePanel != null) pausePanel.SetActive(active == UIPanelType.Pause);
            if (settingsPanel != null) settingsPanel.SetActive(active == UIPanelType.Settings);
            if (gameOverPanel != null) gameOverPanel.SetActive(active == UIPanelType.GameOver);
            if (victoryPanel != null) victoryPanel.SetActive(active == UIPanelType.Victory);

            if (active == UIPanelType.Dialogue && dialogueBodyText != null)
            {
                dialogueTipIndex = 0;
                dialogueBodyText.text = LootopiaLocalization.Get(MerchantTipKeys[0]);
            }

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
            if (controlsHintText != null)
            {
                controlsHintText.text = LootopiaLocalization.Get("hud_controls_hint");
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
            if (dungeonProgressText != null)
            {
                string d1 = gsm.Dungeon1Cleared ? "<color=#86F2C2>OK</color>" : $"{gsm.Zone1Kills}/{LootopiaRules.Dungeon1KillsRequired}";
                string d2 = gsm.Dungeon2Cleared ? "<color=#86F2C2>OK</color>" : $"{gsm.Zone2Kills}/{LootopiaRules.Dungeon2KillsRequired}";
                string bs = gsm.FinalBossDefeated ? "<color=#86F2C2>OK</color>" : $"{gsm.BossKills}/{LootopiaRules.FinalBossKillsRequired}";
                dungeonProgressText.text = LootopiaLocalization.Format("hud_dungeon_progress", d1, d2, bs, gsm.Wallet.LumenBalance, gsm.VictoryLumenTarget);
            }
            if (potionHudText != null)
            {
                potionHudText.text = LootopiaLocalization.Format("hud_potion_chip", gsm.HealthPotions, LootopiaRules.MaxHealthPotionsHeld, gsm.WeaponTier);
            }
            if (walletIncomeBreakdownText != null)
            {
                walletIncomeBreakdownText.text = LootopiaLocalization.Format("wallet_income_breakdown_v2",
                    gsm.TotalCombatIncome, gsm.CombatIncomeSharePercent, gsm.TradingRealizedPnL, gsm.Market.TotalFeesPaid, gsm.TotalLumenSpent);
            }
            RefreshMerchantShopUI();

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
                if (merchQtyTexts[i] != null)
                {
                    merchQtyTexts[i].text = LootopiaLocalization.Format("merch_row_info", locName, qty, info.BaseSellPrice);
                }
                int selCount = qty > 0 ? Mathf.Clamp(merchSelectedCounts[i], 1, qty) : 0;
                merchSelectedCounts[i] = qty > 0 ? selCount : 1;
                if (merchSelectQtyTexts[i] != null)
                {
                    merchSelectQtyTexts[i].text = selCount.ToString();
                }
                if (merchPreviewTexts[i] != null)
                {
                    merchPreviewTexts[i].text = LootopiaLocalization.Format("merch_total_preview", selCount * info.BaseSellPrice);
                }
                if (merchMinusBtns[i] != null) merchMinusBtns[i].interactable = qty > 1 && selCount > 1;
                if (merchPlusBtns[i] != null) merchPlusBtns[i].interactable = qty > 1 && selCount < qty;
                if (merchSell1Btns[i] != null)
                {
                    merchSell1Btns[i].interactable = qty > 0;
                    var btnTmp = merchSell1Btns[i].GetComponentInChildren<TextMeshProUGUI>();
                    if (btnTmp != null) btnTmp.text = LootopiaLocalization.Format("merch_sell_selected", Mathf.Max(1, selCount));
                }
                if (merchSellAllBtns[i] != null) merchSellAllBtns[i].interactable = qty > 0;
            }
            if (merchSellEverythingBtn != null) merchSellEverythingBtn.interactable = gsm.Inventory.GetTotalItemCount() > 0;

            if (inventorySummaryText != null)
            {
                inventorySummaryText.text = LootopiaLocalization.Format("inv_summary", gsm.Inventory.GetTotalItemCount(), gsm.Inventory.GetTotalSellValue());
            }
            if (merchantBalanceText != null)
            {
                merchantBalanceText.text = LootopiaLocalization.Format("merch_balance_bar", gsm.Wallet.LumenBalance, gsm.Inventory.GetTotalSellValue());
            }
            if (dialogueBodyText != null && dialoguePanel != null && dialoguePanel.activeSelf)
            {
                dialogueBodyText.text = LootopiaLocalization.Get(MerchantTipKeys[dialogueTipIndex % MerchantTipKeys.Length]);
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
                        ? FallbackSprite(panelGold, panelSprite)
                        : FallbackSprite(panelCream, panelSprite);
                }
                if (coinTabTexts[i] != null)
                {
                    coinTabTexts[i].color = InkDark;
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

            // Education tabs & body
            for (int i = 0; i < eduTabImages.Length; i++)
            {
                bool active = i == selectedEduTopic;
                if (eduTabImages[i] != null)
                {
                    eduTabImages[i].sprite = active ? FallbackSprite(panelTeal, panelSprite) : FallbackSprite(panelPeach, panelSprite);
                }
                if (eduTabTexts[i] != null)
                {
                    eduTabTexts[i].color = active ? InkLight : InkDark;
                    eduTabTexts[i].text = LootopiaLocalization.Format("edu_tab", i + 1);
                }
            }
            if (eduTitleText != null) eduTitleText.text = LootopiaLocalization.Get(EduTitleKeys[selectedEduTopic]);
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
                victorySummaryText.text = LootopiaLocalization.Format("victory_summary",
                    gsm.Wallet.LumenBalance, gsm.VictoryLumenTarget,
                    gsm.CompletedMilestonesCount, gsm.TotalMilestonesCount,
                    gsm.MonstersDefeatedCount, gsm.TotalCombatIncome,
                    gsm.CombatIncomeSharePercent, gsm.Market.GetTotalRealizedPnL());
            }
        }

        private void BuildUI()
        {
            BuildTopHud();

            modalBackdrop = CreateSolidPanel(transform, "ModalBackdrop", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.14f, 0.13f, 0.25f, 0.68f));
            modalBackdropGroup = modalBackdrop.AddComponent<CanvasGroup>();
            modalBackdrop.SetActive(false);

            BuildInventoryPanel();
            BuildMerchantPanel();
            BuildDialoguePanel();
            BuildWalletPanel();
            BuildExchangePanel();
            BuildEducationPanel();
            BuildPausePanel();
            BuildSettingsPanel();
            BuildGameOverPanel();
            BuildVictoryPanel();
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

            // --- TOP-LEFT STATUS CARD (Cream Pocket Panel: 7-Heart HP Bar + 3 Lives + Coin Lumen + Net Worth) ---
            var statusCard = CreateSlicedPanel(hudRoot.transform, "StatusCard",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -112f), new Vector2(748f, -14f),
                FallbackSprite(panelCream, panelSprite));

            // Pocket 7-Heart Health Bezel (7 discrete heart icons tied directly to PlayerHealth 0..7, zero 0-100 text)
            var hpBezel = CreateSlicedPanel(statusCard.transform, "HpBezel",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -52f), new Vector2(304f, -12f),
                FallbackSprite(panelNavy, panelSprite));

            Sprite resolvedHeart = FallbackSprite(iconHeart, heartIcon);
            for (int i = 0; i < hpHeartIcons.Length; i++)
            {
                float hx = 12f + i * 38f;
                hpHeartIcons[i] = CreateIcon(hpBezel.transform, $"HpHeart_{i}", resolvedHeart,
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(hx, -15f), new Vector2(hx + 30f, 15f));
            }

            // Separate 3-Lives Chip (Pink Pocket badge)
            var livesChip = CreateSlicedPanel(statusCard.transform, "LivesChip",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(312f, -52f), new Vector2(442f, -12f),
                FallbackSprite(panelPink, panelPeach));
            CreateIcon(livesChip.transform, "LivesHeart", resolvedHeart,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(8f, -11f), new Vector2(30f, 11f));
            livesText = CreateTmpText(livesChip.transform, "LivesText", "Lives 3/3", LootopiaTextStyle.Button, 17f, InkDark, TextAlignmentOptions.MidlineLeft,
                Vector2.zero, Vector2.one, new Vector2(34f, 0f), new Vector2(-6f, 0f));

            // Gold Lumen Balance Chip
            var lumenChip = CreateSlicedPanel(statusCard.transform, "LumenChip",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(450f, -52f), new Vector2(-16f, -12f),
                FallbackSprite(cardGold, panelGold));
            CreateIcon(lumenChip.transform, "CoinIcon", FallbackSprite(iconCoin, lumenIcon),
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, -14f), new Vector2(38f, 14f));
            lumenText = CreateTmpText(lumenChip.transform, "LumenText", "50.00 LMN", LootopiaTextStyle.Subheading, 21f, InkDark, TextAlignmentOptions.MidlineLeft,
                Vector2.zero, Vector2.one, new Vector2(44f, 0f), new Vector2(-10f, 0f));

            // Portfolio & Net Worth strip
            var portStrip = CreateSlicedPanel(statusCard.transform, "PortfolioStrip",
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(16f, 10f), new Vector2(-16f, 42f),
                FallbackSprite(cardPeach, panelPeach));
            portfolioText = CreateTmpText(portStrip.transform, "PortfolioText", "Portofolio: 0.00 LMN", LootopiaTextStyle.Caption, 18f, InkDark, TextAlignmentOptions.MidlineLeft,
                Vector2.zero, Vector2.one, new Vector2(12f, 0f), new Vector2(-12f, 0f));

            // --- SKILL HUD BAR (Below StatusCard, non-overlapping with HP bar, ToastBanner, or gameplay road) ---
            BuildSkillHudBar(hudRoot.transform);

            // --- TOP-RIGHT ACTION DOCK (All >9.8:1 WCAG AAA contrast) + MARKET NEWS TICKER ---
            float rx = -18f;
            BindBtnLoc(CreateHudActionBtn(hudRoot.transform, "BtnPause", "Pause", panelNavy, iconExit, InkLight, ref rx, 124f, () => ToggleFromHud(UIPanelType.Pause)), "hud_btn_pause");
            BindBtnLoc(CreateHudActionBtn(hudRoot.transform, "BtnEdu", "Edukasi [H]", panelPeach, iconEdu, InkDark, ref rx, 158f, () => ToggleFromHud(UIPanelType.Education)), "hud_btn_edu");
            BindBtnLoc(CreateHudActionBtn(hudRoot.transform, "BtnExchange", "Exchange [X]", panelMint, iconExchange, InkDark, ref rx, 168f, () => ToggleFromHud(UIPanelType.Exchange)), "hud_btn_exchange");
            BindBtnLoc(CreateHudActionBtn(hudRoot.transform, "BtnWallet", "Wallet", panelGold, iconWallet, InkDark, ref rx, 126f, () => ToggleFromHud(UIPanelType.Wallet)), "hud_btn_wallet");
            BindBtnLoc(CreateHudActionBtn(hudRoot.transform, "BtnMerchant", "Pedagang", panelOrange, iconCoin, InkDark, ref rx, 148f, () => ToggleFromHud(UIPanelType.Merchant)), "hud_btn_merchant");
            BindBtnLoc(CreateHudActionBtn(hudRoot.transform, "BtnInv", "Tas [I]", panelCyan, iconBag, InkDark, ref rx, 126f, () => ToggleFromHud(UIPanelType.Inventory)), "hud_btn_inventory");

            // Sleek News Pill right beneath action dock (auto-size + ellipsis overflow guard)
            var newsPill = CreateSlicedPanel(hudRoot.transform, "MarketNewsPill",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(rx + 10f, -108f), new Vector2(-18f, -68f),
                FallbackSprite(panelPeach, panelCream));
            CreateIcon(newsPill.transform, "MailIcon", iconMail,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, -13f), new Vector2(36f, 13f));
            newsText = CreateTmpText(newsPill.transform, "NewsText", "Berita Pasar: ...", LootopiaTextStyle.Caption, 18f, InkDark, TextAlignmentOptions.MidlineLeft,
                Vector2.zero, Vector2.one, new Vector2(44f, 0f), new Vector2(-16f, 0f));
            newsText.textWrappingMode = TextWrappingModes.NoWrap;
            newsText.enableAutoSizing = true;
            newsText.fontSizeMin = 13f;
            newsText.fontSizeMax = 18f;
            newsText.overflowMode = TextOverflowModes.Ellipsis;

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

        private void BuildSkillHudBar(Transform hudRoot)
        {
            var bar = new GameObject("SkillHudBar");
            bar.transform.SetParent(hudRoot, false);
            var brt = bar.AddComponent<RectTransform>();
            brt.anchorMin = new Vector2(0f, 1f);
            brt.anchorMax = new Vector2(0f, 1f);
            brt.offsetMin = new Vector2(18f, -206f);
            brt.offsetMax = new Vector2(464f, -120f);

            var dashCard = CreateSkillHudCard(
                bar.transform, "SkillSlot_Dash", "DASH", "Left Shift",
                iconSkillDash != null ? iconSkillDash : BuildFallbackSkillIcon(true),
                FallbackSprite(panelCyan, panelSprite),
                0f, 238f,
                out dashSlotBg, out dashIconImage, out dashCooldownOverlay, out dashCountdownText, out dashStatusText);

            // Charge counter ("3/3") in top-right of Dash card
            dashChargeCountText = CreateTmpText(dashCard.transform, "DashChargeCount", "3/3",
                LootopiaTextStyle.Subheading, 15.5f, InkDark, TextAlignmentOptions.MidlineRight,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(140f, -32f), new Vector2(-10f, -6f));
            dashChargeCountText.textWrappingMode = TextWrappingModes.NoWrap;

            // 3 discrete charge indicator pips (● ● ●) between title and key row
            for (int i = 0; i < dashChargePips.Length; i++)
            {
                float px = 74f + i * 50f;
                var pipBg = CreateSolidPanel(dashCard.transform, $"DashChargePipFrame_{i}",
                    new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(px, -48f), new Vector2(px + 44f, -34f),
                    InkDark);
                var pipFill = CreateSolidPanel(pipBg.transform, $"DashChargePip_{i}",
                    Vector2.zero, Vector2.one,
                    new Vector2(2f, 2f), new Vector2(-2f, -2f),
                    new Color32(42, 212, 186, 255));
                dashChargePips[i] = pipFill.GetComponent<Image>();
            }

            CreateSkillHudCard(
                bar.transform, "SkillSlot_PowerStrike", "POWER STRIKE", "Q",
                iconSkillPowerStrike != null ? iconSkillPowerStrike : BuildFallbackSkillIcon(false),
                FallbackSprite(panelGold, panelSprite),
                246f, 446f,
                out powerSlotBg, out powerIconImage, out powerCooldownOverlay, out powerCountdownText, out powerStatusText);

            // Compact Dungeon Milestone pill beneath skill bar (keeps entire combat lane clear!)
            var progPill = CreateSlicedPanel(hudRoot, "DungeonProgressPill",
                new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(18f, -244f), new Vector2(464f, -212f),
                FallbackSprite(panelNavy, panelSprite));
            dungeonProgressText = CreateTmpText(progPill.transform, "ProgressText", "Dungeon: D1 0/2 • D2 0/2 • Boss 0/1",
                LootopiaTextStyle.Caption, 14.5f, InkLight, TextAlignmentOptions.Center,
                Vector2.zero, Vector2.one, new Vector2(10f, 2f), new Vector2(-10f, -2f));
            dungeonProgressText.textWrappingMode = TextWrappingModes.NoWrap;
            dungeonProgressText.enableAutoSizing = true;
            dungeonProgressText.fontSizeMin = 11.5f;
            dungeonProgressText.fontSizeMax = 14.5f;

            // Compact Potion & Weapon Tier chip next to Dungeon pill
            var potPill = CreateSlicedPanel(hudRoot, "PotionHudChip",
                new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(474f, -244f), new Vector2(692f, -212f),
                FallbackSprite(panelTeal, panelNavy));
            potionHudText = CreateTmpText(potPill.transform, "PotionText", "[R] Potion: 0/5  |  Tier 0",
                LootopiaTextStyle.Caption, 14.5f, InkLight, TextAlignmentOptions.Center,
                Vector2.zero, Vector2.one, new Vector2(8f, 2f), new Vector2(-8f, -2f));
            potionHudText.textWrappingMode = TextWrappingModes.NoWrap;
            potionHudText.enableAutoSizing = true;
            potionHudText.fontSizeMin = 11.5f;
            potionHudText.fontSizeMax = 14.5f;
        }

        private GameObject CreateSkillHudCard(
            Transform parent, string objectName, string skillTitle, string keyLabel,
            Sprite skillIcon, Sprite readyCardSprite,
            float xMin, float xMax,
            out Image cardBg, out Image iconImg, out Image cooldownOverlay,
            out TextMeshProUGUI countdownTmp, out TextMeshProUGUI statusTmp)
        {
            var card = CreateSlicedPanel(parent, objectName,
                new Vector2(0f, 0f), new Vector2(0f, 1f),
                new Vector2(xMin, 0f), new Vector2(xMax, 0f),
                readyCardSprite);
            cardBg = card.GetComponent<Image>();

            var iconFrame = CreateSlicedPanel(card.transform, "IconFrame",
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(10f, -28f), new Vector2(66f, 28f),
                FallbackSprite(panelNavy, panelSprite));

            iconImg = CreateIcon(iconFrame.transform, "SkillIcon", skillIcon,
                Vector2.zero, Vector2.one, new Vector2(7f, 7f), new Vector2(-7f, -7f));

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

            var titleTmp = CreateTmpText(card.transform, "SkillName", skillTitle,
                LootopiaTextStyle.Subheading, 15.5f, InkDark, TextAlignmentOptions.MidlineLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(74f, -32f), new Vector2(-52f, -6f));
            titleTmp.textWrappingMode = TextWrappingModes.NoWrap;
            titleTmp.enableAutoSizing = true;
            titleTmp.fontSizeMin = 12f;
            titleTmp.fontSizeMax = 15.5f;

            var keyBadge = CreateSlicedPanel(card.transform, "KeyBadge",
                new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(74f, 8f), new Vector2(142f, 34f),
                FallbackSprite(panelNavy, panelSprite));
            var keyTmp = CreateTmpText(keyBadge.transform, "KeyText", keyLabel,
                LootopiaTextStyle.Button, 13.5f, InkLight, TextAlignmentOptions.Center,
                Vector2.zero, Vector2.one, new Vector2(4f, 2f), new Vector2(-4f, -2f));
            keyTmp.textWrappingMode = TextWrappingModes.NoWrap;
            keyTmp.enableAutoSizing = true;
            keyTmp.fontSizeMin = 10.5f;
            keyTmp.fontSizeMax = 13.5f;

            statusTmp = CreateTmpText(card.transform, "ReadyStatus", "SIAP",
                LootopiaTextStyle.Button, 14.5f, ProfitGreen, TextAlignmentOptions.MidlineRight,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(144f, 8f), new Vector2(-10f, 34f));
            statusTmp.textWrappingMode = TextWrappingModes.NoWrap;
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
                FallbackSprite(panelCream, panelSprite));

            // Colored Pocket Header Bar
            var header = CreateSlicedPanel(win.transform, "HeaderBar",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(14f, -78f), new Vector2(-14f, -14f),
                FallbackSprite(headerSprite, panelTeal));

            float titleLeft = 20f;
            if (titleIcon != null)
            {
                CreateIcon(header.transform, "HeaderIcon", titleIcon,
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16f, -18f), new Vector2(52f, 18f));
                titleLeft = 64f;
            }

            CreateTmpText(header.transform, "HeaderTitle", title, LootopiaTextStyle.Heading, 30f, headerTextColor, TextAlignmentOptions.MidlineLeft,
                Vector2.zero, Vector2.one, new Vector2(titleLeft, 0f), new Vector2(showCloseBtn ? -70f : -20f, 0f));

            if (showCloseBtn)
            {
                var closeGo = new GameObject("CloseBtn");
                closeGo.transform.SetParent(header.transform, false);
                var crt = closeGo.AddComponent<RectTransform>();
                crt.anchorMin = new Vector2(1f, 0.5f);
                crt.anchorMax = new Vector2(1f, 0.5f);
                crt.offsetMin = new Vector2(-56f, -22f);
                crt.offsetMax = new Vector2(-12f, 22f);
                var cImg = closeGo.AddComponent<Image>();
                cImg.sprite = FallbackSprite(closeBtnSprite, panelBerry);
                cImg.preserveAspect = true;

                var btn = closeGo.AddComponent<Button>();
                if (closeBtnHoverSprite != null)
                {
                    btn.transition = Selectable.Transition.SpriteSwap;
                    var ss = btn.spriteState;
                    ss.highlightedSprite = closeBtnHoverSprite;
                    ss.pressedSprite = closeBtnHoverSprite;
                    btn.spriteState = ss;
                }
                else
                {
                    ApplyButtonColorBlock(btn);
                }
                UIButtonClickSfx.Attach(btn);
                btn.onClick.AddListener(() =>
                {
                    gsm?.UIState?.CloseAll();
                });
            }

            win.SetActive(false);
            return win;
        }

        // =========================================================================
        // 3. ALL 10 GAMEPLAY UI PANELS (Pocket GUI Consistent)
        // =========================================================================

        private void BuildInventoryPanel()
        {
            inventoryPanel = CreatePocketWindow("InventoryPanel", "TAS MATERIAL", panelBlue, iconBag, InkLight, 900f, 596f);
            BindWindowTitle(inventoryPanel, "inv_title");

            var items = LootopiaCatalog.AllItems;
            for (int i = 0; i < items.Length; i++)
            {
                float top = -94f - i * 100f;
                var row = CreateSlicedPanel(inventoryPanel.transform, $"InvRow_{items[i]}",
                    new Vector2(0f, 1f), new Vector2(1f, 1f),
                    new Vector2(24f, top - 88f), new Vector2(-24f, top),
                    FallbackSprite(cardPeach, panelPeach));

                // Square Item Slot Frame
                var slot = CreateSlicedPanel(row.transform, "ItemSlot",
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(16f, -32f), new Vector2(80f, 32f),
                    FallbackSprite(cardCream, panelCream));
                CreateIcon(slot.transform, "Icon", GetItemSprite(items[i]),
                    Vector2.zero, Vector2.one, new Vector2(10f, 10f), new Vector2(-10f, -10f));

                invNameTexts[i] = CreateTmpText(row.transform, "NameDesc", "", LootopiaTextStyle.Body, 21f, InkDark, TextAlignmentOptions.MidlineLeft,
                    Vector2.zero, Vector2.one, new Vector2(98f, 6f), new Vector2(-180f, -6f));

                var qtyBadge = CreateSlicedPanel(row.transform, "QtyBadge",
                    new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                    new Vector2(-176f, -34f), new Vector2(-14f, 34f),
                    FallbackSprite(cardGold, panelGold));
                invQtyTexts[i] = CreateTmpText(qtyBadge.transform, "Qty", "", LootopiaTextStyle.Subheading, 20f, InkDark, TextAlignmentOptions.Center,
                    Vector2.zero, Vector2.one, new Vector2(8f, 6f), new Vector2(-8f, -6f));
                invQtyTexts[i].lineSpacing = 0f;
            }

            var footer = CreateSlicedPanel(inventoryPanel.transform, "SummaryFooter",
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(24f, 22f), new Vector2(-24f, 76f),
                FallbackSprite(cardCyan, panelCyan));
            inventorySummaryText = CreateTmpText(footer.transform, "Summary", "", LootopiaTextStyle.Button, 19f, InkDark, TextAlignmentOptions.Center,
                Vector2.zero, Vector2.one, new Vector2(16f, 4f), new Vector2(-16f, -4f));
        }

        private void BuildMerchantPanel()
        {
            merchantPanel = CreatePocketWindow("MerchantPanel", "MERCHANT KOTA — TOKO MATERIAL", panelGold, iconCoin, InkDark, 1080f, 730f);
            BindWindowTitle(merchantPanel, "merch_title");

            // Integrated Merchant NPC Dialogue Greeting Strip
            var greetBox = CreateSlicedPanel(merchantPanel.transform, "MerchantDialogueStrip",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -154f), new Vector2(-24f, -92f),
                FallbackSprite(cardPeach, panelPeach));
            var portSlot = CreateSlicedPanel(greetBox.transform, "MerchantPortraitSlot",
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(12f, -24f), new Vector2(60f, 24f),
                FallbackSprite(cardCream, panelCream));
            CreateIcon(portSlot.transform, "Portrait", merchantPortrait,
                Vector2.zero, Vector2.one, new Vector2(4f, 4f), new Vector2(-4f, -4f));
            merchantGreetingText = CreateTmpText(greetBox.transform, "Greeting",
                LootopiaLocalization.Get("merch_greeting_default"),
                LootopiaTextStyle.Body, 18.5f, InkDark, TextAlignmentOptions.MidlineLeft,
                Vector2.zero, Vector2.one, new Vector2(74f, 4f), new Vector2(-16f, -4f));

            // Balance & Bag Value Banner
            var balBar = CreateSlicedPanel(merchantPanel.transform, "BalanceBar",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -204f), new Vector2(-24f, -162f),
                FallbackSprite(cardGold, panelGold));
            merchantBalanceText = CreateTmpText(balBar.transform, "Balance", "", LootopiaTextStyle.Subheading, 20f, InkDark, TextAlignmentOptions.MidlineLeft,
                Vector2.zero, Vector2.one, new Vector2(16f, 0f), new Vector2(-16f, 0f));

            // Merchant Tabs: [Sell Materials] | [Shop & Upgrades]
            merchTabSellBtn = CreatePocketButton(merchantPanel.transform, "TabSellBtn", "Jual Material", 19f, panelCyan, InkDark,
                new Vector2(0f, 1f), new Vector2(0.5f, 1f), new Vector2(24f, -252f), new Vector2(-8f, -212f), () => SetMerchantTab(false));
            BindBtnLoc(merchTabSellBtn, "merch_tab_sell");
            merchTabShopBtn = CreatePocketButton(merchantPanel.transform, "TabShopBtn", "Toko & Upgrade", 19f, panelGold, InkDark,
                new Vector2(0.5f, 1f), new Vector2(1f, 1f), new Vector2(8f, -252f), new Vector2(-24f, -212f), () => SetMerchantTab(true));
            BindBtnLoc(merchTabShopBtn, "merch_tab_shop");

            // Container A: Sell Materials (existing 4 rows + Sell Everything button)
            merchSellContainer = new GameObject("SellTabContent");
            merchSellContainer.transform.SetParent(merchantPanel.transform, false);
            var sellRt = merchSellContainer.AddComponent<RectTransform>();
            sellRt.anchorMin = Vector2.zero;
            sellRt.anchorMax = Vector2.one;
            sellRt.offsetMin = Vector2.zero;
            sellRt.offsetMax = Vector2.zero;

            var items = LootopiaCatalog.AllItems;
            for (int i = 0; i < items.Length; i++)
            {
                ItemId itemId = items[i];
                float top = -264f - i * 88f;
                var row = CreateSlicedPanel(merchSellContainer.transform, $"MerchRow_{itemId}",
                    new Vector2(0f, 1f), new Vector2(1f, 1f),
                    new Vector2(24f, top - 78f), new Vector2(-24f, top),
                    FallbackSprite(cardCream, panelCream));

                var slot = CreateSlicedPanel(row.transform, "Slot",
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, -26f), new Vector2(66f, 26f),
                    FallbackSprite(cardPeach, panelPeach));
                CreateIcon(slot.transform, "Icon", GetItemSprite(itemId),
                    Vector2.zero, Vector2.one, new Vector2(8f, 8f), new Vector2(-8f, -8f));

                int rowIndex = i;
                merchQtyTexts[i] = CreateTmpText(row.transform, "Info", "", LootopiaTextStyle.Body, 19f, InkDark, TextAlignmentOptions.MidlineLeft,
                    Vector2.zero, new Vector2(0.50f, 1f), new Vector2(78f, 16f), Vector2.zero);

                merchPreviewTexts[i] = CreateTmpText(row.transform, "TotalPreview", "", LootopiaTextStyle.Caption, 16.5f, ProfitGreen, TextAlignmentOptions.MidlineLeft,
                    Vector2.zero, new Vector2(0.50f, 0.45f), new Vector2(78f, 4f), Vector2.zero);

                // Quantity selector (- [qty] +)
                merchMinusBtns[i] = CreatePocketButton(row.transform, $"QtyMinus_{itemId}", "-", 20f, panelPeach, InkDark,
                    new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-478f, -22f), new Vector2(-436f, 22f), () =>
                    {
                        int owned = gsm.Inventory.GetQuantity(itemId);
                        if (owned > 1)
                        {
                            merchSelectedCounts[rowIndex] = Mathf.Clamp(merchSelectedCounts[rowIndex] - 1, 1, owned);
                            RefreshAllUI();
                        }
                    });

                var qtyPill = CreateSlicedPanel(row.transform, $"QtyBox_{itemId}",
                    new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-430f, -22f), new Vector2(-374f, 22f),
                    FallbackSprite(cardPeach, panelPeach));
                merchSelectQtyTexts[i] = CreateTmpText(qtyPill.transform, "QtyVal", "0", LootopiaTextStyle.Subheading, 19f, InkDark, TextAlignmentOptions.Center,
                    Vector2.zero, Vector2.one, new Vector2(4f, 0f), new Vector2(-4f, 0f));

                merchPlusBtns[i] = CreatePocketButton(row.transform, $"QtyPlus_{itemId}", "+", 20f, panelPeach, InkDark,
                    new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-368f, -22f), new Vector2(-326f, 22f), () =>
                    {
                        int owned = gsm.Inventory.GetQuantity(itemId);
                        if (owned > 1)
                        {
                            merchSelectedCounts[rowIndex] = Mathf.Clamp(merchSelectedCounts[rowIndex] + 1, 1, owned);
                            RefreshAllUI();
                        }
                    });

                merchSell1Btns[i] = CreatePocketButton(row.transform, $"Sell1_{itemId}", "Jual (1)", 18f, panelCyan, InkDark,
                    new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-316f, -24f), new Vector2(-174f, 24f), () =>
                    {
                        int owned = gsm.Inventory.GetQuantity(itemId);
                        int sellQty = owned > 0 ? Mathf.Clamp(merchSelectedCounts[rowIndex], 1, owned) : 1;
                        if (!gsm.SellMaterial(itemId, sellQty, out string msg))
                        {
                            gsm.Sfx?.Play(SfxType.Error);
                            gsm.UIState?.Notify(msg, true);
                        }
                        else if (merchantGreetingText != null)
                        {
                            merchantGreetingText.text = LootopiaLocalization.Format("merch_thanks_1", msg);
                        }
                    });

                merchSellAllBtns[i] = CreatePocketButton(row.transform, $"SellAll_{itemId}", "Jual Semua", 18f, panelGold, InkDark,
                    new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-164f, -24f), new Vector2(-14f, 24f), () =>
                    {
                        int qty = gsm.Inventory.GetQuantity(itemId);
                        if (qty <= 0 || !gsm.SellMaterial(itemId, qty, out string msg))
                        {
                            gsm.Sfx?.Play(SfxType.Error);
                            gsm.UIState?.Notify(LootopiaLocalization.Get("merch_err_no_item"), true);
                        }
                        else if (merchantGreetingText != null)
                        {
                            merchantGreetingText.text = LootopiaLocalization.Format("merch_thanks_all", msg);
                        }
                    });
                BindBtnLoc(merchSellAllBtns[i], "merch_sell_all");
            }

            merchSellEverythingBtn = CreatePocketButton(merchSellContainer.transform, "SellEverythingBtn", "Jual Semua Material Sekaligus", 22f, panelMint, InkDark,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-240f, 18f), new Vector2(240f, 70f), () =>
                {
                    int sold = gsm.SellAllMaterials(out float earned);
                    if (sold == 0)
                    {
                        gsm.Sfx?.Play(SfxType.Error);
                        gsm.UIState?.Notify(LootopiaLocalization.Get("merch_err_empty_bag"), true);
                    }
                    else if (merchantGreetingText != null)
                    {
                        merchantGreetingText.text = LootopiaLocalization.Format("merch_thanks_everything", earned);
                    }
                });
            BindBtnLoc(merchSellEverythingBtn, "merch_sell_everything");

            // Container B: Shop & Upgrades (Economy Sinks — Weapon Upgrade, Health Potion, Boss Arena Seal)
            merchShopContainer = new GameObject("ShopTabContent");
            merchShopContainer.transform.SetParent(merchantPanel.transform, false);
            var shopRt = merchShopContainer.AddComponent<RectTransform>();
            shopRt.anchorMin = Vector2.zero;
            shopRt.anchorMax = Vector2.one;
            shopRt.offsetMin = Vector2.zero;
            shopRt.offsetMax = Vector2.zero;

            // Card 1: Weapon Upgrade
            var wepCard = CreateSlicedPanel(merchShopContainer.transform, "SinkWeaponCard",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -386f), new Vector2(-24f, -268f),
                FallbackSprite(cardCream, panelCream));
            sinkWeaponTitleText = CreateTmpText(wepCard.transform, "Title", "", LootopiaTextStyle.Subheading, 21f, InkDark, TextAlignmentOptions.MidlineLeft,
                new Vector2(0f, 0.5f), new Vector2(0.68f, 1f), new Vector2(22f, 0f), new Vector2(-8f, -12f));
            sinkWeaponDescText = CreateTmpText(wepCard.transform, "Desc", "", LootopiaTextStyle.Body, 17.5f, InkMuted, TextAlignmentOptions.MidlineLeft,
                new Vector2(0f, 0f), new Vector2(0.68f, 0.52f), new Vector2(22f, 12f), new Vector2(-8f, 0f));
            sinkWeaponBuyBtn = CreatePocketButton(wepCard.transform, "BuyWeaponBtn", "Upgrade", 19f, panelGold, InkDark,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-290f, -28f), new Vector2(-20f, 28f), () =>
                {
                    if (!gsm.TryUpgradeWeapon(out string msg))
                    {
                        gsm.Sfx?.Play(SfxType.Error);
                        gsm.UIState?.Notify(msg, true);
                    }
                    else if (merchantGreetingText != null) merchantGreetingText.text = msg;
                });

            // Card 2: Health Potion (Buy + Use)
            var potCard = CreateSlicedPanel(merchShopContainer.transform, "SinkPotionCard",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -520f), new Vector2(-24f, -402f),
                FallbackSprite(cardCream, panelCream));
            sinkPotionTitleText = CreateTmpText(potCard.transform, "Title", "", LootopiaTextStyle.Subheading, 21f, InkDark, TextAlignmentOptions.MidlineLeft,
                new Vector2(0f, 0.5f), new Vector2(0.60f, 1f), new Vector2(22f, 0f), new Vector2(-8f, -12f));
            sinkPotionDescText = CreateTmpText(potCard.transform, "Desc", "", LootopiaTextStyle.Body, 17.5f, InkMuted, TextAlignmentOptions.MidlineLeft,
                new Vector2(0f, 0f), new Vector2(0.60f, 0.52f), new Vector2(22f, 12f), new Vector2(-8f, 0f));
            sinkPotionUseBtn = CreatePocketButton(potCard.transform, "UsePotionBtn", "Pakai [R]", 18f, panelMint, InkDark,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-386f, -28f), new Vector2(-224f, 28f), () =>
                {
                    if (!gsm.TryUseHealthPotion(out string msg))
                    {
                        gsm.Sfx?.Play(SfxType.Error);
                        gsm.UIState?.Notify(msg, true);
                    }
                    else if (merchantGreetingText != null) merchantGreetingText.text = msg;
                });
            sinkPotionBuyBtn = CreatePocketButton(potCard.transform, "BuyPotionBtn", "Beli", 18f, panelCyan, InkDark,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-212f, -28f), new Vector2(-20f, 28f), () =>
                {
                    if (!gsm.TryBuyHealthPotion(out string msg))
                    {
                        gsm.Sfx?.Play(SfxType.Error);
                        gsm.UIState?.Notify(msg, true);
                    }
                    else if (merchantGreetingText != null) merchantGreetingText.text = msg;
                });

            // Card 3: Boss Arena Seal / Enter Boss Phase Trigger
            var sealCard = CreateSlicedPanel(merchShopContainer.transform, "SinkBossSealCard",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -654f), new Vector2(-24f, -536f),
                FallbackSprite(cardPeach, panelPeach));
            sinkSealTitleText = CreateTmpText(sealCard.transform, "Title", "", LootopiaTextStyle.Subheading, 21f, InkDark, TextAlignmentOptions.MidlineLeft,
                new Vector2(0f, 0.5f), new Vector2(0.68f, 1f), new Vector2(22f, 0f), new Vector2(-8f, -12f));
            sinkSealDescText = CreateTmpText(sealCard.transform, "Desc", "", LootopiaTextStyle.Body, 17.5f, InkMuted, TextAlignmentOptions.MidlineLeft,
                new Vector2(0f, 0f), new Vector2(0.68f, 0.52f), new Vector2(22f, 12f), new Vector2(-8f, 0f));
            sinkSealActionBtn = CreatePocketButton(sealCard.transform, "BuyBossSealBtn", "Buka", 19f, panelOrange, InkDark,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-290f, -28f), new Vector2(-20f, 28f), () =>
                {
                    if (!gsm.BossSealUnlocked)
                    {
                        if (!gsm.TryBuyBossSeal(out string msg))
                        {
                            gsm.Sfx?.Play(SfxType.Error);
                            gsm.UIState?.Notify(msg, true);
                        }
                        else if (merchantGreetingText != null) merchantGreetingText.text = msg;
                    }
                    else if (gsm.CanEnterBossPhase)
                    {
                        if (!gsm.TryStartBossPhaseTransition(out string msg))
                        {
                            gsm.Sfx?.Play(SfxType.Error);
                            gsm.UIState?.Notify(msg, true);
                        }
                    }
                });

            SetMerchantTab(false);
        }

        public void SetMerchantTab(bool showShop)
        {
            merchShopTabActive = showShop;
            if (merchSellContainer != null) merchSellContainer.SetActive(!showShop);
            if (merchShopContainer != null) merchShopContainer.SetActive(showShop);
            if (merchTabSellBtn != null)
            {
                var img = merchTabSellBtn.GetComponent<Image>();
                if (img != null) img.sprite = FallbackSprite(!showShop ? panelCyan : panelGrey, panelSprite);
            }
            if (merchTabShopBtn != null)
            {
                var img = merchTabShopBtn.GetComponent<Image>();
                if (img != null) img.sprite = FallbackSprite(showShop ? panelGold : panelGrey, panelSprite);
            }
            RefreshMerchantShopUI();
        }

        private void RefreshMerchantShopUI()
        {
            if (gsm == null) return;

            if (sinkWeaponTitleText != null)
            {
                sinkWeaponTitleText.text = LootopiaLocalization.Format("sink_weapon_title", gsm.WeaponTier, gsm.MaxWeaponTier);
            }
            if (sinkWeaponDescText != null)
            {
                int cur = gsm.CurrentWeaponDamage;
                if (gsm.WeaponTier >= gsm.MaxWeaponTier)
                    sinkWeaponDescText.text = LootopiaLocalization.Format("sink_weapon_desc_max", cur, cur * LootopiaRules.PowerStrikeDamageMultiplier);
                else
                    sinkWeaponDescText.text = LootopiaLocalization.Format("sink_weapon_desc", cur, gsm.NextWeaponDamage,
                        cur * LootopiaRules.PowerStrikeDamageMultiplier, gsm.NextWeaponDamage * LootopiaRules.PowerStrikeDamageMultiplier);
            }
            if (sinkWeaponBuyBtn != null)
            {
                bool canUp = gsm.WeaponTier < gsm.MaxWeaponTier;
                sinkWeaponBuyBtn.interactable = canUp;
                var t = sinkWeaponBuyBtn.GetComponentInChildren<TextMeshProUGUI>();
                if (t != null) t.text = canUp
                    ? LootopiaLocalization.Format("sink_upgrade_btn", gsm.NextWeaponUpgradeCost)
                    : LootopiaLocalization.Get("sink_weapon_max");
            }

            if (sinkPotionTitleText != null)
            {
                sinkPotionTitleText.text = LootopiaLocalization.Format("sink_potion_title", gsm.HealthPotions, LootopiaRules.MaxHealthPotionsHeld);
            }
            if (sinkPotionDescText != null)
            {
                sinkPotionDescText.text = LootopiaLocalization.Format("sink_potion_desc", LootopiaRules.HealthPotionHealAmount);
            }
            if (sinkPotionBuyBtn != null)
            {
                sinkPotionBuyBtn.interactable = gsm.HealthPotions < LootopiaRules.MaxHealthPotionsHeld;
                var t = sinkPotionBuyBtn.GetComponentInChildren<TextMeshProUGUI>();
                if (t != null) t.text = LootopiaLocalization.Format("sink_potion_buy", LootopiaRules.HealthPotionCostLumen);
            }
            if (sinkPotionUseBtn != null)
            {
                sinkPotionUseBtn.interactable = gsm.HealthPotions > 0 && playerHealth != null && playerHealth.CurrentHp < playerHealth.MaxHp;
                var t = sinkPotionUseBtn.GetComponentInChildren<TextMeshProUGUI>();
                if (t != null) t.text = LootopiaLocalization.Get("sink_potion_use");
            }

            if (sinkSealTitleText != null)
            {
                sinkSealTitleText.text = LootopiaLocalization.Get("sink_seal_title");
            }
            if (sinkSealDescText != null)
            {
                sinkSealDescText.text = LootopiaLocalization.Get(gsm.BossSealUnlocked ? "sink_seal_desc_ready" : "sink_seal_desc_locked");
            }
            if (sinkSealActionBtn != null)
            {
                var t = sinkSealActionBtn.GetComponentInChildren<TextMeshProUGUI>();
                if (!gsm.BossSealUnlocked)
                {
                    sinkSealActionBtn.interactable = true;
                    if (t != null) t.text = LootopiaLocalization.Format("sink_seal_buy", LootopiaRules.BossSealCostLumen);
                }
                else if (gsm.CanEnterBossPhase)
                {
                    sinkSealActionBtn.interactable = true;
                    if (t != null) t.text = LootopiaLocalization.Get("sink_enter_boss");
                }
                else
                {
                    sinkSealActionBtn.interactable = false;
                    if (t != null) t.text = gsm.FinalBossDefeated
                        ? LootopiaLocalization.Get("boss_tr_defeated")
                        : (gsm.BossPhaseActive ? LootopiaLocalization.Get("boss_tr_already") : LootopiaLocalization.Get("sink_seal_owned"));
                }
            }
        }

        private void BuildDialoguePanel()
        {
            // Bottom-anchored RPG Dialogue Box matching Pocket GUI dialogue aesthetic
            dialoguePanel = CreateSlicedPanel(modalBackdrop.transform, "DialoguePanel",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-500f, 42f), new Vector2(500f, 302f),
                FallbackSprite(panelCream, panelSprite));

            // Speaker Nameplate overlapping top-left
            var nameplate = CreateSlicedPanel(dialoguePanel.transform, "SpeakerNameplate",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -20f), new Vector2(310f, 32f),
                FallbackSprite(panelPink, panelSprite));
            BindLoc(CreateTmpText(nameplate.transform, "SpeakerName", "MERCHANT KOTA", LootopiaTextStyle.Heading, 24f, InkDark, TextAlignmentOptions.Center,
                Vector2.zero, Vector2.one, new Vector2(10f, 0f), new Vector2(-10f, 0f)), "npc_speaker");

            // Portrait Box on left
            var portFrame = CreateSlicedPanel(dialoguePanel.transform, "PortraitFrame",
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(24f, -86f), new Vector2(174f, 64f),
                FallbackSprite(cardPeach, panelPeach));
            CreateIcon(portFrame.transform, "NpcPortrait", merchantPortrait,
                Vector2.zero, Vector2.one, new Vector2(14f, 12f), new Vector2(-14f, -12f));

            // Dialogue text area
            var textCard = CreateSlicedPanel(dialoguePanel.transform, "DialogueBodyBox",
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(190f, 84f), new Vector2(-24f, -34f),
                FallbackSprite(cardCream, panelCream));
            dialogueBodyText = CreateTmpText(textCard.transform, "DialogueBody", LootopiaLocalization.Get(MerchantTipKeys[0]), LootopiaTextStyle.Body, 22f, InkDark, TextAlignmentOptions.TopLeft,
                Vector2.zero, Vector2.one, new Vector2(18f, 12f), new Vector2(-18f, -12f));

            // Action Buttons along bottom (generous spacing & non-cramped labels)
            BindBtnLoc(CreatePocketButton(dialoguePanel.transform, "OpenShopBtn", "Buka Toko Material", 20f, panelMint, InkDark,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(190f, 20f), new Vector2(466f, 70f), () =>
                {
                    gsm?.UIState?.OpenPanel(UIPanelType.Merchant);
                }, iconCoin), "dlg_open_shop");

            BindBtnLoc(CreatePocketButton(dialoguePanel.transform, "NextTipBtn", "Tips Pasar", 20f, panelGold, InkDark,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(482f, 20f), new Vector2(736f, 70f), () =>
                {
                    dialogueTipIndex = (dialogueTipIndex + 1) % MerchantTipKeys.Length;
                    if (dialogueBodyText != null) dialogueBodyText.text = LootopiaLocalization.Get(MerchantTipKeys[dialogueTipIndex]);
                }, iconEdu), "dlg_next_tip");

            BindBtnLoc(CreatePocketButton(dialoguePanel.transform, "CloseDialogueBtn", "Tutup [Esc]", 19f, panelGrey, InkDark,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-248f, 20f), new Vector2(-24f, 70f), () =>
                {
                    gsm?.UIState?.CloseAll();
                }), "menu_close_esc");

            dialoguePanel.SetActive(false);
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
                FallbackSprite(cardCream, panelCream));
            walletHoldingsText = CreateTmpText(holdBox.transform, "HoldingsText", "", LootopiaTextStyle.Body, 19f, InkDark, TextAlignmentOptions.TopLeft,
                Vector2.zero, Vector2.one, new Vector2(18f, 12f), new Vector2(-18f, -12f));

            BindLoc(CreateTmpText(walletPanel.transform, "HistTitle", "Riwayat Transaksi Terbaru", LootopiaTextStyle.Subheading, 22f, InkDark, TextAlignmentOptions.MidlineLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(28f, -398f), new Vector2(-28f, -364f)), "wallet_history_title");

            var histBox = CreateSlicedPanel(walletPanel.transform, "HistBox",
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(24f, 66f), new Vector2(-24f, -402f),
                FallbackSprite(cardPeach, panelPeach));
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
            exchangeEventText = CreateTmpText(evBox.transform, "EventText", "", LootopiaTextStyle.Body, 19f, InkDark, TextAlignmentOptions.MidlineLeft,
                Vector2.zero, Vector2.one, new Vector2(18f, 6f), new Vector2(-18f, -6f));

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
            bool ok = isBuy
                ? gsm.Market.BuyUnits(selectedCoin, units, out string msg)
                : gsm.Market.SellUnits(selectedCoin, units, out msg);

            gsm.Sfx?.Play(ok ? SfxType.CryptoTrade : SfxType.Error);
            gsm.UIState?.Notify(msg, !ok);
            RefreshAllUI();
        }

        private void BuildEducationPanel()
        {
            educationPanel = CreatePocketWindow("EducationPanel", "PANDUAN LITERASI KRIPTO", panelGold, iconEdu, InkDark, 1020f, 610f);
            BindWindowTitle(educationPanel, "edu_title");

            for (int i = 0; i < EduTitleKeys.Length; i++)
            {
                int idx = i;
                float x0 = 24f + i * 244f;
                var btn = CreatePocketButton(educationPanel.transform, $"EduTab_{i}", $"Topik {i + 1}", 20f, panelPeach, InkDark,
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x0, -146f), new Vector2(x0 + 232f, -94f), () =>
                    {
                        selectedEduTopic = idx;
                        RefreshAllUI();
                    });
                eduTabImages[i] = btn.GetComponent<Image>();
                eduTabTexts[i] = btn.GetComponentInChildren<TextMeshProUGUI>();
            }

            eduTitleText = CreateTmpText(educationPanel.transform, "TopicTitle", "", LootopiaTextStyle.Heading, 27f, InkDark, TextAlignmentOptions.MidlineLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(28f, -206f), new Vector2(-28f, -158f));

            var bodyBox = CreateSlicedPanel(educationPanel.transform, "BodyBox",
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(24f, 24f), new Vector2(-24f, -214f),
                FallbackSprite(cardCream, panelCream));
            eduBodyText = CreateTmpText(bodyBox.transform, "TopicBody", "", LootopiaTextStyle.Body, 22f, InkDark, TextAlignmentOptions.TopLeft,
                Vector2.zero, Vector2.one, new Vector2(26f, 20f), new Vector2(-26f, -20f));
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

        private void BuildSettingsPanel()
        {
            settingsPanel = CreatePocketWindow("SettingsPanel", "PENGATURAN", panelOrange, iconSettings, InkDark, 640f, 560f);
            BindWindowTitle(settingsPanel, "settings_title");

            // Language Selection Card (Indonesia / English)
            var langCard = CreateSlicedPanel(settingsPanel.transform, "LanguageCard",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(28f, -208f), new Vector2(-28f, -96f),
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

            var audioCard = CreateSlicedPanel(settingsPanel.transform, "AudioCard",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(28f, -342f), new Vector2(-28f, -220f),
                FallbackSprite(cardPeach, panelPeach));

            volumeLabel = CreateTmpText(audioCard.transform, "VolLabel", "Master Volume: 70%", LootopiaTextStyle.Subheading, 22f, InkDark, TextAlignmentOptions.MidlineLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(20f, -52f), new Vector2(-20f, -12f));

            // Crisp Pocket GUI Pixel Slider (Navy 9-slice track + Mint fill + Gold indigo-outlined knob)
            var sliderGo = new GameObject("VolumeSlider");
            sliderGo.transform.SetParent(audioCard.transform, false);
            var srt = sliderGo.AddComponent<RectTransform>();
            srt.anchorMin = new Vector2(0f, 0f);
            srt.anchorMax = new Vector2(1f, 0f);
            srt.offsetMin = new Vector2(22f, 22f);
            srt.offsetMax = new Vector2(-22f, 54f);
            var sBg = sliderGo.AddComponent<Image>();
            sBg.sprite = FallbackSprite(panelNavy, panelSprite);
            sBg.type = Image.Type.Sliced;
            sBg.color = Color.white;

            // Fill Area inset inside Navy border
            var fillArea = new GameObject("FillArea");
            fillArea.transform.SetParent(sliderGo.transform, false);
            var fart = fillArea.AddComponent<RectTransform>();
            fart.anchorMin = Vector2.zero;
            fart.anchorMax = Vector2.one;
            fart.offsetMin = new Vector2(6f, 6f);
            fart.offsetMax = new Vector2(-6f, -6f);

            var fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(fillArea.transform, false);
            var flrt = fillGo.AddComponent<RectTransform>();
            flrt.anchorMin = Vector2.zero;
            flrt.anchorMax = Vector2.one;
            flrt.sizeDelta = Vector2.zero;
            var flImg = fillGo.AddComponent<Image>();
            flImg.sprite = FallbackSprite(panelMint, panelSprite);
            flImg.type = Image.Type.Sliced;
            flImg.color = Color.white;

            // Handle Slide Area with bold indigo-outlined Gold knob
            var handleArea = new GameObject("HandleSlideArea");
            handleArea.transform.SetParent(sliderGo.transform, false);
            var hart = handleArea.AddComponent<RectTransform>();
            hart.anchorMin = Vector2.zero;
            hart.anchorMax = Vector2.one;
            hart.offsetMin = new Vector2(14f, 0f);
            hart.offsetMax = new Vector2(-14f, 0f);

            var handleGo = new GameObject("Handle");
            handleGo.transform.SetParent(handleArea.transform, false);
            var hrt = handleGo.AddComponent<RectTransform>();
            hrt.sizeDelta = new Vector2(30f, 42f);
            var hImg = handleGo.AddComponent<Image>();
            hImg.sprite = FallbackSprite(panelGold, panelCream);
            hImg.type = Image.Type.Sliced;
            hImg.color = Color.white;

            volumeSlider = sliderGo.AddComponent<Slider>();
            volumeSlider.minValue = 0f;
            volumeSlider.maxValue = 1f;
            volumeSlider.fillRect = flrt;
            volumeSlider.handleRect = hrt;
            volumeSlider.targetGraphic = hImg;
            volumeSlider.value = gsm != null && gsm.Sfx != null ? gsm.Sfx.MasterVolume : 0.7f;
            volumeSlider.onValueChanged.AddListener(v =>
            {
                gsm?.Sfx?.SetMasterVolume(v);
                RefreshAllUI();
            });

            var sfxBtn = CreatePocketButton(settingsPanel.transform, "SfxToggleBtn", "Efek Suara (SFX): AKTIF", 22f, panelMint, InkDark,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-230f, -424f), new Vector2(230f, -360f), () =>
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

            BindBtnLoc(CreatePocketButton(settingsPanel.transform, "BackToPauseBtn", "Kembali", 22f, panelNavy, InkLight,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-230f, 26f), new Vector2(230f, 86f), () =>
                {
                    gsm?.UIState?.OpenPanel(UIPanelType.Pause);
                }), "menu_back");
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
