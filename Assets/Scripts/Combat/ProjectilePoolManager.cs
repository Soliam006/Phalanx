using System;
using System.Collections.Generic;
using SpartaDefense.Core;
using UnityEngine;

namespace SpartaDefense.Combat
{
    /// <summary>
    /// Specialized pool manager for Projectiles. Inherits from <see cref="GenericPoolManager{T, TKey}"/>
    /// to leverage high-performance pre-allocated object pools.
    /// Exposes a thread-safe / global Singleton accessor so any unit can spawn projectiles
    /// without direct prefab dependencies.
    /// </summary>
    public sealed class ProjectilePoolManager : GenericPoolManager<Projectile, ProjectileType>
    {
        public static ProjectilePoolManager Instance { get; private set; }

        [SerializeField] private List<ProjectilePoolEntry> projectilePools = new List<ProjectilePoolEntry>();

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            poolParent = transform;

            foreach (var entry in projectilePools)
            {
                if (entry.Prefab == null)
                {
                    continue;
                }

                GetOrCreatePool(entry.Type, entry.Prefab, entry.InitialSize);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

#if UNITY_EDITOR
        /// <summary>
        /// Test seam allowing editor-mode integration tests to configure the Singleton instance
        /// and initialize pools without entering Play Mode.
        /// </summary>
        public static void SetInstanceForTesting(ProjectilePoolManager instance)
        {
            Instance = instance;
            if (instance != null)
            {
                instance.poolParent = instance.transform;
                // Force pool initialization
                instance.ClearAllPools();
                foreach (var entry in instance.projectilePools)
                {
                    if (entry.Prefab == null) continue;
                    instance.GetOrCreatePool(entry.Type, entry.Prefab, entry.InitialSize);
                }
            }
        }
#endif

        /// <summary>
        /// Spawns a projectile of the given type at the specified position.
        /// </summary>
        public void SpawnProjectile(ProjectileType type, Vector2 position, int lane, float damage)
        {
            Projectile projectile = SpawnFromPool(type);
            if (projectile == null)
            {
                Debug.LogWarning($"Could not spawn projectile of type {type} - no pool configured or prefab missing.");
                return;
            }

            projectile.Launch(lane, damage, position);
            projectile.OnReturnToPool += HandleReturnToPool;
        }

        private void HandleReturnToPool(Projectile projectile)
        {
            projectile.OnReturnToPool -= HandleReturnToPool;
            ReleaseToPool(projectile);
        }
    }

    [Serializable]
    public sealed class ProjectilePoolEntry
    {
        [SerializeField] private ProjectileType type;
        [SerializeField] private Projectile prefab;
        [SerializeField, Min(0)] private int initialSize = 16;

        public ProjectileType Type => type;
        public Projectile Prefab => prefab;
        public int InitialSize => initialSize;
    }
}