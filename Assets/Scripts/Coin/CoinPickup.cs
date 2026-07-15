using System;
using SpartaDefense.Core;
using SpartaDefense.Pooling;
using UnityEngine;

namespace SpartaDefense.Coins
{
    [RequireComponent(typeof(Collider2D))]
    public sealed class CoinPickup : MonoBehaviour, IPoolable
    {
        [SerializeField] private Animator animator;
        [SerializeField, Min(0.1f)] private float lifetime = 6f;

        private float _despawnTime;

        public event Action<CoinPickup> OnCollected;
        public event Action<CoinPickup> OnExpired;

        public CoinType CoinType { get; private set; }
        public int Value { get; private set; }

        private void Update()
        {
            if (Time.time >= _despawnTime)
            {
                OnExpired?.Invoke(this);
            }
        }

        private void OnMouseDown()
        {
            if (animator != null)
            {
                animator.SetTrigger("Collect");
            }
            OnCollected?.Invoke(this);
        }

        public void Initialize(CoinType coinType, int value, Vector2 position)
        {
            CoinType = coinType;
            Value = value;
            transform.position = position;
            _despawnTime = Time.time + lifetime;
            if (animator != null)
            {
                animator.SetTrigger("Spawn");
            }
        }

        public void OnSpawned()
        {
        }

        public void OnDespawned()
        {
            OnCollected = null;
            OnExpired = null;
        }
    }
}
