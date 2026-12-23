using UnityEngine;

namespace Lootopia
{
    /// <summary>
    /// Animated pixel-art projectile fired by ranged monsters (Damin Fireball, Boss Dragon Fireball).
    /// Deals single-hit damage on contact, respects gameplay pause/i-frames, and cleans up automatically.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer), typeof(CircleCollider2D))]
    public class EnemyProjectile2D : MonoBehaviour
    {
        private SpriteRenderer sr;
        private Sprite[] frames;
        private float speed;
        private float directionX = 1f;
        private int damage = 1;
        private bool isBossAttack;
        private float lifetime = 2.6f;
        private float animFps = 14f;
        private float elapsed;
        private bool hasHit;

        public bool IsBossProjectile => isBossAttack;
        public int Damage => damage;

        public void Initialize(Sprite[] animFrames, float dirX, float moveSpeed, int dmg, bool bossAttack, float hitRadius = 0.42f, float maxLifetime = 2.6f)
        {
            sr = GetComponent<SpriteRenderer>();
            if (sr == null) sr = gameObject.AddComponent<SpriteRenderer>();
            sr.sortingLayerName = "Characters";
            sr.sortingOrder = 12;

            var col = GetComponent<CircleCollider2D>();
            if (col == null) col = gameObject.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = Mathf.Clamp(hitRadius, 0.20f, 0.85f);

            var rb = GetComponent<Rigidbody2D>();
            if (rb == null) rb = gameObject.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;

            frames = animFrames;
            directionX = dirX >= 0f ? 1f : -1f;
            speed = Mathf.Max(2f, moveSpeed);
            damage = Mathf.Max(1, dmg);
            isBossAttack = bossAttack;
            lifetime = Mathf.Clamp(maxLifetime, 0.6f, 5f);
            elapsed = 0f;
            hasHit = false;

            sr.flipX = directionX < 0f;
            if (frames != null && frames.Length > 0 && frames[0] != null)
            {
                sr.sprite = frames[0];
            }
        }

        private void Update()
        {
            var gsm = GameStateManager.Instance;
            if (gsm != null && gsm.IsGameplayBlocked) return;

            float dt = Time.deltaTime;
            elapsed += dt;
            if (elapsed >= lifetime)
            {
                Destroy(gameObject);
                return;
            }

            transform.position += new Vector3(directionX * speed * dt, 0f, 0f);

            // Enforce Arena boundary on projectiles: normal monster shots cannot enter Boss Arena, Boss shots cannot exit Boss Arena
            if ((!isBossAttack && transform.position.x >= LootopiaRules.BossArenaMinX) ||
                (isBossAttack && transform.position.x < LootopiaRules.BossArenaMinX))
            {
                hasHit = true;
                VfxFactory.SpawnBurst(transform.position, new Color(1f, 0.55f, 0.28f, 1f), 6, 3.2f);
                Destroy(gameObject);
                return;
            }

            if (frames != null && frames.Length > 0 && sr != null)
            {
                int idx = Mathf.FloorToInt(elapsed * animFps) % frames.Length;
                if (frames[idx] != null) sr.sprite = frames[idx];
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (hasHit || other == null) return;
            var gsm = GameStateManager.Instance;
            if (gsm != null && gsm.IsGameplayBlocked) return;

            var ph = other.GetComponent<PlayerHealth>();
            if (ph != null)
            {
                hasHit = true;
                GameStateManager.Instance?.Sfx?.Play(SfxType.FireballHit, isBossAttack ? 0.94f : 0.76f, isBossAttack ? 0.85f : 1.08f);
                ph.TakeDamage(damage, new Vector2(directionX * (isBossAttack ? 7.8f : 5.2f), 4.5f), isBossAttack, canBeParried: isBossAttack);
                VfxFactory.SpawnBurst(transform.position, isBossAttack ? new Color(1f, 0.42f, 0.18f, 1f) : new Color(0.95f, 0.52f, 0.25f, 1f), isBossAttack ? 16 : 10, 5.2f);
                Destroy(gameObject);
                return;
            }

            // Destroy cleanly if hitting a solid level boundary wall
            if (!other.isTrigger && other.GetComponent<EnemyController2D>() == null && other.gameObject.layer == LayerMask.NameToLayer("Ground"))
            {
                hasHit = true;
                GameStateManager.Instance?.Sfx?.Play(SfxType.FireballHit, isBossAttack ? 0.65f : 0.48f, isBossAttack ? 0.88f : 1.10f);
                VfxFactory.SpawnBurst(transform.position, new Color(1f, 0.55f, 0.28f, 1f), 8, 3.8f);
                Destroy(gameObject);
            }
        }
    }
}
