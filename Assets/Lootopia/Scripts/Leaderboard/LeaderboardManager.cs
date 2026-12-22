using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Lootopia
{
    /// <summary>
    /// 100% offline, device-local leaderboard & nickname manager for Lootopia.
    /// Persists top 10 completed runs (Victory & Game Over) to Application.persistentDataPath
    /// using Final Lumen Balance from WalletSystem as the sole score, with runId deduplication,
    /// timestamp tie-breaking, corrupt-file recovery, and safe Reset Leaderboard support.
    /// </summary>
    public class LeaderboardManager : MonoBehaviour
    {
        private const string PrefNicknameKey = "Lootopia_PlayerNickname";
        private const string StoreFileName = "lootopia_offline_leaderboard.json";
        private const int CurrentSchemaVersion = 1;
        public const int MaxEntries = 10;
        public const int MinNicknameLength = 3;
        public const int MaxNicknameLength = 16;
        private const int MaxStoredRunIds = 256;

        private static readonly Regex AllowedNicknameRegex = new Regex("^[A-Za-z0-9 _-]+$", RegexOptions.Compiled);

        public static LeaderboardManager Instance { get; private set; }

        public event Action OnLeaderboardChanged;

        private OfflineLeaderboardStore store = new OfflineLeaderboardStore();
        private readonly List<RankedLeaderboardRow> rankedView = new List<RankedLeaderboardRow>(MaxEntries);

        public string PlayerNickname { get; private set; }
        public bool HasValidNickname => ValidateNickname(PlayerNickname, out _);
        public IReadOnlyList<RankedLeaderboardRow> Entries => rankedView;
        public int EntryCount => rankedView.Count;
        public string StorageFilePath => Path.Combine(Application.persistentDataPath, StoreFileName);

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

            PlayerNickname = PlayerPrefs.GetString(PrefNicknameKey, string.Empty).Trim();
            ReloadFromDisk();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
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

        public bool HasRunBeenRecorded(string runId)
        {
            if (string.IsNullOrWhiteSpace(runId) || store == null) return false;
            if (store.recordedRunIds != null && store.recordedRunIds.Contains(runId)) return true;
            if (store.entries != null)
            {
                for (int i = 0; i < store.entries.Count; i++)
                {
                    if (store.entries[i] != null && store.entries[i].runId == runId) return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Records a completed run (Victory or Game Over) into the local Offline Leaderboard.
        /// Uses the authoritative Final Lumen Balance from WalletSystem, deduplicates by runId,
        /// sorts by Final Lumen descending (tie-breaker: earlier achievement timestamp),
        /// retains at most Top 10 entries, and writes immediately to disk.
        /// </summary>
        public bool RecordCompletedRun(string runId, float finalWalletLumen, RunOutcomeType outcome, long? achievedAtTicksOverride = null)
        {
            if (string.IsNullOrWhiteSpace(runId))
            {
                runId = Guid.NewGuid().ToString("N");
            }

            if (HasRunBeenRecorded(runId))
            {
                return false;
            }

            string nick = HasValidNickname ? PlayerNickname : "Julian";
            float sanitizedLumen = float.IsNaN(finalWalletLumen) || float.IsInfinity(finalWalletLumen)
                ? 0f
                : Mathf.Max(0f, Mathf.Round(finalWalletLumen * 100f) / 100f);

            DateTime nowUtc = achievedAtTicksOverride.HasValue
                ? new DateTime(achievedAtTicksOverride.Value, DateTimeKind.Utc)
                : DateTime.UtcNow;

            var record = new OfflineLeaderboardRecord
            {
                runId = runId,
                nickname = nick,
                finalLumen = sanitizedLumen,
                achievedAtTicks = nowUtc.Ticks,
                achievedAtUtc = nowUtc.ToString("O"),
                outcome = outcome == RunOutcomeType.Victory ? "Victory" : "GameOver"
            };

            if (store == null) store = new OfflineLeaderboardStore();
            if (store.entries == null) store.entries = new List<OfflineLeaderboardRecord>();
            if (store.recordedRunIds == null) store.recordedRunIds = new List<string>();

            store.entries.Add(record);
            store.recordedRunIds.Add(runId);
            if (store.recordedRunIds.Count > MaxStoredRunIds)
            {
                store.recordedRunIds.RemoveRange(0, store.recordedRunIds.Count - MaxStoredRunIds);
            }

            SortAndTrimEntries();
            SaveToDisk();
            RebuildRankedView();
            OnLeaderboardChanged?.Invoke();
            return true;
        }

        /// <summary>
        /// Clears ONLY local offline leaderboard entries.
        /// Never modifies gameplay save data, settings, nickname, audio, or controller preferences.
        /// </summary>
        public void ResetLeaderboard()
        {
            store = new OfflineLeaderboardStore
            {
                schemaVersion = CurrentSchemaVersion,
                entries = new List<OfflineLeaderboardRecord>(),
                recordedRunIds = new List<string>()
            };
            SaveToDisk();
            RebuildRankedView();
            OnLeaderboardChanged?.Invoke();
        }

        /// <summary>
        /// Reloads the latest persisted leaderboard from Application.persistentDataPath.
        /// Gracefully recovers if the file is missing or corrupted without throwing.
        /// </summary>
        public void ReloadFromDisk()
        {
            string path = StorageFilePath;
            try
            {
                if (!File.Exists(path))
                {
                    store = new OfflineLeaderboardStore { schemaVersion = CurrentSchemaVersion };
                    RebuildRankedView();
                    OnLeaderboardChanged?.Invoke();
                    return;
                }

                string json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json))
                {
                    store = new OfflineLeaderboardStore { schemaVersion = CurrentSchemaVersion };
                    RebuildRankedView();
                    OnLeaderboardChanged?.Invoke();
                    return;
                }

                var loaded = JsonUtility.FromJson<OfflineLeaderboardStore>(json);
                if (loaded == null)
                {
                    Debug.LogWarning("[LeaderboardManager] Corrupt leaderboard file detected; recovering with empty leaderboard.");
                    store = new OfflineLeaderboardStore { schemaVersion = CurrentSchemaVersion };
                }
                else
                {
                    store = loaded;
                    if (store.schemaVersion <= 0) store.schemaVersion = CurrentSchemaVersion;
                    if (store.entries == null) store.entries = new List<OfflineLeaderboardRecord>();
                    if (store.recordedRunIds == null) store.recordedRunIds = new List<string>();

                    // Sanitize loaded records for backward compatibility & corrupted field resilience
                    store.entries.RemoveAll(e => e == null || string.IsNullOrWhiteSpace(e.nickname) || float.IsNaN(e.finalLumen) || float.IsInfinity(e.finalLumen));
                    for (int i = 0; i < store.entries.Count; i++)
                    {
                        var e = store.entries[i];
                        e.nickname = e.nickname.Trim();
                        e.finalLumen = Mathf.Max(0f, Mathf.Round(e.finalLumen * 100f) / 100f);
                        if (e.achievedAtTicks <= 0 && DateTime.TryParse(e.achievedAtUtc, out DateTime parsed))
                        {
                            e.achievedAtTicks = parsed.ToUniversalTime().Ticks;
                        }
                        if (!string.IsNullOrEmpty(e.runId) && !store.recordedRunIds.Contains(e.runId))
                        {
                            store.recordedRunIds.Add(e.runId);
                        }
                    }
                    SortAndTrimEntries();
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[LeaderboardManager] Failed reading local leaderboard ({ex.Message}); recovering cleanly.");
                store = new OfflineLeaderboardStore { schemaVersion = CurrentSchemaVersion };
            }

            RebuildRankedView();
            OnLeaderboardChanged?.Invoke();
        }

        private void SortAndTrimEntries()
        {
            if (store == null || store.entries == null) return;
            store.entries.Sort((a, b) =>
            {
                int scoreCmp = b.finalLumen.CompareTo(a.finalLumen);
                if (scoreCmp != 0) return scoreCmp;
                // Deterministic tie-breaker: earlier achievement time wins
                return a.achievedAtTicks.CompareTo(b.achievedAtTicks);
            });

            if (store.entries.Count > MaxEntries)
            {
                store.entries.RemoveRange(MaxEntries, store.entries.Count - MaxEntries);
            }
        }

        private void RebuildRankedView()
        {
            rankedView.Clear();
            if (store == null || store.entries == null) return;

            int count = Mathf.Min(MaxEntries, store.entries.Count);
            for (int i = 0; i < count; i++)
            {
                var rec = store.entries[i];
                if (rec == null) continue;
                rankedView.Add(new RankedLeaderboardRow(
                    i + 1,
                    rec.nickname,
                    rec.finalLumen,
                    rec.runId,
                    rec.achievedAtTicks));
            }
        }

        private void SaveToDisk()
        {
            string path = StorageFilePath;
            try
            {
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                store.schemaVersion = CurrentSchemaVersion;
                string json = JsonUtility.ToJson(store, true);
                string tempPath = path + ".tmp";
                File.WriteAllText(tempPath, json);
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
                File.Move(tempPath, path);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[LeaderboardManager] Failed saving local leaderboard: {ex.Message}");
            }
        }
    }
}
