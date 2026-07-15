using System;
using System.Collections.Generic;
using SpartaDefense.Pooling;
using UnityEngine;

namespace SpartaDefense.Core
{
    /// <summary>
    /// Generic pool manager for any Component type with a TKey identifier.
    /// Replaces EnemyPoolManager, ProjectilePoolManager, and CoinPoolManager.
    /// </summary>
    public abstract class GenericPoolManager<T, TKey> : MonoBehaviour where T : Component
    {
        [SerializeField, Min(0)] protected int defaultInitialPoolSize = 8;
        protected Transform poolParent;

        protected readonly Dictionary<TKey, ObjectPool<T>> Pools = new Dictionary<TKey, ObjectPool<T>>();

        protected virtual void OnEnable()
        {
            if (poolParent == null)
            {
                poolParent = transform;
            }
        }

        /// <summary>
        /// Get or create a pool for the given key.
        /// </summary>
        protected ObjectPool<T> GetOrCreatePool(TKey key, T prefab, int initialSize = -1)
        {
            if (prefab == null)
            {
                Debug.LogWarning($"Attempting to get pool with null prefab for key: {key}");
                return null;
            }

            if (!Pools.TryGetValue(key, out ObjectPool<T> pool))
            {
                int size = initialSize >= 0 ? initialSize : defaultInitialPoolSize;
                pool = new ObjectPool<T>(prefab, size, poolParent);
                Pools[key] = pool;
            }

            return pool;
        }

        /// <summary>
        /// Spawn an item from the pool with the given key.
        /// </summary>
        protected T SpawnFromPool(TKey key)
        {
            if (!Pools.TryGetValue(key, out ObjectPool<T> pool))
            {
                Debug.LogWarning($"No pool exists for key: {key}");
                return null;
            }

            return pool.Get();
        }

        /// <summary>
        /// Release an item back to its pool.
        /// </summary>
        protected void ReleaseToPool(T item)
        {
            if (item == null)
            {
                return;
            }

            foreach (var pool in Pools.Values)
            {
                pool.Release(item);
                return;
            }

            Debug.LogWarning($"Item {item.name} was not found in any pool");
        }

        /// <summary>
        /// Clear all pools and their contents.
        /// </summary>
        protected void ClearAllPools()
        {
            foreach (var pool in Pools.Values)
            {
                pool.Release(null);
            }
            Pools.Clear();
        }
    }
}
