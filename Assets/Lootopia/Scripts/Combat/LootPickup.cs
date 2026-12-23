using UnityEngine;

namespace Lootopia
{
    /// <summary>
    /// Grounded physics-driven monster loot drop (Slime Gel, Cursed Eye, Rusty Dagger, Dragon Blood).
    /// Falls naturally under Unity 2D gravity with Continuous collision detection against Ground only,
    /// rests cleanly on the surface without endless bouncing or sinking, and remains smoothly collectible.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class LootPickup : MonoBehaviour
    {
        [SerializeField] private ItemId itemId = ItemId.SlimeGel;
        [SerializeField] private int quantity = 1;
        [SerializeField] private float magnetRadius = 2.6f;
        [SerializeField] private float pickupRadius = 0.85f;
        [SerializeField] private float magnetSpeed = 7.5f;
        [SerializeField] private float dropGravityScale = 2.6f;
        [SerializeField] private float groundColliderRadius = 0.24f;

        private Transform playerTransform;
        private Rigidbody2D rb;
        private CircleCollider2D groundCol;
        private float age;
        private bool collected;
        private bool magnetizing;
        private int groundLayerMask;

        private static PhysicsMaterial2D s_zeroBounceMat;

        public ItemId ItemId => itemId;
        public int Quantity => quantity;
        public bool IsGroundedOnFloor { get; private set; }

        public void Initialize(ItemId id, int qty, Sprite sprite, Vector2 initialVelocity)
        {
            itemId = id;
            quantity = Mathf.Max(1, qty);
            collected = false;
            magnetizing = false;
            age = 0f;

            var sr = GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                if (sprite != null) sr.sprite = sprite;
                sr.sortingLayerName = "Characters";
                sr.sortingOrder = 7;
            }

            int groundLayer = LayerMask.NameToLayer("Ground");
            groundLayerMask = groundLayer >= 0 ? (1 << groundLayer) : ~0;

            // Ensure spawn position is never buried below the ground surface
            Vector3 pos = transform.position;
            RaycastHit2D floorHit = Physics2D.Raycast(pos + Vector3.up * 1.5f, Vector2.down, 12f, groundLayerMask);
            if (floorHit.collider != null && pos.y < floorHit.point.y + groundColliderRadius + 0.08f)
            {
                pos.y = floorHit.point.y + groundColliderRadius + 0.12f;
                transform.position = pos;
            }

            SetupPhysics(initialVelocity);
        }

        private void SetupPhysics(Vector2 initialVelocity)
        {
            if (s_zeroBounceMat == null)
            {
                s_zeroBounceMat = new PhysicsMaterial2D("LootDropNoBounce")
                {
                    friction = 0.85f,
                    bounciness = 0f
                };
            }

            rb = GetComponent<Rigidbody2D>();
            if (rb == null) rb = gameObject.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = dropGravityScale;
            rb.freezeRotation = true;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.linearDamping = 0.8f;
            rb.sharedMaterial = s_zeroBounceMat;

            groundCol = GetComponent<CircleCollider2D>();
            if (groundCol == null) groundCol = gameObject.AddComponent<CircleCollider2D>();
            groundCol.isTrigger = false;
            groundCol.radius = groundColliderRadius;
            groundCol.sharedMaterial = s_zeroBounceMat;

            // Collide strictly with Ground so dropped loot never pushes Julian or monsters
            int groundLayer = LayerMask.NameToLayer("Ground");
            if (groundLayer >= 0)
            {
                groundCol.includeLayers = 1 << groundLayer;
                groundCol.excludeLayers = ~(1 << groundLayer);
            }

            // Controlled small pop impulse so item arcs gently and settles naturally on the floor
            Vector2 clampedVel = new Vector2(
                Mathf.Clamp(initialVelocity.x, -1.8f, 1.8f),
                Mathf.Clamp(initialVelocity.y, 1.5f, 4.2f));
            rb.linearVelocity = clampedVel;
        }

        private void FixedUpdate()
        {
            if (collected || rb == null || magnetizing) return;

            // Detect settled ground contact cleanly via short downward circle/ray check
            RaycastHit2D hit = Physics2D.Raycast(transform.position, Vector2.down, groundColliderRadius + 0.10f, groundLayerMask);
            if (hit.collider != null && rb.linearVelocity.y <= 0.15f)
            {
                IsGroundedOnFloor = true;
                // Settle horizontal slide quickly so item rests naturally on the road without rolling away
                rb.linearVelocity = new Vector2(rb.linearVelocity.x * 0.72f, Mathf.Min(0f, rb.linearVelocity.y));
                if (Mathf.Abs(rb.linearVelocity.x) < 0.04f)
                {
                    rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                }
            }
            else
            {
                IsGroundedOnFloor = false;
            }
        }

        private void Update()
        {
            if (collected) return;
            age += Time.deltaTime;

            if (playerTransform == null)
            {
                var ctrl = FindFirstObjectByType<PlayerController2D>();
                if (ctrl != null) playerTransform = ctrl.transform;
            }

            if (playerTransform != null && age > 0.22f)
            {
                if (GameStateManager.Instance != null && GameStateManager.Instance.CurrentState != GameState.Playing)
                {
                    return;
                }

                Vector3 target = playerTransform.position + Vector3.up * 0.65f;
                float dist = Vector2.Distance(transform.position, target);
                if (dist <= pickupRadius)
                {
                    Collect();
                }
                else if (dist <= magnetRadius)
                {
                    magnetizing = true;
                    if (rb != null)
                    {
                        rb.gravityScale = 0f;
                        rb.linearVelocity = Vector2.zero;
                    }
                    transform.position = Vector3.MoveTowards(transform.position, target, magnetSpeed * Time.deltaTime);
                }
                else if (magnetizing)
                {
                    // If player dashed away before pickup, resume natural gravity so item drops back to ground
                    magnetizing = false;
                    if (rb != null) rb.gravityScale = dropGravityScale;
                }
            }
        }

        public void Collect()
        {
            if (collected) return;
            collected = true;

            var gsm = GameStateManager.Instance;
            if (gsm != null && gsm.Inventory != null)
            {
                gsm.Inventory.AddItem(itemId, quantity);
                var info = LootopiaCatalog.GetItem(itemId);
                gsm.Sfx?.Play(SfxType.Pickup);
                gsm.UIState?.Notify($"+{quantity} {info.DisplayName}");
                VfxFactory.SpawnBurst(transform.position, info.Tint, 8, 3f);
            }

            Destroy(gameObject);
        }
    }
}
