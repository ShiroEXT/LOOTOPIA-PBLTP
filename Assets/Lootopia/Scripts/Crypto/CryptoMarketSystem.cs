using System;
using System.Collections.Generic;
using UnityEngine;

namespace Lootopia
{
    public class CryptoCoinState
    {
        public CryptoSymbol Symbol;
        public string Name;
        public string RiskLabelKey;
        public string RiskLabel => LootopiaLocalization.Get(RiskLabelKey);
        public float BasePrice;
        public float CurrentPrice;
        public float MinPrice;
        public float MaxPrice;
        public float Volatility;
        public float MeanReversion;
        public Color AccentColor;
        public readonly List<float> PriceHistory = new List<float>();

        // Player holdings
        public float UnitsHeld;
        public float AverageBuyPrice;
        public float RealizedPnL;

        public float PreviousPrice => PriceHistory.Count >= 2 ? PriceHistory[PriceHistory.Count - 2] : CurrentPrice;
        public float ChangePercent => PreviousPrice > 0.0001f ? ((CurrentPrice - PreviousPrice) / PreviousPrice) * 100f : 0f;
        public string TrendKey => ChangePercent > 0.5f ? "trend_up" : (ChangePercent < -0.5f ? "trend_down" : "trend_flat");
        public string TrendLabel => LootopiaLocalization.Get(TrendKey);
        public float HoldingValue => UnitsHeld * CurrentPrice;
        public float UnrealizedPnL => UnitsHeld > 0.0001f ? (CurrentPrice - AverageBuyPrice) * UnitsHeld : 0f;
    }

    public struct MarketEventInfo
    {
        public string HeadlineKey;
        public string NoteKey;
        public float LstImpact;
        public float CrnImpact;
        public float AetImpact;

        public string Headline => LootopiaLocalization.Get(HeadlineKey);
        public string EducationalNote => LootopiaLocalization.Get(NoteKey);

        public MarketEventInfo(string headlineKey, string noteKey, float lst, float crn, float aet)
        {
            HeadlineKey = headlineKey;
            NoteKey = noteKey;
            LstImpact = lst;
            CrnImpact = crn;
            AetImpact = aet;
        }
    }

    public class CryptoMarketSystem
    {
        private const int MaxHistoryPoints = 30;
        private readonly Dictionary<CryptoSymbol, CryptoCoinState> coins = new Dictionary<CryptoSymbol, CryptoCoinState>();
        private System.Random rng = new System.Random(202612);
        private readonly WalletSystem wallet;
        private float lastManualTickUnscaledTime = -100f;
        private float lastBuyUnscaledTime = -100f;
        private float lastSellUnscaledTime = -100f;

        public float TransactionFeeRate => LootopiaRules.CryptoTransactionFeeRate;
        public float TotalFeesPaid { get; private set; }
        public float ManualTickCooldownRemaining => Mathf.Max(0f, LootopiaRules.ManualMarketTickCooldownSeconds - (Time.unscaledTime - lastManualTickUnscaledTime));

        public MarketEventInfo LastEvent { get; private set; }
        public int TickCount { get; private set; }

        public event Action OnMarketUpdated;
        public event Action<MarketEventInfo> OnMarketEventTriggered;

        // Scheduled random market events ONLY (ev_2..ev_5).
        // ev_init, ev_0 (Dungeon 1), ev_1 (Dungeon 2), ev_6 (Boss Dragon), ev_damin, ev_hunt are gameplay-triggered only.
        private static readonly MarketEventInfo[] Events =
        {
            new MarketEventInfo("ev_2_head", "ev_2_note", -0.004f, -0.05f, -0.15f),
            new MarketEventInfo("ev_3_head", "ev_3_note", -0.01f, -0.09f, -0.12f),
            new MarketEventInfo("ev_4_head", "ev_4_note", 0.002f, 0.02f, -0.03f),
            new MarketEventInfo("ev_5_head", "ev_5_note", 0f, 0.01f, 0.02f)
        };

        public int ScheduledEventCount => Events.Length;

        public CryptoMarketSystem(WalletSystem walletSystem)
        {
            wallet = walletSystem;
            InitializeMarketState(false);
        }

        public void Reset()
        {
            InitializeMarketState(true);
        }

        private void InitializeMarketState(bool notify)
        {
            rng = new System.Random(202612);
            coins.Clear();
            TickCount = 0;
            TotalFeesPaid = 0f;
            lastManualTickUnscaledTime = -100f;
            lastBuyUnscaledTime = -100f;
            lastSellUnscaledTime = -100f;

            RegisterCoin(new CryptoCoinState
            {
                Symbol = CryptoSymbol.LST,
                Name = "Lumen Stable",
                RiskLabelKey = "risk_low",
                BasePrice = 10f,
                CurrentPrice = 10f,
                MinPrice = 9.2f,
                MaxPrice = 10.8f,
                Volatility = 0.015f,
                MeanReversion = 0.45f,
                AccentColor = new Color(0.32f, 0.92f, 0.85f, 1f)
            });

            RegisterCoin(new CryptoCoinState
            {
                Symbol = CryptoSymbol.CRN,
                Name = "Crypton",
                RiskLabelKey = "risk_med",
                BasePrice = 50f,
                CurrentPrice = 50f,
                MinPrice = 22f,
                MaxPrice = 110f,
                Volatility = 0.065f,
                MeanReversion = 0.14f,
                AccentColor = new Color(0.98f, 0.78f, 0.28f, 1f)
            });

            RegisterCoin(new CryptoCoinState
            {
                Symbol = CryptoSymbol.AET,
                Name = "Aether Coin",
                RiskLabelKey = "risk_high",
                BasePrice = 120f,
                CurrentPrice = 120f,
                MinPrice = 40f,
                MaxPrice = 320f,
                Volatility = 0.14f,
                MeanReversion = 0.10f,
                AccentColor = new Color(0.95f, 0.36f, 0.86f, 1f)
            });

            // Seed initial 12 history points so charts render cleanly right away
            for (int i = 0; i < 12; i++)
            {
                StepPrices(0f, 0f, 0f, false);
            }

            LastEvent = new MarketEventInfo("ev_init_head", "ev_init_note", 0f, 0f, 0f);

            if (notify)
            {
                OnMarketUpdated?.Invoke();
            }
        }

        private void RegisterCoin(CryptoCoinState coin)
        {
            coin.PriceHistory.Add(coin.CurrentPrice);
            coins[coin.Symbol] = coin;
        }

        public CryptoCoinState GetCoin(CryptoSymbol symbol) => coins[symbol];

        public CryptoSymbol[] AllSymbols => new[] { CryptoSymbol.LST, CryptoSymbol.CRN, CryptoSymbol.AET };

        public bool TriggerManualMarketTick(out string message)
        {
            message = "";
            if (GameStateManager.Instance != null && !GameStateManager.Instance.CanTransact)
            {
                message = LootopiaLocalization.Get("tx_blocked");
                return false;
            }
            float rem = ManualTickCooldownRemaining;
            if (rem > 0.01f)
            {
                message = LootopiaLocalization.Format("exch_tick_cooldown", rem);
                return false;
            }
            lastManualTickUnscaledTime = Time.unscaledTime;
            TriggerMarketTick(true);
            return true;
        }

        public void TriggerMarketTick(bool forceEvent = false)
        {
            TickCount++;
            if (forceEvent || TickCount % 2 == 0)
            {
                TriggerScheduledEvent(rng.Next(Events.Length));
            }
            else
            {
                StepPrices(0f, 0f, 0f, true);
            }
        }

        public void TriggerScheduledEvent(int index)
        {
            if (Events.Length == 0) return;
            var ev = Events[((index % Events.Length) + Events.Length) % Events.Length];
            LastEvent = ev;
            bool skipLst = Mathf.Approximately(ev.LstImpact, 0f);
            StepPrices(ev.LstImpact, ev.CrnImpact, ev.AetImpact, true, skipLst);
            OnMarketEventTriggered?.Invoke(ev);
        }

        public float EstimateBuyFee(CryptoSymbol symbol, float units)
        {
            if (units <= 0f || !coins.ContainsKey(symbol)) return 0f;
            return (float)Math.Round(coins[symbol].CurrentPrice * units * TransactionFeeRate, 2);
        }

        public float EstimateSellFee(CryptoSymbol symbol, float units)
        {
            if (units <= 0f || !coins.ContainsKey(symbol)) return 0f;
            float actual = Mathf.Min(units, coins[symbol].UnitsHeld);
            return (float)Math.Round(coins[symbol].CurrentPrice * actual * TransactionFeeRate, 2);
        }

        public void NotifyGameplayEvent(
            string headlineKey, float crnImpact, float aetImpact,
            string noteKey = "ev_gameplay_note", float lstImpact = 0f, bool lstUnchanged = true)
        {
            var ev = new MarketEventInfo(headlineKey, noteKey, lstUnchanged ? 0f : lstImpact, crnImpact, aetImpact);
            LastEvent = ev;
            StepPrices(ev.LstImpact, ev.CrnImpact, ev.AetImpact, true, lstUnchanged);
            OnMarketEventTriggered?.Invoke(ev);
        }

        public void NotifyHuntEvent()
        {
            float crn = 0.05f + (float)rng.NextDouble() * 0.01f; // +5% .. +6%
            float aet = 0.02f + (float)rng.NextDouble() * 0.06f; // +2% .. +8%
            NotifyGameplayEvent("ev_hunt_head", crn, aet, "ev_hunt_note", 0f, lstUnchanged: true);
        }

        public bool BuyUnits(CryptoSymbol symbol, float units, out string message)
        {
            message = "";
            if (GameStateManager.Instance != null && !GameStateManager.Instance.CanTransact)
            {
                message = LootopiaLocalization.Get("tx_blocked");
                return false;
            }
            if (Time.unscaledTime - lastBuyUnscaledTime < 0.05f)
            {
                message = LootopiaLocalization.Get("tx_busy");
                return false;
            }
            if (units <= 0f || float.IsNaN(units) || float.IsInfinity(units))
            {
                message = LootopiaLocalization.Get("tx_invalid_qty");
                return false;
            }

            var coin = coins[symbol];
            float grossCost = (float)Math.Round(coin.CurrentPrice * units, 2);
            float fee = (float)Math.Round(grossCost * TransactionFeeRate, 2);
            float totalCost = grossCost + fee;

            if (!wallet.SpendLumen(totalCost, "CRYPTO BUY", $"Buy {units:0.##} {symbol} @ {coin.CurrentPrice:0.00} (fee {fee:0.00})"))
            {
                message = LootopiaLocalization.Format("tx_insufficient_bal", totalCost);
                return false;
            }

            TotalFeesPaid += fee;
            lastBuyUnscaledTime = Time.unscaledTime;
            float prevCostBasis = coin.UnitsHeld * coin.AverageBuyPrice;
            coin.UnitsHeld += units;
            coin.AverageBuyPrice = (prevCostBasis + totalCost) / coin.UnitsHeld;
            message = LootopiaLocalization.Format("tx_bought_crypto_fee", units, symbol, grossCost, fee);
            OnMarketUpdated?.Invoke();
            return true;
        }

        public bool SellUnits(CryptoSymbol symbol, float units, out string message)
        {
            message = "";
            if (GameStateManager.Instance != null && !GameStateManager.Instance.CanTransact)
            {
                message = LootopiaLocalization.Get("tx_blocked");
                return false;
            }
            if (Time.unscaledTime - lastSellUnscaledTime < 0.05f)
            {
                message = LootopiaLocalization.Get("tx_busy");
                return false;
            }
            if (units <= 0f || float.IsNaN(units) || float.IsInfinity(units))
            {
                message = LootopiaLocalization.Get("tx_invalid_qty");
                return false;
            }

            var coin = coins[symbol];
            if (coin.UnitsHeld + 0.0001f < units)
            {
                message = LootopiaLocalization.Format("tx_not_enough_crypto", symbol, coin.UnitsHeld);
                return false;
            }

            float actualUnits = Mathf.Min(units, coin.UnitsHeld);
            float grossProceeds = (float)Math.Round(coin.CurrentPrice * actualUnits, 2);
            float fee = (float)Math.Round(grossProceeds * TransactionFeeRate, 2);
            float netProceeds = Mathf.Max(0f, grossProceeds - fee);
            float costBasis = coin.AverageBuyPrice * actualUnits;
            float profit = netProceeds - costBasis;

            TotalFeesPaid += fee;
            lastSellUnscaledTime = Time.unscaledTime;
            coin.UnitsHeld = Mathf.Max(0f, coin.UnitsHeld - actualUnits);
            coin.RealizedPnL += profit;
            if (coin.UnitsHeld < 0.0001f)
            {
                coin.UnitsHeld = 0f;
                coin.AverageBuyPrice = 0f;
            }

            wallet.AddLumen(netProceeds, "CRYPTO SELL", $"Sell {actualUnits:0.##} {symbol} @ {coin.CurrentPrice:0.00} (fee {fee:0.00}, P/L {profit:+0.00;-0.00;0.00})");
            message = LootopiaLocalization.Format("tx_sold_crypto_fee", actualUnits, symbol, netProceeds, fee, profit);
            OnMarketUpdated?.Invoke();
            return true;
        }

        public float GetTotalPortfolioValue()
        {
            float sum = 0f;
            foreach (var kv in coins) sum += kv.Value.HoldingValue;
            return sum;
        }

        public float GetTotalUnrealizedPnL()
        {
            float sum = 0f;
            foreach (var kv in coins) sum += kv.Value.UnrealizedPnL;
            return sum;
        }

        public float GetTotalRealizedPnL()
        {
            float sum = 0f;
            foreach (var kv in coins) sum += kv.Value.RealizedPnL;
            return sum;
        }

        public float GetTotalNetWorth() => wallet.LumenBalance + GetTotalPortfolioValue();

        private void StepPrices(float lstBias, float crnBias, float aetBias, bool notify, bool skipLst = false)
        {
            if (skipLst)
            {
                KeepCoinPriceUnchanged(coins[CryptoSymbol.LST]);
            }
            else
            {
                StepSingleCoin(coins[CryptoSymbol.LST], lstBias);
            }
            StepSingleCoin(coins[CryptoSymbol.CRN], crnBias);
            StepSingleCoin(coins[CryptoSymbol.AET], aetBias);

            if (notify)
            {
                OnMarketUpdated?.Invoke();
            }
        }

        private static void KeepCoinPriceUnchanged(CryptoCoinState coin)
        {
            coin.PriceHistory.Add(coin.CurrentPrice);
            if (coin.PriceHistory.Count > MaxHistoryPoints)
            {
                coin.PriceHistory.RemoveAt(0);
            }
        }

        private void StepSingleCoin(CryptoCoinState coin, float eventBias)
        {
            float noise = ((float)rng.NextDouble() * 2f - 1f) * coin.Volatility;
            float revert = ((coin.BasePrice - coin.CurrentPrice) / coin.BasePrice) * coin.MeanReversion;
            float pctChange = Mathf.Clamp(noise + revert + eventBias, -0.30f, 0.35f);

            coin.CurrentPrice = Mathf.Clamp(
                (float)Math.Round(coin.CurrentPrice * (1f + pctChange), 2),
                coin.MinPrice,
                coin.MaxPrice);

            coin.PriceHistory.Add(coin.CurrentPrice);
            if (coin.PriceHistory.Count > MaxHistoryPoints)
            {
                coin.PriceHistory.RemoveAt(0);
            }
        }
    }
}
