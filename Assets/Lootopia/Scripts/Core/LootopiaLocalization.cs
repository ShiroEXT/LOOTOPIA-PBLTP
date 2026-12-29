using System;
using System.Collections.Generic;
using UnityEngine;

namespace Lootopia
{
    public enum GameLanguage
    {
        Indonesian = 0,
        English = 1
    }

    /// <summary>
    /// Centralized bilingual localization system (Indonesian & English).
    /// Uses string keys, persists selection in PlayerPrefs, and notifies all active UI immediately.
    /// Easily extensible to additional languages by adding columns to the entry table.
    /// </summary>
    public static class LootopiaLocalization
    {
        public const string PrefLanguageKey = "Lootopia_Language";

        private static bool initialized;
        private static GameLanguage currentLanguage = GameLanguage.Indonesian;

        public static event Action<GameLanguage> OnLanguageChanged;

        public static GameLanguage CurrentLanguage
        {
            get
            {
                EnsureInitialized();
                return currentLanguage;
            }
        }

        public static bool IsEnglish => CurrentLanguage == GameLanguage.English;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            initialized = false;
            currentLanguage = GameLanguage.Indonesian;
            OnLanguageChanged = null;
        }

        public static void EnsureInitialized()
        {
            if (initialized) return;
            int saved = PlayerPrefs.GetInt(PrefLanguageKey, (int)GameLanguage.Indonesian);
            currentLanguage = saved == (int)GameLanguage.English ? GameLanguage.English : GameLanguage.Indonesian;
            initialized = true;
        }

        public static void SetLanguage(GameLanguage language, bool save = true)
        {
            EnsureInitialized();
            if (currentLanguage == language)
            {
                if (save)
                {
                    PlayerPrefs.SetInt(PrefLanguageKey, (int)language);
                    PlayerPrefs.Save();
                }
                return;
            }

            currentLanguage = language;
            if (save)
            {
                PlayerPrefs.SetInt(PrefLanguageKey, (int)language);
                PlayerPrefs.Save();
            }
            OnLanguageChanged?.Invoke(currentLanguage);
        }

        public static void ReloadFromPreferences()
        {
            initialized = false;
            EnsureInitialized();
            OnLanguageChanged?.Invoke(currentLanguage);
        }

        public static string Get(string key)
        {
            EnsureInitialized();
            if (string.IsNullOrEmpty(key)) return string.Empty;
            if (Table.TryGetValue(key, out var entry))
            {
                return currentLanguage == GameLanguage.English ? entry.en : entry.id;
            }
            return key;
        }

        public static string Format(string key, params object[] args)
        {
            string pattern = Get(key);
            try
            {
                return string.Format(pattern, args);
            }
            catch
            {
                return pattern;
            }
        }

        private static readonly Dictionary<string, (string id, string en)> Table = new Dictionary<string, (string id, string en)>
        {
            // Main Menu
            { "menu_subtitle", ("Berburu Monster  •  Jual Material  •  Belajar Kripto", "Hunt Monsters  •  Trade Materials  •  Learn Crypto") },
            { "menu_play", ("PLAY", "PLAY") },
            { "menu_settings", ("SETTINGS", "SETTINGS") },
            { "menu_credits", ("CREDITS", "CREDITS") },
            { "menu_exit", ("EXIT", "EXIT") },
            { "menu_loading", ("Memuat Kota Lootopia...", "Loading Lootopia City...") },
            { "menu_resume", ("Lanjutkan Petualangan", "Resume Adventure") },
            { "menu_main_menu", ("Kembali ke Menu", "Return to Menu") },
            { "menu_back", ("Kembali", "Back") },
            { "menu_close_esc", ("Tutup [Esc]", "Close [Esc]") },
            { "menu_version", ("Lootopia v2.2", "Lootopia v2.2") },

            // Credits & Exit Confirmation
            { "credits_title", ("CREDITS", "CREDITS") },
            { "credits_body", ("<b>LOOTOPIA</b>\nGame Edukasi 2D Urban Pixel Art — Project PBLTP\n\n<b>Teknologi & Sistem</b>\nUnity 2D URP  •  TextMeshPro SDF  •  Unity Input System\n\n<b>Visual & Antarmuka</b>\nAset Kota Modern Pastel & UI Pixel Art Lootopia\n(Koleksi referensi resmi project)\n\n<b>Audio</b>\nUI Click SFX — Assets/Audio/SFX/SFX UI.wav", "<b>LOOTOPIA</b>\n2D Urban Pixel Art Educational Game — Project PBLTP\n\n<b>Engine & Systems</b>\nUnity 2D URP  •  TextMeshPro SDF  •  Unity Input System\n\n<b>Visuals & Interface</b>\nLootopia Pastel Modern City & Pixel Art UI Assets\n(Official project reference assets)\n\n<b>Audio</b>\nUI Click SFX — Assets/Audio/SFX/SFX UI.wav") },
            { "exit_confirm_title", ("KONFIRMASI KELUAR", "EXIT CONFIRMATION") },
            { "exit_confirm_body", ("Apakah kamu yakin ingin keluar dari Lootopia?", "Are you sure you want to exit Lootopia?") },
            { "exit_yes", ("YA", "YES") },
            { "exit_cancel", ("BATAL", "CANCEL") },
            { "exit_editor_note", ("Mode Editor aktif — keluar dinonaktifkan demi keamanan.", "Editor Mode active — quit is safely disabled.") },

            // Settings
            { "settings_title", ("PENGATURAN", "SETTINGS") },
            { "settings_language", ("BAHASA / LANGUAGE", "LANGUAGE / BAHASA") },
            { "settings_lang_id", ("Indonesia", "Indonesia") },
            { "settings_lang_en", ("English", "English") },
            { "settings_audio", ("Audio", "Audio") },
            { "settings_volume", ("Volume Utama: {0}%", "Master Volume: {0}%") },
            { "settings_sfx_on", ("Efek Suara (SFX): AKTIF", "Sound Effects (SFX): ON") },
            { "settings_sfx_off", ("Efek Suara (SFX): NONAKTIF", "Sound Effects (SFX): OFF") },
            { "settings_display", ("TAMPILAN", "DISPLAY") },
            { "settings_fullscreen_on", ("Layar Penuh: AKTIF", "Fullscreen: ON") },
            { "settings_fullscreen_off", ("Layar Penuh: NONAKTIF", "Fullscreen: OFF") },
            { "settings_resolution", ("Resolusi: {0}x{1}", "Resolution: {0}x{1}") },
            { "settings_quality", ("Kualitas Grafis: {0}", "Graphics Quality: {0}") },
            { "settings_controls_label", ("Kontrol", "Controls") },

            // Gameplay HUD & Controls
            { "hud_lives", ("Nyawa {0}/{1}", "Lives {0}/{1}") },
            { "hud_portfolio", ("Portofolio: {0:0.00} LMN  (P/L {1:+0.00;-0.00;0.00})  |  Net: {2:0.00}", "Portfolio: {0:0.00} LMN  (P/L {1:+0.00;-0.00;0.00})  |  Net: {2:0.00}") },
            { "hud_news_prefix", ("Berita Pasar: {0}", "Market News: {0}") },
            { "hud_btn_inventory", ("Toko [I]", "Shop [I]") },
            { "hud_btn_merchant", ("Pedagang", "Merchant") },
            { "hud_btn_wallet", ("Wallet", "Wallet") },
            { "hud_btn_exchange", ("Exchange [X]", "Exchange [X]") },
            { "hud_btn_edu", ("Edukasi [H]", "Guide [H]") },
            { "hud_btn_pause", ("Pause", "Pause") },
            { "hud_controls_hint", ("A/D: Jalan   Left Shift: Dash   J/Klik: Serang   Q: Power Strike   Space: Lompat   E: Merchant   I/X/H: Menu", "A/D: Move   Left Shift: Dash   J/Click: Attack   Q: Power Strike   Space: Jump   E: Merchant   I/X/H: Menus") },

            // Skills & Combat
            { "skill_dash", ("DASH", "DASH") },
            { "skill_power_strike", ("POWER STRIKE", "POWER STRIKE") },
            { "skill_ready", ("SIAP", "READY") },
            { "boss_hp_label", ("BOSS {0}  {1}/{2} ({3}%)", "BOSS {0}  {1}/{2} ({3}%)") },
            { "npc_prompt", ("[E] Merchant", "[E] Merchant") },
            { "npc_speaker", ("MERCHANT KOTA", "CITY MERCHANT") },

            // Items & Descriptions
            { "item_slime_gel_name", ("Slime Gel", "Slime Gel") },
            { "item_slime_gel_desc", ("Gel bercahaya dari Slime kota. Material dasar bernilai stabil.", "Glowing gel from city Slimes. A steady basic trade material.") },
            { "item_cursed_eye_name", ("Cursed Eye", "Cursed Eye") },
            { "item_cursed_eye_desc", ("Mata terkutuk dari Damin, monster terbang bermata satu.", "A cursed eye dropped by Damin, the one-eyed flying monster.") },
            { "item_rusty_dagger_name", ("Rusty Dagger", "Rusty Dagger") },
            { "item_rusty_dagger_desc", ("Belati berkarat milik Goblin jalanan. Dicari para kolektor.", "A rusty blade carried by street Goblins. Valued by collectors.") },
            { "item_dragon_blood_name", ("Dragon Blood", "Dragon Blood") },
            { "item_dragon_blood_desc", ("Darah Boss Dragon yang langka dan berenergi tinggi. Nilai jual tertinggi.", "Rare high-energy Boss Dragon blood. Highest market sell value.") },

            // Inventory
            { "inv_title", ("TAS MATERIAL", "MATERIAL INVENTORY") },
            { "inv_price_per", ("{0:0.##} LMN/pcs", "{0:0.##} LMN/ea") },
            { "inv_summary", ("Total Item: {0}   |   Estimasi Nilai Jual: {1:0.##} LMN   •   Temui Merchant [E]", "Total Items: {0}   |   Est. Sell Value: {1:0.##} LMN   •   Visit Merchant [E]") },

            // Merchant / Marketplace
            { "merch_title", ("MERCHANT KOTA — PASAR MATERIAL", "CITY MERCHANT — MARKETPLACE") },
            { "merch_greeting_default", ("\"Bawa material hasil buruanmu ke sini! Setiap penjualan langsung masuk ke Dompet Digital Lumen.\"", "\"Bring your monster loot here! Every sale goes straight to your Digital Wallet.\"") },
            { "merch_balance_bar", ("Saldo Digital: {0:0.00} LMN    |    Estimasi Nilai Tas: {1:0.##} LMN", "Digital Balance: {0:0.00} LMN    |    Est. Bag Value: {1:0.##} LMN") },
            { "merch_row_info", ("<b>{0}</b>   •   Milik: <b>{1}</b>   •   Harga: <b>{2:0.##} LMN</b>", "<b>{0}</b>   •   Owned: <b>{1}</b>   •   Price: <b>{2:0.##} LMN</b>") },
            { "merch_sell_1", ("Jual 1", "Sell 1") },
            { "merch_sell_selected", ("Jual ({0})", "Sell ({0})") },
            { "merch_total_preview", ("Total: +{0:0.##} LMN", "Total: +{0:0.##} LMN") },
            { "merch_sell_all", ("Jual Semua", "Sell All") },
            { "merch_sell_everything", ("Jual Semua Material Sekaligus", "Sell All Materials") },
            { "merch_thanks_1", ("\"Terima kasih, Julian! {0}.\"", "\"Thank you, Julian! {0}.\"") },
            { "merch_thanks_all", ("\"Transaksi mantap! {0}.\"", "\"Great trade! {0}.\"") },
            { "merch_thanks_everything", ("\"Semua material diborong! +{0:0.##} LMN langsung masuk ke Wallet kamu.\"", "\"All materials bought! +{0:0.##} LMN added straight to your Wallet.\"") },
            { "merch_err_no_item", ("Tidak ada material untuk dijual.", "No materials available to sell.") },
            { "merch_err_empty_bag", ("Tas Anda kosong! Buru monster terlebih dahulu.", "Your inventory is empty! Hunt monsters first.") },

            // Dialogue
            { "dlg_open_shop", ("Buka Pasar Material", "Open Marketplace") },
            { "dlg_next_tip", ("Tips Pasar", "Market Tips") },
            { "dlg_tip_0", ("\"Selamat datang di kios kota, Julian! Kumpulkan Slime Gel (5), Cursed Eye (12,5), Rusty Dagger (30), dan Dragon Blood (150) lalu jual di sini menuju 2.000 Lumen!\"", "\"Welcome to the city stall, Julian! Collect Slime Gel (5), Cursed Eye (12.5), Rusty Dagger (30), and Dragon Blood (150), then sell them here to reach 2,000 Lumen!\"") },
            { "dlg_tip_1", ("\"Tips Merchant: Aset kripto yang belum dijual belum dihitung sebagai saldo Lumen kemenangan. Jual saat harga menguntungkan untuk merealisasikan profit!\"", "\"Merchant Tip: Unsold crypto does not count toward the 2,000 Lumen victory goal. Sell at favorable prices to realize your profit!\"") },
            { "dlg_tip_2", ("\"Perhatikan ticker Berita Pasar di pojok kanan atas! Saat Boss Dragon dikalahkan atau area baru terbuka, pasar kripto bisa bergejolak tajam.\"", "\"Watch the Market News ticker at the top right! When the Boss Dragon falls or a new area opens, crypto prices can swing sharply.\"") },

            // Wallet
            { "wallet_title", ("DOMPET DIGITAL & PORTOFOLIO", "DIGITAL WALLET & PORTFOLIO") },
            { "wallet_kpi_lumen", ("<size=17><color=#444268>SALDO LUMEN</color></size>\n<b>{0:0.00} LMN</b>", "<size=17><color=#444268>LUMEN BALANCE</color></size>\n<b>{0:0.00} LMN</b>") },
            { "wallet_kpi_portfolio", ("<size=17><color=#444268>PORTOFOLIO KRIPTO</color></size>\n<b>{0:0.00} LMN</b>  <size=18><color={1}>({2:+0.00;-0.00;0.00})</color></size>", "<size=17><color=#444268>CRYPTO PORTFOLIO</color></size>\n<b>{0:0.00} LMN</b>  <size=18><color={1}>({2:+0.00;-0.00;0.00})</color></size>") },
            { "wallet_kpi_networth", ("<size=17><color=#444268>TOTAL KEKAYAAN</color></size>\n<b>{0:0.00} LMN</b>  <size=17><color=#444268>(Realized {1:+0.00;-0.00;0.00})</color></size>", "<size=17><color=#444268>TOTAL NET WORTH</color></size>\n<b>{0:0.00} LMN</b>  <size=17><color=#444268>(Realized {1:+0.00;-0.00;0.00})</color></size>") },
            { "wallet_holdings_title", ("Kepemilikan Aset Kripto", "Cryptocurrency Holdings") },
            { "wallet_holding_row", ("<b>{0}</b> ({1})  |  {2:0.##} unit  |  Avg: {3:0.00}  |  Harga: {4:0.00}  |  Nilai: <b>{5:0.00} LMN</b>  |  P/L: <color={6}><b>{7:+0.00;-0.00;0.00}</b></color>", "<b>{0}</b> ({1})  |  {2:0.##} units  |  Avg: {3:0.00}  |  Price: {4:0.00}  |  Value: <b>{5:0.00} LMN</b>  |  P/L: <color={6}><b>{7:+0.00;-0.00;0.00}</b></color>") },
            { "wallet_history_title", ("Riwayat Transaksi Terbaru", "Recent Transaction History") },
            { "wallet_history_empty", ("Belum ada riwayat transaksi.", "No transactions recorded yet.") },

            // Crypto Exchange & Market
            { "exch_title", ("BURSA KRIPTO LOOTOPIA", "LOOTOPIA CRYPTO EXCHANGE") },
            { "exch_sim_tick", ("Simulasi Tick Pasar", "Simulate Market Tick") },
            { "exch_header", ("<b>{0} ({1})</b>  •  {2:0.00} LMN (Prev: {3:0.00})  <color={4}>({5:+0.00;-0.00;0.00}%)</color>  •  Tren: <b>{6}</b>  •  Risiko: {7}", "<b>{0} ({1})</b>  •  {2:0.00} LMN (Prev: {3:0.00})  <color={4}>({5:+0.00;-0.00;0.00}%)</color>  •  Trend: <b>{6}</b>  •  Risk: {7}") },
            { "exch_event_box", ("<b>Berita Pasar:</b> {0}\n<color=#444268>{1}</color>", "<b>Market Event:</b> {0}\n<color=#444268>{1}</color>") },
            { "exch_holding_bar", ("Saldo: <b>{0:0.00}</b>  |  Milik: <b>{1:0.##} {2}</b> (Avg {3:0.00})  |  Nilai: <b>{4:0.00}</b>  |  P/L: <color={5}><b>{6:+0.00;-0.00;0.00}</b></color>  |  <b>Fee 2%</b> (~{7:0.00}/1 unit)", "Balance: <b>{0:0.00}</b>  |  Owned: <b>{1:0.##} {2}</b> (Avg {3:0.00})  |  Value: <b>{4:0.00}</b>  |  P/L: <color={5}><b>{6:+0.00;-0.00;0.00}</b></color>  |  <b>2% Fee</b> (~{7:0.00}/unit)") },
            { "exch_tick_cooldown", ("Tick pasar masih cooldown ({0:0.0}d).", "Market tick on cooldown ({0:0.0}s).") },
            { "trend_up", ("Naik", "Bullish") },
            { "trend_down", ("Turun", "Bearish") },
            { "trend_flat", ("Stabil", "Sideways") },
            { "exch_chart_range", ("Grafik Harga ({0} tick)   |   Min: {1:0.00}   |   Max: {2:0.00}", "Price Chart ({0} ticks)   |   Min: {1:0.00}   |   Max: {2:0.00}") },
            { "exch_buy_05", ("Beli 0.5", "Buy 0.5") },
            { "exch_buy_1", ("Beli 1", "Buy 1") },
            { "exch_buy_5", ("Beli 5", "Buy 5") },
            { "exch_sell_05", ("Jual 0.5", "Sell 0.5") },
            { "exch_sell_1", ("Jual 1", "Sell 1") },
            { "exch_sell_all", ("Jual Semua", "Sell All") },
            { "risk_low", ("Stabil (Rendah)", "Stable (Low)") },
            { "risk_med", ("Volatilitas Sedang", "Medium Volatility") },
            { "risk_high", ("Volatilitas Tinggi", "High Volatility") },

            // Market Events
            { "ev_init_head", ("Pasar Kripto Lootopia Dibuka — Pantau Berita Sebelum Bertransaksi!", "Lootopia Crypto Market Opens — Stay Informed Before Trading!") },
            { "ev_init_note", ("Kenali karakteristik aset sebelum bertransaksi: LST memiliki volatilitas rendah, CRN sedang, dan AET tinggi.", "Understand each asset's characteristics before trading: LST has low volatility, CRN medium, and AET high.") },
            { "ev_0_head", ("Quest Penambangan Selesai — Permintaan Crypton (CRN) Meningkat!", "Mining Quest Completed — Demand for Crypton (CRN) Increases!") },
            { "ev_0_note", ("Ketika permintaan suatu aset meningkat sementara penawarannya terbatas, harganya berpotensi naik.", "When demand increases while supply is limited, an asset's price may rise.") },
            { "ev_1_head", ("Wilayah Baru Terbuka — Minat Investor terhadap Aether Coin (AET) Melonjak!", "New Territory Unlocked — Investor Interest in Aether Coin (AET) Surges!") },
            { "ev_1_note", ("Sentimen positif dapat meningkatkan minat terhadap aset berisiko tinggi dan memicu kenaikan harga yang tajam.", "Positive sentiment can increase interest in high-risk assets and trigger sharp price increases.") },
            { "ev_2_head", ("Aether Coin Mengalami Koreksi — Investor Mulai Mengambil Keuntungan!", "Aether Coin Faces a Correction — Investors Begin Taking Profits!") },
            { "ev_2_note", ("Setelah mengalami kenaikan tajam, investor dapat menjual aset untuk merealisasikan keuntungan. Hal ini dapat memicu koreksi harga.", "After a sharp rally, investors may sell assets to secure profits, potentially triggering a price correction.") },
            { "ev_3_head", ("Gangguan Jaringan The Ledger — Ketidakpastian Menekan Pasar!", "The Ledger Network Disruption — Uncertainty Weighs on the Market!") },
            { "ev_3_note", ("Gangguan jaringan dapat mengurangi kepercayaan investor dan meningkatkan ketidakpastian pasar.", "Network disruptions can reduce investor confidence and increase market uncertainty.") },
            { "ev_4_head", ("Likuiditas Lumen Stable Terjaga — Harga LST Relatif Stabil!", "Lumen Stable Liquidity Remains Strong — LST Price Stays Relatively Stable!") },
            { "ev_4_note", ("Stablecoin dirancang untuk mempertahankan kestabilan nilai, meskipun tetap memiliki kemungkinan mengalami perubahan harga.", "Stablecoins are designed to maintain a stable value, although their prices can still fluctuate.") },
            { "ev_5_head", ("Aktivitas Pasar Mulai Tenang — Harga Bergerak Menuju Keseimbangan!", "Market Activity Cools Down — Prices Move Toward Equilibrium!") },
            { "ev_5_note", ("Setelah terjadi perubahan akibat suatu peristiwa, harga dapat bergerak menuju kondisi pasar yang lebih seimbang.", "Following an event-driven price movement, prices may gradually move toward a more balanced market condition.") },
            { "ev_6_head", ("Boss Dragon Dikalahkan — Pasar Bereaksi terhadap Perubahan Besar!", "Boss Dragon Defeated — Market Reacts to a Major Development!") },
            { "ev_6_note", ("Peristiwa besar dapat mengubah sentimen investor dan memicu pergerakan harga, terutama pada aset dengan volatilitas tinggi.", "Major events can shift investor sentiment and trigger price movements, especially in highly volatile assets.") },
            { "ev_damin_head", ("Damin Dikalahkan — Aktivitas Pasar Aether Coin Meningkat!", "Damin Defeated — Aether Coin Market Activity Increases!") },
            { "ev_damin_note", ("Aktivitas di dunia permainan dapat memengaruhi sentimen pasar. Pemain perlu mengamati berita sebelum menentukan keputusan transaksi.", "In-game activities can influence market sentiment. Players should monitor news before making trading decisions.") },
            { "ev_hunt_head", ("Perburuan Monster Berlangsung — Permintaan Crypton Menguat!", "Monster Hunt Underway — Crypton Demand Strengthens!") },
            { "ev_hunt_note", ("Aktivitas perburuan dapat meningkatkan permintaan terhadap aset tertentu. Perubahan permintaan dapat memengaruhi pergerakan harga.", "Hunting activities can increase demand for certain assets, which may influence price movements.") },
            { "ev_gameplay_note", ("Aktivitas di dunia permainan dapat memengaruhi sentimen pasar. Pemain perlu mengamati berita sebelum menentukan keputusan transaksi.", "In-game activities can influence market sentiment. Players should monitor news before making trading decisions.") },

            // Education / Tutorial
            { "edu_title", ("PANDUAN LITERASI KRIPTO", "CRYPTO LITERACY GUIDE") },
            { "edu_tab", ("Topik {0}", "Topic {0}") },
            { "edu_t0", ("1. Pendapatan vs Investasi", "1. Income vs Investment") },
            { "edu_b0", ("Di Lootopia, berburu monster dan menjual material (Slime Gel 5 LMN, Cursed Eye 12,5 LMN, Rusty Dagger 30 LMN, Dragon Blood 150 LMN) melalui Bag menghasilkan penghasilan tetap berupa Lumen (LMN).\n\nSebaliknya, membeli cryptocurrency di Exchange adalah aktivitas investasi: nilainya berubah mengikuti kondisi pasar. Membedakan sumber penghasilan aktif dan modal investasi adalah langkah pertama literasi finansial.", "In Lootopia, hunting monsters and selling materials (Slime Gel 5 LMN, Cursed Eye 12.5 LMN, Rusty Dagger 30 LMN, Dragon Blood 150 LMN) via the Bag provides steady income in Lumen (LMN).\n\nBy contrast, buying cryptocurrency on the Exchange is an investment: its value fluctuates with market conditions. Separating active income from investment capital is the first step of financial literacy.") },
            { "edu_t1", ("2. Volatilitas & Profil Risiko", "2. Volatility & Risk Profiles") },
            { "edu_b1", ("Setiap aset kripto memiliki tingkat volatilitas berbeda:\n• Lumen Stable (LST): Bergerak sempit di sekitar 10 LMN. Risiko rendah, cocok untuk menjaga nilai.\n• Crypton (CRN): Volatilitas menengah (~50 LMN). Dipengaruhi quest & aktivitas wilayah.\n• Aether Coin (AET): Volatilitas tinggi (~120 LMN). Potensi profit besar, namun risiko penurunan juga paling tajam.", "Each cryptocurrency carries a different risk profile:\n• Lumen Stable (LST): Moves narrowly around 10 LMN. Low risk, ideal for preserving value.\n• Crypton (CRN): Medium volatility (~50 LMN). Influenced by quests and city activity.\n• Aether Coin (AET): High volatility (~120 LMN). High profit potential, but steepest downside risk.") },
            { "edu_t2", ("3. Event-Driven Market", "3. Event-Driven Market") },
            { "edu_b2", ("Harga kripto di Lootopia dipicu oleh berita dan kejadian dunia (event-driven pricing), seperti selesainya quest penambangan, penemuan area baru, Boss Dragon dikalahkan, atau koreksi pasar.\n\nSelalu baca ticker berita di bagian kanan atas layar sebelum memutuskan membeli, menahan, atau menjual aset.", "Crypto prices in Lootopia respond to world news and events (event-driven pricing), such as completed mining quests, newly discovered areas, Boss Dragon defeats, or market corrections.\n\nAlways check the Market News ticker at the top right before deciding to buy, hold, or sell.") },
            { "edu_t3", ("4. Manajemen Modal & Target 2.000 LMN", "4. Capital Management & 2,000 LMN Goal") },
            { "edu_b3", ("Target kemenangan Lootopia adalah mengumpulkan minimal 2.000 Lumen aktual di Dompet Digital!\n• Average Buy Price: Harga rata-rata pembelian aset Anda.\n• Unrealized P/L: Potensi untung/rugi selama aset masih disimpan (belum dihitung ke target kemenangan).\n• Realized P/L: Untung/rugi nyata yang masuk ke saldo Lumen saat aset dijual kembali.", "Your victory goal in Lootopia is to hold at least 2,000 realized Lumen in your Digital Wallet!\n• Average Buy Price: Your average purchase price per unit.\n• Unrealized P/L: Paper profit/loss while holding (not counted toward the victory goal).\n• Realized P/L: Actual profit/loss converted into Lumen when you sell.") },

            // Pause, Victory & Game Over
            { "pause_title", ("GAME DIJEDA", "GAME PAUSED") },
            { "gameover_title", ("PERMAINAN BERAKHIR", "GAME OVER") },
            { "gameover_summary", ("<b>Petualanganmu telah berakhir.</b>\nSeluruh 3 nyawa Julian telah habis sebelum mencapai target {0:N0} Lumen.\n\nTotal Lumen Terkumpul: <b>{1:0.00} LMN</b>\nKurang <b>{2:0.00} LMN</b> untuk mencapai target kemenangan.", "<b>Your adventure has come to an end.</b>\nAll 3 of Julian's lives were lost before reaching the {0:N0} Lumen target.\n\nTotal Lumen Collected: <b>{1:0.00} LMN</b>\nShort by <b>{2:0.00} LMN</b> to reach the victory goal.") },
            { "btn_retry", ("Coba Lagi", "Retry") },
            { "victory_title", ("KEMENANGAN!", "VICTORY!") },
            { "victory_summary", ("<b>Selamat! Kamu menaklukkan dungeon & mencapai target finansial!</b>\nTotal Lumen: <b>{0:0.00} / {1:N0} LMN</b>   •   Dungeon/Boss: <b>{2}/{3}</b>\nMonster Dikalahkan: <b>{4}</b>   •   Combat/Dungeon: <b>{5:0.00} LMN</b> ({6:0}%)\nTrading Realized P/L: <b>{7:+0.00;-0.00;0.00} LMN</b>", "<b>Congratulations! You conquered the dungeons & hit your financial goal!</b>\nTotal Lumen: <b>{0:0.00} / {1:N0} LMN</b>   •   Dungeon/Boss: <b>{2}/{3}</b>\nMonsters Defeated: <b>{4}</b>   •   Combat/Dungeon: <b>{5:0.00} LMN</b> ({6:0}%)\nTrading Realized P/L: <b>{7:+0.00;-0.00;0.00} LMN</b>") },
            { "victory_need_dungeon", ("Saldo 2.000 LMN tercapai! Selesaikan Dungeon & kalahkan Boss Dragon ({0}/{1}) untuk menang!", "2,000 LMN reached! Clear all Dungeons & defeat Boss Dragon ({0}/{1}) to win!") },
            { "hud_dungeon_progress", ("Dungeon: D1 {0}  •  D2 {1}  •  Boss {2}  |  {3:0}/{4:0} LMN", "Dungeon: D1 {0}  •  D2 {1}  •  Boss {2}  |  {3:0}/{4:0} LMN") },
            { "wallet_income_breakdown", ("<b>Sumber Pendapatan:</b>  Combat & Dungeon: <b>{0:0.00} LMN</b> ({1:0}%)   •   Trading P/L: <b>{2:+0.00;-0.00;0.00} LMN</b>   •   Total Fee: <b>{3:0.00} LMN</b>", "<b>Income Sources:</b>  Combat & Dungeon: <b>{0:0.00} LMN</b> ({1:0}%)   •   Trading P/L: <b>{2:+0.00;-0.00;0.00} LMN</b>   •   Total Fees: <b>{3:0.00} LMN</b>") },
            { "tx_d1_clear_desc", ("Bonus Bersihkan Reruntuhan Kota", "Downtown Ruins Clear Bonus") },
            { "tx_d2_clear_desc", ("Bonus Bersihkan Lorong Midtown", "Midtown Alley Clear Bonus") },
            { "tx_boss_clear_desc", ("Bonus Kalahkan Boss Dragon", "Boss Dragon Defeat Bonus") },
            { "notify_d1_cleared", ("Reruntuhan Kota selesai! Bonus +{0:0} LMN!", "Downtown Ruins cleared! Bonus +{0:0} LMN!") },
            { "notify_d2_cleared", ("Lorong Midtown selesai! Bonus +{0:0} LMN!", "Midtown Alley cleared! Bonus +{0:0} LMN!") },
            { "notify_boss_cleared", ("Boss Dragon dikalahkan! Bonus +{0:0} LMN!", "Boss Dragon defeated! Bonus +{0:0} LMN!") },
            { "tx_bought_crypto_fee", ("Beli {0:0.##} {1} ({2:0.00} LMN + fee {3:0.00}).", "Bought {0:0.##} {1} ({2:0.00} LMN + fee {3:0.00}).") },
            { "tx_sold_crypto_fee", ("Jual {0:0.##} {1} (+{2:0.00} bersih, fee {3:0.00}, P/L {4:+0.00;-0.00;0.00}).", "Sold {0:0.##} {1} (+{2:0.00} net, fee {3:0.00}, P/L {4:+0.00;-0.00;0.00}).") },

            // Transactions, Notifications & Validation
            { "tx_init", ("Saldo awal dompet digital", "Initial digital wallet balance") },
            { "tx_blocked", ("Transaksi tidak dapat dilakukan saat permainan berhenti.", "Transactions are unavailable while the game is not active.") },
            { "tx_busy", ("Transaksi sedang diproses.", "Transaction is being processed.") },
            { "tx_invalid_qty", ("Jumlah transaksi tidak valid.", "Invalid transaction quantity.") },
            { "tx_not_enough_mat", ("Material tidak cukup ({0} tersedia).", "Not enough materials ({0} available).") },
            { "tx_inv_err", ("Gagal mengurangi inventory.", "Failed to update inventory.") },
            { "tx_sold_mat", ("Terjual {0}x {1} (+{2:0.##} LMN)", "Sold {0}x {1} (+{2:0.##} LMN)") },
            { "tx_sold_all_mat", ("Semua material terjual! +{0:0.##} LMN", "All materials sold! +{0:0.##} LMN") },
            { "tx_insufficient_bal", ("Saldo Lumen tidak cukup! Butuh {0:0.00} LMN.", "Insufficient Lumen balance! Need {0:0.00} LMN.") },
            { "tx_bought_crypto", ("Berhasil membeli {0:0.##} {1} senilai {2:0.00} LMN.", "Bought {0:0.##} {1} for {2:0.00} LMN.") },
            { "tx_not_enough_crypto", ("Kepemilikan {0} tidak cukup ({1:0.##} tersedia).", "Not enough {0} holdings ({1:0.##} available).") },
            { "tx_sold_crypto", ("Berhasil menjual {0:0.##} {1} (+{2:0.00} LMN, P/L {3:+0.00;-0.00;0.00}).", "Sold {0:0.##} {1} (+{2:0.00} LMN, P/L {3:+0.00;-0.00;0.00}).") },
            { "notify_respawn", ("Julian bangkit kembali! Sisa nyawa: {0}/{1}", "Julian respawned! Remaining lives: {0}/{1}") },
            { "notify_retry", ("Petualangan baru dimulai! Target: 2.000 Lumen.", "New adventure started! Goal: 2,000 Lumen.") },
            { "notify_market_prefix", ("[PASAR] {0}", "[MARKET] {0}") },

            // Economy Sinks & Merchant Shop Tabs
            { "merch_tab_sell", ("Jual Material", "Sell Materials") },
            { "merch_tab_shop", ("Toko & Upgrade", "Shop & Upgrades") },
            { "sink_weapon_title", ("Upgrade Senjata — Tier {0}/{1}", "Weapon Upgrade — Tier {0}/{1}") },
            { "sink_weapon_desc", ("Basic Attack: <b>{0} → {1} DMG</b>   •   Power Strike (3x): <b>{2} → {3} DMG</b>", "Basic Attack: <b>{0} → {1} DMG</b>   •   Power Strike (3x): <b>{2} → {3} DMG</b>") },
            { "sink_weapon_desc_max", ("Senjata maksimal! Basic: <b>{0} DMG</b>  •  Power Strike: <b>{1} DMG</b>", "Weapon maxed! Basic: <b>{0} DMG</b>  •  Power Strike: <b>{1} DMG</b>") },
            { "sink_upgrade_btn", ("Upgrade ({0:0} LMN)", "Upgrade ({0:0} LMN)") },
            { "sink_weapon_max", ("Senjata sudah mencapai tier maksimal!", "Weapon is already at max tier!") },
            { "sink_weapon_bought", ("Senjata naik ke Tier {0}! Basic {1} DMG • Power Strike {2} DMG.", "Weapon upgraded to Tier {0}! Basic {1} DMG • Power Strike {2} DMG.") },
            { "sink_potion_title", ("Health Potion ({0}/{1})", "Health Potion ({0}/{1})") },
            { "sink_potion_desc", ("Pulihkan <b>+{0} HP</b> (maks 7 HP). Tekan <b>[R]</b> saat bertarung.", "Restore <b>+{0} HP</b> (max 7 HP). Press <b>[R]</b> in combat.") },
            { "sink_potion_buy", ("Beli ({0:0} LMN)", "Buy ({0:0} LMN)") },
            { "sink_potion_use", ("Pakai [R]", "Use [R]") },
            { "sink_potion_full", ("Potion penuh ({0}/{0})!", "Potions full ({0}/{0})!") },
            { "sink_potion_none", ("Tidak ada Health Potion. Beli di Merchant!", "No Health Potions left. Buy at Merchant!") },
            { "sink_potion_hp_full", ("HP Julian sudah penuh (7/7)!", "Julian's HP is already full (7/7)!") },
            { "sink_potion_bought", ("Membeli Health Potion ({0}/{1}).", "Bought Health Potion ({0}/{1}).") },
            { "sink_potion_used", ("Minum Potion +{0} HP ({1}/{2}) • Sisa: {3}", "Used Potion +{0} HP ({1}/{2}) • Left: {3}") },
            { "sink_seal_title", ("Segel Arena Boss", "Boss Arena Seal") },
            { "sink_seal_desc_locked", ("Membuka gerbang transisi menuju <b>Boss Dragon</b> setelah D1 & D2 selesai.", "Unlocks transition gate to <b>Boss Dragon</b> once D1 & D2 are cleared.") },
            { "sink_seal_desc_ready", ("<b>Terbuka!</b> Selesaikan D1 & D2 lalu masuk arena Boss tanpa reload.", "<b>Unlocked!</b> Clear D1 & D2 to enter Boss Arena seamlessly.") },
            { "sink_seal_buy", ("Buka ({0:0} LMN)", "Unlock ({0:0} LMN)") },
            { "sink_seal_owned", ("Segel Arena Boss sudah terbuka!", "Boss Arena Seal is already unlocked!") },
            { "sink_seal_bought", ("Segel Arena Boss dibeli! Selesaikan D1 & D2 untuk masuk.", "Boss Arena Seal unlocked! Clear D1 & D2 to enter.") },
            { "sink_seal_ready_now", ("Segel terbuka! Klik 'Masuk Boss Arena' untuk mulai!", "Seal unlocked! Click 'Enter Boss Arena' to begin!") },
            { "sink_enter_boss", ("Masuk Boss Arena", "Enter Boss Arena") },
            { "hud_potion_chip", ("[R] Potion: {0}/{1}  |  Tier {2}", "[R] Potion: {0}/{1}  |  Tier {2}") },

            // Boss Phase Transition & Intro
            { "notify_boss_seal_needed", ("D1 & D2 selesai! Beli Segel Arena Boss ({0:0} LMN) di Merchant → Toko & Upgrade.", "D1 & D2 cleared! Buy Boss Arena Seal ({0:0} LMN) in Merchant → Shop & Upgrades.") },
            { "boss_tr_already", ("Boss Phase sudah aktif!", "Boss Phase is already active!") },
            { "boss_tr_defeated", ("Boss Dragon sudah dikalahkan!", "Boss Dragon is already defeated!") },
            { "boss_tr_need_dungeons", ("Selesaikan Dungeon 1 & 2 terlebih dahulu ({0}/{1}).", "Clear Dungeon 1 & 2 first ({0}/{1}).") },
            { "boss_tr_starting", ("Memasuki Arena Boss...", "Entering Boss Arena...") },
            { "boss_intro_title", ("BOSS PHASE — DRAGON", "BOSS PHASE — DRAGON") },
            { "boss_intro_sub", ("Penjaga Gerbang Timur Bangkit! Bersiaplah, Julian!", "Guardian of the East Gate Awakens! Prepare yourself, Julian!") },
            { "boss_fight_start", ("Pertarungan Boss dimulai! Gunakan Dash [Shift] & Power Strike [Q]!", "Boss fight started! Use Dash [Shift] & Power Strike [Q]!") },
            { "wallet_income_breakdown_v2", ("<b>Ekonomi:</b>  Combat: <b>{0:0.00} LMN</b> ({1:0}%)  •  Trading P/L: <b>{2:+0.00;-0.00;0.00}</b>  •  Fee: <b>{3:0.00}</b>  •  Belanja: <b>{4:0.00}</b>", "<b>Economy:</b>  Combat: <b>{0:0.00} LMN</b> ({1:0}%)  •  Trading P/L: <b>{2:+0.00;-0.00;0.00}</b>  •  Fees: <b>{3:0.00}</b>  •  Spent: <b>{4:0.00}</b>") },

            // Controller / Gamepad Support, Dynamic Prompts & Settings
            { "settings_tab_general", ("Audio & Bahasa", "Audio & Language") },
            { "settings_tab_main_general", ("Audio & Tampilan", "Audio & Display") },
            { "settings_tab_controller", ("Controller", "Controller") },
            { "pad_status_connected", ("Controller: <b>{0}</b> (Siap)", "Controller: <b>{0}</b> (Ready)") },
            { "pad_status_none", ("Controller: <b>Tidak Terhubung</b> (Hot-plug aktif)", "Controller: <b>Not Connected</b> (Hot-plug ready)") },
            { "pad_vibration_on", ("Getaran (Vibration): AKTIF", "Vibration: ON") },
            { "pad_vibration_off", ("Getaran (Vibration): NONAKTIF", "Vibration: OFF") },
            { "pad_deadzone", ("Deadzone: {0}%", "Deadzone: {0}%") },
            { "pad_sensitivity", ("Sensitivitas: {0}%", "Sensitivity: {0}%") },
            { "pad_act_jump", ("Lompat", "Jump") },
            { "pad_act_attack", ("Serang / Interaksi", "Attack / Interact") },
            { "pad_act_power", ("Power Strike", "Power Strike") },
            { "pad_act_dash", ("Dash", "Dash") },
            { "pad_rebind_fmt", ("{0}: [{1}]", "{0}: [{1}]") },
            { "pad_rebinding_wait", ("{0}: Tekan tombol...", "{0}: Press button...") },
            { "pad_reset_btn", ("Reset Kontrol Controller", "Reset Controller Bindings") },
            { "pad_reset_done", ("Kontrol controller dikembalikan ke default.", "Controller bindings restored to default.") },
            { "hud_controls_hint_pad", ("L-Stick/D-Pad: Jalan   {0}: Lompat   {1}/{2}: Serang   {3}: Power Strike   {4}: Dash   {5}: Potion   {6}/{7}: Menu   {8}: Pause", "L-Stick/D-Pad: Move   {0}: Jump   {1}/{2}: Attack   {3}: Power Strike   {4}: Dash   {5}: Potion   {6}/{7}: Menus   {8}: Pause") },
            { "hud_potion_chip_pad", ("[{0}] Potion: {1}/{2}  |  Tier {3}", "[{0}] Potion: {1}/{2}  |  Tier {3}") },
            { "hud_btn_inventory_pad", ("Toko", "Shop") },
            { "hud_btn_exchange_pad", ("Exchange", "Exchange") },
            { "hud_btn_edu_pad", ("Edukasi", "Guide") },
            { "hud_btn_pause_pad", ("Pause [{0}]", "Pause [{0}]") },
            { "dlg_close_pad", ("Tutup [{0}]", "Close [{0}]") },
            { "modal_pad_footer", ("[{0}] Pilih   •   [{1}] Kembali   •   [{2}/{3}] Ganti Menu", "[{0}] Confirm   •   [{1}] Back   •   [{2}/{3}] Switch Menu") },
            { "modal_pad_footer_sub", ("[{0}] Pilih   •   [{1}] Kembali   •   [{2}/{3}] Ganti Menu   •   [{4}/{5}] Sub-Tab", "[{0}] Confirm   •   [{1}] Back   •   [{2}/{3}] Switch Menu   •   [{4}/{5}] Sub-Tab") },
            { "menu_pad_footer", ("D-Pad / L-Stick: Navigasi   •   [{0}] Pilih   •   [{1}] Kembali", "D-Pad / L-Stick: Navigate   •   [{0}] Confirm   •   [{1}] Back") },

            // Offline Leaderboard & Player Nickname Modal
            { "lb_title", ("OFFLINE LEADERBOARD", "OFFLINE LEADERBOARD") },
            { "lb_col_rank", ("Rank", "Rank") },
            { "lb_col_nick", ("Nickname", "Nickname") },
            { "lb_col_lumen", ("Final Lumen", "Final Lumen") },
            { "lb_empty", ("Offline Leaderboard masih kosong.\nSelesaikan satu permainan untuk mencatat skor!", "Offline Leaderboard is empty.\nComplete a run to record your score!") },
            { "lb_reset_btn", ("RESET LEADERBOARD", "RESET LEADERBOARD") },
            { "lb_reset_title", ("RESET LEADERBOARD", "RESET LEADERBOARD") },
            { "lb_reset_body", ("Hapus seluruh data Offline Leaderboard lokal?\nSave data dan pengaturan game tidak akan terhapus.", "Clear all local Offline Leaderboard records?\nGameplay save data and settings will not be affected.") },
            { "nick_title", ("MASUKKAN NICKNAME", "ENTER NICKNAME") },
            { "nick_subtitle", ("Nama ini ditampilkan pada Offline Leaderboard berdasarkan Final Lumen Balance.", "This name appears on the Offline Leaderboard based on Final Lumen Balance.") },
            { "nick_placeholder", ("Ketik nickname (3–16 karakter)...", "Type nickname (3–16 chars)...") },
            { "nick_start_btn", ("MULAI", "START") },
            { "nick_err_empty", ("Nickname tidak boleh kosong.", "Nickname cannot be empty.") },
            { "nick_err_short", ("Nickname minimal 3 karakter.", "Nickname must be at least 3 characters.") },
            { "nick_err_long", ("Nickname maksimal 16 karakter.", "Nickname must be at most 16 characters.") },
            { "nick_err_chars", ("Gunakan huruf, angka, spasi, '_' atau '-'.", "Use only letters, numbers, spaces, '_' or '-'.") },
            { "credits_body_real", ("<b>LOOTOPIA</b>\n2D Urban Action Platformer & Crypto Literacy Game\n\n<b>Pengembang:</b> Tim PBLTP Lootopia\n<b>Engine:</b> Unity 6 (URP 2D) & TextMeshPro SDF\n<b>Audio UI:</b> Assets/Audio/SFX/SFX UI.wav\n<b>Visual:</b> Lootopia Pixel Art City & Pocket GUI Assets\n\nTerima kasih telah bermain Lootopia!", "<b>LOOTOPIA</b>\n2D Urban Action Platformer & Crypto Literacy Game\n\n<b>Developer:</b> PBLTP Lootopia Team\n<b>Engine:</b> Unity 6 (URP 2D) & TextMeshPro SDF\n<b>UI Audio:</b> Assets/Audio/SFX/SFX UI.wav\n<b>Visuals:</b> Lootopia Pixel Art City & Pocket GUI Assets\n\nThank you for playing Lootopia!") },

            // Boss Arena Gate & Boss Arena Key
            { "boss_gate_title", ("GERBANG ARENA BOSS", "BOSS ARENA GATE") },
            { "boss_gate_item_name", ("Kunci Arena Boss (Boss Arena Key)", "Boss Arena Key") },
            { "boss_gate_desc", ("Beli kunci ini satu kali untuk membuka akses permanen ke Arena Boss Naga. Kunci hanya digunakan untuk membuka gerbang arena.", "Purchase this key once to permanently unlock the Dragon Boss Arena. The key is consumed solely to open the arena gate.") },
            { "boss_gate_price", ("Harga: <b>{0:0} LMN</b>   |   Saldo Anda: <b>{1:0.00} LMN</b>", "Price: <b>{0:0} LMN</b>   |   Your Balance: <b>{1:0.00} LMN</b>") },
            { "boss_gate_buy_btn", ("Beli & Buka ({0:0} LMN)", "Buy & Unlock ({0:0} LMN)") },
            { "boss_gate_cancel_btn", ("Batal", "Cancel") },
            { "boss_gate_unlocked", ("Gerbang Arena Boss terbuka permanen! Masuk ke arena untuk menghadapi Boss Naga.", "Boss Arena Gate permanently unlocked! Enter the arena to face the Dragon Boss.") },
            { "boss_gate_locked_hint", ("Gerbang terkunci! Tekan [E] untuk membeli Boss Arena Key ({0:0} LMN).", "Gate locked! Press [E] to buy the Boss Arena Key ({0:0} LMN).") },
            { "boss_gate_prompt", ("[E] Kunci Arena Boss ({0:0} LMN)", "[E] Boss Arena Key ({0:0} LMN)") },

            // Shop System (SELL & UPGRADE / BUY) & Dragonseal Key
            { "shop_title", ("TOKO LOOTOPIA", "LOOTOPIA SHOP") },
            { "shop_tab_sell", ("JUAL MATERIAL", "SELL") },
            { "shop_tab_upgrade_buy", ("UPGRADE / BELI", "UPGRADE / BUY") },
            { "shop_wallet_bar", ("Saldo: <b>{0:0.00} LMN</b>", "Wallet: <b>{0:0.00} LMN</b>") },
            { "shop_sell_qty_btn", ("Jual ({0})  +{1:0.##} LMN", "Sell ({0})  +{1:0.##} LMN") },
            { "shop_sell_none_btn", ("Stok Kosong", "Out of Stock") },
            { "shop_sell_all_btn", ("Jual Semua Material", "Sell All Materials") },
            { "shop_key_name", ("Dragonseal Key", "Dragonseal Key") },
            { "shop_key_desc", ("Kunci khusus untuk membuka gerbang Boss Arena. Digunakan sekali pada gerbang Boss Arena untuk run ini.", "Special key to unlock the Boss Arena gate. Consumed once at the Boss Arena gate for this run.") },
            { "shop_key_status_none", ("Status: Belum Dimiliki  •  Harga: 150 LMN", "Status: Not Owned  •  Price: 150 LMN") },
            { "shop_key_status_owned", ("Status: DIMILIKI — Gunakan di Gerbang Boss Arena [E]", "Status: OWNED — Use at Boss Arena Gate [E]") },
            { "shop_key_status_unlocked", ("Status: Boss Arena Sudah Terbuka (Run Ini)", "Status: Boss Arena Unlocked (This Run)") },
            { "shop_key_buy_btn", ("Beli ({0:0} LMN)", "Buy ({0:0} LMN)") },
            { "shop_key_owned_btn", ("Dimiliki", "Owned") },
            { "shop_key_unlocked_btn", ("Terbuka", "Unlocked") },
            { "shop_key_bought", ("Dragonseal Key dibeli! Bawa ke Gerbang Boss Arena dan tekan [E] untuk membuka.", "Dragonseal Key purchased! Bring it to the Boss Arena Gate and press [E] to unlock.") },
            { "shop_key_owned_msg", ("Anda sudah memiliki Dragonseal Key. Gunakan di Gerbang Boss Arena!", "You already own the Dragonseal Key. Use it at the Boss Arena Gate!") },
            { "shop_key_already_unlocked", ("Boss Arena sudah terbuka untuk run ini.", "Boss Arena is already unlocked for this run.") },
            { "shop_weapon_name", ("Upgrade Senjata", "Weapon Upgrade") },
            { "shop_weapon_desc", ("Level Saat Ini: Tier {0}/{1} ({2} DMG)  →  Berikutnya: Tier {3}/{1} ({4} DMG, Power Strike {5} DMG)", "Current: Tier {0}/{1} ({2} DMG)  →  Next: Tier {3}/{1} ({4} DMG, Power Strike {5} DMG)") },
            { "shop_weapon_desc_max", ("Level Maksimal Tercapai: Tier {0}/{0} ({1} DMG, Power Strike {2} DMG)", "Max Level Reached: Tier {0}/{0} ({1} DMG, Power Strike {2} DMG)") },
            { "shop_weapon_upgrade_btn", ("Upgrade ({0:0} LMN)", "Upgrade ({0:0} LMN)") },
            { "shop_weapon_max_btn", ("MAX", "MAX") },
            { "shop_potion_name", ("Health Potion (+{0} HP)", "Health Potion (+{0} HP)") },
            { "shop_potion_desc", ("Memulihkan +{0} HP saat digunakan [R]. Dimiliki: {1}/{2}", "Restores +{0} HP when used [R]. Owned: {1}/{2}") },
            { "shop_potion_buy_btn", ("Beli ({0:0} LMN)", "Buy ({0:0} LMN)") },
            { "shop_potion_use_btn", ("Pakai [R]", "Use [R]") },
            { "boss_gate_need_key", ("Gerbang Boss Arena terkunci! Beli Dragonseal Key ({0:0} LMN) di Toko [I] → UPGRADE / BELI.", "Boss Arena Gate is locked! Buy Dragonseal Key ({0:0} LMN) in Shop [I] → UPGRADE / BUY.") },
            { "boss_gate_has_key_hint", ("Anda membawa Dragonseal Key! Tekan [E] untuk membuka Gerbang Boss Arena.", "You carry the Dragonseal Key! Press [E] to unlock the Boss Arena Gate.") },
            { "boss_gate_prompt_use_key", ("[E] Gunakan Dragonseal Key", "[E] Use Dragonseal Key") },
            { "boss_gate_prompt_need_key", ("Terkunci — Beli Dragonseal Key di Toko [I]", "Locked — Buy Dragonseal Key in Shop [I]") },

            // In-Game Phone UI
            { "phone_app_shop", ("Toko", "Shop") },
            { "phone_app_wallet", ("Wallet", "Wallet") },
            { "phone_app_exchange", ("Exchange", "Exchange") },
            { "phone_app_guide", ("Panduan", "Guide") },
            { "phone_app_settings", ("Setelan", "Settings") },
            { "phone_app_pause", ("Pause", "Pause") },
            { "phone_back", ("KEMBALI", "BACK") }
        };
    }
}
