using System;
using System.Collections.Generic;
using UnityEngine;

namespace Lootopia
{
    public struct TransactionRecord
    {
        public string TimeLabel;
        public string Category;
        public string Description;
        public float DeltaLumen;
        public float BalanceAfter;
    }

    public class WalletSystem
    {
        private const int MaxHistory = 30;
        private readonly List<TransactionRecord> history = new List<TransactionRecord>();

        public float LumenBalance { get; private set; }
        public IReadOnlyList<TransactionRecord> History => history;

        public event Action<float> OnBalanceChanged;
        public event Action<TransactionRecord> OnTransactionLogged;

        public WalletSystem(float startingLumen = 50f)
        {
            LumenBalance = Mathf.Max(0f, startingLumen);
            Log("INIT", LootopiaLocalization.Get("tx_init"), LumenBalance);
        }

        public bool AddLumen(float amount, string category, string description)
        {
            if (amount <= 0f || float.IsNaN(amount) || float.IsInfinity(amount)) return false;
            LumenBalance += amount;
            OnBalanceChanged?.Invoke(LumenBalance);
            Log(category, description, amount);
            return true;
        }

        public bool SpendLumen(float amount, string category, string description)
        {
            if (amount <= 0f || float.IsNaN(amount) || float.IsInfinity(amount)) return false;
            if (LumenBalance + 0.0001f < amount) return false;
            LumenBalance = Mathf.Max(0f, LumenBalance - amount);
            OnBalanceChanged?.Invoke(LumenBalance);
            Log(category, description, -amount);
            return true;
        }

        public void Reset(float startingLumen = LootopiaRules.StartingLumen)
        {
            history.Clear();
            LumenBalance = Mathf.Max(0f, startingLumen);
            Log("INIT", LootopiaLocalization.Get("tx_init"), LumenBalance);
            OnBalanceChanged?.Invoke(LumenBalance);
        }

        private void Log(string category, string description, float delta)
        {
            var rec = new TransactionRecord
            {
                TimeLabel = DateTime.Now.ToString("HH:mm:ss"),
                Category = category,
                Description = description,
                DeltaLumen = delta,
                BalanceAfter = LumenBalance
            };
            history.Insert(0, rec);
            if (history.Count > MaxHistory)
            {
                history.RemoveAt(history.Count - 1);
            }
            OnTransactionLogged?.Invoke(rec);
        }
    }
}
