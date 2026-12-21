using UnityEngine;

namespace Lootopia
{
    /// <summary>
    /// Client-safe configuration for the Global Leaderboard backend.
    /// IMPORTANT: Never place admin credentials, service-role keys, or global reset secrets in this asset.
    /// Leave apiBaseUrl empty until a real backend deployment URL is configured.
    /// </summary>
    [CreateAssetMenu(fileName = "LeaderboardConfig", menuName = "Lootopia/Leaderboard Config")]
    public class LeaderboardConfig : ScriptableObject
    {
        public const string ResourcesAssetPath = "LeaderboardConfig";

        [Header("Backend Endpoint (HTTPS recommended)")]
        [Tooltip("Base URL of your Lootopia Leaderboard backend, e.g. https://leaderboard.yourdomain.com. Leave empty if not yet deployed.")]
        [SerializeField] private string apiBaseUrl = "";

        [Tooltip("Optional non-secret public client identifier sent via X-Lootopia-Client header.")]
        [SerializeField] private string publicClientId = "lootopia-win-pc";

        [Header("Limits & Timeouts")]
        [SerializeField, Range(3, 20)] private int requestTimeoutSeconds = 8;
        [SerializeField, Range(5, 10)] private int maxTopEntries = 10;

        public string ApiBaseUrl => string.IsNullOrWhiteSpace(apiBaseUrl) ? string.Empty : apiBaseUrl.Trim().TrimEnd('/');
        public string PublicClientId => string.IsNullOrWhiteSpace(publicClientId) ? "lootopia-win-pc" : publicClientId.Trim();
        public int RequestTimeoutSeconds => Mathf.Clamp(requestTimeoutSeconds, 3, 20);
        public int MaxTopEntries => Mathf.Clamp(maxTopEntries, 1, 10);
        public bool HasConfiguredEndpoint => !string.IsNullOrEmpty(ApiBaseUrl);

        public void SetRuntimeEndpointOverride(string baseUrl)
        {
            apiBaseUrl = string.IsNullOrWhiteSpace(baseUrl) ? string.Empty : baseUrl.Trim().TrimEnd('/');
        }
    }
}
