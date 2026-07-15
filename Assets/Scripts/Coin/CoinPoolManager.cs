using System;
using System.Collections.Generic;
using SpartaDefense.Core;
using SpartaDefense.Economy;
using SpartaDefense.Pooling;
using UnityEngine;

namespace SpartaDefense.Coins
{
    public sealed class CoinPoolManager : GenericPoolManager<CoinPickup, CoinType>
    {
        [SerializeField] private MoneyManager moneyManager;
        [SerializeField] private List<CoinPoolEntry> coinPools = new List<CoinPoolEntry>();

        private void Awake()
        {
            poolParent = transform;

            foreach (CoinPoolEntry entry in coinPools)
            {
                if (entry.Prefab == null)
                {
                    continue;
                }

                GetOrCreatePool(entry.Type, entry.Prefab, entry.InitialSize);
            }
        }

        public void SpawnCoin(CoinType coinType, Vector2 position)
        {
            if (!Pools.TryGetValue(coinType, out ObjectPool<CoinPickup> pool))
            {
                return;
            }

            CoinPickup coin = pool.Get();
            coin.OnCollected += HandleCollected;
            coin.OnExpired += HandleExpired;
            coin.Initialize(coinType, GetCoinValue(coinType), position);
        }

        private void HandleCollected(CoinPickup coin)
        {
            moneyManager.AddMoney(coin.Value);
            ReleaseCoin(coin);
        }

        private void HandleExpired(CoinPickup coin)
        {
            ReleaseCoin(coin);
        }

        private void ReleaseCoin(CoinPickup coin)
        {
            coin.OnCollected -= HandleCollected;
            coin.OnExpired -= HandleExpired;

            if (Pools.TryGetValue(coin.CoinType, out ObjectPool<CoinPickup> pool))
            {
                pool.Release(coin);
            }
        }

        private int GetCoinValue(CoinType coinType)
        {
            return coinType switch
            {
                CoinType.Silver => 100,
                CoinType.Gold => 1000,
                _ => 25
            };
        }
    }

    [Serializable]
    public sealed class CoinPoolEntry
    {
        [SerializeField] private CoinType type;
        [SerializeField] private CoinPickup prefab;
        [SerializeField, Min(0)] private int initialSize = 8;

        public CoinType Type => type;
        public CoinPickup Prefab => prefab;
        public int InitialSize => initialSize;
    }
}
