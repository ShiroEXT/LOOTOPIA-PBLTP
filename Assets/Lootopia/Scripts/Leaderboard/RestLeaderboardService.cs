using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace Lootopia
{
    /// <summary>
    /// UnityWebRequest REST client for the Lootopia Global Leaderboard backend.
    /// Fails safely when no endpoint is configured or when offline, without blocking gameplay.
    /// </summary>
    public class RestLeaderboardService : ILeaderboardService
    {
        private readonly Func<LeaderboardConfig> configProvider;

        public RestLeaderboardService(Func<LeaderboardConfig> configProvider)
        {
            this.configProvider = configProvider;
        }

        private LeaderboardConfig Config => configProvider != null ? configProvider() : null;

        public bool IsConfigured
        {
            get
            {
                var cfg = Config;
                return cfg != null && cfg.HasConfiguredEndpoint;
            }
        }

        public string BackendDisplayName => IsConfigured ? $"REST ({Config.ApiBaseUrl})" : "Unconfigured REST Backend";

        public IEnumerator FetchTopLeaderboard(int maxEntries, string currentPlayerId, Action<LeaderboardFetchResult> onComplete)
        {
            var cfg = Config;
            if (cfg == null || !cfg.HasConfiguredEndpoint)
            {
                onComplete?.Invoke(new LeaderboardFetchResult
                {
                    Success = false,
                    IsBackendConfigured = false,
                    IsOffline = false,
                    ErrorMessage = LootopiaLocalization.Get("lb_err_not_configured")
                });
                yield break;
            }

            if (Application.internetReachability == NetworkReachability.NotReachable)
            {
                onComplete?.Invoke(new LeaderboardFetchResult
                {
                    Success = false,
                    IsBackendConfigured = true,
                    IsOffline = true,
                    ErrorMessage = LootopiaLocalization.Get("lb_err_offline")
                });
                yield break;
            }

            int clampedLimit = Mathf.Clamp(maxEntries, 1, 10);
            string encodedPid = UnityWebRequest.EscapeURL(currentPlayerId ?? string.Empty);
            string url = $"{cfg.ApiBaseUrl}/api/v1/leaderboard?limit={clampedLimit}&playerId={encodedPid}";

            using (var req = UnityWebRequest.Get(url))
            {
                req.timeout = cfg.RequestTimeoutSeconds;
                req.SetRequestHeader("Accept", "application/json");
                req.SetRequestHeader("X-Lootopia-Client", cfg.PublicClientId);

                yield return req.SendWebRequest();

                if (req.result != UnityWebRequest.Result.Success)
                {
                    bool netErr = req.result == UnityWebRequest.Result.ConnectionError;
                    onComplete?.Invoke(new LeaderboardFetchResult
                    {
                        Success = false,
                        IsBackendConfigured = true,
                        IsOffline = netErr,
                        ErrorMessage = netErr
                            ? LootopiaLocalization.Get("lb_err_offline")
                            : LootopiaLocalization.Format("lb_err_server", req.responseCode)
                    });
                    yield break;
                }

                try
                {
                    string body = req.downloadHandler != null ? req.downloadHandler.text : string.Empty;
                    var dto = JsonUtility.FromJson<LeaderboardFetchResponseDto>(body);
                    var list = new List<LeaderboardEntry>();
                    if (dto != null && dto.topEntries != null)
                    {
                        for (int i = 0; i < dto.topEntries.Length && i < clampedLimit; i++)
                        {
                            if (dto.topEntries[i] != null) list.Add(dto.topEntries[i]);
                        }
                    }

                    // Ensure deterministic descending Final Lumen Balance ordering
                    list.Sort((a, b) => b.finalLumenBalance.CompareTo(a.finalLumenBalance));
                    for (int i = 0; i < list.Count; i++)
                    {
                        if (list[i].rank <= 0) list[i].rank = i + 1;
                    }

                    LeaderboardEntry playerEntry = dto != null && dto.currentPlayerEntry != null && !string.IsNullOrEmpty(dto.currentPlayerEntry.playerId)
                        ? dto.currentPlayerEntry
                        : null;

                    onComplete?.Invoke(new LeaderboardFetchResult
                    {
                        Success = true,
                        IsBackendConfigured = true,
                        IsOffline = false,
                        TopEntries = list,
                        CurrentPlayerEntry = playerEntry,
                        TotalPlayers = dto != null ? dto.totalPlayers : list.Count
                    });
                }
                catch (Exception ex)
                {
                    onComplete?.Invoke(new LeaderboardFetchResult
                    {
                        Success = false,
                        IsBackendConfigured = true,
                        IsOffline = false,
                        ErrorMessage = $"Invalid leaderboard response: {ex.Message}"
                    });
                }
            }
        }

        public IEnumerator SubmitRun(LeaderboardRunSubmission submission, Action<LeaderboardSubmitResult> onComplete)
        {
            var cfg = Config;
            if (cfg == null || !cfg.HasConfiguredEndpoint)
            {
                onComplete?.Invoke(new LeaderboardSubmitResult
                {
                    Success = false,
                    QueuedOffline = true,
                    ErrorMessage = LootopiaLocalization.Get("lb_err_not_configured")
                });
                yield break;
            }

            if (Application.internetReachability == NetworkReachability.NotReachable)
            {
                onComplete?.Invoke(new LeaderboardSubmitResult
                {
                    Success = false,
                    QueuedOffline = true,
                    ErrorMessage = LootopiaLocalization.Get("lb_err_offline")
                });
                yield break;
            }

            string url = $"{cfg.ApiBaseUrl}/api/v1/leaderboard/submit";
            string payload = JsonUtility.ToJson(submission);
            byte[] bodyRaw = Encoding.UTF8.GetBytes(payload);

            using (var req = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST))
            {
                req.uploadHandler = new UploadHandlerRaw(bodyRaw);
                req.downloadHandler = new DownloadHandlerBuffer();
                req.timeout = cfg.RequestTimeoutSeconds;
                req.SetRequestHeader("Content-Type", "application/json");
                req.SetRequestHeader("Accept", "application/json");
                req.SetRequestHeader("X-Lootopia-Client", cfg.PublicClientId);

                yield return req.SendWebRequest();

                if (req.responseCode == 409)
                {
                    onComplete?.Invoke(new LeaderboardSubmitResult
                    {
                        Success = true,
                        DuplicateRejected = true,
                        ErrorMessage = "Run already submitted."
                    });
                    yield break;
                }

                if (req.result != UnityWebRequest.Result.Success)
                {
                    bool transient = req.result == UnityWebRequest.Result.ConnectionError || req.responseCode >= 500 || req.responseCode == 429;
                    onComplete?.Invoke(new LeaderboardSubmitResult
                    {
                        Success = false,
                        QueuedOffline = transient,
                        ErrorMessage = req.error
                    });
                    yield break;
                }

                try
                {
                    var dto = JsonUtility.FromJson<LeaderboardSubmitResponseDto>(req.downloadHandler.text);
                    onComplete?.Invoke(new LeaderboardSubmitResult
                    {
                        Success = dto != null && (dto.accepted || dto.duplicate),
                        DuplicateRejected = dto != null && dto.duplicate,
                        UpdatedRank = dto != null ? dto.rank : 0,
                        ErrorMessage = dto != null ? dto.message : string.Empty
                    });
                }
                catch (Exception ex)
                {
                    onComplete?.Invoke(new LeaderboardSubmitResult
                    {
                        Success = false,
                        QueuedOffline = false,
                        ErrorMessage = ex.Message
                    });
                }
            }
        }

        public IEnumerator ResetPersonalBest(string playerId, Action<LeaderboardResetResult> onComplete)
        {
            var cfg = Config;
            if (cfg == null || !cfg.HasConfiguredEndpoint)
            {
                onComplete?.Invoke(new LeaderboardResetResult
                {
                    Success = false,
                    IsBackendConfigured = false,
                    ErrorMessage = LootopiaLocalization.Get("lb_err_not_configured")
                });
                yield break;
            }

            if (Application.internetReachability == NetworkReachability.NotReachable)
            {
                onComplete?.Invoke(new LeaderboardResetResult
                {
                    Success = false,
                    IsBackendConfigured = true,
                    ErrorMessage = LootopiaLocalization.Get("lb_err_offline")
                });
                yield break;
            }

            string encodedPid = UnityWebRequest.EscapeURL(playerId ?? string.Empty);
            string url = $"{cfg.ApiBaseUrl}/api/v1/leaderboard/player/{encodedPid}";

            using (var req = UnityWebRequest.Delete(url))
            {
                req.downloadHandler = new DownloadHandlerBuffer();
                req.timeout = cfg.RequestTimeoutSeconds;
                req.SetRequestHeader("Accept", "application/json");
                req.SetRequestHeader("X-Lootopia-Client", cfg.PublicClientId);

                yield return req.SendWebRequest();

                if (req.result != UnityWebRequest.Result.Success)
                {
                    onComplete?.Invoke(new LeaderboardResetResult
                    {
                        Success = false,
                        IsBackendConfigured = true,
                        ErrorMessage = LootopiaLocalization.Format("lb_err_server", req.responseCode)
                    });
                    yield break;
                }

                onComplete?.Invoke(new LeaderboardResetResult
                {
                    Success = true,
                    IsBackendConfigured = true,
                    ErrorMessage = string.Empty
                });
            }
        }
    }
}
