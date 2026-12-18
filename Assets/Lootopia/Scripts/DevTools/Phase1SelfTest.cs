using System.Collections;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Lootopia
{
    public class Phase1SelfTest : MonoBehaviour
    {
        private int passed;
        private int total;
        private bool nanDetected;

        private void Start()
        {
            StartCoroutine(RunTests());
        }

        private IEnumerator RunTests()
        {
            var player = GetComponent<PlayerController2D>();
            if (player == null)
            {
                player = FindFirstObjectByType<PlayerController2D>();
            }
            var camFollow = FindFirstObjectByType<CameraFollow2D>();
            var rb = player != null ? player.GetComponent<Rigidbody2D>() : null;

            if (player == null || rb == null)
            {
                Debug.LogError("[Phase1Test] FAIL Setup (PlayerController2D or Rigidbody2D not found)");
                Debug.Log("[Phase1Test] RESULT 0/9");
                yield break;
            }

            try
            {
                // 1. Grounded idle after 1s
                yield return WaitAndCheckNaN(1.0f, player.transform);
                bool t1 = player.IsGrounded && Mathf.Abs(player.Velocity.y) < 0.1f;
                Record("GroundedIdle", t1, $"grounded={player.IsGrounded}, vy={player.Velocity.y:F2}");

                // 2. Move right 1s -> dx > 3 and FacingRight
                float xBeforeRight = player.transform.position.x;
                player.SetAutomatedInput(1f, false, false, false);
                yield return WaitAndCheckNaN(1.0f, player.transform);
                player.SetAutomatedInput(0f, false, false, false);
                float dxRight = player.transform.position.x - xBeforeRight;
                bool t2 = dxRight > 3f && player.FacingRight;
                Record("MoveRight", t2, $"dx={dxRight:F2}, facingRight={player.FacingRight}");

                // 3. Move left 0.5s -> x decreases and !FacingRight
                float xBeforeLeft = player.transform.position.x;
                player.SetAutomatedInput(-1f, false, false, false);
                yield return WaitAndCheckNaN(0.5f, player.transform);
                player.SetAutomatedInput(0f, false, false, false);
                float dxLeft = player.transform.position.x - xBeforeLeft;
                bool t3 = dxLeft < -0.5f && !player.FacingRight;
                Record("MoveLeft", t3, $"dx={dxLeft:F2}, facingRight={player.FacingRight}");

                // Brief settle
                yield return WaitAndCheckNaN(0.25f, player.transform);

                // 4. Jump (1 frame press, held 0.25s) -> maxY - y0 > 2 and grounded within 2s
                float y0 = player.transform.position.y;
                float maxY = y0;
                player.SetAutomatedInput(0f, false, true, true);
                yield return null;
                CheckNaN(player.transform);

                float holdElapsed = 0f;
                while (holdElapsed < 0.25f)
                {
                    player.SetAutomatedInput(0f, false, false, true);
                    maxY = Mathf.Max(maxY, player.transform.position.y);
                    CheckNaN(player.transform);
                    holdElapsed += Time.deltaTime;
                    yield return null;
                }

                player.SetAutomatedInput(0f, false, false, false);
                float landElapsed = 0f;
                while (landElapsed < 2.0f)
                {
                    maxY = Mathf.Max(maxY, player.transform.position.y);
                    CheckNaN(player.transform);
                    if (landElapsed > 0.1f && player.IsGrounded) break;
                    landElapsed += Time.deltaTime;
                    yield return null;
                }
                bool t4 = (maxY - y0) > 2f && player.IsGrounded;
                Record("JumpPhysics", t4, $"gain={maxY - y0:F2}, grounded={player.IsGrounded}");

                // 5. Camera follow clamped X
                bool t5 = false;
                string camInfo = "CameraFollow2D missing";
                if (camFollow != null)
                {
                    yield return WaitAndCheckNaN(0.3f, player.transform);
                    float camX = camFollow.transform.position.x;
                    float expectedX = camFollow.GetClampedDesiredPosition().x;
                    float diff = Mathf.Abs(camX - expectedX);
                    t5 = diff < 1.5f;
                    camInfo = $"camX={camX:F2}, expected={expectedX:F2}, diff={diff:F2}";
                }
                Record("CameraFollowClamped", t5, camInfo);

                // 6. KillY respawn
                Vector3 spawnPos = player.SpawnPoint != null ? player.SpawnPoint.position : Vector3.zero;
                player.transform.position = new Vector3(spawnPos.x, -30f, 0f);
                rb.position = player.transform.position;
                yield return WaitAndCheckNaN(0.5f, player.transform);
                float distToSpawn = Vector2.Distance(player.transform.position, spawnPos);
                bool t6 = distToSpawn < 1.5f;
                Record("KillYRespawn", t6, $"pos={player.transform.position}, spawn={spawnPos}, dist={distToSpawn:F2}");

                // 7. Platform landing
                bool foundPlatform = TryFindClearPlatformSpot(out Vector3 platSpot, out float platTopY);
                bool t7 = false;
                string platInfo = "no clear platform tile found";
                if (foundPlatform)
                {
                    player.transform.position = platSpot + new Vector3(0f, 0.5f, 0f);
                    rb.position = player.transform.position;
                    rb.linearVelocity = Vector2.zero;
                    yield return new WaitForFixedUpdate();

                    float waitPlat = 0f;
                    while (waitPlat < 1.5f)
                    {
                        CheckNaN(player.transform);
                        if (waitPlat > 0.05f && player.IsGrounded) break;
                        waitPlat += Time.deltaTime;
                        yield return null;
                    }
                    yield return new WaitForFixedUpdate();
                    float landedY = player.transform.position.y;
                    t7 = player.IsGrounded && Mathf.Abs(landedY - platTopY) < 0.35f;
                    platInfo = $"grounded={player.IsGrounded}, y={landedY:F2}, platTopY={platTopY:F2}";
                }
                Record("PlatformLanding", t7, platInfo);

                // 8. Drop-through one-way platform (Down + Jump)
                bool t8 = false;
                string dropInfo = "skipped (platform landing failed)";
                if (foundPlatform && t7)
                {
                    player.SetAutomatedInput(0f, true, true, true);
                    yield return null;
                    player.SetAutomatedInput(0f, true, false, false);
                    yield return WaitAndCheckNaN(0.6f, player.transform);
                    player.SetAutomatedInput(0f, false, false, false);
                    float droppedY = player.transform.position.y;
                    t8 = droppedY < platTopY - 0.3f;
                    dropInfo = $"droppedY={droppedY:F2}, platTopY={platTopY:F2}";
                }
                Record("PlatformDropThrough", t8, dropInfo);

                // 9. No NaN in player position throughout
                CheckNaN(player.transform);
                Record("NoNaNPositions", !nanDetected, nanDetected ? "NaN detected" : "clean");
            }
            finally
            {
                player.ClearAutomatedInput();
            }

            Debug.Log($"[Phase1Test] RESULT {passed}/{total}");
        }

        private bool TryFindClearPlatformSpot(out Vector3 worldTopCenter, out float topY)
        {
            worldTopCenter = Vector3.zero;
            topY = 0f;
            var platObj = GameObject.Find("Platforms");
            if (platObj == null) return false;
            var tm = platObj.GetComponent<Tilemap>();
            if (tm == null) return false;

            BoundsInt bounds = tm.cellBounds;
            for (int y = bounds.yMin; y < bounds.yMax; y++)
            {
                for (int x = bounds.xMin; x < bounds.xMax; x++)
                {
                    var cell = new Vector3Int(x, y, 0);
                    if (!tm.HasTile(cell)) continue;
                    if (tm.HasTile(cell + Vector3Int.up) || tm.HasTile(cell + Vector3Int.up * 2)) continue;
                    // Also check left/right neighbor for safe landing margin
                    if (!tm.HasTile(cell + Vector3Int.left) || !tm.HasTile(cell + Vector3Int.right)) continue;

                    Vector3 cellOrigin = tm.CellToWorld(cell);
                    topY = cellOrigin.y + tm.cellSize.y;
                    worldTopCenter = new Vector3(cellOrigin.x + tm.cellSize.x * 0.5f, topY, 0f);
                    return true;
                }
            }
            return false;
        }

        private IEnumerator WaitAndCheckNaN(float seconds, Transform target)
        {
            float elapsed = 0f;
            while (elapsed < seconds)
            {
                CheckNaN(target);
                elapsed += Time.deltaTime;
                yield return null;
            }
        }

        private void CheckNaN(Transform target)
        {
            if (target == null) return;
            Vector3 p = target.position;
            if (float.IsNaN(p.x) || float.IsNaN(p.y) || float.IsNaN(p.z))
            {
                nanDetected = true;
            }
        }

        private void Record(string testName, bool ok, string detail)
        {
            total++;
            if (ok)
            {
                passed++;
                Debug.Log($"[Phase1Test] PASS {testName} ({detail})");
            }
            else
            {
                Debug.LogError($"[Phase1Test] FAIL {testName} ({detail})");
            }
        }
    }
}
