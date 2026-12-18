using UnityEngine;

namespace Lootopia
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class LootPickup : MonoBehaviour
    {
        [SerializeField] private ItemId itemId = ItemId.SlimeGel;
        [SerializeField] private int quantity = 1;
        [SerializeField] private float magnetRadius = 2.6f;
        [SerializeField] private float pickupRadius = 0.85f;
        [SerializeField] private float magnetSpeed = 7.5f;

        private Transform playerTransform;
        private Vector3 velocity;
        private float age;
        private bool collected;

        public ItemId ItemId => itemId;
        public int Quantity => quantity;

        public void Initialize(ItemId id, int qty, Sprite sprite, Vector2 initialVelocity)
        {
            itemId = id;
            quantity = Mathf.Max(1, qty);
            velocity = initialVelocity;
            var sr = GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                if (sprite != null) sr.sprite = sprite;
                sr.sortingLayerName = "Characters";
                sr.sortingOrder = 6;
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

            // Gentle pop & hover physics
            if (age < 0.35f)
            {
                velocity.y -= 12f * Time.deltaTime;
                transform.position += velocity * Time.deltaTime;
            }
            else
            {
                transform.position += new Vector3(0f, Mathf.Sin(age * 4f) * 0.25f * Time.deltaTime, 0f);
            }

            if (playerTransform != null && age > 0.15f)
            {
                if (GameStateManager.Instance != null && GameStateManager.Instance.CurrentState != GameState.Playing)
                {
                    return;
                }
                Vector3 target = playerTransform.position + Vector3.up * 0.7f;
                float dist = Vector2.Distance(transform.position, target);
                if (dist <= pickupRadius)
                {
                    Collect();
                }
                else if (dist <= magnetRadius)
                {
                    transform.position = Vector3.MoveTowards(transform.position, target, magnetSpeed * Time.deltaTime);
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
