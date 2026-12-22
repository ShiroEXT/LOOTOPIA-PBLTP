using System;
using System.Collections.Generic;

namespace Lootopia
{
    public enum RunOutcomeType
    {
        GameOver = 0,
        Victory = 1
    }

    /// <summary>
    /// Persistent local record for one completed Lootopia run.
    /// Rank is intentionally NOT stored here — it is computed dynamically from sorting
    /// (Final Lumen descending, AchievedAtTicks ascending as deterministic tie-breaker).
    /// </summary>
    [Serializable]
    public class OfflineLeaderboardRecord
    {
        public string runId;
        public string nickname;
        public float finalLumen;
        public long achievedAtTicks;
        public string achievedAtUtc;
        public string outcome;
    }

    /// <summary>
    /// Versioned JSON container persisted in Application.persistentDataPath.
    /// Supports schema evolution without discarding older local entries.
    /// </summary>
    [Serializable]
    public class OfflineLeaderboardStore
    {
        public int schemaVersion = 1;
        public List<OfflineLeaderboardRecord> entries = new List<OfflineLeaderboardRecord>();
        public List<string> recordedRunIds = new List<string>();
    }

    /// <summary>
    /// Read-only view row rendered in the Main Menu Offline Leaderboard table.
    /// Rank is strictly the 1..10 positional order after sorting (no tier/league ranks).
    /// </summary>
    public readonly struct RankedLeaderboardRow
    {
        public readonly int Rank;
        public readonly string Nickname;
        public readonly float FinalLumen;
        public readonly string RunId;
        public readonly long AchievedAtTicks;

        public RankedLeaderboardRow(int rank, string nickname, float finalLumen, string runId, long achievedAtTicks)
        {
            Rank = rank;
            Nickname = nickname;
            FinalLumen = finalLumen;
            RunId = runId;
            AchievedAtTicks = achievedAtTicks;
        }
    }
}
