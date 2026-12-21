using System;
using System.Collections;

namespace Lootopia
{
    /// <summary>
    /// Backend-agnostic abstraction for Global Leaderboard operations.
    /// Global Reset is intentionally excluded from client interfaces and must only be executed
    /// via authenticated server-side administration.
    /// </summary>
    public interface ILeaderboardService
    {
        bool IsConfigured { get; }
        string BackendDisplayName { get; }

        IEnumerator FetchTopLeaderboard(int maxEntries, string currentPlayerId, Action<LeaderboardFetchResult> onComplete);
        IEnumerator SubmitRun(LeaderboardRunSubmission submission, Action<LeaderboardSubmitResult> onComplete);
        IEnumerator ResetPersonalBest(string playerId, Action<LeaderboardResetResult> onComplete);
    }
}
