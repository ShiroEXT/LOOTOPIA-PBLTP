using System;
using System.Collections;
using UnityEngine;

namespace Lootopia
{
    public class GameStateManager : MonoBehaviour
    {
        public static GameStateManager Instance { get; private set; }

        [SerializeField] private float startingLumen = LootopiaRules.StartingLumen;
        [SerializeField] private int startingLives = LootopiaRules.StartingLives;
        [SerializeField] private float victoryLumenTarget = LootopiaRules.VictoryLumenTarget;
        [SerializeField] private float marketTickInterval = LootopiaRules.AutoMarketTickIntervalSeconds;
        [SerializeField] private float respawnDelaySeconds = 0.65f;
        [SerializeField] private Transform bossSpawnPoint;

        public InventorySystem Inventory { get; private set; }
        public WalletSystem Wallet { get; private set; }
        public CryptoMarketSystem Market { get; private set; }
        public GameUIState UIState { get; private set; }
        public SoundEffectsManager Sfx { get; private set; }

        public GameState CurrentState { get; private set; } = GameState.Playing;
        public int Lives { get; private set; } = LootopiaRules.StartingLives;
        public int MaxLives => Mathf.Max(1, startingLives);
        public float VictoryLumenTarget => Mathf.Max(1f, victoryLumenTarget);
        public float StartingLumen => Mathf.Max(0f, startingLumen);
        public bool IsTransitioningToBoss { get; private set; }
        public bool IsPlayerInBossArena { get; private set; }
        public event Action<bool> OnBossArenaStateChanged;
        private PlayerController2D cachedPlayer;
        private PlayerCombat cachedPlayerCombat;
        public bool BossPhaseActive { get; private set; }
        public bool IsGameplayBlocked => CurrentState != GameState.Playing || IsTransitioningToBoss || (UIState != null && UIState.IsGameplayInputBlocked);
        public bool CanTransact => CurrentState == GameState.Playing && !IsTransitioningToBoss;

        public event Action<GameState> OnGameStateChanged;
        public event Action<int, int> OnLivesChanged;
        public event Action OnProgressionChanged;
        public event Action<float> OnScreenFadeRequested;
        public event Action<string, string, bool> OnBossIntroBannerChanged;

        private float marketTimer;
        private int monstersDefeatedCount;
        private int zone1Kills;
        private int zone2Kills;
        private int bossKills;
        private float combatLumenEarned;
        private float dungeonRewardLumenEarned;
        private float totalLumenSpent;
        private int weaponTier;
        private int healthPotions;
        // Legacy PlayerPrefs keys cleaned up so old runs can never leak into a new run
        private const string PrefBossArenaUnlocked = "Lootopia_BossArenaUnlocked";
        private const string PrefBossSpawned = "Lootopia_BossSpawned";
        private const string PrefBossFightActive = "Lootopia_BossFightActive";
        private const string PrefBossDefeated = "Lootopia_BossDefeated";
        private const string PrefDragonBloodAwarded = "Lootopia_DragonBloodAwarded";
        private const string PrefBossEv6Triggered = "Lootopia_BossEv6Triggered";

        // Run-scoped state (strictly reset every new run; never persisted across runs)
        private bool hasDragonsealKey;
        private bool bossSealUnlocked;
        private bool bossHasSpawned;
        private bool bossFightActive;
        private bool bossPermanentlyDefeated;
        private bool dragonBloodAwarded;
        private bool bossEv6Triggered;
        private bool bossRewardClaimed;
        private bool dungeon1EventTriggered;
        private bool dungeon2EventTriggered;
        private bool notifiedBossSealReady;
        private bool victoryTriggered;
        private bool runSubmittedToLeaderboard;
        private bool warnedMissingVictoryObjectives;

        public string CurrentRunId { get; private set; }
        private float lastSellUnscaledTime = -10f;
        private float lastSinkUnscaledTime = -10f;
        private Coroutine respawnCoroutine;
        private Coroutine bossTransitionCoroutine;

        public int WeaponTier => weaponTier;
        public int MaxWeaponTier => LootopiaRules.MaxWeaponUpgradeTier;
        public int CurrentWeaponDamage => LootopiaRules.BaseBasicAttackDamage +
            LootopiaRules.WeaponUpgradeBonusDamage[Mathf.Clamp(weaponTier, 0, LootopiaRules.MaxWeaponUpgradeTier)];
        public float NextWeaponUpgradeCost => weaponTier < LootopiaRules.MaxWeaponUpgradeTier
            ? LootopiaRules.WeaponUpgradeCosts[weaponTier]
            : 0f;
        public int NextWeaponDamage => weaponTier < LootopiaRules.MaxWeaponUpgradeTier
            ? LootopiaRules.BaseBasicAttackDamage + LootopiaRules.WeaponUpgradeBonusDamage[weaponTier + 1]
            : CurrentWeaponDamage;
        public int HealthPotions => healthPotions;
        public bool BossSealUnlocked => bossSealUnlocked;
        public bool BossRewardClaimed => bossRewardClaimed;
        public float TotalLumenSpent => totalLumenSpent;
        public bool CanEnterBossPhase => Dungeon1Cleared && Dungeon2Cleared && bossSealUnlocked && !BossPhaseActive && !FinalBossDefeated && !IsTransitioningToBoss;
        public Transform BossSpawnPoint => bossSpawnPoint;

        public int MonstersDefeatedCount => monstersDefeatedCount;
        public int Zone1Kills => zone1Kills;
        public int Zone2Kills => zone2Kills;
        public int BossKills => bossKills;
        public bool Dungeon1Cleared => zone1Kills >= LootopiaRules.Dungeon1KillsRequired;
        public bool Dungeon2Cleared => zone2Kills >= LootopiaRules.Dungeon2KillsRequired;
        public bool FinalBossDefeated => bossKills >= LootopiaRules.FinalBossKillsRequired;
        public bool AllDungeonsCleared => Dungeon1Cleared && Dungeon2Cleared && FinalBossDefeated;
        public int CompletedMilestonesCount => (Dungeon1Cleared ? 1 : 0) + (Dungeon2Cleared ? 1 : 0) + (FinalBossDefeated ? 1 : 0);
        public int TotalMilestonesCount => 3;
        public float CombatLumenEarned => combatLumenEarned;
        public float DungeonRewardLumenEarned => dungeonRewardLumenEarned;
        public float TotalCombatIncome => combatLumenEarned + dungeonRewardLumenEarned;
        public float TradingRealizedPnL => Market != null ? Market.GetTotalRealizedPnL() : 0f;
        public float CombatIncomeSharePercent
        {
            get
            {
                float combat = TotalCombatIncome;
                float positiveTrade = Mathf.Max(0f, TradingRealizedPnL);
                float total = combat + positiveTrade;
                return total > 0.001f ? (combat / total) * 100f : 100f;
            }
        }
        public bool MeetsVictoryConditions =>
            Wallet != null &&
            Wallet.LumenBalance + 0.0001f >= VictoryLumenTarget &&
            AllDungeonsCleared;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            Time.timeScale = 1f;

            CurrentState = GameState.Playing;
            Lives = MaxLives;
            victoryTriggered = false;
            runSubmittedToLeaderboard = false;
            CurrentRunId = Guid.NewGuid().ToString("N");

            Inventory = new InventorySystem();
            Wallet = new WalletSystem(StartingLumen);
            Market = new CryptoMarketSystem(Wallet);
            UIState = new GameUIState();

            Wallet.OnBalanceChanged += HandleWalletBalanceChanged;

            ClearLegacyBossPlayerPrefs();
            ResetRunBossState(syncEntities: false);

            Sfx = GetComponent<SoundEffectsManager>();
            if (Sfx == null)
            {
                Sfx = gameObject.AddComponent<SoundEffectsManager>();
            }
        }

        private void OnDestroy()
        {
            if (Wallet != null)
            {
                Wallet.OnBalanceChanged -= HandleWalletBalanceChanged;
            }
            if (Instance == this)
            {
                Instance = null;
                Time.timeScale = 1f;
            }
        }

        private void Update()
        {
            if (CurrentState != GameState.Playing) return;
            UpdatePlayerArenaZone();
            if (UIState != null && UIState.IsPaused) return;
            marketTimer += Time.deltaTime;
            if (marketTimer >= marketTickInterval)
            {
                marketTimer = 0f;
                Market?.TriggerMarketTick(false);
            }
        }

        public BossState CurrentBossState
        {
            get
            {
                if (bossPermanentlyDefeated) return BossState.Defeated;
                if (!bossSealUnlocked) return BossState.Locked;
                if (bossFightActive || bossHasSpawned) return BossState.Active;
                return BossState.Unlocked;
            }
        }

        public bool HasDragonsealKey => hasDragonsealKey;
        public bool BossArenaUnlocked => bossSealUnlocked;
        public bool BossHasSpawned => bossHasSpawned;
        public bool BossFightActive => bossFightActive;
        public bool BossPermanentlyDefeated => bossPermanentlyDefeated;
        public bool DragonBloodAwarded => dragonBloodAwarded;
        public bool BossEv6Triggered => bossEv6Triggered;

        private static void ClearLegacyBossPlayerPrefs()
        {
            bool changed = false;
            string[] legacyKeys =
            {
                PrefBossArenaUnlocked, PrefBossSpawned, PrefBossFightActive,
                PrefBossDefeated, PrefDragonBloodAwarded, PrefBossEv6Triggered
            };
            for (int i = 0; i < legacyKeys.Length; i++)
            {
                if (PlayerPrefs.HasKey(legacyKeys[i]))
                {
                    PlayerPrefs.DeleteKey(legacyKeys[i]);
                    changed = true;
                }
            }
            if (changed) PlayerPrefs.Save();
        }

        public void ResetRunBossState(bool syncEntities = true)
        {
            hasDragonsealKey = false;
            bossSealUnlocked = false;
            bossHasSpawned = false;
            bossFightActive = false;
            bossPermanentlyDefeated = false;
            dragonBloodAwarded = false;
            bossEv6Triggered = false;
            bossRewardClaimed = false;
            BossPhaseActive = false;
            IsPlayerInBossArena = false;
            if (syncEntities)
            {
                SyncBossEntitiesToState();
                OnProgressionChanged?.Invoke();
            }
        }

        public void MarkDragonBloodAwarded()
        {
            if (dragonBloodAwarded) return;
            dragonBloodAwarded = true;
        }

        public void SyncBossEntitiesToState()
        {
            var enemies = FindObjectsByType<EnemyController2D>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < enemies.Length; i++)
            {
                if (enemies[i] != null && enemies[i].IsBoss)
                {
                    enemies[i].ApplyPersistedBossState(CurrentBossState, IsPlayerInBossArena);
                }
            }
        }

        public void UpdatePlayerArenaZone()
        {
            if (cachedPlayer == null) cachedPlayer = FindFirstObjectByType<PlayerController2D>();
            if (cachedPlayer == null) return;
            float px = cachedPlayer.transform.position.x;

            // Hard safety guard: never allow entry into Boss Arena without unlocking via Dragonseal Key
            if (!bossSealUnlocked && px >= LootopiaRules.BossArenaMinX - 0.5f)
            {
                Vector3 clamped = new Vector3(LootopiaRules.BossArenaMinX - 1.3f, cachedPlayer.transform.position.y, cachedPlayer.transform.position.z);
                cachedPlayer.TeleportTo(clamped, false);
                px = clamped.x;
            }

            bool nextInBoss = bossSealUnlocked && (IsPlayerInBossArena
                ? px >= LootopiaRules.BossArenaExitX
                : px >= LootopiaRules.BossArenaMinX);

            if (nextInBoss == IsPlayerInBossArena) return;
            IsPlayerInBossArena = nextInBoss;

            if (IsPlayerInBossArena)
            {
                if (bossSealUnlocked && !bossPermanentlyDefeated)
                {
                    bossHasSpawned = true;
                    bossFightActive = true;
                    BossPhaseActive = true;
                    ActivateOneTimeBossEncounter();
                    LootopiaBgmManager.EnsureInstance().PlayTrack(BgmTrack.BossArena);
                }
            }
            else
            {
                // Safely cancel any active Parry/QTE when Julian exits Boss Arena into Monster Arena
                if (cachedPlayerCombat == null) cachedPlayerCombat = cachedPlayer.GetComponent<PlayerCombat>();
                cachedPlayerCombat?.CancelParryOnly();
                LootopiaBgmManager.EnsureInstance().PlayTrack(BgmTrack.Gameplay);
            }
            OnBossArenaStateChanged?.Invoke(IsPlayerInBossArena);
            OnProgressionChanged?.Invoke();
        }

        private void ActivateOneTimeBossEncounter()
        {
            if (bossPermanentlyDefeated) return;
            var enemies = FindObjectsByType<EnemyController2D>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < enemies.Length; i++)
            {
                if (enemies[i] != null && enemies[i].IsBoss)
                {
                    enemies[i].ActivateOneTimeBoss();
                    break;
                }
            }
        }

        private void SetGameState(GameState next)
        {
            if (CurrentState == next) return;
            CurrentState = next;
            OnGameStateChanged?.Invoke(CurrentState);
        }

        private void HandleWalletBalanceChanged(float balance)
        {
            EvaluateVictoryCondition(true);
        }

        public bool EvaluateVictoryCondition(bool notifyIfBlocked = false)
        {
            // Victory ONLY requires Player Wallet >= 2,000 LMN (no Final Key, Boss defeat, or Dragon Blood required).
            if (CurrentState != GameState.Playing || victoryTriggered) return false;
            bool hasEnoughLumen = Wallet != null && Wallet.LumenBalance + 0.0001f >= VictoryLumenTarget;
            if (!hasEnoughLumen) return false;

            TriggerVictory();
            return true;
        }

        private void TriggerVictory()
        {
            if (victoryTriggered || CurrentState == GameState.GameOver) return;
            victoryTriggered = true;
            if (respawnCoroutine != null)
            {
                StopCoroutine(respawnCoroutine);
                respawnCoroutine = null;
            }

            SetGameState(GameState.Victory);
            Sfx?.Play(SfxType.Victory, 0.95f);
            UIState?.OpenPanel(UIPanelType.Victory);
            SubmitRunToLeaderboard(RunOutcomeType.Victory);
        }

        public void HandlePlayerDeath(PlayerHealth playerHealth)
        {
            if (CurrentState != GameState.Playing || victoryTriggered) return;

            Lives = Mathf.Max(0, Lives - 1);
            OnLivesChanged?.Invoke(Lives, MaxLives);

            if (Lives > 0)
            {
                SetGameState(GameState.Respawning);
                if (respawnCoroutine != null) StopCoroutine(respawnCoroutine);
                respawnCoroutine = StartCoroutine(RespawnPlayerRoutine(playerHealth));
            }
            else
            {
                TriggerGameOver();
            }
        }

        private IEnumerator RespawnPlayerRoutine(PlayerHealth playerHealth)
        {
            if (playerHealth != null)
            {
                playerHealth.PlayDeathAnimation(respawnDelaySeconds);
            }

            yield return new WaitForSeconds(respawnDelaySeconds);

            if (CurrentState != GameState.Respawning)
            {
                respawnCoroutine = null;
                yield break;
            }

            if (playerHealth != null)
            {
                playerHealth.RespawnAtCheckpoint(1.6f);
            }

            SetGameState(GameState.Playing);
            UIState?.Notify(LootopiaLocalization.Format("notify_respawn", Lives, MaxLives));
            respawnCoroutine = null;
        }

        private void TriggerGameOver()
        {
            if (victoryTriggered || CurrentState == GameState.GameOver) return;
            if (respawnCoroutine != null)
            {
                StopCoroutine(respawnCoroutine);
                respawnCoroutine = null;
            }

            SetGameState(GameState.GameOver);
            Sfx?.Play(SfxType.GameOver, 0.95f);
            UIState?.OpenPanel(UIPanelType.GameOver);
            SubmitRunToLeaderboard(RunOutcomeType.GameOver);
        }

        private void SubmitRunToLeaderboard(RunOutcomeType outcome)
        {
            if (runSubmittedToLeaderboard) return;
            runSubmittedToLeaderboard = true;
            float finalLumen = Wallet != null ? Wallet.LumenBalance : 0f;
            LeaderboardManager.EnsureInstance().RecordCompletedRun(CurrentRunId, finalLumen, outcome);
        }

        public void RetryGame()
        {
            if (respawnCoroutine != null)
            {
                StopCoroutine(respawnCoroutine);
                respawnCoroutine = null;
            }

            if (bossTransitionCoroutine != null)
            {
                StopCoroutine(bossTransitionCoroutine);
                bossTransitionCoroutine = null;
            }

            Time.timeScale = 1f;
            victoryTriggered = false;
            runSubmittedToLeaderboard = false;
            CurrentRunId = Guid.NewGuid().ToString("N");
            warnedMissingVictoryObjectives = false;
            monstersDefeatedCount = 0;
            zone1Kills = 0;
            zone2Kills = 0;
            bossKills = 0;
            combatLumenEarned = 0f;
            dungeonRewardLumenEarned = 0f;
            totalLumenSpent = 0f;
            weaponTier = 0;
            healthPotions = 0;
            dungeon1EventTriggered = false;
            dungeon2EventTriggered = false;
            notifiedBossSealReady = false;
            IsTransitioningToBoss = false;
            ResetRunBossState(syncEntities: true);
            marketTimer = 0f;
            lastSellUnscaledTime = -10f;
            lastSinkUnscaledTime = -10f;

            // Reset state first so any listeners see clean Playing state
            CurrentState = GameState.Playing;
            Lives = MaxLives;

            // Reset economy & inventory (single source of truth)
            Inventory?.Reset();
            Wallet?.Reset(StartingLumen);
            Market?.Reset();

            // Clear dropped loot pickups & active enemy projectiles left in the world
            var pickups = FindObjectsByType<LootPickup>(FindObjectsSortMode.None);
            for (int i = 0; i < pickups.Length; i++)
            {
                if (pickups[i] != null) Destroy(pickups[i].gameObject);
            }
            var projectiles = FindObjectsByType<EnemyProjectile2D>(FindObjectsSortMode.None);
            for (int i = 0; i < projectiles.Length; i++)
            {
                if (projectiles[i] != null) Destroy(projectiles[i].gameObject);
            }

            // Reset all enemies (Bosses return to dormant state until Boss Phase starts)
            var enemies = FindObjectsByType<EnemyController2D>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < enemies.Length; i++)
            {
                enemies[i]?.ResetToInitialState();
            }

            // Reset camera bounds, fade overlay & Boss intro banner
            FindFirstObjectByType<CameraFollow2D>()?.ResetWorldBounds();
            OnScreenFadeRequested?.Invoke(0f);
            OnBossIntroBannerChanged?.Invoke("", "", false);

            // Reset Julian position, weapon damage, checkpoint & HP
            var playerCtrl = FindFirstObjectByType<PlayerController2D>();
            playerCtrl?.ResetCheckpointToSpawn();
            var playerCombat = FindFirstObjectByType<PlayerCombat>();
            playerCombat?.SetBasicAttackDamage(LootopiaRules.BaseBasicAttackDamage);
            var playerHealth = FindFirstObjectByType<PlayerHealth>();
            playerHealth?.ResetForNewRun();

            UIState?.CloseAll();
            OnLivesChanged?.Invoke(Lives, MaxLives);
            OnProgressionChanged?.Invoke();
            OnGameStateChanged?.Invoke(CurrentState);
            UIState?.Notify(LootopiaLocalization.Get("notify_retry"));
        }

        public void OnMonsterDefeated(EnemyType type)
        {
            OnMonsterDefeated(type, 0f);
        }

        public void OnMonsterDefeated(EnemyType type, float homeX)
        {
            monstersDefeatedCount++;
            bool newlyClearedMilestone = false;

            if (type == EnemyType.Dragon)
            {
                // One-time Dragon Boss: permanently mark Defeated and trigger ev_6 strictly once
                if (bossPermanentlyDefeated) return;
                bossPermanentlyDefeated = true;
                bossFightActive = false;
                BossPhaseActive = false;
                bossKills = Mathf.Max(bossKills + 1, LootopiaRules.FinalBossKillsRequired);
                LootopiaBgmManager.EnsureInstance().PlayTrack(BgmTrack.Gameplay);

                if (!bossRewardClaimed)
                {
                    bossRewardClaimed = true;
                    newlyClearedMilestone = true;
                    float reward = LootopiaRules.BossClearRewardLumen;
                    dungeonRewardLumenEarned += reward;
                    Wallet?.AddLumen(reward, "BOSS REWARD", LootopiaLocalization.Get("tx_boss_clear_desc"));
                    UIState?.Notify(LootopiaLocalization.Format("notify_boss_cleared", reward));
                }
                if (!bossEv6Triggered)
                {
                    bossEv6Triggered = true;
                    Market?.NotifyGameplayEvent("ev_6_head", 0.07f, 0.16f, "ev_6_note", 0f, lstUnchanged: true);
                }
            }
            else if (homeX >= LootopiaRules.Zone1EndX || type == EnemyType.Damin || type == EnemyType.Goblin)
            {
                bool wasD2 = Dungeon2Cleared;
                zone2Kills++;
                if (!wasD2 && Dungeon2Cleared && !dungeon2EventTriggered)
                {
                    dungeon2EventTriggered = true;
                    newlyClearedMilestone = true;
                    float reward = LootopiaRules.Dungeon2ClearRewardLumen;
                    dungeonRewardLumenEarned += reward;
                    Wallet?.AddLumen(reward, "DUNGEON REWARD", LootopiaLocalization.Get("tx_d2_clear_desc"));
                    UIState?.Notify(LootopiaLocalization.Format("notify_d2_cleared", reward));
                    Market?.NotifyGameplayEvent("ev_1_head", 0.04f, 0.18f, "ev_1_note", 0.003f, lstUnchanged: false);
                }
                else if (type == EnemyType.Damin)
                {
                    Market?.NotifyGameplayEvent("ev_damin_head", 0.05f, 0.08f, "ev_damin_note", 0f, lstUnchanged: true);
                }
                else
                {
                    Market?.NotifyHuntEvent();
                }
            }
            else
            {
                bool wasD1 = Dungeon1Cleared;
                zone1Kills++;
                if (!wasD1 && Dungeon1Cleared && !dungeon1EventTriggered)
                {
                    dungeon1EventTriggered = true;
                    newlyClearedMilestone = true;
                    float reward = LootopiaRules.Dungeon1ClearRewardLumen;
                    dungeonRewardLumenEarned += reward;
                    Wallet?.AddLumen(reward, "DUNGEON REWARD", LootopiaLocalization.Get("tx_d1_clear_desc"));
                    UIState?.Notify(LootopiaLocalization.Format("notify_d1_cleared", reward));
                    Market?.NotifyGameplayEvent("ev_0_head", 0.11f, 0.04f, "ev_0_note", 0.005f, lstUnchanged: false);
                }
                else
                {
                    Market?.NotifyHuntEvent();
                }
            }

            OnProgressionChanged?.Invoke();
            if (newlyClearedMilestone)
            {
                EvaluateVictoryCondition(false);
                if (!FinalBossDefeated && Dungeon1Cleared && Dungeon2Cleared && !BossPhaseActive && !IsTransitioningToBoss)
                {
                    if (bossSealUnlocked)
                    {
                        TryStartBossPhaseTransition(out _);
                    }
                    else if (!notifiedBossSealReady)
                    {
                        notifiedBossSealReady = true;
                        UIState?.Notify(LootopiaLocalization.Format("notify_boss_seal_needed", LootopiaRules.BossSealCostLumen));
                    }
                }
            }
        }

        // =========================================================================
        // ECONOMY SINKS (Real Wallet spending with functional gameplay impact)
        // =========================================================================

        public bool TryUpgradeWeapon(out string message)
        {
            message = "";
            if (!CanTransact)
            {
                message = LootopiaLocalization.Get("tx_blocked");
                return false;
            }
            if (Time.unscaledTime - lastSinkUnscaledTime < 0.05f)
            {
                message = LootopiaLocalization.Get("tx_busy");
                return false;
            }
            if (weaponTier >= LootopiaRules.MaxWeaponUpgradeTier)
            {
                message = LootopiaLocalization.Get("sink_weapon_max");
                return false;
            }

            float cost = NextWeaponUpgradeCost;
            if (!Wallet.SpendLumen(cost, "UPGRADE", $"Weapon Tier {weaponTier + 1} ({NextWeaponDamage} DMG)"))
            {
                message = LootopiaLocalization.Format("tx_insufficient_bal", cost);
                return false;
            }

            lastSinkUnscaledTime = Time.unscaledTime;
            totalLumenSpent += cost;
            weaponTier++;
            var combat = FindFirstObjectByType<PlayerCombat>();
            combat?.SetBasicAttackDamage(CurrentWeaponDamage);
            Sfx?.Play(SfxType.CryptoTrade, 0.9f);
            message = LootopiaLocalization.Format("sink_weapon_bought", weaponTier, CurrentWeaponDamage, CurrentWeaponDamage * LootopiaRules.PowerStrikeDamageMultiplier);
            UIState?.Notify(message);
            OnProgressionChanged?.Invoke();
            return true;
        }

        public bool TryBuyHealthPotion(out string message)
        {
            message = "";
            if (!CanTransact)
            {
                message = LootopiaLocalization.Get("tx_blocked");
                return false;
            }
            if (Time.unscaledTime - lastSinkUnscaledTime < 0.05f)
            {
                message = LootopiaLocalization.Get("tx_busy");
                return false;
            }
            if (healthPotions >= LootopiaRules.MaxHealthPotionsHeld)
            {
                message = LootopiaLocalization.Format("sink_potion_full", LootopiaRules.MaxHealthPotionsHeld);
                return false;
            }

            float cost = LootopiaRules.HealthPotionCostLumen;
            if (!Wallet.SpendLumen(cost, "CONSUMABLE", $"Health Potion (+{LootopiaRules.HealthPotionHealAmount} HP)"))
            {
                message = LootopiaLocalization.Format("tx_insufficient_bal", cost);
                return false;
            }

            lastSinkUnscaledTime = Time.unscaledTime;
            totalLumenSpent += cost;
            healthPotions++;
            Sfx?.Play(SfxType.Pickup, 0.9f);
            message = LootopiaLocalization.Format("sink_potion_bought", healthPotions, LootopiaRules.MaxHealthPotionsHeld);
            UIState?.Notify(message);
            OnProgressionChanged?.Invoke();
            return true;
        }

        public bool TryUseHealthPotion(out string message)
        {
            message = "";
            if (CurrentState != GameState.Playing || IsTransitioningToBoss)
            {
                message = LootopiaLocalization.Get("tx_blocked");
                return false;
            }
            if (healthPotions <= 0)
            {
                message = LootopiaLocalization.Get("sink_potion_none");
                return false;
            }
            var ph = FindFirstObjectByType<PlayerHealth>();
            if (ph == null || ph.IsDead)
            {
                message = LootopiaLocalization.Get("tx_blocked");
                return false;
            }
            if (ph.CurrentHp >= ph.MaxHp)
            {
                message = LootopiaLocalization.Get("sink_potion_hp_full");
                return false;
            }

            healthPotions--;
            ph.Heal(LootopiaRules.HealthPotionHealAmount);
            Sfx?.Play(SfxType.Pickup, 1f);
            VfxFactory.SpawnBurst(ph.transform.position + Vector3.up * 0.7f, new Color(0.32f, 0.95f, 0.62f, 1f), 10, 4f);
            message = LootopiaLocalization.Format("sink_potion_used", LootopiaRules.HealthPotionHealAmount, ph.CurrentHp, ph.MaxHp, healthPotions);
            UIState?.Notify(message);
            OnProgressionChanged?.Invoke();
            return true;
        }

        public bool TryBuyDragonsealKey(out string message)
        {
            return TryBuyBossSeal(out message);
        }

        public bool TryBuyBossArenaKey(out string message)
        {
            return TryBuyBossSeal(out message);
        }

        public bool TryBuyBossSeal(out string message)
        {
            message = "";
            if (!CanTransact)
            {
                message = LootopiaLocalization.Get("tx_blocked");
                return false;
            }
            if (Time.unscaledTime - lastSinkUnscaledTime < 0.05f)
            {
                message = LootopiaLocalization.Get("tx_busy");
                return false;
            }
            if (bossSealUnlocked)
            {
                message = LootopiaLocalization.Get("shop_key_already_unlocked");
                return false;
            }
            if (hasDragonsealKey)
            {
                message = LootopiaLocalization.Get("shop_key_owned_msg");
                return false;
            }

            float cost = LootopiaRules.BossSealCostLumen;
            if (!Wallet.SpendLumen(cost, "SHOP BUY", "Dragonseal Key"))
            {
                message = LootopiaLocalization.Format("tx_insufficient_bal", cost);
                UIState?.Notify(message, true);
                return false;
            }

            lastSinkUnscaledTime = Time.unscaledTime;
            totalLumenSpent += cost;
            hasDragonsealKey = true;
            Sfx?.Play(SfxType.CryptoTrade, 1f);
            message = LootopiaLocalization.Get("shop_key_bought");
            UIState?.Notify(message);
            OnProgressionChanged?.Invoke();
            return true;
        }

        public bool TryUnlockBossArenaWithKey(out string message)
        {
            message = "";
            if (CurrentState != GameState.Playing || IsTransitioningToBoss)
            {
                message = LootopiaLocalization.Get("tx_blocked");
                return false;
            }
            if (bossSealUnlocked)
            {
                message = LootopiaLocalization.Get("shop_key_already_unlocked");
                return false;
            }
            if (!hasDragonsealKey)
            {
                message = LootopiaLocalization.Format("boss_gate_need_key", LootopiaRules.BossSealCostLumen);
                UIState?.Notify(message, true);
                return false;
            }

            // Consume Dragonseal Key strictly ONCE only upon successful gate unlock
            hasDragonsealKey = false;
            bossSealUnlocked = true;
            Sfx?.Play(SfxType.CryptoTrade, 1f);
            message = LootopiaLocalization.Get("boss_gate_unlocked");
            UIState?.Notify(message);
            OnProgressionChanged?.Invoke();
            return true;
        }

        // =========================================================================
        // SEAMLESS BOSS PHASE TRANSITION (no scene reload, full state preserved)
        // =========================================================================

        public bool TryStartBossPhaseTransition(out string message)
        {
            message = "";
            if (IsTransitioningToBoss || BossPhaseActive)
            {
                message = LootopiaLocalization.Get("boss_tr_already");
                return false;
            }
            if (FinalBossDefeated)
            {
                message = LootopiaLocalization.Get("boss_tr_defeated");
                return false;
            }
            if (CurrentState != GameState.Playing)
            {
                message = LootopiaLocalization.Get("tx_blocked");
                return false;
            }
            if (!Dungeon1Cleared || !Dungeon2Cleared)
            {
                message = LootopiaLocalization.Format("boss_tr_need_dungeons", CompletedMilestonesCount, 2);
                return false;
            }
            if (!bossSealUnlocked)
            {
                message = LootopiaLocalization.Format("notify_boss_seal_needed", LootopiaRules.BossSealCostLumen);
                return false;
            }

            if (bossTransitionCoroutine != null) StopCoroutine(bossTransitionCoroutine);
            bossTransitionCoroutine = StartCoroutine(BossPhaseTransitionRoutine());
            message = LootopiaLocalization.Get("boss_tr_starting");
            return true;
        }

        private IEnumerator BossPhaseTransitionRoutine()
        {
            // 1. Lock input & combat temporarily
            IsTransitioningToBoss = true;
            UIState?.CloseAll();

            var playerCtrl = FindFirstObjectByType<PlayerController2D>();
            var playerCombat = FindFirstObjectByType<PlayerCombat>();
            var camFollow = FindFirstObjectByType<CameraFollow2D>();
            playerCtrl?.CancelDash(false);
            playerCombat?.CancelActiveSkills(false);

            // Keep all Bosses dormant during fade & intro so zero damage can occur
            var allEnemies = FindObjectsByType<EnemyController2D>(FindObjectsSortMode.None);
            EnemyController2D primaryBoss = null;
            for (int i = 0; i < allEnemies.Length; i++)
            {
                if (allEnemies[i] != null && allEnemies[i].IsBoss && !allEnemies[i].IsDead)
                {
                    allEnemies[i].SetBossDormant(true);
                    if (primaryBoss == null || allEnemies[i].transform.position.x < primaryBoss.transform.position.x)
                    {
                        primaryBoss = allEnemies[i];
                    }
                }
            }

            // 2. Fade-out (unscaled time, smooth cinematic cut without scene reload)
            const float fadeOutSec = 0.45f;
            float t = 0f;
            while (t < fadeOutSec)
            {
                t += Time.unscaledDeltaTime;
                OnScreenFadeRequested?.Invoke(Mathf.Clamp01(t / fadeOutSec));
                yield return null;
            }
            OnScreenFadeRequested?.Invoke(1f);

            // 3. Preserve progression & save checkpoint at Boss Spawn Point (Lumen, Inventory, Upgrades untouched)
            Vector3 targetSpawn = ResolveBossSpawnPosition();
            if (playerCtrl != null)
            {
                playerCtrl.SetCheckpoint(targetSpawn);
                playerCtrl.TeleportTo(targetSpawn, true);
            }

            // 4. Activate Boss Phase configuration & arena camera framing
            BossPhaseActive = true;
            LootopiaBgmManager.EnsureInstance().PlayTrack(BgmTrack.BossArena);
            if (camFollow != null)
            {
                camFollow.SetBossArenaBounds(LootopiaRules.BossArenaMinX, LootopiaRules.BossArenaMaxX);
                Vector3 bossPos = primaryBoss != null ? primaryBoss.transform.position : targetSpawn + new Vector3(7.5f, 0f, 0f);
                camFollow.SnapToBossArena(targetSpawn, bossPos);
            }

            yield return new WaitForSecondsRealtime(0.18f);

            // 5. Fade-in into Boss Arena
            const float fadeInSec = 0.45f;
            t = 0f;
            while (t < fadeInSec)
            {
                t += Time.unscaledDeltaTime;
                OnScreenFadeRequested?.Invoke(1f - Mathf.Clamp01(t / fadeInSec));
                yield return null;
            }
            OnScreenFadeRequested?.Invoke(0f);

            // 6. Boss Intro sequence (Boss still deals zero damage, HP bar hidden until fight begins)
            OnBossIntroBannerChanged?.Invoke(
                LootopiaLocalization.Get("boss_intro_title"),
                LootopiaLocalization.Get("boss_intro_sub"),
                true);
            Sfx?.Play(SfxType.BossRoar, 0.95f, 0.75f);
            if (primaryBoss != null)
            {
                yield return StartCoroutine(primaryBoss.PlayBossIntroPose(1.35f));
            }
            else
            {
                yield return new WaitForSecondsRealtime(1.0f);
            }
            OnBossIntroBannerChanged?.Invoke("", "", false);

            // 7. Begin Boss Battle: activate Boss AI, show Boss HP bar, restore player control
            for (int i = 0; i < allEnemies.Length; i++)
            {
                if (allEnemies[i] != null && allEnemies[i].IsBoss && !allEnemies[i].IsDead)
                {
                    allEnemies[i].SetBossDormant(false);
                }
            }
            IsTransitioningToBoss = false;
            OnProgressionChanged?.Invoke();
            UIState?.Notify(LootopiaLocalization.Get("boss_fight_start"));
            bossTransitionCoroutine = null;
        }

        private Vector3 ResolveBossSpawnPosition()
        {
            if (bossSpawnPoint != null) return bossSpawnPoint.position;
            var go = GameObject.Find("BossSpawnPoint");
            if (go != null)
            {
                bossSpawnPoint = go.transform;
                return go.transform.position;
            }
            return LootopiaRules.DefaultBossSpawnPos;
        }

        public bool SellMaterial(ItemId id, int count, out string message)
        {
            message = "";
            if (!CanTransact)
            {
                message = LootopiaLocalization.Get("tx_blocked");
                return false;
            }
            if (Time.unscaledTime - lastSellUnscaledTime < 0.05f)
            {
                message = LootopiaLocalization.Get("tx_busy");
                return false;
            }
            if (count <= 0)
            {
                message = LootopiaLocalization.Get("tx_invalid_qty");
                return false;
            }

            int owned = Inventory.GetQuantity(id);
            if (owned < count)
            {
                message = LootopiaLocalization.Format("tx_not_enough_mat", owned);
                return false;
            }

            var info = LootopiaCatalog.GetItem(id);
            string itemName = LootopiaCatalog.GetLocalizedItemName(id);
            float revenue = info.BaseSellPrice * count;
            if (!Inventory.RemoveItem(id, count))
            {
                message = LootopiaLocalization.Get("tx_inv_err");
                return false;
            }

            lastSellUnscaledTime = Time.unscaledTime;
            combatLumenEarned += revenue;
            Wallet.AddLumen(revenue, "MERCHANT SELL", $"{count}x {itemName}");
            Sfx?.Play(SfxType.SellCoin);
            message = LootopiaLocalization.Format("tx_sold_mat", count, itemName, revenue);
            UIState?.Notify(message);
            return true;
        }

        public int SellAllMaterials(out float totalEarned)
        {
            totalEarned = 0f;
            if (!CanTransact) return 0;
            if (Time.unscaledTime - lastSellUnscaledTime < 0.05f) return 0;

            int totalSold = 0;
            foreach (var id in LootopiaCatalog.AllItems)
            {
                int qty = Inventory.GetQuantity(id);
                if (qty <= 0) continue;
                var info = LootopiaCatalog.GetItem(id);
                string itemName = LootopiaCatalog.GetLocalizedItemName(id);
                if (Inventory.RemoveItem(id, qty))
                {
                    float revenue = info.BaseSellPrice * qty;
                    combatLumenEarned += revenue;
                    Wallet.AddLumen(revenue, "MERCHANT SELL", $"{qty}x {itemName}");
                    totalEarned += revenue;
                    totalSold += qty;
                }
            }

            if (totalSold > 0)
            {
                lastSellUnscaledTime = Time.unscaledTime;
                Sfx?.Play(SfxType.SellCoin);
                UIState?.Notify(LootopiaLocalization.Format("tx_sold_all_mat", totalEarned));
            }
            return totalSold;
        }
    }
}
