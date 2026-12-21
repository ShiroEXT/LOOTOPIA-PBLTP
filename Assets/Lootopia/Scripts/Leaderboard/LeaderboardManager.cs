using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Lootopia
{
    /// <summary>
    /// Scene-persistent manager coordinating Player Nickname validation, Final Lumen Balance
    /// run submission (Victory & Game Over), runId deduplication, offline retry queue,
    /// Top 10 Global Leaderboard fetching, and Personal Best reset.
    /// </summary>
    public class LeaderboardManager : MonoBehaviour
    {
        private const string PrefPlayerIdKey = "Lootopia_PlayerId";
        private const string PrefNicknameKey = "Lootopia_PlayerNickname";
        private const string QueueFileName = "lootopia_leaderboard_queue.json";

        public const int MinNicknameLength = 3;
        public const int MaxNicknameLength = 16;
        private const int MaxStoredSubmittedIds = 128;

        private static readonly Regex AllowedNicknameRegex = new Regex("^[A-Za-z0-9 _-]+$", RegexOptions.Compiled);

        public static LeaderboardManager Instance { get; private set; }

        public event Action<LeaderboardFetchResult> OnLeaderboardUpdated;
        public event Action<int> OnPendingQueueChanged;

        private LeaderboardConfig runtimeConfig;
        private ILeaderboardService service;
        private LeaderboardQueueEnvelope queueEnvelope = new LeaderboardQueueEnvelope();
        private bool isFlushingQueue;
        private bool isFetching;

        public string PlayerId { get; private set; }
        public string PlayerNickname { get; private set; }
        public bool HasValidNickname => ValidateNickname(PlayerNickname, out _);
        public bool IsBackendConfigured => service != null && service.IsConfigured;
        public string BackendDisplayName => service != null ? service.BackendDisplayName : "None";
        public int PendingSubmissionCount => queueEnvelope != null && queueEnvelope.pendingSubmissions != null ? queueEnvelope.pendingSubmissions.Count : 0;
        public bool IsFetching => isFetching;
        public LeaderboardFetchResult LastFetchResult { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        public static LeaderboardManager EnsureInstance()
        {
            if (Instance != null) return Instance;
            var existing = FindFirstObjectByType<LeaderboardManager>();
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }
            var go = new GameObject("LeaderboardManager");
            return go.AddComponent<LeaderboardManager>();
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

            LoadIdentity();
            LoadConfig();
            service = new RestLeaderboardService(() => runtimeConfig);
            LoadQueueFromDisk();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void LoadIdentity()
        {
            PlayerId = PlayerPrefs.GetString(PrefPlayerIdKey, string.Empty);
            if (string.IsNullOrWhiteSpace(PlayerId))
            {
                PlayerId = Guid.NewGuid().ToString("N");
                PlayerPrefs.SetString(PrefPlayerIdKey, PlayerId);
                PlayerPrefs.Save();
            }

            PlayerNickname = PlayerPrefs.GetString(PrefNicknameKey, string.Empty).Trim();
        }

        private void LoadConfig()
        {
            var asset = Resources.Load<LeaderboardConfig>(LeaderboardConfig.ResourcesAssetPath);
            if (asset != null)
            {
                runtimeConfig = Instantiate(asset);
            }
            else
            {
                runtimeConfig = ScriptableObject.CreateInstance<LeaderboardConfig>();
            }
        }

        public void SetServiceOverride(ILeaderboardService customService)
        {
            service = customService ?? new RestLeaderboardService(() => runtimeConfig);
        }

        public void SetRuntimeEndpointOverride(string baseUrl)
        {
            if (runtimeConfig == null) LoadConfig();
            runtimeConfig.SetRuntimeEndpointOverride(baseUrl);
            service = new RestLeaderboardService(() => runtimeConfig);
        }

        public static bool ValidateNickname(string rawInput, out string errorLocalizationKey)
        {
            errorLocalizationKey = string.Empty;
            if (string.IsNullOrWhiteSpace(rawInput))
            {
                errorLocalizationKey = "nick_err_empty";
                return false;
            }

            string trimmed = rawInput.Trim();
            if (trimmed.Length < MinNicknameLength)
            {
                errorLocalizationKey = "nick_err_short";
                return false;
            }
            if (trimmed.Length > MaxNicknameLength)
            {
                errorLocalizationKey = "nick_err_long";
                return false;
            }
            if (!AllowedNicknameRegex.IsMatch(trimmed))
            {
                errorLocalizationKey = "nick_err_chars";
                return false;
            }
            return true;
        }

        public bool TrySetNickname(string rawInput, out string errorLocalizationKey)
        {
            if (!ValidateNickname(rawInput, out errorLocalizationKey))
            {
                return false;
            }

            PlayerNickname = Regex.Replace(rawInput.Trim(), "\\s+", " ");
            PlayerPrefs.SetString(PrefNicknameKey, PlayerNickname);
            PlayerPrefs.Save();
            return true;
        }

        public bool HasRunBeenSubmittedOrQueued(string runId)
        {
            if (string.IsNullOrWhiteSpace(runId)) return false;
            if (queueEnvelope.submittedRunIds.Contains(runId)) return true;
            for (int i = 0; i < queueEnvelope.pendingSubmissions.Count; i++)
            {
                if (queueEnvelope.pendingSubmissions[i].runId == runId) return true;
            }
            return false;
        }

        /// <summary>
        /// Submits a completed run (Victory or Game Over) using the authoritative Final Lumen Balance
        /// from WalletSystem. Non-blocking; queues offline on network/backend failure and deduplicates by runId.
        /// </summary>
        public bool SubmitCompletedRun(
            string runId,
            float finalWalletLumen,
            RunOutcomeType outcome,
            int monstersDefeated,
            int dungeonsCleared,
            float combatIncome,
            float realizedTradingPnL,
            float totalLumenSpent,
            Action<LeaderboardSubmitResult> onCompleted = null)
        {
            if (string.IsNullOrWhiteSpace(runId))
            {
                runId = Guid.NewGuid().ToString("N");
            }

            if (HasRunBeenSubmittedOrQueued(runId))
            {
                onCompleted?.Invoke(new LeaderboardSubmitResult
                {
                    Success = false,
                    DuplicateRejected = true,
                    ErrorMessage = "Duplicate runId blocked locally."
                });
                return false;
            }

            string nick = HasValidNickname ? PlayerNickname : "Julian";
            float sanitizedLumen = float.IsNaN(finalWalletLumen) || float.IsInfinity(finalWalletLumen)
                ? 0f
                : Mathf.Max(0f, Mathf.Round(finalWalletLumen * 100f) / 100f);

            var sub = new LeaderboardRunSubmission
            {
                runId = runId,
                playerId = PlayerId,
                nickname = nick,
                finalLumenBalance = sanitizedLumen,
                outcome = outcome == RunOutcomeType.Victory ? "Victory" : "GameOver",
                monstersDefeated = Mathf.Max(0, monstersDefeated),
                dungeonsCleared = Mathf.Clamp(dungeonsCleared, 0, 3),
                combatIncome = Mathf.Max(0f, Mathf.Round(combatIncome * 100f) / 100f),
                realizedTradingPnL = Mathf.Round(realizedTradingPnL * 100f) / 100f,
                totalLumenSpent = Mathf.Max(0f, Mathf.Round(totalLumenSpent * 100f) / 100f),
                submittedAtUtc = DateTime.UtcNow.ToString("O")
            };

            StartCoroutine(SubmitSingleRunRoutine(sub, onCompleted));
            return true;
        }

        private IEnumerator SubmitSingleRunRoutine(LeaderboardRunSubmission sub, Action<LeaderboardSubmitResult> onCompleted)
        {
            LeaderboardSubmitResult result = null;
            if (service != null && service.IsConfigured)
            {
                yield return StartCoroutine(service.SubmitRun(sub, r => result = r));
            }
            else
            {
                result = new LeaderboardSubmitResult
                {
                    Success = false,
                    QueuedOffline = true,
                    ErrorMessage = LootopiaLocalization.Get("lb_err_not_configured")
                };
            }

            if (result != null && result.Success)
            {
                MarkRunSubmitted(sub.runId);
            }
            else if (result != null && result.QueuedOffline)
            {
                EnqueuePendingSubmission(sub);
            }

            onCompleted?.Invoke(result);
        }

        public void RefreshLeaderboard(Action<LeaderboardFetchResult> onComplete = null)
        {
            if (isFetching) return;
            StartCoroutine(RefreshAndFlushRoutine(onComplete));
        }

        private IEnumerator RefreshAndFlushRoutine(Action<LeaderboardFetchResult> onComplete)
        {
            isFetching = true;

            // Attempt to flush offline pending submissions first when backend is configured
            if (service != null && service.IsConfigured && PendingSubmissionCount > 0 && !isFlushingQueue)
            {
                yield return StartCoroutine(FlushPendingQueueRoutine());
            }

            LeaderboardFetchResult fetchResult = null;
            int limit = runtimeConfig != null ? runtimeConfig.MaxTopEntries : 10;
            if (service != null)
            {
                yield return StartCoroutine(service.FetchTopLeaderboard(limit, PlayerId, r => fetchResult = r));
            }
            else
            {
                fetchResult = new LeaderboardFetchResult
                {
                    Success = false,
                    IsBackendConfigured = false,
                    ErrorMessage = LootopiaLocalization.Get("lb_err_not_configured")
                };
            }

            LastFetchResult = fetchResult;
            isFetching = false;
            OnLeaderboardUpdated?.Invoke(fetchResult);
            onComplete?.Invoke(fetchResult);
        }

        public void FlushPendingQueue()
        {
            if (!isFlushingQueue && service != null && service.IsConfigured && PendingSubmissionCount > 0)
            {
                StartCoroutine(FlushPendingQueueRoutine());
            }
        }

        private IEnumerator FlushPendingQueueRoutine()
        {
            if (isFlushingQueue || service == null || !service.IsConfigured) yield break;
            isFlushingQueue = true;

            int idx = 0;
            while (idx < queueEnvelope.pendingSubmissions.Count)
            {
                var item = queueEnvelope.pendingSubmissions[idx];
                LeaderboardSubmitResult res = null;
                yield return StartCoroutine(service.SubmitRun(item, r => res = r));

                if (res != null && (res.Success || res.DuplicateRejected))
                {
                    queueEnvelope.pendingSubmissions.RemoveAt(idx);
                    MarkRunSubmitted(item.runId);
                    SaveQueueToDisk();
                    OnPendingQueueChanged?.Invoke(PendingSubmissionCount);
                }
                else if (res != null && res.QueuedOffline)
                {
                    // Stop retrying remaining items this cycle if connection dropped
                    break;
                }
                else
                {
                    // Permanent validation rejection from server: drop invalid item so queue never deadlocks
                    queueEnvelope.pendingSubmissions.RemoveAt(idx);
                    SaveQueueToDisk();
                    OnPendingQueueChanged?.Invoke(PendingSubmissionCount);
                }
            }

            isFlushingQueue = false;
        }

        public void RequestPersonalReset(Action<LeaderboardResetResult> onComplete)
        {
            StartCoroutine(PersonalResetRoutine(onComplete));
        }

        private IEnumerator PersonalResetRoutine(Action<LeaderboardResetResult> onComplete)
        {
            LeaderboardResetResult res = null;
            if (service != null && service.IsConfigured)
            {
                yield return StartCoroutine(service.ResetPersonalBest(PlayerId, r => res = r));
                if (res != null && res.Success)
                {
                    ClearLocalPendingQueueForCurrentPlayer();
                }
            }
            else
            {
                ClearLocalPendingQueueForCurrentPlayer();
                res = new LeaderboardResetResult
                {
                    Success = false,
                    IsBackendConfigured = false,
                    ErrorMessage = LootopiaLocalization.Get("lb_err_not_configured")
                };
            }

            onComplete?.Invoke(res);
            if (res != null && res.Success)
            {
                RefreshLeaderboard();
            }
        }

        public void ClearLocalPendingQueueForCurrentPlayer()
        {
            queueEnvelope.pendingSubmissions.RemoveAll(s => s == null || s.playerId == PlayerId);
            SaveQueueToDisk();
            OnPendingQueueChanged?.Invoke(PendingSubmissionCount);
        }

        private void EnqueuePendingSubmission(LeaderboardRunSubmission sub)
        {
            if (HasRunBeenSubmittedOrQueued(sub.runId)) return;
            queueEnvelope.pendingSubmissions.Add(sub);
            SaveQueueToDisk();
            OnPendingQueueChanged?.Invoke(PendingSubmissionCount);
        }

        private void MarkRunSubmitted(string runId)
        {
            if (string.IsNullOrWhiteSpace(runId)) return;
            if (!queueEnvelope.submittedRunIds.Contains(runId))
            {
                queueEnvelope.submittedRunIds.Add(runId);
                if (queueEnvelope.submittedRunIds.Count > MaxStoredSubmittedIds)
                {
                    queueEnvelope.submittedRunIds.RemoveAt(0);
                }
                SaveQueueToDisk();
            }
        }

        private string QueueFilePath => Path.Combine(Application.persistentDataPath, QueueFileName);

        private void LoadQueueFromDisk()
        {
            try
            {
                string path = QueueFilePath;
                if (!File.Exists(path))
                {
                    queueEnvelope = new LeaderboardQueueEnvelope();
                    return;
                }
                string json = File.ReadAllText(path);
                var loaded = JsonUtility.FromJson<LeaderboardQueueEnvelope>(json);
                queueEnvelope = loaded ?? new LeaderboardQueueEnvelope();
                if (queueEnvelope.pendingSubmissions == null) queueEnvelope.pendingSubmissions = new List<LeaderboardRunSubmission>();
                if (queueEnvelope.submittedRunIds == null) queueEnvelope.submittedRunIds = new List<string>();
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[LeaderboardManager] Failed loading offline queue: {ex.Message}");
                queueEnvelope = new LeaderboardQueueEnvelope();
            }
        }

        private void SaveQueueToDisk()
        {
            try
            {
                string json = JsonUtility.ToJson(queueEnvelope, true);
                File.WriteAllText(QueueFilePath, json);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[LeaderboardManager] Failed saving offline queue: {ex.Message}");
            }
        }
    }
}
