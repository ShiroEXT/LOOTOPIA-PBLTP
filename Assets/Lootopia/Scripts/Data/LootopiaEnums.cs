using System.Collections.Generic;
using UnityEngine;

namespace Lootopia
{
    public enum ItemId
    {
        SlimeGel = 0,
        CursedEye = 1,
        RustyDagger = 2,
        DragonBlood = 3
    }

    public enum CryptoSymbol
    {
        LST = 0, // Lumen Stable
        CRN = 1, // Crypton
        AET = 2  // Aether Coin
    }

    public enum EnemyType
    {
        Slime = 0,
        Goblin = 1,
        Damin = 2,
        Dragon = 3
    }

    public enum GameState
    {
        Playing = 0,
        Respawning = 1,
        Victory = 2,
        GameOver = 3
    }

    public enum BossState
    {
        Locked = 0,
        Unlocked = 1,
        Active = 2,
        Defeated = 3
    }

    public enum UIPanelType
    {
        None = 0,
        Inventory = 1,
        Wallet = 3,
        Exchange = 4,
        Education = 5,
        Pause = 6,
        Settings = 7,
        GameOver = 8,
        Victory = 9,
        BossGate = 11,
        Phone = 12
    }

    /// <summary>
    /// Global gameplay rules shared by every system (single source of truth).
    /// </summary>
    public static class LootopiaRules
    {
        public const int PlayerMaxHp = 7;
        public const int DamagePerEnemyHit = 1;
        public const int BossBaseDamage = 1;
        public const int BossDamageMultiplier = 3;
        public const int BossMaxHpMultiplier = 3;
        public const float HitInvulnerabilitySeconds = 1.0f;

        public const float DashDurationSeconds = 0.24f;
        public const float DashCooldownSeconds = 3.5f;
        public const int DashMaxCharges = 3;

        public const int PowerStrikeDamageMultiplier = 3;
        public const float PowerStrikeCooldownSeconds = 8.0f;

        public const float ParryActiveWindowSeconds = 0.25f;
        public const float ParryCooldownSeconds = 2.0f;
        public const int ParryReducedBossDamage = 2;

        public const float StartingLumen = 50f;
        public const int StartingLives = 3;
        public const float VictoryLumenTarget = 2000f;

        // Dungeon Slasher progression & crypto rebalancing rules
        public const int Dungeon1KillsRequired = 2;
        public const int Dungeon2KillsRequired = 2;
        public const int FinalBossKillsRequired = 1;
        public const float Dungeon1ClearRewardLumen = 180f;
        public const float Dungeon2ClearRewardLumen = 320f;
        public const float BossClearRewardLumen = 450f;
        public const float Zone1EndX = 56f;
        public const float Zone2EndX = 115f;

        // Finite combat farming caps & one-time Dragon Boss encounter (no respawn) + Death Explosion
        public const int MaxRegularEnemyRespawns = 4; // max 5 total kills per regular monster instance
        public const int MaxBossRespawns = 0;         // Boss Dragon is a one-time encounter (never respawns)
        public const float BossRespawnDelaySeconds = 0f;
        public const int BossDeathExplosionDamage = 7;
        public const float BossDeathExplosionRadius = 5.8f;
        public const int BossDeathExplosionImpactFrame = 7;

        // Economy Sinks (real gameplay value, reduces Wallet Lumen)
        public const int BaseBasicAttackDamage = 25;
        public static readonly float[] WeaponUpgradeCosts = { 120f, 220f, 360f };
        public static readonly int[] WeaponUpgradeBonusDamage = { 0, 7, 15, 25 }; // 25 -> 32 -> 40 -> 50 (Power Strike 3x)
        public const int MaxWeaponUpgradeTier = 3;

        public const float HealthPotionCostLumen = 45f;
        public const int HealthPotionHealAmount = 3;
        public const int MaxHealthPotionsHeld = 5;

        public const float BossSealCostLumen = 150f;
        public const float MonsterArenaMaxX = 121.0f;
        public const float BossArenaMinX = 123.0f;
        public const float BossArenaExitX = 122.0f;
        public const float BossArenaMaxX = 160.0f;
        public static readonly Vector3 DefaultBossSpawnPos = new Vector3(126.5f, -0.50f, 0f);
        public static bool IsInBossArena(float x) => x >= BossArenaMinX;

        public const float CryptoTransactionFeeRate = 0.02f; // 2% fee on buy & sell
        public const float ManualMarketTickCooldownSeconds = 4.0f;
        public const float AutoMarketTickIntervalSeconds = 18.0f;
    }

    public struct ItemInfo
    {
        public ItemId Id;
        public string DisplayName;
        public string Description;
        public float BaseSellPrice;
        public Color Tint;
        public string SpriteResourceName;

        public ItemInfo(ItemId id, string name, string desc, float price, Color tint, string spriteName)
        {
            Id = id;
            DisplayName = name;
            Description = desc;
            BaseSellPrice = price;
            Tint = tint;
            SpriteResourceName = spriteName;
        }
    }

    public static class LootopiaCatalog
    {
        private static readonly Dictionary<ItemId, ItemInfo> Items = new Dictionary<ItemId, ItemInfo>
        {
            {
                ItemId.SlimeGel,
                new ItemInfo(
                    ItemId.SlimeGel,
                    "Slime Gel",
                    "Gel bercahaya dari Slime kota. Material dasar bernilai stabil.",
                    5f,
                    new Color(0.24f, 0.85f, 0.64f, 1f),
                    "item_slime_gel")
            },
            {
                ItemId.CursedEye,
                new ItemInfo(
                    ItemId.CursedEye,
                    "Cursed Eye",
                    "Mata terkutuk dari Damin, monster terbang bermata satu.",
                    12.5f,
                    new Color(0.72f, 0.46f, 0.95f, 1f),
                    "item_cursed_eye")
            },
            {
                ItemId.RustyDagger,
                new ItemInfo(
                    ItemId.RustyDagger,
                    "Rusty Dagger",
                    "Belati berkarat milik Goblin jalanan. Dicari para kolektor.",
                    30f,
                    new Color(0.86f, 0.56f, 0.34f, 1f),
                    "item_rusty_dagger")
            },
            {
                ItemId.DragonBlood,
                new ItemInfo(
                    ItemId.DragonBlood,
                    "Dragon Blood",
                    "Darah Dragon yang langka dan berenergi tinggi. Nilai jual tertinggi.",
                    150f,
                    new Color(0.95f, 0.30f, 0.42f, 1f),
                    "item_dragon_blood")
            }
        };

        public static ItemInfo GetItem(ItemId id) => Items[id];

        public static string GetLocalizedItemName(ItemId id)
        {
            switch (id)
            {
                case ItemId.CursedEye: return LootopiaLocalization.Get("item_cursed_eye_name");
                case ItemId.RustyDagger: return LootopiaLocalization.Get("item_rusty_dagger_name");
                case ItemId.DragonBlood: return LootopiaLocalization.Get("item_dragon_blood_name");
                default: return LootopiaLocalization.Get("item_slime_gel_name");
            }
        }

        public static string GetLocalizedItemDescription(ItemId id)
        {
            switch (id)
            {
                case ItemId.CursedEye: return LootopiaLocalization.Get("item_cursed_eye_desc");
                case ItemId.RustyDagger: return LootopiaLocalization.Get("item_rusty_dagger_desc");
                case ItemId.DragonBlood: return LootopiaLocalization.Get("item_dragon_blood_desc");
                default: return LootopiaLocalization.Get("item_slime_gel_desc");
            }
        }

        public static ItemId[] AllItems => new[]
        {
            ItemId.SlimeGel,
            ItemId.CursedEye,
            ItemId.RustyDagger,
            ItemId.DragonBlood
        };

        /// <summary>
        /// Authoritative monster -> loot rule. Every monster drops only its own material.
        /// </summary>
        public static ItemId GetDropForEnemy(EnemyType type)
        {
            switch (type)
            {
                case EnemyType.Damin: return ItemId.CursedEye;
                case EnemyType.Goblin: return ItemId.RustyDagger;
                case EnemyType.Dragon: return ItemId.DragonBlood;
                default: return ItemId.SlimeGel;
            }
        }

        public static string GetEnemyDisplayName(EnemyType type)
        {
            switch (type)
            {
                case EnemyType.Damin: return "Damin";
                case EnemyType.Goblin: return "Goblin";
                case EnemyType.Dragon: return "Dragon";
                default: return "Slime";
            }
        }
    }
}
