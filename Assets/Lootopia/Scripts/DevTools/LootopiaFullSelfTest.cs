using System.Collections;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Lootopia
{
    public class LootopiaFullSelfTest : MonoBehaviour
    {
        private int passed;
        private int total;

        private void Start()
        {
            StartCoroutine(RunAllTests());
        }

        private IEnumerator RunAllTests()
        {
            yield return new WaitForSeconds(0.3f);

            var gsm = GameStateManager.Instance;
            var player = FindFirstObjectByType<PlayerController2D>();
            var combat = FindFirstObjectByType<PlayerCombat>();
            var health = FindFirstObjectByType<PlayerHealth>();
            var merchant = FindFirstObjectByType<MerchantNPC>();
            var camFollow = FindFirstObjectByType<CameraFollow2D>();
            var ui = FindFirstObjectByType<LootopiaUIManager>();
            var enemies = FindObjectsByType<EnemyController2D>(FindObjectsSortMode.None);

            // 1. Core Systems Present
            bool t1 = gsm != null && player != null && combat != null && health != null && merchant != null && camFollow != null && ui != null;
            Record("CoreSystemsReady", t1, $"gsm={gsm != null}, player={player != null}, combat={combat != null}, merchant={merchant != null}, cam={camFollow != null}, ui={ui != null}");

            // 2. Continuous Ground & Zero Floating Platforms / Vertical Obstacles
            bool noPlatObj = GameObject.Find("Platforms") == null;
            bool noEffectors = FindObjectsByType<PlatformEffector2D>(FindObjectsSortMode.None).Length == 0;
            var groundTm = GameObject.Find("Ground")?.GetComponent<Tilemap>();
            int missingGroundTiles = 0;
            int overheadTiles = 0;
            if (groundTm != null)
            {
                for (int x = 0; x < 160; x++)
                {
                    if (!groundTm.HasTile(new Vector3Int(x, 0, 0))) missingGroundTiles++;
                    for (int y = 1; y <= 10; y++)
                    {
                        if (groundTm.HasTile(new Vector3Int(x, y, 0))) overheadTiles++;
                    }
                }
            }
            bool t2 = noPlatObj && noEffectors && groundTm != null && missingGroundTiles == 0 && overheadTiles == 0;
            Record("ContinuousGroundNoFloatingPlatforms", t2, $"noPlatforms={noPlatObj}, noEffectors={noEffectors}, missingGround={missingGroundTiles}, overheadTiles={overheadTiles}");

            // 3. Horizontal Movement Left & Right on Ground Plane
            float x0 = player.transform.position.x;
            float yStart = player.transform.position.y;
            player.SetAutomatedInput(1f, false, false, false);
            yield return new WaitForSeconds(0.8f);
            float dxRight = player.transform.position.x - x0;
            bool facedRight = player.FacingRight;

            float xMid = player.transform.position.x;
            player.SetAutomatedInput(-1f, false, false, false);
            yield return new WaitForSeconds(0.5f);
            float dxLeft = player.transform.position.x - xMid;
            bool facedLeft = !player.FacingRight;
            player.SetAutomatedInput(0f, false, false, false);
            yield return new WaitForSeconds(0.15f);
            float yAfterMove = player.transform.position.y;
            player.ClearAutomatedInput();

            bool t3 = dxRight > 2.5f && facedRight && dxLeft < -1.0f && facedLeft && player.IsGrounded && Mathf.Abs(yAfterMove - (-0.5f)) < 0.2f;
            Record("HorizontalMovementLeftRight", t3, $"dxR={dxRight:F2}, dxL={dxLeft:F2}, grounded={player.IsGrounded}, y={yAfterMove:F2} (start {yStart:F2})");

            // 4. All Characters (Julian & 4 Enemy Types on Road Plane -0.50; Merchant at Sidewalk Stall +1.00)
            bool hasSlime = false, hasDamin = false, hasGoblin = false, hasDragon = false;
            bool allGroundedPlane = Mathf.Abs(player.transform.position.y - (-0.5f)) < 0.25f &&
                                    Mathf.Abs(merchant.transform.position.y - 1.0f) < 0.25f;
            bool allCharLayer = player.GetComponent<SpriteRenderer>().sortingLayerName == "Characters" &&
                                merchant.GetComponent<SpriteRenderer>().sortingLayerName == "Characters";
            EnemyController2D targetSlime = null;
            foreach (var e in enemies)
            {
                if (e.Type == EnemyType.Slime) { hasSlime = true; if (targetSlime == null) targetSlime = e; }
                if (e.Type == EnemyType.Damin) hasDamin = true;
                if (e.Type == EnemyType.Goblin) hasGoblin = true;
                if (e.Type == EnemyType.Dragon) hasDragon = true;

                float ey = e.transform.position.y;
                if (ey < -0.75f || ey > 0.65f) allGroundedPlane = false;
                if (e.GetComponent<SpriteRenderer>().sortingLayerName != "Characters") allCharLayer = false;
            }
            bool t4 = hasSlime && hasDamin && hasGoblin && hasDragon && allGroundedPlane && allCharLayer;
            Record("AllCharactersOnGroundPlane", t4, $"enemies={enemies.Length}, types=4, onRoadPlane={allGroundedPlane}, charLayer={allCharLayer}");

            // 5. Camera Horizontal Smooth Follow
            yield return new WaitForSeconds(0.25f);
            float camX = camFollow.transform.position.x;
            float expX = camFollow.GetClampedDesiredPosition().x;
            float camDiff = Mathf.Abs(camX - expX);
            bool t5 = camDiff < 1.5f;
            Record("CameraHorizontalFollow", t5, $"camX={camX:F2}, expX={expX:F2}, camY={camFollow.transform.position.y:F2}, diff={camDiff:F2}");

            // 6. Combat: Attack, Damage, Kill & Loot Pickup on Ground Plane
            bool t6 = false;
            string combatInfo = "no slime found";
            if (targetSlime != null)
            {
                var rb = player.GetComponent<Rigidbody2D>();
                player.transform.position = new Vector3(targetSlime.transform.position.x - 1.15f, -0.5f, 0f);
                rb.position = player.transform.position;
                rb.linearVelocity = Vector2.zero;
                player.SetAutomatedInput(1f, false, false, false);
                yield return new WaitForFixedUpdate();
                player.SetAutomatedInput(0f, false, false, false);
                player.transform.position = new Vector3(targetSlime.transform.position.x - 1.15f, -0.5f, 0f);
                rb.position = player.transform.position;
                yield return new WaitForFixedUpdate();

                int hpBefore = targetSlime.CurrentHp;
                int hits1 = combat.TriggerAutomatedAttack();
                int hpAfter1 = targetSlime.CurrentHp;
                yield return new WaitForSeconds(0.15f);

                player.transform.position = new Vector3(targetSlime.transform.position.x - 1.15f, -0.5f, 0f);
                rb.position = player.transform.position;
                yield return new WaitForFixedUpdate();
                combat.TriggerAutomatedAttack();

                yield return new WaitForSeconds(0.8f);
                int gelCount = gsm.Inventory.GetQuantity(ItemId.SlimeGel);
                t6 = hits1 >= 1 && hpAfter1 < hpBefore && targetSlime.IsDead && gelCount >= 1;
                combatInfo = $"hits1={hits1}, hp {hpBefore}->{hpAfter1}, dead={targetSlime.IsDead}, gel={gelCount}";
                player.ClearAutomatedInput();
            }
            Record("CombatKillAndLootPickup", t6, combatInfo);

            // 7. Inventory & Merchant Sell Economy
            float balBefore = gsm.Wallet.LumenBalance;
            int qtyBefore = gsm.Inventory.GetQuantity(ItemId.SlimeGel);
            bool sellOk = gsm.SellMaterial(ItemId.SlimeGel, 1, out string sellMsg);
            bool invalidRejected = !gsm.SellMaterial(ItemId.DragonBlood, 99, out _);
            float balAfter = gsm.Wallet.LumenBalance;
            bool t7 = sellOk && invalidRejected && gsm.Inventory.GetQuantity(ItemId.SlimeGel) == qtyBefore - 1 && balAfter > balBefore;
            Record("InventoryAndMerchantSell", t7, $"bal {balBefore:0.##}->{balAfter:0.##}, msg='{sellMsg}'");

            // 8. Crypto Exchange, Market Event & Portfolio
            var crn = gsm.Market.GetCoin(CryptoSymbol.CRN);
            int histBefore = crn.PriceHistory.Count;
            bool buyOk = gsm.Market.BuyUnits(CryptoSymbol.CRN, 1f, out _);
            bool overBuyRejected = !gsm.Market.BuyUnits(CryptoSymbol.AET, 999f, out _);
            gsm.Market.TriggerMarketTick(true);
            float portVal = gsm.Market.GetTotalPortfolioValue();
            bool sellCryptoOk = gsm.Market.SellUnits(CryptoSymbol.CRN, 0.5f, out _);
            bool t8 = buyOk && overBuyRejected && sellCryptoOk && crn.PriceHistory.Count >= histBefore && portVal > 0f;
            Record("CryptoExchangeAndPortfolio", t8, $"buy={buyOk}, rejectOverBuy={overBuyRejected}, sell={sellCryptoOk}, portVal={portVal:0.00}");

            // 9. Integrated UI Panels, Input Block & Chart
            gsm.UIState.OpenPanel(UIPanelType.Inventory);
            bool blockInv = gsm.UIState.IsGameplayInputBlocked;
            gsm.UIState.OpenPanel(UIPanelType.Merchant);
            gsm.UIState.OpenPanel(UIPanelType.Wallet);
            gsm.UIState.OpenPanel(UIPanelType.Exchange);
            yield return null;
            int chartPts = ui.PriceChart != null ? ui.PriceChart.PointCount : 0;
            gsm.UIState.OpenPanel(UIPanelType.Education);
            gsm.UIState.OpenPanel(UIPanelType.Pause);
            bool isPaused = gsm.UIState.IsPaused && Time.timeScale == 0f;
            gsm.UIState.OpenPanel(UIPanelType.Settings);
            gsm.UIState.CloseAll();
            bool resumed = !gsm.UIState.IsGameplayInputBlocked && Time.timeScale == 1f;
            bool t9 = blockInv && chartPts >= 12 && isPaused && resumed;
            Record("IntegratedUIAndInputBlock", t9, $"blockInv={blockInv}, chartPts={chartPts}, paused={isPaused}, resumed={resumed}");

            // Return Julian cleanly to spawn
            player.Respawn();

            Debug.Log($"[LootopiaFullTest] RESULT {passed}/{total}");
        }

        private void Record(string name, bool ok, string detail)
        {
            total++;
            if (ok)
            {
                passed++;
                Debug.Log($"[LootopiaFullTest] PASS {name} ({detail})");
            }
            else
            {
                Debug.LogError($"[LootopiaFullTest] FAIL {name} ({detail})");
            }
        }
    }
}
