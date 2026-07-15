using SpartaDefense.Core;
using SpartaDefense.Pooling;
using UnityEngine;

namespace SpartaDefense.Combat
{
    /// <summary>
    /// Moving combat projectile (Arrow, Javelin, etc.) fired by ranged defenders.
    /// It travels strictly along the X axis and uses 2D physics triggers to detect
    /// collision with invading enemies. Decoupled from concrete enemy types using
    /// the <see cref="ITargetable"/> interface.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class Projectile : MonoBehaviour, IPoolable
    {
        [Header("Settings")]
        [SerializeField] private ProjectileType type;
        [SerializeField, Min(0.1f)] private float speed = 8f;
        [SerializeField, Min(0.1f)] private float lifetime = 5f;

        private float _damage;
        private int _lane;
        private float _deactivateTime;
        private bool _hasHit;

        public ProjectileType Type => type;

        // Callback used by the pool manager to return this projectile to its pool.
        public System.Action<Projectile> OnReturnToPool;

        private void Awake()
        {
            var rb = GetComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;

            var col = GetComponent<Collider2D>();
            col.isTrigger = true;

            // Projectiles travel to the right. Since the arrow sprite faces left
            // in the raw asset, flip it along the X axis so it points rightwards.
            var sr = GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                sr.flipX = true;
            }
        }

        /// <summary>
        /// Configures the projectile right after being retrieved from the pool.
        /// </summary>
        public void Launch(int lane, float damage, Vector2 spawnPosition)
        {
            _lane = lane;
            _damage = damage;
            _hasHit = false;
            transform.position = spawnPosition;
            _deactivateTime = Time.time + lifetime;
        }

        private void Update()
        {
            if (Time.time >= _deactivateTime)
            {
                ReturnToPool();
                return;
            }

            // Projectiles always travel to the right.
            transform.Translate(Vector3.right * (speed * Time.deltaTime));
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_hasHit)
            {
                return;
            }

            // Decouple enemy detection using the ITargetable interface.
            ITargetable target = other.GetComponentInParent<ITargetable>();
            if (target != null && target.IsAlive)
            {
                // Verify the target is an enemy and is in the same lane.
                // Since this projectile is fired in a specific lane, we only want to damage
                // enemies walking in the same lane.
                // We can query the Enemy component directly or check the lane if available.
                // To keep ITargetable clean, we can check if it has an Enemy component and verify the lane.
                if (other.GetComponentInParent<Enemies.Enemy>() is Enemies.Enemy enemy)
                {
                    if (enemy.Lane == _lane)
                    {
                        _hasHit = true;
                        enemy.TakeDamage(_damage);
                        ReturnToPool();
                    }
                }
            }
        }

        private void ReturnToPool()
        {
            OnReturnToPool?.Invoke(this);
        }

        // --- IPoolable ---
        public void OnSpawned()
        {
        }

        public void OnDespawned()
        {
            OnReturnToPool = null;
        }
    }
}