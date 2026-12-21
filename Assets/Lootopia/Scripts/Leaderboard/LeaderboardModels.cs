using System;
using System.Collections.Generic;

namespace Lootopia
{
    public enum RunOutcomeType
    {
        GameOver = 0,
        Victory = 1
    }

    [Serializable]
    public class LeaderboardEntry
    {
        public int rank;
        public string playerId;
        public string nickname;
        public float finalLumenBalance;
        public string outcome;
        public string updatedAtUtc;
    }

    [Serializable]
    public class LeaderboardRunSubmission
    {
        public string runId;
        public string playerId;
        public string nickname;
        public float finalLumenBalance;
        public string outcome;
        public int monstersDefeated;
        public int dungeonsCleared;
        public float combatIncome;
        public float realizedTradingPnL;
        public float totalLumenSpent;
        public string submittedAtUtc;
    }

    [Serializable]
    public class LeaderboardFetchResponseDto
    {
        public LeaderboardEntry[] topEntries;
        public LeaderboardEntry currentPlayerEntry;
        public int totalPlayers;
        public string serverTimeUtc;
    }

    [Serializable]
    public class LeaderboardSubmitResponseDto
    {
        public bool accepted;
        public bool duplicate;
        public int rank;
        public float bestLumenBalance;
        public string message;
    }

    [Serializable]
    public class LeaderboardResetResponseDto
    {
        public bool reset;
        public string message;
    }

    [Serializable]
    public class LeaderboardQueueEnvelope
    {
        public List<LeaderboardRunSubmission> pendingSubmissions = new List<LeaderboardRunSubmission>();
        public List<string> submittedRunIds = new List<string>();
    }

    public class LeaderboardFetchResult
    {
        public bool Success;
        public bool IsBackendConfigured;
        public bool IsOffline;
        public string ErrorMessage;
        public List<LeaderboardEntry> TopEntries = new List<LeaderboardEntry>();
        public LeaderboardEntry CurrentPlayerEntry;
        public int TotalPlayers;
    }

    public class LeaderboardSubmitResult
    {
        public bool Success;
        public bool QueuedOffline;
        public bool DuplicateRejected;
        public int UpdatedRank;
        public string ErrorMessage;
    }

    public class LeaderboardResetResult
    {
        public bool Success;
        public bool IsBackendConfigured;
        public string ErrorMessage;
    }
}
